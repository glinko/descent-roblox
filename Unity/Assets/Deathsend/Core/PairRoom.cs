using System;
using System.IO;
using System.Net.Sockets;
using System.Numerics;

namespace Deathsend
{
    internal enum RoomState { Waiting, Lobby, Loading, Countdown, Playing, Result }
    internal sealed partial class PairRoom : IDisposable
    {
        const int Version=0x44530501;
        public bool Rift {get;private set;}
        const byte Hello=1, Ready=2, Load=3, Loaded=4, Start=5, Input=6, Snapshot=7, Ping=8;
        readonly PairLink link;
        readonly int hull;
        readonly bool host;
        PairMatch referee;
        Prediction runner;
        bool announced,loaded;
        double pendingSeconds;
        Vector2 pendingMouse;
        float idle,ping,stalled;
        FlightPose rival;
        int lastBeep;
        public RoomState State {get;private set;}
        public bool MeReady {get;private set;}
        public bool ThemReady {get;private set;}
        public int Other {get;private set;}=-1;
        public int Result {get;private set;}
        public int TheirGate=>rival.Gate;
        public int Tick=>runner?.Confirmed??0;
        public int Corrections=>runner?.Corrections??0;
        public float Delay {get;private set;}
        public Pilot Rival {get;private set;}
        public bool Host=>host;
        public Sortie Game=>runner?.Local;
        public bool Won=>Result==(host?1:2);
        public int Port=>link.BoundPort;
        public string Address=>link.Address;
        public bool Closed {get;private set;}
        public string Failure {get;private set;}="";
        public Action<Cue> Sound;
        public PairRoom(bool host,string address,int hull,int port=PairLink.Port,bool duel=false,bool rift=false)
        {
            Duel=duel;Rift=!duel && rift;
            this.host=host;this.hull=hull;
            link=new PairLink(host,address,port);
        }
        public void Confirm()
        {
            if(Closed || MeReady || State!=RoomState.Lobby && State!=RoomState.Result)return;
            MeReady=true;
            link.Begin(Ready);link.End();
        }
        void Prepare()
        {
            MeReady=ThemReady=loaded=false;
            Result=0;pendingSeconds=0;pendingMouse=default;stalled=0;
            runner=new Prediction(hull,host?0:1,Duel,Rift);
            runner.Local.Audio=Sound;
            var other=Sortie.Lane(Other,host?1:0,Duel,Rift);
            Rival=other.P;rival=new FlightPose(other);
            if(host)referee=new PairMatch(hull,Other,Duel,Rift);
            pendingSalvo=pendingFire=false;
            if(Duel)BeginCombat();
            State=RoomState.Loading;
        }
        void Count()
        {
            State=RoomState.Countdown;Delay=3;lastBeep=4;
        }
        void Read(byte code,BinaryReader r)
        {
            switch(code)
            {
                case Hello when State==RoomState.Waiting:
                    if(r.ReadInt32()!=Version)throw new InvalidDataException("Version");
                    Other=r.ReadByte();
                    bool requested=r.ReadBoolean();
                    bool rift=r.ReadBoolean();
                    if(!host){Duel=requested;Rift=!requested && rift;}
                    if(Other>=Hull.All.Length)throw new InvalidDataException("Invalid hull");
                    State=RoomState.Lobby;
                    break;
                case Ready when State==RoomState.Lobby || State==RoomState.Result:
                    ThemReady=true;
                    break;
                case Load when !host && MeReady && ThemReady:
                    Prepare();
                    break;
                case Loaded when host && State==RoomState.Loading:
                    loaded=true;
                    break;
                case Start when !host && loaded && State==RoomState.Loading:
                    Count();
                    break;
                case Input when host && (State==RoomState.Playing || State==RoomState.Countdown || State==RoomState.Result):
                    int first=r.ReadInt32(),count=r.ReadByte();
                    if(count<1 || count>30)throw new InvalidDataException("Invalid input count");
                    for(int i=0;i<count;i++)
                    {
                        var cmd=FlightPose.ReadInput(r);
                        // Tail input can be in transit when the referee resolves the heat.
                        if(State!=RoomState.Result)referee.Add(1,first+i,cmd);
                    }
                    break;
                case Snapshot when !host && State==RoomState.Playing:
                    int tick=r.ReadInt32(),winner=r.ReadByte();
                    int n=Game.Map.Gates.Count;
                    var self=FlightPose.Read(r,n,Duel);var remote=FlightPose.Read(r,n,Duel);
                    if(Duel)
                    {
                        if(winner!=DuelRound.Winner(remote.Fight.Kills,self.Fight.Kills,tick))
                            throw new InvalidDataException("Invalid duel result");
                        ReadShots(r);
                        Accept(tick,winner,self,remote);
                        break;
                    }
                    int flags=(remote.Gate==n?1:0)+(self.Gate==n?2:0);
                    if(winner!=(flags==0 && tick==PairMatch.Limit?4:flags))throw new InvalidDataException("Result");
                    Accept(tick,winner,self,remote);
                    break;
                case Ping: break;
                default:throw new InvalidDataException("Unexpected race frame");
            }
        }
        void Accept(int tick,int result,in FlightPose me,in FlightPose them)
        {
            runner.Commit(tick,me,result!=0);
            if(Duel)CombatFeedback(me,them);
            stalled=0;
            rival=them;
            if(result==0)return;
            Result=result;State=RoomState.Result;
            rival.Apply(Rival);
            Sound?.Invoke(Won?Cue.Shield:Cue.Hit);
        }

        void Drive(double elapsed,Vector2 look,Command cmd)
        {
            pendingMouse+=look; pendingSeconds+=elapsed;
            pendingSalvo|=cmd.Salvo;pendingFire|=cmd.Fire;
            int count=Math.Min(30,(int)(120*pendingSeconds+1e-7));
            if(count<=0)return;
            pendingSeconds-=count/120.0;
            cmd.Look=Vector2.Clamp(pendingMouse/count,new Vector2(-4),new Vector2(4));
            pendingMouse=default;
            cmd=FlightPose.Check(cmd);
            if(Duel && pendingSalvo && Game.Down==0)
            {
                string why=Game.P.Missiles<3?"Нет ракет":Game.Reload>0?"Залп перезаряжается":
                    !Game.HasLock?"Удерживайте цель в прицеле":"";
                if(why.Length>0){Game.Toast=why;Game.ToastTime=1.1f;}
            }
            bool held=cmd.Fire;
            BinaryWriter w=null;
            if(!host){w=link.Begin(Input);w.Write(runner.Tick+1);w.Write((byte)count);}
            for(int i=0;i<count;i++)
            {
                cmd.Salvo=Duel && i==0 && pendingSalvo;
                cmd.Fire=Duel && (held || i==0 && pendingFire);
                runner.Step(cmd);
                if(host)referee.Add(0,runner.Tick,cmd);
                else FlightPose.WriteInput(w,cmd);
            }
            pendingSalvo=pendingFire=false;
            if(!host)link.End();
        }
        void Referee()
        {
            while(referee.Advance())
            {
                if(referee.Result==0 && referee.Tick%4!=0)continue;
                var self=referee.State(0);var guest=referee.State(1);
                var w=link.Begin(Snapshot);w.Write(referee.Tick);w.Write((byte)referee.Result);
                guest.Write(w,Duel);self.Write(w,Duel);
                if(Duel)SendShots(w);
                link.End();
                Accept(referee.Tick,referee.Result,self,guest);
            }
        }
        void AnimateRival(float dt)
        {
            float k=1-MathF.Exp(-dt*24);
            Vector3 target=rival.Position;
            if(Duel && rival.Fight.Down==0)
            {
                // Offset the display filter and a bounded number of still unconfirmed steps.
                var ahead=target+rival.Velocity*MathF.Min(.09f,(runner.Tick-Tick)*Sortie.StepSeconds+.033f);
                if(Game.Map.IsClear(ahead,Pilot.Radius) && Game.Map.Visible(target,ahead))target=ahead;
            }
            Rival.Pos=Vector3.Lerp(Rival.Pos,target,k);
            Rival.Rotation=Quaternion.Slerp(Rival.Rotation,rival.Facing,k);
            Rival.Velocity=rival.Velocity;Rival.Boosting=rival.Boost;
        }
        public void Update(float dt,Vector2 look,Command controls)
        {
            if(Closed)return;
            try
            {
                dt=Math.Clamp(dt,0,.25f);
                Impact=MathF.Max(0,Impact-dt);Flash=MathF.Max(0,Flash-dt);
                idle+=dt;
                if(!link.Open())
                {
                    if(!host && idle>8)Fail("Нет ответа. Проверьте адрес и сеть.");
                    return;
                }
                if(!announced)
                {
                    idle=0;announced=true;
                    var w=link.Begin(Hello);w.Write(Version);w.Write((byte)hull);w.Write(Duel);w.Write(Rift);link.End();
                }
                var before=State;
                if(link.Receive(Read)>0)idle=0;
                if(idle>8){Fail("Потеряна связь со вторым пилотом");return;}
                ping+=dt;
                if(ping>=1){link.Begin(Ping);link.End();ping=0;}
                if(host && MeReady && ThemReady)
                {
                    link.Begin(Load);link.End();Prepare();
                }
                // Wait until both players have rendered the track and both hulls.
                if(State==RoomState.Loading && before==State)
                {
                    if(!host && !loaded){link.Begin(Loaded);link.End();loaded=true;}
                    if(host && loaded){link.Begin(Start);link.End();Count();}
                }
                if(State==RoomState.Countdown && before==State)
                {
                    Delay-=dt;
                    int digit=Math.Max(0,(int)MathF.Ceiling(Delay));
                    if(digit<lastBeep){lastBeep=digit;Sound?.Invoke(digit==0?Cue.Shield:Cue.Hit);}
                    if(Delay<=0){dt=-Delay;Delay=0;State=RoomState.Playing;look=default;}
                }
                if(State==RoomState.Playing)
                {
                    stalled+=dt;
                    if(stalled>3 || runner.Tick-runner.Confirmed>360){Fail("Слишком большая задержка. Матч отменён.");return;}
                    Drive(dt,look,controls);
                    if(host)Referee();
                    AnimateRival(dt);
                    if(Duel)TrackEnemy();
                }
                link.Send();
            }
            catch(InvalidDataException){Fail("Данные матча не совпали. Проверьте версию игры.");}
            catch(Exception e) when(e is SocketException || e is IOException || e is ObjectDisposedException)
            {Fail(State==RoomState.Waiting?"Нет соединения. Проверьте адрес и комнату.":"Второй пилот отключился");}
        }
        void Fail(string message){Failure=message;Dispose();}
        public void Dispose()
        {
            if(Closed)return;
            Closed=true;link.Dispose();
        }
    }
}

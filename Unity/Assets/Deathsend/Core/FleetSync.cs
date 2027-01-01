using System;
using System.IO;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    internal sealed partial class FleetRoom
    {
        FleetRound authority;
        public FleetState Board {get;private set;}
        public Sortie Game {get;private set;}
        public readonly Pilot[] Ships=new Pilot[8];
        public readonly FlightPose[] Poses=new FlightPose[8];
        public readonly float[] Flashes=new float[8];
        readonly Command[] commands=new Command[8],history=new Command[PairMatch.Capacity];
        int sequence,ack,confirmedHits,nextGuide;
        double accumulated;
        Vector2 mouse;
        bool salvo,fire;
        public int LockSeat {get;private set;}=-1;
        public bool ShowHint {get;private set;}
        public int GoalIndex {get;private set;}
        public int Pending=>sequence-ack;

        void ResetFlight()
        {
            Board=new FleetState(Mode,Mask,Blue);
            var round=new FleetRound(Board,Hulls);
            authority=Host?round:null;
            for(int i=0;i<8;i++)
            {
                Flashes[i]=0;commands[i]=default;
                if(!Listed(i)){Ships[i]=null;Poses[i]=default;continue;}
                Poses[i]=new FlightPose(round.Lanes[i]);
                Ships[i]=new Pilot(Hull.All[Hulls[i]],Poses[i].Position);
                Poses[i].Apply(Ships[i]);
            }
            Game=Sortie.Lane(hull,Seat,true);
            Game.ResetTo(Poses[Seat],0);Game.Audio=Sound;
            Ships[Seat]=Game.P;
            sequence=ack=confirmedHits=nextGuide=0;
            accumulated=0;mouse=default;salvo=fire=false;
            Track(0);
        }
        void SnapshotFor(int id)
        {
            var link=peers[id].Link;
            var b=Board;
            var w=link.Begin(Snapshot);
            w.Write(roundNumber);w.Write(b.Tick);w.Write(peers[id].Applied);
            w.Write((byte)b.Mask);w.Write((byte)b.Result);
            w.Write(b.Travel);w.Write(b.Escorted);w.Write(b.Blocked);
            foreach(int hp in b.Health)w.Write((ushort)hp);
            for(int j=0;j<8;j++)
            {
                w.Write((byte)b.Kills[j]);w.Write((byte)b.Deaths[j]);w.Write((ushort)b.Contribution[j]);
                if(b.Active(j))Poses[j].Write(w,true);
            }
            w.Write(b.Hits[id]);w.Write((byte)b.Count);
            for(int k=0;k<b.Count;k++)
            {
                var shot=b.Shots[k];w.Write((byte)shot.Owner);
                CombatState.WriteVec(w,shot.Position);CombatState.WriteVec(w,shot.Direction);
            }
            link.End();
        }
        void ReadSnapshot(BinaryReader r)
        {
            var b=Board;
            int number=r.ReadInt32(),tick=r.ReadInt32(),processed=r.ReadInt32(),mask=r.ReadByte(),result=r.ReadByte();
            if(number!=roundNumber || tick<=b.Tick || tick>b.Limit || processed<ack || processed>sequence ||
                (mask&~Mask)!=0 || (mask&1)==0 || (mask&(1<<Seat))==0 || result>FleetState.Draw)throw new InvalidDataException();
            b.Tick=tick;ack=processed;Mask=b.Mask=mask;Blue&=mask;
            b.Travel=r.ReadSingle();b.Escorted=r.ReadBoolean();b.Blocked=r.ReadBoolean();
            if(!(b.Travel>=0 && b.Travel<=FleetState.Road))throw new InvalidDataException();
            for(int k=0;k<3;k++)
            {
                int hp=r.ReadUInt16();if(hp>b.Health[k])throw new InvalidDataException();
                b.Health[k]=hp;
            }
            for(int j=0;j<8;j++)
            {
                b.Kills[j]=r.ReadByte();b.Deaths[j]=r.ReadByte();b.Contribution[j]=r.ReadUInt16();
                if(!Listed(j))continue;
                var pose=FlightPose.Read(r,0,true,false,255);
                if(pose.Fight.Kills!=b.Kills[j])throw new InvalidDataException();
                Observe(j,pose);
            }
            b.Hits[Seat]=r.ReadInt32();b.Count=r.ReadByte();
            if(b.Count>b.Shots.Length)throw new InvalidDataException();
            for(int k=0;k<b.Count;k++)
            {
                int owner=r.ReadByte();
                if(owner>=8 || !Listed(owner))throw new InvalidDataException();
                b.Shots[k]=new DuelMissile{Owner=owner,Position=CombatState.ReadVec(r,600),Direction=CombatState.ReadVec(r,1.01f)};
            }
            b.Decide();
            if(b.Result!=result)throw new InvalidDataException();
            Reconcile();
        }
        void Observe(int i,in FlightPose state)
        {
            var old=Poses[i].Fight;var now=state.Fight;
            Poses[i]=state;
            if(now.Down==0 && old.Down>0 || Board.Result!=0)state.Apply(Ships[i]);
            if(now.Armor<old.Armor || now.Shield<old.Shield)
            {
                bool destroyed=now.Down!=0;
                Flashes[i]=destroyed?.6f:.14f;
                Game.Burst(state.Position,now.Shield<old.Shield && !destroyed?0x61e8ffu:0xff862du,destroyed?56:10,destroyed?33:15);
                if(i==Seat)
                {
                    Game.Hurt=.24f;
                    Sound?.Invoke(now.Armor<old.Armor?Cue.Hull:Cue.Shield);
                }
            }
            if(i!=Seat)return;
            if(now.Missiles<old.Missiles)Sound?.Invoke(Cue.Shield);
            if(now.Kills>old.Kills){Game.Toast="Цель уничтожена     +"+(now.Kills-old.Kills);Game.ToastTime=1.45f;}
        }
        void Reconcile()
        {
            // Replay only unacknowledged inputs. Never repeat effects or apply local damage.
            var b=Board;
            if(b.Hits[Seat]>confirmedHits){Game.Confirm=.14f;Sound?.Invoke(Cue.Hit);}
            confirmedHits=b.Hits[Seat];
            var self=Poses[Seat];Game.ResetTo(self,b.Tick);
            if(b.Result!=0)
            {
                State=RoomState.Result;ReadyMask=0;VisibleTable=false;
                Sound?.Invoke(b.Won(Seat)?Cue.Shield:Cue.Hit);
                return;
            }
            if(Host)return;
            Game.Audio=null;
            for(int n=ack+1;n<=sequence;n++)Game.Step(history[n%history.Length]);
            Game.Audio=Sound;
        }

        // The host clock never waits for the slowest player. During a short input gap
        // hold thrust only, then brake. A late burst cannot produce extra simulation steps.
        Command Consume(int i)
        {
            var p=peers[i];
            if(p.Applied==p.Received)
            {
                p.Waiting+=Sortie.StepSeconds;
                return p.Waiting>.1f?new Command{Brake=true}:new Command{Move=commands[i].Move,Boost=commands[i].Boost,Brake=commands[i].Brake};
            }
            p.Waiting=0;
            if(p.Received-p.Applied>30)p.Applied=p.Received-8;
            return p.Queue[++p.Applied%p.Queue.Length];
        }
        void RunHost(Command own)
        {
            commands[0]=own;
            for(int i=1;i<8;i++)if(Listed(i))commands[i]=Consume(i);
            authority.Advance(commands);
            ack=sequence;
            if(Board.Tick%6!=0 && Board.Result==0)return;
            for(int i=0;i<8;i++)if(Listed(i))Observe(i,new FlightPose(authority.Lanes[i]));
            for(int i=1;i<8;i++)if(Listed(i))
            {
                try{SnapshotFor(i);}
                catch(Exception e) when(LinkError(e)){Drop(i);}
            }
            Reconcile();
        }
        void Drive(float dt,Vector2 look,Command cmd)
        {
            accumulated+=dt;mouse+=look;
            salvo|=cmd.Salvo;fire|=cmd.Fire;
            int steps=Math.Min(30,(int)(accumulated*120+1e-6));
            if(steps>0)
            {
                if(!Host && Pending+steps>=history.Length)throw new IOException("Input backlog");
                accumulated-=steps/120.0;
                cmd.Look=Vector2.Clamp(mouse/steps,new Vector2(-4),new Vector2(4));
                mouse=default;cmd=FlightPose.Check(cmd);
                if(salvo && Game.Down==0 && (Game.P.Missiles<3 || Game.Reload>0 || !Game.HasLock))
                {
                    Game.Toast=Game.P.Missiles<3?"Нет ракет":Game.Reload>0?"Залп перезаряжается":"Для залпа захватите корабль";
                    Game.ToastTime=1;
                }
                BinaryWriter w=null;
                if(!Host)
                {
                    w=endpoint.Begin(Input);w.Write(roundNumber);w.Write(sequence+1);w.Write((byte)steps);
                }
                bool held=cmd.Fire;
                for(int n=0;n<steps && Board.Result==0;n++)
                {
                    cmd.Fire=held || n==0 && fire;cmd.Salvo=n==0 && salvo;
                    history[++sequence%history.Length]=cmd;
                    Game.Step(cmd);
                    if(Host)RunHost(cmd);else FlightPose.WriteInput(w,cmd);
                }
                if(!Host)endpoint.End();
                fire=salvo=false;
            }
            if(State==RoomState.Playing)Track(dt);
        }
        void Track(float dt)
        {
            var g=Game;var p=g.P;var b=Board;
            float k=1-Exp(-dt*23),nearest=float.MaxValue,best=Cos(20*Deg);
            LockSeat=-1;
            int enemy=-1;
            float length=g.Map.Ray(p.Pos,p.Forward,500);
            for(int i=0;i<8;i++)if(Listed(i))
            {
                Flashes[i]=Max(0,Flashes[i]-dt);
                if(i==Seat)continue;
                var pose=Poses[i];var other=Ships[i];
                if(pose.Fight.Down>0)continue;
                var ahead=pose.Position+pose.Velocity*.06f;
                if(!g.Map.IsClear(ahead,Pilot.Radius) || !g.Map.Visible(pose.Position,ahead))ahead=pose.Position;
                other.Pos=Vector3.Lerp(other.Pos,ahead,k);
                other.Rotation=Quaternion.Slerp(other.Rotation,pose.Facing,k);
                other.Velocity=pose.Velocity;other.Boosting=pose.Boost;
                if(b.Friend(Seat,i))continue;
                var pos=other.Pos;
                float range=Distance(pos,p.Pos)+(g.Map.Visible(p.Pos,pos)?0:120);
                if(range<nearest){nearest=range;enemy=i;}
                length=Min(length,Hit(p.Pos,p.Forward,pos,Pilot.Radius));
                if(pose.Fight.Guard==0 && FleetRound.Lock(p,pos,g.Map,ref best))LockSeat=i;
            }
            if(Mode==ArenaMode.Reactor && b.Team(Seat)==0)
                for(int i=0;i<2;i++)if(b.Health[i]>0)length=Min(length,Hit(p.Pos,p.Forward,FleetState.Node(i),4));
            g.Aim=p.Pos+p.Forward*Max(.1f,length);
            if(g.Beam>0)g.LaserEnd=g.Aim;
            g.HasLock=g.Down==0 && LockSeat>=0;
            bool goal=Mode==ArenaMode.Reactor || Mode==ArenaMode.Convoy;
            ShowHint=false;
            if(g.Down>0 || !goal && enemy<0)return;
            GoalIndex=b.ClosestNode(p.Pos);
            Vector3 target=Mode==ArenaMode.Reactor?FleetState.Node(GoalIndex):Mode==ArenaMode.Convoy?b.Cargo:Ships[enemy].Pos;
            if(Mode==ArenaMode.Reactor && GoalIndex==2)target-=Z*16;
            if(g.Map.Visible(p.Pos,target)){g.Hint=target;ShowHint=goal && Distance(p.Pos,target)>15;return;}
            ShowHint=true;
            if(g.Ticks>=nextGuide || !g.Map.Visible(p.Pos,g.Hint))
            {
                g.Hint=g.Map.Guide(p.Pos,target);nextGuide=g.Ticks+15;
            }
        }
    }
}

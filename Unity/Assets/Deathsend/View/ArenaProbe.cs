using System;
using System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    // Eight independent sessions with real loopback TCP sockets. Only pilot inputs
    // drive these rounds. The same scenario can run under .NET or the Windows renderer.
    internal sealed class ArenaProbe : IDisposable
    {
        public readonly Session[] Pilots=new Session[8];
        public readonly ArenaMode Mode;
        public readonly int Number;
        public readonly Session Host;
        public int Frames,Stage;
        public bool Done=>Stage==6;
        int wait;
        public ArenaProbe(Session host,ArenaMode mode,int number=8)
        {
            Mode=mode;Number=number;Host=Pilots[0]=host;
            for(int i=1;i<number;i++)Pilots[i]=new Session(null,670010+i){Guest=true};
        }
        public void Dispose()
        {
            foreach(var s in Pilots)s?.Leave();
        }
        static Frame Fly(Session s,float dt)
        {
            var f=s.Fleet;var board=f.Board;
            var cmd=new Frame{Dt=dt};
            if(f.State!=RoomState.Playing || s.Game.Down>0)return cmd;
            var g=s.Game;var p=g.P;
            Vector3 target=p.Pos;
            bool shoot=false,launch=false;
            if(f.Mode==ArenaMode.Convoy)
            {
                if(f.Seat==0)target=FleetState.Along(board.Travel>15?board.Travel-6:board.Travel+3);
                else if(board.Team(f.Seat)==1)target=Level.RelayA+X*21;
                else return cmd;
            }
            else if(f.Mode==ArenaMode.Reactor)
            {
                if(f.Seat!=0)return cmd;
                target=FleetState.Node(f.GoalIndex);
                if(g.Map.Visible(p.Pos,target,false) && Distance(p.Pos,target)<82)shoot=true;
                else target=g.Hint;
            }
            else
            {
                if(f.Mode==ArenaMode.Teams && board.Team(f.Seat)==1)return cmd;
                if(f.Mode==ArenaMode.Solo && f.Seat>2)return cmd;
                float best=float.MaxValue;
                for(int i=0;i<8;i++)if(f.Listed(i) && !board.Friend(i,f.Seat) && f.Poses[i].Fight.Down==0)
                {
                    var pos=f.Ships[i].Pos;
                    float range=Distance(p.Pos,pos);
                    if(range>=best || !g.Map.Visible(p.Pos,pos))continue;
                    best=range;target=pos;shoot=f.Poses[i].Fight.Guard==0;
                }
                if(best==float.MaxValue)target=g.Hint;
                launch=shoot && g.HasLock && g.P.Missiles>=3 && g.Reload==0;
            }
            var q=Quaternion.Inverse(p.Rotation);
            var local=q.Apply(target-p.Pos);
            var dir=Unit(local);
            var turn=new Vector2(MathF.Atan2(dir.X,dir.Z),-MathF.Asin(Math.Clamp(dir.Y,-1,1)))*MathF.Min(.34f,dt*7);
            cmd.Delta=turn/.0038f;
            bool halt=shoot && (f.Mode==ArenaMode.Reactor || local.Length()<48);
            cmd.Controls=new Command{Move=halt?default:Limit(local/11,1),Brake=halt,Fire=shoot && dir.Z>.9992f,Salvo=launch};
            return cmd;
        }
        public void Step(int width=1280,int height=720,float step=.05f)
        {
            Frames++;wait++;
            if(wait>(Stage==4?40000:600))throw new InvalidOperationException($"Arena stuck {Mode} {Stage}");
            void Next(){Stage++;wait=0;}
            void Input(Session s,Frame input)=>s.Update(input,width,height);
            void Click(Session s,float x,float y)=>Input(s,new Frame{Click=true,Cursor=new Vector2(x,y)*s.Scale});
            if(Stage==0)
            {
                for(int i=0;i<Number;i++)
                {
                    var s=Pilots[i];s.Index=i%Hull.All.Length;
                    Input(s,new Frame{Network=true});
                    Click(s,s.Width*.5f-345+(i==0?(int)Mode:0)*223,s.Height*.5f-110);
                    s.InterfaceIndex=s.Addresses.IndexOf("127.0.0.1");
                    if(i>0)Input(s,new Frame{Text="127.0.0.1"});
                }
                Next();return;
            }
            if(Stage==1)
            {
                Host.FleetPort=0;
                Click(Host,Host.Width*.5f-222,Host.Height*.5f+96);
                for(int i=1;i<Number;i++)
                {
                    var s=Pilots[i];s.FleetPort=Host.Fleet.BoundPort;
                    Input(s,new Frame{Action=true});
                }
                Next();return;
            }
            int count=0;
            for(int i=0;i<Number;i++)
            {
                var s=Pilots[i];
                var cmd=Stage==4?Fly(s,step):new Frame{Dt=.016f};
                Input(s,cmd);
                var f=s.Fleet;
                if(f==null || f.Closed)throw new InvalidOperationException($"Pilot {i} disconnected {s.Message} stage {Stage} frame {Frames}");
                if(Stage==2 && f.Total==Number && f.Mode==Mode)count++;
                if(Stage==3 && s.InFlight)count++;
                if(Stage==4 && f.State==RoomState.Result)count++;
            }
            if(Stage==2 && count==Number)
            {
                for(int i=1;i<Number;i++)Input(Pilots[i],new Frame{Action=true});
                Next();
            }
            else if(Stage==3)
            {
                if(Host.Fleet.InLobby && Host.Fleet.CanStart)Input(Host,new Frame{Action=true});
                if(count==Number)Next();
            }
            else if(Stage==4 && count==Number)Next();
            else if(Stage==5)
            {
                var b=Host.Fleet.Board;
                foreach(var s in Pilots)if(s!=null)
                {
                    var other=s.Fleet.Board;
                    if(other.Tick!=b.Tick || other.Result!=b.Result || other.Mask!=b.Mask || s.Mode!=ScreenMode.Report ||
                        other.Travel!=b.Travel || other.Health[2]!=b.Health[2] || s.Profile.Unlocked)
                        throw new InvalidOperationException("Fleet outcome mismatch");
                    for(int i=0;i<Number;i++)if(other.Kills[i]!=b.Kills[i] || other.Deaths[i]!=b.Deaths[i] ||
                        other.Contribution[i]!=b.Contribution[i])throw new InvalidOperationException("Fleet score mismatch");
                }
                Next();
            }
        }
    }
}

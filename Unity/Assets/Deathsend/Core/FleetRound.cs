using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    internal enum ArenaMode : byte { Solo, Teams, Reactor, Convoy }

    // A round has stable seat numbers, even if a pilot leaves. The host is seat 0.
    // Results 1..8 are solo winners, 9/10 are team victories, 11 is a draw.
    internal sealed class FleetState
    {
        public const int Seats=8, Amber=9, Ice=10, Draw=11, MaxShots=Seats*6;
        public const int NodeHP=700, CoreHP=2100;
        public const float EscortRange=28, StopRange=16, Speed=6.5f;
        // Cumulative distance follows the dogleg around the dock and down the shaft.
        public static readonly Vector3[] Route={Level.Dock,Level.At(-6,0,-6),Level.RelayA,
            Level.At(-6,-4,0),Level.At(-6,-4,6),Level.At(0,-4,6)};
        public static readonly float Road=Measure();
        static float Measure()
        {
            float d=0;
            for(int i=1;i<Route.Length;i++)d+=Distance(Route[i-1],Route[i]);
            return d;
        }
        public readonly ArenaMode Mode;
        public readonly int Blue;
        public readonly int[] Kills=new int[Seats],Deaths=new int[Seats],Hits=new int[Seats],Contribution=new int[Seats];
        public readonly int[] Health={NodeHP,NodeHP,CoreHP};
        public readonly DuelMissile[] Shots=new DuelMissile[MaxShots];
        public int Mask,Tick,Result,Count;
        public bool Escorted,Blocked;
        public float Travel;
        public int Limit=>120*(Mode==ArenaMode.Reactor?240:Mode==ArenaMode.Convoy?180:420);
        public int Goal=>Mode==ArenaMode.Solo?20:30;
        public FleetState(ArenaMode mode,int mask,int blue){Mode=mode;Mask=mask;Blue=blue;}
        public bool Active(int i)=>(Mask&(1<<i))!=0;
        public int Team(int i)=>(Blue>>i)&1;
        public bool Friend(int a,int b)=>a==b || Mode!=ArenaMode.Solo && Team(a)==Team(b);
        public bool Won(int seat)=>Result==(Mode==ArenaMode.Solo?seat+1:Amber+Team(seat));
        public int Score(int team)
        {
            int n=0;
            for(int i=0;i<Seats;i++)if(Team(i)==team)n+=Kills[i];
            return n;
        }
        public int Leader()
        {
            int best=-1;
            for(int i=0;i<Seats;i++)if(Active(i) && (best<0 || Kills[i]>Kills[best]))best=i;
            return best;
        }
        public bool Exposed=>Health[0]==0 && Health[1]==0;
        public static Vector3 Node(int i)=>i==0?Level.RelayA:i==1?Level.RelayB:Level.Core;
        public int ClosestNode(Vector3 p)=>Exposed?2:Health[0]==0?1:Health[1]==0?0:
            Distance(p,Level.RelayA)<Distance(p,Level.RelayB)?0:1;
        public static Vector3 Along(float t)
        {
            for(int i=1;i<Route.Length;i++)
            {
                float d=Distance(Route[i-1],Route[i]);
                if(t<=d)return Vector3.Lerp(Route[i-1],Route[i],Sat(t/d));
                t-=d;
            }
            return Route[Route.Length-1];
        }
        public Vector3 Cargo=>Along(Travel);
        public Vector3 Direction=>Unit(Along(Travel+1)-Along(Travel-1));
        public void Decide()
        {
            int a=Mask&~Blue,b=Mask&Blue;
            if(Mode==ArenaMode.Solo)
            {
                int top=Leader();
                if(top<0){Result=Draw;return;}
                if((Mask&(Mask-1))!=0 && Kills[top]<Goal && Tick<Limit)return;
                Result=top+1;
                for(int i=0;i<Seats;i++)if(Active(i) && i!=top && Kills[i]==Kills[top])Result=Draw;
            }
            else if(a==0 || b==0)Result=a==0?Ice:Amber;
            else if(Mode==ArenaMode.Teams)
            {
                int red=Score(0),blue=Score(1);
                if(red>=Goal || blue>=Goal || Tick>=Limit)Result=red==blue?Draw:red>blue?Amber:Ice;
            }
            else if(Mode==ArenaMode.Reactor?Health[2]==0:Travel>=Road)Result=Amber;
            else if(Tick>=Limit)Result=Ice;
        }
    }

    // All movement finishes before any rays, missile sweeps or damage are resolved.
    internal sealed class FleetRound
    {
        internal readonly FleetState Board;
        internal readonly Sortie[] Lanes=new Sortie[8];
        readonly Vector3[] previous=new Vector3[8];
        readonly int[,] damage=new int[8,8];
        readonly int[] blows=new int[3];
        readonly bool[] returned=new bool[8];
        readonly Level map;
        static readonly Vector3[] Pads={Level.Dock,Level.Cave,Level.RelayA,Level.RelayB,Level.Hub,
            Level.At(-6,0,-6),Level.At(0,3,0),Level.At(0,0,6),Level.At(0,-4,0),
            Level.At(-6,-4,6),Level.At(7,-4,6),Level.At(0,-4,5)};

        public FleetRound(FleetState b,int[] hulls)
        {
            Board=b;
            for(int i=0;i<8;i++)if(b.Active(i))
            {
                var g=Lanes[i]=Sortie.Lane(hulls[i],i,true);
                map=g.Map;
                g.SpawnDuel(Spawn(b,i),Focus(b,i));
            }
        }
        static Vector3 Spawn(FleetState b,int seat)
        {
            if(b.Mode==ArenaMode.Solo)return Pads[seat];
            int n=0;
            for(int j=0;j<seat;j++)if(b.Active(j) && b.Friend(j,seat))n++;
            var offset=X*((n&1)==0?-10:10)+Y*(n<2?-8:8);
            bool attack=b.Team(seat)==0;
            if(b.Mode==ArenaMode.Reactor)
                return attack ? Level.Hub+offset : (n%2==0?Level.RelayA:Level.RelayB)+offset+Z*12;
            if(b.Mode==ArenaMode.Convoy)return (attack?Level.Dock:Level.RelayA)+offset-Z*9;
            return Level.Hub+offset+Z*(attack?-22:22);
        }
        static Vector3 Focus(FleetState b,int i)=>b.Mode switch
        {
            ArenaMode.Convoy=>Level.At(-6,0,-6),
            ArenaMode.Teams=>Spawn(b,i)+Z*(b.Team(i)==0?44:-44),
            _=>Spawn(b,i)==Level.Hub?Level.Dock:Level.Hub
        };
        public void Leave(int seat)
        {
            Board.Mask&=~(1<<seat);
            for(int i=Board.Count-1;i>=0;i--)
                if(Board.Shots[i].Owner==seat || Board.Shots[i].Target==seat)Remove(i);
        }
        void Return(int seat)
        {
            var b=Board;
            float best=float.NegativeInfinity;
            var g=Lanes[seat];
            Vector3 chosen=Level.Hub,goal=b.Mode==ArenaMode.Convoy?b.Cargo:
                b.Mode==ArenaMode.Reactor?FleetState.Node(b.ClosestNode(g.P.Pos)):Level.Hub;
            for(int n=0;n<Pads.Length;n++)
            {
                var pad=Pads[(seat+n)%Pads.Length];
                float score=-Abs(Distance(pad,goal)-85);
                for(int j=0;j<8;j++)if(b.Active(j) && seat!=j && Lanes[j].Down==0)
                {
                    var other=Lanes[j].P.Pos;
                    if(Distance(pad,other)<20)score-=1000;
                    if(!b.Friend(j,seat) && map.Visible(pad,other))score-=140;
                }
                if(score>best){best=score;chosen=pad;}
            }
            var focus=g.Map.Guide(chosen,goal);
            g.SpawnDuel(chosen,Distance(chosen,focus)<1?Level.Dock:focus);
        }

        // Same 20-degree lock cone on the host and the predicting pilot.
        public static bool Lock(Pilot p,Vector3 pos,Level map,ref float best)
        {
            var d=pos-p.Pos;
            if(d.LengthSquared()>=160*160)return false;
            float aim=Vector3.Dot(Unit(d),p.Forward);
            if(aim<=best || !map.Visible(p.Pos,pos))return false;
            best=aim;return true;
        }
        void Attack(int i,Command c)
        {
            var b=Board;var g=Lanes[i];var p=g.P;
            bool salvo=c.Salvo && g.Reload==0 && p.Missiles>=3 && b.Count<=b.Shots.Length-3;
            if(!g.Fired && !salvo)return;
            float best=Cos(20*Deg),dist=map.Ray(p.Pos,p.Forward,500);
            int target=-1,hit=-1;
            for(int j=0;j<8;j++)if(b.Active(j) && !b.Friend(i,j) && Lanes[j].Down==0)
            {
                Vector3 pos=Lanes[j].P.Pos;
                float t=Hit(p.Pos,p.Forward,pos,Pilot.Radius);
                if(t<dist){dist=t;hit=j;}
                if(salvo && Lanes[j].Guard==0 && Lock(p,pos,map,ref best))target=j;
            }
            if(g.Fired)
            {
                if(b.Mode==ArenaMode.Reactor && b.Team(i)==0)
                    for(int k=0;k<3;k++)if(b.Health[k]>0 && (k!=2 || b.Exposed))
                    {
                        float t=Hit(p.Pos,p.Forward,FleetState.Node(k),k==2?Level.CoreRadius:4);
                        if(t<=dist && t<=85){hit=k+8;dist=t;}
                    }
                g.LaserEnd=p.Pos+p.Forward*dist;
                if(hit>=8)
                {
                    int node=hit-8;
                    int dealt=Math.Min(Laser.Damage,b.Health[node]-blows[node]);
                    if(dealt>0){blows[node]+=dealt;b.Hits[i]++;b.Contribution[i]+=dealt;}
                }
                else if(hit>=0)damage[hit,i]+=Laser.Damage;
            }
            if(target<0)return;
            g.Guard=0;g.Reload=DuelRound.Refill;p.Missiles-=3;
            for(int j=-1;j<=1;j++)
                b.Shots[b.Count++]=new DuelMissile{Owner=i,Target=target,Offset=j*PI*2/3,
                    Position=p.Pos,Direction=Unit(p.Forward+p.Right*(j*.22f)+p.Up*.08f)};
        }
        void Remove(int i)=>Board.Shots[i]=Board.Shots[--Board.Count];
        void Seek()
        {
            var b=Board;
            for(int k=b.Count-1;k>=0;k--)
            {
                ref var shot=ref b.Shots[k];
                int j=shot.Target;
                var target=Lanes[j];
                var next=shot.Seek(target.P.Pos);
                if(target.Down>0 || returned[j] || shot.Age>720 || !map.Visible(shot.Position,next)){Remove(k);continue;}
                var start=shot.Position-previous[j];
                var sweep=next-target.P.Pos-start;
                var near=Sat(-Vector3.Dot(start,sweep)/Max(.000001f,sweep.LengthSquared()));
                if((start+sweep*near).LengthSquared()>3.3f*3.3f){shot.Position=next;continue;}
                damage[j,shot.Owner]+=15;Remove(k);
            }
        }
        void Resolve(int j)
        {
            var b=Board;var g=Lanes[j];
            if(g.Down>0 || g.Guard>0)return;
            int total=0,killer=-1,largest=0;
            for(int i=0;i<8;i++)if(damage[j,i]>0)
            {
                total+=damage[j,i];b.Hits[i]++;
                if(damage[j,i]>largest){largest=damage[j,i];killer=i;}
            }
            if(total==0)return;
            var p=g.P;
            float shield=Min(total,p.Shield);p.Shield-=shield;
            p.Armor=Max(0,p.Armor-total+shield);
            if(p.Armor>0)return;
            Lanes[killer].Kills=++b.Kills[killer];b.Deaths[j]++;
            g.Down=DuelRound.Respawn;g.Beam=0;g.HasLock=false;
            p.Velocity=p.Angular=Vector3.Zero;p.Boosting=false;
        }
        void Convoy()
        {
            var b=Board;var point=b.Cargo;
            int close=0;
            for(int i=0;i<8;i++)if(b.Active(i) && Lanes[i].Down==0)
            {
                Vector3 pos=Lanes[i].P.Pos;
                float range=b.Team(i)==0?FleetState.EscortRange:FleetState.StopRange;
                if(Distance(pos,point)<=range && map.Visible(pos,point))close|=1<<i;
            }
            b.Blocked=(close&b.Blue)!=0;b.Escorted=(close&~b.Blue)!=0;
            if(b.Escorted && !b.Blocked)b.Travel=Min(FleetState.Road,b.Travel+FleetState.Speed/120f);
            for(int i=0;i<8;i++)if((close&(1<<i))!=0 && b.Escorted && (b.Team(i)==1)==b.Blocked)b.Contribution[i]++;
        }
        public void Advance(Command[] commands)
        {
            var b=Board;
            if(b.Result!=0)return;
            b.Tick++;
            Array.Clear(damage,0,damage.Length);Array.Clear(blows,0,3);
            for(int i=0;i<8;i++)if(b.Active(i))
            {
                var g=Lanes[i];previous[i]=g.P.Pos;
                returned[i]=g.Down==1;
                g.Step(commands[i]);
                if(returned[i])Return(i);
            }
            for(int i=0;i<8;i++)if(b.Active(i) && !returned[i] && Lanes[i].Down==0)Attack(i,commands[i]);
            Seek();
            for(int i=0;i<8;i++)if(b.Active(i))Resolve(i);
            for(int i=0;i<3;i++)b.Health[i]=Math.Max(0,b.Health[i]-blows[i]);
            if(b.Mode==ArenaMode.Convoy)Convoy();
            b.Decide();
        }
    }
}

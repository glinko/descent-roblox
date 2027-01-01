using System;
using System.IO;
using System.Numerics;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        internal bool Paired { get; private set; }
        internal static Sortie Lane(int hull,int seat,bool duel=false,bool rift=false)
        {
            if(duel)
            {
                var game=new Sortie(Hull.All[hull],Activity.Deathmatch,null,true);
                game.SpawnDuel(seat==0?-V.Z*23:V.Z*23,Level.Hub);
                return game;
            }
            var race=new Sortie(Hull.All[hull],Activity.Racing,null,true,rift?Region.Rift:Region.Circuit);
            race.P.Pos+=V.X*(seat==0?-4:4);
            race.Hint=race.Map.Guide(race.P.Pos,race.Goal);
            return race;
        }

        internal void ResetTo(in FlightPose a,int tick)
        {
            if(!Paired)throw new InvalidOperationException();
            if(IsDuel)
            {
                Ticks=tick;
                a.Apply(P);
                a.Fight.Restore(this);
                return;
            }
            Ticks=tick; Gate=a.Gate; Score=100*Gate;
            State=Gate==Map.Gates.Count?Phase.Won:Phase.Race;
            a.Apply(P);
            Hint=Map.Guide(P.Pos,Goal); Inspect();
            ToastTime=Pulse=0;
        }
    }

    // An acknowledgement also carries the integrator state. Replaying only movement
    // after this checkpoint retains mouse smoothing and boost hysteresis.
    internal struct FlightPose
    {
        public Vector3 Position,Velocity,Angular,Filter;
        public Quaternion Facing;
        public float Battery;
        public int Gate;
        public CombatState Fight;
        public bool Boost;
        public FlightPose(Sortie r)
        {
            var p=r.P;
            Position=p.Pos; Velocity=p.Velocity; Angular=p.Angular; Filter=p.filtered;
            Facing=p.Rotation; Battery=p.Battery; Boost=p.Boosting; Gate=r.Gate;
            Fight=r.IsDuel?new CombatState(r):default;
        }
        public void Apply(Pilot p)
        {
            p.Pos=Position; p.Rotation=Facing; p.Velocity=Velocity; p.Angular=Angular;
            p.filtered=Filter; p.Battery=Battery; p.Boosting=Boost;
        }
        public bool Matches(in FlightPose a) => Fight.Same(a.Fight) && Gate==a.Gate && Boost==a.Boost &&
            Vector3.DistanceSquared(Position,a.Position)<.0001f && Vector3.DistanceSquared(Velocity,a.Velocity)<.0001f &&
            Vector3.DistanceSquared(Angular,a.Angular)<1e-7f && Vector3.DistanceSquared(Filter,a.Filter)<1e-7f &&
            MathF.Abs(Battery-a.Battery)<.00001f && MathF.Abs(Quaternion.Dot(Facing,a.Facing))>.999999f;
        public void Write(BinaryWriter w,bool duel=false,bool rift=false)
        {
            void Vec(Vector3 v){ w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
            Vec(Position);Vec(Velocity);Vec(Angular);Vec(Filter);
            w.Write(Facing.X);w.Write(Facing.Y);w.Write(Facing.Z);w.Write(Facing.W);
            w.Write(Battery);w.Write(Boost);w.Write((byte)Gate);
            if(duel)Fight.Write(w);
        }
        static float Number(BinaryReader r,float limit)
        {
            float n=r.ReadSingle();
            if(!(n>=-limit && n<=limit))throw new InvalidDataException("Invalid flight data");
            return n;
        }
        public static FlightPose Read(BinaryReader r,int gates,bool duel=false,bool rift=false,int maxKills=DuelRound.Goal)
        {
            Vector3 Vec(float limit)=>new Vector3(Number(r,limit),Number(r,limit),Number(r,limit));
            var a=new FlightPose{Position=Vec(600),Velocity=Vec(110),Angular=Vec(4),Filter=Vec(4),
                Facing=new Quaternion(Number(r,1.01f),Number(r,1.01f),Number(r,1.01f),Number(r,1.01f)),
                Battery=Number(r,1),Boost=r.ReadBoolean(),Gate=r.ReadByte()};
            if(a.Gate>gates || a.Battery<0 || MathF.Abs(a.Facing.LengthSquared()-1)>.001f)
                throw new InvalidDataException("Invalid racer");
            if(duel)a.Fight=CombatState.Read(r,maxKills);
            return a;
        }
        internal static Command Check(Command c)
        {
            float Bound(float n,float limit)
            {
                if(!(n>=-limit && n<=limit)) throw new InvalidDataException("Invalid controls");
                return n;
            }
            Bound(c.Move.X,1.001f);Bound(c.Move.Y,1.001f);Bound(c.Move.Z,1.001f);
            Bound(c.Roll,1);Bound(c.Look.X,4);Bound(c.Look.Y,4);
            var look=V.Limit(new Vector3(c.Look,0),.05f);
            c.Look=new Vector2(look.X,look.Y);
            c.Repair=false;
            return c;
        }
        public static void WriteInput(BinaryWriter w,Command c)
        {
            w.Write(c.Move.X);w.Write(c.Move.Y);w.Write(c.Move.Z);
            w.Write(c.Roll);w.Write(c.Look.X);w.Write(c.Look.Y);
            w.Write(c.Boost);w.Write(c.Brake);
            w.Write(c.Fire);w.Write(c.Salvo);
        }
        public static Command ReadInput(BinaryReader r)=>Check(new Command{
            Move=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),Roll=r.ReadSingle(),
            Look=new Vector2(r.ReadSingle(),r.ReadSingle()),Boost=r.ReadBoolean(),Brake=r.ReadBoolean(),
            Fire=r.ReadBoolean(),Salvo=r.ReadBoolean()});
    }

    // Each side predicts immediately. The referee on the host advances one matched
    // pair of inputs at a time, including both crossings on the deciding tick.
    internal sealed class PairMatch
    {
        public const int Limit=3*60*120, Capacity=512;
        readonly Sortie[] lanes;
        readonly Command[,] inputs=new Command[2,Capacity];
        readonly int[] received=new int[2];
        public int Tick {get;private set;}
        public int Result {get;private set;} // 0 running, 1/2 seat winner, 3 dead heat, 4 timeout
        public readonly DuelRound Fight;
        public PairMatch(int host,int guest,bool duel=false,bool rift=false)
        {
            lanes=new[]{Sortie.Lane(host,0,duel,rift),Sortie.Lane(guest,1,duel,rift)};
            if(duel)Fight=new DuelRound(lanes);
        }
        public FlightPose State(int seat)=>new FlightPose(lanes[seat]);
        public void Add(int seat,int tick,Command c)
        {
            if(tick!=received[seat]+1 || tick-Tick>=Capacity)
                throw new InvalidDataException("Out of sequence");
            inputs[seat,tick%Capacity]=FlightPose.Check(c);received[seat]=tick;
        }
        public bool Advance()
        {
            if(Result!=0 || Tick>=received[0] || Tick>=received[1])return false;
            Tick++;
            if(Fight!=null)
            {
                Result=Fight.Advance(Tick,inputs[0,Tick%Capacity],inputs[1,Tick%Capacity]);
                return true;
            }
            for(int i=0;i<2;i++)lanes[i].Step(inputs[i,Tick%Capacity]);
            Result=(lanes[0].Ended?1:0)+(lanes[1].Ended?2:0);
            if(Result==0 && Tick>=Limit)Result=4;
            return true;
        }
    }

    internal sealed class Prediction
    {
        const int Size=PairMatch.Capacity;
        readonly FlightPose[] history=new FlightPose[Size];
        readonly Command[] controls=new Command[Size];
        public readonly Sortie Local;
        public int Tick {get;private set;}
        public int Confirmed {get;private set;}
        public int Corrections {get;private set;}
        public Prediction(int hull,int seat,bool duel=false,bool rift=false){Local=Sortie.Lane(hull,seat,duel,rift);}
        public void Step(Command c)
        {
            if(Tick-Confirmed>=Size-1)throw new InvalidDataException("Lost synchronisation");
            Tick++;
            controls[Tick%Size]=c;Local.Step(c);
            history[Tick%Size]=new FlightPose(Local);
        }
        public void Commit(int tick,in FlightPose state,bool final)
        {
            if(tick<=Confirmed || tick>Tick || tick>PairMatch.Limit)throw new InvalidDataException("Invalid acknowledgement");
            Confirmed=tick;
            if(final){Local.ResetTo(state,tick); Tick=tick; return;}
            if(state.Matches(history[tick%Size]))return;
            Corrections++;
            var sound=Local.Audio;Local.Audio=null;
            Local.ResetTo(state,tick);
            for(int i=tick+1;i<=Tick;i++)
            {
                Local.Step(controls[i%Size]);
                history[i%Size]=new FlightPose(Local);
            }
            Local.Audio=sound;
        }
    }
}

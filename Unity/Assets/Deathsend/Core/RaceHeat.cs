using System;
using System.IO;
using System.Numerics;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        internal bool Paired { get; private set; }
        internal static Sortie Lane(int hull,int seat)
        {
            var race=new Sortie(Hull.All[hull],Activity.Racing,null){Paired=true};
            race.P.Pos+=V.X*(seat==0?-4:4);
            race.Hint=race.Map.Guide(race.P.Pos,race.Goal);
            return race;
        }

        internal void ResetTo(in RacePose a,int tick)
        {
            if(!Paired)throw new InvalidOperationException();
            Ticks=tick; Gate=a.Gate; Score=100*Gate;
            State=Gate==Map.Gates.Count?Phase.Won:Phase.Race;
            a.Apply(P);
            Hint=Map.Guide(P.Pos,Goal); Inspect();
            ToastTime=Pulse=0;
        }
    }

    // An acknowledgement also carries the integrator state. Replaying only movement
    // after this checkpoint retains mouse smoothing and boost hysteresis.
    internal struct RacePose
    {
        public Vector3 Position,Velocity,Angular,Filter;
        public Quaternion Facing;
        public float Battery;
        public int Gate;
        public bool Boost;
        public RacePose(Sortie r)
        {
            var p=r.P;
            Position=p.Pos; Velocity=p.Velocity; Angular=p.Angular; Filter=p.filtered;
            Facing=p.Rotation; Battery=p.Battery; Boost=p.Boosting; Gate=r.Gate;
        }
        public void Apply(Pilot p)
        {
            p.Pos=Position; p.Rotation=Facing; p.Velocity=Velocity; p.Angular=Angular;
            p.filtered=Filter; p.Battery=Battery; p.Boosting=Boost;
        }
        public bool Matches(in RacePose a) => Gate==a.Gate && Boost==a.Boost &&
            Vector3.DistanceSquared(Position,a.Position)<.0001f && Vector3.DistanceSquared(Velocity,a.Velocity)<.0001f &&
            Vector3.DistanceSquared(Angular,a.Angular)<1e-7f && Vector3.DistanceSquared(Filter,a.Filter)<1e-7f &&
            MathF.Abs(Battery-a.Battery)<.00001f && MathF.Abs(Quaternion.Dot(Facing,a.Facing))>.999999f;
        public void Write(BinaryWriter w)
        {
            void Vec(Vector3 v){ w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
            Vec(Position);Vec(Velocity);Vec(Angular);Vec(Filter);
            w.Write(Facing.X);w.Write(Facing.Y);w.Write(Facing.Z);w.Write(Facing.W);
            w.Write(Battery);w.Write(Boost);w.Write((byte)Gate);
        }
        static float Number(BinaryReader r,float limit)
        {
            float n=r.ReadSingle();
            if(!(n>=-limit && n<=limit))throw new InvalidDataException("Invalid flight data");
            return n;
        }
        public static RacePose Read(BinaryReader r,int gates)
        {
            Vector3 Vec(float limit)=>new Vector3(Number(r,limit),Number(r,limit),Number(r,limit));
            var a=new RacePose{Position=Vec(600),Velocity=Vec(110),Angular=Vec(4),Filter=Vec(4),
                Facing=new Quaternion(Number(r,1.01f),Number(r,1.01f),Number(r,1.01f),Number(r,1.01f)),
                Battery=Number(r,1),Boost=r.ReadBoolean(),Gate=r.ReadByte()};
            if(a.Gate>gates || a.Battery<0 || MathF.Abs(a.Facing.LengthSquared()-1)>.001f)
                throw new InvalidDataException("Invalid racer");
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
            c.Salvo=c.Repair=c.Fire=false;
            return c;
        }
        public static void WriteInput(BinaryWriter w,Command c)
        {
            w.Write(c.Move.X);w.Write(c.Move.Y);w.Write(c.Move.Z);
            w.Write(c.Roll);w.Write(c.Look.X);w.Write(c.Look.Y);
            w.Write(c.Boost);w.Write(c.Brake);
        }
        public static Command ReadInput(BinaryReader r)=>Check(new Command{
            Move=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),Roll=r.ReadSingle(),
            Look=new Vector2(r.ReadSingle(),r.ReadSingle()),Boost=r.ReadBoolean(),Brake=r.ReadBoolean()});
    }

    // Each side predicts immediately. The referee on the host advances one matched
    // pair of inputs at a time, including both crossings on the deciding tick.
    internal sealed class RaceHeat
    {
        public const int Limit=3*60*120, Capacity=512;
        readonly Sortie[] lanes;
        readonly Command[,] inputs=new Command[2,Capacity];
        readonly int[] received=new int[2];
        public int Tick {get;private set;}
        public int Result {get;private set;} // 0 running, 1/2 seat winner, 3 dead heat, 4 timeout
        public RaceHeat(int host,int guest) {lanes=new[]{Sortie.Lane(host,0),Sortie.Lane(guest,1)};}
        public RacePose State(int seat)=>new RacePose(lanes[seat]);
        public void Add(int seat,int tick,Command c)
        {
            if(tick!=received[seat]+1 || tick-Tick>=Capacity)
                throw new InvalidDataException("Out of sequence");
            inputs[seat,tick%Capacity]=RacePose.Check(c);received[seat]=tick;
        }
        public bool Advance()
        {
            if(Result!=0 || Tick>=received[0] || Tick>=received[1])return false;
            Tick++;
            for(int i=0;i<2;i++)lanes[i].Step(inputs[i,Tick%Capacity]);
            Result=(lanes[0].Ended?1:0)+(lanes[1].Ended?2:0);
            if(Result==0 && Tick>=Limit)Result=4;
            return true;
        }
    }

    internal sealed class Prediction
    {
        const int Size=RaceHeat.Capacity;
        readonly RacePose[] history=new RacePose[Size];
        readonly Command[] controls=new Command[Size];
        public readonly Sortie Local;
        public int Tick {get;private set;}
        public int Confirmed {get;private set;}
        public int Corrections {get;private set;}
        public Prediction(int hull,int seat){Local=Sortie.Lane(hull,seat);}
        public void Step(Command c)
        {
            if(Tick-Confirmed>=Size-1)throw new InvalidDataException("Lost synchronisation");
            Tick++;
            controls[Tick%Size]=c;Local.Step(c);
            history[Tick%Size]=new RacePose(Local);
        }
        public void Commit(int tick,in RacePose state,bool final)
        {
            if(tick<=Confirmed || tick>Tick || tick>RaceHeat.Limit)throw new InvalidDataException("Invalid acknowledgement");
            Confirmed=tick;
            if(final){Local.ResetTo(state,tick); Tick=tick; return;}
            if(state.Matches(history[tick%Size]))return;
            Corrections++;
            var sound=Local.Audio;Local.Audio=null;
            Local.ResetTo(state,tick);
            for(int i=tick+1;i<=Tick;i++)
            {
                Local.Step(controls[i%Size]);
                history[i%Size]=new RacePose(Local);
            }
            Local.Audio=sound;
        }
    }
}

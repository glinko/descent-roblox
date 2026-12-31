using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3 QuietDock=At(0,0,-12), ForkShaft=At(0,-5,0),
            Underpass=At(5,-5,0), Rise=At(5,-5,12), ReturnArch=At(0,0,12),
            Lookout=At(0,0,20), CasePoint=Lookout+20*Z;
        public const float Pane=430;
        // The observation gallery beyond the sealed end face has no traversable cells.
        void CarveQuiet()
        {
            Room(0,0,-12);Room(0,0,0);Room(0,0,6);Room(0,0,12);
            Path(N(0,0,-12),N(0,0,0),N(0,0,6),N(0,0,12),N(0,0,18),N(0,0,20));
            Path(N(0,0,0),N(0,-5,0),N(5,-5,0),N(5,-5,12),N(0,-5,12),N(0,0,12));
            Room(5,-5,6);
            Box(-2,-2,18,2,2,21);
        }
        static string QuietArea(Vector3 p)=>p.Z>349?"SILENCE   /   УЗЕЛ СВЯЗИ":p.Y< -31?"SILENCE   /   НИЖНЯЯ ШАХТА":
            p.Z< -32?"SILENCE   /   ПРЕДДВЕРИЕ":p.Z<31?"SILENCE   /   РАЗВИЛКА":"SILENCE   /   ГАЛЕРЕЯ";
    }

    public sealed partial class Continuity
    {
        // The parcel belongs to the story archive. It never occupies a paid cargo slot.
        public int QuietRecord {get;private set;}
        public bool HasParcel=>QuietRecord==2;
        internal bool SaveQuiet(int step)=>QuietRecord>=step || Commit(()=>QuietRecord=step);
    }

    public sealed partial class Sortie
    {
        public bool Silent=>Kind==Activity.Silence;
        public bool Below {get;private set;}
        public bool AtGlass {get;private set;}
        public bool QuietWriteFailed {get;private set;}
        public bool CanSelectShaft=>Silent && !AtGlass && P.Pos.Y>=-30 && P.Pos.Z<31;
        public bool ShowCourse=>!Silent || (AtGlass
            ? ParcelReady?!NearCase:!BreakingAway && (!InCircle || !FacingPane)
            : PingAge<4.5f || P.Pos.Z>305);
        public int Pulses {get;private set;}
        int pingAt=-10000;
        public Vector3 Buoy {get;private set;}
        public float PingAge=>(Ticks-pingAt)*StepSeconds;
        public float PingWait=>Max(0,2.5f-PingAge);
        public const float WaveSpeed=96, WaveLimit=220;
        public bool InSound(Vector3 point)
        {
            float r=Distance(Buoy,point);
            return Pulses>0 && r<=WaveLimit && r<=PingAge*WaveSpeed && PingAge-r/WaveSpeed<4.5f;
        }
        public string QuietLabel=>ParcelReady?"ГРУЗ":AtGlass?(InCircle?"СТЕКЛО":"УЗЕЛ"):CanSelectShaft && Below?"ВНИЗ":"СВЯЗЬ";
        public string QuietObjective=>QuietWriteFailed?"F   Повторить запись":ParcelReady?
            (NearCase?"F   Заберите контейнер":"Подлетите к контейнеру"):
            BreakingAway?"Сигнал меняет курс":AtGlass?(AtRest?"Удерживайте позицию":InCircle?(FacingPane?"X   Замрите у стекла":"Смотрите на стекло"):"Войдите в кольцо у стекла"):
            Pulses==0?"F   Подайте импульс":P.Pos.Z< -36?"Летите к развилке":CanSelectShaft?
            (Below?"Уходите вниз у маяка":"Пройдите верхний тоннель"):P.Pos.Y< -32?"Следуйте по насечкам":"Найдите узел связи";
        public Vector3 QuietGoal
        {
            get
            {
                if(ParcelReady)return Level.CasePoint;
                if(AtGlass && InCircle && !FacingPane)return P.Pos+Z*12;
                if(CanSelectShaft && Below)return Level.ForkShaft;
                if(Below && P.Pos.Y< -30 && P.Pos.Z<218)return Level.Rise;
                return Level.Lookout;
            }
        }
        public bool NearCase=>ParcelReady && WithinReach(Level.CasePoint,9);
        public bool InCircle=>Distance(P.Pos,Level.Lookout)<13;
        public bool FacingPane=>Vector3.Dot(P.Forward,Z)>.72f;
        public bool AtRest=>InCircle && FacingPane && P.Velocity.LengthSquared()<4 && P.Angular.LengthSquared()<.04f;
        public int GlassTick {get;private set;}
        void SelectShaft()
        {
            if(!CanSelectShaft)return;
            Below=!Below; Hint=Map.Guide(P.Pos,Goal);
        }
        void StartQuiet()
        {
            State=Phase.Contract;
            Map=new Level(Region.Silence);
            AtGlass=Profile.QuietRecord==1;
            P.Pos=Checkpoint=AtGlass?Level.Lookout-Z*38:Level.QuietDock;
            tape=new Reflection[EchoDelay];
            for(int i=0;i<tape.Length;i++)tape[i]=new Reflection(P);
            ReflectionPose=tape[0];
            if(!AtGlass)
            {
                Watch=new Target(Actor.Watcher,Level.At(0,0,6),245,3.4f);
                Targets.Add(Watch);
            }
        }
        void StepQuiet(Command cmd)
        {
            if(cmd.Repair && !QuietWriteFailed && !AtGlass && PingWait<=0)
            {
                Buoy=P.Pos;pingAt=Ticks;Pulses++;Audio?.Invoke(Cue.Fork);
            }
            if(!AtGlass && P.Pos.Y< -30 && P.Pos.Z<55)Below=true;
            if(!AtGlass && P.Pos.Z>30 && P.Pos.Y>=-30)Below=false;
            if(!AtGlass && P.Pos.Z>=350 && Pulses>0)
            {
                AtGlass=true;GlassTick=Ticks;Checkpoint=Level.Lookout-Z*38;Shots.Clear();Targets.Clear();
                Watch=null;QuietWriteFailed=!Profile.SaveQuiet(1);
                Audio?.Invoke(Cue.Crown);
            }
            if(!AtGlass)StepWatcher();
            else if(!BreakingAway)
            {
                restTicks=AtRest?restTicks+1:0;
                if(restTicks>=EchoDelay+84)
                {
                    disconnect=Ticks;
                    Audio?.Invoke(Cue.Answer);
                }
            }
            if(!BreakingAway)
            {
                int slot=(Ticks-1)%EchoDelay;
                ReflectionPose=tape[slot];
                tape[slot]=new Reflection(P);
            }
            if(BreakingAway && Ticks-disconnect==Departure)
            {
                Burst(Level.CasePoint,0xaf84ff,48,16);
                Audio?.Invoke(Cue.Spiral);
            }
        }
        void AdvanceQuiet(bool interact)
        {
            if(!interact)return;
            if(NearCase)
            {
                QuietWriteFailed=!Profile.SaveQuiet(2);
                if(!QuietWriteFailed){State=Phase.Won;Audio?.Invoke(Cue.System);}
            }
            else if(QuietWriteFailed)QuietWriteFailed=!Profile.SaveQuiet(1);
        }

        // Playback consumes the sample before overwriting it, exactly 360 simulation ticks later.
        public const int EchoDelay=360, Departure=330;
        public readonly struct Reflection
        {
            public readonly Vector3 Pos,Velocity;
            public readonly Quaternion Attitude;
            public Reflection(Pilot p){Pos=p.Pos;Velocity=p.Velocity;Attitude=p.Rotation;}
        }
        Reflection[] tape;
        int restTicks,disconnect;
        public Reflection ReflectionPose {get;private set;}
        public float Coupled=>Sat(restTicks/(float)(EchoDelay+84));
        public bool BreakingAway=>disconnect>0;
        public float BreakAge=>BreakingAway?(Ticks-disconnect)*StepSeconds:0;
        public bool ParcelReady=>BreakingAway && Ticks-disconnect>=Departure;
        public static readonly Vector3 FarGate=Level.Lookout+X*43+Y*15+Z*61;
        Vector3 EchoOrigin=>ReflectionPose.Pos+Z*54+X*13+Y*4;
        public Vector3 CopyPosition
        {
            get
            {
                var start=EchoOrigin;
                float k=Sat((BreakAge-.72f)/2);
                return Vector3.Lerp(start,FarGate,k*k);
            }
        }
        public Quaternion CopyRotation=>BreakingAway?Quaternion.Slerp(ReflectionPose.Attitude,
            Face(FarGate-EchoOrigin),Sat(BreakAge/.72f)):ReflectionPose.Attitude;
        public bool CopyVisible=>AtGlass && ReflectionPose.Pos.Z>=379 && !ParcelReady;
    }
}

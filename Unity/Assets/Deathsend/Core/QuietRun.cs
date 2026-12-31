using System;
using System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    public struct RunRecord
    {
        public int Ticks,Damage;
        public bool Alert,Bypass,UsedLift;
    }

    public sealed partial class Sortie
    {
        int drillLoad;
        Level detour;
        RunRecord record;
        public RunRecord Run=>record;
        public bool Drill=>Kind==Activity.Haul;
        public bool RunSite=>Map.World==Region.Hollow && Map.Lift && (Drill || Escorting || Kind==Activity.Campaign);
        public bool LoadedRun=>RunSite && Hold>0 && !Ended;
        public bool Sleeping=>RunSite && !Run.Alert;
        public int LiftLength {get;private set;}
        public int QuietLength {get;private set;}
        // The bypass is a guidance overlay. The physical lift stays open to both ships and fire.
        public bool CanBypass=>LoadedRun && detour.Cells.Contains(Cell.At(P.Pos));
        public Level Guidance=>LoadedRun && record.Bypass && CanBypass?detour:Map;

        internal Level Alternate=>Guidance==detour?Map:detour;

        void StartDrill(int cargo)
        {
            State=Phase.Contract;
            Map=new Level(Region.Hollow,Profile?.Seed??17,true);
            drillLoad=cargo<1?P.Ship.Hold:Math.Min(cargo,P.Ship.Hold);
            P.Pos=Checkpoint=Level.Mine;
            PrepareRun();
            BeginReturn();
            P.Rotation=Face(Hint-P.Pos);
        }
        void PrepareRun()
        {
            detour=new Level(Region.Hollow,Map.Seed);
            LiftLength=Map.Trace(Level.Mine,Level.Origin);
            QuietLength=detour.Trace(Level.Mine,Level.Origin);
            // A reserve pair waits behind the bend at the lower end of the shaft.
            Spawn(GuardRole.Flanker,Level.Spindle+X*24,Level.Spindle-X*18,Level.Spindle+Y*24);
            Spawn(GuardRole.Warden,Level.Spindle+Y*12-X*13);
            Supplies.Add(new Supply(Level.Spindle-Y*10){Used=Kind==Activity.Campaign && Profile.CacheTaken});
            if(record.Alert)Dispatch();
        }
        void BeginReturn()
        {
            record.Bypass=true;
            Hint=Guidance.Guide(P.Pos,Goal);
            Say("Кварц на борту   /   M — сравнить пути");
        }
        public void SetBypass(bool quiet)
        {
            if(!LoadedRun)return;
            if(quiet && !CanBypass){Say("Выйдите из кольца датчика");return;}
            record.Bypass=quiet;
            Hint=Guidance.Guide(P.Pos,Goal);
            Say(quiet?"Обход   /   В стороне от датчика":"Подъёмник   /   Впереди датчик");
        }
        void Dispatch()
        {
            var at=Level.Spindle+Y*53;
            foreach(var t in Targets)
                if(t.Alive && t.Guard.Available)
                    t.Guard.Respond(new Sighting(at,Vector3.Zero,Level.Sill,Ticks),false,default);
        }
        internal void WakePatrol(bool sensor)
        {
            if(!Sleeping)return;
            record.Alert=true;
            if(sensor)Dispatch();
            Audio?.Invoke(Cue.Radio);
        }
        void CheckDetector(Vector3 before)
        {
            record.Ticks++;
            // Test the swept segment, including a full Aether jump. A long trip
            // through the other gallery at this Z is outside the sensor aperture.
            if(record.UsedLift || (!InSensor(before,P.Pos) && !(Escorting && InSensor(previousCourier,Courier))))return;
            record.UsedLift=true;record.Bypass=false;
            WakePatrol(true);
            Hint=Map.Guide(P.Pos,Goal);
            Say(Escorting?"Тревога   /   Отвлеките охрану огнём":"Датчик   /   Охрана у выхода");
            if(!Drill && !Suspend())Say(Profile.Status);
        }
        static bool InSensor(Vector3 before,Vector3 after)
        {
            var delta=after-before;
            var along=Sat(Vector3.Dot(Level.Sill-before,delta)/MathF.Max(.0001f,delta.LengthSquared()));
            Vector3 local=before+delta*along-Level.Sill;
            return MathF.Abs(local.Z)<=7 && MathF.Abs(local.X)<=10 && MathF.Abs(local.Y)<=10;
        }
    }
}

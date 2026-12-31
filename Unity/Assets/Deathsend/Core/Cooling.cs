using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public enum GridPower { Off, Main, Dock }

    public sealed partial class Continuity
    {
        public const int ServicePoints=20;
        public GridPower Power {get;private set;}
        public string GridName=>Power==GridPower.Dock?"Ремонтный док":Power==GridPower.Main?"Магистраль":"Без питания";
        internal bool RoutePower(GridPower line)=>
            (line==GridPower.Dock || line==GridPower.Main) && (Power==line || Commit(()=>Power=line));
    }

    public sealed partial class Level
    {
        public static readonly Vector3 DryDock=At(-11,0,-11), Leak=At(-11,0,11),
            Pump=At(0,-4,11), Elbow=At(-11,-4,11), Inlet=At(-11,0,0);
        public bool DockOnline {get;private set;}
        public bool MainOnline {get;private set;}
        internal void SupplyRing(GridPower line)
        {
            Room(-11,0,11);
            DockOnline=line==GridPower.Dock;
            MainOnline=line==GridPower.Main;
            if(MainOnline)Path(N(-11,0,-6),N(-11,0,0),N(-11,0,11));
        }
        internal void OpenFreightLine()
        {
            MainOnline=true;
            // A second door to the portal without the observatory climb.
            Path(N(-8,0,-9),N(-8,0,6));
        }
    }

    public sealed partial class Sortie
    {
        public const int CoolingSeconds=90, RepairDrones=3, PrimeTicks=240;
        public bool Cooling=>Kind==Activity.Cooling;
        public bool LeakFound {get;private set;}
        public GridPower Feed {get;private set;}
        public bool PowerReady=>Cooling && priming==PrimeTicks;
        public bool InSocket=>Distance(P.Pos,Level.Pump)<10;
        public float Charge=>priming/(float)PrimeTicks;
        public bool Burnout=>Cooling && LeakFound && !PowerReady && Remaining<=0;
        public float Temperature=>PowerReady?.18f:!LeakFound?.4f:.4f+.6f*(1-Remaining/CoolingSeconds);
        public int Scalds {get;private set;}
        public int DockRepair {get;private set;}
        public bool FullThrust=>Map.MainOnline && Map.World==Region.Nexus && Hold>0 &&
            Abs(P.Pos.Z-Level.Portal.Z)<10 && Abs(P.Pos.Y)<10 && Abs(P.Pos.X)<=170;
        int priming,scaldUntil;
        public const int JetCount=3;
        public static Vector3 Jet(int i)=>Level.At(-9+4*i,-4,11);
        public static Vector3 JetAxis(int i)=>i==1?-Z:Y;
        // The same phase drives the warning lights, visible jet and hit volume.
        public float SteamPhase(int i)=>((Ticks+i*163)%480)/480f;
        public float Steam(int i)
        {
            if(!Cooling || !LeakFound || PowerReady)return 0;
            float phase=SteamPhase(i);
            return Sat(Min((phase-.43f)*13,(.93f-phase)*13));
        }

        public string CoolingObjective=>!LeakFound?"Найдите разрыв трубы":
            Kills<RepairDrones?$"Сбейте дронов   {Kills} / {RepairDrones}":
            !InSocket?"Войдите в кольцо насоса":!PowerReady?"Удерживайте позицию":"Подайте питание   /   F";
        public string CoolingMarker=>!LeakFound?"УТЕЧКА":Kills<RepairDrones?"ДРОН":"НАСОС";
        public Vector3 CoolingGoal
        {
            get
            {
                if(!LeakFound)return Level.Leak;
                var spot=Level.Pump;
                float nearest=float.MaxValue;
                foreach(var t in Targets)if(t.Alive)
                {
                    float range=Distance(t.Pos,P.Pos);
                    if(!Map.Visible(P.Pos,t.Pos))range+=300;
                    if(range<nearest){spot=t.Pos;nearest=range;}
                }
                return spot;
            }
        }

        void ConfigureSector()
        {
            if(Cooling)Map=new Level();
            Map.SupplyRing(Profile?.Power??GridPower.Off);
        }

        void StartCooling()
        {
            State=Phase.Contract;
            P.Pos=Checkpoint=Level.DryDock;
            P.Rotation=Face(Map.Guide(P.Pos,Level.Leak)-P.Pos);
            Feed=Map.DockOnline?GridPower.Dock:GridPower.Main;
            Supplies.Add(new Supply(Level.Elbow+X*10));
            Supplies.Add(new Supply(Level.Radiator+Z*9,true));
            Say("Сухой док   /   Утечка на дальнем кольце");
        }

        void SwitchFeed()
        {
            if(Ended)return;
            Feed=Feed==GridPower.Main?GridPower.Dock:GridPower.Main;
            Audio?.Invoke(Cue.Radio);
        }

        void ServiceBay()
        {
            if(DockRepair!=0 || Distance(P.Pos,Level.DryDock)>=11 || P.Armor>=P.Ship.Armor)return;
            DockRepair=Math.Min(Continuity.ServicePoints,P.Ship.Armor-(int)Floor(P.Armor));
            P.Armor=Min(P.Ship.Armor,P.Armor+DockRepair);
            Say($"Док   /   +{DockRepair} брони");
            Burst(P.Pos,0x74ffd5,24,12);
            Audio?.Invoke(Cue.Shield);
        }

        void HotPipes()
        {
            if(Ticks<scaldUntil)return;
            for(int i=0;i<JetCount;i++)
            {
                float jet=Steam(i);
                if(jet<=0)continue;
                Vector3 axis=JetAxis(i),delta=P.Pos-Jet(i);
                float depth=Vector3.Dot(axis,delta);
                if(depth< -12 || depth>14*jet-9+Pilot.Radius || (delta-axis*depth).Length()>Pilot.Radius+1.5f)continue;
                scaldUntil=Ticks+120;Scalds++;
                float loss=Using(Ability.Plates)?3:12;
                float shield=Min(loss,P.Shield);
                P.Shield-=shield;P.Armor=Max(0,P.Armor-loss+shield);
                Hurt=.28f;
                Audio?.Invoke(shield>0?Cue.Shield:Cue.Hull);
                Say("Выброс пара   /   Уходите вбок");
                Burst(P.Pos,0xff9c45,16,11);
                return;
            }
        }

        void AdvanceCooling(bool confirm)
        {
            if(!LeakFound)
            {
                if(Distance(P.Pos,Level.Leak)>10)return;
                LeakFound=true;deadline=Ticks+CoolingSeconds*120;
                Checkpoint=Level.Leak;
                Spawn(GuardRole.Hunter,Level.Leak-Y*32,Level.Leak,Level.Elbow);
                Spawn(GuardRole.Flanker,Level.Elbow+X*14,Level.Elbow,Level.Leak-Y*24);
                Spawn(GuardRole.Hunter,Level.Pump-X*40,Level.Pump,Level.Pump-X*84);
                Burst(Level.Leak-X*9,0xffb159,28,14);
                Audio?.Invoke(Cue.Radio);
                Hint=Map.Guide(P.Pos,Goal);
                Say("Пробой! Ремонтные дроны атакуют");
                return;
            }
            if(!PowerReady)
            {
                HotPipes();
                if(P.Armor<=0 || Burnout){State=Phase.Lost;return;}
                if(Kills!=RepairDrones || !InSocket){priming=0;return;}
                if(++priming==PrimeTicks)
                {
                    Audio?.Invoke(Cue.Shield);
                    Say("Насос запущен. Выберите линию");
                    Burst(Level.Pump,0x64f8e0,34,12);
                }
                return; // An early or held F must never spend the charge.
            }
            if(!confirm)return;
            if(!InSocket){Say("Вернитесь в кольцо насоса");return;}
            if(Profile==null || !Profile.RoutePower(Feed))
            {
                Say("Ошибка записи. Проверьте диск и жмите F");
                return;
            }
            State=Phase.Won;
            Audio?.Invoke(Cue.Shield);
        }
    }
}

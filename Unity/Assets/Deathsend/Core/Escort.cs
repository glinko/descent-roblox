using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        public const int CourierMax=110;
        public const float CourierRadius=2.3f;
        public bool Escorting=>Kind==Activity.Escort;
        public bool Practice {get;private set;}
        public string Callsign {get;private set;}
        public EscortLeg Leg=>pair.Leg;
        public WingOrder Order=>pair.Order;
        public bool HasQuartz=>pair.Loaded;
        public int CourierHP=>pair.Integrity;
        public Vector3 Courier=>pair.CourierPos;
        public Quaternion CourierRotation {get;private set;}
        public Vector3 CourierVelocity=>wingSpeed;
        public float CourierFlash {get;private set;}
        public float Separation=>Distance(P.Pos,Courier);
        public bool Holding=>Order!=WingOrder.Follow;
        public bool AtGate=>Distance(P.Pos,Rendezvous)<8;
        public bool PairReady=>AtGate && Distance(Courier,Rendezvous)<14;
        public string OrderText=>Order==WingOrder.Sensor?"У ДАТЧИКА":Holding?"ЖДУ":"ЗА ВАМИ";
        public string EscortBeacon=>Leg==EscortLeg.Mine?"КВАРЦ":Leg==EscortLeg.Deliver?"GENESIS":"ПОРТАЛ";
        Vector3 Rendezvous=>Leg==EscortLeg.Depart?Level.Portal:Leg==EscortLeg.Mine?Level.Mine:
            Leg==EscortLeg.Return?Level.Origin:Level.Genesis;
        string EscortObjective=>Order==WingOrder.Sensor?"Отвлеките патруль  /  1 — вести":
            AtGate && !PairReady?Holding?"1 — позовите транспорт":"Дождитесь напарника":
            Leg==EscortLeg.Depart?Holding?"1 — позовите напарника":"Вместе в портал HOLLOW":
            Leg==EscortLeg.Mine?"К жиле кварца вдвоём":
            Leg==EscortLeg.Return?"Прикройте груз до портала":"Сдайте груз вдвоём в Genesis";

        EscortSave pair;
        Level.Navigator wingRoute;
        Vector3 wingSpeed,previousCourier,wingPoint;
        bool needsSave;
        int retrySave;

        void StartEscort()
        {
            State=Phase.Contract;
            Practice=Profile==null || !Profile.EscortAvailable;
            Callsign=Practice?"SIM-01":"DS-"+Profile.Child;
            if(!Practice && Profile.Escort.Active)
            {
                pair=Profile.Escort;
                if(Hull.All[pair.Model]!=P.Ship)throw new InvalidOperationException("Resume with the assigned escort hull");
                Ticks=pair.Elapsed;nextSystem=Ticks+pair.Wait;
                P.Armor=pair.Armor;P.Shield=pair.Shield;P.Missiles=pair.Ammo;
                record=pair.Route;
                EscortRegion();
                Say(Callsign+"   /   Связь восстановлена");
                return;
            }
            pair=new EscortSave{Model=Array.IndexOf(Hull.All,P.Ship),Leg=EscortLeg.Depart,Order=WingOrder.Wait,
                Integrity=CourierMax,PilotPos=Level.Origin,CourierPos=Level.Origin+Z*13+X*6};
            EscortRegion();
            Say(Callsign+"   /   Мой первый рейс. Веди!");
            needsSave=true;
        }

        void EscortRegion()
        {
            Map=new Level(pair.Underground?Region.Hollow:Region.Nexus,Profile?.Seed??17,true);
            ClearEffects();ResetRadio();wake=null;
            Targets.Clear();Shots.Clear();Supplies.Clear();Lock=null;
            Array.Clear(Sparks,0,Sparks.Length);
            if(pair.Underground)
            {
                PrepareRun();
                Supplies[0].Used=pair.Cache;
                for(int i=0;i<Targets.Count;i++)if((pair.Defeated&(1<<i))!=0)Targets[i].Hp=0;
            }
            P.Pos=Checkpoint=pair.PilotPos;P.Velocity=P.Angular=Vector3.Zero;
            Hint=Guidance.Guide(P.Pos,Goal);
            P.Rotation=Distance(P.Pos,Hint)>.1f?Face(Hint-P.Pos):Quaternion.Identity;
            wingRoute=new Level.Navigator();
            wingSpeed=Vector3.Zero;wingPoint=previousCourier=Courier;
            CourierRotation=P.Rotation;Pulse=.8f;Beam=0;
        }

        bool SavePair()
        {
            if(Practice || Ended || P.Armor<=0 || CourierHP==0)return true;
            if(pair.Underground)
            {
                for(int i=0;i<Targets.Count;i++)if(!Targets[i].Alive)pair.Defeated|=1<<i;
                pair.Cache=Supplies[0].Used;
            }
            pair.Armor=(int)Ceiling(P.Armor);pair.Shield=(int)P.Shield;pair.Ammo=P.Missiles;
            pair.Wait=Cooldown;pair.Elapsed=Ticks;pair.Route=record;pair.PilotPos=P.Pos;
            needsSave=false;
            return Profile.StorePair(pair);
        }

        // The pilot and escort each own their route field. The quiet branch also
        // applies if the pilot is already across the shaft when the courier starts.
        void PlanWing()
        {
            var path=LoadedRun && Run.Bypass && detour.Cells.Contains(Cell.At(Courier)) &&
                detour.Cells.Contains(Cell.At(P.Pos))?detour:Map;
            var goal=AtGate?Rendezvous:P.Pos;
            if(Separation<24 && (AtGate || P.Velocity.LengthSquared()<225))
            {
                var beside=goal+P.Right*6.5f+P.Forward*3;
                if(path.IsClear(beside,CourierRadius) && path.ClearLine(goal,beside))goal=beside;
            }
            wingPoint=path.Guide(Courier,goal,wingRoute);
        }

        void FlyCourier(WingOrder command)
        {
            CourierFlash=Max(0,CourierFlash-StepSeconds);
            previousCourier=Courier;
            if(command==WingOrder.Follow || command==WingOrder.Wait)
            {
                if(command==WingOrder.Follow && Order==WingOrder.Sensor)pair.Released=true;
                // A manual wait at the detector must not silently clear its latch.
                if(command!=WingOrder.Wait || Order!=WingOrder.Sensor)pair.Order=command;
                Say(Callsign+(Holding?"   /   Держу позицию":"   /   Иду за тобой"));
                Audio?.Invoke(Cue.Radio);
                needsSave=true;
            }
            if(!Holding && (Ticks%6==0 || command==WingOrder.Follow))PlanWing();
            var local=Courier-Level.Sill;
            if(LoadedRun && !pair.Released && !Holding && Abs(local.X)<11 && Abs(local.Y)<11 &&
                Abs(local.Z)<33 && local.Z*(wingPoint.Z-Courier.Z)<0)
            {
                pair.Order=WingOrder.Sensor;needsSave=true;
                Say(Callsign+"   /   Датчик! Жду сигнала");
                Audio?.Invoke(Cue.Radio);
            }
            float speed=(HasQuartz?41:49)*(RunSite?.86f:1);
            var desired=Holding?Vector3.Zero:Limit((wingPoint-Courier)*4,speed);
            wingSpeed+=Limit(desired-wingSpeed,185*StepSeconds);
            Map.Move(ref pair.CourierPos,ref wingSpeed,CourierRadius,StepSeconds);
            if(wingSpeed.LengthSquared()>4)
                CourierRotation=Quaternion.Slerp(CourierRotation,Face(wingSpeed),.065f);
        }

        void DamageCourier(int damage,Vector3 at)
        {
            if(CourierFlash<=0){Audio?.Invoke(Cue.Hull);Say(Callsign+"   /   По мне стреляют!");}
            pair.Integrity=Math.Max(0,CourierHP-damage);CourierFlash=.46f;
            Burst(at,0x64ffd1,10,9);
        }

        void LoseEscort()
        {
            if(!Practice && Profile.Escort.Active && !Profile.ClosePair(false))Say(Profile.Status);
            State=Phase.Lost;
            Burst(CourierHP==0?Courier:P.Pos,0xff8648,65,19);
            Audio?.Invoke(Cue.Hull);
        }

        void AdvanceEscort()
        {
            if(Ticks<retrySave)return;
            if(needsSave || Ticks%600==0 || PairReady)
            {
                if(!SavePair()){Say(Profile.Status);needsSave=true;retrySave=Ticks+240;return;}
            }
            if(!PairReady)return;
            if(Leg==EscortLeg.Deliver)
            {
                if(!Practice && !Profile.ClosePair(true)){Say(Profile.Status);retrySave=Ticks+240;return;}
                Payout=Practice?0:Continuity.EscortFee;
                State=Phase.Won;Audio?.Invoke(Cue.Hit);
                return;
            }
            if(Leg==EscortLeg.Mine)
            {
                pair.Leg=EscortLeg.Return;
                BeginReturn();
                Say(Callsign+"   /   Гружусь. Выбирай путь на M");
                Burst(Courier,0x66ffcf,32,10);
            }
            else
            {
                bool enter=Leg==EscortLeg.Depart;
                pair.Leg=enter?EscortLeg.Mine:EscortLeg.Deliver;
                pair.PilotPos=enter?Level.Origin+Z*12:Level.Portal+X*12;
                pair.CourierPos=pair.PilotPos+(enter?X*6+Z*8:X*8-Z*6);
                EscortRegion();
                Say(enter?"HOLLOW   /   Ведите транспорт к кварцу":"NEXUS   /   Вдвоём к Genesis");
            }
            Audio?.Invoke(Cue.Shield);
            if(!SavePair()){needsSave=true;Say(Profile.Status);retrySave=Ticks+240;}
        }
    }
}

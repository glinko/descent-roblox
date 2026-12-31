using System;
using System.Numerics;

namespace Deathsend
{
    public enum EscortLeg { None, Depart, Mine, Return, Deliver, Complete }
    public enum WingOrder { None, Follow, Wait, Sensor, Attack, Scout, Protect, Operate }

    // This is a separate pair of Genesis loan craft. An ordinary freight ticket may
    // remain suspended throughout. Only the final credit shares the campaign ledger.
    public struct EscortSave
    {
        public EscortLeg Leg;
        public WingOrder Order;
        public Vector3 PilotPos,CourierPos;
        public int Model,Armor,Shield,Ammo,Integrity,Wait,Elapsed,Defeated;
        public bool Cache,Released;
        public RunRecord Route;
        public bool Active=>Leg>=EscortLeg.Depart && Leg<=EscortLeg.Deliver;
        public bool Present=>Leg!=EscortLeg.None;
        public bool Loaded=>Leg==EscortLeg.Return || Leg==EscortLeg.Deliver;
        public bool Underground=>Leg==EscortLeg.Mine || Leg==EscortLeg.Return;
        internal const int Size=19;
        // Millimetres with an offset keep the existing unsigned profile fields.
        static int Pack(float f)=>500000+(int)MathF.Round(f*1000);
        static Vector3 Unpack(int[] a,int n)=>new Vector3(a[n]-500000,a[n+1]-500000,a[n+2]-500000)*.001f;
        internal int[] Encode()=>!Present?Array.Empty<int>():new[]{
            (int)Leg,(int)Order,Model,Armor,Shield,Ammo,Integrity,Wait,Elapsed,Defeated,
            Pack(PilotPos.X),Pack(PilotPos.Y),Pack(PilotPos.Z),Pack(CourierPos.X),Pack(CourierPos.Y),Pack(CourierPos.Z),
            Route.Ticks,Route.Damage,(Cache?1:0)|(Released?2:0)|(Route.Alert?4:0)|(Route.Bypass?8:0)|(Route.UsedLift?16:0)};
        internal static EscortSave Decode(int[] a,int n)
        {
            if(n>=a.Length)return default;
            int flags=a[n+18];
            if(flags>31)return default;
            return new EscortSave{
                Leg=(EscortLeg)a[n],Order=(WingOrder)a[n+1],Model=a[n+2],Armor=a[n+3],Shield=a[n+4],
                Ammo=a[n+5],Integrity=a[n+6],Wait=a[n+7],Elapsed=a[n+8],Defeated=a[n+9],
                PilotPos=Unpack(a,n+10),CourierPos=Unpack(a,n+13),Cache=(flags&1)!=0,Released=(flags&2)!=0,
                Route=new RunRecord{Ticks=a[n+16],Damage=a[n+17],Alert=(flags&4)!=0,Bypass=(flags&8)!=0,UsedLift=(flags&16)!=0}};
        }
        internal bool Valid(int identity)
        {
            if(Leg==EscortLeg.Complete)return true;
            if(!Active || Model>=Hull.All.Length || Order<WingOrder.Follow || Order>WingOrder.Sensor ||
                Armor<1 || Armor>Hull.All[Model].Armor || Integrity<1 || Integrity>Sortie.CourierMax ||
                Shield>100 || Ammo>12 || Ammo%3!=0 || Defeated>3 || Wait>1440 || Elapsed>120*86400 ||
                Route.Ticks>Elapsed || Route.Damage>100000 || (Route.UsedLift && !Route.Alert) ||
                (Order==WingOrder.Sensor && (Leg!=EscortLeg.Return || Released)))return false;
            var level=new Level(Underground?Region.Hollow:Region.Nexus,1+identity%998,true);
            return level.IsClear(PilotPos,Pilot.Radius-.01f) && level.IsClear(CourierPos,Sortie.CourierRadius-.01f);
        }
    }

    public sealed partial class Continuity
    {
        public const int EscortFee=36;
        public EscortSave Escort {get;private set;}
        public bool EscortPaid=>Escort.Leg==EscortLeg.Complete;
        public bool EscortAvailable=>Child!=0 && !EscortPaid && !Fault;
        internal bool StorePair(EscortSave pair)
        {
            if(!EscortAvailable || !pair.Active)return false;
            return Escort.Equals(pair) || Commit(()=>Escort=pair);
        }
        internal bool ClosePair(bool delivered)
        {
            if(!EscortAvailable || !Escort.Active)return false;
            if(delivered && (Escort.Leg!=EscortLeg.Deliver || Escort.Armor<=0 || Escort.Integrity<=0 ||
                Vector3.Distance(Escort.PilotPos,Level.Genesis)>=8 ||
                Vector3.Distance(Escort.CourierPos,Level.Genesis)>=14))return false;
            return Commit(()=>{
                Escort=default;
                if(delivered){Escort=new EscortSave{Leg=EscortLeg.Complete};Bugs+=EscortFee;}
            });
        }
    }
}

using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        readonly int[] readyAt=new int[2];
        int veilUntil,echoUntil,wardUntil,mendUntil,trapUntil,unitIndex=-1;
        float fieldHP;
        Level kitWorld;
        public float TrapRange {get;private set;}
        public Vector3 TrapCenter {get;private set;}
        public Vector3 EchoCenter {get;private set;}
        public float EchoReach {get;private set;}
        public bool Scanning=>Ticks<echoUntil;
        public bool Snaring=>Ticks<trapUntil;
        public bool Hidden=>Ticks<veilUntil;
        public float FieldHP=>Ticks<wardUntil?fieldHP:0;
        public bool Healing=>Ticks<mendUntil;
        public Tool Device(int slot)
        {
            if(!SystemsEnabled || Profile==null)return Tool.None;
            if(unitIndex<0)unitIndex=Array.IndexOf(Hull.All,P.Ship);
            return unitIndex<0?Tool.None:Profile.Atlas.Slot(unitIndex,slot);
        }
        public int WaitKit(int slot)=>Math.Max(0,readyAt[slot]-Ticks);
        public int Working(Tool t)=>Math.Max(0,(t==Tool.Echo?echoUntil:t==Tool.Veil?veilUntil:
            t==Tool.Ward && FieldHP>0?wardUntil:t==Tool.Snare?trapUntil:t==Tool.Menders?mendUntil:0)-Ticks);
        public float Gravity(Vector3 p)=>Snaring && Vector3.DistanceSquared(p,TrapCenter)<TrapRange*TrapRange &&
            Map.Visible(TrapCenter,p)?.22f:1;
        public bool Mapped(Vector3 pos)=>Scanning && Vector3.DistanceSquared(EchoCenter,pos)<EchoReach*EchoReach;
        internal void RestoreKit()
        {
            if(Profile==null || !SystemsEnabled || Kind!=Activity.Campaign && !(Escorting && !Practice))return;
            for(int i=0;i<2;i++)readyAt[i]=Profile.Atlas.SavedDelay(Escorting,Escorting?Profile.Escort.Model+1:Ticket,i);
        }
        internal void SaveKit()
        {
            if(Profile==null || Kind!=Activity.Campaign && !(Escorting && !Practice))return;
            Profile.Atlas.CheckpointKit(Escorting,Escorting?Profile.Escort.Model+1:Ticket,
                Ended?0:WaitKit(0),Ended?0:WaitKit(1));
        }
        void TickKit(Command cmd)
        {
            if(kitWorld!=Map){kitWorld=Map;trapUntil=echoUntil=0;}
            if(cmd.SlotA)Engage(0);
            if(cmd.SlotB)Engage(1);
            if(Healing)
            {
                if(P.Armor>0 && (mendUntil-Ticks)%24==0)
                {
                    P.Armor=Min(P.Ship.Armor,P.Armor+1);
                    if(P.Armor>=P.Ship.Armor)mendUntil=0;
                }
            }
        }
        void Engage(int slot)
        {
            var tool=Device(slot);
            if(WaitKit(slot)>0 || tool==Tool.None)return;
            bool plus=Profile.Atlas.Upgrade(tool);
            switch(tool)
            {
                case Tool.Echo:
                    echoUntil=Ticks+840;EchoCenter=P.Pos;EchoReach=plus?260:160;
                    if(Sleeping)foreach(var t in Targets)if(t.Alive && Mapped(t.Pos)){WakePatrol(false);break;}
                    break;
                case Tool.Veil:
                    veilUntil=Ticks+(plus?1200:720);break;
                case Tool.Ward:
                    wardUntil=Ticks+1200;fieldHP=plus?95:60;break;
                case Tool.Jump:
                    float length=0;
                    for(int i=1;i<=(plus?84:56);i++)
                    {
                        if(!Map.IsClear(P.Pos+P.Forward*(i*.5f),Pilot.Radius+.05f))break;
                        length=i*.5f;
                    }
                    if(length<4){Say("Недостаточно места для телепорта");return;}
                    Burst(P.Pos,0xc089ff,19,10);P.Pos+=P.Forward*length;P.Velocity=Vector3.Zero;
                    break;
                case Tool.Menders:
                    if(P.Armor>=P.Ship.Armor && Fault==Failure.Sound){Say("Корпус цел");return;}
                    mendUntil=Ticks+(plus?50:30)*24;break;
                case Tool.Snare:
                    float d=Map.Ray(P.Pos,P.Forward,32);
                    TrapCenter=P.Pos+P.Forward*Max(0,d-1);TrapRange=plus?33:22;trapUntil=Ticks+960;break;
            }
            readyAt[slot]=Ticks+120*Devices.Delay(tool);
            Audio?.Invoke(Cue.System);Burst(P.Pos,0x79e8ff,12,6);
            Say(Devices.Name(tool)+(plus?"   II":""));
        }
    }
}

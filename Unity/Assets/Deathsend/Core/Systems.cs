using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public enum Ability { Radar, Claws, Surge, Decoy, Blink, Plates }

    public readonly struct SystemSpec
    {
        public readonly string Name,Help;
        public readonly int Duration,Cooldown;
        SystemSpec(string name,string help,int ticks,int seconds)
        {Name=name;Help=help;Duration=ticks;Cooldown=seconds*120;}
        static readonly SystemSpec[] Specs={
            new SystemSpec("РАДАР","Снимок до 185 м. Выдаёт позицию",360,9),
            new SystemSpec("ЗАХВАТЫ","Груз и обломки в радиусе 30 м",480,7),
            new SystemSpec("РЫВОК","Скорость +38% на 2 секунды",240,8),
            new SystemSpec("ЛОЖНЫЙ СЛЕД","Сбросьте след и уйдите за угол",360,8),
            new SystemSpec("СКАЧОК","Вперёд до 26 м по прямой",42,6),
            new SystemSpec("БРОНЕПЛИТЫ","Четверть урона на 3 секунды",360,12)
        };
        public static SystemSpec For(Hull hull)=>Specs[(int)hull.System];
    }

    public sealed partial class Sortie
    {
        public const float SonarRange=185, ClawRange=30;
        public bool SystemsEnabled=>!Paired && !Racing && !Ended;
        public SystemSpec Spec=>SystemSpec.For(P.Ship);
        int activeUntil,nextSystem;
        public int Cooldown=>Math.Max(0,nextSystem-Ticks);
        public int ActiveLeft=>Math.Max(0,activeUntil-Ticks);
        public bool Using(Ability which)=>P.Ship.System==which && ActiveLeft>0;
        public float Effect=>ActiveLeft/(float)Spec.Duration;
        public Vector3 Emission {get;private set;}
        public Vector3 DecoyPoint {get;private set;}
        public Vector3 DecoyHeading {get;private set;}
        public bool DecoyLive=>Using(Ability.Decoy);
        public bool Misled {get;private set;}
        internal void Followed()=>Misled=true;
        // The snapshots deliberately hold neither a Target nor its live position.
        public readonly struct Echo
        {
            public readonly GuardRole Role;
            public readonly Vector3 At;
            public readonly bool Alien;
            public readonly Actor Kind;
            public Echo(Target t){Kind=t.Type;Alien=t.Alien;Role=t.Guard?.Role??GuardRole.Warden;At=t.Pos;}
        }
        readonly Echo[] echoes=new Echo[12];
        int echoCount;
        public int EchoCount=>Using(Ability.Radar)?echoCount:0;
        public Echo EchoAt(int index)=>index>=0 && index<EchoCount ? echoes[index] : throw new ArgumentOutOfRangeException();
        void ClearEffects()
        {
            activeUntil=echoCount=0; Misled=false;
            Emission=DecoyPoint=DecoyHeading=Vector3.Zero;
        }
        internal bool WithinReach(Vector3 spot,float usual)
        {
            var distance=Distance(P.Pos,spot);
            return distance<usual || (Using(Ability.Claws) && distance<=ClawRange && Map.Visible(P.Pos,spot));
        }
        void Activate()
        {
            if(Cooldown>0)return;
            var source=P.Pos;
            if(P.Ship.System==Ability.Blink)
            {
                // Sweep the entire hull along the path. A short hop into a nearby
                // bulkhead costs nothing. Do not carry speed into the wall.
                float length=0;
                for(int i=1;i<=52;i++)
                {
                    var next=source+P.Forward*(i*.5f);
                    if(!Map.IsClear(next,Pilot.Radius+.05f))break;
                    length=i*.5f;
                }
                if(length<4){Say("Нет места для скачка");return;}
                P.Pos+=P.Forward*length;
                P.Velocity=Vector3.Zero;
                Burst(source,P.Ship.Tint,16,7);
            }
            Emission=source;
            nextSystem=Ticks+Spec.Cooldown;
            activeUntil=Ticks+Spec.Duration;
            switch(P.Ship.System)
            {
                case Ability.Radar:
                    echoCount=0;
                    foreach(var t in Targets)
                    {
                        if(!t.Alive || !t.Hostile || Distance(t.Pos,source)>SonarRange)continue;
                        // The HUD lists three contacts. Keep the nearest ones first, even
                        // when a late-spawned guard is closer than the original patrol.
                        int slot=echoCount;
                        while(slot>0 && Vector3.DistanceSquared(echoes[slot-1].At,source)>Vector3.DistanceSquared(t.Pos,source))
                        {
                            if(slot<echoes.Length)echoes[slot]=echoes[slot-1];
                            slot--;
                        }
                        if(slot<echoes.Length)echoes[slot]=new Echo(t);
                        if(echoCount<echoes.Length)echoCount++;
                        if(t.Guard==null || !t.Guard.Available)continue; // Keep pre-existing intercept orders.
                        t.Guard.Respond(new Sighting(source,Vector3.Zero,source,Ticks),false,default);
                    }
                    if(echoCount>0 && Sleeping)WakePatrol(false);
                    Say(echoCount==0?"Радар   /   Чисто":$"Эхо   {echoCount}    •    Позиция раскрыта");
                    break;
                case Ability.Decoy:
                    Misled=false;
                    DecoyPoint=source;
                    DecoyHeading=P.Velocity.LengthSquared()>25?Unit(P.Velocity):P.Forward;
                    Say("След запущен   /   Смените курс");
                    break;
            }
            Audio?.Invoke(Cue.System);
            Burst(P.Pos,P.Ship.Tint,10,12);
        }

        void AdvanceDecoy()
        {
            var next=DecoyPoint+DecoyHeading*(43*StepSeconds);
            // A stopped emitter remains on this side of a corner until its charge dies.
            if(Map.IsClear(next,.65f))DecoyPoint=next;
        }
    }
}

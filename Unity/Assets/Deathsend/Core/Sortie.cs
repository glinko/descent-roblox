using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public enum Phase { Explore, Relays, Reactor, Escape, Won, Lost, Contract, Race, Duel }
    public enum Cue { Laser, Hit, Shield, Hull, Radio, System, Fork, Crown, Spiral, Answer }
    public enum Actor { Relay, Drone, Sentry, Core, Listener, Reaper, Weaver, Mirror, Regent, Watcher, Stoker, Tick, Caster, Reclaimer, Dynamo, Coupler, Matrix }
    public sealed class Target
    {
        public Actor Type;
        public Vector3 Pos,Home;
        public float Radius,Hp,MaxHp,Flash;
        public Guard Guard;
        public bool Alive => Hp>0;
        public bool Alien => Type>=Actor.Listener;
        public bool Hostile => Alien || Type==Actor.Drone || Type==Actor.Sentry;
        public Target(Actor type,Vector3 pos,float hp,float r)
        {Type=type; Pos=Home=pos; MaxHp=Hp=hp; Radius=r;}
    }
    public struct Spark
    {
        public Vector3 Point,Velocity;
        public uint Color;
        public float Radius,Life,Total;
    }
    public sealed class Projectile
    {
        public Vector3 Pos,Velocity;
        public Target Lock;
        public float Age,Offset,Damage=14;
        public GuardRole Source;
    }
    public sealed class Supply
    {
        public Vector3 Pos;
        public bool Ammo,Used,Salvage;
        public Supply(Vector3 pos,bool ammo=false) {Pos=pos; Ammo=ammo;}
    }

    public sealed partial class Sortie
    {
        public const float StepSeconds=1f/120;
        public Level Map {get;private set;}
        public readonly Pilot P;
        public readonly List<Target> Targets=new List<Target>();
        public readonly List<Supply> Supplies=new List<Supply>();
        public readonly List<Projectile> Shots=new List<Projectile>();
        public readonly Spark[] Sparks=new Spark[180];
        public readonly Target A,B,Reactor;
        public Target Lock { get;private set; }
        public Phase State { get;private set; }
        public bool Ended => State==Phase.Won || State==Phase.Lost;
        public int Kills,Score;
        public bool Salvage, Carrying;
        public static readonly Vector3 Recorder=new Cell(1,3,3).Center;
        public void ToggleRoute()
        {
            if(Story){StoryRoute();return;}
            if(Silent){SelectShaft();return;}
            if(Prism){SwitchChoir();return;}
            if(Listening){TuneNext();return;}
            if(Cooling){SwitchFeed();return;}
            if(Shifting){ChooseShiftPath();return;}
            if(LoadedRun)
            {
                SetBypass(!Run.Bypass);
                return;
            }
            if(Free)
            {
                if(Ferry){Say("Ведите напарника к шлюзу");return;}
                waypoint=(waypoint+1)%sights.Length;
                Hint=Map.Guide(P.Pos,Goal);
                return;
            }
            if(State!=Phase.Escape || Carrying) return;
            Salvage=!Salvage;
            Hint=Map.Guide(P.Pos,Goal);
            Say(Salvage ? "Самописец в верхней галерее" : "Кратчайший путь к шлюзу");
        }
        public int Ticks { get;private set; }
        public float Time => Ticks*StepSeconds;
        int deadline,particle;
        public float Remaining => Max(0,(deadline-Ticks)*StepSeconds);
        public Vector3 Aim, LaserEnd, Hint, Checkpoint;
        public float Beam, Confirm, Hurt, ToastTime, SalvoDelay;
        public string Toast="";
        public Action<Cue> Audio;
        public readonly bool Free;
        readonly Random random=new Random(451);
        int waypoint;
        (Vector3 Point,string Label)[] sights;
        public Vector3 Goal => Ferry?HomeDock:Free?sights[waypoint].Point:Custom ? Destination : State==Phase.Won ? Level.Exit : State==Phase.Escape ? (Salvage ? Recorder : Level.Exit) : State==Phase.Reactor ? Level.Core-Z*15 :
            !A.Alive ? Level.RelayB : !B.Alive ? Level.RelayA :
            Distance(P.Pos,Level.RelayA)<=Distance(P.Pos,Level.RelayB) ? Level.RelayA : Level.RelayB;
        public string Objective => Ferry?"Доставьте образец к шлюзу":Custom ? Instruction : Free ? sights[waypoint].Label :
            State==Phase.Escape ? (Salvage?"Заберите самописец":"Вернитесь к шлюзу 01") : State==Phase.Reactor ? "Разрушьте ядро реактора" :
            "Отключите узлы огнём   "+((A.Alive?0:1)+(B.Alive?0:1))+" / 2";

        public Sortie(Hull ship,bool free) : this(ship,free?Activity.Explore:Activity.Meltdown,null) { }
        public Sortie(Hull ship,Activity activity,Continuity profile,bool paired=false,Region location=Region.Sector,int cargo=0)
        {
            Paired=paired;
            Kind=activity; Profile=profile; Free=activity==Activity.Explore;
            State=Free ? Phase.Explore : Phase.Relays;
            if(Free && location!=Region.Hollow && location!=Region.Nexus)location=Region.Sector;
            if(!Custom || Kind==Activity.Deathmatch)Map=new Level(Free?location:Region.Sector,Free?profile?.Seed??17:17,Free);
            P=new Pilot(ship,Level.Dock); Checkpoint=Level.Dock;
            A=new Target(Actor.Relay,Level.RelayA,140,3.8f);
            B=new Target(Actor.Relay,Level.RelayB,140,3.8f);
            Reactor=new Target(Actor.Core,Level.Core,420,Level.CoreRadius);
            if(Cooling || (Map?.World==Region.Sector && !Paired && Kind!=Activity.Deathmatch))
                ConfigureSector();
            if(Story)StartStory();
            else if(Silent)StartQuiet();
            else if(Prism)StartIris();
            else if(Listening)StartSignal();
            else if(Cooling)StartCooling();
            else if(Shifting || Sprint)StartShift();
            else if(Escorting)StartEscort();
            else if(Drill)StartDrill(cargo);
            else if(Custom) StartMode(location);
            else if(Free)
            {
                if(location!=Region.Sector)P.Pos=Checkpoint=Level.Origin;
                PrepareTour(location);
            }
            else
            {
                Targets.Add(A); Targets.Add(B); Targets.Add(Reactor);
                Spawn(GuardRole.Hunter,Level.Hub+X*9,Level.At(0,0,4),Level.Hub,Level.At(0,3,0));
                Spawn(GuardRole.Flanker,Level.RelayA+Z*11,Level.At(-11,0,0),Level.Radiator,Level.At(-11,0,0));
                Spawn(GuardRole.Warden,Level.RelayA-X*18+Y*9);
                Spawn(GuardRole.Hunter,Level.Cave+Z*7,Level.At(4,0,0),Level.Cave,Level.At(7,3,0));
                Spawn(GuardRole.Warden,Level.RelayB+X*13+Y*9);
                Spawn(GuardRole.Flanker,Level.RelayB-X*12-Z*10,Level.At(1,3,4),Level.RelayB-X*9,Level.At(7,0,4));
                Spawn(GuardRole.Warden,Level.Core-X*23-Y*6);
                Spawn(GuardRole.Hunter,Level.Core+X*15-Z*10,Level.At(5,-4,6),Level.At(7,-4,11),Level.At(7,-4,6));
                Supplies.Add(new Supply(Level.Hub-X*15));
                Supplies.Add(new Supply(Level.RelayA+X*12,true));
                Supplies.Add(new Supply(Level.Cave));
                Supplies.Add(new Supply(Level.RelayB-Y*12,true));
                Supplies.Add(new Supply(new Cell(0,-4,3).Center));
            }
            RestoreKit();StartPartner();
            Hint=Guidance.Guide(P.Pos,Goal);
            Inspect();
        }
        void Say(string text) {Toast=text; ToastTime=2;}
        public void ResetFlight()
        {
            if(Ended) return;
            ResetRadio();
            ClearEffects();
            wake?.Clear();
            P.Pos=Checkpoint; P.Rotation=Quaternion.Identity; P.Velocity=P.Angular=Vector3.Zero;
            if(!Ferry)StartPartner();
            Nearby=null;
            Say("Возврат к точке маршрута");
        }
        public void Burst(Vector3 at,uint color,int count,float speed)
        {
            for(int i=0;i<count;i++)
            {
                float life=.18f+(float)random.NextDouble()*.47f;
                Vector3 dir=Unit(new Vector3((float)random.NextDouble()-.5f,(float)random.NextDouble()-.5f,(float)random.NextDouble()-.5f));
                Sparks[particle++%Sparks.Length]=new Spark {Point=at,Velocity=dir*speed*(.3f+(float)random.NextDouble()),
                    Color=i%4==0 ? 0xfffbdfu : color,Life=life,Total=life,Radius=.08f+(float)random.NextDouble()*.24f};
            }
        }
        public void Step(Command cmd)
        {
            if(IsDuel){DuelStep(cmd);return;}
            if(BlastScene && !Ended){AdvanceBlast();return;}
            if(FinaleScene && !Ended){Ticks++;StepFinale();AdvanceFinale(cmd);return;}
            if(Story && !Ended && ShowingRecord){RunRecordScene(cmd);return;}
            if(Ended) return;
            Ticks++;
            const float dt=StepSeconds;
            Confirm-=dt; Beam-=dt; Hurt-=dt; ToastTime-=dt; SalvoDelay-=dt;
            var before=P.Pos;
            if(cmd.Activate && SystemsEnabled)Activate();
            if(SystemsEnabled)TickKit(cmd);
            ServiceModule(cmd);
            P.Step(Map,cmd,dt,Motor*Thrust*(Using(Ability.Surge)?1.38f:1));
            if(Story)StepStory(before,cmd);
            if(Ended || BlastScene)return;
            if(DecoyLive)AdvanceDecoy();
            if(Escorting)FlyCourier(cmd.Order);
            if(Partner){FlyFriend(cmd.Order);AssistPilot();}
            if(Free && Profile!=null)
            {
                VisitOutpost();
                SalvageRoom(cmd.Repair);
                if(cmd.Repair && Nearby==null && PortalNearby!=null)Transit(PortalNearby);
            }
            if(LoadedRun)CheckDetector(before);
            for(int i=0;i<Sparks.Length;i++) if(Sparks[i].Life>0) { Sparks[i].Life-=dt; Sparks[i].Point+=Sparks[i].Velocity*dt; }
            StepSecurity();
            if(Listening)StepListener();
            if(Silent)StepQuiet(cmd);
            if(Prism)StepIris();
            Target hit=Inspect();
            if(cmd.Scan || Analysing)ScanField(cmd.Scan);
            if(P.Gun.Step(cmd.Fire && !Racing, (!HotMetal && !Burnt) || Ticks%2==0))
            {
                if(Smelting)AddHeat(.017f);
                veilUntil=0;LaserEnd=Aim; Beam=.065f; Audio?.Invoke(Cue.Laser);
                if(hit!=null) Damage(hit,Laser.Damage,Aim);
                else Burst(Aim,0xffae53,5,6);
            }
            if(cmd.Salvo && SalvoDelay<=0 && !Racing)
            {
                if(P.Missiles<3) Say("Нет ракет");
                else if(Lock==null || !Lock.Alive) Say("Наведите прицел на цель");
                else
                {
                    veilUntil=0;P.Missiles-=3; SalvoDelay=2;
                    for(int i=-1;i<=1;i++) Shots.Add(new Projectile{Pos=P.Pos,Lock=Lock,Offset=i*PI*2/3,
                        Velocity=Unit(P.Forward+P.Right*(i*.22f)+P.Up*.08f)*72});
                    Audio?.Invoke(Cue.Shield);
                }
            }
            for(int i=Shots.Count-1;i>=0;i--) if(Advance(Shots[i])) Shots.RemoveAt(i);
            if(Prism && (HeartSilent || Guardian?.Alive==false))Shots.Clear();
            if(Escorting && (P.Armor<=0 || CourierHP<=0)){LoseEscort();return;}
            if(P.Armor<=0)
            {
                if(Kind==Activity.Campaign && !Profile.Recover(Ticket))Say(Profile.Status);
                State=Phase.Lost; return;
            }
            if(Custom) AdvanceMode(before,cmd);
            if(BlastScene)return;
            if(Map.DockOnline && !Ended)ServiceBay();
            foreach(var item in Supplies)
            {
                if(item.Used || !WithinReach(item.Pos,6)) continue;
                if(item.Salvage && !Using(Ability.Claws))continue;
                if(item.Ammo && P.Missiles<=9) { P.Missiles+=3; Say("+3 ракеты"); }
                else if(!item.Ammo && P.Shield<100) { P.Shield=Min(100,P.Shield+(item.Salvage?18:50)); Say(item.Salvage?"Утиль   /   Щит восстановлен":"Щит восстановлен"); }
                else continue;
                item.Used=true; Score+=25; Audio?.Invoke(Cue.Shield); Burst(item.Pos,0x44eadd,18,16);
            }
            if(State==Phase.Escape)
            {
                if(!Carrying && Distance(P.Pos,Recorder)<6)
                {
                    Carrying=true; Salvage=false; Hint=Map.Guide(P.Pos,Goal);
                    Say("Самописец на борту. К шлюзу!");
                    Audio?.Invoke(Cue.Hit); Burst(Recorder,0xffb05c,28,20);
                }
                if(Ticks>=deadline) State=Phase.Lost;
                else if(Distance(P.Pos,Level.Exit)<8) { State=Phase.Won; Score+=300+(int)Remaining*10+(Carrying?750:0); }
            }
            if(!Ended && Ticks%8==0)
            {
                var point=Goal;
                if(Racing && Vector3.Dot(P.Pos-point,Map.Directions[Gate])>=0)point-=Map.Directions[Gate]*12;
                Hint=Orbit?WindGuide(point):Guidance.Guide(P.Pos,point);
            }
        }

        Target Inspect()
        {
            Vector3 dir=P.Forward;
            float dist=Map.Ray(P.Pos,dir,500,false);
            Target first=null; Lock=null;
            float best=Cos(20*Deg);
            foreach(var t in Targets)
            {
                if(!t.Alive) continue;
                float contact=Hit(P.Pos,dir,t.Pos,t.Radius);
                if(contact<dist) { dist=contact; first=t; }
                Vector3 delta=t.Pos-P.Pos;
                float dot=Vector3.Dot(Unit(delta),dir);
                if((!Blind || delta.LengthSquared()<32*32) && (!Maker || !Insulated(t)) && (!Prism || !Protected(t)) && dot>best && delta.LengthSquared()<(Raid?BatteryRange*BatteryRange:160*160) && (t!=Reactor || State==Phase.Reactor) && Map.Visible(P.Pos,t.Pos,t!=Reactor))
                { Lock=t; best=dot; }
            }
            if(Map.World==Region.Sector && (Free || !Reactor.Alive || Custom))
            {
                float coreHit=Hit(P.Pos,dir,Level.Core,Level.CoreRadius);
                if(coreHit<dist) { dist=coreHit; first=null; }
            }
            Aim=P.Pos+dir*dist;
            return first;
        }
        void Damage(Target t,float damage,Vector3 at)
        {
            if(Raid && Distance(P.Pos,t.Pos)>BatteryRange){Say("Подойдите к батарее на 155 м");Burst(at,0xa294ff,5,7);return;}
            if(t==Reactor && State!=Phase.Reactor) {Say("Защита активна. Отключите узлы");return;}
            if(Maker && Insulated(t)){Say("Защита   /   Подойдите на 85 м");Burst(at,0xffa541,6,9);return;}
            if(Prism && Protected(t)){Burst(at,0xaa80ff,5,7);return;}
            if(t.Type==Actor.Listener && !CoreOpen){Burst(at,0xa0bdff,4,8);return;}
            t.Guard?.Hit(this,t);
            float previous=t.Hp;
            t.Hp=Max(0,t.Hp-damage); t.Flash=.095f; Confirm=.13f;
            if(Prism)IrisHit(t,previous);
            if(Smelting && !t.Alive)ScrapHeat(t);
            Audio?.Invoke(Cue.Hit);
            Burst(at,0xff853e,t.Alive?7:48,t.Alive?11:28);
            if(t.Alive) return;
            if(t.Hostile)
            {
                Kills++; Score+=100;
                if(P.Ship.System==Ability.Claws)Supplies.Add(new Supply(t.Pos){Salvage=true});
            }
            else if(t==Reactor)
            {
                Audio?.Invoke(Cue.Hull);
                Burst(Level.Core-Z*7,0xff922b,74,41);
                deadline=Ticks+45*120; State=Phase.Escape; Score+=500;
                Spawn(GuardRole.Warden,new Cell(2,3,3).Center+Y*3);
                Spawn(GuardRole.Hunter,Level.At(0,3,1),Level.Hub,Level.At(0,0,5));
                Checkpoint=Level.Core-Z*17;
                Say("Реактор разрушен. К шлюзу!");
            }
            else
            {
                Score+=200; Checkpoint=t.Pos;
                if(!A.Alive && !B.Alive) {State=Phase.Reactor;Say("Защита реактора отключена");}
                else Say("Узел отключён");
            }
        }
        void HurtPilot(float raw,Vector3 next)
        {
            float damage=Using(Ability.Plates)?Ceiling(raw*.25f):raw;
            if(FieldHP>0)
            {
                float used=Min(damage,FieldHP);
                damage-=used;fieldHP-=used;Burst(next,0x75faff,9,7);
                if(damage<=0){Audio?.Invoke(Cue.Shield);return;}
            }
            float shield=Min(damage,P.Shield);
            DamageModule(damage-shield);
            P.Shield-=shield; P.Armor=Max(0,P.Armor-(damage-shield));
            if(LoadedRun)record.Damage+=(int)damage;
            Hurt=.28f; Audio?.Invoke(shield>0?Cue.Shield:Cue.Hull);
            Burst(next,shield>0?0x48ccffu:0xff5c38u,10,8);
        }
        bool Advance(Projectile shot)
        {
            shot.Age+=StepSeconds;
            if(shot.Age>6 || (shot.Lock!=null && !shot.Lock.Alive)) return true;
            Vector3 dir=Unit(shot.Velocity);
            if(shot.Lock!=null && shot.Lock.Alive)
            {
                Vector3 delta=shot.Lock.Pos-shot.Pos;
                Vector3 perp=Unit(Vector3.Cross(dir,Abs(dir.Y)>.9f?X:Y));
                float u=shot.Offset+shot.Age*9;
                Vector3 desired=Unit(delta+(perp*Sin(u)+Vector3.Cross(dir,perp)*Cos(u))*Min(1.65f,delta.Length()*.09f));
                dir=Unit(dir+Limit(desired-dir,110*Deg*StepSeconds)); shot.Velocity=dir*72;
            }
            Vector3 next=shot.Pos+shot.Velocity*(shot.Lock==null?Gravity(shot.Pos):1)*StepSeconds;
            bool rocket=shot.Lock!=null;
            if(!Map.Visible(shot.Pos,next,!rocket || shot.Lock!=Reactor))
            {Burst(next,0xff8855,6,8);return true;}
            if(rocket && shot.Lock.Alive && Distance(next,shot.Lock.Pos)<=shot.Lock.Radius+.3f)
            { Damage(shot.Lock,15,next); return true; }
            if(!rocket && Distance(next,P.Pos)<Pilot.Radius+.38f)
            {
                if(Smelting && shot.Source==GuardRole.Warden)AddHeat(.13f);
                HurtPilot(shot.Damage,next);
                return true;
            }
            if(!rocket && Escorting && Distance(next,Courier)<CourierRadius+.38f)
            { DamageCourier((int)shot.Damage,next);return true; }
            shot.Pos=next;
            return false;
        }
    }
}

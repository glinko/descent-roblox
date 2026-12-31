using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        public readonly Activity Kind;
        public readonly Continuity Profile;
        public int Ticket {get;private set;}
        public int Gate {get;private set;}
        public int Payout {get;private set;}
        public int Job {get;private set;}
        public bool Survey {get;private set;}
        public bool Secured=>Survey && Map.World==Region.Hollow && Hold==0 && Targets.Count>0 && Targets[0].Alive;
        public int Par=>Map.World==Region.Rift?Continuity.RiftLimit:Continuity.RaceLimit;
        public Vector3 Deposit=>Survey?Level.Lens:Level.Mine;
        Vector3 Delivery=>Job==0?Level.Receiver:Job==1?Level.Portal:Survey?Level.Foundry:Level.Genesis;
        public int DirectMeters {get;private set;}
        public int DetourMeters {get;private set;}
        public int SavedMeters=>DetourMeters-DirectMeters;
        public float Pulse, Repairing;
        public bool Custom=>Story || Silent || Prism || Listening || Cooling || Shifting || Sprint || Escorting || Drill || Kind==Activity.Racing || Kind==Activity.Campaign || Kind==Activity.Deathmatch;
        public int Hold=>Escorting?(HasQuartz?1:0):Drill?drillLoad:Kind==Activity.Campaign ? Profile.Cargo : 0;
        public float Thrust=>Listening || Shifting || Sprint?.76f:Escorting?(RunSite?.76f:1):Drill?.76f/(1+.048f*Hold):Kind!=Activity.Campaign || !Profile.Active?1:
            Profile.Throttle(Profile.Busy,FullThrust?0:Hold,Map.World==Region.Hollow);
        public bool CanReserve=>Kind==Activity.Campaign && Profile.Active && Job>=2 && Hold==0 && Profile.Returning==0 && Profile.Capacity>1;
        public void CycleLoad()
        {
            if(!CanReserve)return;
            if(Profile.Reserve(Ticket,Profile.Booked%Profile.Capacity+1))
            {
                var speed=Round(P.Ship.Speed*Profile.Throttle(Profile.Busy,Profile.Booked,true));
                Say($"HOLLOW   {speed} м/с   •   +{Profile.Quote(Profile.Booked)} жучков");
            }
            else Say(Profile.Status);
        }
        public const int CombatTargets=4;
        public bool Trial=>Kind==Activity.Racing || Kind==Activity.Deathmatch;
        public string Instruction
        {
            get
            {
                if(Story)return StoryObjective;
                if(Silent)return QuietObjective;
                if(Prism)return IrisObjective;
                if(Listening)return SignalObjective;
                if(Cooling)return CoolingObjective;
                if(Shifting)return ShiftObjective;
                if(Racing)return $"Ворота   {Gate} / {Map.Gates.Count}";
                if(Escorting)return EscortObjective;
                if(Drill)return "Доставьте кварц к порталу";
                if(IsDuel)return $"До {DuelRound.Goal} уничтожений";
                if(Kind==Activity.Deathmatch)return $"Уничтожьте охрану   {Kills} / {CombatTargets}";
                if(Profile.Returning>0 || State==Phase.Won)return "Вернитесь в ангар";
                if(Profile.Away)return Hold>0?"К порталу NEXUS":!Survey?"Извлеките кварц":Secured?"Сбейте фланкера призмы":"Заберите призму";
                if(Hold==0)return Job<2?"Заберите груз":"Войдите в HOLLOW";
                return Job==0?"Доставьте привод":Job==1?"Запитайте портал":Survey?"Доставьте в литейную":"К платформе Genesis";
            }
        }
        public string Beacon=>Story?StoryMarker:Silent?QuietLabel:Prism?IrisBeacon:Listening?SignalMarker:Cooling?CoolingMarker:Shifting?ShiftMarker:Escorting?EscortBeacon:Drill?"ПОРТАЛ":Kind==Activity.Deathmatch?"ЦЕЛЬ":Racing?"ВОРОТА":
            Profile.Returning>0?"ДОК":Profile.Away?(Hold>0?"ПОРТАЛ":Secured?"ОХРАНА":Survey?"ПРИЗМА":"КВАРЦ"):Hold==0?(Job<2?"ГРУЗ":"ПОРТАЛ"):
            Job==0?"ПРИВОД":Job==1?"ПОРТАЛ":Survey?"ЛИТЕЙНАЯ":"GENESIS";
        Vector3 Destination
        {
            get
            {
                if(Story)return StoryGoal;
                if(Silent)return QuietGoal;
                if(Prism)return IrisGoal;
                if(Listening)return SignalGoal;
                if(Cooling)return CoolingGoal;
                if(Shifting)return ShiftGoal;
                if(Escorting)return Rendezvous;
                if(Drill)return Level.Origin;
                if(Racing)return Map.Gates[Math.Min(Gate,Map.Gates.Count-1)];
                if(Kind==Activity.Deathmatch)
                {
                    float best=float.MaxValue;var chosen=Level.Hub;
                    // A marker on an unseen ambusher would expose the pocket through the map.
                    foreach(var t in Targets)if(t.Alive)
                    {
                        if(t.Guard.Cutting && !Map.Visible(P.Pos,t.Pos))
                        {
                            if(best==float.MaxValue)chosen=t.Guard.Assigned.Exit;
                            continue;
                        }
                        float range=Distance(t.Pos,P.Pos);
                        if(range<best){best=range;chosen=t.Pos;}
                    }
                    return chosen;
                }
                if(Profile.Returning!=0 || State==Phase.Won)return Level.Origin;
                if(Secured && !Targets[0].Guard.Cutting && Distance(Targets[0].Pos,Deposit)>30)return Targets[0].Pos;
                if(Profile.Away)return Hold>0?Level.Origin:Deposit;
                if(Hold==0)return Job<2?Level.Freight:Level.Portal;
                return Delivery;
            }
        }
        void StartMode(Region location)
        {
            if(Kind==Activity.Racing)
            {
                State=Phase.Race; Map=new Level(location==Region.Rift?Region.Rift:Region.Circuit,17);
                P.Pos=Level.Origin; Checkpoint=P.Pos;
            }
            else if(Kind==Activity.Deathmatch)
            {
                State=Phase.Duel;
                if(Paired)return;
                Spawn(GuardRole.Hunter,Level.Hub+X*8,Level.At(0,0,-2),Level.At(0,0,3),Level.Hub,Level.At(0,3,0));
                Spawn(GuardRole.Warden,Level.RelayA);
                Spawn(GuardRole.Flanker,Level.Hub+X*22,Level.At(3,0,0),Level.Cave,Level.At(7,3,0));
                Spawn(GuardRole.Hunter,Level.RelayB,Level.At(1,3,4),Level.At(0,3,0),Level.At(0,3,4));
                Supplies.Add(new Supply(Level.Hub-X*14));
            }
            else
            {
                if(Profile==null || !Profile.Active || Hull.All[Profile.Busy]!=P.Ship)throw new InvalidOperationException("Missing installed contract");
                State=Phase.Contract;Ticket=Profile.MissionNumber;
                Job=Profile.Returning>0?Math.Min(Profile.Completed-1,3):Profile.Contract;
                Survey=Profile.Survey;
                Payout=Profile.Returning;
                nextSystem=Profile.SystemWait;
                record=Profile.Run;
                P.Armor=Profile.Integrity(Profile.Busy);
                P.Shield=Profile.Shield;P.Missiles=Profile.Missiles;
                EnterRegion(true);
            }
        }
        void EnterRegion(bool resume)
        {
            bool cavern=Profile.Away;
            Map=new Level(cavern?Region.Hollow:Region.Nexus,Profile.Seed,cavern?Profile.Lift:Profile.Drive);
            if(!cavern && Job>=2 && Profile.Power==GridPower.Main)Map.OpenFreightLine();
            if(!cavern && Job==0)
            {
                var closed=Map.Open?new Level(Region.Nexus,Profile.Seed):Map;
                DetourMeters=closed.Trace(Level.Receiver,Level.Origin);
                DirectMeters=(int)Distance(Level.Receiver,Level.Origin);
            }
            ClearEffects();
            ResetRadio();
            wake=null;
            Targets.Clear();Shots.Clear();Supplies.Clear();Lock=null;
            Array.Clear(Sparks,0,Sparks.Length);
            if(cavern && Profile.Lift)PrepareRun();
            else if(cavern)
            {
                Spawn(GuardRole.Flanker,Deposit+X*12,Deposit-X*19,Deposit+Y*15-Z*17,Deposit-Y*14);
                // The prism's two defenders can cover the same approaches on a survey.
                Spawn(GuardRole.Warden,Survey?Deposit-X*9+Y*8:Level.At(0,0,-3)+Y*10);
                Supplies.Add(new Supply(Level.At(0,0,-3)-Y*10){Used=Profile.CacheTaken});
            }
            else if(Job==0 && Profile.Returning==0)
            {
                // A training sentry covers the last room, long after the first corner.
                Spawn(GuardRole.Warden,Level.Receiver+X*18+Y*9);
            }
            else if(Job==1 && Profile.Returning==0)
            {
                // Keep the existing mobile unit in save slot 0. Slot 1 guards the cargo.
                Spawn(GuardRole.Hunter,Level.Freight+X*24,Level.At(3,0,-3),Level.Freight+X*20);
                Spawn(GuardRole.Warden,Level.Freight-X*8+Y*9);
            }
            else if(Job>=2 && Profile.Returning==0)
            {
                Spawn(GuardRole.Flanker,Level.Receiver+X*10,Level.At(-6,0,6),Level.Receiver,Level.At(5,0,6));
                Spawn(GuardRole.Warden,Delivery+Y*13);
            }
            for(int i=0;i<Targets.Count;i++)if((Profile.Defeated&TargetFlag(i))!=0)Targets[i].Hp=0;
            P.Pos=cavern ? (LoadedRun?Level.Mine:Level.Origin+Z*12) : !resume?Level.Portal+X*12:
                Profile.Returning>0?Delivery:
                Profile.Cargo>0?(Job<2?Level.Freight:Level.Portal):Level.Origin;
            P.Rotation=Quaternion.Identity;
            P.Velocity=Vector3.Zero;P.Angular=Vector3.Zero;Checkpoint=P.Pos;
            Hint=Guidance.Guide(P.Pos,Goal);
            if(Distance(Hint,P.Pos)>.1f)P.Rotation=Face(Hint-P.Pos);
            Pulse=1;Beam=0;
            Say(cavern?"HOLLOW   /   Тяга 76%":Profile.Returning>0?"Груз принят. К шлюзу!":"NEXUS   /   "+Profile.Title);
        }
        int TargetFlag(int index)=>1<<(index+(Map.World==Region.Hollow?2:0));
        public bool Suspend()
        {
            if(Escorting)return SavePair();
            if(Kind!=Activity.Campaign || Ended || P.Armor<=0)return true;
            int mask=0;
            for(int i=0;i<Targets.Count;i++)if(!Targets[i].Alive)mask|=TargetFlag(i);
            return Profile.Snapshot(Ticket,(int)Ceiling(P.Armor),(int)P.Shield,P.Missiles,
                Map.World==Region.Hollow && Supplies.Count>0 && Supplies[0].Used,mask,Cooldown,record);
        }
        public bool Abandon()
        {
            if(Kind!=Activity.Campaign || Ended || !Profile.Recover(Ticket))return false;
            State=Phase.Lost;
            return true;
        }
        public static bool Crosses(Vector3 a,Vector3 b,Vector3 point,Vector3 normal,float radius)
        {
            float d=Vector3.Dot(a-point,normal), end=Vector3.Dot(b-point,normal);
            if(d>=0 || end<0)return false;
            return Distance(Vector3.Lerp(a,b,-d/(end-d)),point)<=radius;
        }
        void AdvanceMode(Vector3 before,Command cmd)
        {
            Repairing=Max(0,Repairing-StepSeconds);Pulse=Max(0,Pulse-StepSeconds*1.55f);
            if(Story){AdvanceStory(cmd);return;}
            if(Silent){AdvanceQuiet(cmd.Repair);return;}
            if(Prism){AdvanceIris(cmd.Repair);return;}
            if(Listening){AdvanceSignal(cmd.Repair);return;}
            if(Cooling){AdvanceCooling(cmd.Repair);return;}
            if(Shifting){AdvanceShift(before);return;}
            if(Escorting){AdvanceEscort();return;}
            if(Racing)
            {
                if(Crosses(before,P.Pos,Goal,Map.Directions[Gate],7.65f))
                {
                    Gate++; Pulse=.48f;Audio?.Invoke(Cue.Hit);Score+=100;
                    if(Gate==Map.Gates.Count)
                    {
                        if(Sprint)
                        {
                            State=Phase.Won;
                            if(!Profile.RecordEvacuation(Ticks))ShiftWriteFailed=true;
                            return;
                        }
                        State=Paired || Ticks<=Par*120 ? Phase.Won : Phase.Lost;
                        Profile?.Qualify(Kind,Ticks,Map.World==Region.Rift);
                    }
                    else Hint=Map.Guide(P.Pos,Goal);
                }
                else if(Distance(P.Pos,Goal)<28 && Vector3.Dot(P.Pos-Goal,Map.Directions[Gate])>=0)
                {
                    // Passing outside the ring requires a second approach from the indicated side.
                    Hint=Goal-Map.Directions[Gate]*12;
                    if(ToastTime<=0)Say("Облетите ворота и войдите по стрелке");
                }
                return;
            }
            if(Kind==Activity.Deathmatch)
            {
                if(Kills>=CombatTargets) { State=Phase.Won;Profile?.Qualify(Kind,Ticks); }
                return;
            }
            if(Drill)
            {
                if(Distance(P.Pos,Goal)<7){State=Phase.Won;Audio?.Invoke(Cue.Hit);}
                return;
            }
            if(cmd.Repair && Repairing<=0)
            {
                if(Profile.PatchHull(Ticket,(int)Ceiling(P.Armor)))
                {
                    P.Armor=Profile.Integrity(Profile.Busy);Repairing=1.4f;
                    Audio?.Invoke(Cue.Shield);Say("Жучки восстановили корпус   −4");
                }
                else Say(P.Armor>=P.Ship.Armor?"Корпус цел":"Нужно четыре жучка");
            }
            if(Ticks%600==0)Suspend();
            if(Job==0 && Hold>0 && Distance(P.Pos,Level.Door)<51 && P.Pos.Z<Level.Door.Z && ToastTime<0)
                Say("Нет питания. Следуйте за ромбом");
            bool pickup=Hold==0 && Profile.Returning==0 && (Profile.Away || Job<2);
            if(pickup?!WithinReach(Goal,7):Distance(P.Pos,Goal)>=7)return;
            if(Secured)
            {
                if(ToastTime<=0)Say("Сбейте фланкера у призмы");
                return;
            }
            if(!Suspend()){Say(Profile.Status);return;}
            bool delivered=Profile.Returning>0;
            if(delivered)
            {
                int hp=(int)Ceiling(P.Armor);
                if(!Profile.Berth(Ticket,hp)) { Say(Profile.Status);return; }
                DockRepair=Profile.Integrity(Profile.Home)-hp;
                P.Armor=Profile.Integrity(Profile.Home);
                State=Phase.Won;Audio?.Invoke(Cue.Hit);return;
            }
            if(Profile.Away && Hold>0 || !Profile.Away && Job>=2 && Hold==0)
            {
                if(Profile.Cross(Ticket)) { EnterRegion(false);StartPartner();Audio?.Invoke(Cue.Shield); }
                else Say(Profile.Status);
                return;
            }
            if(Hold==0)
            {
                if(!Profile.Collect(Ticket)){Say(Profile.Status);return;}
                if(LoadedRun)BeginReturn();
                else Say(Job==0?"Ворота закрыты. M — схема обхода":$"Трюм   {Hold} / {P.Ship.Hold}   •   "+(Survey?"Призма":Profile.Away?"Кварц":"Модуль"));
            }
            else
            {
                if(!Profile.Deliver(Ticket)){Say(Profile.Status);return;}
                Payout=Profile.Returning;
                if(Job==0)
                {
                    Map.OpenDrive();
                    // A restored receiver also shuts down its own defense.
                    foreach(var target in Targets)target.Hp=0;
                    Shots.Clear(); Lock=null;
                }
                Say(Job==0?$"До дока на {SavedMeters} м короче":Job==1?"Портал HOLLOW активен":
                    Job==2?"Genesis   /   Новый разум":Survey?"Подъёмник A-17 запущен":"Кварц передан");
            }
            Pulse=1; Hint=Guidance.Guide(P.Pos,Goal); Audio?.Invoke(Cue.Hit);
            Burst(P.Pos,0x63ffcb,36,12);
        }
    }
}

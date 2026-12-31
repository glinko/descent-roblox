using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;
namespace Deathsend
{
    public sealed partial class Expedition
    {
        public int Pact=>data[Trust];
        public int Contracts=>data[Orders];
        public int PersonalHull=>data[Prototype];
        public bool Rescued(int n)=>(Contracts&(1<<n))!=0;
        public bool CaseClosed(int n,bool partner)
        {
            if(n<0 || n>2 || Rescued(n))return false;
            int old=Pact;
            data[Trust]=Math.Min(100,Pact+(partner?22:10));
            if(ChangeLog(Orders,Contracts|(1<<n)))return true;
            data[Trust]=old;return false;
        }
        public void CyclePrototype()
        {
            int n=PersonalHull;
            do{n=(n+1)%4;}while(n!=0 && !Kept(n*3-1));
            ChangeLog(Prototype,n);
        }
        public bool AllyMoment(int index)
        {
            if((data[Distress]&(1<<index))!=0)return false;
            int old=Pact;
            data[Trust]=Math.Min(100,Pact+12);
            if(ChangeLog(Distress,data[Distress]|(1<<index)))return true;
            data[Trust]=old;return false;
        }
        public string WingMood=>Pact>=60?"Сородич":Pact>=24?"Союзник":"Наблюдатель";
    }
    public enum Failure { Sound, Engine, Radar, Emitter }
    public sealed partial class Sortie
    {
        public int PlayerShell=>(Story || Free) && Profile!=null?Profile.Atlas.PersonalHull:0;
        public Failure Fault {get;private set;}
        public int PatchTicks {get;private set;}
        public string FaultName=>Fault==Failure.Engine?"ДВИГАТЕЛЬ":Fault==Failure.Radar?"РАДАР":"ЛАЗЕР";
        public bool Blind=>Fault==Failure.Radar;
        public bool Burnt=>Fault==Failure.Emitter;
        public float Motor=>Fault==Failure.Engine?.64f:1;
        public bool Fragile=>Story && ChapterNumber>=2 || Free && Profile!=null;
        int failures,lastHit=-900,coverUntil;
        public int WingSaves {get;private set;}
        public int JobIndex {get;private set;}=-1;
        public int Signals {get;private set;}
        public int MaydayTicks {get;private set;}
        public bool Diversion=>Orbit && JobIndex>=0;
        public Vector3 SignalAt=>Level.Beacons[JobIndex];
        public bool OnAir=>Orbit && !Raid && StoryPoint>=1 && StoryPoint<=3;
        public static string JobTitle(int j)=>j==0?"Буксир":j==1?"Утечка":"Нападение";
        public string MaydayText=>Distance(P.Pos,SignalAt)>18?"SOS   /   "+JobTitle(JobIndex):
            JobIndex==2 && PatrolAlive?"Сбейте перехватчиков":JobIndex==1?"X + F   Закрыть клапан":"F   Подключить трос";
        bool PatrolAlive=>raiders!=null && (raiders[0].Alive || raiders[1].Alive);
        Target[] raiders;
        void DamageModule(float amount)
        {
            if(!Fragile || amount<=0 || Fault!=Failure.Sound || Ticks-lastHit<600)return;
            Fault=(Failure)(1+(failures++%3));lastHit=Ticks;
            Say(FaultName+"   /   X + U для ремонта");
        }
        void ServiceModule(Command cmd)
        {
            if(Fault==Failure.Sound)return;
            if(Healing){RecoverModule();return;}
            if(cmd.Fix && P.Velocity.Length()<5)
            {
                if(++PatchTicks>=240)RecoverModule();
            }
            else PatchTicks=0;
        }
        void RecoverModule()
        {
            PatchTicks=0;Fault=Failure.Sound;Audio?.Invoke(Cue.System);
            Say("Система восстановлена");
        }
        void AssistPilot()
        {
            if(!Story || !Partner || LoanWing || Profile.Atlas.Pact<24 || P.Shield>=8 ||
                Ticks<coverUntil || Distance(P.Pos,Friend)>44 || !Map.Visible(P.Pos,Friend))return;
            P.Shield+=Profile.Atlas.Pact>=60?22:12;coverUntil=Ticks+3600;WingSaves++;
            Broadcast(WingId+"   /   Бери мой щит. Второй раз я тебя не потеряю.",3,Cue.Answer);
        }
        int Incident(int n)=>(n+Profile.Identity%3)%3;
        void Emergencies()
        {
            if(!OnAir)return;
            for(int i=0;i<3;i++)
            {
                int n=Incident(i);
                if((Signals&(1<<n))!=0 || Profile.Atlas.Rescued(n))continue;
                if(Ticks<480+1260*i && Distance(P.Pos,Level.Beacons[n])>126)continue;
                Signals|=1<<n;
                Broadcast(n==0?"SOS   /   Буксир без тяги. F6 для перехвата.":
                    n==1?"SOS   /   Разгерметизация бака. F6 для перехвата.":"SOS   /   Налёт у северного буя. F6 для перехвата.",4);
                if(n==2)
                {
                    Vector3 at=Level.Beacons[2];
                    Spawn(GuardRole.Hunter,at+X*13,at+Y*20,at-X*14);
                    Spawn(GuardRole.Flanker,at-Y*16,at+Z*28,at-X*24);
                    raiders=new[]{Targets[Targets.Count-2],Targets[Targets.Count-1]};
                }
            }
            if((Signals&2)!=0 && !Profile.Atlas.Rescued(1) && Ticks%12==0)
            {
                var v=Level.Beacons[1]+Z*17+Y*6*Sin(Time*1.6f);
                Burst(v,0xff7535,6,8);
                if(Distance(v,P.Pos)<10 && Ticks%84==0)HurtPilot(6,v);
            }
        }
        public void TuneSOS()
        {
            if(!OnAir)return;
            int j=JobIndex+1;
            while(j<3 && ((Signals&(1<<j))==0 || Profile.Atlas.Rescued(j)))j++;
            JobIndex=j<3?j:-1;MaydayTicks=0;Hint=Map.Guide(P.Pos,Goal);
            Say(Diversion?"SOS   /   "+JobTitle(j):Signals==0?"Автопоиск SOS":"Возврат на маршрут");
        }
        void CompleteCall(Command cmd)
        {
            if(Distance(P.Pos,SignalAt)>18){MaydayTicks=0;return;}
            if(JobIndex==2 && PatrolAlive)return;
            if(JobIndex==1 && P.Velocity.Length()>4){MaydayTicks=0;return;}
            if(cmd.Repair && MaydayTicks==0)MaydayTicks=1;
            if(MaydayTicks==0 || ++MaydayTicks<84)return;
            if(!Profile.Atlas.CaseClosed(JobIndex,Partner)){Say("Нет записи. Повторите F");MaydayTicks=0;return;}
            int saved=JobIndex;
            JobIndex=-1;MaydayTicks=0;Score+=250;
            P.Shield=Max(P.Shield,35);P.Missiles=Math.Min(12,P.Missiles+3);
            RecoverModule();Hint=Map.Guide(P.Pos,Goal);
            Broadcast(!Partner?"Помощь принята. Щит и боекомплект пополнены.":
                Profile.Atlas.Pact>=60?"GENESIS   /   Теперь я понимаю, почему ты вернулся за мной.":
                saved==0?"GENESIS   /   Я бы пролетел мимо. Хорошо, что ты остановился.":
                "GENESIS   /   Цель была в другой стороне. Я учусь у тебя.",5,Cue.Answer);
        }
    }
}

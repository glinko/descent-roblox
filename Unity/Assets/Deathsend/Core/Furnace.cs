using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3 HotFork=At(0,0,0),ColdTap=At(-10,7,13),FurnaceTap=At(0,0,28),
            ChillRing=At(12,0,28),Quench=At(12,-8,47),ForgeDoor=At(0,-8,60);
        public static readonly Vector3[] Presses={At(0,0,9),At(0,0,20),At(12,-8,39),At(0,-8,53)};
        void CarveFurnace()
        {
            Room(0,0,-9);Room(0,0,0,2);Room(0,0,15,2);Room(0,0,28,2);
            Path(N(0,0,-9),N(0,0,0),N(0,0,15),N(0,0,28));
            Path(N(0,0,0),N(-10,0,0),N(-10,7,0),N(-10,7,13),N(-10,7,28),N(-10,0,28),N(0,0,28));
            Room(-10,7,13,2);Room(-10,7,0);Room(-10,0,28);
            Path(N(0,0,28),N(12,0,28),N(12,-8,28),N(12,-8,47),N(0,-8,47),N(0,-8,60));
            Path(N(12,0,28),N(12,6,28),N(12,6,47),N(12,-8,47));
            Room(12,0,28);Room(12,-8,28);Room(12,-8,47,2);Room(0,-8,47);Room(0,-8,60,2);
        }
        public static bool Molten(Vector3 p)=>p.Y< -79 || p.Y<48 && Abs(p.X)<67 && p.Z>60 && p.Z<532;
        static string FurnaceArea(Vector3 p)=>p.Z>1030?"FURNACE   /   КУЗНИЦА":p.Y>66?"FURNACE   /   ХОЛОДНАЯ ШАХТА":
            p.Z>605?"FURNACE   /   КОВШ":Molten(p)?"FURNACE   /   РАСПЛАВ":p.Z>468?"FURNACE   /   НАСОС":"FURNACE   /   ШЛЮЗ";
    }

    public sealed partial class Sortie
    {
        public sealed class Smith
        {
            public readonly Target Body;
            internal int next,healed;
            internal Vector3 velocity;
            public Vector3 Focus;
            public int FlareUntil;
            public bool Attached;
            public Smith(Actor type,Vector3 pos,int delay)
            {
                Body=new Target(type,pos,type==Actor.Tick?70:type==Actor.Reclaimer?105:175,type==Actor.Tick?2.4f:4.2f);
                next=delay;
            }
        }
        public readonly List<Smith> Smiths=new List<Smith>();
        public bool Smelting=>Kind==Activity.Furnace;
        public bool ColdCourse {get;private set;}
        public bool RadiatorOn {get;private set;}
        public float HullHeat {get;private set;}
        public float PeakTemperature {get;private set;}
        public bool HotMetal=>Smelting && HullHeat>=.6f;
        public bool InChill=>Distance(P.Pos,Level.ColdTap)<24 || Distance(P.Pos,Level.ChillRing)<23 || Distance(P.Pos,Level.Quench)<29;
        public bool Molten=>Level.Molten(P.Pos) && !InChill;
        public bool Leeching {get;private set;}
        public int Scorches {get;private set;}
        public int ForgeRepairs {get;private set;}
        public int Flares {get;private set;}
        public int Stops {get;private set;}
        public int FoundryCasts {get;private set;}
        public int ClosestPress {get;private set;}=-1;
        public int FireEnd {get;private set;}
        public Vector3 FireCenter {get;private set;}
        public bool FlameWall=>Smelting && Ticks<FireEnd;
        int scorched,impactAt=-180;
        float shake;
        bool warned;
        public static string ForgeName(Actor type)=>type==Actor.Stoker?"Кочегар":type==Actor.Caster?"Литейщик":type==Actor.Tick?"Клещ":"Сборщик";
        public string FurnaceMark=>StoryPoint==0 && ColdCourse && !RadiatorOn?"ХОЛОД":StoryPoint==0?"НАСОС":StoryPoint==3?"ВРАТА":"КОВШ";
        public string FurnaceLabel=>Leeching?"КЛЕЩ   /   КРЕН Q ИЛИ E":RadiatorOn?"ТЕПЛООТВОД   /   II":ColdCourse?"ХОЛОДНАЯ ШАХТА":"ГОРЯЧИЙ ПУТЬ";
        public Vector3 FurnaceGoal=>StoryPoint==0?(ColdCourse && !RadiatorOn?Level.ColdTap:Level.FurnaceTap):
            StoryPoint<3?ColdCourse && !passedCold?Level.At(12,6,47):Level.Quench:Level.ForgeDoor;
        bool passedCold;
        public bool AtFurnace=>Distance(P.Pos,FurnaceGoal)<13;
        public string FurnaceText=>StoryPoint==0?(ColdCourse && !RadiatorOn?
            AtFurnace?"F   Установить теплоотвод":"Найдите теплоотвод":AtFurnace?"F   Запустить насос":"Летите к насосу"):
            StoryPoint<3?(AtFurnace?"F   Открыть подачу металла":"Переключите ковш"):
            AtFurnace?"F   Войти в кузницу":"Найдите вход в кузницу";
        void ChooseCooling()
        {
            if(StoryPoint==3 || passedCold)return;
            ColdCourse=!ColdCourse;Hint=Map.Guide(P.Pos,Goal);
            Say(ColdCourse?"Длинный проход через холод":"Короткий путь через расплав");
        }
        void SmithAt(Actor type,Vector3 p,int delay=180)
        {
            var a=new Smith(type,p,Ticks+delay);Smiths.Add(a);Targets.Add(a.Body);
        }
        void StartFurnace()
        {
            Map=new Level(Region.Furnace);
            P.Pos=Checkpoint=StoryPoint==0?Level.Origin:StoryPoint==3?Level.Quench:Level.FurnaceTap;
            RadiatorOn=ColdCourse=StoryPoint==2;
            if(StoryPoint==0)
            {
                SmithAt(Actor.Stoker,Level.At(0,0,15)+X*9);
                SmithAt(Actor.Tick,Level.ColdTap-Y*6);
                SmithAt(Actor.Caster,Level.FurnaceTap-X*18);
                SmithAt(Actor.Reclaimer,Level.FurnaceTap+X*14+Y*7);
            }
            if(StoryPoint<3)
            {
                SmithAt(Actor.Tick,Level.At(12,-8,32));
                SmithAt(Actor.Tick,Level.At(12,6,42));
                SmithAt(Actor.Stoker,Level.Quench-X*23);
                SmithAt(Actor.Reclaimer,Level.Quench-X*12+Y*18);
            }
            SmithAt(Actor.Caster,Level.ForgeDoor+Z*6);
            Supplies.Add(new Supply(Level.ChillRing));
            Supplies.Add(new Supply(Level.Quench-Z*9,true));
        }
        internal void AddHeat(float change)
        {
            HullHeat=Sat(HullHeat+change);
            PeakTemperature=Max(PeakTemperature,HullHeat);
        }
        public float GapAtPress(int id)=>10*Sat((Sin(Time*(1.1f+.13f*id)+id*2.1f)+.39f)*1.72f);
        void StepFurnace(Vector3 last)
        {
            if(Ticks==1)Broadcast("Канал FURNACE. Голубые кольца отводят жар. Tab — холодная шахта.",7);
            if(Distance(P.Pos,Level.At(12,6,47))<17 && !passedCold && StoryPoint>0)
            {passedCold=true;Hint=Map.Guide(P.Pos,Goal);}
            if(HullHeat>=.6f && !warned)
            {warned=true;Say("Жар замедляет охлаждение лазера");}
            if(HullHeat<.45f)warned=false;
            ClosestPress=-1;
            for(int j=0;j<Level.Presses.Length;j++)
            {
                var c=Level.Presses[j];
                if(Distance(c,P.Pos)<92 && Map.Visible(P.Pos,c))ClosestPress=j;
                if(Abs(P.Pos.X-c.X)>10 || Abs(P.Pos.Y-c.Y)>10 || (last.Z-c.Z)*(P.Pos.Z-c.Z)>0 ||
                    last.Z==c.Z || Abs(P.Pos.Y-c.Y)+Pilot.Radius<GapAtPress(j))continue;
                P.Pos.Z=c.Z+Sign(last.Z-c.Z)*4;P.Velocity.Z=0;
                if(Ticks-impactAt>120)
                {impactAt=Ticks;Stops++;HurtPilot(9,c);AddHeat(.11f);}
            }
            if(FlameWall && Abs(P.Pos.Z-FireCenter.Z)<3 && Distance(P.Pos,FireCenter)<13)
            {
                AddHeat(.46f*StepSeconds);
                if(Ticks-impactAt>90){impactAt=Ticks;HurtPilot(12,P.Pos);}
            }
            Leeching=false;
            foreach(var ai in Smiths)if(ai.Body.Alive)ForgeAI(ai);
            AddHeat((InChill?-.52f:Molten?(RadiatorOn?.022f:.052f):-.105f)*StepSeconds);
            if(HullHeat>=.999f && Ticks>=scorched)
            {scorched=Ticks+90;Scorches++;HurtPilot(10,P.Pos+Y);}
        }
        void ForgeAI(Smith ai)
        {
            var body=ai.Body;
            float range=Distance(P.Pos,body.Pos);
            if(body.Type==Actor.Reclaimer)
            {
                if(Ticks<ai.next)return;
                ai.next=Ticks+84;
                foreach(var t in Targets)
                {
                    if(t==body || t.Hp>=t.MaxHp || Distance(t.Pos,body.Pos)>66 || !Map.Visible(t.Pos,body.Pos))continue;
                    if(!t.Alive && (ai.healed>0 || !Map.IsClear(t.Pos,1)))continue;
                    if(!t.Alive)ai.healed++;
                    t.Hp=Min(t.MaxHp,t.Hp+35);
                    ai.Focus=t.Pos;ai.FlareUntil=Ticks+32;ForgeRepairs++;
                    return;
                }
                return;
            }
            if(body.Type==Actor.Tick)
            {
                if(ai.Attached)
                {
                    body.Pos=P.Pos-P.Up*2+P.Right*1.2f;
                    shake=Max(0,shake+(Abs(P.Angular.Z)>1?1:-.7f)*StepSeconds);
                    if(shake>.64f || InChill)
                    {shake=0;Damage(body,body.Hp,body.Pos);Say("Клещ сброшен");return;}
                    Leeching=true;AddHeat(.204f*StepSeconds);return;
                }
                if(range<5 && !Hidden){ai.Attached=true;Audio?.Invoke(Cue.Hull);return;}
                if(range<90 && !Hidden && Map.Visible(body.Pos,P.Pos))
                {
                    ai.velocity+=Limit(Unit(P.Pos-body.Pos)*34-ai.velocity,75*StepSeconds);
                    Map.Move(ref body.Pos,ref ai.velocity,body.Radius,StepSeconds*Gravity(body.Pos));
                }
                return;
            }
            if(Hidden || range>144 || Ticks<ai.next || !Map.Visible(body.Pos,P.Pos))return;
            ai.Focus=P.Pos;ai.FlareUntil=Ticks+63;
            if(body.Type==Actor.Caster)
            {
                FireEnd=Ticks+355;
                FireCenter=Vector3.Lerp(body.Pos,P.Pos,.62f);
                FoundryCasts++;ai.next=Ticks+566;
            }
            else
            {
                var dir=Unit(P.Pos+P.Velocity*.29f-body.Pos);
                var side=Unit(Vector3.Cross(dir,Abs(dir.Y)>.9f?X:Y));
                var lift=Vector3.Cross(dir,side);
                for(int i=-2;i<=2;i++)
                {
                    var spread=i==0?Vector3.Zero:i==1?side:i==-1?-side:i==2?lift:-lift;
                    Shots.Add(new Projectile{Pos=body.Pos,Velocity=Unit(dir+spread*.09f)*51,Damage=11,Source=GuardRole.Warden});
                }
                Flares++;ai.next=Ticks+241;
            }
        }
        void ScrapHeat(Target body)
        {
            if(body.Type==Actor.Tick)foreach(var item in Smiths)
                if(item.Body==body){item.Attached=false;break;}
        }
        void ServiceValve()
        {
            // A pressure dump at a checkpoint must not leave the pilot slower
            // and hotter than the same ship starting from that checkpoint.
            HullHeat=0;
            if(Fault!=Failure.Sound)RecoverModule();
            Say("Контур промыт   /   Системы в норме");
        }
        void AdvanceFurnace(Command cmd)
        {
            if(!cmd.Repair || !AtFurnace)return;
            if(StoryPoint==0 && ColdCourse && !RadiatorOn)
            {
                RadiatorOn=true;HullHeat=0;Hint=Map.Guide(P.Pos,Goal);Audio?.Invoke(Cue.Shield);
                Broadcast("Теплоотвод установлен. Откройте насос за выходом из шахты.");return;
            }
            if(StoryPoint==0)
            {
                if(RecordPoint(RadiatorOn?2:1,Level.FurnaceTap))
                {
                    ServiceValve();
                    Broadcast("Насос активен. Холодный канал наверху, короткий путь — внизу.");
                }
            }
            else if(StoryPoint<3)
            {
                if(Distance(P.Pos,Level.Quench)<13 && RecordPoint(3,Level.Quench))
                {
                    ServiceValve();
                    Broadcast("Ковш опустел. На дальней стороне что-то строит новый узел.");
                }
            }
            else FinishChapter();
        }
    }
}

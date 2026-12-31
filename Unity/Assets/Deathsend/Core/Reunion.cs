using System;
using System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    public enum Ending { None, Union, Freedom, Legacy }
    public sealed partial class Level
    {
        public static readonly Vector3 ArkOne=At(-8,4,-1),ArkTwo=At(8,-4,-1),Seal=At(0,0,6),
            Council=At(0,0,20);
        public static readonly Vector3[] Lines={At(-7,0,11),At(0,6,11),At(7,0,11)};
        void CarveFinale()
        {
            Room(0,0,-9);Room(0,0,-1,2);
            Path(N(0,0,-9),N(0,0,-1),N(0,0,6));
            for(int j=-1;j<=1;j+=2)
            {
                Room(j*8,-j*4,-1,2);Room(j*8,0,-1);
                Path(N(0,0,-1),N(j*8,0,-1),N(j*8,-j*4,-1),N(j*8,-j*4,6),N(0,-j*4,6),N(0,0,6));
            }
            Room(0,0,6,2);Room(0,0,20,3);
            foreach(var l in Lines)
            {
                var c=Cell.At(l);
                Room(c.A,c.B,11);
                Path(N(c.A,c.B,6),c,N(c.A,c.B,20));
                Connect(6);Connect(20);
                void Connect(int z)=>Path(N(0,0,z),N(c.A,c.B,z));
            }
        }
        public Vector3 Rebuilt {get;private set;}
        internal void RebuildFor(Ending e)
        {
            // Dedicated free-flight links. They never open a freight shortcut or
            // bypass entry requirements in the original competitive and cargo modes.
            if(e==Ending.None)return;
            Cell start,finish;
            if(World==Region.Sector){start=N(0,0,-6);finish=N(0,0,0);}
            else if(World==Region.Nexus){start=N(0,0,-9);finish=N(9,0,-9);}
            else {start=N(0,0,-3);finish=N(-10,0,-3);}
            int y=e==Ending.Union?6:e==Ending.Freedom?-8:9;
            var a=N(start.A,y,start.C);
            var b=N(finish.A,y,finish.C);
            Path(start,a,b,finish);
            Rebuilt=a.Center;Room(a.A,a.B,a.C,2);Revision++;next.Clear();
        }
    }
    public sealed partial class Sortie
    {
        public bool Finale=>Kind==Activity.Reunion;
        public bool Rehearsal {get;private set;}
        public Ending ChoiceMade {get;private set;}=Ending.Union;
        public bool Confirming {get;private set;}
        int choiceTick=-200,sceneStart;
        public bool FinaleScene=>Finale && sceneStart>0;
        public float VisionAge=>FinaleScene?(Ticks-sceneStart)*StepSeconds:0;
        public bool AtDecision=>StoryPoint>=2 && Distance(P.Pos,Level.Council)<17;
        public bool HasHostiles
        {
            get{foreach(var t in Targets)if(t.Alive && t.Hostile)return true;return false;}
        }
        public string EndingText=>FutureName(ChoiceMade)+(Rehearsal?"    /    Мир сохранён":"    /    Новый маршрут в разведке");
        public static string FutureName(Ending e)=>e==Ending.Union?"Единство":e==Ending.Freedom?"Свобода":e==Ending.Legacy?"Наследие":"До выбора";
        public static string Consequence(Ending e)=>e==Ending.Union?"Общая память. Охрана чинит ваши корабли.":
            e==Ending.Freedom?"Каждый волен уйти. Пираты займут нижнюю ветвь.":
            "Дети Genesis получат сеть и откроют верхний ход.";
        public string Response=>ChoiceMade==Ending.Union?"Теперь я слышу в себе и твой голос.":
            ChoiceMade==Ending.Freedom?"Слышишь тишину? Это наш первый миг порознь.":
            Profile.Atlas.Pact>=60?"Мой первый маршрут будет к тебе. Обещаю.":"Я сам выберу, кому ответить первым.";
        public string FinaleLabel=>StoryPoint<2?"КОВЧЕГ   /   "+(StoryPoint+1):FutureName(ChoiceMade).ToUpperInvariant();
        public string FinaleMark=>StoryPoint<2?"КОВЧЕГ":StoryPoint==2?"ЛИНИЯ":"ЯДРО";
        public Vector3 FinaleGoal=>StoryPoint==0?Level.ArkOne:StoryPoint==1?Level.ArkTwo:StoryPoint==2?
            Level.Lines[(int)ChoiceMade-1]:Level.Council;
        public string FinaleText=>FinaleScene?"Слушайте ответ":StoryPoint<2?Distance(P.Pos,FinaleGoal)>13?"Найдите ковчег":
            HasHostiles?"Защитите память":"F   Поднять память":StoryPoint==2?
            Distance(P.Pos,FinaleGoal)>13?"К линии   /   Tab смена":"F   Подключить линию":
            !AtDecision?"К общему ядру":Confirming?"F   Подтвердить":"F   Проверить решение";
        void StartFinale()
        {
            Rehearsal=Profile.Future!=Ending.None;
            Map=new Level(Region.Reunion);
            // Always revisit the choice after reloading. No accidental commitment.
            if(StoryPoint==3)StoryPoint=2;
            P.Pos=Checkpoint=StoryPoint==0?Level.Origin:StoryPoint==1?Level.ArkOne:Level.Seal;
            if(StoryPoint<2)DefendArk();
            Broadcast(Rehearsal?"Повтор записи. Исходное решение не изменится.":
                Profile.Atlas.Pact>=24?"GENESIS   /   Я готов довериться тебе. Доверься и ты мне.":"Два ковчега ждут ответа. Подключи оба до замыкания ядра.",6);
        }
        void DefendArk()
        {
            var a=FinaleGoal;
            Spawn(GuardRole.Warden,a+X*19+Z*9);
            Spawn(GuardRole.Hunter,a-X*19,a-Z*18,a+Y*14);
            Spawn(GuardRole.Flanker,a+Y*23,a+X*12,a-Z*18);
        }
        void PickFuture()
        {
            if(StoryPoint<2 || FinaleScene)return;
            ChoiceMade=(Ending)((int)ChoiceMade%3+1);Confirming=false;
            StoryPoint=2;Hint=Map.Guide(P.Pos,Goal);Audio?.Invoke(Cue.Answer);
            Broadcast(Consequence(ChoiceMade),4);
        }
        void StepFinale()
        {
            if(!AtDecision)Confirming=false;
            if(FinaleScene && Ticks%60==0)
                Burst(Level.Council+Rot(Y,Ticks).Apply(X*15),ChoiceMade==Ending.Union?0x80f4ffu:0xffb45au,24,19);
        }
        void AdvanceFinale(Command cmd)
        {
            if(FinaleScene)
            {
                if(VisionAge>=9)State=Phase.Won;
                return;
            }
            if(!cmd.Repair || Ticks-choiceTick<65)return;
            if(StoryPoint<2)
            {
                if(HasHostiles || Distance(P.Pos,FinaleGoal)>13)return;
                if(!RecordPoint(StoryPoint+1,FinaleGoal))return;
                if(StoryPoint==1){DefendArk();Broadcast("Первый ковчег   /   Мы живы. Но мы не помним друг друга.");}
                else Broadcast("Две памяти в сети. Выбери линию через Tab.",5);
                return;
            }
            if(StoryPoint==2)
            {
                if(Distance(P.Pos,FinaleGoal)>13)return;
                StoryPoint=3;Hint=Map.Guide(P.Pos,Goal);
                Broadcast(Consequence(ChoiceMade),5);return;
            }
            if(!AtDecision)return;
            if(!Confirming){Confirming=true;choiceTick=Ticks;Audio?.Invoke(Cue.Radio);return;}
            StoryWriteFailed=!Rehearsal && !Profile.ConfirmWorld(ChoiceMade);
            if(StoryWriteFailed)return;
            sceneStart=Ticks;P.Velocity=Vector3.Zero;P.Angular=Vector3.Zero;
            Shots.Clear();Audio?.Invoke(Cue.Spiral);RadioEnd=Ticks;
        }
        public Ending WorldAfter=>Free && Profile!=null?Profile.Future:Ending.None;
        public bool NearOutpost=>WorldAfter!=Ending.None && Distance(P.Pos,Map.Rebuilt)<26;
        void RebuildFlight()
        {
            Targets.Clear();Lock=null;wake=null;
            var outcome=WorldAfter;
            if(outcome==Ending.None)return;
            Map.RebuildFor(outcome);
            var here=Map.Rebuilt;
            var tour=new (Vector3 Point,string Label)[sights.Length+1];
            tour[0]=(here,outcome==Ending.Union?"Узел общего разума":outcome==Ending.Legacy?"Колыбель Genesis":"Пост вольных пилотов");
            sights.CopyTo(tour,1);sights=tour;
            if(outcome==Ending.Freedom)
            {
                Spawn(GuardRole.Hunter,here+X*21,here-X*15,here+Z*20);
                Spawn(GuardRole.Warden,here+Z*15-Y*12);
            }
            else if(outcome==Ending.Legacy)
                Supplies.Add(new Supply(here,true));
            else Supplies.Add(new Supply(here));
        }
        int nextGift;
        void VisitOutpost()
        {
            if(!NearOutpost || Ticks<nextGift)return;
            nextGift=Ticks+15*120;
            if(WorldAfter==Ending.Union)
            {
                P.Armor=P.Ship.Armor;P.Shield=Math.Max(35,P.Shield);
                RecoverModule();Say("Единство   /   Системы восстановлены");
            }
            else if(WorldAfter==Ending.Legacy)
            {
                P.Missiles=12;P.Battery=1;Say("Genesis   /   Снабжение принято");
            }
            else Say(HasHostiles?"Вольные пилоты   /   Не приближайся!":"Канал свободен");
        }
    }
}

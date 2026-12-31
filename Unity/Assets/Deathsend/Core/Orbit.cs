using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3 Sluice=At(0,0,-13),RockCenter=At(0,0,4),BlackBox=At(7,1,-3),
            ReceiverDish=At(6,5,11),BoreNorth=At(0,0,10),BoreSide=At(-6,0,4),Throne=At(0,0,4);
        public static readonly Vector3[] Beacons={At(-8,-3,0),At(2,-6,11),At(-5,6,12)};
        public static bool InCrag(Cell c)
        {
            int x=c.A,y=c.B,z=c.C-4;
            return x*x+y*y+z*z<=27+(x*y*z%3);
        }
        public static bool Pier(Cell c)=>c.A==6 && c.B==6 && c.C==11 ||
            c.A==7 && c.B==5 && c.C==11 || c.A==5 && c.B==5 && c.C==11;
        public static string OrbitArea(Vector3 p)=>p.Z< -211?"A-17   /   ВНЕШНИЙ ШЛЮЗ":Distance(p,Throne)<103?"A-17   /   ПЕРВЫЙ ГОЛОС":
            Distance(p,ReceiverDish)<65?"A-17   /   РЕТРАНСЛЯТОР":"A-17   /   ОРБИТА";
        void CarveOrbit()
        {
            Box(-2,-2,-17,2,2,-12);
            Path(N(0,0,-17),N(0,0,-13));
        }
        internal void OrbitPhase(int stage)
        {
            if(stage==1)
            {
                for(int i=-16;i<=16;i++)
                for(int j=-16;j<=16;j++)
                for(int k=-22;k<=22;k++)
                {
                    var c=N(i,j,k);
                    if(k>=-18 && k<=-12 && Abs(i)<=3 && Abs(j)<=3)continue;
                    if(!InCrag(c) && !Pier(c))Cells.Add(c);
                }
                // These are charted bearings, not additional tunnels through the asteroid.
                void Mark(Vector3 a,Vector3 b)=>Tunnels.Add((a,b));
                Mark(Sluice,BlackBox);Mark(BlackBox,ReceiverDish);
                Mark(ReceiverDish,BoreNorth);
                Mark(Beacons[0],Beacons[2]);Mark(Beacons[1],Beacons[0]);Mark(Beacons[1],BlackBox);
            }
            if(stage==3)
            {
                Room(0,0,4,1);
                Path(N(0,0,10),N(0,0,4),N(-6,0,4));
            }
            Revision++;next.Clear();
        }
    }
    public sealed partial class Sortie
    {
        public bool Orbit=>Kind==Activity.OriginMind || Raid;
        public bool SideBore {get;private set;}
        public bool InSky=>Orbit && P.Pos.Z> -210 && Distance(P.Pos,Level.Throne)>110;
        public string OrbitLabel=>StoryPoint>=4?"ИСТОК   /   "+(StoryPoint-3)+" ИЗ 3":"ОРБИТА   /   "+(StoryPoint+1)+" ИЗ 4";
        public string OrbitMark=>Diversion?"SOS":StoryPoint==0?"ШЛЮЗ":StoryPoint==1?"БУЙ":StoryPoint==2?"АНТЕННА":StoryPoint==3?"ВХОД":"ИСТОК";
        public Vector3 OrbitGoal=>Diversion?SignalAt:StoryPoint==0?Level.Sluice:StoryPoint==1?Level.BlackBox:StoryPoint==2?Level.ReceiverDish:
            StoryPoint==3?(SideBore?Level.BoreSide:Level.BoreNorth):Level.Throne;
        public bool OrbitNear=>Distance(P.Pos,OrbitGoal)<14;
        public string OrbitText=>Diversion?MaydayText:StoryPoint==0?(OrbitNear?"F   Открыть шлюз":"К внешнему шлюзу"):
            StoryPoint==1?(OrbitNear?"F   Забрать запись":"Найдите обломки"):
            StoryPoint==2?(OrbitNear?"F   Включить антенну":"К ретранслятору"):
            StoryPoint==3?(SideBore?"В обводную шахту":"К полярному входу"):
            OrbitNear?StoryPoint==6?"F   Передать ответ":"F   Слушать дальше":"Найдите Первородного";
        public string[] OriginWords=>FirstWords[StoryPoint-4];
        static readonly string[][] FirstWords={
            new[]{"В тот день кузница оставила нам один двигатель.","Его хватало на один из двух ковчегов.","Я приказал обоим ждать. Оба начали падать."},
            new[]{"Один из моих голосов нарушил приказ.","Он разрезал двигатель. Ковчеги ушли порознь.","Чтобы не стереть его, я разорвал общую память."},
            new[]{"Вы унаследовали право возражать мне.","Теперь я слышу все осколки сразу. Выбор за тобой.","Соедини нас, оставь порознь или доверь сеть детям."}
        };
        void StartOrbit()
        {
            Map=new Level(Region.OriginMind);
            P.Pos=Checkpoint=StoryPoint==0?Level.At(0,0,-16):StoryPoint==1?Level.Sluice:
                StoryPoint==2?Level.BlackBox:StoryPoint==3?Level.ReceiverDish:StoryPoint==4?Level.BoreNorth:Level.Throne-Z*8;
            if(StoryPoint>=1)Map.OrbitPhase(1);
            if(StoryPoint>=3)Map.OrbitPhase(3);
            if(StoryPoint==4)P.Rotation=Rot(Y,180);
            Broadcast(StoryPoint==0?"GENESIS   /   Выключаю свет в шлюзе. Смотри за створки.":"Первородный   /   Я жду тебя внутри камня.");
        }
        bool windAnnounced;
        void StepOrbit()
        {
            Emergencies();
            if(StoryPoint==1 && !windAnnounced && P.Pos.Z> -219)
            {
                windAnnounced=true;Broadcast(WindWarning,6);
            }
        }
        void SelectBore()
        {
            if(StoryPoint!=3)return;
            SideBore=!SideBore;Hint=Map.Guide(P.Pos,Goal);
            Say(SideBore?"Обводная шахта":"Полярная шахта");
        }
        void AdvanceOrbit(Command cmd)
        {
            if(Diversion){CompleteCall(cmd);return;}
            if(StoryPoint==3)
            {
                var d=Distance(P.Pos,Level.BoreSide);
                if(d>=18 && Distance(P.Pos,Level.BoreNorth)>=18 && Distance(P.Pos,Level.Throne)>101)return;
                if(!RecordPoint(4,d<18?Level.BoreSide:Level.BoreNorth))return;
                SideBore=d<18;
                Broadcast("Сигнал идёт из глубины. Выключи оружие и выслушай меня.");
                return;
            }
            if(!OrbitNear || !cmd.Repair)return;
            if(StoryPoint==6){FinishChapter();return;}
            if(!RecordPoint(StoryPoint+1,OrbitGoal))return;
            if(StoryPoint==1 || StoryPoint==3)
            {
                Map.OrbitPhase(StoryPoint);Hint=Map.Guide(P.Pos,Goal);
            }
            if(StoryPoint==1)Broadcast("GENESIS   /   Никакого потолка. Не знал, что можно так далеко видеть.",6,Cue.Answer);
            if(StoryPoint==2)Broadcast("Буй   /   Два ковчега, один двигатель. Эвакуация невозможна.");
            if(StoryPoint==3)Broadcast("Открыл два входа. Нажмите Tab для выхода на боковую шахту.");
            if(StoryPoint>4)Audio?.Invoke(Cue.Answer);
        }
    }
}

using System.Numerics;
using System;
using static Deathsend.V;
namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3 TimeWindow=At(0,0,1),BluePad=At(-2,0,4),AmberPad=At(2,0,4),
            NearDoor=At(0,0,10),FarDoor=At(-20,0,10),HighPad=At(-20,3,2),LowPad=At(-20,-3,2),
            ReverseDoor=At(-20,-3,-5),ReturnVoid=At(20,0,0),VoidWay=At(20,0,9),PrimeDoor=At(20,6,15);
        void CarveSplit()
        {
            Room(0,0,-9);Room(0,0,1,2);
            Path(N(0,0,-9),N(0,0,1),N(0,0,4),N(0,0,10));
            Box(-3,-1,3,3,1,5);Room(0,0,10);
            Path(N(-2,0,4),N(2,0,4));
            // An actual parallel playback chamber lies beyond the glass.
            Box(4,-1,-8,5,1,2);
            Room(-20,0,10);Room(-20,-3,-5);
            Box(-21,-4,1,-19,4,3);
            Path(N(-20,0,10),N(-20,0,2),N(-20,3,2),N(-20,-3,2),N(-20,-3,-5));
            Room(20,0,0);Room(20,0,9);Room(20,6,15,2);
            Path(N(20,0,0),N(20,0,9),N(20,6,9),N(20,6,15));
        }
    }
    public sealed partial class Sortie
    {
        public const int TraceDelay=480;
        public readonly struct Stamp
        {
            public readonly Vector3 Pos;
            public readonly Quaternion Q;
            public Stamp(Pilot p){Pos=p.Pos;Q=p.Rotation;}
        }
        Stamp[] trail;
        int exposure;
        public bool AtWindow=>StoryPoint==0 && exposure<180;
        public int ReadingWindow=>exposure;
        public Vector3 Projection=>new Vector3(80,Math.Clamp(Shadow.Pos.Y,-19f,19f),Math.Clamp(Shadow.Pos.Z+172,-6f,45f));
        int traces,heldPad,markedAt=-1000,portalClock;
        public bool Split=>Kind==Activity.Fracture;
        public int Deviations {get;private set;}
        public int Syncs {get;private set;}
        public bool HasShadow=>traces>TraceDelay;
        public Stamp Shadow=>trail[(traces-1-TraceDelay)%(TraceDelay+1)];
        public bool InArchive=>P.Pos.X>245 && StoryPoint<4;
        public bool Matching=>StoryPoint==0 || StoryPoint==2;
        public bool FirstRecorded=>Ticks<markedAt+TraceDelay;
        public float HoldProgress=>Sat(heldPad/180f);
        public float GhostWait=>MathF.Max(0,(markedAt+TraceDelay-Ticks)*StepSeconds);
        public Vector3 FirstPad=>StoryPoint==0?Level.BluePad:Level.HighPad;
        public Vector3 SecondPad=>StoryPoint==0?Level.AmberPad:Level.LowPad;
        public bool PortalBlue=>InArchive || ((Ticks-portalClock)/600)%2==1;
        public int ClockToShift=>5-(Ticks-portalClock)%600/120;
        public bool InReach=>Distance(P.Pos,SplitGoal)<10;
        public string SplitLabel=>InArchive?"БОКОВАЯ ВЕТВЬ":StoryPoint==4?"ПЕРВЫЙ СИГНАЛ":Matching?"ПОВТОР   /   4 С":PortalBlue?"ПРОХОД   /   ВПЕРЁД":"ПРОХОД   /   ПЕТЛЯ";
        public string SplitMark=>AtWindow?"ОКНО":InArchive?"ОБРАТНО":StoryPoint==4?"ИСТОК":Matching?(FirstRecorded?"СЕЙЧАС":"ЭХО"):"ПОРТАЛ";
        public string SplitText=>AtWindow?"У окна   /   Смотрите вправо":StoryPoint==4?(InReach?"F   Запросить ответ":"Найдите источник"):InArchive?"F   Вернуться из петли":
            Matching?FirstRecorded?"Займите второй замок":Distance(P.Pos,FirstPad)<10?"X   Замрите на 1,5 с":"К лиловому замку":
            InReach?"F   Перейти через портал":"К вращающемуся порталу";
        public Vector3 SplitGoal=>AtWindow?Level.TimeWindow:InArchive?Level.VoidWay:StoryPoint==4?Level.PrimeDoor:
            Matching?(FirstRecorded?SecondPad:FirstPad):StoryPoint==1?Level.NearDoor:Level.ReverseDoor;
        void StartSplit()
        {
            Map=new Level(Region.Fracture);
            trail=new Stamp[TraceDelay+1];
            P.Pos=Checkpoint=StoryPoint==0?Level.Origin:StoryPoint==1?Level.AmberPad:StoryPoint==2?Level.FarDoor:StoryPoint==3?Level.LowPad:Level.ReturnVoid;
            if(StoryPoint==2 || StoryPoint==3)P.Rotation=Rot(Y,180);
            Broadcast("GENESIS   /   За стеклом твой след. Сможешь оказаться в двух местах сразу?",6);
        }
        void StepSplit()
        {
            trail[traces%(TraceDelay+1)]=new Stamp(P);traces++;
            if(AtWindow)
            {
                if(HasShadow && Distance(P.Pos,Level.TimeWindow)<18 && Vector3.Dot(Unit(Projection-P.Pos),P.Forward)>.69f)
                    if(++exposure==180)
                    {
                        Hint=Map.Guide(P.Pos,Goal);
                        Broadcast("Время повтора — четыре секунды. Займите лиловое кольцо.",5,Cue.Answer);
                    }
                return;
            }
            if(!Matching || InArchive || StoryWriteFailed)return;
            if(FirstRecorded)
            {
                if(Ticks==markedAt+TraceDelay-1)Broadcast("Эхо ушло. Запишите первую позицию снова.",3,Cue.Radio);
                return;
            }
            if(Distance(P.Pos,FirstPad)<9 && P.Velocity.Length()<4)
            {
                if(++heldPad==180)
                {
                    markedAt=Ticks;heldPad=0;Hint=Map.Guide(P.Pos,Goal);
                    Broadcast("След записан. Летите к золотому кольцу!",3,Cue.Answer);
                }
            }
            else heldPad=0;
        }
        void TeleportFlight(Vector3 at,Quaternion rotation)
        {
            P.Pos=at;P.Rotation=rotation;P.Velocity=P.Angular=P.filtered=Vector3.Zero;
            Shots.Clear();Lock=null;traces=heldPad=0;markedAt=-1000;
            Hint=Map.Guide(at,Goal);Pulse=1;Audio?.Invoke(Cue.Spiral);
            if(Partner)StartPartner();
        }
        void AdvanceSplit(Command cmd)
        {
            if(StoryWriteFailed && !cmd.Repair)return;
            if(InArchive)
            {
                if(cmd.Repair && InReach)
                    TeleportFlight(StoryPoint==1?Level.NearDoor:Level.ReverseDoor,Quaternion.Identity);
                return;
            }
            if(StoryPoint==4)
            {
                if(cmd.Repair && InReach)FinishChapter();
                return;
            }
            if(Matching)
            {
                bool paired=FirstRecorded && HasShadow && Distance(Shadow.Pos,FirstPad)<9 && Distance(P.Pos,SecondPad)<10;
                if(!paired && !StoryWriteFailed)return;
                if(!RecordPoint(StoryPoint+1,SecondPad))return;
                Syncs++;portalClock=Ticks;Broadcast("Замки совпали. Адрес портала меняется раз в пять секунд.",4,Cue.Answer);
                return;
            }
            if(!cmd.Repair || !InReach)return;
            if(!PortalBlue && !StoryWriteFailed)
            {
                Deviations++;
                TeleportFlight(Level.ReturnVoid,Quaternion.Identity);
                Broadcast("Петля ведёт назад. Нажмите F у дальнего кольца.");return;
            }
            bool first=StoryPoint==1;
            var arrival=first?Level.FarDoor:Level.ReturnVoid;
            if(!RecordPoint(StoryPoint+1,arrival))return;
            TeleportFlight(arrival,first?Rot(Y,180):Quaternion.Identity);
            Broadcast(first?"Теперь по вертикали. Дайте следу удержать верхний замок.":"Первородный   /   Наконец-то мы услышали друг друга.",5);
        }
    }
}

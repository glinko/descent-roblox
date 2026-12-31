using System;
using System.Collections.Generic;
using System.Numerics;
using static Deathsend.V;
namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3[] Knots={At(0,0,-3),Vector3.Zero,At(-6,0,0),At(7,3,4),At(-11,4,0),At(0,0,-6)};
        void CarveMirrorRun()
        {
            Room(0,0,-6);Room(0,0,0);Room(-6,0,0);Room(7,3,4);Room(-11,4,0);
            Path(N(0,0,-6),N(0,0,-3),N(0,0,0));
            if(Seed==1)
            {
                Path(N(0,0,0),N(0,-4,0),N(-6,-4,0),N(-6,0,0));
                Path(N(-6,0,0),N(-6,0,6),N(7,0,6),N(7,0,4),N(7,3,4));
                Path(N(7,3,4),N(7,3,11),N(-11,3,11),N(-11,4,11),N(-11,4,0));
                Room(-6,0,6);Room(0,-4,0);Room(7,3,11);Room(-11,3,11);
            }
            else
            {
                Path(N(-6,0,0),N(0,0,0),N(7,0,0),N(7,3,0),N(7,3,4));
                Path(N(-6,0,0),N(-11,0,0),N(-11,4,0),N(-11,4,-11),N(-11,0,-11),N(0,0,-11),N(0,0,-6));
                Path(N(0,0,0),N(0,3,0),N(0,3,4),N(7,3,4));
                Room(7,0,0);Room(0,0,-11);Room(-11,0,-11);Room(-11,4,-11);
            }
        }
    }
    public sealed partial class Sortie
    {
        readonly List<Target> farSide=new List<Target>();
        static readonly Vector3[] anchors={Level.Spindle,Level.RelayA,Level.RelayB,Level.Radiator,Level.Dock};
        public bool MirrorRun=>Kind==Activity.Reflection;
        public bool Wrecked=>MirrorRun && Map.Seed==1;
        public Level OtherLayer {get;private set;}
        public bool Aligned=>Wrecked==(StoryPoint%2==1);
        public int Changes {get;private set;}
        int lastChange=-120;
        public float LensTime=>(Ticks-lastChange)*StepSeconds;
        public bool LensClear=>OtherLayer!=null && OtherLayer.IsClear(P.Pos,Pilot.Radius+.08f);
        public bool CanSlip=>StoryPoint>0 && LensClear && Ticks-lastChange>=72;
        public Vector3 ActiveRelay=>anchors[StoryPoint];
        Vector3 Socket()
        {
            var best=Level.Hub;float d=float.MaxValue;
            foreach(var k in Level.Knots)
            {
                float l=Distance(k,P.Pos);
                if(l<d){best=k;d=l;}
            }
            return best;
        }
        public Vector3 MirrorRunGoal=>Aligned?ActiveRelay:Socket();
        public string MirrorRunMark=>!Aligned?"СДВИГ":StoryPoint==0?"ЛИНЗА":StoryPoint==4?"АНГАР":"РЕЛЕ";
        public string MirrorRunText=>!Aligned?(CanSlip?"Tab   Сменить слой":"Найдите общий участок"):
            Distance(P.Pos,ActiveRelay)<12?(StoryPoint==0?"F   Взять линзу":StoryPoint==4?"F   Записать координаты":"F   Считать реле"):
            StoryPoint==0?"Заберите линзу":StoryPoint==4?"Назад в ангар":"Реле   /   "+StoryPoint+" из 3";
        public string MirrorRunLabel=>Wrecked?"СЛОЙ II   /   РУИНЫ":"СЛОЙ I   /   СТАНЦИЯ";
        void StartMirrorRun()
        {
            Map=new Level(Region.Reflection,0);OtherLayer=new Level(Region.Reflection,1);
            P.Pos=Checkpoint=StoryPoint==0?Level.Dock:anchors[StoryPoint-1];
            Spawn(GuardRole.Warden,Level.RelayB+X*12+Z*13);
            Spawn(GuardRole.Flanker,Level.At(-11,0,-11),Level.At(-11,0,-11)+Y*15,Level.At(-11,0,-11)+X*16);
            StashLayer();
            Spawn(GuardRole.Hunter,Level.At(0,-4,0),Level.At(0,-4,0)+X*10,Level.At(0,-4,0)-X*19);
            Spawn(GuardRole.Warden,Level.At(7,3,11)+Y*10);
            Spawn(GuardRole.Warden,Level.Radiator-X*9);
            if(StoryPoint%2==0)StashLayer();
            Broadcast(StoryPoint==0?"Пилот 427   /   Помнишь наш ангар? Я видел, как он сгорел.":"Линза синхронизирована с последним сигналом.");
        }
        void StashLayer()
        {
            (Map,OtherLayer)=(OtherLayer,Map);
            var old=Targets.ToArray();
            Targets.Clear();Targets.AddRange(farSide);farSide.Clear();farSide.AddRange(old);
            Shots.Clear();Lock=null;wake=new Wake();
        }
        void PhaseLens()
        {
            if(StoryPoint==0){Say("Найдите линзу");return;}
            if(!CanSlip){Say(LensClear?"Линза заряжается":"В другом слое здесь стена");return;}
            StashLayer();Changes++;lastChange=Ticks;
            Hint=Map.Guide(P.Pos,Goal);Pulse=1;
            Audio?.Invoke(Cue.Fork);
            if(Changes==1)Broadcast("GENESIS   /   Тот же ангар. В этой записи стрелял я.");
        }
        void StepMirrorRun()
        {
            if(Wrecked && Ticks%36==0)Burst(P.Pos+P.Forward*22+P.Up*8,0xfe7233,3,4);
        }
        void AdvanceMirrorRun(Command cmd)
        {
            if(!cmd.Repair || !Aligned || Distance(P.Pos,ActiveRelay)>=12)return;
            if(StoryPoint==4){FinishChapter();return;}
            if(!RecordPoint(StoryPoint+1,ActiveRelay))return;
            Broadcast(StoryPoint==1?"Линза активна. Нажмите Tab на общем участке.":
                StoryPoint==2?"Реле 1   /   На приказ о слиянии пришли два разных ответа.":
                StoryPoint==3?"Реле 2   /   Оба ответа подписаны одним кодом. Твоим.":
                "Реле 3   /   Источник найден в разломе. Вернись в ангар.");
        }
    }
}

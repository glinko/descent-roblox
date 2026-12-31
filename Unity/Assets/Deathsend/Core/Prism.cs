using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Continuity
    {
        public int ChoirMask {get;private set;}
        public bool IrisCleared {get;private set;}
        public bool HasIrisData=>ChoirMask!=0 || IrisCleared;
        internal bool OpenChoir(int i)=>i>=0 && i<2 && (ChoirMask & (1<<i))==0 &&
            Commit(()=>ChoirMask|=1<<i);
        internal bool QuietHeart()=>ChoirMask==3 && Commit(()=>{ChoirMask=0;IrisCleared=true;});
    }

    public sealed partial class Sortie
    {
        public bool Prism=>Kind==Activity.Prism;
        public int Choir {get;private set;}
        public bool CanSwitchChoir=>Prism && Profile.ChoirMask==0 && !InCombat && !Ended && !IrisWriteFailed;
        public bool IrisWriteFailed {get;private set;}
        public bool InCombat=>Prism && Targets.Count>0 && !HeartSilent;
        public bool HeartSilent=>Regent!=null && !Regent.Alive;
        public bool Throne=>Prism && Map.IrisOpen;
        public int BreakTicks {get;private set;}
        public int WaveCount {get;private set;}
        public Target Guardian=>Prism && !Throne && Targets.Count>0?Targets[0]:null;
        public Target Priority
        {
            get
            {
                if(!Throne)return Guardian;
                if(Reflectors>0)
                {
                    if(Lock?.Type==Actor.Mirror && Lock.Alive)return Lock;
                    foreach(var t in Targets)if(t.Alive && t.Type==Actor.Mirror)return t;
                }
                return Regent;
            }
        }
        public Vector3 IrisGoal=>InCombat?Priority.Pos:Throne?Level.Sanctum:Level.Choirs[Choir];
        public string IrisBeacon=>!InCombat?(Throne?"СЕРДЦЕ":Choir==0?"НИЗ":"ВЕРХ"):
            Throne?(Reflectors>0?"ЗЕРКАЛО":"МАТКА"):Choir==0?"ЖНЕЦ":"ТКАЧ";
        public string IrisObjective=>IrisWriteFailed?"F    Повторить запись":HeartSilent?"Станция затихает":
            !InCombat?(Throne?"Пройдите в сердце Ириса":Choir==0?"Найдите нижний хор":"Найдите верхний хор"):
            Throne?(Reflectors>0?"Сбейте зеркала    "+(3-Reflectors)+" / 3":Frenzy?"Добейте Матку":"Огонь по ядру Матки"):
            Choir==0?"Уничтожьте Жнеца":"Уничтожьте Ткача";

        void StartIris()
        {
            State=Phase.Contract;
            Map=new Level(Region.Iris,17,Profile.ChoirMask==3);
            Choir=Profile.ChoirMask==1?1:0;
            P.Pos=Checkpoint=Throne?Level.Threshold:Profile.ChoirMask==0?Level.Aperture:Level.Choirs[1-Choir];
            P.Rotation=Face(Map.Guide(P.Pos,IrisGoal)-P.Pos);
            if(Throne)Refill();
        }
        void SwitchChoir()
        {
            if(!CanSwitchChoir)return;
            Choir=1-Choir;
            Hint=Map.Guide(P.Pos,Goal);
        }
        void Refill()
        {
            Supplies.Add(new Supply(Level.Threshold+Z*18));
            Supplies.Add(new Supply(Level.Threshold+Z*40,true));
        }
        void AdvanceIris(bool retry)
        {
            if(!InCombat && !HeartSilent)
            {
                if(Throne)
                {
                    if(P.Pos.Z>294)CrownRegent();
                    return;
                }
                for(int i=0;i<2;i++)
                {
                    if((Profile.ChoirMask & 1<<i)!=0 || Distance(P.Pos,Level.Choirs[i])>=62)continue;
                    Choir=i;
                    var a=Level.Choirs[i];
                    Targets.Add(i==0?new Target(Actor.Reaper,a+Y*8,245,4.1f):new Target(Actor.Weaver,a+Y*9,315,4.6f));
                    Say(i==0?"Жнец готовит рывок":"Ткач расставляет сеть");
                    Audio?.Invoke(Cue.Radio);Hint=Map.Guide(P.Pos,Goal);return;
                }
                return;
            }
            if(IrisWriteFailed && !retry)return;
            if(HeartSilent)
            {
                if(BreakTicks<276)
                {
                    if(BreakTicks%28==0)
                    {
                        float t=BreakTicks*.051f;
                        Burst(Regent.Pos+(X*Cos(t)+Y*Sin(t))*(13-BreakTicks*.04f),0xffc07f,34,30);
                    }
                    BreakTicks++;return;
                }
                IrisWriteFailed=!Profile.QuietHeart();
                if(!IrisWriteFailed){State=Phase.Won;Score+=2000;Audio?.Invoke(Cue.System);}
                return;
            }
            if(Guardian==null || Guardian.Alive)return;
            IrisWriteFailed=!Profile.OpenChoir(Choir);
            if(IrisWriteFailed){Say("Нет записи на диск");return;}
            Targets.Clear();Shots.Clear();Lock=null;AttackClock=0;
            Checkpoint=Level.Choirs[Choir];
            Supplies.Add(new Supply(Checkpoint));
            if(Profile.ChoirMask==3)
            {
                Map=new Level(Region.Iris,17,true);
                Refill();Say("Открыт путь к Матке");
            }
            else {Choir=1-Choir;Say("Остался один хор");}
            Hint=Map.Guide(P.Pos,Goal);Audio?.Invoke(Cue.System);
        }
    }
}

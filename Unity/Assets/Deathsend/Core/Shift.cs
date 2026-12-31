using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Continuity
    {
        public bool ShiftCleared {get;private set;}
        public bool RecorderSaved {get;private set;}
        public int BestEvacuation {get;private set;}
        internal bool EscapeFault(bool recorder)
        {
            if(ShiftCleared && (!recorder || RecorderSaved))return true;
            return Commit(()=>{ShiftCleared=true;RecorderSaved|=recorder;});
        }
        internal bool RecordEvacuation(int ticks)
        {
            if(!RecorderSaved || ticks<1 || ticks>120*86400)return false;
            return BestEvacuation>0 && BestEvacuation<=ticks || Commit(()=>BestEvacuation=ticks);
        }
    }

    public sealed partial class Sortie
    {
        public const int EscapeSeconds=60;
        public bool Shifting=>Kind==Activity.Shift;
        public bool Sprint=>Kind==Activity.Evacuation;
        public bool Racing=>Kind==Activity.Racing || Sprint;
        public bool Rupture=>Shifting && Map.Sealed;
        public bool CanDivert=>Rupture && !Carrying && !Ended;
        public bool ShiftWriteFailed {get;private set;}
        public bool CalderaPassed {get;private set;}
        public float QuakeAge=>Rupture?(Ticks-collapseTick)*StepSeconds:0;
        public bool TimedOut=>Rupture && State==Phase.Lost && Remaining<=0;
        public int PreviousTime {get;private set;}
        public int VentHits {get;private set;}
        int collapseTick,ventCooldown;
        // Direction changes are suggestions. Crossing a berth works even when
        // the pilot ignores the plotted course or switches tracks at the last turn.
        public Vector3 ShiftGoal=>!Rupture?Level.Bore:Salvage?Level.Lens:
            Carrying || CalderaPassed?Level.Origin:Level.Basin;
        public string ShiftMarker=>!Rupture?"БУРОВАЯ":Salvage?"ЗАПИСЬ":
            Carrying || CalderaPassed?"ШЛЮЗ":"КАЛЬДЕРА";
        public string ShiftObjective=>!Rupture?"Проверьте буровую":Salvage?"Заберите самописец":
            Carrying?"Доставьте запись к шлюзу":CalderaPassed?"К аварийному шлюзу":"Уходите через кальдеру";

        void StartShift()
        {
            int seed=Profile?.Seed??17;
            if(Sprint)
            {
                if(Profile==null || !Profile.RecorderSaved)throw new InvalidOperationException("Flight recorder required");
                PreviousTime=Profile.BestEvacuation;
                Map=Level.Evacuation(seed,true);State=Phase.Race;
                P.Pos=Checkpoint=Level.Bore;
                P.Rotation=Face(X);
                Say("Эвакуация   /   Пройдите все ворота");
            }
            else
            {
                Map=new Level(Region.Fault,seed);
                State=Phase.Contract;
                P.Pos=Checkpoint=Level.Origin;
                Say("A-17   /   Пропал сигнал буровой");
            }
        }

        void ChooseShiftPath()
        {
            if(!CanDivert)return;
            Salvage=!Salvage;
            Hint=Map.Guide(P.Pos,ShiftGoal);
            Say(Salvage?"Маяк самописца   /   Чёрная жила":"Короткий путь   /   Кальдера");
            Audio?.Invoke(Cue.Radio);
        }

        public static readonly Vector3 EastVent=Level.At(8,-3,8), WestVent=Level.At(-10,-6,2);
        public float VentPhase(bool east)=>((Ticks-collapseTick+(east?0:192))%480)/480f;
        public bool VentLive(bool east)=>VentPhase(east)>=.68f;
        public bool NearVent(out bool east)
        {
            east=Distance(P.Pos,EastVent)<48;
            return Rupture && (east || Distance(P.Pos,WestVent)<48);
        }
        void Vent(bool east)
        {
            int phase=(Ticks-collapseTick+(east?0:192))%480;
            if(phase==265)Audio?.Invoke(Cue.Radio);
            if(!VentLive(east))return;
            Vector3 vent=east?EastVent:WestVent;
            if(Ticks%5==0)Burst(vent+(east?Z:X)*7,0xff7d32,4,13);
            if(Ticks<ventCooldown || Distance(P.Pos,vent)>9.5f)return;
            ventCooldown=Ticks+(480-phase);
            VentHits++;
            float hit=Using(Ability.Plates)?5:20;
            float shield=Min(P.Shield,hit);
            P.Shield-=shield;P.Armor=Max(0,P.Armor-hit+shield);
            Hurt=.27f;
            Audio?.Invoke(shield>0?Cue.Shield:Cue.Hull);
            Say("Выброс   /   Урон "+(int)hit);
            if(P.Armor<=0)State=Phase.Lost;
        }

        void AdvanceShift(Vector3 before)
        {
            if(!Rupture)
            {
                if(Distance(P.Pos,Level.Bore)>9)return;
                // Build the post-event mesh from the same topology used for the
                // ray casts and navigation. An invalid world cannot start a clock.
                var sealedMap=Level.Evacuation(Map.Seed,false);
                if(!sealedMap.CanEvacuate(P.Pos)){Say("Нет пути к шлюзу");return;}
                Map=sealedMap;
                collapseTick=Ticks;deadline=Ticks+120*EscapeSeconds;
                Pulse=1;Beam=0;Shots.Clear();
                Hint=Map.Guide(P.Pos,ShiftGoal);
                Burst(Level.Fracture-Y*12,0xff9c4a,72,16);
                Burst(Level.Bore,0xffc774,38,17);
                Audio?.Invoke(Cue.Hull);
                Say("Обвал!   /   Шахта перекрыта");
                return;
            }
            if(Ticks>=deadline)
            {
                State=Phase.Lost;
                Audio?.Invoke(Cue.Hull);
                return;
            }
            if(NearVent(out bool east))Vent(east);
            if(Ended)return;
            // Sweep the pickup sphere too, so a blink cannot skip the recorder.
            var d=P.Pos-before;
            bool Passed(Vector3 point,float radius)
            {
                float a=Sat(Vector3.Dot(point-before,d)/Max(.0001f,d.LengthSquared()));
                return Distance(before+d*a,point)<radius;
            }
            if(!Carrying && (Passed(Level.Lens,7) || WithinReach(Level.Lens,7)))
            {
                Carrying=true;Salvage=false;Pulse=.9f;
                Burst(Level.Lens,0xffbd56,34,10);
                Hint=Map.Guide(P.Pos,ShiftGoal);
                Audio?.Invoke(Cue.Shield);Say("Запись на борту   /   К шлюзу");
            }
            if(!CalderaPassed && Passed(Level.Basin,14))
            {
                CalderaPassed=true;Pulse=.7f;
                Hint=Map.Guide(P.Pos,ShiftGoal);
                Audio?.Invoke(Cue.Hit);Say("Кальдера   /   Вверх по шахте");
            }
            if(!Passed(Level.Origin,8))return;
            State=Phase.Won;
            if(Profile!=null && !Profile.EscapeFault(Carrying))ShiftWriteFailed=true;
            Audio?.Invoke(Cue.Hit);
        }
    }
}

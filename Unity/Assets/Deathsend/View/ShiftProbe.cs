using System;
using N=System.Numerics;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        int shiftChart;
        void ShiftTrial(int width,int height)
        {
            var s=session;
            void Press(Frame f)=>s.Update(f,width,height);
            int n=framesInStage;
            bool deep=stage==26,drill=stage==27;
            if(n==1)
            {
                shiftChart=0;
                if(stage==25)Press(new Frame{Click=true,Cursor=new N.Vector2(340,s.Height-61)*s.Scale});
                else Press(new Frame{Shift=true});
                if(drill)Press(new Frame{Location=true});
                if(s.Choice!=(drill?Activity.Evacuation:Activity.Shift))
                    throw new InvalidOperationException("Shift selection "+s.Choice);
                Capture(drill?"shift-drill-bay":"shift-bay");
                return;
            }
            if(n==4)
            {
                Press(new Frame{Action=true});
                if(s.Cockpit)Press(new Frame{Camera=true});
                return;
            }
            if(n<5)return;
            var g=s.Game;
            if(s.Mode==ScreenMode.Report)
            {
                if(g.State!=Phase.Won || g.Carrying!=deep || s.Profile.RecorderSaved!=(deep||drill) ||
                    !s.Profile.ShiftCleared || drill && (s.Profile.BestEvacuation!=g.Ticks || g.Gate!=11) ||
                    s.Profile.Completed!=4 || !s.Profile.EscortPaid || g.ShiftWriteFailed)
                    throw new InvalidOperationException($"Shift settlement {stage} {g.State} gate={g.Gate} ticks={g.Ticks} record={s.Profile.BestEvacuation} at {g.P.Pos}");
                if(++reportFrames==2)Capture(deep?"shift-saved":drill?"shift-record":"shift-out");
                if(reportFrames==6)
                {
                    Log?.Invoke($"DEATHSEND SHIFT course={drill} caldera={g.CalderaPassed} recorder={g.Carrying} hits={g.VentHits} ticks={g.Ticks} gates={g.Gate} best={s.Profile.BestEvacuation}");
                    Press(new Frame{Tab=true});
                    Next();
                }
                return;
            }
            if(g.Rupture && shiftChart<12)
            {
                shiftChart++;
                if(shiftChart<6)Press(new Frame{Dt=10*Sortie.StepSeconds,Controls=new Command{Brake=true}});
                if(shiftChart==4)Capture("shift-fall");
                if(shiftChart==6)Press(new Frame{Chart=true});
                if(shiftChart==7 && deep)Press(new Frame{Tab=true});
                if(shiftChart==8)
                {
                    if(s.Mode!=ScreenMode.Map || g.Salvage!=deep)throw new InvalidOperationException("Shift map");
                    Capture(deep?"shift-deep-map":"shift-short-map");
                }
                if(shiftChart==12)Press(new Frame{Chart=true});
                return;
            }
            for(int j=0;j<10 && s.InFlight;j++)
            {
                var p=g.P;
                var point=g.Hint;
                if(drill && V.Distance(p.Pos,g.Goal)<12)point=g.Goal+g.Map.Directions[g.Gate]*4;
                var q=N.Quaternion.Inverse(p.Rotation);
                var target=point-p.Pos;
                var local=V.Apply(q,V.Unit(target));
                var turn=new N.Vector2(MathF.Atan2(local.X,local.Z),-MathF.Asin(Math.Clamp(local.Y,-1,1)))*.056f;
                Press(new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,Camera=drill && g.Gate>=9 && !s.Cockpit,
                    Controls=new Command{Move=V.Apply(q,V.Limit(target/13,1))}});
                if(g.Rupture && shiftChart==0)break;
            }
            var at=g.P.Pos;
            if(drill)
            {
                if(g.Gate==3)Capture("shift-course");
            }
            else if(!g.Rupture && V.Distance(at,Level.Bore)<56)Capture("shift-drill");
            else if(g.Rupture)
            {
                if(!deep && V.Distance(at,Level.Basin)<59)Capture("shift-caldera");
                if(g.CalderaPassed && V.Distance(at,Sortie.EastVent)<37)Capture("shift-gas");
                if(deep && !g.Carrying && V.Distance(at,Level.Lens)<55)Capture("shift-recorder");
                if(g.Carrying && V.Distance(at,Level.Origin)<68)Capture("shift-exit");
            }
            if(n>1400)throw new InvalidOperationException($"Shift stalled {stage} {g.State} at {at}");
        }
    }
}

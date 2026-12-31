using System;
using N=System.Numerics;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        void SystemsTrial(int width,int height)
        {
            var s=session;
            void Press(Frame f)=>s.Update(f,width,height);
            int f=framesInStage;
            if(stage<21)
            {
                if(f==1)
                {
                    if(stage>15)Press(new Frame{Right=true});
                    if(s.Choice!=Activity.Deathmatch || s.Index!=stage-15)throw new InvalidOperationException("System selection "+stage);
                    Press(new Frame{Action=true});
                    if(s.Cockpit)Press(new Frame{Camera=true});
                    return;
                }
                var sortie=s.Game;
                Press(new Frame{Dt=4*Sortie.StepSeconds,Controls=new Command{Activate=f==10,Move=V.Z}});
                if(f==16)
                {
                    if(sortie.ActiveLeft<=0 || sortie.Cooldown<=0 || (s.Index==0 && sortie.EchoCount==0))
                        throw new InvalidOperationException("System inactive "+s.Index);
                    Capture("system-"+s.Index);
                    Log?.Invoke($"DEATHSEND ABILITY {s.Hull.System} active={sortie.ActiveLeft} cooldown={sortie.Cooldown} echoes={sortie.EchoCount}");
                }
                if(f==19 && s.Index==5)
                {
                    Press(new Frame{Camera=true});
                    Capture("shield-cockpit");
                }
                if(f==24)
                {
                    if(s.Cockpit)Press(new Frame{Camera=true});
                    Press(new Frame{Back=true});Press(new Frame{Tab=true});Next();
                }
                return;
            }
            bool direct=stage==22;
            if(f==1)
            {
                Press(new Frame{Haul=true});
                if(!direct)Press(new Frame{Cargo=true});
                if(s.Planned!=(direct?4:1) || s.Choice!=Activity.Haul)throw new InvalidOperationException("Haul manifest");
                Capture("haul-bay-"+stage);
                return;
            }
            if(f==4){Press(new Frame{Action=true});return;}
            if(f<5)return;
            var g=s.Game;
            if(f==5)Press(new Frame{Chart=true});
            if(f==6 && direct)Press(new Frame{Tab=true});
            if(f==7)
            {
                if(s.Mode!=ScreenMode.Map || !g.Sleeping || g.Run.Bypass==direct)throw new InvalidOperationException("Unsafe route planning");
                Capture(direct?"haul-lift-map":"haul-quiet-map");
            }
            if(f==10)Press(new Frame{Chart=true});
            if(f<=10)return;
            if(s.Mode==ScreenMode.Report)
            {
                if(g.State!=Phase.Won || g.Run.Alert!=direct || g.Run.UsedLift!=direct || g.Run.Ticks==0 ||
                   (!direct && g.Run.Damage!=0) || s.Profile.Completed!=4)throw new InvalidOperationException("Haul result "+stage);
                if(++reportFrames==2)Capture("haul-result-"+stage);
                if(reportFrames==7)
                {
                    Log?.Invoke($"DEATHSEND HAUL mass={g.Hold} lift={g.Run.UsedLift} alarm={g.Run.Alert} ticks={g.Run.Ticks} damage={g.Run.Damage} distances={g.QuietLength}/{g.LiftLength}");
                    Press(new Frame{Tab=true});
                    if(direct)Press(new Frame{Right=true});
                    Next();
                }
                return;
            }
            for(int j=0;j<6 && s.InFlight;j++)
            {
                var p=g.P;
                var q=N.Quaternion.Inverse(p.Rotation);
                var target=g.Hint-p.Pos;
                var local=V.Apply(q,V.Unit(target));
                var turn=new N.Vector2(MathF.Atan2(local.X,local.Z),-MathF.Asin(Math.Clamp(local.Y,-1,1)))*.056f;
                Press(new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,Camera=direct && !s.Cockpit && V.Distance(g.Goal,p.Pos)<74,
                    Controls=new Command{Move=V.Apply(q,V.Limit(target/13,1))}});
            }
            if(!direct && g.Ticks>=540)Capture("haul-quiet");
            if(direct && !g.Run.Alert && V.Distance(g.P.Pos,Level.Sill)<62)Capture("haul-detector");
            if(direct && g.Run.Alert && V.Distance(g.P.Pos,Level.Spindle)<65)Capture("haul-alarm");
        }
    }
}

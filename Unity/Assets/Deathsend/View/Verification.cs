using System;
using System.Collections.Generic;
using N=System.Numerics;

namespace Deathsend
{
    // The same input script is used by the headless simulation, Editor Play and the Windows Player.
    internal sealed partial class Verification
    {
        readonly Session session;
        readonly Action<string> writeFrame,Log;
        readonly HashSet<string> captured=new HashSet<string>();
        int stage,framesInStage,probeFrame,reportFrames;
        readonly HashSet<string> charts=new HashSet<string>();
        string chartName;
        int chartFrame;
        public bool Done {get;private set;}
        public Verification(Session session,Action<string> capture,Action<string> log)
        {
            this.session=session; writeFrame=capture; Log=log;
        }
        void Capture(string name)
        {
            if(captured.Add(name)) writeFrame(name);
        }
        // Fly Meltdown with the same inputs as a player. Never move the pilot or targets directly.
        void Meltdown(int width,int height)
        {
            var s=session;
            var g=s.Game;
            if(g==null || g.Kind!=Activity.Meltdown)throw new InvalidOperationException("Meltdown unavailable");
            if(s.Mode==ScreenMode.Report)
            {
                if(g.State!=Phase.Won || !g.Carrying || s.Record!=g.Score)
                    throw new InvalidOperationException("Meltdown extraction failed");
                if(++reportFrames==2)Capture("extraction");
                if(reportFrames>=7)
                {
                    s.Update(new Frame{Tab=true},width,height);
                    if(s.Mode!=ScreenMode.Bay)throw new InvalidOperationException("No return from Meltdown");
                    Next();
                }
                return;
            }
            if(!s.InFlight)throw new InvalidOperationException("Meltdown interrupted");
            var p=g.P;
            for(int i=0;i<6 && s.InFlight;i++)
            {
                bool escape=g.State==Phase.Escape;
                var target=g.State==Phase.Reactor?g.Reactor:g.Goal==Level.RelayA?g.A:g.B;
                bool attack=!escape && V.Distance(p.Pos,target.Pos)<46 && g.Map.Visible(p.Pos,target.Pos,target!=g.Reactor);
                var q=N.Quaternion.Inverse(p.Rotation);
                var d=V.Apply(q,V.Unit((attack?target.Pos:g.Hint)-p.Pos));
                var look=new N.Vector2(MathF.Atan2(d.X,d.Z),-MathF.Asin(Math.Clamp(d.Y,-1,1)));
                bool firing=attack && d.Z>.991f;
                s.Update(new Frame{Dt=Sortie.StepSeconds,Delta=look*(.06f/.0038f),
                    Tab=escape && !g.Carrying && !g.Salvage,
                    Controls=new Command{Move=attack?N.Vector3.Zero:V.Apply(q,V.Limit((g.Hint-p.Pos)/15,1)),
                        Brake=attack,Fire=firing,Salvo=firing && g.Lock==g.Reactor && p.Missiles==6}},width,height);
            }
            if(g.State==Phase.Relays && g.Beam>0 && g.Confirm>0)Capture("relay-hit");
            if(g.State==Phase.Reactor && g.Reactor.Hp<g.Reactor.MaxHp && g.Beam>0)Capture("reactor-hit");
            int outbound=0;
            foreach(var shot in g.Shots)if(shot.Lock==g.Reactor && shot.Age>.12f)outbound++;
            if(outbound==3)Capture("salvo");
            if(g.State==Phase.Escape)
            {
                Capture("meltdown");
                if(g.Carrying)Capture("recorder");
            }
        }
        bool seenCover;
        void Pursuit(int width,int height)
        {
            var s=session;
            if(framesInStage==1)
            {
                s.Update(new Frame{Click=true,Cursor=new N.Vector2(s.Width*.5f-220,120)*s.Scale},width,height);
                s.Update(new Frame{Action=true},width,height);
                if(s.Game?.Kind!=Activity.Deathmatch)throw new InvalidOperationException("Guard trial unavailable");
                return;
            }
            // Bait the nearest patrol into the west tunnel. Look back at its entrance.
            var g=s.Game;
            var foe=g.Targets[0];
            if(!s.InFlight || g.Ticks>120*9)throw new InvalidOperationException("Guard failed to follow through the bend");
            for(int n=0;n<6;n++)
            {
                var p=g.P;
                var q=N.Quaternion.Inverse(p.Rotation);
                var d=V.Apply(q,V.Unit(Level.Dock+V.Z*4-p.Pos));
                var turn=new N.Vector2(MathF.Atan2(d.X,d.Z),-MathF.Asin(Math.Clamp(d.Y,-1,1)))*.056f;
                var move=g.Ticks<210?N.Vector3.Zero:V.Limit((Level.Dock-V.X*94-p.Pos)/12,1);
                s.Update(new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,Controls=new Command{Move=V.Apply(q,move)}},width,height);
            }
            if(g.Ticks>210 && !g.Map.Visible(foe.Pos,g.P.Pos) && foe.Guard.State==Posture.Chase)seenCover=true;
            if(!seenCover || !foe.Guard.Engaged || foe.Pos.X>-51 || foe.Guard.Fired<1)return;
            if(++reportFrames==1)
            {
                Log?.Invoke($"DEATHSEND AI corner reacquired at {g.Time:F2}s, west {-foe.Pos.X:F0}m");
                Capture("ai-pursuit");
            }
            if(reportFrames==6)
            {
                s.Update(new Frame{Back=true},width,height);
                s.Update(new Frame{Tab=true},width,height);
                if(!s.Bay)throw new InvalidOperationException("Trial debrief");
                Next();
            }
        }
        // Repeat with a straight run into the central room. The pilot gives neither
        // guard a hint. The second one must actually get there and wait out of sight.
        int warned,concealed,pounce;
        void Crossfire(int width,int height)
        {
            var s=session;
            if(framesInStage==1)
            {
                s.Update(new Frame{Click=true,Cursor=new N.Vector2(s.Width*.5f-220,120)*s.Scale},width,height);
                s.Update(new Frame{Action=true},width,height);
                if(s.Game?.Kind!=Activity.Deathmatch)throw new InvalidOperationException("Patrol trial unavailable");
                s.Update(new Frame{Camera=true},width,height);
                return;
            }
            var g=s.Game;
            var lead=g.Targets[0];var wing=g.Targets[2];
            if(!s.InFlight || g.Ticks>5*120)throw new InvalidOperationException("Squad did not converge");
            for(int n=0;n<6;n++)
            {
                var p=g.P;
                var q=N.Quaternion.Inverse(p.Rotation);
                // Look toward the right branch as we emerge. World course stays straight.
                var look=V.Unit(V.Z+V.X*V.Sat((g.Ticks-162)/110f)*.98f);
                var local=V.Apply(q,look);
                var turn=new N.Vector2(MathF.Atan2(local.X,local.Z),-MathF.Asin(Math.Clamp(local.Y,-1,1)))*.056f;
                s.Update(new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,Controls=new Command
                    {Move=V.Apply(q,V.Limit((Level.Hub-p.Pos)/17,1))}},width,height);
                if(g.RadioFlash && warned==0 && g.Wing==wing && wing.Guard.Cutting)warned=g.Ticks;
                if(wing.Guard.State==Posture.Ambush && !g.Map.Visible(p.Pos,wing.Pos) && concealed==0)concealed=g.Ticks;
                if(g.Crossfire && pounce==0 && lead.Guard.Engaged)pounce=g.Ticks;
            }
            if(g.Ticks==120 && warned>0)Capture("squad-alert");
            if(pounce==0)return;
            if(g.Ticks-pounce>=27 && g.Ticks-pounce<33)Capture("squad-ambush");
            if(g.Ticks-pounce<80)return;
            if(!(warned>0 && concealed>warned && pounce>concealed && wing.Guard.Fired>0 && lead.Guard.Fired>0 &&
                g.Calls==1 && g.Ambushes==1))throw new InvalidOperationException("Unverified crossfire");
            Capture("squad-crossfire");
            if(g.Ticks-pounce<102)return;
            Log?.Invoke($"DEATHSEND SQUAD radio={warned} concealed={concealed} ambush={pounce} shots={lead.Guard.Fired}+{wing.Guard.Fired}");
            s.Update(new Frame{Camera=true},width,height);
            s.Update(new Frame{Back=true},width,height);
            s.Update(new Frame{Tab=true},width,height);
            Next();
        }
        void Next()
        {
            Log?.Invoke("DEATHSEND STEP "+stage+" "+session.Mode+" "+session.Choice+" • deliveries "+session.Profile.Completed);
            stage++; framesInStage=0; reportFrames=0;
        }
        public void Tick(int width,int height)
        {
            if(++probeFrame>52500)throw new InvalidOperationException("Probe timeout in stage "+stage);
            framesInStage++;
            var s=session;
            void PressFrame(Frame data)=>s.Update(data,width,height);
            void Click(float x,float y)=>PressFrame(new Frame{Click=true, Cursor=new N.Vector2(x,y)*s.Scale});
            if(stage==0)
            {
                // Fixed-time yard inspection via the same keyboard, drag, wheel and flight commands.
                int f=framesInStage;
                if(f<=37)
                {
                    PressFrame(new Frame{Dt=.025f,Right=f>1 && f%6==1});
                    if(f%6==4)Capture("bay-"+s.Index);
                }
                else if(f<=56)
                {
                    PressFrame(new Frame{Dt=.055f,Inspect=f==38});
                    if(f==40)Capture("striker-scan");
                    if(f==55)Capture("striker-turn");
                }
                else if(f<=80)
                {
                    int slot=(f-57)%4;
                    PressFrame(new Frame{Dt=.04f,Right=slot==0});
                    if(slot==2)Capture("inspect-"+s.Index);
                }
                else if(f<=108)
                {
                    PressFrame(new Frame{Dt=.04f,Left=f<=83,Click=f==84,Held=f==84,
                        Cursor=new N.Vector2(s.Width*.5f,s.Height*.5f)*s.Scale,
                        Delta=f==84?new N.Vector2(-170,51):N.Vector2.Zero,Wheel=f==84?1:0});
                    if(f==85)Capture("venom-rise");
                    if(f==93)Capture("venom-dive");
                    if(f==108 && (!s.Inspect || s.Index!=3 || s.Zoom<=1 || s.Angle<=-120))
                        throw new InvalidOperationException("Venom inspection failed");
                }
                else if(f==109)PressFrame(new Frame{Reset=true});
                else if(f==110)PressFrame(new Frame{Back=true});
                else if(f==111)Click(99,s.Height-60);
                else if(f==112)PressFrame(new Frame{Action=true});
                else if(f<153)
                {
                    if(!s.InFlight || !s.Game.Free || s.Game.P.Ship.Key!="Venom_Crest")
                        throw new InvalidOperationException("Expected Venom in free flight");
                    PressFrame(new Frame{Dt=.02f,Controls=new Command{Move=V.Z,Boost=f>=141}});
                    if(f==130)Capture("venom-flight");
                    if(f==147)Capture("venom-boost");
                }
                else if(f==153)PressFrame(new Frame{Back=true});
                else if(f==154)PressFrame(new Frame{Tab=true});
                else if(f<=157)PressFrame(new Frame{Left=true});
                else
                {
                    Click(s.Width*.5f-160,120);
                    if(!s.Bay || s.Index!=0 || s.Choice!=Activity.Racing || s.Inspect)
                        throw new InvalidOperationException("Carrier selection");
                    Log?.Invoke("DEATHSEND FLEET 6 hulls, 6 closeups, radar sweep, Venom cruise and boost");
                    Next();
                }
                return;
            }
            if(stage==1 || stage==2 || stage==3 || stage==4 || stage==5 || stage==11 || stage==12)
            {
                if(s.Mode==ScreenMode.Bay)
                {
                    if(framesInStage==1 && stage==11)Click(s.Width*.5f+160,120);
                    if(framesInStage==1 && stage==12){Click(s.Width*.5f-160,120);PressFrame(new Frame{Location=true});}
                    if(framesInStage==2) Capture("mode-"+stage);
                    if(stage==4 && framesInStage==3)
                    {
                        PressFrame(new Frame{Workshop=true});
                        if(s.Mode!=ScreenMode.Workshop)throw new InvalidOperationException("Workshop unavailable");
                        return;
                    }
                    if(framesInStage>=5) Click(s.Width*.5f,s.Height-60);
                    return;
                }
                if(s.Mode==ScreenMode.Workshop)
                {
                    if(framesInStage==5)Capture("workshop");
                    if(framesInStage==7)Click(s.Width*.5f+266,s.Height*.5f-34);
                    if(framesInStage==9)Capture("capacitor");
                    if(framesInStage==11)
                    {
                        if(s.Profile.Installed(s.Index)!=Module.Capacitor)throw new InvalidOperationException("Missing module");
                        PressFrame(new Frame{Back=true});
                    }
                    return;
                }
                if(s.Mode==ScreenMode.Report)
                {
                    if(stage==11 && !s.Profile.Lift || stage==12 && (s.Game.Map.World!=Region.Rift || s.Game.Gate!=16))throw new InvalidOperationException("Expansion missing");
                    if(s.Game.State!=Phase.Won)throw new InvalidOperationException("Lost stage "+stage);
                    if(++reportFrames==2)Capture("result-"+stage);
                    if(reportFrames>=7)
                    {
                        PressFrame(new Frame{Tab=true});
                        if(!s.Bay)throw new InvalidOperationException("Dock");
                        if(stage==1)Click(s.Width*.5f-220,120);
                        if(stage>=2 && stage<5 && s.Choice!=Activity.Campaign)
                            throw new InvalidOperationException("Campaign unavailable");
                        Next();
                    }
                    return;
                }
                if(s.Mode==ScreenMode.Map)
                {
                    chartFrame++;
                    if(chartFrame==2)Capture(chartName);
                    if(chartFrame==3)PressFrame(new Frame{Held=true,Delta=new N.Vector2(230,20)});
                    if(chartFrame==5)PressFrame(new Frame{Chart=true});
                    return;
                }
                if(s.Game==null || !s.InFlight)throw new InvalidOperationException("No sortie");
                var g=s.Game;
                if(g.Ticks>=120 && s.HasMap)
                {
                    string key="chart-"+g.Map.World+"-"+(g.Map.Open?"open":"closed");
                    if(charts.Add(key))
                    {
                        chartName=key;chartFrame=0;
                        PressFrame(new Frame{Chart=true});
                        if(s.Mode!=ScreenMode.Map)throw new InvalidOperationException("Chart not opened");
                        return;
                    }
                }
                if(stage==11 && g.Secured && V.Distance(g.P.Pos,Level.Lens)<67)Capture("lens-guard");
                if(stage==11 && g.Hold>0 && g.Map.World==Region.Nexus && V.Distance(g.P.Pos,Level.Foundry)<48)Capture("foundry");
                if(stage==11 && g.Map.World==Region.Hollow && g.P.Pos.Y<-83 && g.P.Pos.X<-85)Capture("mineral");
                if(stage==12 && g.Gate==2)Capture("rift-bend");
                if(g.Ticks>=120)Capture("flight-"+stage+"-"+g.Map.World+"-"+g.Profile.Completed);
                for(int n=0;n<6 && s.InFlight;n++)
                {
                    var p=g.P;var aim=g.Hint;
                    if(g.Kind==Activity.Racing && V.Distance(p.Pos,g.Goal)<12)aim=g.Goal+g.Map.Directions[g.Gate]*4;
                    Target enemy=null;
                    foreach(var t in g.Targets)if(t.Hostile && t.Alive && V.Distance(t.Pos,p.Pos)<53 && g.Map.Visible(p.Pos,t.Pos)) {enemy=t;break;}
                    var q=N.Quaternion.Inverse(p.Rotation);
                    var d=V.Apply(q,V.Unit((enemy==null?aim:enemy.Pos)-p.Pos));
                    var turn=new N.Vector2(MathF.Atan2(d.X,d.Z),MathF.Asin(Math.Clamp(d.Y,-1,1)))*.056f;
                    bool wait=false;
                    if(stage==2 && enemy!=null)
                    {
                        var guard=enemy.Guard;
                        string shot=guard.Role==GuardRole.Hunter?"ai-hunter":guard.Role==GuardRole.Flanker?"ai-flanker":"ai-warden";
                        wait=!captured.Contains(shot);
                        if(wait && d.Z>.98f && n==5 && (guard.Role==GuardRole.Warden?guard.Charge>.52f:
                            guard.Fired>=1 && V.Distance(enemy.Pos,p.Pos)<(guard.Role==GuardRole.Hunter?24:44)))
                            Capture(shot);
                    }
                    PressFrame(new Frame{Dt=Sortie.StepSeconds,Delta=new N.Vector2(turn.X,-turn.Y)/.0038f,
                        Controls=new Command{Move=V.Apply(q,V.Limit((aim-p.Pos)/13,1)),
                        Fire=enemy!=null && !wait && d.Z>.993f,Brake=enemy!=null}});
                }
                return;
            }
            if(stage==13){Pursuit(width,height);return;}
            if(stage==14){Crossfire(width,height);return;}
            if(stage>=15 && stage<=22){SystemsTrial(width,height);return;}
            if(stage==23 || stage==24){EscortTrial(width,height);return;}
            if(stage==28 || stage==29){CoolingTrial(width,height);return;}
            if(stage==30){SurveyTrial(width,height);return;}
            if(stage==31){FlyIris(width,height);return;}
            if(stage==34){FlyAtlas(width,height);return;}
            if(stage==35){FlyReturn(width,height);return;}
            if(stage==36){FlyVoice(width,height);return;}
            if(stage==45){FlyWake(width,height);return;}
            if(stage==46){FlyChronicle(width,height);return;}
            if(stage==47){FinishChronicle(width,height);return;}
            if(stage==44){FlyEpilogue(width,height);return;}
            if(stage>=39 && stage<=43){FlyChapter(width,height);return;}
            if(stage==37 || stage==38){FlyFurnace(width,height);return;}
            if(stage==32 || stage==33){FlyQuiet(width,height);return;}
            if(stage>=25 && stage<=27){ShiftTrial(width,height);return;}
            if(stage==6)
            {
                if(s.Profile.Child==0 || s.Profile.Completed!=3 || s.Profile.Qualification!=3)
                    throw new InvalidOperationException("Missing Genesis or trial");
                if(framesInStage==1)
                {
                    Click(260,s.Height-60);
                    if(s.Choice!=Activity.Meltdown)throw new InvalidOperationException("Meltdown selection");
                    PressFrame(new Frame{Action=true});
                    return;
                }
                Meltdown(width,height);
                return;
            }
            if(stage==7)
            {
                Click(100,s.Height-60);
                if(!s.Free)throw new InvalidOperationException("Free flight");
                PressFrame(new Frame{Action=true}); Next();return;
            }
            if(stage==8)
            {
                PressFrame(new Frame{Dt=.016f,Controls=new Command{Move=V.Z},Camera=framesInStage==26});
                if(framesInStage==18 || framesInStage==34)Capture(s.Cockpit?"cockpit":"external");
                if(framesInStage>40){PressFrame(new Frame{Back=true});Next();}
                return;
            }
            if(stage==9)
            {
                if(s.Mode!=ScreenMode.Pause)throw new InvalidOperationException("Lost pause");
                Capture("pause");
                if(framesInStage>8){PressFrame(new Frame{Tab=true});Next();}
                return;
            }
            if(stage==10)
            {
                if(framesInStage==1){Click(100,s.Height-60);PressFrame(new Frame{Location=true,Camera=true});}
                if(framesInStage==3)Capture("explore");
                if(framesInStage==6)PressFrame(new Frame{Action=true});
                if(framesInStage==7)PressFrame(new Frame{Camera=true});
                if(framesInStage>=8 && framesInStage<88)PressFrame(new Frame{Dt=.025f,Controls=new Command{Move=V.Z}});
                if(framesInStage==45)Capture("asteroid");
                if(framesInStage==88)PressFrame(new Frame{Tab=true,Camera=true});
                if(framesInStage==90)PressFrame(new Frame{Chart=true});
                if(framesInStage==92)
                {
                    if(s.Mode!=ScreenMode.Map || s.Game.Map.World!=Region.Hollow)throw new InvalidOperationException("Missing asteroid map");
                    Capture("asteroid-map");
                }
                if(framesInStage==94)PressFrame(new Frame{Back=true});
                if(framesInStage==95){PressFrame(new Frame{Tab=true});Next();}
                return;
            }
            if(framesInStage==2)PressFrame(new Frame{Log=true});
            if(framesInStage==4)
            {
                if(s.Mode!=ScreenMode.Archive)throw new InvalidOperationException("Missing archive");
                Capture("archive");
            }
            if(framesInStage==7)PressFrame(new Frame{Back=true});
            if(framesInStage==9)Capture("complete");
            if(framesInStage==12)
            {
                if(!s.Bay || !s.Cockpit || s.Profile.Generation!=1)
                    throw new InvalidOperationException("Incomplete return to hangar");
                foreach(string name in new[]{"campaign-return","campaign-00","campaign-19","campaign-22","campaign-result-12","campaign-history","wind-plan","wind-drift","wind-edge","wind-defence","wind-stone","wind-return","wind-blast","wind-safe","epilogue-route","epilogue-haven","chapter-index","ending-ark","ending-line","ending-check","ending-vision","orbit-sky","orbit-rock","orbit-array","orbit-first","split-record","split-window","split-echo","split-loop","split-vertical","field-log","mirror-scan","mirror-dock","mirror-ruins","mirror-home","maker-approach","maker-drive","maker-heart","maker-escape","maker-finished","forge-hot","forge-cold","forge-press","forge-sink","forge-gate","forge-finished","voice-journal","voice-map","voice-scout","voice-drive","voice-cover","voice-cage","voice-rescue","voice-recall","voice-won","return-journal","return-bay","return-chart","return-transfer","return-rotor",
                    "return-doors","return-vault","return-fleet","return-code","return-tape","return-won","atlas-map","atlas-rig","atlas-flight","atlas-vault","atlas-berth","atlas-relic","atlas-portal","pause","cockpit","external","archive","complete","flight-5-Hollow-2","result-5","bay-5",
                    "explore","asteroid","asteroid-map","result-11","result-12","chart-Rift-closed","flight-12-Rift-4","chart-Circuit-closed","chart-Nexus-closed","chart-Nexus-open","chart-Hollow-closed","workshop","capacitor",
                    "shift-bay","shift-drill","shift-fall","shift-short-map","shift-deep-map","shift-caldera","shift-gas",
                    "shift-recorder","shift-exit","shift-saved","shift-drill-bay","shift-course","shift-record",
                    "hush-bay","hush-map","hush-local","hush-wave","hush-bridge","hush-charge","hush-shaft","hush-glass",
                    "hush-copy","hush-roll","hush-turn","hush-parcel","hush-won","hush-echo","hush-code",
                    "iris-bay","iris-map","iris-cockpit","iris-dim","iris-cruise","iris-crossing","iris-reaper","iris-weaver",
                    "iris-heart-map","iris-regent","iris-eye","iris-rage","iris-break","iris-won",
                    "echo-bay","echo-chart","echo-mouth","echo-fork","echo-crown","echo-triangle","echo-resume",
                    "echo-helix","echo-contact","echo-charge","echo-open","echo-answer","echo-complete",
                    "cool-bay","cool-brief","cool-drydock","cool-leak","cool-drone","cool-prime","cool-choice",
                    "cool-online","cool-route","cool-plan-dock","cool-pick-dock","cool-dock",
                    "escort-bay","escort-dock","escort-route","escort-sensor","escort-patrol","escort-quartz",
                    "escort-vein","escort-genesis","escort-delivery","escort-bypass","escort-quiet",
                    "haul-quiet-map","haul-lift-map","haul-detector","haul-alarm","haul-result-21","haul-result-22",
                    "squad-alert","squad-ambush","squad-crossfire","ai-hunter","ai-flanker","ai-warden","ai-pursuit","relay-hit","reactor-hit","salvo","meltdown","recorder","extraction"})
                    if(!captured.Contains(name))throw new InvalidOperationException("Probe missed "+name);
                Done=true;
            }
        }
    }
}

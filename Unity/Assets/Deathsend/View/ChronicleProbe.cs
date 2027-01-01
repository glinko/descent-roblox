using System;
using System.IO;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    internal sealed partial class Verification
    {
        // Only called for the full scripted route, in a fresh QA directory.
        internal static Session Profiles(string directory)
        {
            var pilot=new Session(Path.Combine(directory,"pilot.ini"),416013);
            _=new Continuity(Path.Combine(directory,"World2","nexus.ds"),417011);
            return pilot;
        }
        int completedPages,pageFrame,flightSteps;
        void FlyChronicle(int width,int height)
        {
            var s=session;
            void Input(Frame f)=>s.Update(f,width,height);
            void Click(float a,float b)=>Input(new Frame{Click=true,Cursor=new Vector2(a,b)*s.Scale});
            if(framesInStage==1)
            {
                Click(s.Width*.5f,120);
                if(s.Reading!=Passage.Quartz || s.Mode!=ScreenMode.Chronicle || s.Profile.Future!=Preferred)
                    throw new InvalidOperationException("Missing earlier contract on advanced profile");
                Capture("campaign-return");return;
            }
            if(framesInStage==2)
            {
                Input(new Frame{Camera=true});
                if(s.Profile.Identity!=417011 || !s.SecondWorld)throw new InvalidOperationException("World switch");
                return;
            }
            if(s.Mode==ScreenMode.Chronicle)
            {
                if((int)s.Reading!=completedPages || !s.CurrentPage)
                    throw new InvalidOperationException("Wrong page "+s.Reading+" expected "+completedPages);
                if(++pageFrame==2)Capture("campaign-"+completedPages.ToString("D2"));
                if(pageFrame==4)
                {
                    if(completedPages%2==0)Input(new Frame{Action=true});
                    else Click(s.Width*.5f+340,s.Height*.5f+276);
                    if(!s.InFlight || s.Game.Kind!=CampaignRoute.Flight((Passage)completedPages))
                        throw new InvalidOperationException("Campaign launch "+s.Reading);
                    flightSteps=pageFrame=0;
                }
                return;
            }
            if(completedPages==CampaignRoute.Length)
            {
                if(!s.Free || s.Profile.Future!=Ending.Union || s.Game.Map.Rebuilt==Vector3.Zero)
                    throw new InvalidOperationException("Campaign epilogue");
                Input(new Frame{Back=true});Input(new Frame{Tab=true});
                Input(new Frame{Chronicle=true});Input(new Frame{Previous=true});Capture("campaign-history");
                Input(new Frame{Dt=.05f});
                Next();return;
            }
            if(s.Mode==ScreenMode.Report)
            {
                if(!s.Guided || !s.TurnPage || s.Game.State!=Phase.Won)
                    throw new InvalidOperationException("Campaign failed at "+s.Reading);
                if(++pageFrame==2 && (s.Reading==Passage.Genesis || s.Reading==Passage.Silence || s.Reading==Passage.Council))
                    Capture("campaign-result-"+completedPages);
                if(pageFrame==4)
                {
                    Log?.Invoke($"DEATHSEND CAMPAIGN {completedPages+1:D2} {s.Reading} {s.Game.Kind} {s.Game.Ticks} ticks");
                    Input(new Frame{Action=true});
                    if(s.Mode!=ScreenMode.Chronicle)throw new InvalidOperationException("Lost next page");
                    completedPages++;pageFrame=0;
                }
                return;
            }
            if(!s.InFlight || flightSteps>29000)throw new InvalidOperationException("Campaign stopped at "+s.Reading);
            for(int j=0;j<24 && s.InFlight;j++){Input(StoryControl(s.Game));flightSteps++;}
        }
        void FinishChronicle(int width,int height)
        {
            var s=session;
            if(s.Mode!=ScreenMode.Chronicle || s.CurrentPage)throw new InvalidOperationException("Journal navigation");
            s.Update(new Frame{Camera=true},width,height);
            if(s.SecondWorld || s.Profile.Identity!=416013 || s.Profile.Future!=Preferred || !s.Profile.Atlas.SunstoneSaved)
                throw new InvalidOperationException("First world changed");
            s.Update(new Frame{Back=true},width,height);
            Log?.Invoke("DEATHSEND CAMPAIGN PASS 22 flights, two worlds and epilogue");
            Next();
        }

        internal static Frame StoryControl(Sortie g)
        {
            if(g.Raid)return WakeInput(g);
            if(g.Story)return FlyStory(g);
            if(g.Silent)return SteerQuiet(g);
            if(g.Prism)return SteerIris(g);
            var p=g.P;
            var q=Quaternion.Inverse(p.Rotation);
            var goal=g.Hint;
            var fire=false;
            var repair=false;
            var move=Limit((goal-p.Pos)/13,1);
            bool stop=false,tab=false,missile=false;
            WingOrder order=WingOrder.None;
            if(g.Kind==Activity.Meltdown)
            {
                bool escape=g.State==Phase.Escape;
                var target=g.State==Phase.Reactor?g.Reactor:g.Goal==Level.RelayA?g.A:g.B;
                if(!escape && Distance(p.Pos,target.Pos)<46 && g.Map.Visible(p.Pos,target.Pos,target!=g.Reactor))
                {goal=target.Pos;move=Vector3.Zero;stop=fire=true;missile=g.Lock==g.Reactor && p.Missiles==6;}
            }
            else if(g.Listening)
            {
                if(g.FoundSignal && !g.FragmentReady)
                {
                    goal=g.Listener.Pos;
                    move=g.Charging?Vector3.Cross(g.Bearing,g.FanAxis):Limit((g.Well-p.Pos)/16,.6f);
                    fire=g.CoreOpen;
                }
                else {stop=g.WithinBand;repair=g.FragmentReady && stop;}
            }
            else if(g.Racing)
            {
                if(Distance(p.Pos,g.Goal)<12)goal=g.Goal+g.Map.Directions[g.Gate]*4;
                move=Limit((goal-p.Pos)/13,1);
            }
            else if(g.Escorting)
            {
                if(g.Ticks==0 || g.Order==WingOrder.Sensor && g.Run.Alert)order=WingOrder.Follow;
            }
            else if(g.Shifting)tab=g.Rupture && !g.Salvage && !g.Carrying;
            else if(!g.Drill)
            {
                float near=53;
                foreach(var t in g.Targets)
                {
                    float range=Distance(t.Pos,p.Pos);
                    if(t.Hostile && t.Alive && range<near && g.Map.Visible(p.Pos,t.Pos))
                    {goal=t.Pos;stop=fire=true;near=range;}
                }
                if(g.Cooling)repair=g.PowerReady;
            }
            var ray=q.Apply(Unit(goal-p.Pos));
            var turn=new Vector2(Atan2(ray.X,ray.Z),-Asin(Math.Clamp(ray.Y,-1,1)))*.056f;
            fire&=ray.Z>.993f;
            return new Frame{Dt=Sortie.StepSeconds,Delta=turn/.0038f,Tab=tab,Controls=new Command{
                Move=q.Apply(move),Fire=fire,Brake=stop,Salvo=fire && missile,Repair=repair,Order=order}};
        }

    }
}

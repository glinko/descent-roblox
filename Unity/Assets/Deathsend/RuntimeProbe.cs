using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Deathsend
{
    // Opt-in unattended Play + native Player test. Isolated profile, normal input and simulation.
    public sealed partial class FlightHost
    {
        bool atlasOnly, review, yardOnly, showcase, irisReel, irisOnly, quietOnly, quietReel;
        int reelFrame;
        int failures;
        Verification route;
        string reportPath;
        readonly HashSet<string> frames=new HashSet<string>();
        readonly List<float> flightMs=new List<float>(4000);
        readonly float[] mixed=new float[1024];
        bool lastInFlight;
        float peak;
        int observedCues;
        void BeginVerification()
        {
            irisReel=!Application.isEditor && !pairProbe && Array.IndexOf(Environment.GetCommandLineArgs(),"-dsIrisReel")>=0;
            showcase=!Application.isEditor && !pairProbe && Array.IndexOf(Environment.GetCommandLineArgs(),"-dsShowcase")>=0;
            quietReel=!Application.isEditor && !pairProbe && Array.IndexOf(Environment.GetCommandLineArgs(),"-dsSilenceReel")>=0;
            reportPath=Path.Combine(quietReel || irisReel || showcase || Environment.GetEnvironmentVariable("DS_QA_TEMP")=="1"?Path.GetTempPath():Application.persistentDataPath,"Validation",
                Application.isEditor?"Editor":pairProbe?(duelProbe?"Duel":"Race")+(pairHost?"Host":"Guest"):"Windows",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(reportPath);
            Application.runInBackground=true;
            arenaOnly=Array.IndexOf(Environment.GetCommandLineArgs(),"-dsArena")>=0;
            yardOnly=Array.IndexOf(Environment.GetCommandLineArgs(),"-dsFleet")>=0;
            if(!pairProbe && !quietReel && !irisReel && !showcase)
                session=Verification.Profiles(Path.Combine(reportPath,"profiles"));
            var play=(Action<Cue>)PlayEffect;
            session.Play=cue=>{observedCues|=1<<(int)cue;play(cue);};
            if(!pairProbe)route=new Verification(session,Capture,msg=>Debug.Log(msg));
            irisOnly=!pairProbe && Array.IndexOf(Environment.GetCommandLineArgs(),"-dsIris")>=0;
            quietOnly=!pairProbe && Array.IndexOf(Environment.GetCommandLineArgs(),"-dsSilence")>=0;
            atlasOnly=!pairProbe && Array.IndexOf(Environment.GetCommandLineArgs(),"-dsAtlas")>=0;
            if(atlasOnly)route.PreviewAtlas();
            else if(quietOnly)route.StartQuietPreview();
            else if(irisOnly)route.StartIrisPreview();
            Application.logMessageReceived+=WatchLog;
            Debug.Log("DEATHSEND VERIFY START "+reportPath);
        }
        void WatchLog(string msg,string trace,LogType type)
        {
            if(type==LogType.Error || type==LogType.Assert || type==LogType.Exception)failures++;
        }
        void EndVerification(int status)
        {
            Application.logMessageReceived-=WatchLog;
            Debug.Log("DEATHSEND VERIFY EXIT "+status);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(status);
#else
            Application.Quit(status);
#endif
        }
        void Capture(string name)
        {
            if(!frames.Add(name))throw new InvalidOperationException("Duplicate capture "+name);
            if(Application.isBatchMode && Application.isEditor)return;
            StartCoroutine(FrameEnd(name));
        }
        // Detect a blank window or a missing-material frame. Inspect the PNG even on failure.
        static void InspectFrame(Texture2D tex,string name)
        {
            if(tex.width<320 || tex.height<200)throw new InvalidDataException("Unexpected capture size "+name);
            float min=1,max=0;
            int magenta=0;
            const int columns=64,rows=36;
            for(int y=0;y<rows;y++)
                for(int x=0;x<columns;x++)
                {
                    var color=tex.GetPixel((2*x+1)*tex.width/(columns*2),(2*y+1)*tex.height/(rows*2));
                    float light=color.maxColorComponent;
                    min=Mathf.Min(min,light);
                    max=Mathf.Max(max,light);
                    if(color.r>.98f && color.g<.02f && color.b>.98f)magenta++;
                }
            if(max-min<.035f || magenta>columns*rows/50)
                throw new InvalidDataException("Flat or magenta capture "+name);
        }
        System.Collections.IEnumerator FrameEnd(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            try
            {
                tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(reportPath,name+".png"),tex.EncodeToPNG());
                InspectFrame(tex,name);
            }
            finally {Destroy(tex);}
        }
        // Opt-in, fixed 24 fps footage from the actual renderer. Use the temporary
        // volume so that a sequence of lossless frames never fills the save folder.
        void Showcase()
        {
            const int total=336;
            int index=reelFrame++;
            if(index==total)
            {
                if(Directory.GetFiles(reportPath,"*.png").Length!=total)throw new InvalidDataException("Short reel");
                Debug.Log("DEATHSEND SHOWCASE "+total);
                EndVerification(0);return;
            }
            var s=session;
            const float dt=1f/24;
            void Step(Frame f)=>s.Update(f,Screen.width,Screen.height);
            if(index==0)Step(new Frame{Inspect=true});
            if(index==112)for(int j=0;j<3;j++)Step(new Frame{Right=true});
            if(index==208)Step(new Frame{Right=true});
            if(index<264)
            {
                Step(new Frame{Dt=dt});
                float t=index*dt;
                s.Angle=index<112?-151+38*t:index<208?-117+13*(index-112)*dt:-159+10*(index-208)*dt;
                s.Pitch=index<112?-19-8*Mathf.Sin(t*.77f):index<208?-17+11*Mathf.Cos(t*2): -7;
                s.Zoom=index<112?.92f:index<208?1.1f:.94f;
            }
            else
            {
                if(index==264)
                {
                    Step(new Frame{Back=true});Step(new Frame{Left=true});
                    s.Choose(Activity.Explore);
                    Step(new Frame{Action=true});
                }
                Step(new Frame{Dt=dt,Controls=new Command{Move=V.Z,Boost=index>301 && index<315}});
            }
            Capture("fleet-"+index.ToString("D4"));
        }
        // A single take. Use real flight input and a fixed five physics steps per frame.
        void QuietReel()
        {
            int frame=reelFrame++;
            void Step(Frame f)=>session.Update(f,Screen.width,Screen.height);
            if(frame==0)
            {
                Step(new Frame{Silence=true});
                Step(new Frame{Action=true});
            }
            if(!session.InFlight)
            {
                if(session.Game.State!=Phase.Won || Directory.GetFiles(reportPath,"hush-*.png").Length!=frame)
                    throw new InvalidDataException("Incomplete Silence footage");
                Debug.Log("DEATHSEND SILENCE REEL "+frame);
                EndVerification(0);return;
            }
            if(frame>850)throw new InvalidDataException("Silence reel stalled");
            for(int i=0;i<5 && session.InFlight;i++)Step(Verification.SteerQuiet(session.Game));
            Capture("hush-"+frame.ToString("D4"));
        }
        void IrisReel()
        {
            int frame=reelFrame++;
            const int length=186;
            if(frame==length)
            {
                if(Directory.GetFiles(reportPath,"iris-*.png").Length!=length)
                    throw new InvalidDataException("Missing station footage");
                Debug.Log("DEATHSEND IRIS REEL "+length);
                EndVerification(0);return;
            }
            void Step(Frame f)=>session.Update(f,Screen.width,Screen.height);
            if(frame==0)
            {
                Step(new Frame{Prism=true});
                Step(new Frame{Action=true});
                Step(new Frame{Camera=true});
            }
            if(frame==118)Step(new Frame{Camera=true});
            Step(new Frame{Dt=1f/24,Controls=new Command{Move=V.Z,Roll=frame>61 && frame<94?.34f:0}});
            Capture("iris-"+frame.ToString("D4"));
        }
        void VerifyStep()
        {
            if(failures>0)throw new InvalidOperationException("Engine errors in verification");
            if(pairProbe){VerifyRace();return;}
            if(arenaOnly){VerifyArena();return;}
            if(quietReel){QuietReel();return;}
            if(irisReel){IrisReel();return;}
            if(showcase){Showcase();return;}
            if(lastInFlight)flightMs.Add(Time.unscaledDeltaTime*1000);
            // Inspect only Unity's own mixer, never microphone or desktop input.
            if(!Application.isEditor && session.InFlight)
            {
                AudioListener.GetOutputData(mixed,0);
                foreach(float sample in mixed)peak=Mathf.Max(peak,Mathf.Abs(sample));
            }
            route.Tick(Screen.width,Screen.height);
            if(atlasOnly && route.AtlasFinished)
            {
                Debug.Log("DEATHSEND ATLAS PREVIEW "+frames.Count);
                EndVerification(0);return;
            }
            if(quietOnly && route.QuietFinished)
            {
                Debug.Log("DEATHSEND SILENCE PREVIEW "+frames.Count);
                EndVerification(0);return;
            }
            if(irisOnly && route.IrisFinished)
            {
                Debug.Log("DEATHSEND IRIS PREVIEW "+frames.Count);
                EndVerification(0);return;
            }
            if(!Application.isEditor && frames.Contains("venom-boost") && flightMs.Count>=39 && yardOnly)
            {
                Debug.Log("DEATHSEND FLEET PREVIEW "+reportPath);
                EndVerification(0);return;
            }
            lastInFlight=session.InFlight;
            if(route.Done)
            {
                int pngs=Directory.GetFiles(reportPath,"*.png").Length;
                if(!Application.isEditor && (pngs!=frames.Count || pngs<42))
                    throw new InvalidOperationException("Missing captures: "+pngs+" of "+frames.Count);
                if(regionsHeard!=(1<<InteriorCount)-1 || positionsHeard!=7)
                    throw new InvalidOperationException($"Incomplete spaces {regionsHeard} / {positionsHeard}");
                Debug.Log($"DEATHSEND SPATIAL {InteriorCount}/{InteriorCount} interiors and 3/3 positional voices");
                if(airframes.Count>2)throw new InvalidOperationException("Airframe cache over budget");
                if(flightMs.Count==0 || observedCues!=(1<<sounds.Length)-1)throw new InvalidOperationException("Missing flight or audio cues");
                flightMs.Sort();
                string timing=FormattableString.Invariant(
                    $"DEATHSEND FLIGHT {Screen.width}x{Screen.height} frames {flightMs.Count} p50 {flightMs[flightMs.Count/2]:F2} ms p95 {flightMs[flightMs.Count*95/100]:F2} ms");
                string audio=Application.isEditor ? "DEATHSEND CUES 10/10 (mix checked in standalone player)" :
                    FormattableString.Invariant($"DEATHSEND CUES 10/10 mixer peak {peak:F5}");
                Debug.Log(timing);Debug.Log(audio);
                if(!Application.isEditor && peak>1)
                    throw new InvalidDataException("Mixer peak above full scale");
                string result="DEATHSEND VERIFY PASS Unity "+Application.unityVersion+" • "+SystemInfo.graphicsDeviceName+
                    " • completed "+session.Profile.Completed+" • screenshots "+pngs;
                File.WriteAllLines(Path.Combine(reportPath,"result.txt"),new[]{result,timing,audio});
                Debug.Log(result);
                EndVerification(0);
            }
        }
    }
}

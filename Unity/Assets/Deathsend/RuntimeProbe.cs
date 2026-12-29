using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Deathsend
{
    // Opt-in unattended Play + native Player test. Isolated profile, normal input and simulation.
    public sealed partial class FlightHost
    {
        bool review;
        int failures;
        Verification route;
        string reportPath;
        readonly HashSet<string> frames=new HashSet<string>();
        void BeginVerification()
        {
            reportPath=Path.Combine(Application.persistentDataPath,"Validation",
                Application.isEditor?"Editor":"Windows",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(reportPath);
            Application.runInBackground=true;
            route=new Verification(session,Capture,msg=>Debug.Log(msg));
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
            if(!frames.Add(name) || Application.isBatchMode && Application.isEditor)return;
            StartCoroutine(FrameEnd(name));
        }
        System.Collections.IEnumerator FrameEnd(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(reportPath,name+".png"),tex.EncodeToPNG());
            Destroy(tex);
        }
        void VerifyStep()
        {
            if(failures>0)throw new InvalidOperationException("Engine errors in verification");
            route.Tick(Screen.width,Screen.height);
            if(route.Done)
            {
                int pngs=Directory.GetFiles(reportPath,"*.png").Length;
                if(!Application.isEditor && (pngs!=frames.Count || pngs<30))
                    throw new InvalidOperationException("Missing captures: "+pngs+" of "+frames.Count);
                if(airframes.Count>2)throw new InvalidOperationException("Airframe cache over budget");
                string result="DEATHSEND VERIFY PASS Unity "+Application.unityVersion+" • "+SystemInfo.graphicsDeviceName+
                    " • completed "+session.Profile.Completed+" • screenshots "+pngs;
                File.WriteAllText(Path.Combine(reportPath,"result.txt"),result);
                Debug.Log(result);
                EndVerification(0);
            }
        }
    }
}

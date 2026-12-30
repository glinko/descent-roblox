using System;
using System.IO;
using UnityEngine;

namespace Deathsend
{
    public sealed partial class FlightHost
    {
        bool pairProbe,pairHost;
        int pairFrame,pairStage,finishedFrames;
        void VerifyRace()
        {
            var s=session;
            float dt=Time.unscaledDeltaTime;
            if(Time.realtimeSinceStartup>145)throw new TimeoutException("Race step "+pairStage);
            void UpdateSession(Frame f)=>s.Update(f,Screen.width,Screen.height);
            void Click(float x,float y)=>UpdateSession(new Frame{Click=true,Cursor=new System.Numerics.Vector2(x,y)*s.Scale});
            pairFrame++;
            if(pairFrame==1)
            {
                s.Index=pairHost?0:2;
                UpdateSession(default);
                Capture("hangar");
                return;
            }
            if(pairFrame==2)
            {
                Click(s.Width-150,117);
                s.InterfaceIndex=s.Addresses.IndexOf("127.0.0.1");
                if(!pairHost)UpdateSession(new Frame{Text="127.0.0.1"});
                Capture("room");return;
            }
            if(pairFrame==3)
            {
                Click(s.Width*.5f+(pairHost?-208:208),s.Height*.5f+96);
                if(s.Room==null)throw new InvalidOperationException("Room creation "+s.Message);
                if(pairHost)Debug.Log("DEATHSEND LOOPBACK READY");
                Capture("waiting");return;
            }
            var f=RaceProbe.Fly(s,dt);
            var room=s.Room;
            if(room.State==RoomState.Lobby)
            {
                if(pairStage==0){pairStage=1;Capture("ready");}
                else f.Action=true;
            }
            if(room.State==RoomState.Countdown && pairStage==1 && room.Delay<2.4f)
            {
                pairStage=2;Capture("countdown");
            }
            if(room.State==RoomState.Racing)
            {
                if(pairStage==2 && room.Tick>175){pairStage=3;Capture("chase");}
                if(pairStage==3 && room.Tick>1150){pairStage=4;Capture("shaft");}
            }
            if(room.State==RoomState.Result)
            {
                if(finishedFrames++==0)Capture("finish");
                if(finishedFrames>=12)
                {
                    if(room.Result!=2 || (pairHost?room.TheirGate:s.Game.Gate)!=10 || s.Profile.Unlocked ||
                        frames.Count!=8 || Directory.GetFiles(reportPath,"*.png").Length!=8 ||
                        airframes.Count!=2 || s.Profile.BestRace!=0)throw new InvalidDataException("Race validation failed");
                    string result=$"DEATHSEND PAIR PASS winner={room.Result} tick={room.Tick} local={s.Game.Gate} rival={room.TheirGate} corrections={room.Corrections} frames={pairFrame} shots={frames.Count}";
                    Debug.Log(result);File.WriteAllText(Path.Combine(reportPath,"result.txt"),result);
                    EndVerification(0);
                    return;
                }
            }
            UpdateSession(f);
            if(s.Room==null)throw new IOException("Room closed at step "+pairStage+" "+s.Message);
        }
    }
}

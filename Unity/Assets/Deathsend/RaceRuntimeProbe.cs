using System;
using System.IO;
using UnityEngine;

namespace Deathsend
{
    public sealed partial class FlightHost
    {
        bool pairProbe,pairHost,duelProbe,riftProbe;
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
                riftProbe=Array.IndexOf(Environment.GetCommandLineArgs(),"-dsRift")>=0;
                if(riftProbe && pairHost)Click(s.Width*.5f+150,s.Height*.5f-170);
                if(duelProbe && pairHost)Click(s.Width*.5f+310,s.Height*.5f-170);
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
            var f=duelProbe?DuelProbe.Fly(s,dt,!pairHost):RaceProbe.Fly(s,dt);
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
            if(room.State==RoomState.Playing)
            {
                if(duelProbe)
                {
                    if(pairStage==2 && room.RocketCount>0){pairStage=3;Capture("missiles");}
                    else if(pairStage==3 && room.Tick>252 && (room.Enemy.Beam>0 || s.Game.Beam>0)){pairStage=4;Capture("laser");}
                    else if(pairStage==4 && (room.Enemy.Down>0 || s.Game.Down>0)){pairStage=5;Capture("wreck");}
                    else if(pairStage==5 && room.Enemy.Down==0 && s.Game.Down==0){pairStage=6;Capture("respawn");}
                }
                else
                {
                    if(pairStage==2 && room.Tick>175){pairStage=3;Capture("chase");}
                    if(pairStage==3 && room.Tick>1150){pairStage=4;Capture("shaft");}
                }
            }
            if(room.State==RoomState.Result)
            {
                if(finishedFrames++==0)Capture("finish");
                if(finishedFrames>=12)
                {
                    int expected=duelProbe?10:8;
                    int local=duelProbe?s.Game.Kills:s.Game.Gate;
                    int rival=duelProbe?room.Enemy.Kills:room.TheirGate;
                    if(room.Duel!=duelProbe || room.Rift!=riftProbe || room.Result!=2 || (pairHost?rival:local)!=(duelProbe?DuelRound.Goal:riftProbe?16:10) ||
                        s.Profile.Unlocked || frames.Count!=expected || Directory.GetFiles(reportPath,"*.png").Length!=expected ||
                        airframes.Count!=2 || s.Profile.BestRace!=0)throw new InvalidDataException("Pair validation failed at "+pairStage);
                    string result=$"DEATHSEND PAIR PASS winner={room.Result} tick={room.Tick} local={local} rival={rival} corrections={room.Corrections} frames={pairFrame} shots={frames.Count} duel={duelProbe} rift={riftProbe} salvos={room.Launches} hits={room.DamageEvents}";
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

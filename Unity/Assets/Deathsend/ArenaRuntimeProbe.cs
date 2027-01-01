using System;
using System.IO;
using UnityEngine;

namespace Deathsend
{
    public sealed partial class FlightHost
    {
        bool arenaOnly;
        ArenaProbe arenaRun;
        int arenaIndex,arenaFinish;
        void VerifyArena()
        {
            if(arenaRun==null)
            {
                if(arenaIndex==4)
                {
                    if(++arenaFinish<4)return;
                    if(!Application.isEditor && Directory.GetFiles(reportPath,"*.png").Length!=frames.Count)
                        throw new IOException("Missing arena captures");
                    Debug.Log($"DEATHSEND ARENA PASS 4 modes 8 seats {frames.Count} captures");
                    EndVerification(0);return;
                }
                arenaRun=new ArenaProbe(session,(ArenaMode)arenaIndex);
            }
            var test=arenaRun;
            string key="arena-"+test.Mode+"-";
            if(test.Done)
            {
                var b=session.Fleet.Board;
                Debug.Log($"DEATHSEND ARENA {test.Mode} seats {session.Fleet.Total} result {b.Result} tick {b.Tick} goals {b.Health[0]}/{b.Health[1]}/{b.Health[2]} convoy {b.Travel} score {b.Score(0)}/{b.Score(1)}");
                if(session.Fleet.Total!=8 || b.Result==0 || test.Mode>=ArenaMode.Reactor && b.Result!=FleetState.Amber ||
                    test.Mode<ArenaMode.Reactor && b.Score(0)+b.Score(1)==0)throw new InvalidOperationException("Arena outcome "+key);
                test.Dispose();arenaRun=null;arenaIndex++;return;
            }
            for(int k=0;k<4;k++)
            {
                int previous=test.Stage;
                test.Step(Screen.width,Screen.height);
                var f=session.Fleet;
                if(previous!=test.Stage)
                {
                    if(test.Stage==1 && arenaIndex==0)Capture("arena-setup");
                    if(test.Stage==3)Capture(key+"room");
                    if(test.Stage==5)Capture(key+"result");
                    return;
                }
                if(test.Stage!=4 || f.State!=RoomState.Playing)continue;
                if(f.VisibleTable){f.VisibleTable=false;continue;}
                if(f.Board.Tick>=120 && !frames.Contains(key+"launch")){Capture(key+"launch");return;}
                if(f.Board.Tick>=400 && !frames.Contains(key+"score")){f.VisibleTable=true;Capture(key+"score");return;}
                if(f.Board.Count>0 && !frames.Contains(key+"rockets")){Capture(key+"rockets");return;}
                if(f.Game.Down>0 && !frames.Contains(key+"return")){Capture(key+"return");return;}
                if(f.Board.Exposed && f.Game.Beam>0 && !frames.Contains(key+"core")){Capture(key+"core");return;}
                if(f.Board.Travel>258 && !frames.Contains(key+"shaft")){Capture(key+"shaft");return;}
            }
        }
    }
}

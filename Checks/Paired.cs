using System;
using System.IO;
using System.Numerics;
using System.Threading;
using Deathsend;

partial class Run
{
    static void CheckPair()
    {
        Require(!PairLink.Private("8.8.8.8",out _) && !PairLink.Private("127.1",out _) &&
            !PairLink.Private("0.0.0.0",out _) && PairLink.Private("192.168.0.42",out _),"address restrictions");
        void Reject(Action f)
        {
            try{f();throw new Exception("Bad input accepted");}
            catch(InvalidDataException){checks++;}
        }
        var judge=new PairMatch(0,2);
        Reject(()=>judge.Add(1,2,default));
        Reject(()=>judge.Add(1,1,new Command{Move=new Vector3(float.NaN,0,0)}));
        Reject(()=>judge.Add(1,1,new Command{Roll=float.PositiveInfinity}));
        judge.Add(0,1,default);Require(!judge.Advance(),"no early advance");
        judge.Add(1,1,default);Require(judge.Advance(),"both pilots ready");
        Reject(()=>judge.Add(1,1,default));
        for(int i=2;i<=PairMatch.Limit;i++)
        {
            judge.Add(0,i,default);judge.Add(1,i,default);
            if(!judge.Advance())throw new Exception("early timeout");
        }
        Require(judge.Result==4 && !judge.Advance(),"single timeout result");
        foreach(int lag in new[]{6,12,18})
        {
            var flight=new Prediction(1,1);
            var truth=Sortie.Lane(1,1);
            var frames=new FlightPose[481];
            for(int i=1;i<481;i++)
            {
                var c=new Command{Move=i<256?V.Z:V.X,Roll=.4f,Boost=i<200,Look=new Vector2(.003f,-.001f)};
                truth.Step(c);frames[i]=new FlightPose(truth);
                if(i==36)flight.Local.P.Pos+=V.X;
                flight.Step(c);
                if(i>lag && i%4==0)flight.Commit(i-lag,frames[i-lag],false);
            }
            Require(flight.Corrections==1 && frames[480].Matches(new FlightPose(flight.Local)),"reconciliation "+lag);
        }
        Console.WriteLine("PASS • validated input, time limit, forced correction with 50/100/150 ms delayed acknowledgements");
        var host=new Session(null,451007);
        var guest=new Session(null,452008);
        var keys=new Frame{Network=true};
        void Step(Session s,Frame f)=>s.Update(f,1280,720);
        void Click(Session s,int x,int y)=>Step(s,new Frame{Click=true,Cursor=new Vector2(x,y)});
        void Pump(Func<bool> done,int max=600)
        {
            for(int i=0;i<max && !done();i++)
            {
                Step(host,new Frame{Dt=.01f});Step(guest,new Frame{Dt=.01f});
                Thread.Sleep(1);
            }
            Require(done(),"room transition "+host.Room?.State+" "+guest.Room?.State+" "+host.Message+" "+guest.Message);
        }
        try
        {
            host.Profile.Qualify(Activity.Deathmatch,700);
            Require(host.Profile.Begin(0,1),"test contract");
            int ticket=host.Profile.MissionNumber,bugs=host.Profile.Bugs;
            Click(host,1130,120);Step(guest,keys);
            host.InterfaceIndex=host.Addresses.IndexOf("127.0.0.1");
            host.NetworkPort=0;
            guest.Index=2;
            Click(host,408,457);
            Require(host.Room!=null && host.Room.Host,"host button");
            guest.NetworkPort=host.Room.Port;
            Step(guest,new Frame{Text="127.0.0.2"});
            Step(guest,new Frame{Erase=true});Step(guest,new Frame{Text="1"});
            Click(guest,860,457);
            Pump(()=>host.Room?.State==RoomState.Lobby && guest.Room?.State==RoomState.Lobby);
            Require(host.Room.Other==2 && guest.Room.Other==0,"identity");
            for(int heat=0;heat<2;heat++)
            {
                Step(host,new Frame{Action=true});
                Pump(()=>guest.Room.ThemReady);
                Require(!host.InFlight,"no one-sided start");
                Click(guest,620,457);
                Pump(()=>host.Room?.State==RoomState.Countdown && guest.Room?.State==RoomState.Countdown);
                Require(host.Game.Ticks==0 && guest.Game.Ticks==0,"false start");
                Require(host.Game.P.Pos.X==-4 && guest.Game.P.Pos.X==4,"separate starts");
                for(int frame=0;frame<12000 && (host.Mode!=ScreenMode.Report || guest.Mode!=ScreenMode.Report);frame++)
                {
                    if(frame%2==0)Step(host,RaceProbe.Fly(host,1/30f));
                    var g=RaceProbe.Fly(guest,1/60f);
                    if(heat==1 && frame<1380)g=new Frame{Dt=1/60f,FocusLost=true};
                    if(frame==420)g.Chart=true;
                    Step(guest,g);
                    if(frame%10==0)Thread.Sleep(1);
                    if(host.Room==null || guest.Room==null)throw new Exception("Disconnected "+frame+" "+host.Message+" "+guest.Message);
                }
                var a=host.Room;var b=guest.Room;
                Require(a.State==RoomState.Result && b.State==RoomState.Result,"both received finish");
                Console.WriteLine($"HEAT {heat+1} • result {a.Result}/{b.Result}, ticks {a.Tick}/{b.Tick}, gates {host.Game.Gate}/{guest.Game.Gate}, corrections {a.Corrections}/{b.Corrections}");
                Require(a.Result==b.Result && a.Tick==b.Tick && a.Result==(heat==0?2:1),"winner");
                Require(a.TheirGate==guest.Game.Gate && b.TheirGate==host.Game.Gate,"consistent gates");
            }
            Step(host,new Frame{Action=true});Step(guest,new Frame{Action=true});
            Pump(()=>host.InFlight && guest.InFlight);
            Step(guest,new Frame{Back=true});
            Require(guest.Mode==ScreenMode.Disconnect,"exit confirmation");
            Step(guest,new Frame{Tab=true});
            Pump(()=>host.Room==null);
            Require(host.Mode==ScreenMode.Network && guest.Mode==ScreenMode.Bay,"disconnect");
            Require(host.Profile.Active && ticket==host.Profile.MissionNumber && host.Profile.Bugs==bugs &&
                !guest.Profile.Unlocked && guest.Profile.BestRace==0,"campaign isolation");
            Step(guest,keys);
            host.InterfaceIndex=host.Addresses.IndexOf("127.0.0.1");
            Step(host,new Frame{Location=true});
            host.Connect(true);
            guest.NetworkPort=host.Room.Port;guest.Connect(false);
            Pump(()=>host.Room?.State==RoomState.Lobby && guest.Room?.State==RoomState.Lobby);
            Require(guest.Rift && guest.Room.Rift && host.Rift,"guest copies host course");
            Step(host,new Frame{Action=true});Step(guest,new Frame{Action=true});
            Pump(()=>host.InFlight && guest.InFlight);
            Require(host.Game.Map.Gates.Count==16 && guest.Game.Map.Gates.Count==16,"rift start");
            for(int i=0;i<9000 && (host.Mode!=ScreenMode.Report || guest.Mode!=ScreenMode.Report);i++)
            {
                if(i%2==0)Step(host,RaceProbe.Fly(host,1/30f));
                Step(guest,RaceProbe.Fly(guest,1/60f));if(i%10==0)Thread.Sleep(1);
            }
            Require(host.Room.Result==guest.Room.Result && host.Room.Tick==guest.Room.Tick &&
                host.Room.Result==2 && guest.Game.Gate==16 && guest.Profile.BestRift==0,"rift finish");
            Console.WriteLine($"RIFT paired • {host.Game.Gate}/{guest.Game.Gate} gates, winner {guest.Room.Result} at {guest.Room.Tick}");
            Console.WriteLine("PASS • loopback TCP at 30/60 FPS, ready, two heats, rematch, disconnect, fresh join, isolated campaign");
        }
        finally{host.Leave();guest.Leave();}
    }
}

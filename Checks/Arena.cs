using System;
using System.Numerics;
using System.Threading;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckArena()
    {
        var menu=new Session(null,679001);
        menu.Network();menu.SelectNet(-3);
        for(int n=-2;n<=4;n++)
        {
            menu.Update(new Frame{Tab=true},1280,720);
            Require((menu.Duel?menu.ArenaChoice:menu.Rift?-2:-3)==(n==4?-3:n),"keyboard mode "+n);
        }
        menu.Leave();
        var aim=new Vector2(640,360);
        var labels=new Vector2[7];
        Require(Interface.PlaceTag(labels.AsSpan(0,0),aim,aim,aim-new Vector2(0,46),720,out labels[0]) &&
            labels[0].Y<274,"lock clear of aim and route");
        Require(Interface.PlaceTag(labels.AsSpan(0,1),labels[0],aim,null,720,out labels[1]) &&
            MathF.Abs(labels[0].Y-labels[1].Y)>=30,"stacked pilots");
        Require(!Interface.PlaceTag(labels.AsSpan(0,2),new Vector2(640,160),aim,new Vector2(640,160),720,out _),"respect HUD edge");
        var pilots=new int[8];
        var inputs=new Command[8];
        FleetRound Match(ArenaMode mode,int mask=255)=>new FleetRound(new FleetState(mode,mask,mask&170),pilots);
        var map=new Level();
        for(int i=0;i<=FleetState.Road;i++)
            Require(map.IsClear(FleetState.Along(i),4),"convoy path "+i);
        Require(FleetState.Along(FleetState.Road)==Level.At(0,-4,6),"unload position");
        foreach(ArenaMode mode in Enum.GetValues(typeof(ArenaMode)))
        {
            var match=Match(mode);
            for(int i=0;i<8;i++)
            {
                var a=match.Lanes[i].P;
                Require(map.IsClear(a.Pos,Pilot.Radius),"bad pad "+mode+" "+i);
                for(int j=0;j<i;j++)Require(Distance(a.Pos,match.Lanes[j].P.Pos)>6,"overlap "+mode+" "+i);
            }
            var state=match.Board;
            state.Tick=state.Limit-1;
            match.Advance(inputs);
            Require(state.Result==(mode<ArenaMode.Reactor?FleetState.Draw:FleetState.Ice),"timeout "+mode);
            int tick=state.Tick;match.Advance(inputs);Require(tick==state.Tick,"frozen final");
        }
        var fight=Match(ArenaMode.Teams,15);
        void Set(int seat,Vector3 here,Vector3 target)
        {
            fight.Lanes[seat].SpawnDuel(here,target);fight.Lanes[seat].Guard=0;
        }
        Set(0,-Z*20,Z);Set(2,Vector3.Zero,-Z);Set(1,Z*18,-Z);Set(3,X*18,-X);
        inputs[0]=new Command{Fire=true,Salvo=true};
        fight.Advance(inputs);
        Require(fight.Lanes[2].P.Shield==35 && fight.Lanes[1].P.Shield==0 && fight.Board.Count==3 &&
            fight.Board.Shots[0].Target==1,"friendly immunity, rocket target and hit");
        inputs[0]=default;
        for(int i=0;i<100;i++)fight.Advance(inputs);
        Require(fight.Lanes[1].P.Armor==55,"three missiles");
        Set(0,Level.Dock,Level.Cave);Set(1,Level.Cave,Level.Dock);Set(3,Level.RelayA,Level.Hub);
        inputs[0]=new Command{Fire=true,Salvo=true};fight.Advance(inputs);
        Require(fight.Board.Count==0 && fight.Lanes[1].P.Shield==35,"wall occlusion");
        fight=Match(ArenaMode.Solo,3);
        Set(0,-Z*20,Z);Set(1,Z*20,-Z);
        inputs[0]=inputs[1]=new Command{Fire=true};
        for(int j=0;j<37;j++)fight.Advance(inputs);
        Require(fight.Board.Kills[0]==1 && fight.Board.Kills[1]==1 && fight.Lanes[0].Down==360,"simultaneous kills");
        inputs[0]=inputs[1]=default;
        for(int j=0;j<360;j++)fight.Advance(inputs);
        Require(fight.Lanes[0].Guard==240 && fight.Lanes[1].Guard==240 && Distance(fight.Lanes[0].P.Pos,fight.Lanes[1].P.Pos)>6,"safe return");
        fight=Match(ArenaMode.Reactor,3);
        Set(0,Level.Core-Z*23,Level.Core);inputs[0]=new Command{Fire=true};fight.Advance(inputs);
        Require(fight.Board.Health[2]==FleetState.CoreHP,"core shield");
        Set(1,Level.RelayA-Z*16,Level.RelayA);inputs[1]=inputs[0];fight.Advance(inputs);
        Require(fight.Board.Health[0]==FleetState.NodeHP,"defender cannot destroy relay");
        inputs[0]=inputs[1]=default;
        fight=Match(ArenaMode.Convoy,3);
        Set(1,Level.Dock+Z*8,Level.Dock);fight.Advance(inputs);
        Require(fight.Board.Blocked && fight.Board.Travel==0,"convoy blocked");
        Set(1,Level.Hub,Z);fight.Advance(inputs);float distance=fight.Board.Travel;
        Set(0,Level.RelayB,Z);fight.Advance(inputs);
        Require(distance>0 && fight.Board.Travel==distance && !fight.Board.Escorted,"convoy unattended");
        Console.WriteLine("PASS arena rules, pads, missile sweep, friendly fire, double KO, convoy route, shield and timeouts");
        foreach(ArenaMode mode in Enum.GetValues(typeof(ArenaMode)))CheckArenaNetwork(mode);
        ArenaConnections();
        CheckDuel();CheckDuelRoom();CheckPair();
    }
    static void CheckArenaNetwork(ArenaMode mode)
    {
        using var test=new ArenaProbe(new Session(null,670009),mode);
        var draw=new DrawCheck();
        int shots=0,dead=0;
        while(!test.Done)
        {
            test.Step();
            if(test.Stage<=3)Thread.Sleep(1);
            var s=test.Host;
            if(test.Frames%23==0 || test.Stage!=4)
            {
                Stage.Draw(s,draw);Interface.Draw(s,draw);
            }
            if(s.Fleet?.Board==null)continue;
            if(s.Fleet.Board.Count>0)shots++;
            if(s.Game.Down>0)dead++;
        }
        var f=test.Host.Fleet;var b=f.Board;
        Console.WriteLine($"ARENA {mode} seats={f.Total} result={b.Result} time={b.Tick/120f:F1} score={string.Join(",",b.Kills)} hp={string.Join(",",b.Health)} cargo={b.Travel} shots={shots} dead={dead} pos={f.Game.P.Pos}");
        Require(f.Total==8 && f.Balanced && draw.Meshes>0 && draw.Labels>0 && b.Tick>0,"eight pilots "+mode);
        if(mode==ArenaMode.Reactor || mode==ArenaMode.Convoy)Require(b.Result==FleetState.Amber,"attack victory "+mode);
        else Require(b.Score(0)+b.Score(1)>0 && shots>0,"network weapons "+mode);
        if(mode==ArenaMode.Reactor || mode==ArenaMode.Convoy)
        {
            int oldBlue=f.Blue;
            for(int k=1;k<8;k++)test.Pilots[k].Update(new Frame{Action=true},1280,720);
            for(int step=0;step<600 && test.Pilots[7].Mode==ScreenMode.Report;step++)
            {
                foreach(var s in test.Pilots)s.Update(new Frame{Action=s==test.Host && f.InLobby && f.CanStart,Dt=.02f},1280,720);
                Thread.Sleep(1);
            }
            foreach(var s in test.Pilots)
                Require(s.InFlight && s.Fleet.Blue==(255^oldBlue) && s.Fleet.Board.Travel==0 && s.Fleet.Board.Health[2]==FleetState.CoreHP,"reset and switch sides");
        }
    }
    static void ArenaConnections()
    {
        var rooms=new Session[9];
        var draw=new DrawCheck();
        try
        {
            var host=rooms[0]=new Session(null,670011);
            host.Network();host.SelectNet(1);host.FleetPort=0;
            host.InterfaceIndex=host.Addresses.IndexOf("127.0.0.1");host.Connect(true);
            void Add(int id)
            {
                var s=rooms[id]=new Session(null,671020+id);
                s.Network();s.SelectNet(0);s.FleetPort=host.Fleet.BoundPort;
                s.Destination="127.0.0.1";s.Connect(false);
            }
            void Pump(Func<bool> goal,int duration=800)
            {
                for(int frame=0;frame<duration && !goal();frame++)
                {
                    foreach(var s in rooms)if(s?.Fleet!=null)s.Update(new Frame{Dt=.02f},1280,720);
                    Thread.Sleep(1);
                }
                Require(goal(),"lobby stalled "+host.Fleet?.Total+" "+host.Fleet?.State);
            }
            Add(1);Add(2);
            Pump(()=>rooms[2].Fleet?.Total==3 && rooms[1].Fleet?.Total==3);
            host.Fleet.Confirm();Require(!host.Fleet.CanStart,"no uneven start");
            int mask=host.Fleet.Blue;
            rooms[2].Fleet.SwitchTeam();
            Pump(()=>host.Fleet.Blue!=mask);
            rooms[2].Fleet.SwitchTeam();Pump(()=>host.Fleet.Blue==mask);
            rooms[2].Leave();Pump(()=>host.Fleet.Total==2);
            for(int i=2;i<8;i++)Add(i);
            Pump(()=>rooms[7].Fleet?.Total==8 && rooms[1].Fleet?.Total==8);
            Add(8);Pump(()=>rooms[8].Fleet==null);
            Require(host.Fleet.Total==8 && host.Fleet.Balanced,"ninth guest rejected");
            int blue=host.Fleet.Blue;
            int opposite=Array.FindIndex(rooms,s=>s?.Fleet!=null && (blue&(1<<s.Fleet.Seat))!=0);
            var other=rooms[opposite].Fleet;
            host.Fleet.SwitchTeam();
            Pump(()=>other.WantsSwap(0));
            Require(host.Fleet.Blue==blue && host.Fleet.Balanced,"no involuntary team swap");
            host.Fleet.SwitchTeam();Pump(()=>!other.WantsSwap(0));
            other.SwitchTeam();Pump(()=>host.Fleet.WantsSwap(other.Seat));
            host.Fleet.SwitchTeam();
            Pump(()=>other.Blue==(blue^1^(1<<other.Seat)));
            Require(host.Fleet.Balanced && other.SwapMask==0,"consensual full room swap");
            host.Fleet.SwitchTeam();other.SwitchTeam();
            Pump(()=>other.Blue==blue && host.Fleet.Blue==blue);
            rooms[1].Fleet.SwitchTeam();Pump(()=>host.Fleet.WantsSwap(rooms[1].Fleet.Seat));
            rooms[1].Fleet.Confirm();Pump(()=>rooms[1].Fleet.Prepared(rooms[1].Fleet.Seat));
            Require(host.Fleet.SwapMask==0,"ready cancels pending swap");
            rooms[1].Fleet.Confirm();Pump(()=>!host.Fleet.Prepared(rooms[1].Fleet.Seat));
            for(int i=1;i<8;i++)rooms[i].Fleet.Confirm();
            Pump(()=>host.Fleet.CanStart);host.Fleet.Confirm();
            Pump(()=>rooms[7].Fleet.State==RoomState.Playing);
            int tick=host.Fleet.Board.Tick;
            for(int frame=0;frame<100;frame++)
                for(int i=0;i<7;i++)rooms[i].Update(new Frame{Dt=.016f},1280,720);
            Require(host.Fleet.Board.Tick>tick+150 && host.Fleet.Total==8,"no lockstep with delayed guest");
            rooms[7].Leave();Pump(()=>host.Fleet.Total==7 && rooms[1].Fleet.Total==7);
            foreach(var size in new[]{(1280,720),(960,720),(1920,1080)})
            {
                host.Update(new Frame{Tab=true,Dt=.016f},size.Item1,size.Item2);
                Interface.Draw(host,draw);Stage.Draw(host,draw);
            }
            for(int i=1;i<7;i++)if((host.Fleet.Blue&(1<<rooms[i].Fleet.Seat))!=0)rooms[i].Leave();
            Pump(()=>host.Mode==ScreenMode.Report);
            Require(host.Fleet.Board.Result==FleetState.Amber,"team forfeit");
            host.Leave();
            Console.WriteLine("PASS arena join limit, replacement, teams, ready, 3 displays, delayed input, guest loss, forfeit and rematch");
        }
        finally{foreach(var s in rooms)s?.Leave();}
    }
}

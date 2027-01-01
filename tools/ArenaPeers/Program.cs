// Integration test. Eight independent event loops with a real TCP connection per guest.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Deathsend;
using static Deathsend.V;

static class ArenaPeers
{
    const int TimeoutSeconds=240;
    static async Task Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        if(args.Length==3)
        {
            Play(int.Parse(args[0]),int.Parse(args[1]),int.Parse(args[2]));
            return;
        }
        var children=new List<Process>();
        var reports=new List<Task<string>>();
        using var timer=new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds+20));
        Process Launch(int hz,int port)
        {
            var config=new ProcessStartInfo("dotnet")
            {
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,
                ArgumentList={typeof(ArenaPeers).Assembly.Location,children.Count.ToString(),hz.ToString(),port.ToString()}
            };
            config.Environment["DOTNET_PROCESSOR_COUNT"]="1";
            var p=Process.Start(config);
            children.Add(p);
            return p;
        }
        try
        {
            Console.WriteLine("Loopback TCP. Team match with 8 independent .NET processes, both sides active, no renderer.");
            var host=Launch(60,0);
            string endpoint=await host.StandardOutput.ReadLineAsync(timer.Token);
            if(!int.TryParse(endpoint,out int port) || port<=0)throw new Exception("Host did not open a listener");
            foreach(int rate in new[]{30,50,45,40,60,36,48})Launch(rate,port);
            foreach(var p in children)reports.Add(p.StandardOutput.ReadToEndAsync(timer.Token));
            await Task.WhenAll(children.Select(p=>p.WaitForExitAsync(timer.Token)));
            var scores=(await Task.WhenAll(reports)).Select(s=>s.Trim()).OrderBy(s=>s).ToArray();
            foreach(string score in scores)Console.WriteLine(score);
            for(int n=0;n<8;n++)
                if(children[n].ExitCode!=0 || !scores[n].StartsWith($"seat={n} ") || !scores[n].Contains(" tick=") ||
                    scores[n].Split(" tick=")[1]!=scores[0].Split(" tick=")[1])
                    throw new Exception("Scores, seats or final tick failed to match");
            Console.WriteLine("PASS 8 processes, identical scorecards, winner and final tick.");
        }
        finally
        {
            foreach(var child in children)
            {
                if(!child.HasExited)child.Kill();
                child.Dispose();
            }
        }
    }

    // No state changes or privileged target information. Use the nearest visible rival,
    // otherwise follow the route offered on this pilot's own screen.
    static Frame Steer(Session s,float dt)
    {
        var frame=new Frame{Dt=dt};
        var f=s.Fleet;
        if(f.State!=RoomState.Playing || s.Game.Down>0)return frame;
        var game=s.Game;
        var ship=game.P;
        var target=game.Hint;
        float range=float.MaxValue;
        int rival=-1;
        for(int i=0;i<8;i++)
        {
            if(!f.Listed(i) || f.Board.Friend(i,f.Seat) || f.Poses[i].Fight.Down!=0)continue;
            var pos=f.Ships[i].Pos;
            float distance=Distance(ship.Pos,pos);
            if(distance>=range || !game.Map.Visible(ship.Pos,pos))continue;
            range=distance;
            target=pos;
            rival=i;
        }
        var local=Quaternion.Inverse(ship.Rotation).Apply(target-ship.Pos);
        var dir=Unit(local);
        frame.Delta=new Vector2(MathF.Atan2(dir.X,dir.Z),-MathF.Asin(Math.Clamp(dir.Y,-1,1)))*
            (MathF.Min(.37f,dt*8)/.0038f);
        bool fire=rival>=0 && f.Poses[rival].Fight.Guard==0;
        bool brake=range<45;
        frame.Controls=new Command
        {
            Move=brake?default:Limit(local/11,1),Brake=brake,Fire=fire && dir.Z>.9992f,
            Salvo=fire && game.HasLock && ship.Missiles>=3 && game.Reload==0
        };
        return frame;
    }

    static void Play(int id,int hz,int port)
    {
        bool host=id==0;
        var s=new Session(null,678000+id){Guest=!host,Index=id%Hull.All.Length};
        try
        {
            s.Network();
            s.SelectNet(host?(int)ArenaMode.Teams:(int)ArenaMode.Solo);
            s.Destination="127.0.0.1";
            s.InterfaceIndex=s.Addresses.IndexOf(s.Destination);
            s.FleetPort=port;
            s.Connect(host);
            var f=s.Fleet??throw new Exception(s.Message);
            if(host)Console.WriteLine(f.BoundPort);
            bool ready=false,playing=false;
            var clock=Stopwatch.StartNew();
            double last=0,start=0,deadline=0;
            int count=0,peak=0;
            while(clock.Elapsed.TotalSeconds<TimeoutSeconds)
            {
                double now=clock.Elapsed.TotalSeconds;
                var frame=Steer(s,(float)(now-last));
                last=now;
                if(!ready && f.Total==8 && f.State==RoomState.Lobby && f.Mode==ArenaMode.Teams && (!host || f.CanStart))
                    frame.Action=ready=true;
                s.Update(frame,1280,720);
                if(f.Closed || playing && f.Total!=8)throw new Exception("Lost a player "+f.Failure);
                if(f.State==RoomState.Playing)
                {
                    if(!playing){playing=true;start=now;}
                    count++;peak=Math.Max(peak,f.Pending);
                }
                if(f.State==RoomState.Result)
                {
                    var b=f.Board;
                    if(!playing || b.Result==0 || Math.Max(b.Score(0),b.Score(1))<b.Goal ||
                        Math.Min(b.Score(0),b.Score(1))<1 || b.Mask!=255 || b.Kills.Sum()!=b.Deaths.Sum() ||
                        !f.Balanced || s.Mode!=ScreenMode.Report || s.Profile.Unlocked)throw new Exception("Invalid result");
                    Console.WriteLine($"seat={f.Seat} targetHz={hz} measuredHz={Math.Round(count/(now-start))} peakPending={peak}"+
                        $" tick={b.Tick} mask={b.Mask} result={b.Result} score={b.Score(0)}-{b.Score(1)}"+
                        $" kills={string.Join(",",b.Kills)} deaths={string.Join(",",b.Deaths)}");
                    if(host)Thread.Sleep(1400);
                    return;
                }
                deadline=Math.Max(now,deadline+1.0/hz);
                Thread.Sleep(Math.Max(1,(int)((deadline-clock.Elapsed.TotalSeconds)*1000)));
            }
            throw new Exception($"Timeout at {f.State}, {f.Total} seats, tick {f.Board?.Tick}");
        }
        finally{s.Leave();}
    }
}

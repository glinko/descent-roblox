using System;
using System.Linq;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckCharts()
    {
        var route=new System.Collections.Generic.List<Vector3>();
        int min=int.MaxValue,max=0;
        for(int seed=0;seed<8;seed++)
        {
            var space=new Level(Region.Nexus,seed);
            int before=space.Trace(Level.Receiver,Level.Origin,route);
            min=Math.Min(min,before);max=Math.Max(max,before);
            Require(route[0]==Level.Receiver && route.Last()==Level.Origin && route.Any(p=>MathF.Abs(p.Y)>40) &&
                !route.Contains(Level.Door),"shaft detour");
            foreach(var p in route)Require(space.IsClear(p,Pilot.Radius),"clear detour");
            space.OpenDrive();
            int direct=space.Trace(Level.Receiver,Level.Origin,route);
            Require(direct==300 && direct<before && route.Contains(Level.Door) && route.All(p=>p.X==0 && p.Y==0),"direct path");
            var restored=new Level(Region.Nexus,seed,true);
            Require(restored.Trace(Level.Receiver,Level.Origin)==direct && restored.Tunnels.SequenceEqual(space.Tunnels),"restored chart");
            foreach(var level in new[]{space,new Level(Region.Hollow,seed),new Level(Region.Circuit,seed)})
                foreach(var tube in level.Tunnels) Require(level.Visible(tube.A,tube.B),"chart vs map");
        }
        var session=new Session(null,416013);
        void Input(Frame f)=>session.Update(f,1280,720);
        Input(new Frame{Action=true});
        Input(new Frame{Chart=true});
        Require(session.Mode==ScreenMode.Map && session.Chart.Meters>0,"circuit chart");
        var yaw=session.Chart.Yaw;
        Input(new Frame{Held=true,Delta=new Vector2(110,90),Dt=.1f,Controls=new Command{Move=Z}});
        Require(session.Game.Ticks==0 && session.Chart.Yaw!=yaw,"time frozen on chart");
        Input(new Frame{Reset=true});Require(session.Chart.Yaw==yaw,"reset chart");
        Input(new Frame{FocusLost=true});Require(session.Mode==ScreenMode.Pause,"blur chart");
        Input(new Frame{Chart=true});
        Input(new Frame{Click=true,Held=true,Cursor=new Vector2(925,613)});
        Require(session.InFlight && session.Chart==null,"return to flight");
        Console.WriteLine($"PASS • chart controls and 8 passable variants, receiver to dock {min}–{max} m to 300 m");
    }
}

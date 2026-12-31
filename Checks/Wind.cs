using System;
using System.Numerics;
using System.IO;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckWind()
    {
        CheckDose();
        CheckBlast();
        foreach(var hull in Hull.All)
        {
            var s=new Session(null,416013);
            s.Index=Array.IndexOf(Hull.All,hull);
            s.Update(new Frame{Wind=true},1280,720);
            s.Update(new Frame{Action=true},1280,720);
            var g=s.Game;
            Require(g.Raid && !g.Map.IsClear(Level.Sunstone,3) && g.Map.Trace(Level.Throne,Level.Sunstone)<0,"sealed vault");
            int maxDose=0;
            float start=0;
            while(!g.Ended && g.Ticks<12000)
            {
                var frame=Verification.WakeInput(g,false);
                s.Update(frame,1280,720);
                maxDose=Math.Max(maxDose,g.Dose);
                if(g.Stolen && start==0)start=g.Time;
            }
            Console.WriteLine($"WAKE {hull.Key} {g.State} t={g.Time:F2} guns={g.Kills} escape={g.Time-start-g.BlastAge:F2}s dose={maxDose} hull={g.P.Armor} pos={g.P.Pos} point={g.StoryPoint} hint={g.Hint}");
            Require(g.State==Phase.Won && maxDose==0 && g.InRefuge && g.Kills==3 && s.Profile.Atlas.SunstoneSaved && s.Profile.Chapters==0,"successful raid");
        }
    }

    static Sortie Wake(int i=0)=>new Sortie(Hull.All[i],Activity.SolarWake,new Session(null,443029).Profile);
    static void CheckDose()
    {
        foreach(bool raid in new[]{true,false})
        {
            // Polar caps and the animated stream must coincide with the playable field.
            for(int n=0;n<=60;n++)
            {
                float f=n/60f;
                var point=SolarWind.Surface(raid,f,n*1.37f,n*.7f);
                Require(MathF.Abs(SolarWind.Margin(raid,point,n*.7f,out _))<.001f,"wind surface alignment");
            }
            foreach(var mesh in new[]{Geometry.Aurora(raid),Geometry.Helios(raid),Geometry.BatteryMount()})
                Require(mesh.Vertices.Count>0 && mesh.Vertices.Count<65536 && mesh.Normals.TrueForAll(v=>MathF.Abs(v.LengthSquared()-1)<.002f),"wake model");
        }
        var g=Wake();
        g.P.Pos=Z*270+Y*105;
        for(int i=0;i<Sortie.GraceTicks;i++)g.Step(default);
        Require(g.InRadiation && g.Goal==g.Shelter && g.P.Shield==35 && g.WindEdge,"turn window");
        g.Step(default);
        Require(g.P.Shield<35 && g.P.Shield>0 && g.P.Armor==g.P.Ship.Armor,"first dose");
        g.P.Pos=g.Shelter;
        for(int i=0;i<63;i++)g.Step(default);
        Require(g.Dose==0 && !g.InRadiation && !g.Ended,"clear dose inside");
        g=Wake(5);
        g.P.Pos=Z*270+Y*105;
        g.P.Shield=100;
        for(int i=0;i<Sortie.LethalTicks-1;i++)g.Step(new Command{Activate=i==270});
        Require(!g.Ended,"heavy hull survives until limit");
        g.Step(default);Require(g.State==Phase.Lost && g.RadiationLoss,"full exposure kills through plates");
        foreach(var direction in new[]{X,-X,Y,-Y,Z,-Z})
        {
            var story=StoryStart(2,6);
            var orbit=new Sortie(story.Hull,Activity.OriginMind,story.Profile);
            orbit.P.Pos=Level.Sluice;orbit.Step(new Command{Repair=true});
            orbit.P.Pos=direction*(-Z==direction?150:161)+Z*42;
            if(direction==-Z)orbit.P.Pos+=X*172;
            bool warned=false;
            for(int k=0;k<1500 && !orbit.Ended;k++)
            {
                orbit.Step(new Command{Move=direction,Boost=true,Activate=k==0});
                warned|=orbit.WindEdge && !orbit.InRadiation;
            }
            Require(warned && orbit.RadiationLoss && orbit.WindMargin> -83 && orbit.Map.IsClear(orbit.P.Pos,3),"open orbit border "+direction+" "+orbit.P.Pos);
        }
        g=Wake(2);g.P.Pos=Z*294;
        while(!g.InRadiation && g.Ticks<160)g.Step(new Command{Move=Y,Boost=true,Activate=g.Ticks==0});
        Require(g.InRadiation,"boost beyond stream");
        for(int i=0;i<119;i++)g.Step(new Command{Move=Unit(g.Shelter-g.P.Pos)});
        Require(!g.InRadiation && g.P.Shield==35,"boost recovery");
        g=Wake(5);g.P.Pos=Z*265;
        while(!g.InRadiation && g.Ticks<390)g.Step(new Command{Move=Y,Boost=true});
        Require(g.InRadiation,"warden outside");
        for(int i=0;i<174;i++)g.Step(new Command{Move=-Y});
        Require(!g.InRadiation && g.P.Shield==35,"warden recovery");
        Console.WriteLine("PASS wind alignment, both caps, six directions, fast and heavy turn, damage, recovery, lethal dose");
    }
    static void CheckBlast()
    {
        var s=new Session(null,446667);
        void Send(Frame f)=>s.Update(f,1280,720);
        Send(new Frame{Wind=true});Send(new Frame{Action=true});
        var g=s.Game;
        g.P.Pos=Z*605;
        g.Step(new Command{Repair=true});
        Require(!g.PortOpen && !g.Stolen && !g.Map.Visible(g.P.Pos,Level.Sunstone),"gate shields chamber");
        for(int i=1;i<210;i++)g.Step(default);
        Require(g.P.Shield==35,"laser telegraph");
        for(int i=0;i<8;i++)g.Step(default);
        Require(g.P.Shield==25,"beam punishes stationary pilot");
        g=Wake();g.P.Pos=Z*605;
        for(int i=0;i<220;i++)g.Step(new Command{Move=i>125?X:Vector3.Zero});
        Require(g.P.Shield==35,"strafe evades fixed beam");
        Send(new Frame{Back=true});Send(new Frame{Reset=true});g=s.Game;
        for(int j=0;j<5000 && !g.Stolen && !g.Ended;j++)Send(Verification.WakeInput(g));
        Require(g.Stolen && MathF.Abs(g.Remaining-Sortie.WakeLimit)<.001f && g.Map.Trace(g.P.Pos,Level.Refuge)>0,$"pickup arms countdown {g.State} {g.StoryPoint} {g.P.Pos} {g.Remaining} {g.Kills}");
        Send(new Frame{Chart=true});
        for(int i=0;i<10;i++)Send(new Frame{Dt=.1f});
        Require(MathF.Abs(g.Remaining-Sortie.WakeLimit)<.001f,"map freezes escape");
        Send(new Frame{Chart=true});
        for(int i=0;i<Sortie.WakeLimit*120-1;i++)g.Step(default);
        Require(!g.BlastScene,"timer duration");
        g.Step(default);
        Require(g.BlastScene && !g.InRefuge,"detonation");
        while(!g.Ended)Send(new Frame{Dt=.05f});
        Require(g.State==Phase.Lost && !s.Profile.Atlas.SunstoneSaved,"no reward on timeout");
        Send(new Frame{Action=true});g=s.Game;
        Require(g.PortOpen && !g.Stolen && g.Kills==3 && Distance(g.P.Pos,Level.Sunstone)<20,"retry at vault");
        for(int i=0;i<5100 && !g.Ended;i++)Send(Verification.WakeInput(g));
        Require(g.State==Phase.Won && s.Profile.Atlas.SunstoneSaved,"retry victory");
        string path=Path.Combine(Path.GetTempPath(),"Wake-"+Guid.NewGuid().ToString("N"),"pilot.cfg");
        var pilot=new Session(path,446690);
        pilot.Save();
        Require(pilot.Profile.Atlas.CaseClosed(1,false) && pilot.Profile.Atlas.SaveSunstone(),"save artifact");
        var atlas=new Session(path,446690).Profile.Atlas;
        Require(atlas.SunstoneSaved && atlas.Rescued(1) && !atlas.Rescued(2) && atlas.Pact==10,"independent Atlas bit");
        Console.WriteLine("PASS guns, strafe, interlock, timeout, retry, reward, SOS and profile reload");
    }
}

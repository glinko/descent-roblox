using System;
using Deathsend;
using static Deathsend.V;
partial class Run
{
    static void CheckOrbit()
    {
        var s=StoryStart(0,6);
        var g=new Sortie(s.Hull,Activity.OriginMind,s.Profile);
        Require(g.Map.Trace(Level.Sluice,Level.BlackBox)<0,"closed hangar");
        g.P.Pos=Level.Sluice;g.Step(new Command{Repair=true});
        Require(g.StoryPoint==1 && !g.Map.IsClear(Level.Throne,3) && !g.Map.Visible(Level.BoreSide,Level.BoreNorth),"solid rock");
        foreach(var pos in new[]{X,-X,Y,-Y,Z,-Z})
            Require(g.Map.Trace(Level.Sluice,Level.Throne+pos*160)>0,"room to orbit");
        g.P.Pos=Level.BlackBox;g.Step(new Command{Repair=true});
        g.P.Pos=Level.ReceiverDish;g.Step(new Command{Repair=true});g.ToggleRoute();
        Require(g.SideBore && g.Goal==Level.BoreSide && g.Map.Trace(g.P.Pos,Level.Throne)>0,"alternate entrance");
        var meshes=Geometry.Build(g.Map);
        meshes.Add(Geometry.StarShell());meshes.Add(Geometry.OrbitalBands());
        meshes.Add(Geometry.Ark(false));meshes.Add(Geometry.Ark(true));
        foreach(var m in meshes)
        {
            Require(m.Vertices.Count>0 && m.Vertices.Count<65536 && m.Normals.Count==m.Vertices.Count,"mesh limit");
            for(int i=0;i<m.Vertices.Count;i++)
            {
                var n=m.Normals[i];
                Require(n.LengthSquared()>.99f && n.LengthSquared()<1.01f,"unit normals");
                if(m.Texture=="sky" && m.Vertices[i].LengthSquared()>1000000)
                    Require(System.Numerics.Vector3.Dot(n,m.Vertices[i])<0,"stars must face the camera");
            }
        }
        g.P.Pos=Level.BoreSide;g.Step(default);
        Require(g.StoryPoint==4 && g.SideBore,"side entry");
        for(int ship=0;ship<6;ship++)VerifyChapter(ship,6);
        s=StoryStart(0,6);g=new Sortie(s.Hull,Activity.OriginMind,s.Profile);
        g.P.Pos=Level.Sluice;g.Step(new Command{Repair=true});
        for(int i=0;i<3030;i++)g.Step(default);
        Require(g.Signals==7 && g.Targets.Count==2,"three emergency signals");
        for(int j=0;j<3;j++)
        {
            g.TuneSOS();Require(g.JobIndex==j,"next rescue");
            for(int i=0;i<5000 && g.Diversion;i++)
            {
                var cmd=Verification.FlyStory(g);
                // Apply the same angular input as Session for the directed call.
                var c=cmd.Controls;c.Look=new System.Numerics.Vector2(cmd.Delta.X,-cmd.Delta.Y)*.0038f;
                g.Step(c);
            }
            Require(!g.Diversion && s.Profile.Atlas.Rescued(j),"rescue "+j+" "+g.P.Pos+" "+g.P.Armor);
        }
        Require(s.Profile.Atlas.Pact==30 && g.StoryPoint==1,"contracts independent");
        for(int j=0;j<3;j++)
        {
            s.Profile.Atlas.Collect(2+j*3);
            s.Profile.Atlas.CyclePrototype();
            Require(g.PlayerShell==1+j,"rare hull");
        }
        for(int j=1;j<=3;j++)
        {
            g.P.Shield=0;
            g.Shots.Add(new Projectile{Pos=g.P.Pos,Velocity=Z*8,Damage=1});
            g.Step(default);Require((int)g.Fault==j,"specific fault "+j+" "+g.Fault);
            for(int i=0;i<620;i++)g.Step(new Command{Fix=true,Brake=true});
            Require(g.Fault==Failure.Sound,"repaired");
        }
    }
}

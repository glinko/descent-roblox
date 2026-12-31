using System;
using System.Numerics;
using Deathsend;
using static Deathsend.V;
partial class Run
{
    static void CheckReflection()
    {
        var s=StoryStart(0,4);
        var g=new Sortie(s.Hull,Activity.Reflection,s.Profile);
        g.ToggleRoute();Require(g.Changes==0,"no lens");
        g.P.Pos=Level.Spindle;g.Step(new Command{Repair=true});
        g.P.Pos=Level.At(4,0,0);g.ToggleRoute();
        Require(!g.LensClear && !g.Wrecked,"solid overlaid wall");
        var t=g.Targets[0];t.Hp=17;g.P.Pos=Level.Hub;g.P.Velocity=Z*3;
        g.ToggleRoute();g.ToggleRoute();
        Require(g.Changes==1 && g.Wrecked && !g.Targets.Contains(t) && g.P.Velocity==Z*3,"continuous lens");
        foreach(var m in Geometry.Build(g.Map))Require(m.Vertices.Count<65536,"wreckage batches");
        for(int i=0;i<95;i++)g.Step(default);
        g.ToggleRoute();Require(g.Targets.Contains(t) && t.Hp==17,"guard memory");
        for(int ship=0;ship<6;ship++)VerifyChapter(ship,4);
        var dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"Mirror-"+Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        try
        {
            string file=System.IO.Path.Combine(dir,"mirror.ds");
            var data=new Continuity(file,281060);
            var oldLine="ATLAS1 281060 "+string.Join(" ",new int[33]);
            uint sum=2166136261;
            foreach(char c in oldLine)sum=unchecked((sum^c)*16777619);
            System.IO.File.WriteAllLines(file+".atlas",new[]{oldLine,sum.ToString("X8")});
            Require(!data.Atlas.WriteError && data.Atlas.Findings==0 && data.Atlas.Log(Finding.Ruins),"atlas1 upgrade");
            Require(new Continuity(file).Atlas.Knows(Finding.Ruins),"scan recovered");
        }
        finally{System.IO.Directory.Delete(dir,true);}
    }
}

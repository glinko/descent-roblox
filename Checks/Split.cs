using System;
using System.Numerics;
using Deathsend;
using static Deathsend.V;
partial class Run
{
    static void CheckSplit()
    {
        var s=StoryStart(0,5);
        var g=new Sortie(s.Hull,Activity.Fracture,s.Profile);
        g.P.Pos=Level.TimeWindow;g.P.Rotation=Face(X);
        for(int i=0;i<665;i++)g.Step(default);
        Require(!g.AtWindow,"read projection");
        g.P.Pos=Level.BluePad;var q=g.P.Rotation=Rot(Z,47);
        for(int i=0;i<181;i++)g.Step(default);
        Require(g.FirstRecorded,"marked");
        g.P.Pos=Level.Hub;g.P.Rotation=Rot(X,75);
        for(int i=0;i<300;i++)g.Step(default);
        Require(g.HasShadow && g.Shadow.Pos==Level.BluePad && Quaternion.Dot(g.Shadow.Q,q)>.9999f,"exact delayed pose");
        for(int i=0;i<265;i++)g.Step(default);
        Require(!g.FirstRecorded && g.StoryPoint==0,"missed dual lock");
        g.P.Pos=Level.AmberPad;
        for(int i=0;i<490;i++)g.Step(default);
        Require(g.StoryPoint==0,"present alone cannot unlock");
        for(int ship=0;ship<6;ship++)VerifyChapter(ship,5);
    }
}

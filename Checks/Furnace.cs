using System;
using System.Numerics;
using Deathsend;
using static Deathsend.V;
partial class Run
{
    static Session StoryStart(int index,int chapters)
    {
        var s=new Session(null,718363){Index=index};
        Require(s.Profile.SaveQuiet(2),"seed quiet record");
        for(int n=0;n<chapters;n++)
            Require(s.Profile.SaveChapter((Activity)((int)Activity.ReturnFlight+n),0,true),"seed chapter "+n);
        return s;
    }
    static void CheckFurnace()
    {
        var s=StoryStart(0,2);
        var game=new Sortie(s.Hull,Activity.Furnace,s.Profile);
        foreach(var m in Geometry.Build(game.Map))Require(m.Vertices.Count<65536,"batch budget");
        Require(game.Map.Trace(Level.Origin,Level.ForgeDoor)>1000 && game.Map.Trace(Level.ColdTap,Level.FurnaceTap)>300,"forge paths");
        game.P.Pos=Level.At(0,0,5);
        for(int i=0;i<240;i++)game.Step(default);
        Require(game.HullHeat>.09f,"hot vein");
        game.AddHeat(.7f);
        for(int i=0;i<80;i++)game.Step(new Command{Fire=true});
        for(int i=0;i<40;i++)game.Step(default);
        Require(game.P.Gun.HeatTicks==60 && game.HotMetal,"half laser cooldown");
        game.AddHeat(1);
        for(int i=0;i<96;i++)game.Step(default);
        Require(game.Scorches>=1 && game.P.Shield<35,"overheat");
        game.P.Pos=Level.ColdTap;
        for(int i=0;i<240;i++)game.Step(default);
        Require(game.HullHeat<.01f && game.InChill,"quench");
        game=new Sortie(s.Hull,Activity.Furnace,s.Profile);
        var tick=game.Smiths.Find(a=>a.Body.Type==Actor.Tick && a.Body.Pos.Y<0);
        game.P.Pos=tick.Body.Pos+Y*3;
        game.Step(default);game.Step(default);
        Require(tick.Attached && game.Leeching,"attach");
        for(int n=0;n<120;n++)game.Step(new Command{Roll=1});
        Require(!tick.Attached && !tick.Body.Alive,"shake");
        var stoker=game.Smiths[0].Body;
        game.P.Pos=stoker.Pos-Z*30;
        for(int n=0;n<185;n++)game.Step(default);
        Require(game.Flares>0,"stoker burst");
        var caster=game.Smiths.Find(a=>a.Body.Type==Actor.Caster);
        game.P.Pos=caster.Body.Pos+Z*13;
        game.Step(default);
        Require(game.FlameWall && game.FoundryCasts==1,"casting");
        caster.Body.Hp=0;
        for(int n=0;n<100;n++)game.Step(default);
        Require(game.ForgeRepairs>0 && caster.Body.Alive,"salvage repair");
        game=new Sortie(s.Hull,Activity.Furnace,s.Profile);
        game.P.Pos=Level.FurnaceTap;game.P.Shield=0;game.AddHeat(1);
        game.Step(new Command{Repair=true});
        Require(game.StoryPoint==1 && game.Scorches==1 && game.Fault==Failure.Sound && game.HullHeat==0,"pump flush");
        game.P.Pos=Level.Quench;game.AddHeat(.86f);game.Step(new Command{Repair=true});
        Require(game.StoryPoint==3 && game.HullHeat==0,"quench flush");
        var draw=new DrawCheck();
        for(int ship=0;ship<6;ship++)
        foreach(bool cold in new[]{true,false})
        {
            s=StoryStart(ship,2);
            var probe=new Verification(s,_=>{},Console.WriteLine);
            probe.PreviewFurnace(cold);
            while(!probe.FurnaceFinished(cold))
            {
                probe.Tick(1280,720);
                if(s.InFlight)
                {
                    Require(s.Game.Map.IsClear(s.Game.P.Pos,2.9f),"press collision");
                    Stage.Draw(s,draw);Interface.Draw(s,draw);
                }
            }
            Require(s.Profile.Chapters==3,"exit foundry");
        }
        Console.WriteLine("PASS Furnace: four machines, cooling and 12 crossings");
    }
}

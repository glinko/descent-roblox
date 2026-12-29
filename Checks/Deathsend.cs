using System;
using System.IO;
using System.Numerics;
using System.Linq;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void VerifyDeathsend()
    {
        CheckRatesAndMenus();
        CheckPortalResume();
        CheckAbandonment();
        CheckFullRoute();
        foreach(var g in Stage.BayGeometry())
            Require(g.Indices.Count>0 && g.Vertices.Count<65536,"hangar batch");
        foreach(var kind in new[]{ Region.Circuit, Region.Hollow, Region.Nexus })
        for(int seed=0;seed<8;seed++)
        {
            var map=new Level(kind,seed);
            Require(map.Cells.SetEquals(new Level(kind,seed).Cells),"reproducibility");
            map.Route(Level.Origin);
            Require(map.Reachable==map.Cells.Count,$"{kind} seed {seed} accessibility {map.Reachable} of {map.Cells.Count}");
            foreach(var g in Geometry.Build(map)) Require(g.Indices.Count>0 && g.Vertices.Count<65536,"mesh capacity");
            if(kind==Region.Nexus)
            {
                Require(!map.Visible(Level.Freight,Level.Receiver),"closed shortcut");
                Require(map.OpenDrive() && !map.OpenDrive() && map.Visible(Level.Freight,Level.Receiver),"open shortcut");
                map.Route(Level.Origin);Require(map.Reachable==map.Cells.Count,"new link");
            }
        }
        Require(Sortie.Crosses(-Z,Z,Vector3.Zero,Z,7) && !Sortie.Crosses(Z,-Z,Vector3.Zero,Z,7) &&
                !Sortie.Crosses(X*8-Z,X*8+Z,Vector3.Zero,Z,7),"direction and missed gate");
        var locked=new Continuity(null,602137);
        Require(!locked.Begin(0) && !locked.Collect(0),"no access");
        var late=new Sortie(Hull.All[0],Activity.Racing,locked);
        for(int i=0;i<120*96;i++)late.Step(default);
        Fly(late);
        Require(!locked.Unlocked && late.State==Phase.Lost && locked.BestRace>95*120,"race timeout");
        foreach(var h in Hull.All)
        {
            int seed=216011+Array.IndexOf(Hull.All,h);
            var runner=new Continuity(null,seed);
            var race=new Sortie(h,Activity.Racing,runner);
            Fly(race);
            Require(race.State==Phase.Won && race.Gate==10 && runner.Qualification==Continuity.Race,"race unlock");
            var fighter=new Continuity(null,seed);
            var duel=new Sortie(h,Activity.Deathmatch,fighter);
            Fly(duel);
            Require(duel.State==Phase.Won && fighter.Qualification==Continuity.Combat,"combat unlock");
            for(int mission=0;mission<4;mission++)
            {
                Require(fighter.Begin(Array.IndexOf(Hull.All,h)),"install");
                var s=new Sortie(h,Activity.Campaign,fighter);
                Fly(s);
                Require(s.State==Phase.Won && fighter.Completed==mission+1 && !fighter.Active,"story");
                Require(!fighter.Deliver(s.Ticket) && !fighter.Berth(s.Ticket,80),"reject stale actions");
            }
            Require(fighter.Generation==1 && fighter.Child!=0 && fighter.Gateway && fighter.Drive && fighter.Bugs==122+(h.Hold-1)*10,"genesis economy");
            Console.WriteLine($"DEATHSEND {h.Key} race {race.Time:F1}s • duel {duel.Time:F1}s • Genesis {fighter.Generation} • {fighter.Bugs} bugs");
        }
        var file=Path.Combine(Path.GetTempPath(),"ds-check-"+Guid.NewGuid().ToString("N"),"nexus.ds");
        var a=new Continuity(file,156097);
        Require(a.Qualify(Activity.Deathmatch,34) && a.Begin(0) && a.Collect(1) && !a.Collect(1),"take one");
        var b=new Continuity(file);
        Require(b.Identity==a.Identity && b.Active && b.Cargo==1 && !b.Drive && b.Bugs==0,"resume cargo");
        Require(b.Deliver(1) && !b.Deliver(1),"deliver once");
        var c=new Continuity(file);
        Require(c.Drive && c.Returning==24 && c.Bugs==24 && !c.Deliver(1),"resume paid");
        var resume=new Sortie(Hull.All[0],Activity.Campaign,c);
        Fly(resume);
        Require(resume.State==Phase.Won && c.Completed==1,"return");
        Require(c.Tune(0) && c.Bugs==6 && !c.Tune(0),"buy once");
        Require(c.Begin(0) && c.Collect(2) && c.PatchHull(2,68) && c.Integrity(0)==88 && c.Bugs==2,"repair");
        var loss=new Sortie(Hull.All[0],Activity.Campaign,c);
        loss.P.Armor=0;loss.Step(default);
        var recovered=new Continuity(file);
        Require(recovered.Losses==1 && recovered.Identity==156097 && !recovered.Active && recovered.Cargo==0 &&
            recovered.Integrity(0)==0 && !recovered.Begin(0) && recovered.Begin(1) && recovered.Drive,"loss and spare");
        Require(!new Level(Region.Nexus,a.Seed).Open,"isolation");
        File.WriteAllText(file,"truncated");
        var fallback=new Continuity(file);
        Require(fallback.Identity==156097 && fallback.Losses==1 && !fallback.Fault,"backup");
        File.WriteAllText(file+".bak","also truncated");
        var bad=new Continuity(file);
        Require(bad.Fault && !bad.Qualify(Activity.Deathmatch,1) && File.ReadAllText(file)=="truncated","avoid overwriting corrupt data");
        foreach(var suffix in new[]{"",".bak"}) File.Delete(file+suffix);
        Directory.Delete(Path.GetDirectoryName(file));
        Console.WriteLine("PASS • graph, gate, replay, cargo, recovery, isolation and corrupt-save cases");
    }
    static void CheckAbandonment()
    {
        var dir=Path.Combine(Path.GetTempPath(),"ds-dock-"+Guid.NewGuid().ToString("N"));
        string settings=Path.Combine(dir,"pilot.ini");
        var session=new Session(settings);
        var pilot=session.Profile;
        var id=pilot.Identity;
        Require(pilot.Qualify(Activity.Deathmatch,100) && pilot.Begin(0) && pilot.Collect(1)
            &&pilot.Deliver(1) &&pilot.Berth(1,90) &&pilot.Tune(0),"dock setup");
        session.Choose(Activity.Campaign);
        void Input(Frame frame)=>session.Update(frame,1280,720);
        void Click(int x,int y)=>Input(new Frame{Cursor=new Vector2(x,y),Click=true,Held=true});
        Input(new Frame{Action=true});Require(session.InFlight && pilot.Collect(2),"mission with cargo");
        Input(new Frame{Back=true});Input(new Frame{Tab=true});
        session=new Session(settings);
        Require(session.Profile.Active && session.Profile.Identity==id && session.Profile.Cargo==1,"defer voyage");
        Input(new Frame{Action=true});
        Input(new Frame{Back=true});
        foreach(var cancel in new[]{new Frame{Back=true},new Frame{Action=true},new Frame{FocusLost=true}})
        {
            Click(614,381);Require(session.Mode==ScreenMode.ConfirmLoss,"destructive prompt");
            Input(cancel);
            Require(session.Mode==ScreenMode.Pause && session.Profile.Cargo==1 &&session.Profile.HasBoost(0),"loss cancellation");
        }
        Click(614,381); Click(773,453);
        Require(session.Bay && session.Index!=0,"deliberate evacuation");
        session=new Session(settings);
        pilot=session.Profile;
        Require(pilot.Identity==id && pilot.Losses==1 && pilot.Cargo==0 && !pilot.Active &&
            !pilot.HasBoost(0) && pilot.Integrity(0)==0 && pilot.Drive && pilot.Bugs==6 && !pilot.Recover(2),"one evacuation");
        foreach(var name in new[]{"pilot.ini","nexus.ds","nexus.ds.bak"})File.Delete(Path.Combine(dir,name));
        Directory.Delete(dir);
        Console.WriteLine("PASS • deferred voyage, safe Enter/Esc/focus loss and deliberate abandonment after restart");
    }
    sealed class DrawCheck : IStage,IOverlay
    {
        public int Meshes,Labels;
        public void Mesh(string key,Vector3 p, Quaternion q, Vector3 scale,uint tint)
        {
            if(!float.IsFinite(p.LengthSquared()+q.LengthSquared()+scale.LengthSquared()) ||
                MathF.Abs(q.LengthSquared()-1)>.002f)throw new Exception("Transform "+key);
            Meshes++;
        }
        public void Rect(float x,float y,float w,float h,uint color,float alpha)
        {
            if(!float.IsFinite(x+y+w+h+alpha) || w<0 || h<0)throw new Exception("Layout");
        }
        public void Text(string text,float x,float y,float size,uint color,float anchor,bool bold)
        {
            if(!float.IsFinite(x+y+size+anchor))throw new Exception("Label "+text);
            Labels++;
        }
        public void Line(float x,float y,float a,float b,float size,uint color)
        {
            if(!float.IsFinite(x+y+a+b+size))throw new Exception("Line");
        }
    }
    static void CheckFullRoute()
    {
        foreach(var size in new[]{(1280,720),(960,720),(1920,1080)})
        {
            var session=new Session(null,416013);
            var cameras=new System.Collections.Generic.HashSet<string>();
            var path=new Verification(session,name=>cameras.Add(name),null);
            var draw=new DrawCheck();
            int frames=0;
            while(!path.Done)
            {
                path.Tick(size.Item1,size.Item2);
                draw.Meshes=draw.Labels=0;
                Stage.Draw(session,draw);
                Interface.Draw(session,draw);
                Require(draw.Meshes>0 && draw.Labels>0 && float.IsFinite(session.Forward.Length()),"draw commands");
                frames++;
            }
            foreach(string name in new[]{"pause","cockpit","external","archive","complete","flight-5-Hollow-2","result-5","bay-5"})
                Require(cameras.Contains(name),"view state "+name);
            Console.WriteLine($"PASS • {size.Item1}x{size.Item2} input route through Genesis, {frames} frame updates, {cameras.Count} view states");
        }
    }
    static void CheckRatesAndMenus()
    {
        Vector3? pos=null,forward=null;
        foreach(int fps in new[]{30,60,120})
        {
            var session=new Session(null);
            int width=fps==30?960:fps==60?1280:1920,height=fps==120?1080:720;
            void Send(Frame f)=>session.Update(f,width,height);
            Send(new Frame{Log=true});Require(session.Mode==ScreenMode.Archive && session.Bay,"archive");
            Send(new Frame{Log=true});Require(session.Mode==ScreenMode.Bay,"archive close");
            void Click(int x,int y)=>Send(new Frame{Click=true,Cursor=new Vector2(x,y)*session.Scale});
            var mid=(int)(session.Width/2);
            Click(mid+160,126); Require(session.Choice==Activity.Campaign,"campaign menu");
            Click(mid,(int)session.Height-65);Require(!session.InFlight && session.Choice==Activity.Racing,"qualification menu");
            Click(mid-250,123);Require(session.Choice==Activity.Deathmatch,"duel menu");
            Click(80,(int)session.Height-65);Require(session.Free,"free menu");
            Send(new Frame{Action=true});
            for(int i=0;i<fps*2;i++)
                Send(new Frame{Dt=1f/fps,Delta=new Vector2(7f/fps,-5f/fps),Controls=new Command{Move=Z*.4f,Fire=true}});
            var p=session.Game.P;
            Require(session.Game.Ticks==240 && p.Gun.HeatTicks==240,"fixed ticks at "+fps);
            if(pos.HasValue)Require(Distance(pos.Value,p.Pos)<.015f && Distance(forward.Value,p.Forward)<.001f,"input rate invariance");
            pos=p.Pos;forward=p.Forward;
            Send(new Frame{Camera=true}); Require(session.Cockpit,"camera");
            Send(new Frame{FocusLost=true});Require(session.Mode==ScreenMode.Pause,"focus pause");
            Send(new Frame{Help=true});Require(session.Mode==ScreenMode.Help,"help");
            Send(new Frame{Back=true});Require(session.Mode==ScreenMode.Pause,"help stack");
            Send(new Frame{Tab=true});Require(session.Bay,"dock after pause");
        }
        Console.WriteLine("PASS • inputs at 30, 60 and 120 FPS, scaled hangar controls, focus, archive and help");
    }
    static void CheckPortalResume()
    {
        var dir=Path.Combine(Path.GetTempPath(),"ds-portal-"+Guid.NewGuid().ToString("N"));
        string file=Path.Combine(dir,"nexus.ds");
        var a=new Continuity(file,416013);
        Require(a.Qualify(Activity.Racing,8000),"qualify on track");
        for(int i=1;i<=2;i++)
        {
            Require(a.Begin(0) && a.Collect(i) && a.Deliver(i) && a.Berth(i,80),"prior contract");
        }
        Require(a.Begin(5) && a.Cross(3) && !a.Cross(3),"depart once");
        var b=new Continuity(file);
        Require(b.Away && b.Collect(3) && b.Cargo==4 && !b.Deliver(3),"must return");
        var c=new Continuity(file);
        var s=new Sortie(Hull.All[c.Busy],Activity.Campaign,c);
        Require(s.Map.World==Region.Hollow && s.Thrust<.7f && s.Map.IsClear(s.P.Pos,3),"Hollow resume");
        Fly(s);
        var d=new Continuity(file);
        Require(d.Generation==1 && d.Child!=0 && d.Bugs==119 && d.Completed==3 && !d.Away && !d.Active,"portal save round trip");
        Require(d.Begin(0) && d.Cross(4) && d.Collect(4) && d.Recover(4) && !d.Active && !d.Away && d.Generation==1,"lost cargo");
        Require(d.Service(0) && d.Integrity(0)==100 && d.Bugs==93,"restore");
        for(int i=0;i<6;i++)Require(d.Begin(i) && d.Recover(5+i),"spare "+i);
        Require(d.Integrity(0)>0 && d.Begin(0),"always a starter");
        foreach(var suffix in new[]{"",".bak"}) File.Delete(file+suffix);
        Directory.Delete(dir);
        Console.WriteLine("PASS • portal resume with 4 cargo, Genesis, lost cargo, recovery and last ship");
    }
    static void Fly(Sortie s)
    {
        int stop=s.Ticks+120*135;
        while(!s.Ended && s.Ticks<stop)
        {
            var p=s.P;var dest=s.Hint;
            if(s.Kind==Activity.Racing && Distance(p.Pos,s.Goal)<12)dest=s.Goal+s.Map.Directions[s.Gate]*4;
            var direction=Unit(dest-p.Pos);
            Target target=null;
            foreach(var t in s.Targets)
            {
                if(t.Alive && Distance(t.Pos,p.Pos)<53 && s.Map.Visible(p.Pos,t.Pos) &&
                   (target==null || Distance(t.Pos,p.Pos)<Distance(target.Pos,p.Pos)))target=t;
            }
            var aim=target==null?direction:Unit(target.Pos-p.Pos);
            var local=Quaternion.Inverse(p.Rotation).Apply(aim);
            var look=new Vector2(MathF.Atan2(local.X,local.Z),MathF.Asin(Math.Clamp(local.Y,-1,1)));
            s.Step(new Command{Move=Quaternion.Inverse(p.Rotation).Apply(Limit((dest-p.Pos)/13,1)),Look=look*.056f,
                Fire=target!=null && local.Z>.993f,Brake=target!=null});
            Require(s.Map.IsClear(s.P.Pos,2.98f),"surface");
        }
        Require(s.Ended,$"stuck: {s.Kind} {s.Job} {s.Instruction} {s.P.Pos} goal {s.Goal} hint {s.Hint} HP {s.P.Armor}");
    }
}

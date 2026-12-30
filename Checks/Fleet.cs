using System;
using System.Collections.Generic;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    sealed class FleetCheck:IStage
    {
        public readonly Dictionary<string,(Vector3 p,Quaternion q,TailPose pose)> Items=new();
        public void Mesh(string key,Vector3 p,Quaternion q,Vector3 size,uint tint,TailPose tail=default)
            =>Items[key]=(p,q,tail);
    }
    static void CheckFleet()
    {
        var ship=Hull.All[0];
        var snake=Hull.All[3];
        var parts=Stage.Fittings();
        int triangles=0;
        foreach(var entry in parts)
        {
            var g=entry.Value;
            Require(g.Vertices.Count>0 && g.Vertices.Count<65536 && g.Indices.Count%3==0,"fittings batch "+entry.Key);
            Require(g.Normals.TrueForAll(n=>float.IsFinite(n.X+n.Y+n.Z) && n.LengthSquared()>.98f),"bad fitting normal "+entry.Key);
            Require(g.Indices.TrueForAll(i=>i<g.Vertices.Count),"bad fitting indices");
            triangles+=g.Indices.Count/3;
        }
        Require(triangles<12000,"too many fitting triangles");
        foreach(var hull in Hull.All)
        {
            var g=Geometry.Read("Unity/Assets/StreamingAssets/Deathsend",hull.Key)[0];
            var original=g.UV.ToArray();
            g.RefineNormals(hull.Key=="Striker" || hull.Key=="Obsidian_Warden");
            Require(g.Normals.TrueForAll(n=>float.IsFinite(n.X+n.Y+n.Z) && n.LengthSquared()>.96f),
                "invalid normal on "+hull.Key);
            Require(g.UV.Count==original.Length && System.Linq.Enumerable.SequenceEqual(original,g.UV),
                "UV layout changed");
        }
        var start=new FleetCheck();var later=new FleetCheck();
        var bank=Rot(X,62)*Rot(Z,-43);
        var pos=new Vector3(71,34,-28);
        Stage.Airframe(start,ship,pos,bank,1.2f,0,0);
        Stage.Airframe(later,ship,pos,bank,1.2f,.8f,1);
        var dish=start.Items["array"];var spin=later.Items["array"];
        Require(Distance(dish.p,pos+bank.Apply(Stage.RadarMount*1.2f))<.0001f && spin.p==dish.p,"dish moved off its bearing");
        Require(spin.q==later.Items["receiver"].q && Distance(dish.q.Apply(Z),spin.q.Apply(Z))>1 &&
                start.Items["armour"].q==later.Items["armour"].q,"radar turns independently of armour");
        Require(!start.Items.ContainsKey("caudal") && !start.Items.ContainsKey("Striker"),"unexpected overlay");
        var tip=new Vector3(0,-.034f,2.75f);
        float lo=0,hi=0,rest=0;
        for(int i=0;i<120;i++)
        {
            var beat=new TailPose(i/120f,1);
            var idle=new TailPose(i/120f,0);
            float y=beat.Bend(tip).Y;
            lo=Math.Min(lo,y);hi=Math.Max(hi,y);rest=Math.Max(rest,Math.Abs(idle.Bend(tip).Y-tip.Y));
            Require(beat.Bend(Z*-1.8f)==Z*-1.8f && beat.Bend(tip).X==0,"nose or lateral tail drift");
            var last=beat.Bend(Z*TailPose.Root-Y*.034f);
            float arc=0;
            for(int k=1;k<=48;k++)
            {
                var next=beat.Bend(new Vector3(0,-.034f,TailPose.Root+(tip.Z-TailPose.Root)*k/48));
                arc+=Distance(last,next);last=next;
            }
            Require(Math.Abs(arc-(tip.Z-TailPose.Root))<.055f,"tail stretch");
        }
        Require(lo<-.54f && hi>.54f && rest<.14f,"vertical beat amplitude");
        Stage.Airframe(start,snake,Vector3.Zero,bank,1,.24f,0);
        Stage.Airframe(later,snake,Vector3.Zero,bank,1,.24f,1);
        Require(start.Items[snake.Key].pose.D!=later.Items[snake.Key].pose.D &&
            later.Items["caudal"].pose.D==later.Items[snake.Key].pose.D &&
            later.Items["caudal"].q==later.Items[snake.Key].q,"independent ship and fin skinning");
        Console.WriteLine($"FLEET {parts.Count} batches, {triangles} detail triangles, tail tip Y {lo:F2}..{hi:F2} m, idle amplitude {rest:F2} m");

        foreach(var size in new[]{(1280,720),(960,720),(1920,1080)})
        {
            var s=new Session(null);
            void Press(Frame f)=>s.Update(f,size.Item1,size.Item2);
            void Click(float x,float y)=>Press(new Frame{Click=true,Cursor=new Vector2(x,y)*s.Scale});
            Press(default);
            Click(s.Width*.5f+210,s.Height-121);
            Require(s.Inspect && s.Bay && s.Game==null,"open inspection");
            Press(new Frame{Action=true,Right=true,Wheel=12});
            Require(s.Inspect && s.Zoom>1 && s.Index==1,"zoom and cycle");
            Press(new Frame{Reset=true});
            Require(s.Angle==-151 && s.Zoom==1 && s.Pitch==-23,"reset inspection");
            Click(s.Width-132,41);
            Require(!s.Inspect && s.Game==null && !s.Quit,"close without quitting");
        }
        Console.WriteLine("FLEET isolated movement, banked dish, skinning, zoom, reset and mouse return");
    }
}

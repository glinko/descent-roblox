using System;
using System.IO;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Geometry
    {
        public readonly List<Vector3> Vertices=new List<Vector3>(),Normals=new List<Vector3>();
        public readonly List<Vector2> UV=new List<Vector2>();
        public readonly List<uint> Tint=new List<uint>();
        public readonly List<ushort> Indices=new List<ushort>();
        public string Texture="";
        public bool Glow;
        public static List<Geometry> Read(string path,string key)
        {
            using var f=new BinaryReader(File.OpenRead(Path.Combine(path,key+".rfm")));
            if(f.ReadInt32()!=0x314d4652) throw new InvalidDataException(key);
            int count=f.ReadInt32();
            var list=new List<Geometry>();
            Vector3 Vec()=>new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
            for(int b=0;b<count;b++)
            {
                int n=f.ReadInt32(),m=f.ReadInt32();
                var g=new Geometry{Glow=f.ReadInt32()!=0,Texture=key+"_"+b};
                for(int i=0;i<n;i++) g.Add(Vec(),Vec(),new Vector2(f.ReadSingle(),f.ReadSingle()),0xffffff);
                for(int i=0;i<m;i++) g.Indices.Add(f.ReadUInt16());
                list.Add(g);
            }
            return list;
        }
        void Add(Vector3 v,Vector3 n,Vector2 uv,uint c)
        {
            if(Vertices.Count>=65535) throw new InvalidDataException("Split the mesh batch");
            Vertices.Add(v); Normals.Add(n); UV.Add(uv); Tint.Add(c);
        }
        void Index(int index)=>Indices.Add((ushort)index);
        // Winding is clockwise as seen on screen from outside in Unity.
        public void Tri(Vector3 a,Vector3 b,Vector3 c,uint tint)
        {
            var normal=Unit(Vector3.Cross(b-a,c-a));
            int i=Vertices.Count;
            Add(a,normal,Vector2.Zero,tint);Add(b,normal,Vector2.UnitX,tint);Add(c,normal,Vector2.One,tint);
            Index(i);Index(i+1);Index(i+2);
        }
        public void Panel(Vector3 p,Vector3 u,Vector3 v,uint tint)
        {
            var normal=Unit(Vector3.Cross(u,v));
            int i=Vertices.Count;
            Add(p-u-v,normal,Vector2.Zero,tint);Add(p+u-v,normal,Vector2.UnitX,tint);
            Add(p+u+v,normal,Vector2.One,tint);Add(p-u+v,normal,Vector2.UnitY,tint);
            Index(i);Index(i+1);Index(i+2);Index(i);Index(i+2);Index(i+3);
        }
        public void Rod(Vector3 a,Vector3 b,float r,uint color,int sides=6,float end=-1)
        {
            var n=Unit(b-a);
            Vector3 u=Unit(Vector3.Cross(n,Abs(n.Y)>.9f ? X : Y)),v=Vector3.Cross(n,u);
            if(end<0) end=r;
            Vector3 last=u;
            for(int i=1;i<=sides;i++)
            {
                float t=i*2*PI/sides;
                var next=u*Cos(t)+v*Sin(t);
                Tri(a+last*r,a+next*r,b+next*end,color);
                if(end>0) Tri(a+last*r,b+next*end,b+last*end,color);
                last=next;
            }
        }
        public void Ring(Vector3 center,Vector3 normal,float radius,float width,uint tint,int sides=16)
        {
            var a=Unit(Vector3.Cross(normal,Abs(normal.Y)>.9f?X:Y));
            var b=Vector3.Cross(normal,a);
            var last=center+a*radius;
            for(int i=1;i<=sides;i++)
            {
                float angle=2*PI*i/sides;
                var p=center+radius*(a*Cos(angle)+b*Sin(angle));
                Rod(last,p,width,tint,4);last=p;
            }
        }
        public static List<Geometry> Build(Level l)
        {
            if(l.World==Region.OriginMind)return SpaceShell(l);
            if(l.World==Region.Silence)return QuietShell(l);
            if(l.World==Region.Iris)return IrisShell(l);
            var wall=new Geometry{Texture="steel-panels-dark"};
            var light=new Geometry{Texture="steel-panels-light"};
            var metal=new Geometry();
            var lit=new Geometry{Glow=true};
            var rock=new Geometry{Texture="basalt"};
            var list=new List<Geometry>{wall,light,metal,lit,rock};
            var rand=new Random(122);
            float Rand()=>(float)rand.NextDouble();
            foreach(var cell in l.Cells)
            {
                if(metal.Vertices.Count>51500) { metal=new Geometry(); list.Add(metal); }
                if(lit.Vertices.Count>55000) {lit=new Geometry{Glow=true}; list.Add(lit);}
                if(rock.Vertices.Count>54500) {rock=new Geometry{Texture="basalt"}; list.Add(rock);}
                foreach(var face in Cell.Axes)
                {
                    if(l.Cells.Contains(cell+face)) continue;
                    bool glass=l.World==Region.Fracture && (cell.A==2 && face.A==1 || cell.A==4 && face.A== -1) && cell.C>=0 && cell.C<=2 && Abs(cell.B)<=1;
                    if(glass)
                    {
                        var edge=cell.Center+X*(face.A*9.8f);
                        lit.Panel(edge+Y*9.9f,Z*10,Y*.11f,0x77aaff);
                        lit.Panel(edge+Z*9.9f,Z*.11f,Y*10,0x77aaff);
                        continue;
                    }
                    Vector3 n=-face.Center/Level.Size, u=Abs(n.Y)>.8f?X:Unit(Vector3.Cross(Y,n)), v=Vector3.Cross(n,u);
                    var p=cell.Center-n*Level.Half;
                    if(l.Stone(cell))
                    {
                        Vector3 Corner(int a,int b)=>p+10*(u*a+v*b);
                        Vector3 ridge=p+n*(.2f+Rand()*.85f)+u*(Rand()*9-4)+v*(Rand()*9-4);
                        var q=new[]{Corner(-1,-1),Corner(1,-1),Corner(1,1),Corner(-1,1)};
                        var tones=cell.B<=-3?Oxide:cell.B>=2?Slate:Basalt;
                        Fillet(l,cell,face,p,n,rock,tones[0]);
                        for(int j=0;j<4;j++)
                        {
                            var a=q[j];var b=q[(j+1)%4];
                            Vector3 mid=Vector3.Lerp(ridge,(a+b)*.5f,.51f)-n*(Rand()*.7f);
                            rock.Tri(a,b,mid,tones[rand.Next(tones.Length)]);rock.Tri(b,ridge,mid,tones[rand.Next(tones.Length)]);rock.Tri(ridge,a,mid,tones[rand.Next(tones.Length)]);
                        }
                        if(Rand()<.24f)Outcrop(metal,lit,p,u,v,n,rand,cell.B<=-3);
                        continue;
                    }
                    bool ceiling=n.Y<-.8f, floor=n.Y>.8f;
                    bool ruin=l.World==Region.Reflection && l.Seed==1;
                    uint tone=l.World==Region.Reflection?(ruin?0xff5c1fu:0x57d4ffu):l.World==Region.Circuit?0xffc163u:cell.B< -1?0xff9054u:cell.B>1?0x9a72ffu:cell.A< -2?0xffb945u:0x49e0ffu;
                    var panel=ceiling || floor || (cell.A+cell.C)%3!=0 ? wall : light;
                    panel.Panel(p,u*10,v*10,ruin?0x99584au:panel==light?0x8499b0u:0xb8cbe1u);
                    // Offset ribs and service lamps. Small details share static batches.
                    var led=p+n*.16f;
                    if(ruin)
                    {
                        for(int a=0;a<3;a++)
                        {
                            var q=led+n*.51f+u*(Rand()*12-6)+v*(Rand()*14-7);
                            metal.Tri(q,q+v*(Rand()*4+1),q+u*(Rand()*4+1)+n*1.8f,0x482e30);
                            lit.Rod(q+n*.15f,q+u*2.3f+n*.66f,.12f,0xed5212,4);
                        }
                    }
                    metal.Panel(led-u*9.55f,u*.45f,v*10,0x24303f);
                    metal.Panel(led+v*9.55f,u*10,v*.45f,0x182638);
                    metal.Panel(led+v*7.62f,u*10,v*.62f,0x142130);
                    lit.Panel(led+v*7.62f+n*.03f,u*3.35f,v*.18f,tone);
                    lit.Panel(led+v*7.62f+n*.03f+u*4,u*.28f,v*.18f,0xffffec);
                    if(ceiling || floor)
                    {
                        for(int s=-1;s<=1;s+=2)
                        {
                            metal.Panel(led+u*s*6.6f, u*.73f,v*9,0x202e3c);
                            lit.Panel(led+u*s*6.6f+n*.05f,u*.12f,v*5.8f,ceiling?0xd7ecffu:tone);
                        }
                    }
                    else
                    {
                        Machinery(metal,lit,p,n,u,v,rand.Next(22),tone);
                        metal.Panel(p+n*.12f-v*5.95f,u*10,v*.34f,0x283647);
                        for(int j=0;j<4;j++)
                            lit.Panel(led-v*5.95f+u*(6-j*.82f),u*.17f,v*.22f,tone);
                    }
                }
            }
            Landmarks(l,list);
            Utilities(l,list);
            if(l.World==Region.Furnace)FoundryShell(l,list);
            if(l.World==Region.Service)ServiceWorks(list);
            if(l.World==Region.Fault)FaultWorks(l,list);
            if(l.World==Region.Seam)Resonators(list);
            if(metal.Vertices.Count>53500 && (l.World==Region.Nexus || l.World==Region.Sector))
            { metal=new Geometry();list.Add(metal); }
            // Colored airlocks frame the different exits, visible from either side.
            if(l.World!=Region.Sector)
            {
                if(l.World==Region.Nexus)
                {
                    for(int i=-2;i<=3;i++)
                    {
                        var a=Level.Door+Z*(i*16);
                        if(!l.Open && Distance(a,Level.Door)<12)continue;
                        metal.Ring(a,Z,9.9f,.47f,0x3e526c,8);
                        lit.Ring(a-Z*.35f,Z,9.72f,.18f,l.Open?0x42ffd3u:0xff8e3du,8);
                    }
                    if(!l.Open)
                    {
                        foreach(int side in new[]{-1,1})
                        {
                            var g=Level.Door+Z*(side*10.5f);
                            for(int i=-1;i<=1;i++)lit.Rod(g+Y*i*2.5f-X*8,g+Y*i*2.5f+X*8,.18f,0xff5b32);
                            lit.Rod(g-X*6-Y*7,g+X*6+Y*7,.26f,0xffaf50);
                            lit.Rod(g-X*6+Y*7,g+X*6-Y*7,.26f,0xffaf50);
                        }
                    }
                }
                list.RemoveAll(batch=>batch.Indices.Count==0);
                return list;
            }
            foreach(var port in new[] {
                (Level.Hub-X*31,X,0xffb747u),(Level.Hub+X*31,X,0xb882ffu),
                (Level.Hub+Z*31,Z,0xff8646u),(Level.Hub+Y*31,Y,0xa490ffu),
                (Level.Core-Z*49,Z,0xff7735u),(Level.Cave-X*31,X,0x86fff5u),
                (Level.RelayB-Y*31,Y,0xffbf48u),(Level.Dock-Y*31,Y,0x62ffb3u) })
            {
                var shell=new Geometry();
                shell.Ring(port.Item1,port.Item2,10,.62f,0x425469,8);
                shell.Ring(port.Item1+port.Item2*2,port.Item2,10,.45f,0x314457,8);
                list.Add(shell);
                lit.Ring(port.Item1+port.Item2,port.Item2,9.91f,.23f,port.Item3,8);
            }
            lit.Ring(Level.Exit,Z,8.4f,.26f,0x4cffe2,24);
            metal.Ring(Level.Exit,Z,9.3f,.48f,0x50869a,24);
            for(int i=0;i<3;i++)
            {
                var p=Level.Dock+Z*(31+i*20);
                metal.Ring(p,Z,10,.56f,0x314659,8);
                lit.Ring(p+Z*.54f,Z,9.85f,.10f,0x4dd2ff,8);
            }
            metal.Rod(Level.Core,Level.Core+Z*12,6,0x405363,12);
            lit.Ring(Level.Core+Z*7,Z,9,.25f,0xff9c4c,24);
            return list;
        }
    }
}

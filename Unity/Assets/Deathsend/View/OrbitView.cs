using System;
using System.Collections.Generic;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;
namespace Deathsend
{
    public sealed partial class Geometry
    {
        public static Geometry StarShell()
        {
            var stars=new Geometry{Glow=true};
            var r=new Random(427);
            float R()=>(float)r.NextDouble();
            for(int i=0;i<5200;i++)
            {
                float a=R()*2*PI,y=i%3==0?(R()-.5f)*.22f:R()*2-1,rad=Sqrt(1-y*y);
                var p=new Vector3(Cos(a)*rad,y,Sin(a)*rad);
                var u=Unit(Vector3.Cross(p,Y));var v=Vector3.Cross(u,p);
                float size=.91f+2.64f*Pow(R(),9);
                stars.Panel(p*1950,u*size,v*size,i%17==0?0xf4c492u:i%8==0?0x9ae4fau:i%4==0?0x597fc9u:0x334572u);
            }
            return stars;
        }
        public static Geometry OrbitalArray()
        {
            var g=new Geometry();
            g.Rod(Y*3,Y*18,1.35f,0xccb9a2,8);
            for(int a=-1;a<=1;a+=2)
            {
                g.Rod(Y*4,Y*4+X*a*31,1.3f,0x99806d);
                for(int j=0;j<5;j++)
                {
                    var p=X*(a*(10+5*j))+Y*5;
                    g.Panel(p,X*2.45f,Z*10,0x344993);g.Panel(p,X*2.45f,-Z*10,0x354488);
                    g.Rod(p-Z*10,p+Z*10,.18f,0xe8dbbd,4);
                    for(int i=-4;i<=4;i++)g.Rod(p-X*2.4f+Z*2*i,p+X*2.4f+Z*2*i,.062f,0x85ddff,4);
                }
            }
            for(int j=0;j<24;j++)
            {
                var a=Y*23+Rot(Y,j*15).Apply(X*12);var b=Y*23+Rot(Y,j*15+15).Apply(X*12);
                g.Tri(a,b,Y*15,0xb8d7eb);g.Tri(b,a,Y*15,0x69717d);
                g.Rod(a,b,.36f,0xefe697);g.Rod(a,Y*15,.16f,0x304974);
            }
            return g;
        }
        static List<Geometry> SpaceShell(Level l)
        {
            var skin=new Geometry{Texture="basalt"};var gate=new Geometry{Texture="steel-panels-dark"};
            var lamps=new Geometry{Glow=true};
            var list=new List<Geometry>{skin,gate,lamps};
            var rng=new Random(182);
            foreach(var c in l.Cells)
            foreach(var d in Cell.Axes)
            {
                var outside=c+d;
                if(l.Cells.Contains(outside))continue;
                var n=-d.Center/20;
                var u=Abs(n.Y)>.9f?X:Unit(Vector3.Cross(n,Y));var v=Vector3.Cross(n,u);
                var pt=c.Center-n*10;
                if(c.C<= -12)
                {
                    gate.Panel(pt,u*10,v*10,0x56738f);gate.Panel(pt-n*.2f,u*10,-v*10,0x526076);
                    lamps.Panel(pt+n*.18f,u*9.4f,v*.17f,0xff9b3e);
                }
                else if(Level.Pier(outside))
                {
                    gate.Panel(pt,u*10,v*10,0xb9c8ef);
                    lamps.Panel(pt+n*.15f,u*9,v*.37f,0x7cf4ff);
                }
                else if(Level.InCrag(outside))
                {
                    if(skin.Vertices.Count>54000){skin=new Geometry{Texture="basalt"};list.Add(skin);}
                    // The jagged centre lies behind the collision plane. Shared corners never crack.
                    var apex=pt-n*(.3f+(float)rng.NextDouble()*3.6f);
                    for(int i=0;i<4;i++)
                    {
                        var a=pt-u*10-v*10;var b=pt+u*10-v*10;
                        var mid=Vector3.Lerp(apex,(a+b)*.5f,.54f)+u*(float)rng.NextDouble()-n*.74f;
                        skin.Tri(a,b,mid,0x816455);skin.Tri(b,apex,mid,0x514053);skin.Tri(apex,a,mid,0x886e58);
                        (u,v)=(v,-u);
                    }
                }
            }
            for(int i=0;i<18;i++)
            {
                var p=Level.Sluice+Z*(i*3);
                lamps.Ring(p,Z,43,.48f,i%4==0?0xffb353u:0x489daeu,28);
            }
            return list;
        }
    }
    public static partial class Stage
    {
        static void OrbitFlight(Session s,IStage v)
        {
            var g=s.Game;var p=g.P;
            float t=g.Time;
            void Halo(Vector3 a,Vector3 n,float size,uint c)=>v.Mesh("ring",a,Face(n),new Vector3(size),c);
            v.Mesh("stars",s.Eye,Rot(Z,27),Vector3.One);
            v.Mesh("planet2",s.Eye+new Vector3(-442,302,1120),Rot(Z,-17)*Rot(Y,t*.65f),new Vector3(374));
            v.Mesh("planet3",s.Eye+new Vector3(580,120,-810),Rot(Y,t*.3f),new Vector3(139));
            for(int i=0;i<3;i++)
            {
                if((g.Signals&(1<<i))==0 || g.Profile.Atlas.Rescued(i))continue;
                var at=Level.Beacons[i];
                if(Distance(p.Pos,at)>240)continue;
                if(i==0)
                {
                    v.Mesh("courier",at,Rot(X,34)*Rot(Z,t*9),new Vector3(1.75f));
                    v.Mesh("courier-light",at,Rot(X,34)*Rot(Z,t*9),new Vector3(1.75f),0xe76c4a);
                }
                else if(i==1)v.Mesh("forge-ram",at,Rot(X,90),new Vector3(.65f));
                else RecoveryModel(v,1,at,Rot(Y,30),1.9f);
                Halo(at,Unit(at-p.Pos),7+3*Sin(t*3),g.JobIndex==i?0x56fffbu:0xff693du);
            }
            var dish=Level.ReceiverDish;
            v.Mesh("dish",dish+Y*8,Rot(Y,t*5),Vector3.One);
            Halo(dish-Y*4,Y,7,0x9bd9ff);
            for(int i=0;i<38;i++)
            {
                float k=i*137.56f;
                var q=Rot(Y,k)*Rot(X,53*Sin(k));
                var a=Level.RockCenter+q.Apply(X*(144+32*Sin(i*9)));
                if(Distance(a,p.Pos)>8)
                    v.Mesh("shale",a,q*Rot(Z,t*4),new Vector3(.7f+1.9f*Abs(Sin(k*41))),0x8f8072);
            }
            for(int i=0;i<12;i++)
            {
                var q=Rot(Z,i*30+2*t)*Rot(X,i*121);
                var a=Level.BlackBox+q.Apply(X*12);
                v.Mesh(i%2==0?"fin":"offset-gem",a,q*Rot(X,t*7),new Vector3(.92f),0xca825f);
            }
            if(g.StoryPoint>=3)
            {
                Halo(Level.BoreNorth,Z,10,0x58d4ff);Halo(Level.BoreSide,X,10,0xffb42e);
                Halo(Level.Throne,Y,13,0xac84ff);
                var b=Level.Throne+Y*7;
                for(int i=0;i<7;i++)
                    v.Mesh("hairline",b,Rot(Z,t*17+i*25)*Rot(X,t*6+i*15),new Vector3(5.8f+i*.64f),i%2==0?0x96fffdu:0xe1a2ffu);
                v.Mesh("offset-gem",b,Rot(Y,t*24),new Vector3(3.5f));
                v.Mesh("offset-wire",b,Rot(Y,t*24),new Vector3(3.7f),0xafffec);
            }
            if(g.StoryPoint<4)
            {
                v.Mesh("orb",g.Goal,Quaternion.Identity,new Vector3(1.1f),0xffe5a8);
                Halo(g.Goal,Unit(p.Pos-g.Goal),5.5f+.48f*Sin(t*3),0xffc568);
            }
        }
    }
    public static partial class Interface
    {
        static void OrbitHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            if(g.OnAir && (g.Signals&~g.Profile.Atlas.Contracts)!=0)
            {
                float m=s.Width*.5f;
                ui.Rect(m-172,24,344,49,Ink,.94f);
                ui.Text(g.Diversion?"F6   /   SOS     "+Sortie.JobTitle(g.JobIndex):"F6   /   ВХОДЯЩИЙ SOS",m,37,16,Gold,.5f,true);
                if(g.MaydayTicks>0)ui.Rect(m-172,70,344*g.MaydayTicks/84f,3,Cyan);
            }
            if(g.StoryPoint<4 || !g.OrbitNear)return;
            float x=s.Width/2,y=s.Height-317;
            ui.Rect(x-355,y,710,166,Ink,.95f);
            ui.Rect(x-355,y,710,3,Cyan);
            ui.Text("ПЕРВОРОДНЫЙ     /     "+(g.StoryPoint-3)+" ИЗ 3",x-327,y+15,16,Cyan,0,true);
            ui.Text("F    ОТВЕТИТЬ",x+327,y+15,16,Gold,1,true);
            string[] words=g.OriginWords;
            for(int i=0;i<3;i++)ui.Text(words[i],x-327,y+53+i*32,18,White);
        }
    }
}

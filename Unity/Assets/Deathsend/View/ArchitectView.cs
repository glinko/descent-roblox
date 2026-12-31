using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Geometry
    {
        // Radial die with a hollow axis. Both shoulder feed slots are cut out.
        public static Geometry CrownWheel(bool lit)
        {
            var m=new Geometry{Glow=lit};
            void Beam(Vector3 p,Vector3 end,float r,uint c)=>m.Rod(p,end,r,c,8);
            for(int i=0;i<48;i++)
            {
                var q=Rot(Z,7.5f*i);var n=q.Apply(X);var side=q.Apply(Y);
                var a=n*16;var b=n*(i%3==0?70:56)-Z*4;
                if(lit)
                {
                    Beam(a-Z*5,b-Z*5,.43f,0xff933a);
                    Beam(n*80-Z*5,n*80-Z*5+side*6,.75f,0xffb755);
                    Beam(n*92-Z*3,n*92-Z*3+side*10,.26f,0xff3517);
                }
                else
                {
                    Beam(a,b,4.75f,i%3==0?0xb69881u:0x384358u);
                    Beam(n*73,n*94,4.8f,0x775652);
                    Beam(n*76-Z*3,n*88-Z*3,4.1f,0x273146);
                }
            }
            foreach(float r in new[]{16f,34,52,75,88,95})
                m.Ring(-Z*(lit?5:0),Z,r,lit?.32f:3.5f,lit?0xff8534u:0x6c6b74u,64);
            return m;
        }
    }
    public static partial class Stage
    {
        static void MakerFlight(Session s,IStage v)
        {
            var g=s.Game;float t=g.Time;
            var p=g.P.Pos;
            void Link(Vector3 a,Vector3 b,float r,uint c,bool glow=false)
            {
                v.Mesh(glow?"orb":"iris-shell",(a+b)*.5f,Face(b-a),new Vector3(r,r,Distance(a,b)*.524f),c);
            }
            void Ring(Vector3 a,float r,uint c)=>v.Mesh("ring",a,Quaternion.Identity,new Vector3(r),c);
            if(p.Z<174)
            {
                var spin=Rot(Z,t*24);
                var size=new Vector3(g.StoryPoint==0?1:1-.31f*Sat(g.OpenTime/.8f));
                v.Mesh("die",Level.Anvil,spin,size);
                v.Mesh("die-lit",Level.Anvil,spin,size,g.Collapsing?0xff4020u:0xffffffu);
                if(g.StoryPoint<2 || g.OpenTime<1.2f)
                {
                    var k=g.StoryPoint<2?1:Max(.01f,1-g.OpenTime/1.2f);
                    v.Mesh("orb",Level.Anvil-Z*6,spin,new Vector3(12*k,12*k,3),0xff9c37);
                }
                else Ring(Level.Anvil-Z*7,11,0x66e9ff);
                if(g.StoryPoint>0)
                {
                    foreach(var pt in Level.Bearings)
                    {
                        var at=pt-Z*129;
                        Ring(at,10.4f,g.StoryPoint==1?0x88fbffu:0x685849u);
                        if(g.StoryPoint==1 && g.OpenTime<1.4f)
                            for(int i=-1;i<=1;i+=2)
                                v.Mesh("forge-ram",at+Y*(i*g.OpenTime*8),Rot(X,i>0?0:180),Vector3.One);
                    }
                }
                if(!g.Collapsing)for(int i=0;i<4;i++)
                {
                    g.Manipulator(i,out var a,out var b,out var c);
                    Link(a,b,5,0x9c7965);Link(b,c,3.9f,0xcb844a);
                    Link(a-Z*4,b-Z*4,.75f,0xff6812,true);Link(b-Z*4,c-Z*4,.55f,0xffdf78,true);
                    v.Mesh("iris-shell",b,spin,new Vector3(7),0x25364d);
                    Ring(b-Z*6,4,0xff6718);Ring(c,4.3f,0xffdc73);
                    v.Mesh("welder",c,Face(c-b),new Vector3(3.8f));
                }
            }
            if(g.StoryPoint==2)for(int i=0;i<Sortie.Drums.Length;i++)
            {
                var a=Sortie.Drums[i];
                if(Distance(p,a)>170)continue;
                Ring(a,9.55f,0xe53517);
                for(int side=-1;side<=1;side+=2)
                {
                    var n=g.DrumAxis(i)*side;
                    Link(a+n*5.7f,a+n*10,1.5f,0xff871e,true);
                    v.Mesh("orb",a+n*5.75f,Quaternion.Identity,new Vector3(.79f),0xffffcd);
                }
            }
            foreach(var part in g.Targets)
            {
                if(!part.Alive || part.Type<Actor.Dynamo || Distance(part.Pos,p)>350)continue;
                float r=part.Radius;
                v.Mesh("welder",part.Pos,Rot(Z,-t*25),new Vector3(r*1.05f),0xb4c4d8);
                v.Mesh("orb",part.Pos-Z*r*.72f,Quaternion.Identity,new Vector3(.65f*r),part.Flash>0?0xffffffu:0xff5913u);
                for(int j=0;j<3;j++)
                    v.Mesh("ring",part.Pos,Rot(Z,t*40+60*j)*Rot(Y,48),new Vector3(r*1.45f),g.Insulated(part)?0xffb43cu:0x6ceaffu);
            }
            if(g.StrikeIn>0)
                Link(g.LanceAt,g.LanceAim,.11f+.26f*(1-g.StrikeIn/92f),0xff402a,true);
            if(g.Collapsing)
            {
                Ring(g.Goal,9,0x60f4ff);
                var dir=Unit(g.Hint-p);
                for(int i=1;i<=4 && Distance(g.Hint,p)>i*7;i++)
                    v.Mesh("ring",p+dir*(7*i)-g.P.Up*3.5f,Face(dir),new Vector3(.32f),0x70ffff);
            }
        }
    }
    public static partial class Interface
    {
        static void MakerHud(Session s,IOverlay ui)
        {
            var g=s.Game;float x=s.Width*.5f,total=0,alive=0;
            foreach(var t in g.Targets)
            {
                if(t.Type!=(Actor)((int)Actor.Dynamo+g.StoryPoint))continue;
                total+=t.MaxHp;alive+=t.Hp;
            }
            ui.Rect(x-167,28,334,50,Ink,.95f);
            string label=g.Collapsing?"ПОКИНЬТЕ СТАПЕЛЬ":(g.StoryPoint==0?"ЩИТ":g.StoryPoint==1?"ПРИВОДЫ":"МАТРИЦА")+"    /    "+Ceiling(100*alive/Max(1,total))+" %";
            ui.Text(label,x,39,17,g.Collapsing?Red:White,.5f,true);
            ui.Rect(x-166,73,332*(g.Collapsing?g.Remaining/48:alive/Max(1,total)),5,g.Collapsing?Red:Gold);
            if(g.StrikeIn>0)ui.Text("УКЛОНЕНИЕ",x,89,15,Red,.5f,true);
        }
    }
}

using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Geometry
    {
        // Fixed transducers at the rock face. The volume in the centre is a
        // projection: only light passes through the flight path.
        static void Resonators(List<Geometry> parts)
        {
            for(int i=0;i<3;i++)
            {
                var shell=new Geometry();
                var veins=new Geometry{Glow=true};
                parts.Add(shell);parts.Add(veins);
                var c=Level.Wells[i];uint color=Level.Bands[i];
                var bottom=c-Y*48.5f;
                shell.Rod(bottom-Y*3,bottom+Y*.25f,14,0x243546,12,10);
                for(int j=0;j<4;j++)
                {
                    float r=6+2.65f*j;
                    shell.Ring(bottom,Y,r,.92f,0x58657a,20);
                    veins.Ring(bottom+Y*.76f,Y,r,.19f,color,20);
                }
                // Three different profiles cut into the back plane, low
                // enough to leave the centre-line exit open in both directions.
                for(int side=-1;side<=1;side+=2)
                {
                    var face=c+Z*(side*48.35f);
                    for(int n=0;n<23;n++)
                    {
                        float u=(n-11)*3.8f;
                        float seed=Sin(3.77f*n+1.42f*i+side);
                        float height=i==0?6+25*Pow(Abs(Sin(n*PI/11)),5):
                            i==1?11+13*Abs(Cos((n-11)*PI/4)):15+10*Sin(n*.44f);
                        var root=face+X*u-Y*50-Z*(side*(1.8f+seed));
                        var tip=root+Y*height*(.92f+.17f*seed)+X*(4*Sin(n*2))-Z*(side*3*seed);
                        var shoulder=Vector3.Lerp(root,tip,.73f);
                        float radius=1.38f+.55f*seed;
                        shell.Rod(root,shoulder,3.6f,n%2==0?0x50648au:0x273854u,5,radius);
                        veins.Rod(shoulder,tip,radius,color,5,.035f);
                        var foot=root+X*1.85f-Z*(side*2);
                        var sprout=Vector3.Lerp(foot,tip,.42f)+X*(side*4);
                        shell.Rod(foot,sprout,2.2f,0x324869,6,.48f);
                        veins.Rod(sprout,sprout+Unit(sprout-foot)*1.57f,.48f,color,6,0);
                    }
                }
                for(int n=0;n<16;n++)
                {
                    var dir=Rot(Y,n*22.5f).Apply(X);
                    for(int j=0;j<4;j++)
                    {
                        var p=bottom+dir*(17+7*j);
                        shell.Rod(p,p+dir*6,.64f,0x637d9a,6);
                        veins.Rod(p+Y*.64f,p+dir*4+Y*.64f,.14f,color,4);
                    }
                }
                var neck=Level.Mouth(i);
                for(int n=0;n<=i;n++)
                {
                    var baseRing=neck-Z*n*3;
                    shell.Ring(baseRing,Z,9.21f,.62f,0x405675,8);
                    veins.Ring(baseRing-Z*.39f,Z,9.13f,.24f,color,8);
                }
            }
            var ribs=new Geometry();var markers=new Geometry{Glow=true};
            parts.Add(ribs);parts.Add(markers);
            // The three paths can also be identified without colour by the
            // number of light bands at the throat of each branch.
            for(int i=0;i<4;i++)
            {
                Vector3 axis=i==0?-X:i==1?X:i==2?-Y:Z;
                var start=i==3?Level.Origin:Level.Spindle;
                for(int k=0;k<=(i%3);k++)
                {
                    var pt=start+axis*(33+k*4);
                    ribs.Ring(pt,axis,9.45f,.62f,0x495771,10);
                    markers.Ring(pt-axis*.64f,axis,9.3f,.14f,i==3?0xf4e4b2u:Level.Bands[i],10);
                }
            }
        }
    }

    public static partial class Stage
    {
        // Survey glyphs use the same local frame and a dark central void.
        public static Geometry Glyph(int i)
        {
            var g=new Geometry{Glow=true};
            void Tube(Vector3 a,Vector3 b,float width=.28f)=>g.Rod(a,b,width,0xffffff,6);
            if(i==0)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var root=X*side*1.1f-Y*10;
                    var elbow=X*side*8-Y*4;
                    var tip=X*side*10+Y*14;
                    Tube(root,elbow,.58f);Tube(elbow,tip,.5f);
                    for(int j=0;j<7;j++)
                    {
                        var a=elbow+(tip-elbow)*(.14f*j);
                        Tube(a,a+X*side*2.1f+Y*1.6f,.22f);
                    }
                }
                g.Ring(-Y*11,Y,4,.28f,0xffffff,8);
            }
            else if(i==1)
            {
                g.Ring(-Y*3,Y,10,.4f,0xffffff,12);g.Ring(-Y*6,Y,9,.28f,0xffffff,12);
                for(int k=0;k<12;k++)
                {
                    var angle=Rot(Y,k*30);
                    var left=angle.Apply(X*10)-Y*3;
                    var tip=(angle*Rot(Y,15)).Apply(X*12)+Y*(k%2==0?11:6);
                    Tube(left,tip,.27f);Tube(tip,(angle*Rot(Y,30)).Apply(X*10)-Y*3,.27f);
                    Tube(tip,tip+Y*1.82f,.41f);
                }
            }
            else
            {
                for(int k=0;k<2;k++)
                {
                    Vector3 Strand(int j)=>Rot(Y,180*k+12*j).Apply(X*(9+2*Sin(j*PI/24)))+Y*((j-24)*.66f);
                    for(int j=0;j<48;j++)
                    {
                        var a=Strand(j);
                        Tube(a,Strand(j+1),.32f);
                        if(j%4==0)Tube(a,a*.77f,.15f);
                    }
                }
            }
            return g;
        }

        static void Soundings(Sortie game,IStage v)
        {
            float t=game.Time;
            for(int i=0;i<3;i++)
            {
                var at=Level.Wells[i];var p=game.P.Pos;
                if(Distance(p,at)>148)continue;
                bool recorded=game.Logged(i),focus=i==game.Channel;
                uint color=recorded?0x63ebc7:Level.Bands[i];
                bool battle=game.FoundSignal && focus;
                if(!battle || game.FragmentReady)
                {
                    float k=recorded?.35f:1;
                    var roll=Rot(Y,(i==0?Sin(t*.7f)*14:t*9));
                    v.Mesh(i==0?"tines":i==1?"corona":"helix",at+Y*(Sin(t*1.7f)*.65f),roll,new Vector3(k),color);
                    float pulse=(t*.75f+i*.32f)%1;
                    v.Mesh("ring",at-Y*(10+pulse*23),Rot(X,90),new Vector3(7-pulse*4),color);
                    v.Mesh("ring",at,Face(p-at),new Vector3((recorded?3:6)+pulse*.9f),color);
                    v.Mesh("orb",at,roll,new Vector3(1.05f+Sin(t*3)*.2f),0xfffadc);
                }
                for(int j=0;j<3;j++)
                {
                    float slide=(j*.33333f+t*.55f)%1;
                    var pos=at-Y*(slide*33+14);
                    v.Mesh("orb",pos,I,new Vector3(.16f,3.75f,.16f),color);
                }
                for(int j=0;j<9;j++)
                {
                    var phase=Rot(Y,40*j+t*5);
                    var mote=at+phase.Apply(X*(17+j%3*5))+Y*(14*Sin(.8f*t+3.1f*j));
                    v.Mesh("orb",mote,phase,new Vector3(.095f,.29f,.095f),color);
                }
            }
        }
    }
}

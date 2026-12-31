using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Geometry
    {
        // Only the last face is transparent. The chamber visible on the other side
        // of it is scenery and is deliberately absent from the navigation graph.
        static List<Geometry> QuietShell(Level level)
        {
            var stone=new Geometry{Texture="sonar"};
            var window=new Geometry{Texture="partition"};
            var alloy=new Geometry();
            var lit=new Geometry{Glow=true};
            var parts=new List<Geometry>{stone,window,alloy,lit};
            foreach(var cell in level.Cells)
            foreach(var face in Cell.Axes)
            {
                if(level.Cells.Contains(cell+face) || cell.C==21 && face.C==1)continue;
                var n=-face.Center/20;
                var u=Abs(n.Y)>.9f?X:Unit(Vector3.Cross(Y,n));
                stone.Panel(cell.Center-n*10,u*10,Vector3.Cross(n,u)*10,0xffffff);
            }
            var glass=Z*Level.Pane;
            window.Panel(glass,-X*50,Y*50,0xffffff);
            stone.Panel(glass+Z*60,-X*50,Y*50,0xffffff);
            for(int j=0;j<4;j++)
            {
                var radial=Rot(Z,j*90).Apply(Y);
                var side=Vector3.Cross(Z,radial);
                stone.Panel(glass+radial*50+Z*30,side*50,-Z*30,0xffffff);
                for(int i=-3;i<=3;i++)
                {
                    var v=glass+radial*49+side*i*14;
                    var end=v-radial*(i==0?9:5);
                    alloy.Rod(v,end,3.8f,0x365377,5,.55f);
                    lit.Rod(v-Z*3,end-Z, .13f,0x6a8cff,4);
                }
                lit.Rod(glass+radial*48-side*48,glass+radial*48+side*48,.21f,0x6a95ff);
            }
            // Filigree surrounds the glass, with a broken inner dial marking where to wait.
            for(int i=0;i<48;i++)
            {
                var a=Rot(Z,7.5f*i).Apply(Y);
                var b=Rot(Z,7.5f*i+6).Apply(Y);
                var center=glass-Z*.45f;
                alloy.Rod(center+a*38,center+b*38,1.1f,0x3b4c7b,6);
                lit.Rod(center+a*36.4f,center+b*36.4f,.12f,0x707edb,4);
                lit.Rod(center+a*33,center+a*(i%4==0?35:33.45f),.065f,0x99d9ff,4);
                if(i%4<3)
                {
                    lit.Rod(Level.Lookout+a*12,Level.Lookout+b*12,.12f,0x57cde9,4);
                    alloy.Rod(Level.Lookout+a*12.7f,Level.Lookout+b*12.7f,.32f,0x526e99,6);
                }
            }
            for(int i=0;i<3;i++)
            {
                var e=Sortie.FarGate+X*(2*i);
                var axis=Unit(X+Z*.22f);
                alloy.Ring(e,axis,11-i,.67f,0x536199,20);
                lit.Ring(e-axis*.7f,axis,10.4f-i,.13f,0xff8d67,20);
            }
            // Every junction has a pair of forward ticks. Cyan marks the underpass,
            // amber the exposed corridor. Nothing solid projects into the flight line.
            void Route(Vector3 start,Vector3 end,uint color)
            {
                var f=Unit(end-start);
                var a=Abs(f.X)>.8f?Z:X;
                var b=Vector3.Cross(f,a);
                int count=(int)(Distance(start,end)/20);
                for(int i=1;i<count;i++)
                {
                    var pos=start+f*i*20;
                    for(int j=-1;j<=1;j+=2)
                    {
                        if(!level.Cells.Contains(Cell.At(pos+a*j*11)))
                        {
                            var tip=pos+a*j*9.7f+f*2;
                            lit.Rod(tip,tip-f*3+b*1.3f,.115f,color,4,.035f);
                            lit.Rod(tip,tip-f*3-b*1.3f,.115f,color,4,.035f);
                            lit.Rod(tip-f*5,tip-f*8,.05f,color,4);
                        }
                    }
                }
            }
            Route(Level.QuietDock,Vector3.Zero,0x5facc7);
            Route(Vector3.Zero,Level.ReturnArch,0xfa8843);
            Route(Vector3.Zero,Level.ForkShaft,0x39e5e4);
            Route(Level.ForkShaft,Level.Underpass,0x39e5e4);
            Route(Level.Underpass,Level.Rise,0x39e5e4);
            Route(Level.Rise,Level.ReturnArch-Y*100,0x39e5e4);
            Route(Level.ReturnArch-Y*100,Level.ReturnArch,0x39e5e4);
            Route(Level.ReturnArch,Level.Lookout,0x9294ff);
            // Three derelict spines sunk into the wide bays. Missing hull plates
            // expose oxidised ribs and the last filaments of amber light.
            var random=new Random(24861);
            float Rand()=>(float)random.NextDouble();
            void Husk(Vector3 origin,Quaternion q)
            {
                var axis=q.Apply(Z);var up=q.Apply(Y);var right=q.Apply(X);
                alloy.Rod(origin-17*axis,origin+18*axis,1.4f,0x715544,7,.27f);
                for(int j=0;j<11;j++)
                {
                    float t=j/11f;
                    var p=origin+axis*(j-5)*3;
                    float scale=3+4*Sin(t*PI);
                    for(int i=0;i<6;i++)
                    {
                        if(Rand()<.24f)continue;
                        var u=up*Cos(i*PI/3)+right*Sin(i*PI/3);
                        var v=Vector3.Cross(axis,u);
                        var edge=p+u*scale;
                        alloy.Rod(p,edge,.33f,0x9d7355,4,.14f);
                        alloy.Rod(edge,edge+v*scale*.48f,.38f,0x8f7567,4,.18f);
                        if(Rand()<.5f)alloy.Panel(edge+axis*1.1f,axis*1.22f,v*scale*.38f,0x435778);
                        if(Rand()<.35f)lit.Rod(edge+u*.25f,edge+u*.25f+axis*1.65f,.086f,0xe47840,4);
                    }
                }
                for(int j=0;j<30;j++)
                {
                    var point=origin+right*(Rand()-.5f)*20+up*(Rand()-.5f)*22+axis*(Rand()-.5f)*40;
                    alloy.Rod(point,point+up*Rand()*3+right, .3f+Rand()*.5f,0x5d7393,4,0);
                }
            }
            Husk(Level.QuietDock-X*21,Rot(X,34)*Rot(Y,-18));
            Husk(Level.QuietDock+X*24-Y*9,Rot(X,-34)*Rot(Y,7));
            Husk(-Y*100+X*120+Z*120,Rot(X,-28));
            Husk(Level.ReturnArch+X*22,Rot(X,55));
            return parts;
        }
    }
}

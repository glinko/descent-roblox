using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    // Locations on actual closed wall faces. One definition for moving fans,
    // housings, warning beacons and their swept light.
    public static class Station
    {
        public static readonly (Vector3 P,Vector3 N)[] Fans={
            (Level.DryDock+Z*49-X*20,-Z),(Level.DryDock+Z*49+X*20,-Z),
            (Level.Leak+Z*29,-Z),(Level.Elbow-Y*29,Y),(Level.Pump+X*29+Z*20,-X),
            (Level.Radiator+Z*49+X*20,-Z),(Level.Inlet-X*9,X),
            (Level.Hub+Z*29-X*20,-Z),(Level.Hub+Z*29+X*20,-Z),
            (Level.Dock+Z*29-X*20,-Z),(Level.Dock+Z*29+X*20,-Z),
            (Level.RelayA+Z*29,-Z),(Level.RelayB+X*29,-X)};
        public static readonly Vector3[] Wires={
            Level.Leak+X*22+Z*14,Level.Elbow+Y*22+Z*11,Level.At(-11,4,6)+X*6+Y*4,
            Level.Dock+X*17+Y*23+Z*18,Level.Pump+Y*21-X*7
        };
        public static Vector3 Exhaust=>Level.Leak-X*25+Z*4;
        public static Vector3 Beacon(int i)=>Fans[i].P+Fans[i].N*1.25f+
            Face(Fans[i].N).Apply(Y*7.4f);
    }

    public sealed partial class Geometry
    {
        internal static void Utilities(Level l,List<Geometry> draw)
        {
            var g=new Geometry();
            var glow=new Geometry{Glow=true};
            void Flush()
            {
                if(g.Vertices.Count>0)draw.Add(g);
                if(glow.Vertices.Count>0)draw.Add(glow);
                g=new Geometry();glow=new Geometry{Glow=true};
            }
            const uint plate=0x455977,rail=0x8195ac,body=0x162333,copper=0xc46a36,ice=0x61ecff;
            void Pipe(Vector3 a,Vector3 b,float r,uint tint)
            {
                var dir=Unit(b-a);
                g.Rod(a,b,r,tint,10);
                int n=(int)Ceiling(Distance(a,b)/14);
                for(int i=0;i<n;i++)
                {
                    var c=Vector3.Lerp(a,b,(i+.5f)/n);
                    g.Rod(c-dir*.51f,c+dir*.51f,r*1.14f,body,10);
                    g.Ring(c-dir*.47f,dir,r*1.09f,.10f,rail,10);
                    glow.Ring(c+dir*.31f,dir,r*1.14f,.045f,ice,10);
                }
            }
            void Portal(Vector3 c,Vector3 axis,uint color)
            {
                g.Ring(c,axis,10.1f,.72f,body,8);
                g.Ring(c+axis*.68f,axis,10.18f,.52f,plate,8);
                glow.Ring(c-axis*.43f,axis,9.7f,.125f,color,8);
                Vector3 u=V.Face(axis).Apply(Y);
                for(int i=0;i<8;i++)
                {
                    Vector3 spoke=Rot(axis,i*45).Apply(u);
                    var head=c+spoke*9.71f;
                    g.Rod(head-axis*.63f,head+axis*1.1f,.63f,rail,5);
                    glow.Rod(head-spoke*.54f-axis*.78f,head-spoke*.54f+axis*.34f,.106f,0xffedd8);
                }
            }
            if(l.World==Region.Nexus && l.MainOnline)
            {
                for(int i=-7;i<5;i+=3)Portal(Level.At(-8,0,i),Z,ice);
                for(int i=-6;i<=6;i+=3)Portal(Level.At(i,0,6),X,ice);
                Flush();return;
            }
            if(l.World!=Region.Sector)return;
            for(int i=0;i<Station.Fans.Length;i++)
            {
                var (c,n)=Station.Fans[i];
                if(i==2 && !l.Cells.Contains(new Cell(-10,0,11)))continue;
                var frame=V.Face(n);
                var u=frame.Apply(X);var v=frame.Apply(Y);
                g.Panel(c-n*.33f,u*7.5f,v*7.5f,body);
                g.Panel(c-n*.29f,u*6.4f,v*6.4f,0x030811);
                g.Ring(c,n,6.27f,.55f,plate,20);
                g.Ring(c+n*.57f,n,6.18f,.20f,rail,24);
                glow.Ring(c+n*.6f,n,5.89f,.087f,ice,24);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    g.Rod(c+u*7*sign-v*7,c+u*7*sign+v*7,.41f,copper,6);
                    for(int j=-2;j<=2;j++)
                        glow.Panel(c+u*6.12f*sign+v*(j*1.12f)+n*.82f,u*.19f,v*.33f,0xffb455);
                }
                var beacon=Station.Beacon(i);
                g.Rod(beacon-n*2,beacon,.87f,body,8);
                g.Ring(beacon,n,.85f,.12f,rail,8);
                if(i%5==4)Flush();
            }
            Flush();
            for(int i=0;i<Station.Wires.Length;i++)
            {
                var end=Station.Wires[i];
                for(int j=0;j<3;j++)
                {
                    var a=end+Y*12+X*(4+j*1.2f);
                    for(int k=1;k<=7;k++)
                    {
                        float f=k/7f;
                        var b=end+Y*(12*(1-f)*(1-f))+X*((4+j*1.2f)*(1-f))+Z*(Sin(f*PI)*(1+j*.5f)+j*.28f);
                        g.Rod(a,b,.19f,j==0?copper:body);
                        a=b;
                    }
                    g.Rod(a,a-Y*.36f,.13f,0xff9053);
                }
            }
            if(!l.Cells.Contains(new Cell(-10,0,11))){Flush();return;}
            // High-pressure manifold, forked around the torn flange.
            var cut=Station.Exhaust;
            Pipe(cut-Z*32,cut-Z*1.35f,1.77f,copper);
            Pipe(cut+Z*1.35f,cut+Z*24,1.77f,copper);
            for(int s=-1;s<=1;s+=2)
            {
                var c=cut+Z*(s*1.4f);
                g.Ring(c,Z,1.96f,.44f,rail,16);
                glow.Ring(c-Z*(s*.3f),Z,1.78f,.21f,0xff9556,16);
                Pipe(Level.Leak+X*(28*s)-Y*9-Z*27,Level.Leak+X*(28*s)-Y*9+Z*27,1.23f,plate);
                Pipe(Level.Pump+Y*26+Z*(s*9)-X*29,Level.Pump+Y*26+Z*(s*9)+X*29,1.7f,copper);
                for(int i=0;i<3;i++)
                {
                    var c2=Level.DryDock+X*(48*s)+Y*(i*4-4);
                    // The eastern feed tunnel enters across this wall. Leave the whole doorway and chase camera clear.
                    uint tint=i==1?copper:rail;
                    if(s<0)Pipe(c2-Z*47,c2+Z*47,1.1f,tint);
                    else
                    {
                        Pipe(c2-Z*47,c2-Z*13,1.1f,tint);
                        Pipe(c2+Z*13,c2+Z*47,1.1f,tint);
                        g.Rod(c2-Z*13.4f,c2-Z*12.9f,1.5f,body,10);
                        g.Rod(c2+Z*12.9f,c2+Z*13.4f,1.5f,body,10);
                    }
                }
            }
            Flush();
            for(int i=0;i<Sortie.JetCount;i++)
            {
                var c=Sortie.Jet(i);
                var axis=Sortie.JetAxis(i);
                var vent=c-axis*9.1f;
                Pipe(vent-X*11,vent+X*11,.84f,copper);
                g.Rod(vent-axis,vent+axis*.48f,2.26f,body,16);
                g.Ring(vent+axis*.45f,axis,2.24f,.29f,rail,16);
                for(int s=-1;s<=1;s+=2)
                {
                    // Banks of heat-dissipation fins face the corridor.
                    Vector3 side=Vector3.Cross(X,axis)*s;
                    Vector3 mount=c-side*9.6f;
                    g.Panel(mount,X*(8*s),axis*5.5f,body);
                    for(int j=-6;j<=6;j++)
                    {
                        Vector3 fin=mount+X*(j*1.15f);
                        g.Rod(fin-axis*5,fin+axis*5,.47f,plate,4);
                    }
                    Pipe(mount+axis*6-X*11,mount+axis*6+X*11,.69f,rail);
                }
                Portal(c-X*12,X,0xff7635);
            }
            Flush();
            for(int s=-1;s<=1;s+=2)
            {
                // Repair carriage rails wrap the destination without blocking the approach.
                var origin=Level.Pump+X*s*5;
                g.Ring(origin,X,12,.88f,plate,20);
                g.Ring(origin+X*s*1.2f,X,12,.29f,copper,20);
                for(int i=0;i<8;i++)
                {
                    var radial=Rot(X,i*45).Apply(Y);
                    var foot=origin+radial*12;
                    g.Rod(foot,origin+radial*26,1.1f,body,6,1.72f);
                    glow.Rod(foot-X*1.05f+radial*1.5f,foot-X*1.05f+radial*9,.17f,ice);
                    g.Rod(foot,foot+X*2*s,.82f,rail,6);
                }
            }
            Flush();
            foreach(var t in new[]{(Level.DryDock+Z*51,Z),(Level.DryDock+Y*31,Y),
                (Level.Leak+Y*31,Y),(Level.Leak-Y*31,-Y),(Level.Elbow+X*31,X),
                (Level.Pump-X*31,X),(Level.Inlet+Y*11,Y),(Level.Radiator+Z*51,Z)})
                Portal(t.Item1,t.Item2,0xffb560);
            if(l.MainOnline)
                for(int j=1;j<=9;j+=2)Portal(Level.At(-11,0,j),Z,ice);
            Flush();
        }
    }
}

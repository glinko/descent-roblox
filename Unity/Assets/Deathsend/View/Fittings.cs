using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    // Original hard-surface fittings in the owner's 5.5 m artwork coordinates.
    // A part shares one material and one draw with all its matching panels.
    public static partial class Stage
    {
        const uint Steel=0x687e95, Graphite=0x263446, Rubber=0x101825, Ice=0xe3ecf1,
            Silver=0xadbfd1, Red=0xd52737, Beacon=0x62efff;

        public static Dictionary<string,Geometry> Fittings()
        {
            var parts=new Dictionary<string,Geometry>();
            Geometry Part(string key,bool lit=false)=>parts[key]=new Geometry{Glow=lit};
            var shell=Part("armour");
            var lamps=Part("beacons",true);
            Fuselage(shell,lamps);
            Gyroscope(Part("orbit"),Part("orbit-lights",true));
            Canopy(shell,Part("visor"),lamps);
            Engines(shell,lamps);
            Antenna(shell,Part("array"),Part("receiver",true));
            Caudal(Part("caudal"),Part("venom-veins",true));
            ShieldLeaf(Part("shield-leaf"),Part("shield-leaf-light",true));
            Grapple(Part("mandible"),Part("mandible-light",true));
            Foil(Part("sweep"),Part("sweep-light",true));
            Tender(Part("courier"),Part("courier-light",true));
            var wave=Part("scan-wave",true);
            // Open fan on the bow side. Keep the near edge off the chase camera.
            for(int i=-21;i<21;i++)
            {
                if(i%7==0 || i==-1)continue;
                Vector3 Point(int n)=>Rot(Y,n*5).Apply(Z);
                wave.Rod(Point(i),Point(i+1),.0045f,0x78faff,4);
            }
            return parts;
        }

        // The shield opens in six identical radial sectors with one piston and
        // a recessed running light on the trailing rim of each thick leaf.
        static void ShieldLeaf(Geometry g,Geometry lights)
        {
            Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
            var edge=new[]{P(-.58f,.02f,-1.3f),P(.58f,.02f,-1.3f),P(.83f,.02f,-.85f),
                P(.66f,.02f,.79f),P(.32f,.02f,1.33f),P(-.32f,.02f,1.33f),P(-.66f,.02f,.79f),P(-.83f,.02f,-.85f)};
            g.Plate(edge,.29f,Graphite);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 S(float x,float z)=>P(x*side,.13f,z);
                g.Plate(new[]{S(.055f,-1.22f),S(.56f,-1.22f),S(.79f,-.83f),S(.60f,.72f),S(.055f,1.18f)},.12f,0x405067);
                g.Plate(new[]{S(.48f,-1.14f)+Y*.012f,S(.54f,-1.14f)+Y*.012f,S(.735f,-.79f)+Y*.012f,S(.62f,-.41f)+Y*.012f},.025f,Red);
                g.Rod(P(side*.26f,-.21f,-.69f),P(side*.1f,-1.83f,-.11f),.095f,Steel,6,.15f);
                g.Rod(P(side*.29f,-.28f,.68f),P(side*.13f,-1.84f,.08f),.13f,Graphite,6,.21f);
                g.Rod(P(.17f*side,-.126f,-1.314f),P(.51f*side,-.126f,-1.314f),.085f,Rubber);
                lights.Rod(P(.18f*side,-.126f,-1.364f),P(.47f*side,-.126f,-1.364f),.047f,0xff3721);
                lights.Rod(P(.02f*side,.05f,-1.28f),P(.02f*side,.05f,.61f),.018f,0xff4321);
            }
            g.Rod(-Y*.44f,-Y*1.31f,.21f,Rubber,8);
            g.Ring(-Y*.6f,Y,.21f,.047f,Red,8);
            g.Rod(P(-.61f,-.25f,-1.27f),P(.61f,-.25f,-1.27f),.039f,Steel);
        }

        // Left and right joints use a half roll to mirror the gripper without
        // a negative scale. The articulated section curves back toward the bow.
        static void Grapple(Geometry g,Geometry lights)
        {
            Vector3 P(float x,float z)=>new Vector3(x,.108f,z);
            g.Plate(new[]{P(-.25f,-.12f),P(.24f,-.10f),P(.3f,1.31f),P(-.06f,1.88f),P(-.26f,1.26f)},.22f,0x983b35);
            g.Plate(new[]{P(-.19f,1.37f),P(.23f,1.39f),P(-.19f,2.04f),P(-.94f,2.46f)},.24f,0xe7b582);
            g.Rod(-Y*.2f,Y*.2f,.229f,0x7d342d,8);
            g.Disc(Y*.2f,Y,.229f,0xd26649,8);
            g.Disc(-Y*.2f,-Y,.229f,0xd26649,8);
            for(int i=-1;i<=1;i+=2)
            {
                lights.Rod(P(.04f,.19f)+Y*(i*.123f-.11f),P(.13f,1.32f)+Y*(i*.123f-.11f),.034f,0xff652b);
                lights.Rod(P(.13f,1.32f)+Y*(i*.123f-.11f),P(-.80f,2.35f)+Y*(i*.123f-.11f),.045f,0xffde8d,6,.01f);
            }
        }
        static void Foil(Geometry g,Geometry lights)
        {
            Vector3 P(float x,float z)=>new Vector3(x,.08f,z);
            g.Plate(new[]{P(-.15f,.22f),P(.26f,.43f),P(.85f,-1.38f),P(.72f,-2.44f),P(.13f,-1.69f)},.16f,0x126682);
            g.Plate(new[]{P(.08f,.22f)+Y*.04f,P(.23f,.34f)+Y*.04f,P(.82f,-1.41f)+Y*.04f,P(.39f,-1.2f)+Y*.04f},.052f,0x59acba);
            g.Rod(P(0,.4f),P(.28f,-1.65f),.135f,Graphite,8,.23f);
            g.Rod(P(.28f,-1.65f),P(.3f,-1.86f),.23f,Silver,8,.178f);
            lights.Disc(P(.30f,-1.87f),-Z,.166f,0x83fff9,10);
            lights.Rod(P(.23f,.3f),P(.84f,-1.39f),.045f,0x6df7ff);
            lights.Rod(P(.84f,-1.39f),P(.72f,-2.45f),.04f,0x6df7ff,6,.01f);
        }

        // The undertray, side chines and the aft fairing are closed sections. Their
        // hard creases and hatches stay visible when the pilot rolls the ship over.
        static void Fuselage(Geometry shell,Geometry lights)
        {
            var sections=new (float z,float w,float top,float low)[]{
                (-2.55f,1.015f,.40f,-.405f),(-2.21f,1.18f,.69f,-.594f),
                (-1.53f,1.275f,.815f,-.736f),(-.81f,1.32f,.802f,-.782f),
                (-.24f,1.225f,.625f,-.773f),(.297f,1.11f,.43f,-.702f),
                (.84f,.891f,.32f,-.658f),(1.44f,.578f,.20f,-.525f),
                (1.86f,.36f,.123f,-.365f),(2.52f,.221f,-.083f,-.232f)};
            Vector3 Station(int i,int edge,int side)
            {
                var a=sections[i];
                float x=a.w*side;
                float dx=.086f+.049f*Sat((a.z-1.3f)*.9f);
                var p=new Vector3(dx,0,a.z);
                return p+(edge switch
                {
                    0=>Y*a.top,
                    1=>X*(.46f*x)+Y*(a.top-.028f),
                    2=>X*(.89f*x)+Y*(a.top*.66f-.086f),
                    3=>X*x+Y*(a.top*.24f-.129f),
                    4=>X*(.94f*x)+Y*(a.low*.51f-.052f),
                    5=>X*(.66f*x)+Y*(a.low+.06f),
                    6=>X*(.31f*x)+Y*a.low,
                    _=>Y*a.low
                });
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<sections.Length-1;i++)
                {
                    for(int j=0;j<7;j++)
                    {
                        var a=Station(i,j,side);var b=Station(i+1,j,side);
                        var c=Station(i+1,j+1,side);var d=Station(i,j+1,side);
                        uint tint=j switch
                        {
                            0=>i<4?Silver:Graphite, 1=>i<4?Ice:Steel,
                            2=>i==2?Red:Steel,3=>i==6?Red:Graphite,4=>i==6?Red:Silver,
                            5=>i==3?Graphite:Steel, _=>Graphite
                        };
                        Vector3 outward=(j<2?Y:j<4?side*X:-Y);
                        shell.Face(a,b,c,d,outward,tint);
                        if(j==1 || j==4 || j==6)shell.Rod(a,b,.014f,Rubber,4);
                        if(i==0||i==sections.Length-2)
                        {
                            bool back=i==0;
                            var x=back?a:b;var y=back?d:c;
                            var center=new Vector3(.09f,-.155f,x.Z);
                            if((side>0)==back)shell.Tri(center,x,y,Graphite);
                            else shell.Tri(center,y,x,Graphite);
                        }
                    }
                }
                Vector3 Side(float x,float y,float z)=>new Vector3(.086f+side*x,y,z);
                for(int j=0;j<5;j++)
                {
                    float z=-1.93f+.186f*j;
                    shell.Rod(Side(.43f,.787f,z),Side(.92f,.61f,z+.04f),.062f,Graphite,5,.083f);
                    shell.Rod(Side(.442f,.829f,z-.008f),Side(.90f,.667f,z+.029f),.027f,Steel,5);
                }
                // Narrow lights beside the keel and a segmented dorsal heat shield.
                lights.Rod(Side(.32f,-.777f,-.74f),Side(.314f,-.696f,.24f),.023f,Beacon);
                shell.Rod(Side(.35f,.652f,-2.18f),Side(.30f,.811f,-1.48f),.072f,Red,6);
                shell.Rod(Side(.29f,.842f,-1.58f),Side(.31f,.816f,-.742f),.058f,Graphite,6);
                shell.Face(Side(.831f,-.299f,.942f),Side(.547f,-.241f,1.483f),
                    Side(.532f,-.072f,1.483f),Side(.832f,-.072f,.942f),X*side,Red);
                shell.Rod(Side(.80f,-.28f,.996f),Side(.492f,-.226f,1.585f),.047f,Rubber,6);
                for(int i=0;i<3;i++)
                {
                    var a=Side(.798f-.081f*i,-.195f,1.021f+.159f*i);
                    lights.Rod(a,a+Y*.079f,.018f,0xffb64d);
                }
            }
        }

        static void Gyroscope(Geometry hoops,Geometry lights)
        {
            // Segmented bands on either side of the central sphere leave the side
            // arms clear. Gaps and two asymmetric indicator blocks reveal the spin.
            for(int face=-1;face<=1;face+=2)
            {
                Vector3 Point(int angle,float r,float dz=0)=>Rot(Z,angle).Apply(Y*r)+Z*(face*(.458f+dz));
                for(int j=0;j<4;j++)
                {
                    int start=j*90+6;
                    for(int i=start;i<start+69;i+=6)
                    {
                        var a=Point(i,.805f);var b=Point(i+6,.805f);
                        hoops.Rod(a,b,.039f,0xe3bd61,6);
                        hoops.Rod(Point(i,.878f),Point(i+6,.878f),.017f,0x774a27,6);
                        if(i<start+24)lights.Rod(Point(i,.865f,.017f),Point(i+6,.865f,.017f),.019f,0xc8abff,6);
                    }
                    hoops.Rod(Point(start,.652f,-.147f),Point(start,.87f),.061f,0xf2d68e,6);
                    lights.Rod(Point(start,.83f),Point(start,.858f,.061f),.047f,0x83ffff);
                }
            }
        }

        static void Canopy(Geometry frame,Geometry glass,Geometry lights)
        {
            // Pressure seal, three planes of laminated glass and a contrasting centre spine.
            var sections=new (float z,float y,float width,float belt)[]{
                (-.65f,.90f,.44f,.67f),(-.27f,1.025f,.555f,.63f),(.42f,.827f,.50f,.45f),
                (1.27f,.445f,.365f,.202f),(1.65f,.313f,.214f,.124f)};
            Vector3 Glass(int i,int v)
            {
                var a=sections[i];
                return new Vector3(.105f+a.width*(Abs(v)==1?.57f*v:.5f*v),Abs(v)==2?a.belt:a.y,a.z);
            }
            for(int i=0;i<sections.Length-1;i++)
            {
                for(int j=-2;j<2;j++)
                {
                    var a=Glass(i,j);var b=Glass(i+1,j);var c=Glass(i+1,j+1);var d=Glass(i,j+1);
                    var n=Y+X*(Abs(j+.5f)>1?Sign(j):0);
                    var skin=i==0?frame:glass;
                    skin.Face(a,b,c,d,n,i==0?Graphite:0x173c5cu);
                }
                foreach(int j in new[]{-2,-1,1,2})
                    frame.Rod(Glass(i,j),Glass(i+1,j),Abs(j)==2?.048f:.023f,Abs(j)==2?Rubber:Steel);
            }
            for(int i=0;i<sections.Length;i++)
            {
                if(i==2)continue;
                for(int j=-2;j<2;j++)frame.Rod(Glass(i,j),Glass(i,j+1),i==1?.041f:.024f,i==1?Silver:Graphite);
            }
            for(int j=-2;j<2;j++)
            {
                int i=sections.Length-1;
                frame.Face(Glass(i,j),Glass(i,j+1),Glass(i,j+1)-Y*.18f,Glass(i,j)-Y*.18f,Z,Graphite);
            }
            frame.Plate(new[]{new Vector3(-.175f,.307f,1.58f),new Vector3(.39f,.307f,1.58f),
                new Vector3(.38f,-.008f,2.636f),new Vector3(-.072f,-.008f,2.636f)},.202f,Ice);
            frame.Plate(new[]{new Vector3(.044f,.307f,1.62f),new Vector3(.171f,.307f,1.62f),
                new Vector3(.236f,.003f,2.62f),new Vector3(.086f,.003f,2.62f)},.02f,Red);
            lights.Rod(new Vector3(.045f,-.115f,2.644f),new Vector3(.26f,-.115f,2.644f),.025f,Beacon);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 P(float x,float y,float z)=>new Vector3(.09f+side*x,y,z);
                frame.Plate(new[]{P(.42f,.735f,-.76f),P(.81f,.70f,-.72f),P(1.21f,.394f,.33f),
                    P(.53f,.10f,1.74f),P(.27f,.24f,1.57f),P(.52f,.466f,.25f)},.135f,Ice);
                frame.Plate(new[]{P(.54f,.776f,-.75f),P(.73f,.752f,-.72f),P(.94f,.456f,.27f),
                    P(.524f,.22f,1.29f),P(.46f,.262f,1.21f),P(.746f,.476f,.26f)},.067f,Red);
                // Swept wing gloves, trailing vanes and four radiator louvers.
                frame.Plate(new[]{P(.78f,.752f,-1.78f),P(1.26f,.635f,-1.63f),P(2.65f,.022f,-.47f),
                    P(2.74f,-.041f,.035f),P(1.13f,.35f,.15f),P(.90f,.54f,-.34f)},.19f,Silver);
                frame.Plate(new[]{P(1.02f,.689f,-1.36f),P(1.33f,.625f,-1.32f),P(2.30f,.20f,-.41f),
                    P(2.37f,.143f,-.02f),P(1.21f,.393f,.063f)},.127f,Ice);
                frame.Plate(new[]{P(1.81f,.425f,-.896f),P(2.06f,.343f,-.725f),
                    P(2.20f,.19f,-.015f),P(1.95f,.24f,.007f)},.055f,Red);
                frame.Plate(new[]{P(1.21f,.60f,-.97f),P(1.49f,.537f,-.87f),P(1.66f,.377f,-.18f),P(1.29f,.434f,-.11f)},.053f,Rubber);
                for(int i=0;i<4;i++)frame.Rod(P(1.28f,.58f-i*.041f,-.78f+i*.165f),
                    P(1.469f+.041f*i,.551f-i*.043f,-.74f+i*.15f),.034f,Steel,5);
                lights.Rod(P(2.48f,.089f,-.221f),P(2.645f,.026f,-.08f),.029f,side<0?0xff463au:Beacon);
                // The gun housings extend from the wing root towards the existing laser origins.
                frame.Rod(P(1.23f,-.05f,-.97f),P(1.205f,-.05f,.742f),.196f,Graphite,10,.156f);
                frame.Rod(P(1.205f,-.05f,.70f),P(1.192f,-.05f,1.02f),.17f,Silver,10,.138f);
                frame.Rod(P(1.192f,-.05f,1.01f),P(1.18f,-.05f,1.415f),.113f,Graphite,10,.087f);
                frame.Ring(P(1.18f,-.05f,1.39f),Z,.089f,.022f,Steel,10);
                lights.Disc(P(1.18f,-.05f,1.394f),Z,.068f,Beacon,10);
            }
        }

        static void Engines(Geometry g,Geometry lamp)
        {
            for(int i=-1;i<=1;i++)
            {
                var p=new Vector3(i*1.05f,-.14f,-2.64f);
                float r=i==0?.55f:.457f;
                // Separate three bells and their ceramic heat collars from the exhaust.
                g.Rod(p+Z*1.36f,p+Z*.39f,r*.99f,Graphite,14,r);
                g.Rod(p+Z*.39f,p+Z*.15f,r,Steel,14,r*.82f);
                g.Rod(p+Z*.15f,p,r*.82f,Rubber,14,r*.86f);
                g.Disc(p,-Z,r*.86f,Graphite,14);
                g.Ring(p,-Z,r*.845f,.033f,Silver,14);
                lamp.Ring(p-Z*.015f,-Z,r*.675f,.03f,Beacon,14);
                lamp.Disc(p-Z*.02f,-Z,r*.435f,0xc4ffff,14);
                for(int j=0;j<10;j++)
                {
                    var d=Rot(Z,36*j).Apply(Y);
                    g.Rod(p+d*r*.91f+Z*.075f,p+d*r*1.03f+Z*.51f,.039f,Graphite,4,.064f);
                }
                if(i==0)continue;
                var a=new Vector3(i*.86f,.425f,-1.12f);
                var wing=new[]{a,a+new Vector3(i*.31f,.632f,-.775f),a+new Vector3(i*.35f,.642f,-1.055f),a+new Vector3(i*.06f,-.15f,-1.125f)};
                var side=X*i;
                g.Face(wing[0],wing[1],wing[2],wing[3],side,Ice);
                g.Face(wing[3]-side*.08f,wing[2]-side*.08f,wing[1]-side*.08f,wing[0]-side*.08f,-side,Steel);
                for(int j=0;j<4;j++)
                    g.Face(wing[j],wing[(j+1)%4],wing[(j+1)%4]-side*.08f,wing[j]-side*.08f,j==2?-Z:Y,j==1?Red:Graphite);
                lamp.Rod(wing[1],wing[2],.029f,0xff4939);
            }
        }

        static void Antenna(Geometry g,Geometry scanner,Geometry light)
        {
            Vector3 p=RadarMount;
            g.Rod(p-Y*.67f,p-Y*.41f,.43f,Graphite,12,.36f);
            g.Ring(p-Y*.403f,Y,.33f,.053f,Silver,12);
            g.Disc(p-Y*.398f,Y,.32f,Steel,12);
            g.Rod(p-Y*.403f,p-Y*.19f,.158f,Rubber,12,.125f);
            g.Ring(p-Y*.315f,Y,.158f,.024f,Red,12);
            // A rotating shallow parabolic dish on a fixed azimuth bearing.
            scanner.Rod(-Y*.28f-Z*.055f,-Z*.113f,.09f,Graphite,8,.098f);
            scanner.Rod(-Z*.14f,Z*.04f,.154f,Steel,12,.103f);
            const float r=.434f;
            Vector3 Bowl(float radius,float angle)=>
                new Vector3(radius*Cos(angle),radius*Sin(angle),.118f*radius*radius/(r*r));
            for(int i=0;i<24;i++)
            {
                float a=i*PI/12,b=(i+1)*PI/12;
                var u=Bowl(r,a);var v=Bowl(r,b);
                var inner=Bowl(.18f,a);var next=Bowl(.18f,b);
                scanner.Face(inner,u,v,next,Z,(i&1)==0?0x334966u:0x293d56u);
                scanner.Tri(Vector3.Zero,inner,next,Graphite);
                scanner.Tri(-Z*.071f,v-Z*.029f,u-Z*.029f,i%12<3?Red:Ice);
                scanner.Face(u,u-Z*.029f,v-Z*.029f,v,u+v,Steel);
                if(i%6==0)
                {
                    scanner.Rod(-Z*.094f,u-Z*.038f,.019f,Steel);
                    scanner.Rod(u*.956f,Z*.344f,.013f,Silver,5);
                }
            }
            scanner.Ring(Z*.108f,Z,.436f,.022f,Silver,24);
            light.Ring(Z*.129f,Z,.391f,.014f,Beacon,24);
            light.Ring(Z*.042f,Z,.22f,.011f,Beacon,24);
            scanner.Rod(Z*.292f,Z*.37f,.071f,Rubber,10);
            light.Disc(Z*.374f,Z,.058f,0xffb436,10);
            light.Ring(-Z*.116f,Z,.155f,.021f,Beacon,12);
        }

        static void Caudal(Geometry g,Geometry light)
        {
            // Opposed hydrofoils wrap the existing articulated spine. All strips
            // are subdivided along +Z so that highlights follow the same bend.
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 root=new Vector3(-side*1.16f,-.09f,-.14f);
                // Draw fixed thrusters on the outer trailing edge, ahead of the first hinge.
                g.Rod(root-Z*.63f,root,.20f,0x234f40,10,.134f);
                g.Disc(root,Z,.132f,0x0f2829,10);
                light.Ring(root+Z*.005f,Z,.110f,.02f,0xbaff56,10);
                Vector3 Spine(float z)=>new Vector3(side*(.17f-.04f*(z-1.4f)),.167f-.056f*(z-.57f),z);
                for(int i=0;i<8;i++)
                {
                    float z=.52f+.20f*i;
                    Vector3 a=Spine(z),b=Spine(z+.20f);
                    g.Rod(a-Y*.038f,b-Y*.038f,.067f,0x122d30,7,.062f);
                    light.Rod(a,b,.023f,0xbaff56,6,.017f);
                }
                var rays=new (float z,float x,float y)[]{
                    (1.39f,.21f,.016f),(1.63f,.28f,.022f),(1.86f,.46f,.034f),
                    (2.09f,.708f,.005f),(2.31f,.844f,-.028f),(2.54f,.935f,-.078f),(2.703f,.97f,-.104f)};
                Vector3 Tip(int i,float t)
                {
                    var a=rays[i];
                    float baseX=i<4?.115f:.105f+(i-3)*(i-3)*.092f;
                    return new Vector3((baseX+(a.x-baseX)*t)*side,a.y+Sin(t*PI)*.019f,a.z);
                }
                for(int i=0;i<rays.Length-1;i++)
                {
                    var u=Tip(i,0);var v=Tip(i+1,0);var w=Tip(i+1,1);var x=Tip(i,1);
                    g.Face(u,v,w,x,Y,i<2?0x24483au:0x0a5545u);
                    g.Face(u-Y*.047f,v-Y*.047f,w-Y*.047f,x-Y*.047f,-Y,0x132a31);
                    g.Face(u,v,v-Y*.047f,u-Y*.047f,-X*side,0x28392f);
                    g.Face(x,w,w-Y*.047f,x-Y*.047f,X*side,0xeed698);
                    g.Rod(x,w,.045f-i*.006f,0xefdeaa,7,.039f-i*.006f);
                    light.Rod(Tip(i,.72f),Tip(i+1,.72f),.024f,0xbfff46,6,.017f);
                    if(i>1)g.Rod(u,Tip(i,.78f),.024f,0x1e362b,5,.015f);
                }
            }
        }
    }

    public sealed partial class Geometry
    {
        internal void Disc(Vector3 center,Vector3 n,float r,uint tint,int count)
        {
            var u=Unit(Vector3.Cross(n,Abs(n.Y)>.9f?X:Y));
            for(int i=0;i<count;i++)Tri(center,center+Rot(n,360f*i/count).Apply(u)*r,
                center+Rot(n,360f*(i+1)/count).Apply(u)*r,tint);
        }
        internal void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outside,uint tint)
        {
            if(Vector3.Dot(Vector3.Cross(b-a,c-a),outside)<0)(b,d)=(d,b);
            Tri(a,b,c,tint);Tri(c,d,a,tint);
        }
        internal void Plate(Vector3[] top,float depth,uint tint)
        {
            var down=-Y*depth;
            if(Vector3.Cross(top[1]-top[0],top[2]-top[0]).Y<0)Array.Reverse(top);
            for(int i=1;i<top.Length-1;i++)
            {
                Tri(top[0],top[i],top[i+1],tint);
                Tri(top[0]+down,top[i+1]+down,top[i]+down,0x28374b);
            }
            for(int i=0;i<top.Length;i++)
            {
                var a=top[i];var b=top[(i+1)%top.Length];
                Tri(b,a,a+down,0x37495e);
                Tri(a+down,b+down,b,0x37495e);
            }
        }
    }
}

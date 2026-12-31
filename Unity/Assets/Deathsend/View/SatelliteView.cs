using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;
namespace Deathsend
{
    public sealed partial class Geometry
    {
        public static Geometry Aurora(bool raid)
        {
            var g=new Geometry{Texture="wind"};
            const int radial=80,rows=120;
            for(int j=0;j<=rows;j++)
            {
                float f=j/(float)rows;
                for(int i=0;i<=radial;i++)
                {
                    float u=i/(float)radial;
                    var p=SolarWind.Surface(raid,f,2*PI*u,0);
                    float z=Math.Clamp(p.Z,SolarWind.Start(raid),SolarWind.End(raid));
                    var local=p-SolarWind.Spine(raid,z,0);
                    int n=g.Vertices.Count;
                    g.Add(local+Z*z,Unit(local),new Vector2(u,f),0xffffff);
                    if(i==0 || j==0)continue;
                    int a=n-radial-2;
                    g.Index(a);g.Index(a+1);g.Index(n);g.Index(n);g.Index(n-1);g.Index(a);
                }
            }
            return g;
        }
        // Model coordinates are relative to the outer lock. The tips follow the solid pylons.
        public static Geometry Helios(bool lit)
        {
            var g=new Geometry{Glow=lit};
            void Bar(Vector3 a,Vector3 b,float w,uint c)=>g.Rod(a,b,w,c,6);
            if(lit)
            {
                g.Ring(Z*8,Z,26,.54f,0xffb052,48);
                g.Ring(Z*8,Z,47,.38f,0x68faff,60);
                for(int i=0;i<24;i++)
                {
                    var ray=Rot(Z,15*i).Apply(X);
                    Bar(ray*28+Z*8,ray*(i%3==0?43:34)+Z*8,.42f,0xffbf64);
                }
            }
            else
            {
                g.Ring(Z*11,Z,26,3,0x47392e,48);
                g.Ring(Z*13,Z,47,5,0xb9763f,48);
                g.Ring(Z*36,Z,68,4,0x374163,48);
                g.Ring(Z*142,Z,47,5,0xc17e42,48);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var tip=X*side*94;
                if(!lit)
                {
                    Bar(X*side*48+Z*25,tip+Z*23,6,0x987456);
                    Bar(tip+Z*23,tip+Z*91,8,0x8297aa);
                    Bar(tip+Z*80,X*side*39+Z*139,5,0xb57945);
                }
                for(int j=-3;j<=3;j++)
                {
                    var p=tip+Z*63+Y*(j*8);
                    if(!lit)
                    {
                        g.Panel(p,X*15,Y*3.72f,0x445491);g.Panel(p,X*15,-Y*3.72f,0x203e76);
                        Bar(p-X*15,p+X*15,.4f,0xd0c5bd);
                    }
                    else Bar(p-X*15+Z*(-3),p+X*15+Z*(-3),.25f,0x699fff);
                }
                for(int k=-1;k<=1;k+=2)
                {
                    var p=tip+Y*k*28+Z*56;
                    Bar(p-X*14,p+X*14,lit?.7f:2,lit?0x77edffu:0xd3b285u);
                }
            }
            return g;
        }
        public static Geometry BatteryMount()
        {
            var g=new Geometry();
            g.Rod(-Z*9,Z*2,8.7f,0xc37b49,12,6);
            g.Ring(Z,Z,6,1,0xffab68,16);
            for(int i=0;i<3;i++)
            {
                var p=Rot(Z,i*120).Apply(X*3);
                g.Rod(p-Z*3,p+Z*9,1.55f,0x736477,8);
                g.Ring(p+Z*9,Z,1.4f,.5f,0xff7939,8);
            }
            return g;
        }
    }
    public static partial class Stage
    {
        static void DrawWind(Session s,IStage v)
        {
            var g=s.Game;
            v.Mesh(g.Raid?"wake":"polar",Vector3.Zero,Quaternion.Identity,Vector3.One);
            if(g.BlastScene)return;
            float t=g.Time;
            for(int i=0;i<83;i++)
            {
                float a=i*2.4f+.105f*t;
                float z=SolarWind.End(g.Raid)-((i*43+t*(29+i%5*6))%(SolarWind.End(g.Raid)-SolarWind.Start(g.Raid)));
                var p=SolarWind.Spine(g.Raid,z,t)+(X*Cos(a)+Y*Sin(a))*SolarWind.Radius(g.Raid,z)*(.68f+.29f*Sin(i*71));
                if(Distance(p,s.Eye)>380)continue;
                var dir=SolarWind.Spine(g.Raid,z+2,t)-SolarWind.Spine(g.Raid,z-2,t);
                v.Mesh("orb",p,Face(dir),new Vector3(.12f,.12f,1.6f+i%5*.65f),i%5==0?0xffc786u:0x5ccbdau);
            }
        }
        static void DrawSatellite(Session s,IStage v)
        {
            var g=s.Game;float t=g.Time;
            var hub=Level.IrisPort;
            var q=Quaternion.Identity;
            void Glow(Vector3 a,float r,uint c)=>v.Mesh("orb",a,q,new Vector3(r),c);
            void Arc(Vector3 a,float r,uint c)=>v.Mesh("ring",a,q,new Vector3(r),c);
            void Ray(Vector3 a,Vector3 b,float r,uint c)
            {
                if(Distance(a,b)>.001f)v.Mesh("orb",(a+b)*.5f,Face(b-a),new Vector3(r,r,Distance(a,b)*.51f),c);
            }
            if(g.Gone)
            {
                var center=Level.Sunstone-Z*48;
                float age=g.BlastAge-.55f;
                float spread=1-Exp(-age*2.1f);
                for(int i=0;i<42;i++)
                {
                    var ray=Rot(Y,i*137.5f).Apply(Rot(X,i*83).Apply(Z));
                    var p=center+ray*((63+(i%11)*7)*spread+age*27);
                    v.Mesh(i%4==0?"fin":"shale",p,Rot(ray,i*7+age*170),new Vector3((4+i%7)*Max(.05f,1-age*.27f)),0xaa744a);
                    Ray(p,p-ray*30*(1-spread*.78f),1,0xff9047);
                }
                for(int i=0;i<3;i++)
                    v.Mesh("hairline",center,Rot(Z,17)*Rot(X,71+i*2),new Vector3(18+age*(162-i*18)),i==0?0xb3f9ffu:0xfe874cu);
                float fire=Max(.002f,spread*111*Sat(1.27f-age*.5f));
                for(int i=0;i<17;i++)
                {
                    var d=Rot(Y,i*81+age*20).Apply(Rot(X,i*35).Apply(Z));
                    Glow(center+d*fire*.65f,fire*(.27f+.14f*Sin(i*7)),i%3==0?0xff6935u:0xffb73eu);
                }
                Glow(center,fire*.81f,0xfff7c2);
                return;
            }
            v.Mesh("sun-hub",hub,q,Vector3.One);v.Mesh("sun-wire",hub,q,Vector3.One);
            if(g.BlastScene)return;
            Arc(hub+Z*8,13,g.PortOpen?0x5bffedu:0xff4837u);
            if(!g.PortOpen)
            {
                for(int i=-2;i<=2;i++)Ray(hub+Z*9+X*i*4-Y*9,hub+Z*9+X*i*4+Y*9,.55f,0xff7956);
            }
            foreach(var b in g.Batteries)
            {
                var at=b.Gun.Pos;
                Arc(at+Z*9,9,b.Gun.Alive?0xff4837u:0x62aeb6u);
                if(!b.Gun.Alive)continue;
                var axis=b.Charging || b.Firing?b.Sight:Unit(g.P.Pos-at);
                v.Mesh("sun-gun",at,Face(axis),Vector3.One,b.Gun.Flash>0?0xff6422u:0xffffffu);
                Glow(at+axis*4,2.4f+b.Charge*1.4f,0xff4f2e);
                if(b.Charging || b.Firing)
                    Ray(at,b.Firing?b.BeamEnd:at+axis*g.Map.Ray(at,axis,210),b.Firing?.76f:.12f,b.Firing?0xffeba7u:0xff483du);
            }
            for(int i=0;i<=7;i++)
            {
                var p=Level.Refuge+Z*(i*10);
                Arc(p,9.2f,g.Stolen?0x5cffb3u:0x76c9ffu);
            }
            Arc(Level.BoreNorth,14,g.Stolen?0x58ffaaU:0xfec56bU);
            if(!g.PortOpen || Distance(s.Eye,hub)>169)return;
            for(int i=0;i<7;i++)
                Arc(hub+Z*(16+11*i),9.6f,g.Stolen?0xff7733u:0x7cfaf4u);
            if(g.Stolen)return;
            var gem=Level.Sunstone;
            v.Mesh("offset-gem",gem,Rot(Y,t*31)*Rot(Z,24),new Vector3(4.1f),0xffc36b);
            Glow(gem,2.6f,0xffd381);
            for(int i=0;i<3;i++)
                v.Mesh("hairline",gem,Rot(Z,t*28+i*120)*Rot(X,59),new Vector3(7+i*.58f),0xffba57);
        }
    }
}

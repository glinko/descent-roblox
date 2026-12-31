using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Stage
    {
        public static Geometry Impeller()
        {
            var g=new Geometry();
            g.Rod(-Z*.4f,Z*.7f,1.52f,0x2b405b,16,1.27f);
            g.Rod(Z*.7f,Z*1.1f,1.25f,0xe88b34,16,0);
            for(int i=0;i<9;i++)
            {
                var r=Rot(Z,i*40);
                Vector3 Tip(float a,float radius,float z)=>(r*Rot(Z,a)).Apply(X)*radius+Z*z;
                var a=Tip(0,1.1f,.46f);var b=Tip(-17,5.75f,.57f);
                var c=Tip(6,5.67f,-.18f);var d=Tip(35,1.15f,.09f);
                g.Tri(a,b,c,0xacc6d4);g.Tri(a,c,d,0x7a91a0);
                g.Rod(b,c,.12f,i==0?0xffff80u:0xf69d46u,4);
            }
            return g;
        }

        public static Geometry Welder()
        {
            var g=new Geometry();
            const uint paint=0xff9627,arm=0x55637a,edge=0xe3eff2;
            g.Rod(-Z*.8f,-Z*.32f,.18f,arm,8,.73f);
            g.Rod(-Z*.32f,Z*.35f,.73f,paint,8,.67f);
            g.Rod(Z*.35f,Z*.53f,.67f,arm,8,.29f);
            g.Ring(Z*.49f,Z,.4f,.086f,edge);
            g.Ring(-Z*.18f,Z,.81f,.052f,paint);
            for(int k=0;k<3;k++)
            {
                Vector3 r=Rot(Z,k*120+90).Apply(X);
                var joint=r*.94f-Z*.35f;
                var head=r*.71f+Z*.75f;
                g.Rod(r*.41f,joint,.14f,edge);
                g.Rod(joint,head,.165f,paint,6,.105f);
                g.Rod(joint-Z*.22f,joint+Z*.16f,.25f,arm);
                g.Rod(head,r*.49f+Z,.115f,edge,5,.06f);
            }
            return g;
        }

        public static Geometry Mist()
        {
            var mist=new Geometry();
            mist.Panel(Vector3.Zero,X,Y,0xffffff);
            return mist;
        }
        public static Geometry Fin()
        {
            var f=new Geometry{Glow=true};
            for(int i=-6;i<=6;i++)
            {
                var p=X*(i*1.15f);
                f.Panel(p,X*.31f,Y*4.6f,0x8f4933);
                f.Panel(p+Z*.018f,X*.09f,Y*4,0xffe296);
            }
            return f;
        }

        static void Plant(Sortie g,IStage v)
        {
            var p=g.P.Pos;
            float t=g.Time;
            bool sector=g.Map.Cells.Contains(new Cell(-10,0,11));
            bool alert=g.Cooling && !g.PowerReady || g.State==Phase.Escape;
            void Rod(Vector3 a,Vector3 b,float w,uint hue)
            {
                v.Mesh("orb",(a+b)*.5f,Face(b-a),new Vector3(w,w,Distance(a,b)*.53f),hue);
            }
            void Loop(Vector3 c,Vector3 n,float r,uint hue)=>v.Mesh("ring",c,Face(n),new Vector3(r),hue);
            // The light is offset from the spindle and rotates on its wall.
            for(int i=0;i<Station.Fans.Length;i++)
            {
                if(!sector && i==2)continue;
                var (c,n)=Station.Fans[i];
                if(Distance(c,p)>111)continue;
                var q=Face(n);
                v.Mesh("impeller",c,q*Rot(Z,(i%2==0?-1:1)*t*(alert?135:64)),Vector3.One);
                var origin=Station.Beacon(i);
                var d=(q*Rot(Z,t*162+i*35)).Apply(X);
                v.Mesh("orb",origin,q,new Vector3(.75f,.75f,.48f),alert?0xfb3420u:0x307d92u);
                if(!alert)continue;
                Rod(origin+d*.38f,origin+d*1.23f,.31f,0xffb25c);
                v.Mesh("mist",origin+d*2.2f,q*Rot(Z,t*162+i*35),new Vector3(3.9f,1.3f,1),0xff411b);
            }
            if(!sector)return;
            if(g.Map.DockOnline && Distance(p,Level.DryDock)<95)
            {
                uint color=g.DockRepair>0?0x406781u:0x5cffbc;
                Loop(Level.DryDock,Z,11,color);
                var c=Level.DryDock+Y*13;
                Rod(c-X*2,c+X*2,.62f,color);Rod(c-Y*2,c+Y*2,.62f,color);
            }
            if(alert)for(int i=0;i<Station.Wires.Length;i++)
            {
                var wire=Station.Wires[i];
                if(Distance(wire,p)>70)continue;
                float age=(t+i*.32f)%1.65f;
                if(age>.52f)continue;
                for(int j=0;j<8;j++)
                {
                    float h=Max(0,age-.019f*j);
                    if(h<=0)continue;
                    var v0=new Vector3(Sin(29*j+i)*8,3-j*.86f,Cos(17*j+i)*7);
                    var end=wire+v0*h-Y*(22*h*h);
                    Rod(end,end+(v0-Y*(44*h))*.029f,.048f,j%3==0?0xfff9cbu:0xff8629u);
                }
            }
            if(!g.Cooling)return;
            void Spray(Vector3 at,Vector3 axis,float length,float width)
            {
                // Two crossed sheets carry scrolling turbulence. Both ends fade.
                var axisQ=Face(axis);
                for(int k=0;k<2;k++)
                {
                    var q=axisQ*Rot(Z,k*90+23)*Rot(X,90);
                    v.Mesh("mist",at+axis*length*.5f,q,new Vector3(width,length*.52f,1),k==0?0xa0edffu:0xdaf7ffu);
                }
                Rod(at,at+axis*(length*.58f),.22f,0xc9faff);
            }
            if(Distance(p,Level.Leak)<103 && !g.PowerReady)
            {
                Spray(Station.Exhaust,X,26,5.8f);
                Spray(Station.Exhaust,Unit(X+Y*.32f+Z*.1f),20,4.4f);
                Loop(Station.Exhaust,X,2.5f+.24f*Sin(t*8),0xff9846);
                if(!g.LeakFound)Loop(Level.Leak,g.P.Pos-Level.Leak==Vector3.Zero?Z:Unit(g.P.Pos-Level.Leak),8,0xffae5d);
            }
            for(int i=0;i<Sortie.JetCount;i++)
            {
                var c=Sortie.Jet(i);var axis=Sortie.JetAxis(i);
                if(Distance(c,p)>101)continue;
                float jet=g.Steam(i);
                uint hue=g.PowerReady?0x38c4e6u:jet>0?0xff7e29u:g.SteamPhase(i)>.25f && g.SteamPhase(i)<.43f?0xffdb59u:0xbd4523u;
                var basePos=c-axis*8.7f;
                Loop(basePos,axis,2.25f,hue);
                for(int s=-1;s<=1;s+=2)
                {
                    var n=Vector3.Cross(X,axis)*s;
                    v.Mesh("fin",c-n*9.05f,Face(n),Vector3.One,hue);
                }
                if(jet>.01f)Spray(basePos,axis,jet*14,3.55f);
            }
            if(Distance(p,Level.Pump)<125)
            {
                uint color=g.PowerReady?0x65ffdbu:g.Kills==3?0x60cdfau:0xff8727u;
                Loop(Level.Pump-X*6,X,11,color);Loop(Level.Pump+X*6,X,11,color);
                for(int i=0;i<12;i++)
                {
                    var dir=Rot(X,i*30+t*(g.PowerReady?24:9)).Apply(Y);
                    var c=Level.Pump+dir*11;
                    Rod(c-X*4.2f,c+X*4.2f,.26f,i<g.Charge*12?0xa0ffdbu:0x45658fu);
                }
            }
        }
    }
}

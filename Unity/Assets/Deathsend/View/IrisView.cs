using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Stage
    {
        // Curved chitin spans, scaled from the root outward in local +Y.
        // Two coloured faces, a central keel and a luminous capillary along each edge.
        public static Geometry Mandible(int type,bool veins)
        {
            var g=new Geometry{Glow=veins};
            bool blade=type==0,thread=type==1;
            Vector3 Point(float s,float edge)
            {
                float width=blade?.145f:thread?.059f:.205f;
                float r=Sin(PI*s);
                float curl=blade?-.54f*s*s:thread?.146f*Sin(7*s):.14f*Sin(s*PI);
                float z=blade?1.01f*s*s:thread?.38f*Sin(4*s)-.17f*s:.45f*r-.3f*s;
                return new Vector3(curl+edge*(.016f+width*r),s,z+(1-Abs(edge))*.16f*r);
            }
            void Plate(Vector3 a,Vector3 b,Vector3 c,uint tone)
            {g.Tri(a,b,c,tone);g.Tri(a,c,b,tone);}
            for(int i=0;i<16;i++)
            {
                float a=i/16f,b=(i+1)/16f;
                var from=Point(a,0);var to=Point(b,0);
                for(int side=-1;side<=1;side+=2)
                {
                    var left=Point(a,side);var right=Point(b,side);
                    if(!veins)
                    {
                        Plate(from,to,right,side<0?0x58537bu:0x344461u);
                        Plate(from,right,left,i%2==0?0x567893u:0x242d55u);
                    }
                    else
                    {
                        if(side==1 || !thread)g.Rod(left,right,thread?.011f:.008f,0xffffff,4);
                        if(i%3==1)g.Rod(from,right,.006f,0xbcbaba,4,.001f);
                    }
                }
                if(veins && i>10)g.Rod(from,to,.014f,0xfff8ee,5);
            }
            return g;
        }

        // Convex cornea with a continuous planar coordinate at the pole.
        public static Geometry Cornea()
        {
            var g=new Geometry{Texture="cornea"};
            const int around=48,bands=8;
            for(int r=0;r<=bands;r++)
            for(int k=0;k<around;k++)
            {
                float theta=k*2*PI/around,rad=r/(float)bands;
                var d=new Vector3(rad*Cos(theta),rad*Sin(theta),0);
                var z=Sqrt(Max(0,1-rad*rad));
                g.OpticVertex(d+Z*z);
                if(r==0)continue;
                int start=(r-1)*around,a=start+k,b=start+(k+1)%around;
                g.OpticStrip(a,b,around,r==1);
            }
            return g;
        }
        public static Geometry Gem(bool edge)
        {
            var g=new Geometry{Glow=edge};
            for(int j=0;j<6;j++)
            {
                var a=Rot(Z,j*60).Apply(new Vector3(0,1,0));
                var b=Rot(Z,j*60+60).Apply(new Vector3(0,1,0));
                if(edge)
                {
                    g.Rod(a,b,.036f,0xffffff,5);
                    g.Rod(a,Z*.58f,.019f,0xffffff,4);
                    g.Rod(a,-Z*.58f,.019f,0xffd7b1,4);
                }
                else
                {
                    g.Tri(a,b,Z*.58f,j%2==0?0xb29675u:0x45314au);
                    g.Tri(a,-Z*.58f,b,0xb28168);
                }
            }
            return g;
        }

        static readonly string[] carapace={"sickle","tendril","diadem"};
        public static string Limb(int type)=>carapace[type];
        static readonly string[] nerve={"sickle-lumen","tendril-lumen","diadem-lumen"};
        public static string Vein(int type)=>nerve[type];

        static void InsideIris(Sortie g,IStage v)
        {
            var pos=g.P.Pos;
            float time=g.Time;
            void Dot(Vector3 a,Quaternion q,float x,float y,float z,uint color)=>v.Mesh("orb",a,q,new Vector3(x,y,z),color);
            void Line(Vector3 a,Vector3 b,float r,uint color)
            {
                if(Distance(a,b)>.02f)Dot((a+b)*.5f,Face(b-a),r,r,Distance(a,b)*.508f,color);
            }
            void Circle(Vector3 at,Quaternion face,float r,uint c)=>v.Mesh("ring",at,face,new Vector3(r),c);
            void LimbAt(Vector3 at,Quaternion face,int type,Vector3 size,uint c)
            {
                v.Mesh(carapace[type],at,face,size);
                v.Mesh(nerve[type],at,face,size,c);
            }
            void Eye(Vector3 center,Quaternion q,float scale,uint color,float opening)
            {
                Vector3 Offset(float z)=>center+q.Apply(Z*z*scale);
                v.Mesh("iris-shell",center,q,new Vector3(scale,scale,.78f*scale),0x2d1649);
                Circle(Offset(.5f),q,scale*.79f,color);
                v.Mesh("cornea",Offset(.58f),q,new Vector3(.77f*scale,.74f*scale*opening,.46f*scale),color);
            }
            // Faint valves anchor the exits. No solid detail inside the piloting lane.
            if(Distance(pos,Level.Crossing)<157)
            {
                void Valve(Vector3 axis,int id,uint hue)
                {
                    var at=Level.Crossing+axis*49;
                    var q=Face(axis);
                    if(id<2 && (g.Profile.ChoirMask&(1<<id))!=0)hue=0x32605a;
                    for(int k=0;k<3;k++)Circle(at-axis*(k*2),q,10.9f+k*.43f,k==0?hue:0x435078u);
                    for(int i=0;i<8;i++)
                    {
                        var fan=q*Rot(Z,i*45+4*Sin(time));
                        var basePoint=at+fan.Apply(Y*11f);
                        LimbAt(basePoint,fan*Rot(X,-41),2,new Vector3(7,9,9),hue);
                    }
                }
                Valve(-X,0,0xff9f54);Valve(Y,1,0xb882ff);Valve(Z,2,g.Throne?0x51ffdfu:0x524375u);
            }
            if(!g.Throne && pos.Z>38)
            {
                var valve=Level.Threshold-Z*10.4f;
                for(int i=0;i<8;i++)
                {
                    var q=Rot(Z,45*i+time*7);
                    Line(valve+q.Apply(Y*2),valve+q.Apply(Y*8.9f),.16f,0xc14f97);
                }
                Circle(valve,Quaternion.Identity,2,0xffc66a);
            }
            if(g.Throne && Distance(pos,Level.Sanctum)<181)
            {
                var heart=Level.Sanctum+Z*62;
                for(int i=0;i<12;i++)
                {
                    var q=Rot(Z,i*30+3*Sin(time+i));
                    var a=heart+q.Apply(Y*22);
                    LimbAt(a,q*Rot(X,-44+Sin(time+i)*8),1,new Vector3(28,48,25),g.HeartSilent?0x393451u:0x935aaeu);
                }
                for(int i=0;i<3;i++)Circle(heart,Quaternion.Identity,15+i*2+Sin(time+i),g.HeartSilent?0x1e1a41u:0x724178u);
            }
            for(int wing=0;wing<2;wing++)
            {
                var chamber=Level.Choirs[wing];
                if(Distance(chamber,pos)>116)continue;
                uint tone=(g.Profile.ChoirMask&(1<<wing))!=0?0x23514eu:wing==0?0xb14834u:0x814ca4u;
                // Ribbed blind end of each nest has a spiral crown, distinct from the open exits.
                var socket=chamber+Z*(wing==0?27:40);
                for(int n=0;n<10;n++)
                {
                    var q=Rot(Z,n*36+time*3);
                    LimbAt(socket+q.Apply(Y*17),q*Rot(X,-22+Sin(time+n)*7),wing==0?0:1,new Vector3(14,26,14),tone);
                }
                Circle(socket,Quaternion.Identity,14+Sin(time),tone);
            }
            if(!g.InCombat)
            {
                if(g.HeartSilent && g.BreakTicks<260)
                {
                    float t=g.BreakTicks/260f;
                    var at=g.Regent.Pos;
                    var q=Face(pos-at);
                    Dot(at,q,9*(1-t),9*(1-t),9*(1-t),0xffe7bd);
                    for(int j=0;j<12;j++)
                    {
                        var spin=q*Rot(Z,j*30+t*45);
                        LimbAt(at+spin.Apply(Y*(12+31*t)),spin*Rot(X,264*t),2,new Vector3(18-14*t),0xff894c);
                    }
                    if(t<.6f)Circle(at,q,15+52*t,0xc061e1);
                }
                return;
            }
            var main=g.Regent??g.Guardian;
            if(!main.Alive || Distance(pos,main.Pos)>155)return;
            foreach(var body in g.Targets)
            {
                if(!body.Alive)continue;
                var at=body.Pos;
                var face=Face(pos-at);
                uint tint=body.Flash>0?0xfffcf2u:g.Warning?0xff492bu:0xffb860u;
                if(body.Type==Actor.Reaper)
                {
                    var hunt=g.Ramming || g.Warning?Face(g.StrikeAxis):face;
                    hunt*=Rot(Z,13*Sin(time*3));
                    for(int i=0;i<2;i++)
                    {
                        var hinge=hunt*Rot(Z,i*180+76);
                        LimbAt(at+hinge.Apply(Y*1.45f),hinge*Rot(X,8+g.Wind*24),0,new Vector3(6.4f,6.4f,4.2f),tint);
                        LimbAt(at+hinge.Apply(Y*1.15f),hinge*Rot(Z,63)*Rot(X,-47),0,new Vector3(3),0xe6494c);
                    }
                    Eye(at,hunt,2.9f,tint,.61f+g.Wind*.39f);
                }
                if(body.Type==Actor.Weaver)
                {
                    for(int i=0;i<8;i++)
                    {
                        var q=face*Rot(Z,time*18+i*45);
                        var joint=q*Rot(X,-28+Sin(time*3+i*2)*18+46*g.Wind);
                        LimbAt(at+q.Apply(Y*2),joint,1,new Vector3(8.5f,7.7f,6.3f),i%2==0?tint:0xe770ffu);
                    }
                    Eye(at,face,3.4f,body.Flash>0 || g.Warning?tint:0xfb80ffu,1);
                    Circle(at,face,4+.35f*Sin(time*3),tint);
                }
                if(body.Type==Actor.Mirror)
                {
                    var gem=face*Rot(Z,time*44);
                    v.Mesh("offset-gem",at,gem,new Vector3(3.85f));
                    v.Mesh("offset-wire",at,gem,new Vector3(3.85f),body.Flash>0?0xffffffu:0xffa524u);
                    Dot(at+face.Apply(Z*2.3f),face,1.1f,1.1f,1.1f,0xfff6a6);
                    Circle(at,face,4.6f+.27f*Sin(time*3),0xffb447);
                    Line(at,g.Regent.Pos,.117f,0xff9246);
                }
                if(body.Type!=Actor.Regent)continue;
                bool closed=g.Reflectors>0;
                uint edge=body.Flash>0?0xffffffu:g.Warning?0xff674au:closed?0xac73ffu:g.Frenzy?0xff5283u:0x58f3dau;
                float pulse=Sin(time*(g.Frenzy?4:1.9f));
                for(int i=0;i<10;i++)
                {
                    var fan=face*Rot(Z,i*36+time*(g.Frenzy?15:6));
                    var pivot=at+fan.Apply(Y*8-Z*2);
                    LimbAt(pivot,fan*Rot(X,closed?34+7*pulse:-9+9*pulse),2,new Vector3(20,15,17),edge);
                    var inner=face*Rot(Z,i*36+18-time*11);
                    LimbAt(at+inner.Apply(Y*7),inner*Rot(X,closed?113:38+g.Wind*20),0,new Vector3(7,8,6),tint);
                }
                Eye(at,face,11,edge,closed?.24f:1);
                if(closed)
                {
                    Circle(at,face,13,0x9651fd);
                    Circle(at,face*Rot(Y,Sin(time*2)*53),14,0x7742de);
                }
            }
            if(g.Warning || g.Ramming)
            {
                var c=g.Ramming?0xff341du:0xff693cu;
                Vector3 a=g.OriginShot;
                float range=g.Map.Ray(a,g.StrikeAxis,119);
                var b=a+g.StrikeAxis*range;
                Line(a,b,.045f+g.Wind*.037f,c);
                Circle(a,Face(g.StrikeAxis),main.Radius*(1.2f+1.17f*(1-g.Wind)),c);
            }
        }
    }
}

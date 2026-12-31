using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Stage
    {
        static readonly Quaternion I=Quaternion.Identity;
        // An actual machine bay. The ship is the identity's current carrier.
        public static List<Geometry> BayGeometry()
        {
            var shell=new Geometry();
            var lamp=new Geometry{Glow=true};
            var plates=new Geometry{Texture="steel-panels-dark"};
            var axis=Z*19;
            for(int i=-6;i<=6;i++)
            {
                float m=i*3.3f;
                plates.Panel(new Vector3(m,0,29),X*1.64f,-Y*12,0x49617a);
                for(int j=0;j<4;j++)
                {
                    Vector3 floor=new Vector3(m,-3.9f,j*8+4);
                    plates.Panel(floor,X*1.62f,-Z*3.96f,0x50627a);
                    plates.Panel(floor+Y*11,X*1.62f,Z*3.96f,0x313a53);
                    shell.Rod(floor-X*1.63f-Z*4,floor-X*1.63f+Z*4,.1f,0x61758c);
                    if(Abs(i)%2==1)lamp.Rod(floor+Y*.1f-Z*3.6f,floor+Y*.1f+Z*2,.032f,0x78cdc8);
                }
                shell.Rod(X*m-Y*4+Z*28,X*m+Y*11+Z*28,.42f,0x283b55,8);
                lamp.Rod(X*m-Y*2+Z*27.54f,X*m+Y*6+Z*27.54f,.042f,i%2==0?0x517ea9u:0x8edcfeu);
            }
            for(int j=0;j<18;j++)
            {
                float y=-4+j*.64f;
                shell.Ring(axis+Y*y,Y,1.63f+(j%4)*.12f,.19f,0x364a62,24);
                lamp.Ring(axis+Y*(y+.21f),Y,1.71f,.031f,j%4==0?0xffaf58u:0x55cef8u,24);
            }
            shell.Rod(axis-Y*4,axis+Y*9,1.25f,0x1b2c48,18);
            for(int i=0;i<12;i++)
            {
                Vector3 d=Rot(Y,i*30).Apply(X);
                shell.Rod(axis+d*2-Y*4,axis+d*2.46f+Y*7,.11f,0x728497,7);
                lamp.Rod(axis+d*1.33f-Y*4,axis+d*1.33f+Y*7,.082f,0x3ea5f3);
                var a=axis+d*1.82f+Y*3.76f;
                for(int j=1;j<=8;j++)
                {
                    float t=j/8f;
                    Vector3 b=axis+d*(1.82f+6*t)+Y*(3.76f-7*t*(1-t)+t*1.8f);
                    shell.Rod(a,b,.122f,0x263950);
                    lamp.Rod(a-Y*.131f,b-Y*.131f,.019f,i%2==0?0x4dc4d5u:0xff9740u);
                    a=b;
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int row=0;row<2;row++)
                {
                    var stand=Z*(15+row*7)+X*(side*(5+row*3))+Y*(row*3-1.2f);
                    shell.Rod(stand+Y*1.6f,stand+Y*8,.28f,0x536478,8);
                    shell.Rod(stand+Y*2,stand+Y*1.13f,.46f,0x9eb2c5,8,.21f);
                    lamp.Ring(stand+Y*1.73f,Y,.46f,.039f,0xffb951);
                    for(int arm=-1;arm<=1;arm+=2)
                    {
                        Vector3 pivot=stand+Y*1.3f,elbow=pivot+X*(1.51f*arm)-Y*.57f;
                        shell.Rod(pivot,elbow,.136f,0x617087);
                        shell.Rod(elbow,stand+X*(arm*1.22f),.102f,0x96a0aa);
                    }
                }
                for(int j=0;j<6;j++)
                {
                    Vector3 foot=X*(side*11)-Y*4+Z*(6+4*j);
                    shell.Rod(foot,foot+Y*12,.56f,0x42516a,8);
                    lamp.Rod(foot-X*side*.6f+Y,foot-X*side*.6f+Y*8,.052f,0x77b9cf);
                }
            }
            Vector3 pad=Z*11-Y*1.96f;
            shell.Rod(pad-Y*2,pad,4.15f,0x23334b,48,3.52f);
            for(int i=0;i<6;i++)
            {
                float r=2.39f+i*.23f;
                shell.Ring(pad,Y,r,.118f,0x435168,48);
                if(i%2==0)lamp.Ring(pad+Y*.094f,Y,r,.024f,i==4?0xffb34bu:0x39d2dfu,48);
            }
            return new List<Geometry>{plates,shell,lamp};
        }
        static void Hangar(Session s,IStage view)
        {
            // In the close-up, move the lift clear of the large engine bells during a roll.
            view.Mesh("bay",s.Inspect?-Y*3.6f:Vector3.Zero,I,Vector3.One,s.Inspect?0x233653u:0x7887a4u);
            float t=s.Clock;
            // Re-use the selected material on the cold mirrors to bound memory on integrated GPUs.
            if(!s.Inspect)for(int i=-1;i<=1;i+=2)
            {
                for(int j=0;j<2;j++)
                {
                    var dock=Z*(15+j*7)+X*(i*(5+j*3))+Y*(j*3-1.2f);
                    if(s.Hull.Key=="Striker")
                    {
                        var mirror=Rot(Y,152*i);
                        view.Mesh("armour",dock,mirror,new Vector3(.48f),0x51657a);
                        view.Mesh("visor",dock,mirror,new Vector3(.48f),0x51657a);
                    }
                    else view.Mesh(s.Hull.Key,dock,Rot(Y,152*i)*ArtRotation(s.Hull),new Vector3(.48f),0x51657a);
                }
            }
            // Keep the carrier above its cradle, in front of the column, even on a tall display.
            float scale=s.Inspect?s.Zoom*(s.Index==4?1.42f:1.47f):s.Zoom*720f/s.Height;
            var rotation=Rot(X,s.Pitch)*Rot(Y,s.Angle)*Rot(Z,-3);
            var center=Z*11.7f+Y*((s.Inspect?-.035f:.08f)+.047f*Sin(t*1.5f));
            if(s.BayShell!=0)RecoveryModel(view,s.BayShell,center,rotation,1.35f*scale);
            else Airframe(view,s.Hull,center,rotation,scale,t,s.Inspect?.72f:.32f);
            if(s.Inspect)return;
            for(int j=0;j<4;j++)
            {
                var dir=Rot(Y,t*21+90*j).Apply(X);
                view.Mesh("orb",Z*11-Y*1.79f+dir*3.31f,I,new Vector3(.07f),s.Hull.Tint);
            }
        }
        static void Devices(Sortie s,IStage v)
        {
            float t=s.Time;
            var p=s.P;
            void Beam(Vector3 a,Vector3 b,float w,uint c)=>v.Mesh("orb",(a+b)/2,Face(b-a),new Vector3(w,w,Distance(a,b)*.53f),c);
            void Ring(Vector3 a,Quaternion q,float r,uint c)=>v.Mesh("ring",a,q,new Vector3(r),c);
            void Orb(Vector3 a,float size,uint c)=>v.Mesh("orb",a,I,new Vector3(size),c);
            if(s.Racing)
            {
                for(int i=0;i<s.Map.Gates.Count;i++)
                {
                    Vector3 a=s.Map.Gates[i], n=s.Map.Directions[i];
                    if(Distance(p.Pos,a)>155)continue;
                    uint c=i<s.Gate?0x32566cu:i==s.Gate?0x63ffe1u:0xd18441u;
                    var q=Face(n);
                    Ring(a,q,7.95f,c);Ring(a+n*.84f,q,8.35f,c);
                    for(int j=0;j<4;j++)
                    {
                        var d=q.Apply(Rot(Z,90*j).Apply(X));
                        Beam(a+d*8.35f-n*2.7f,a+d*7.13f,.17f,c);
                    }
                }
                return;
            }
            if(s.Free && Distance(p.Pos,s.Goal)<120)
            {
                Ring(s.Goal,Rot(Y,t*22),5,0x7cfef5);
                Ring(s.Goal,Rot(X,55)*Rot(Y,-t*17),4.2f,0x65bfee);
            }
            if(s.Kind!=Activity.Campaign && !s.Drill && !s.Escorting)return;
            var state=s.Profile;
            bool hollow=s.Map.World==Region.Hollow;
            Vector3 portal=hollow?Level.Origin:Level.Portal;
            if(Distance(p.Pos,portal)<136)
            {
                var q=hollow?I:Rot(Y,90);
                bool open=s.Drill || s.Escorting || state.Gateway;
                uint c=open?0xb385ffu:0x6a6077u;
                Ring(portal,q,8.7f,c);Ring(portal+q.Apply(Z),q,8.1f,c);
                for(int j=0;j<8;j++)
                {
                    Vector3 d=q.Apply(Rot(Z,j*45+t*(open?26:0)).Apply(X));
                    Beam(portal+d*8.2f,portal+d*10,.46f,c);
                    if(open)Orb(portal+d*(5.9f+Sin(3*t+j)*.5f),.19f,0xeee4ff);
                }
            }
            if(s.Drill)return;
            if(s.Escorting)
            {
                if(s.Leg==EscortLeg.Mine && Distance(p.Pos,Level.Mine)<140)
                {
                    Ring(Level.Mine,Rot(Y,t*25),6.5f,0xae8aff);
                    Ring(Level.Mine,Rot(X,90),7.9f,0x6effdb);
                    for(int j=-1;j<=1;j++)
                        v.Mesh("orb",Level.Mine+X*(j*1.25f),Rot(Z,j*-24),new Vector3(.75f,2.7f-Abs(j),.75f),0xbd8dff);
                }
                if(!hollow && Distance(p.Pos,Level.Genesis)<150)
                {
                    Ring(Level.Genesis,Rot(Y,90),8,0x72ffcc);
                    for(int j=0;j<3;j++)
                    {
                        var axis=Rot(X,120*j+t*30);
                        var here=Level.Genesis+axis.Apply(Y*10);
                        Beam(here-X*8,here+X*8,.45f,0x7095df);
                        Ring(here,Rot(Y,90),1.9f,0x63ffd5);
                    }
                    Ring(Level.Genesis+X*8,Rot(Y,90),10,0x428ace);
                }
                return;
            }
            if(!hollow)
            {
                Ring(Level.Origin,I,8.45f,0x35f2cb);
                Ring(Level.Origin-Z*1.5f,I,7.94f,0x58f5cc);
                Ring(Level.Receiver,Rot(Y,t*36),5.95f,state.Drive?0x53f2cdu:0xffb15bu);
                if(Distance(p.Pos,Level.Foundry)<140)
                {
                    for(int k=0;k<3;k++)
                        Ring(Level.Foundry+Y*(k-1)*3,Rot(X,90),8+Sin(t+k),state.Lift?0x65ffdau:0xffac47u);
                }
                if(Distance(p.Pos,Level.Genesis)<150)
                {
                    var here=Level.Genesis;
                    Ring(here,I,9.6f,0x92caff);
                    for(int i=0;i<3;i++)
                    {
                        var rot=Rot(X,60*i)*Rot(Y,27*t+65*i);
                        Ring(here,rot,7.1f+i*.46f,state.Child!=0?0x58f5b8u:0x5d93c2u);
                    }
                    if(state.Child!=0)
                        Airframe(v,Hull.All[0],here,Rot(Y,t*24),1.3f,t,0,0xd3fdff);
                    else Orb(here,1.45f+.18f*Sin(t*2),0xc3f5ff);
                }
            }
            if(s.Profile.Returning==0 && s.Hold==0 && (hollow || s.Job<2))
            {
                var crate=hollow?s.Deposit:Level.Freight;
                uint tint=s.Secured?0xff7043u:hollow?0xe082ffu:0xffb54eu;
                if(s.Secured)for(int i=0;i<3;i++)Ring(crate,Rot(Y,t*38+i*60),6,0xff694a);
                Ring(crate,Rot(Y,45*t),4.6f,tint);
                v.Mesh("orb",crate,Rot(Y,t*34),new Vector3(1.9f,2.6f,1.9f),tint);
                Ring(crate,Rot(Z,t*64),4,0xffefa8);
            }
            if(s.Repairing>0)
                for(int i=0;i<5;i++)Orb(p.Pos+p.Rotation.Apply(Rot(Z,i*72+t*170).Apply(X*2)+Z*Sin(t*6+i)),.15f,0x72ff9a);
        }
    }
}

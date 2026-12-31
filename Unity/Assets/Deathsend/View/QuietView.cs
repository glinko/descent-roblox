using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Stage
    {
        static void InsideSilence(Sortie g,IStage v)
        {
            var p=g.P;
            float t=g.Time;
            void Rod(Vector3 a,Vector3 b,float w,uint color)
            {
                if(Distance(a,b)>.001f)v.Mesh("orb",(a+b)/2,Face(b-a),new Vector3(w,w,Distance(a,b)*.54f),color);
            }
            void Ring(Vector3 a,Quaternion q,float r,uint c)=>v.Mesh("ring",a,q,new Vector3(r),c);
            if(g.PingAge<4.5f && Distance(g.Buoy,p.Pos)>4)
            {
                var pivot=g.Buoy;
                var rot=Rot(Y,t*78)*Rot(X,t*54);
                v.Mesh("offset-gem",pivot,rot,new Vector3(.58f));
                v.Mesh("offset-wire",pivot,rot,new Vector3(.61f),0x43ffe8);
                Ring(pivot,rot,1.2f,0x50caff);
                Ring(pivot,rot*Rot(X,90),1.9f,0x3087ce);
            }
            // Coloured sockets at the two ends of the shaft remain legible after the echo dies.
            for(int k=0;k<2;k++)
            {
                var start=k==0?Vector3.Zero:Level.ReturnArch;
                if(Distance(start,p.Pos)>170)continue;
                var down=start-Y*29;
                var axis=Rot(X,90);
                Ring(down,axis,9.7f,0x197eab);
                Ring(down-Y*3,axis,9.55f,0x50efe0);
                Ring(start+Z*(k==0?29:-29),Quaternion.Identity,9.8f,0xb45726);
                for(int j=-1;j<=1;j+=2)
                {
                    var tip=start+j*X*6-Y*(k==0?19:12);
                    var stem=Y*(k==0?5:-5);
                    Rod(tip+stem+Z*2,tip,.19f,0x37dad5);
                    Rod(tip+stem-Z*2,tip,.19f,0x37dad5);
                }
            }
            var drone=g.Watch;
            if(drone?.Alive==true && Distance(drone.Pos,p.Pos)<165)
            {
                var a=drone.Pos;
                var q=Face(g.WatchCharging?g.WatchRay:p.Pos-a);
                uint color=drone.Flash>0?0xfff6aau:g.WatchCharging?0xff4022u:g.Tracking?0xff931au:0xb472ecu;
                v.Mesh("iris-shell",a,q,new Vector3(2.6f,2.6f,1.4f),0x633456);
                v.Mesh("cornea",a+q.Apply(Z*1.1f),q,new Vector3(1.8f,1.8f,.98f),color);
                Ring(a+q.Apply(Z*1.6f),q,2.12f,color);
                for(int j=0;j<3;j++)
                {
                    var spin=q*Rot(Z,t*37+j*120);
                    var root=a+spin.Apply(Y*1.8f);
                    var wing=spin*Rot(X,Sin(t*3)*8-21+g.WatchCharge*35);
                    var size=new Vector3(4,4.5f,4);
                    v.Mesh(Limb(2),root,wing,size);
                    v.Mesh(Vein(2),root,wing,size,color);
                }
                if(g.WatchCharging)
                {
                    var dir=g.WatchRay;
                    var end=a+dir*g.Map.Ray(a,dir,110);
                    Rod(a,end,.038f+.085f*g.WatchCharge,0xff4516);
                    Ring(a+dir*2.1f,q,4-3.5f*g.WatchCharge,0xff9c3b);
                }
            }
            if(p.Pos.Z<224)return;
            if(g.CopyVisible)
            {
                var at=g.CopyPosition;
                var q=g.CopyRotation;
                float power=g.BreakingAway?Sat(g.BreakAge):Sat(g.ReflectionPose.Velocity.Length()/p.Ship.Speed);
                float size=3.32f*Sat((g.ReflectionPose.Pos.Z-379)/8)*Sat((2.75f-g.BreakAge)*6);
                if(size>.01f)
                {
                    Airframe(v,p.Ship,at,q,size,t-3,power,0xfffaff);
                    for(int j=-1;j<=1;j+=2)
                    {
                        var start=at+q.Apply((X*j-Z*1.84f)*size);
                        if(power>.05f)Rod(start,start-q.Apply(Z)*(power*9),.36f,0xca91ff);
                    }
                    if(!g.BreakingAway)
                    {
                        var measure=at+Z*3;
                        for(int i=0;i<4;i++)
                        {
                            var a=Rot(Z,i*90+15*t);
                            Rod(measure+a.Apply(X*12),measure+a.Apply(X*14),.16f,0xd2bdff);
                        }
                    }
                }
            }
            if(g.BreakingAway && g.BreakAge<4)
            {
                float d=Sat((g.BreakAge-2.4f)/1.55f);
                Ring(Sortie.FarGate,Rot(Y,76),1+24*d,0xd675d9);
            }
            if(g.ParcelReady)
            {
                var a=Level.CasePoint;
                var q=Rot(Y,t*24)*Rot(Z,14);
                v.Mesh("offset-gem",a,q,new Vector3(1.6f,1.32f,1.32f));
                v.Mesh("offset-wire",a,q,new Vector3(1.64f,1.35f,1.35f),0xffb031);
                Ring(a,Rot(Y,t*55),2.38f,0xffbf61);
                Ring(a,Rot(X,66),2.76f,0x9059ff);
            }
        }
    }
}

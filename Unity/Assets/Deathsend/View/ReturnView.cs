using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Geometry
    {
        // The four curved impeller vanes share a single moving mesh and a second emissive pass.
        public static Geometry Impeller(bool light)
        {
            var mesh=new Geometry{Glow=light};
            for(int i=0;i<4;i++)
            {
                var d=Rot(Z,i*90).Apply(X);var u=Vector3.Cross(Z,d);
                var a=d*5.6f;var b=d*9.64f;
                if(light)
                {
                    mesh.Rod(a-Z*.61f,b-Z*.61f,.1f,0xffb354,5);
                    mesh.Rod(a-u*.86f,a+u*.86f,.16f,0xff6440);
                    continue;
                }
                for(int side=-1;side<=1;side+=2)
                    mesh.Panel((a+b)/2+Z*(side*.49f),d*2.02f,(u+Z*.28f)*(.84f*side),side<0?0xa7b4c5u:0x36516cu);
                mesh.Rod(b,a,.9f,0x536380,8,.76f);
            }
            if(!light)mesh.Ring(Vector3.Zero,Z,9.52f,.4f,0x38415c,24);
            return mesh;
        }
        internal static void ServiceWorks(List<Geometry> list)
        {
            var beam=new Geometry();var glow=new Geometry{Glow=true};
            list.Add(beam);list.Add(glow);
            foreach(var unit in Sortie.Plant427)
            {
                var p=unit.Center;
                beam.Ring(p,Z,9.7f,.51f,0x324359,20);
                for(int i=0;i<8;i++)
                {
                    var d=Rot(Z,45*i).Apply(X);
                    beam.Rod(p+d*9.86f-Z*2,p+d*9.86f+Z*2,.6f,0x283542);
                    glow.Rod(p+d*9.33f-Z*2,p+d*9.33f-Z*.65f,.14f,0xf5b150,4);
                }
            }
            var at=Level.Vault427;
            for(int side=-1;side<=1;side+=2)
            {
                for(int row=-1;row<=1;row+=2)
                {
                    var start=at+X*(43*side)+Y*(14*row);
                    beam.Rod(start-Z*66,start+Z*67,1.6f,0x334965);
                    glow.Rod(start-X*(1.7f*side)-Z*66,start-X*(1.7f*side)+Z*67,.15f,0x5188bd);
                    for(int j=0;j<6;j++)
                    {
                        var dock=start+Z*(20*j-52);
                        beam.Rod(dock,dock+X*(25*side),1.25f,0x53607a);
                        beam.Ring(dock,X,6,.44f,0x56607c,12);
                        glow.Ring(dock-X*(side*.48f),X,5.96f,.1f,0x5999bc,12);
                        beam.Rod(dock,dock-X*(4*side),.7f,0x8d9aad);
                    }
                }
                for(int j=0;j<6;j++)
                {
                    var foot=at+X*(47*side)+Z*(20*j-52);
                    beam.Rod(foot-Y*49,foot+Y*49,1,0x354560);
                    glow.Rod(foot-X*(1.1f*side)-Y*49,foot-X*(1.1f*side)+Y*49,.14f,0x345b8d,4);
                }
            }
            for(int k=0;k<4;k++)
            {
                beam.Ring(at+Z*(78+k*3),Z,14+k*6,.95f,0x354764,24);
                glow.Ring(at+Z*(77+k*3),Z,14+k*6,.24f,k==0?0xffb652u:0xb996ffu,24);
            }
        }
    }

    public static partial class Stage
    {
        static void ReturnFlight(Session s,IStage v)
        {
            var g=s.Game;
            var p=g.P;
            float t=g.Time;
            void Halo(Vector3 pos,Quaternion q,float r,uint color)=>v.Mesh("ring",pos,q,new Vector3(r),color);
            void Ray(Vector3 a,Vector3 b,float size,uint tint)
            {
                if(Distance(a,b)>.01f)v.Mesh("orb",(a+b)*.5f,Face(b-a),new Vector3(size,size,Distance(a,b)*.51f),tint);
            }
            var origin=Quaternion.Identity;
            void Barrier(Vector3 center,Quaternion q,bool closed)
            {
                if(Distance(p.Pos,center)>146)return;
                Halo(center,q,9.53f,closed?0xf64a30u:0x2cefd9u);
                if(!closed)return;
                for(int k=-4;k<=4;k++)
                {
                    var a=center+q.Apply(Y*(k*2.14f));
                    Ray(a-q.Apply(X*9.84f),a+q.Apply(X*9.84f),.13f,0xfa3e26);
                }
            }
            Barrier(Level.Transfer+Z*33,origin,g.StoryPoint==0);
            Barrier(Level.Clutch-Y*48,Rot(X,90),!g.ReturnKey);
            Barrier(Level.At(0,6,102)+Z*56,origin,!g.AtReader);
            foreach(var unit in Sortie.Plant427)
            {
                var c=unit.Center;
                if(Distance(c,p.Pos)>175)continue;
                var q=Rot(Z,unit.Angle(t));
                float r=unit.Opening(t);
                uint light=r>Pilot.Radius?0x5dfce9u:0xff502du;
                if(unit.Kind==Mechanism.Rotor)
                {
                    v.Mesh("service-fan",c,q,Vector3.One);
                    v.Mesh("impeller-lit",c,q,Vector3.One);
                    Halo(c-Z*1.2f,origin,5.46f,0x25bfce);
                }
                else if(unit.Kind==Mechanism.Curtain)Barrier(c,q:origin,closed:r<3);
                else
                {
                    Halo(c,origin,9.5f,light);
                    for(int j=0;j<12;j++)
                    {
                        var d=q.Apply(Rot(Z,j*30).Apply(X));
                        Ray(c+d*r,c+d*10.6f,.27f,light);
                        v.Mesh("orb",c+d*((r+10.6f)*.5f),Face(d),new Vector3(1.35f,1.35f,(10.6f-r)*.52f),0x374c6b);
                        Ray(c+d*r-Z*.99f,c+d*(r+1.2f)-Z*.99f,.28f,light);
                    }
                }
            }
            var dest=g.Goal;
            if(Distance(p.Pos,dest)<148 && !g.ShowingRecord)
            {
                var q=Rot(Y,t*50)*Rot(X,31);
                v.Mesh("offset-gem",dest,q,new Vector3(1.44f));
                v.Mesh("offset-wire",dest,q,new Vector3(1.5f),0xff9d3b);
                Halo(dest,q,3.3f,0xffbc67);
                Halo(dest,Rot(Z,t*34),4.4f,0xffedab);
            }
            float gap=Distance(g.DoubleAt,s.Eye);
            if(gap<280 && gap>3 && (!g.ShowingRecord || g.SceneTime<10))
            {
                var q=g.DoublePose;
                var a=g.DoubleAt;
                Airframe(v,p.Ship,a,q,1,t-3,g.DoubleWaiting?0:1,0xd4acff);
                for(int j=-1;j<=1;j+=2)
                {
                    var u=a+q.Apply(X*(1.2f*j)-Z*2);
                    Ray(u,u-q.Apply(Z)*(g.DoubleWaiting?1:10),.23f,0xd287ff);
                }
                Halo(a,q,4+Sin(t*3)*.2f,0xb37bf9);
            }
            if(Distance(s.Eye,Level.Vault427)>194)return;
            for(int side=-1;side<=1;side+=2)
            for(int row=-1;row<=1;row+=2)
            for(int j=0;j<6;j++)
            {
                var berth=Level.Vault427+X*(36*side)+Y*(14*row)+Z*(j*20-52);
                v.Mesh(p.Ship.Key,berth,Rot(Y,-90*side)*ArtRotation(p.Ship),new Vector3(2.05f),0x90a1c0);
                float glow=1+Sin(t*2-j*.5f)*.2f;
                v.Mesh("orb",berth-X*side*6+Y*3,origin,new Vector3(.27f*glow),0xe6b0ff);
            }
            if(!g.ShowingRecord)return;
            var hub=Level.Vault427+Y*2;
            var attitude=Rot(Y,t*26)*Rot(Z,14);
            v.Mesh("offset-gem",hub,attitude,new Vector3(1.9f));
            v.Mesh("offset-wire",hub,attitude,new Vector3(2),0xffce75);
            for(int j=0;j<3;j++)Halo(hub,Rot(Y,t*28+j*60)*Rot(X,j*50),2.6f+.4f*j,0xd6a4ff);
        }
    }
}

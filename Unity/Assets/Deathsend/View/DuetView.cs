using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Stage
    {
        static void InsideDuet(Session s,IStage v)
        {
            var g=s.Game;
            var p=g.P;
            float t=g.Time;
            void LoopAt(Vector3 at,Quaternion q,float r,uint tone)=>v.Mesh("ring",at,q,new Vector3(r),tone);
            void Wire(Vector3 a,Vector3 b,float w,uint c)=>v.Mesh("orb",(a+b)/2,Face(b-a),new Vector3(w,w,Distance(a,b)/2),c);
            void Door(Vector3 c,Quaternion q,bool shut)
            {
                if(Distance(c,p.Pos)>155)return;
                LoopAt(c,q,9.8f,shut?0xff7b49u:0x6fffc9u);
                if(shut)for(int j=-4;j<=4;j++)
                    Wire(c+q.Apply(X*10+Y*(j*2)),c+q.Apply(-X*10+Y*(j*2)),.17f,0xd95443);
            }
            Door(Level.DuetKey+Z*56,Quaternion.Identity,g.StoryPoint<2);
            Door(Level.DuetHub+Z*56,Quaternion.Identity,g.StoryPoint<3);
            Door(Level.DuetPrison+Y*56,Rot(X,90),g.StoryPoint<5);
            for(int i=-1;i<=1;i+=2)
            {
                uint col=i==-1?0xc099ffu:0xffba6au;
                var pad=i==-1?Level.DuetPlate:Level.DuetKey;
                if(Distance(pad,p.Pos)<158)
                {
                    LoopAt(pad,Rot(X,90),9,col);
                    for(int j=0;j<6;j++)
                    {
                        var dir=Rot(Y,j*60+14*t).Apply(X);
                        Wire(pad+dir*12-Y*14,pad+dir*12+Y*14,.15f,col);
                        v.Mesh("offset-wire",pad+dir*12,Rot(Y,t*62),new Vector3(1,3,1),col);
                    }
                }
                for(int k=0;k<3;k++)
                    LoopAt(Level.DuetFork+X*(i*(32+6*k)),Rot(Y,90),9.55f,col);
            }
            if(g.StoryPoint==4)
            {
                for(int j=0;j<5;j++)
                {
                    var c=Level.DuetPrison+Y*(j*3-6);
                    v.Mesh("hairline",c,Rot(X,90),new Vector3(8+.36f*Sin(t*6+j)),g.SavingPilot?0x46afcfu:0xff4f83u);
                }
                if(g.SavingPilot)Wire(g.Friend,Level.DuetPrison+Y*5,.15f,0xb4fff7);
            }
            if(Distance(p.Pos,g.Goal)<145 && g.StoryPoint!=4)
            {
                var c=g.Goal;
                var a=Rot(Y,37*t)*Rot(X,25);
                v.Mesh("offset-gem",c,a,new Vector3(1.9f));
                v.Mesh("offset-wire",c,a,new Vector3(2),0xf6c26c);
                for(int i=0;i<3;i++)LoopAt(c,a*Rot(X,60*i),4.7f,0xc194ff);
            }
            if(g.WingPing && Distance(g.WingPoint,p.Pos)<210)
                LoopAt(g.WingPoint,Rot(Y,90),1+8*((t*1.4f)%1),0x65efd7);
        }
    }
}

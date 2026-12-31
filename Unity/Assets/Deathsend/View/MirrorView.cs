using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;
namespace Deathsend
{
    public static partial class Stage
    {
        static void MirrorRunFlight(Session s,IStage v)
        {
            var g=s.Game;
            uint col=g.Wrecked?0xff8947u:0x41cefau;
            foreach(var node in Level.Knots)
            {
                if(Distance(node,g.P.Pos)>150)continue;
                for(int i=-1;i<=1;i++)
                    v.Mesh("hairline",node+Z*3*i,Rot(Z,g.Time*22),new Vector3(8.9f),col);
                if(!g.Wrecked)continue;
                for(int i=0;i<10;i++)
                {
                    var q=Rot(Z,36*i);
                    var a=node+q.Apply(X)*(node==Level.Spindle?8.2f:18f)+Z*(6*Sin(i));
                    v.Mesh("shale",a,q*Rot(Y,g.Time*6+i),new Vector3(1.1f,2.4f,1.1f),0x954b37);
                }
            }
            var pad=Level.Dock-Y*25;
            for(int i=0;i<3;i++)v.Mesh("ring",pad+Y*i,Rot(X,90),new Vector3(13+i*3),col);
            if(g.Wrecked)for(int i=0;i<6;i++)
                v.Mesh("fin",pad+Y*4+X*(i*5-12),Rot(Z,i*17),new Vector3(3),0xa07765);
            if(g.Aligned)
            {
                var a=g.Goal;
                var q=Rot(Y,g.Time*61)*Rot(X,24);
                v.Mesh("offset-gem",a,q,new Vector3(2.6f));
                v.Mesh("offset-wire",a,q,new Vector3(2.73f),col);
                v.Mesh("ring",a,Rot(Y,-g.Time*45),new Vector3(4),0xfde4c3);
            }
            if(g.LensTime<.6f)
                v.Mesh("hairline",g.P.Pos+g.P.Forward*7,g.P.Rotation,new Vector3(1+23*g.LensTime),col);
        }
    }
    public static partial class Interface
    {
        static void MirrorRunHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            if(g.StoryPoint==0)return;
            float x=s.Width/2;
            ui.Rect(x-141,23,282,47,Ink,.94f);
            ui.Text(!g.LensClear?"СТЕНА В ДРУГОМ СЛОЕ":g.CanSlip?(g.Wrecked?"TAB   /   В СТАНЦИЮ":"TAB   /   В РУИНЫ"):"ЗАРЯД ЛИНЗЫ",x,36,16,g.LensClear?White:Red,.5f,true);
            ui.Rect(x-141,68,282*Sat(g.LensTime/.6f),3,g.Wrecked?Gold:Cyan);
        }
    }
}

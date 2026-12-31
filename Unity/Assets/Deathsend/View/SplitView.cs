using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;
namespace Deathsend
{
    public static partial class Stage
    {
        static void SplitFlight(Session s,IStage v)
        {
            var g=s.Game;var p=g.P;float time=g.Time;
            void Loop(Vector3 pos,Quaternion rot,float r,uint c)=>v.Mesh("ring",pos,rot,new Vector3(r),c);
            if(g.HasShadow)
            {
                var shadow=g.Shadow;
                if(Distance(shadow.Pos,p.Pos)>6 && Distance(shadow.Pos,p.Pos)<240)
                {
                    Airframe(v,p.Ship,shadow.Pos,shadow.Q,1,time-4,.46f,0xa490ef);
                    for(int i=0;i<3;i++)Loop(shadow.Pos-shadow.Q.Apply(Z)*(3+i),shadow.Q,.8f+.43f*i,0xb48dff);
                }
                if(g.StoryPoint==0 && Distance(p.Pos,Level.TimeWindow)<96)
                {
                    var a=g.Projection;
                    Airframe(v,p.Ship,a,shadow.Q,2.2f,time-4,.55f,0x8fafff);
                    Loop(a,Rot(Y,90),12,0x8ac9ff);
                }
            }
            if(g.Matching)
            {
                for(int j=0;j<2;j++)
                {
                    var center=j==0?g.FirstPad:g.SecondPad;
                    uint c=j==0?(g.FirstRecorded?0x70ffcau:0xb991ffu):0xffb347u;
                    var q=g.StoryPoint==0?Rot(Y,90):Rot(X,90);
                    for(int k=-1;k<=1;k++)Loop(center+q.Apply(Z)*3*k,q,8.2f,c);
                    v.Mesh("offset-wire",center,q*Rot(Z,time*60),new Vector3(2.6f),c);
                }
            }
            else
            {
                var portal=g.Goal;
                uint tint=g.PortalBlue || g.StoryPoint==4?0x69e9ffu:0xff9343u;
                var q=Rot(Z,time*53);
                for(int j=0;j<8;j++)
                {
                    Loop(portal,q*Rot(Z,45*j)*Rot(Y,31),12+j*.37f,tint);
                    v.Mesh("offset-gem",portal+(q*Rot(Z,45*j)).Apply(Y)*17,q,new Vector3(1.6f));
                }
                for(int j=0;j<6;j++)
                    Loop(portal+Z*j*2,q,10-j,tint);
            }
        }
    }
    public static partial class Interface
    {
        static void SplitHud(Session s,IOverlay ui)
        {
            var g=s.Game;float x=s.Width*.5f;
            if(g.StoryPoint==4)return;
            ui.Rect(x-162,26,324,53,Ink,.94f);
            if(g.AtWindow)
            {
                ui.Text("ОКНО    /    +4 С",x,39,17,White,.5f,true);
                ui.Rect(x-162,75,324*g.ReadingWindow/180f,4,Cyan);
                return;
            }
            if(g.Matching)
            {
                float k=g.FirstRecorded?g.GhostWait/4:g.HoldProgress;
                ui.Text(g.FirstRecorded?$"ЭХО     /     {g.GhostWait:F1} С":"ЗАПИСЬ    /    X    ТОРМОЗ",x,39,17,White,.5f,true);
                ui.Rect(x-162,75,k*324,4,g.FirstRecorded?Gold:0xb491ffu);
            }
            else ui.Text(g.InArchive?"ВЫХОД ИЗ ПЕТЛИ":(g.PortalBlue?"ВПЕРЁД":"ПЕТЛЯ")+"    /    "+g.ClockToShift+" С",x,40,17,g.PortalBlue?Cyan:Gold,.5f,true);
        }
    }
}

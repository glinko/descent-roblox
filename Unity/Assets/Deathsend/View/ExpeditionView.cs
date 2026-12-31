using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    public static partial class Interface
    {
        static void ExpeditionHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            float m=s.Width*.5f,h=s.Height;
            for(int i=0;i<2;i++)
            {
                var t=g.Device(i);
                if(t==Tool.None)continue;
                float x=m+(i==0?-306:108),y=h-77;
                int live=g.Working(t),cd=g.WaitKit(i);
                var col=live>0?Gold:cd>0?Muted:Cyan;
                ui.Rect(x,y,198,49,Ink,.95f);
                ui.Rect(x+8,y+8,26,28,col);
                ui.Text(((g.Partner?7:3)+i).ToString(),x+21,y+11,16,Ink,.5f,true);
                ui.Text(t==Tool.Snare?"Грав. ловушка":t==Tool.Ward?"Энергощит":t==Tool.Menders?"Дроны":Devices.Name(t),x+43,y+11,14,White,0,true);
                ui.Text(live>0&&t==Tool.Ward?$"+{g.FieldHP:F0}":cd>0?$"{Ceiling((live>0?live:cd)/120f)} с":"ОК",x+189,y+11,14,col,1,true);
                ui.Rect(x,y+46,198*(1-cd/(120f*Devices.Delay(t))),3,col);
            }
            if(g.Partner)
            {
                var a=g.Profile.Atlas;
                ui.Rect(25,h-222,279,34,Ink,.94f);
                ui.Text(g.WingId+"   /   "+g.WingTier,38,h-215,15,Cyan,0,true);
                ui.Text(g.FormationName+($"   {Distance(g.Friend,g.P.Pos):F0} м"),289,h-215,15,Gold,1,true);
            }
            void Tag(Vector3 point,string label,uint tint)
            {
                var xy=s.Pixel(point,out float depth);
                float x=xy.X,y=xy.Y;
                if(depth<2){x=x<m?100:s.Width-100;y=h*.5f;}
                x=Math.Clamp(x,102,s.Width-102);y=Math.Clamp(y,147,h-172);
                if(Abs(x-m)<75 && Abs(y-h*.5f)<48)y=h*.5f-67;
                ui.Rect(x-81,y-11,162,23,Ink,.86f);
                ui.Text(label+"  "+Round(Distance(g.P.Pos,point))+" м",x,y-9,14,tint,.5f,true);
            }
            if(g.Scanning)
                foreach(var foe in g.Targets)if(foe.Hostile && foe.Alive && g.Mapped(foe.Pos) && !g.Map.Visible(g.P.Pos,foe.Pos))
                    Tag(foe.Pos,"Сигнал",Red);
            foreach(var gate in g.Portals)
            {
                float range=Distance(gate.At,g.P.Pos);
                if(range>=12 && range<75 && Vector3.Dot(s.Forward,gate.At-s.Eye)>0 && g.Map.Visible(g.P.Pos,gate.At))
                    Tag(gate.At,gate.Live?gate.Name:"Нет связи",gate.Live?0xddbdffu:Muted);
            }
            foreach(var v in g.Map.Secrets)
            {
                if(g.Nearby==v)continue;
                if(g.Mapped(v.Cache)||g.Mapped(v.Mouth))Tag(v.Cache,v.Open?"Склад":v.Wreck?"Корпус":"Чертёж",v.Open?Cyan:Gold);
                else if(!v.Open && Distance(g.P.Pos,v.Cache)<48 && g.Map.Visible(g.P.Pos,v.Cache))Tag(v.Cache,"Тайник",Gold);
            }
            if(g.WingPing)foreach(var t in g.Targets)
                if(t.Alive && t.Hostile && Distance(t.Pos,g.WingPoint)<145 && !g.Map.Visible(g.P.Pos,t.Pos))Tag(t.Pos,"Контакт",Gold);
            if(g.SearchHint.Length>0 && g.ToastTime<=0)
            {
                ui.Rect(m-230,h-158,460,37,Ink,.93f);
                ui.Text(g.SearchHint,m,h-151,17,Gold,.5f,true);
            }
        }
    }
    public static partial class Stage
    {
        static void ExpeditionEffects(Session s,IStage v)
        {
            var g=s.Game;var pilot=g.P;
            float clock=g.Time;
            void Dot(Vector3 pt,float radius,uint color)=>v.Mesh("orb",pt,Quaternion.Identity,new Vector3(radius),color);
            void Halo(Vector3 pt,Quaternion q,float r,uint color)=>v.Mesh("ring",pt,q,new Vector3(r),color);
            foreach(var gate in g.Portals)
            {
                var at=gate.At;
                var q=g.Map.World==Region.Sector?Rot(Y,45):gate.To==Region.Hollow?Rot(Y,90):Quaternion.Identity;
                if(Distance(at,pilot.Pos)>128)continue;
                uint gateTint=gate.Live?0xbd93ffu:0x596782u;
                Halo(at,q,8.2f,gateTint);Halo(at+q.Apply(Z),q,7.5f,gateTint);
                for(int k=0;k<9;k++)
                {
                    var off=q.Apply(Rot(Z,k*40+clock*24).Apply(X));
                    Dot(at+off*8.32f,.44f,gateTint);
                    if(gate.Live)Dot(at+off*(3+Sin(clock*2+k*.7f)*3),.11f,0xeed1ff);
                }
            }
            foreach(var bay in g.Map.Secrets)
            {
                Vector3 normal=Unit(bay.Cache-bay.Mouth);
                if(Distance(pilot.Pos,bay.Mouth)<116)
                {
                    var q=Face(normal);
                    for(int i=0;i<3;i++)
                    {
                        float phase=(clock*.42f+i/3f)%1;
                        for(int side=-1;side<=1;side+=2)
                            Dot(bay.Mouth+normal*(10+phase*31)+q.Apply(X*side*8.9f),.18f+.17f*(1-phase),bay.Open?0x4c93a4u:0xffce67u);
                    }
                }
                if(Distance(pilot.Pos,bay.Cache)>104)continue;
                var center=bay.Cache+Y*Sin(clock)*.4f;var tilt=Rot(Y,clock*24)*Rot(X,22);
                uint accent=bay.Open?0x64f9ccu:0xffc079u;
                if(Distance(pilot.Pos,bay.Cache)>11)
                    for(int i=0;i<3;i++)v.Mesh("hairline",bay.Cache,Rot(Y,clock*13+i*60)*Rot(X,57),new Vector3(7+.3f*i),0x367785);
                if(bay.Open && Distance(pilot.Pos,bay.Cache)<10)center=bay.Cache+Y*6;
                if(bay.Wreck && !bay.Open)RecoveryModel(v,bay.Key/3+1,center,tilt,2.13f);
                else
                {
                    v.Mesh("orb",center,tilt,new Vector3(1.1f,1.8f,1.1f),accent);
                    Halo(center,tilt*Rot(X,90),2.2f,accent);
                    Halo(center,tilt,2.8f,0xcdefff);
                }
                for(int i=0;i<8;i++)Dot(center+Rot(Y,i*45+clock*17).Apply(X*5),.18f,accent);
            }
            if(g.Partner && Distance(g.Friend,s.Eye)>2 && Distance(g.Friend,pilot.Pos)<171)
            {
                var pos=g.Friend;var q=g.FriendPose;var a=g.Profile.Atlas;
                if(a.Body==0 || g.LoanWing)
                {
                    v.Mesh("courier",pos,q,new Vector3(.72f));v.Mesh("courier-light",pos,q,new Vector3(.72f));
                }
                else RecoveryModel(v,a.Body,pos,q,.91f);
                Dot(pos-q.Apply(Z*1.44f),.26f,0x69ffed);
                if(g.CarryingSample)
                {
                    var parcel=pos-q.Apply(Y*1.2f);Dot(parcel,.58f,0xffb753);
                    Halo(parcel,q*Rot(Y,clock*60),.79f,0xffe0bb);
                }
                if(g.WingFiring)
                {
                    var d=g.SalvoPoint-pos;
                    v.Mesh("orb",pos+d*.5f,Face(d),new Vector3(.09f,.09f,d.Length()*.5f),0x6dfff5);
                }
            }
            if(g.Snaring)
            {
                Dot(g.TrapCenter,.73f,0xd19aff);
                for(int i=0;i<3;i++)
                {
                    var q=Rot(Z,clock*31+i*60)*Rot(X,48);
                    Halo(g.TrapCenter,q,2.8f,0xd890ff);
                    for(int j=0;j<7;j++)
                        Dot(g.TrapCenter+q.Apply(Rot(Z,clock*140+j*51).Apply(X*g.TrapRange*(1-(j*.13f+clock*.32f)%1))),.15f,0xa879ef);
                }
            }
            if(s.Cockpit)return;
            if(g.Healing)
                for(int j=0;j<3;j++)Dot(pilot.Pos+pilot.Rotation.Apply(Rot(Z,clock*205+j*120).Apply(Y*3)),.18f,0x97ff6b);
            if(g.FieldHP>0 || g.Hidden)
                for(int i=0;i<2;i++)v.Mesh("hairline",pilot.Pos,pilot.Rotation*Rot(Z,clock*34+90*i)*Rot(X,63),
                    new Vector3(3.32f),g.Hidden?0x957dbdu:0x428faeu);
        }
    }
}

using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;
namespace Deathsend
{
    public sealed partial class Geometry
    {
        // A single batched hull and a signal layer for each ark. The underside
        // stays clear for the player's approach from either end of the shaft.
        public static Geometry Ark(bool lit)
        {
            var g=new Geometry{Glow=lit};
            const uint hull=0xa5aec3,spine=0x546281,steel=0x697690,white=0xffffff,bronze=0xc98e55;
            Vector3 at=Y*17;
            if(!lit)
            {
                g.Rod(at-X*18,at+X*18,1.8f,steel,8);
                g.Rod(at-Z*19,at+Z*17,3.6f,spine,10);
                g.Rod(at-Z*21,at-Z*14,1.2f,hull,10,4);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    g.Rod(at+X*(17*sign),at+Y*7+Z*7,1,bronze);
                    g.Rod(at+X*(9*sign)-Z*4,at+Y*6-Z*9,.75f,steel);
                    g.Rod(at+Y*5+X*(1.7f*sign),at+Y*7+Z*10+X*(1.7f*sign),1.75f,hull,6);
                }
            }
            for(int j=-2;j<=2;j++)
            {
                float len=16-Abs(j)*2;
                var p=Y*11+X*(j*7);
                if(!lit)
                {
                    g.Rod(p+Y*6,p,.98f,bronze,6);
                    g.Rod(p-Z*len,p+Z*len,2.9f,j%2==0?spine:steel,10);
                    g.Rod(p-Z*(len+3),p-Z*len,1.3f,hull,10,2.9f);
                    g.Rod(p+Z*len,p+Z*(len+3),2.9f,bronze,10,1.97f);
                    for(int k=-1;k<=1;k++)
                    {
                        var z=Z*k*len*.64f;
                        g.Rod(p+z-Z*len*.24f,p+z+Z*len*.24f,3.1f,hull,10);
                        g.Ring(p+z,Z,3.09f,.22f,steel,10);
                    }
                }
                else
                {
                    g.Ring(p+Z*(len+3),Z,1.77f,.32f,white,12);
                    g.Ring(p-Z*(len+3),Z,1.27f,.17f,white,12);
                    for(int k=-3;k<=3;k++)
                    {
                        var q=p+Z*(k*2.45f)-Y*3.1f;
                        g.Rod(q-X*.62f,q+X*.62f,.17f,white,4);
                    }
                }
            }
            return g;
        }
    }
    public static partial class Stage
    {
        static uint ColourOf(Ending e)=>e==Ending.Union?0x5cf2ffu:e==Ending.Freedom?0xffa354u:0xc493ffu;
        static void Outpost(Sortie g,IStage v)
        {
            var e=g.WorldAfter;var a=g.Map.Rebuilt;
            if(Distance(a,g.P.Pos)>208)return;
            for(int i=0;i<3;i++)
            {
                var q=Rot(Y,i*120+g.Time*14);
                v.Mesh("hairline",a+Y*(i*7-7),Rot(X,90),new Vector3(26),ColourOf(e));
                var p=a+q.Apply(Z*19);
                if(e==Ending.Legacy)RecoveryModel(v,i+1,p,q*Rot(Y,90),1.21f);
                else v.Mesh(e==Ending.Union?"welder":"bastion",p,q,new Vector3(3),ColourOf(e));
            }
        }
        static void FinaleFlight(Session s,IStage v)
        {
            var g=s.Game;var p=g.P;float t=g.Time,age=g.VisionAge;
            for(int i=0;i<2;i++)
            {
                var a=i==0?Level.ArkOne:Level.ArkTwo;
                if(Distance(a,p.Pos)>180)continue;
                uint c=g.StoryPoint>i?0x63fcd8u:0xf0ad4au;
                var dock=Rot(Y,i==0?24:-24);
                v.Mesh("ark",a,dock,Vector3.One);
                v.Mesh("ark-lit",a,dock,Vector3.One,c);
                v.Mesh("offset-wire",a,Rot(Y,t*52),new Vector3(3),c);
            }
            if(g.StoryPoint<2)return;
            var center=Level.Council;
            for(int j=0;j<3;j++)
            {
                var a=Level.Lines[j];var tone=ColourOf((Ending)(j+1));
                if(Distance(a,p.Pos)>190)continue;
                for(int k=0;k<6;k++)
                {
                    var q=Rot(Z,t*19+k*30)*Rot(X,12*k);
                    v.Mesh("hairline",a,q,new Vector3(5.5f+k*2.11f),tone);
                }
                v.Mesh("offset-gem",a,Rot(Y,t*57),new Vector3(3.1f));
                v.Mesh("offset-wire",a,Rot(Y,t*57),new Vector3(3.3f),tone);
            }
            uint light=ColourOf(g.ChoiceMade);
            if(Distance(p.Pos,center)>161)return;
            float k1=Sat(age/5);
            for(int i=0;i<18;i++)
            {
                var q=Rot(Y,i*20+t*16)*Rot(X,30*Sin(i*9+t*.55f));
                float r=g.ChoiceMade==Ending.Union?18-16.8f*k1:g.ChoiceMade==Ending.Freedom?18+37*k1:18;
                var at=center+q.Apply(Z*r);
                if(g.ChoiceMade==Ending.Legacy)at.Y+=(i%3-1)*13*k1;
                v.Mesh("offset-gem",at,q,new Vector3(1.21f));
                v.Mesh("offset-wire",at,q,new Vector3(1.32f),light);
                if(g.ChoiceMade==Ending.Legacy && age>3 && i%3==0)RecoveryModel(v,i%4==0?1:2,at+Y*2,q,1.21f);
            }
            for(int i=0;i<8;i++)v.Mesh("hairline",center,Rot(Z,i*22+t*15)*Rot(Y,63),new Vector3(9+i*.82f),light);
            if(g.FinaleScene)
            {
                float size=g.ChoiceMade==Ending.Union?8*k1:g.ChoiceMade==Ending.Freedom?1-k1:2.5f;
                if(size>.02f)v.Mesh("orb",center,Quaternion.Identity,new Vector3(size),light);
            }
        }
    }
    public static partial class Interface
    {
        static void FinaleHud(Session s,IOverlay ui)
        {
            var g=s.Game;if(g.StoryPoint<2)return;
            float x=s.Width*.5f;
            if(g.FinaleScene)
            {
                float age=g.VisionAge;
                ui.Rect(0,0,s.Width,92,Ink,.91f);ui.Rect(0,s.Height-130,s.Width,130,Ink,.94f);
                ui.Text("II    /    "+Sortie.FutureName(g.ChoiceMade).ToUpperInvariant(),x,33,24,White,.5f,true);
                string end=g.ChoiceMade==Ending.Union?"Мы стали одним разумом. У общего дока ждут ремонтные дроны.":
                    g.ChoiceMade==Ending.Freedom?"У каждого свой маршрут. В нижней ветви появились вольные пилоты.":
                    "Сеть перешла к Genesis. В верхнем доке вас ждёт новое поколение.";
                ui.Text(age<4?g.Response:end,x,s.Height-95,20,White,.5f);
                ui.Text(g.Rehearsal?"ПОВТОР    /    ВАШ МИР СОХРАНЁН":"ГЛАВА ПРОЙДЕНА    /    ДОСТУПНА СВОБОДНАЯ РАЗВЕДКА",x,s.Height-47,15,Cyan,.5f,true);
                return;
            }
            if(g.StoryPoint==3 && !g.AtDecision)return;
            float y=s.Height-288;
            ui.Rect(x-333,y,666,104,Ink,.94f);
            ui.Text(g.Confirming?(g.Rehearsal?"F    ПОСМОТРЕТЬ ЗАПИСЬ":"F    СОХРАНИТЬ РЕШЕНИЕ В ЭТОМ МИРЕ"):
                "TAB    /    "+Sortie.FutureName(g.ChoiceMade).ToUpperInvariant(),x,y+12,18,Gold,.5f,true);
            ui.Text(Sortie.Consequence(g.ChoiceMade),x,y+43,17,White,.5f);
            ui.Text(g.Confirming?"Tab    Изменить выбор":g.AtDecision?"F    Проверить передачу":"После выбора пролетите через цветную линию.",x,y+73,15,Cyan,.5f);
        }
    }
}

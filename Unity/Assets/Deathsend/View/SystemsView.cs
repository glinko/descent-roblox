using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    public static partial class Interface
    {
        static void SystemsHud(Session s,IOverlay ui)
        {
            var game=s.Game;
            uint tint=game.P.Ship.Tint;
            var spec=game.Spec;
            bool active=game.ActiveLeft>0,ready=game.Cooldown==0;
            float x=25,y=s.Height-182;
            ui.Rect(x,y,279,48,Ink,.92f);
            ui.Rect(x+12,y+10,27,26,ready?tint:0x1d3647);
            ui.Text("G",x+25,y+12,16,ready?Ink:White,.5f,true);
            ui.Text(spec.Name,x+51,y+13,15,White,0,true);
            string clock=ready?"ГОТОВО":$"{(active?game.ActiveLeft:game.Cooldown)/120f:F1} с";
            ui.Text(active && game.Misled?"УВЁЛ":clock,x+259,y+12,16,active?Gold:ready?tint:Muted,1,true);
            ui.Rect(x,y+45,279,3,0x243e50);
            ui.Rect(x,y+45,279*(active?game.Effect:1-game.Cooldown/(float)spec.Cooldown),3,active?Gold:tint);
            if(game.LoadedRun)
            {
                float right=s.Width-246;
                ui.Rect(right,112,220,60,Ink,.9f);
                ui.Text(game.Run.Bypass?"TAB    /    ОБХОД":"TAB    /    ПОДЪЁМНИК",right+110,120,15,White,.5f,true);
                ui.Text(game.Run.Alert?"ТРЕВОГА":game.Run.Bypass?"Тихий маршрут":"Впереди датчик",right+110,145,15,
                    game.Run.Alert?Red:game.Run.Bypass?Cyan:Gold,.5f,true);
            }
            if(game.EchoCount==0)return;
            float left=s.Width-310, top=s.Height-255;
            ui.Rect(left,top,285,120,Ink,.94f);
            ui.Text("ЭХО    /    СНИМОК",left+14,top+10,14,Cyan,0,true);
            ui.Text($"{game.Effect*3:F1} с",left+270,top+10,14,White,1,true);
            for(int i=0;i<game.EchoCount;i++)
            {
                var a=game.EchoAt(i);
                var q=s.Pixel(a.At,out float z);
                float dx=q.X-s.Width*.5f,dy=q.Y-s.Height*.5f;
                float radius=12+4*game.Effect;
                uint hue=Stage.Signal(a.Role);
                if(z>0 && q.X>80 && q.X<s.Width-80 && q.Y>190 && q.Y<s.Height-190 && dx*dx+dy*dy>42*42)
                    for(int k=0;k<4;k++)
                    {
                        float px=k<2?1:-1,py=(k&1)==0?1:-1;
                        float u=q.X+radius*px,v=q.Y+radius*py;
                        ui.Line(u,v,u-7*px,v,2,hue);
                        ui.Line(u,v,u,v-7*py,2,hue);
                    }
                if(i>=3)continue;
                var local=Quaternion.Inverse(game.P.Rotation).Apply(a.At-game.P.Pos);
                string side=local.Z<0?"сзади":Abs(local.X)+Abs(local.Y)<local.Z*.28f?"впереди":
                    Abs(local.X)>Abs(local.Y)?(local.X>0?"справа":"слева"):(local.Y>0?"сверху":"снизу");
                float row=top+38+i*25;
                ui.Rect(left+15,row+4,8,8,hue);
                ui.Text(a.Alien?IrisName(a.Kind):a.Role==GuardRole.Hunter?"Перехватчик":a.Role==GuardRole.Flanker?"Фланкер":"Страж",left+33,row,15,White);
                ui.Text(side,left+148,row,15,Muted);
                ui.Text($"{local.Length():F0} м",left+269,row,15,hue,1,true);
            }
        }
    }

    public static partial class Stage
    {
        static void Systems(Sortie game,IStage view,bool external)
        {
            var p=game.P;
            var q=p.Rotation;
            float time=game.Time;
            uint tint=p.Ship.Tint;
            void Line(Vector3 a,Vector3 b,float w,uint c)
            {
                if(Distance(a,b)>.001f)
                    view.Mesh("orb",(a+b)*.5f,Face(b-a),new Vector3(w,w,Distance(a,b)*.51f),c);
            }
            void Ring(Vector3 a,Quaternion rot,float size,uint c)=>view.Mesh("ring",a,rot,new Vector3(size),c);
            if(game.RunSite && Distance(p.Pos,Level.Sill)<150)
            {
                bool armed=game.LoadedRun && !game.Run.Alert;
                uint c=game.Run.Alert?0xff5337u:armed?0xffad4eu:0x49cde3u;
                var v=Level.Sill;
                Ring(v,I,9.6f,c);
                Ring(v+Z*2,I,9.5f,c);
                for(int i=0;i<8;i++)
                {
                    var spoke=Rot(Z,i*45).Apply(Y);
                    Line(v+spoke*9.2f,v+spoke*9.2f+Z*2,.24f,0xffefd5);
                }
                if(armed)
                {
                    float offset=Sin(time*2.25f)*8;
                    float half=Sqrt(81-offset*offset);
                    Line(v+Y*offset-X*half,v+Y*offset+X*half,.055f,0xff6d46);
                }
            }
            if(game.ActiveLeft==0)return;
            if(!external && (game.Using(Ability.Claws) || game.Using(Ability.Surge) || game.Using(Ability.Plates)))return;
            float rise=Sat((1-game.Effect)*9)*Sat(game.Effect*8);
            switch(p.Ship.System)
            {
                case Ability.Radar:
                    float elapsed=3*(1-game.Effect);
                    if(elapsed<1)
                        for(int i=0;i<3;i++)
                        {
                            float radius=(elapsed-i*.13f)*32;
                            if(radius>0)view.Mesh("scan-wave",game.Emission+p.Up*1.35f,q,new Vector3(radius),tint);
                        }
                    break;
                case Ability.Claws:
                    for(int i=-1;i<=1;i+=2)
                    {
                        var pivot=p.Pos+p.Right*(i*1.43f)-p.Forward*.14f;
                        var jaw=q*Rot(Y,i*(58-32*rise))*Rot(Z,i<0?180:0);
                        float reach=.45f+.55f*rise;
                        var size=new Vector3(1,1,reach);
                        view.Mesh("mandible",pivot,jaw,size);
                        view.Mesh("mandible-light",pivot,jaw,size);
                    }
                    break;
                case Ability.Surge:
                    for(int i=-1;i<=1;i+=2)
                    {
                        var pivot=p.Pos+p.Right*(i*1.45f)-p.Forward*.28f;
                        var wing=q*Rot(Y,i*(-32+31*rise))*Rot(Z,i<0?180:0);
                        view.Mesh("sweep",pivot,wing,Vector3.One);
                        view.Mesh("sweep-light",pivot,wing,Vector3.One);
                        var jet=pivot+wing.Apply(new Vector3(.3f,.08f,-1.87f));
                        view.Mesh("plume",jet,q,new Vector3(.157f,.157f,2.38f*rise+.01f),0x57ffff);
                    }
                    break;
                case Ability.Decoy:
                    var head=game.DecoyPoint;
                    var course=game.DecoyHeading;
                    var facing=Face(course);
                    float trail=Min(9,Distance(head,game.Emission));
                    for(int k=-1;k<=1;k++)
                    {
                        var fin=head+facing.Apply(X*k*1.05f)-course*(Abs(k)*1.3f);
                        Line(head,fin,.17f,0xeaffbb);
                        Line(fin,fin-course*trail,.09f,tint);
                    }
                    Ring(head-course*.74f,facing,1.3f+.3f*Sin(13*time),tint);
                    break;
                case Ability.Blink:
                    for(int i=0;i<6;i++)
                        Ring(Vector3.Lerp(game.Emission,p.Pos,i/6f),q,1+game.Effect*(1.25f+.28f*i),tint);
                    break;
                case Ability.Plates:
                    for(int i=0;i<6;i++)
                    {
                        var hinge=q*Rot(Z,i*60);
                        var mount=p.Pos+hinge.Apply(Y*(1.53f+rise*.95f))-p.Forward*.32f;
                        var tilt=hinge*Rot(X,17-12*rise);
                        view.Mesh("shield-leaf",mount,tilt,Vector3.One);
                        view.Mesh("shield-leaf-light",mount,tilt,Vector3.One);
                    }
                    break;
            }
        }
    }
}

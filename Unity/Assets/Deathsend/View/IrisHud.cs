using System;
using static System.MathF;
namespace Deathsend
{
    public static partial class Interface
    {
        static string IrisName(Actor type)=>type>=Actor.Dynamo?Sortie.PartName(type):type>=Actor.Stoker?Sortie.ForgeName(type):type==Actor.Watcher?"Дозорный":type==Actor.Reaper?"Жнец":type==Actor.Weaver?"Ткач":
            type==Actor.Mirror?"Зеркало":type==Actor.Regent?"Матка":"Ловец";
        static void IrisHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            float center=s.Width*.5f;
            if(!g.InCombat || g.IrisWriteFailed)
            {
                if(g.HeartSilent || g.IrisWriteFailed)
                {
                    ui.Rect(center-179,26,358,43,Ink,.91f);
                    ui.Text(g.IrisWriteFailed?"F    Повторить запись":"СИГНАЛ ПРЕРВАН",center,37,16,Gold,.5f,true);
                }
                else if(g.Time<6)
                {
                    ui.Rect(s.Width-246,112,220,32,Ink,.86f);
                    ui.Text(s.DimIris?"Y    /    ВЕРНУТЬ СВЕТ":"Y    /    ТИХИЙ СВЕТ",s.Width-136,119,15,Ice,.5f,true);
                }
                return;
            }
            var body=g.Regent??g.Guardian;
            bool boss=g.Regent!=null;
            uint heat=g.Warning?0xff8052u:g.Reflectors>0?0xc198ffu:Cyan;
            string title=boss?"МАТКА    /    "+(g.HeartPhase==1?"ПАНЦИРЬ":g.Frenzy?"ЯРОСТЬ":"СЕРДЦЕ"):
                (g.Choir==0?"ЖНЕЦ    /    ТАРАН":"ТКАЧ    /    СЕТЬ");
            float x=center-211;
            ui.Rect(x,24,422,78,Ink,.93f);
            ui.Rect(x,24,422,2,heat);
            ui.Text(title,x+15,34,16,heat,0,true);
            ui.Text($"{body.Hp:F0} / {body.MaxHp:F0}",x+406,34,16,White,1,true);
            ui.Rect(x+15,60,392,6,0x32485d);
            ui.Rect(x+15,60,392*body.Hp/body.MaxHp,6,heat);
            if(g.Warning)ui.Rect(x+15,68,392*g.Wind,2,White);
            string line=g.Warning?(g.Choir==0 && !boss?"Таран    /    Уходите с луча":g.Frenzy?"Двойной залп    /    Меняйте высоту":"Залп    /    Сместитесь с луча"):
                g.Ramming?"Держите дистанцию":g.Reflectors>0?"Зеркала защищают ядро":boss?"Ядро открыто":"Огонь по цели";
            if(!g.Map.Visible(g.P.Pos,body.Pos))line="Вернитесь в зал";
            ui.Text(line,center,76,15,g.Warning?Gold:Ice,.5f,g.Warning);
            if(g.Reflectors==0)return;
            for(int i=0;i<3;i++)
            {
                var m=g.Targets[1+i];float left=x+15+i*132;
                ui.Rect(left,106,127,5,0x23374a);
                if(m.Alive)ui.Rect(left,106,127*m.Hp/m.MaxHp,5,g.Lock==m?White:0xffb959);
            }
        }
    }
}

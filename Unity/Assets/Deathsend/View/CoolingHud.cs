using System;
using static System.MathF;

namespace Deathsend
{
    public static partial class Interface
    {
        static void CoolingHud(Session s,IOverlay ui)
        {
            var g=s.Game;float mid=s.Width/2;
            bool ready=g.PowerReady,charge=g.Charge>0;
            uint tone=ready || charge?Cyan:g.Temperature>.8f?Red:Gold;
            ui.Rect(mid-222,24,444,75,Ink,.92f);
            string status=ready?"НАСОС В СЕТИ":charge?"ЗАПУСК НАСОСА":"ТЕМПЕРАТУРА РЕАКТОРА";
            string value=ready?"18%":charge?$"{g.Charge*100:F0}%":$"{Min(99,Floor(g.Temperature*100))}%";
            ui.Text(status,mid-205,33,15,tone,0,true);
            ui.Text(g.LeakFound && !ready?$"{value}    /    {g.Remaining:F1} с":value,mid+205,31,17,White,1,true);
            float level=charge && !ready?g.Charge:g.Temperature;
            for(int i=0;i<28;i++)ui.Rect(mid-205+i*14.7f,59,12,6,i<level*28?tone:0x354954u);
            ui.Text(ready?"Выберите линию и подтвердите у насоса":charge?"X    Тормозите до полного запуска":
                g.LeakFound?"Пар бьёт по таймеру. Обходите струи сбоку.":"Отсчёт начнётся у разрыва трубы",mid,72,15,Ice,.5f);
            if(!ready)
            {
                if(!g.LeakFound || g.InSocket)return;
                for(int i=0;i<Sortie.JetCount;i++)
                {
                    if(V.Distance(g.P.Pos,Sortie.Jet(i))>32 || !g.Map.Visible(g.P.Pos,Sortie.Jet(i)))continue;
                    float phase=g.SteamPhase(i);
                    bool steam=g.Steam(i)>0;
                    ui.Rect(mid-123,108,246,30,Ink,.94f);
                    ui.Text(steam?$"СТРУЯ    /    {(.93f-phase)*4:F1} с":$"ДО ВЫБРОСА    /    {(phase>.93f?1.43f-phase:.43f-phase)*4:F1} с",
                        mid,114,15,steam?Red:Gold,.5f,true);
                    break;
                }
                return;
            }
            // Keep the craft, reticle and engine trails clear in both cameras.
            float y=Max(196,(s.Height-181)*.5f);
            const float x=25;
            ui.Rect(x,y,322,181,Ink,.94f);
            ui.Text("ПИТАНИЕ",x+16,y+12,15,White,0,true);
            ui.Text("TAB    ВЫБОР",x+305,y+12,14,Cyan,1,true);
            for(int i=0;i<2;i++)
            {
                bool main=i==0,on=main==(g.Feed==GridPower.Main);
                float top=y+39+i*53;
                ui.Rect(x+10,top,302,49,on?0x14434cu:0x102233u);
                ui.Rect(x+10,top,3,49,on?Cyan:Muted);
                ui.Text(main?"МАГИСТРАЛЬ":"РЕМОНТНЫЙ ДОК",x+22,top+4,15,on?Cyan:Muted,0,true);
                ui.Text(main?"Прямой путь и полная тяга":"До +20 брони после доставки",x+22,top+24,15,on?White:Muted);
            }
            ui.Text(g.InSocket?"F    ПОДАТЬ ПИТАНИЕ":"ВЕРНИТЕСЬ К НАСОСУ",x+161,y+151,15,g.InSocket?White:Gold,.5f,true);
        }
    }
}

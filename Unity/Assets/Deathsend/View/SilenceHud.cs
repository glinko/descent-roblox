using System;
using static System.MathF;
namespace Deathsend
{
    public static partial class Interface
    {
        static void QuietHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            float m=s.Width/2;
            uint tint=g.WatchCharging?Red:g.AtGlass?0xc1abffu:g.Tracking?Gold:Cyan;
            bool guard=g.Watch?.Alive==true && g.P.Pos.Z> -50 && g.P.Pos.Z<250 && g.P.Pos.Y> -31;
            string header=g.ParcelReady?g.Profile.Code+"    /    NEXUS":g.BreakingAway?"КУРС ИЗМЕНЁН":
                g.AtGlass?(g.CopyVisible?"ЗАДЕРЖКА    /    3,0 с":"ВТОРОЙ СИГНАЛ"):
                guard?"ДОЗОРНЫЙ    /    "+Ceiling(g.Watch.Hp):"F    /    ИМПУЛЬС";
            string status=g.AtGlass?(g.ParcelReady?"ГРУЗ":g.BreakingAway?"МАЯК":$"{g.Coupled*100:F0}%"):
                g.PingWait>0?$"{g.PingWait:F1} с":guard?"F    ИМПУЛЬС":"ГОТОВ";
            string tip=g.QuietWriteFailed?"F    Не удалось сохранить. Повторить":
                g.ParcelReady?"Код отправителя совпадает с вашим":g.BreakingAway?"Двигатели включились сами":
                g.AtGlass?(g.AtRest?"Не двигайтесь":!g.FacingPane?"Повернитесь к окну":g.InCircle?"X    Погасите скорость":"Q / E    Проверьте крен в кольце"):
                g.WatchCharging?"Выстрел    /    Уходите с луча":g.Tracking?"Дозорный слышит ваш сигнал":
                g.CanSelectShaft?"Tab    Сменить путь у развилки":g.P.Pos.Y< -31?"Здесь вас не видно с моста":"Импульс подсветит проход";
            ui.Rect(m-182,24,364,72,Ink,.87f);
            ui.Text(header,m-166,32,16,tint,0,true);ui.Text(status,m+166,32,16,Ice,1,true);
            ui.Rect(m-166,56,332,3,0x25354a);
            float k=g.WatchCharging?g.WatchCharge:g.AtGlass?(g.ParcelReady?1:g.Coupled):1-g.PingWait/2.5f;
            if(k>0)ui.Rect(m-166,56,332*k,3,tint);
            ui.Text(tip,m,67,15,g.WatchCharging?Gold:White,.5f,g.WatchCharging);
        }
    }
}

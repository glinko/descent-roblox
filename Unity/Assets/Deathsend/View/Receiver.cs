using System;
using static System.MathF;

namespace Deathsend
{
    public static partial class Interface
    {
        static void Receiver(Session s,IOverlay ui)
        {
            var g=s.Game;
            float mid=s.Width*.5f,x=mid-209;
            bool foe=g.FoundSignal && !g.FragmentReady;
            uint band=foe?g.CoreOpen?Cyan:g.Charging?Red:0xdbadffu:g.FragmentReady?Cyan:Level.Bands[g.Channel];
            ui.Rect(x,24,418,75,Ink,.93f);
            ui.Rect(x,24,418,2,band);
            string label=foe?"ЛОВЕЦ    /    "+(g.BehindStone?"ЗА СКАЛОЙ":g.CoreOpen?"ЯДРО ОТКРЫТО":g.Charging?"ЗАЛП":"ПАНЦИРЬ"):
                g.FragmentReady?"АРХИВ    /    ОТВЕТ":"ЗОНД  0"+(g.Channel+1)+"    /    "+Level.WellNames[g.Channel];
            ui.Text(label,x+15,32,15,band,0,true);
            float strength=1-V.Sat(g.WellDistance/375);
            string value=foe?$"{g.Listener.Hp:F0} / {g.Listener.MaxHp:F0}":g.Pinpointed?$"{g.WellDistance:F0} м":$"СИГНАЛ   {strength*100:F0}%";
            ui.Text(value,x+402,32,15,White,1,true);
            if(foe || g.SampleTicks>0)
            {
                ui.Rect(x+15,57,388,6,0x394458);
                ui.Rect(x+15,57,388*(foe?g.Listener.Hp/g.Listener.MaxHp:g.SampleTicks/(float)Sortie.SyncTicks),6,band);
                if(foe && (g.Charging || g.CoreOpen))
                {
                    float open=g.CoreOpen?(Sortie.CloseAt-g.Beat)/(float)(Sortie.CloseAt-Sortie.ReleaseAt):
                        (g.Beat-Sortie.MarkAt)/(float)(Sortie.ReleaseAt-Sortie.MarkAt);
                    ui.Rect(x+15,66,388*open,2,White);
                }
            }
            else
            {
                for(int i=0;i<78;i++)
                {
                    float wave=Abs(Sin(i*(.34f+g.Channel*.143f)-g.Time*4)*Cos(i*.18f));
                    float amount=g.PingPulse*Max(0,1-Abs(i-78*(1-g.PingPulse))/16);
                    float h=1+wave*(5*strength+6*amount);
                    ui.Rect(x+15+5*i,60-h,3,2*h,amount>.5f?White:band);
                }
            }
            string hint=g.EchoWriteFailed?"Проверьте диск и нажмите F":g.FragmentReady?"У зонда нажмите F, чтобы забрать запись":
                foe?(g.BehindStone?"Вернитесь в зал":g.CoreOpen?"ЛКМ    По ядру до закрытия лепестков":g.Charging?"Уклоняйтесь от красных лучей":"Панцирь раскроется после залпа"):
                g.WithinBand?"X    Удерживайте корабль у зонда":g.WellDistance<72?"X    Тормозите в световом кольце":
                g.CanTune?"Tab    Переключить частоту":"Координаты вычислены по двум сигналам";
            ui.Text(hint,mid,73,15,Ice,.5f);
        }
    }
}

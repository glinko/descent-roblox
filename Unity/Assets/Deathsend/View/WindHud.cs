using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Interface
    {
        static void BlastHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            float m=s.Width/2;
            ui.Rect(0,0,s.Width,64,0x030a13);
            ui.Rect(0,s.Height-83,s.Width,83,0x030a13);
            ui.Text("ГЕЛИОС     /     "+(g.Gone?"ЯДЕРНЫЙ ВЗРЫВ":"ПОТЕРЯ СВЯЗИ"),m,22,16,Gold,.5f,true);
            ui.Text(g.InRefuge?"A-17    /    ВЫ ПОД ЗАЩИТОЙ ПОРОДЫ":"ЗА ПРЕДЕЛАМИ УКРЫТИЯ",m,s.Height-55,20,g.InRefuge?Cyan:Red,.5f,true);
        }
        static void WindHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            float m=s.Width*.5f;
            if(g.WindEdge || g.Dose>0)
            {
                bool outNow=g.InRadiation;
                uint c=outNow?Red:g.Dose>0?Cyan:Gold;
                float left=Max(0,Sortie.LethalTicks-g.Dose)/120f;
                ui.Rect(m-202,24,404,70,Ink,.95f);
                ui.Text(outNow?$"РАДИАЦИЯ    /    НЕ БОЛЕЕ {left:F1} с":
                    g.Dose>0?"ЗАЩИТА ВОССТАНОВЛЕНА":"КРОМКА ПОТОКА   /   "+Ceiling(g.WindMargin)+" м",m,33,17,c,.5f,true);
                ui.Text(outNow?$"К голубой метке  •  до границы {Ceiling(-g.WindMargin)} м":
                    g.Dose>0?"Доза снижается":"За границей потока смертельная радиация",m,61,15,White,.5f);
                ui.Rect(m-202,91,404*(g.Dose>0?g.Dose/(float)Sortie.LethalTicks:Sat(1-g.WindMargin/36)),3,c);
                return;
            }
            if(!g.Raid)return;
            if(g.Returning || g.AtStone)
            {
                uint tint=g.Returning && g.Remaining<10?Red:Gold;
                ui.Rect(m-193,24,386,64,Ink,.94f);
                ui.Text(g.Returning?$"ДО ВЗРЫВА     {g.Remaining:F1} с":"ИЗВЛЕЧЕНИЕ ЗАПУСТИТ ПОДРЫВ",m,33,18,tint,.5f,true);
                ui.Text(g.Returning?"Укрытие внутри астероида":"На возвращение будет 31 секунда",m,61,15,White,.5f);
                ui.Rect(m-193,86,386*(g.Returning?g.Remaining/Sortie.WakeLimit:1),3,tint);
                return;
            }
            if(!g.PortOpen)foreach(var b in g.Batteries)if(b.Charging)
            {
                ui.Rect(m-166,27,332,44,Ink,.94f);
                ui.Text("НАВЕДЕНИЕ    /    УЙДИТЕ ВБОК",m,39,16,Gold,.5f,true);
                ui.Rect(m-166,68,332*b.Charge,3,Red);
                return;
            }
            ui.Rect(m-166,27,332,42,Ink,.89f);
            ui.Text("ПОТОК    /    ЗАЩИТА АКТИВНА",m,38,16,Cyan,.5f,true);
        }
    }
}

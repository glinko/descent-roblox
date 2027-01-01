using System;
using static System.MathF;

namespace Deathsend
{
    public static partial class Interface
    {
        static void ChroniclePanel(Session s,IOverlay ui)
        {
            var p=s.Profile;
            var current=s.NextPassage;
            var part=s.Reading;
            var page=s.Transmission();
            bool now=part==current,end=part==Passage.Epilogue;
            float x=s.Width*.5f-592,y=s.Height*.5f-324;
            uint accent=end?Gold:part<Passage.Archive?Cyan:0xc2a6ff;
            bool Hit(float a,float b,float w,float h)=>s.Input.Cursor.X>=x+a && s.Input.Cursor.X<x+a+w &&
                s.Input.Cursor.Y>=y+b && s.Input.Cursor.Y<y+b+h;
            void Box(float a,float b,float w,float h,uint c,float opacity=1)=>ui?.Rect(x+a,y+b,w,h,c,opacity);
            void T(string v,float a,float b,float size,uint color,bool bold=false,float anchor=0)=>ui?.Text(v,x+a,y+b,size,color,anchor,bold);
            bool Button(string label,float a,float b,float w,float h,uint fill=0x163448,uint ink=Ice,float size=15)
            {
                bool over=Hit(a,b,w,h);
                Box(a,b,w,h,over?White:fill);
                T(label,a+w*.5f,b+(h-size)*.5f-1,size,over?Ink:ink,true,.5f);
                return ui==null && over;
            }
            ui?.Rect(0,0,s.Width,s.Height,0x020911,.68f);
            Box(0,0,1184,648,0x081622,.97f);
            Box(0,0,1184,3,accent);Box(0,80,1184,1,0x294356);
            for(int i=0;i<3;i++)ui?.Line(x+28+i*9,y+51-i*2,x+40+i*9,y+27+i*2,5,i==1?White:accent);
            T("DEATHSEND",76,20,27,White,true);T("К А М П А Н И Я",78,52,11,accent,true);
            T(s.Guest?"ГОСТЬ   /   БЕЗ ЗАПИСИ":(s.SecondWorld?"МИР  02":"МИР  01")+"     /     "+p.Code,363,21,15,White,true);
            T(current==Passage.Epilogue?"КАМПАНИЯ ЗАВЕРШЕНА":$"ПРОЙДЕНО    {(int)current:D2}  /  {CampaignRoute.Length}",363,47,13,Muted,true);
            for(int i=0;i<CampaignRoute.Length;i++)Box(589+i*8,36,5,11,i<(int)current?accent:i==(int)current?Gold:0x2b455b);
            if(s.CanSwitchWorld && Button(s.SecondWorld?"V    В МИР 01":"V    В МИР 02",803,20,176,42)){s.SwitchWorld();return;}
            if(Button("ESC    В АНГАР",989,20,167,42)){s.Mode=ScreenMode.Bay;return;}

            Box(0,81,333,567,0x05101c,.91f);Box(332,81,1,567,0x233b4c);
            T("МАРШРУТ",29,107,14,Muted,true);
            bool previous=part>Passage.License,forward=part<current;
            if(previous && Button("W    < ",171,99,61,33)){s.ReadPage(part-1);return;}
            if(forward && Button(" >    S",240,99,61,33)){s.ReadPage(part+1);return;}
            int first=Math.Clamp((int)part-5,0,CampaignRoute.Length-9);
            for(int row=0;row<10;row++)
            {
                var item=(Passage)(first+row);
                bool active=part==item,visible=item<=current;
                bool hover=visible && Hit(12,144+row*45,307,43);
                if(ui==null && hover){s.ReadPage(item);return;}
                float t=144+row*45;
                if(active || hover)Box(12,t,307,43,active?0x18374au:0x102738u);
                if(active)Box(12,t,3,43,accent);
                uint tone=item==current?Gold:visible?accent:0x50667b;
                T(item==Passage.Epilogue?"—":((int)item+1).ToString("D2"),30,t+13,14,tone,true);
                if(row<9)Box(67,t+24,1,40,0x365567);
                Box(64,t+18,7,7,tone);
                if(!visible)Box(65,t+19,5,5,0x05101c);
                T(visible?Session.Title(item):"Сигнал закрыт",86,t+10,17,active?White:visible?Ice:0x597081,active);
            }
            Box(29,599,272,1,0x223a51);
            T("W / S    Листать журнал",29,611,15,Muted);
            T(Session.Act(part),372,108,15,accent,true);
            T(page.Title,370,138,35,White,true);
            T(page.Station,373,192,14,Muted,true);
            if(ui!=null)RadioScope(ui,x+1046,y+242,accent,s.Clock,part);
            Box(372,235,4,15,accent);Box(380,230,4,24,accent);Box(388,238,4,9,accent);
            T(page.Voice,405,231,15,accent,true);
            for(int i=0;i<page.Radio.Length;i++)T(page.Radio[i],372,264+30*i,21,Ice);
            Box(371,402,781,1,0x2a465a);
            T(!now?"АРХИВНЫЙ ВЫЛЕТ":end?"ВАШ МИР":s.Optional?"ДОПОЛНИТЕЛЬНЫЙ ВЫЛЕТ":s.Checkpoint?"ПРОДОЛЖЕНИЕ":"ЗАДАНИЕ",372,421,14,Gold,true);
            T(now && s.OnReturn?"Оплата получена. Верните корабль в док NEXUS.":page.Task,372,448,18,White,true);
            T(page.Hint,372,480,16,Muted);
            if(!now)
            {
                T(s.Answer,372,531,17,accent,true);
                if(Button("ENTER    К ТЕКУЩЕМУ ВЫЛЕТУ",372,570,780,55,accent,Ink,17))s.Proceed();
                return;
            }
            if(s.MessageTime>0)T(s.Message,372,527,16,Red,true);
            else if(s.Options>1)
            {
                string alternate=part==Passage.License?"TAB    СМЕНИТЬ ИСПЫТАНИЕ":s.Optional?"TAB    К ЗАДАНИЮ":
                    part==Passage.Quartz?"TAB    ТРЕНИРОВКА":"TAB    ЭВАКУАЦИЯ";
                if(Button(alternate,372,513,326,40)){s.ChangeOption();return;}
                T(part==Passage.License?"Достаточно одного испытания.":s.Optional?"Дополнительный вылет. Сюжет продолжится здесь.":
                    part==Passage.Quartz?"Можно проверить маршрут без риска.":"Самописец открыл гонку на время.",717,523,15,Ice);
            }
            else
            {
                bool freight=s.Scheduled==Activity.Campaign;
                string label=end?$"Принятые SOS    {Continuity.Scans(p.Atlas.Contracts)} / 3       •       Борт Genesis    {s.SignalSource}":
                    freight?$"Броня    {p.Integrity(s.JournalHull)} / {Hull.All[s.JournalHull].Armor}       •       Ремонт и мастерская в ангаре между рейсами":
                    s.FixedHull?"Корабль уже в рейсе. Напарник ждёт приказа.":"A / D    Выбор корабля       •       Esc    Ангар и оснащение";
                T(label,372,524,16,accent);
            }
            if(!s.FixedHull && Button("<",372,570,52,55)){s.SelectHull(-1);return;}
            if(!s.FixedHull && Button(">",646,570,52,55)){s.SelectHull(1);return;}
            T(Hull.All[s.JournalHull].Name,535,586,18,Ice,true,.5f);
            string start=end?"СВОБОДНЫЙ ПОЛЁТ":s.Checkpoint?"ПРОДОЛЖИТЬ":"НАЧАТЬ ВЫЛЕТ";
            if(Button(start+"    /    ENTER",716,570,436,55,accent,Ink,18))s.Proceed();
        }

        static void RadioScope(IOverlay ui,float cx,float cy,uint tint,float clock,Passage part)
        {
            // Three returns at the same bearing as the three knocks heard in the dispatches.
            void Stroke(float a,float b,float c,float d,uint color,float width=1)=>ui.Line(cx+a,cy+b,cx+c,cy+d,width,color);
            for(int i=0;i<64;i++)
            {
                float angle=i*PI/32;
                float a=Cos(angle),b=Sin(angle),r=i%8==0?77:83;
                Stroke(a*r,b*r,a*87,b*87,i%8==0?tint:0x365165);
            }
            for(int ring=1;ring<=3;ring++)
            {
                float r=ring*22;
                for(int i=0;i<32;i++)
                {
                    float a=i*PI/16,b=(i+1)*PI/16;
                    Stroke(r*Cos(a),r*Sin(a),r*Cos(b),r*Sin(b),0x1c394f);
                }
            }
            float spin=clock*.23f+(int)part;
            Stroke(0,0,72*Cos(spin),72*Sin(spin),0x47677d);
            for(int i=0;i<3;i++)
            {
                float a=spin+i*2.0944f;
                float u=Cos(a)*(22+i*22),v=Sin(a)*(22+i*22);
                ui.Rect(cx+u-6,cy+v-6,12,12,tint,.16f);
                ui.Rect(cx+u-2.5f,cy+v-2.5f,5,5,i==0?Gold:tint);
            }
            Stroke(-5,0,5,0,White,2);Stroke(0,-5,0,5,White,2);
        }
    }
}

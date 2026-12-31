using System;
using System.Numerics;
using static Deathsend.V;
namespace Deathsend
{
    public sealed partial class Session
    {
        public int Note;
        public void OpenNotes()
        {
            Behind=Mode;Mode=ScreenMode.Notes;
            for(int i=0;i<12;i++)if(Profile.Atlas.Knows((Finding)i)){Note=i;break;}
        }
        void ReadNotes(Frame f)
        {
            if(f.Notes || f.Back || f.Action){Mode=Behind;return;}
            if(f.Next || f.Right)Note=(Note+1)%12;
            if(f.Previous || f.Left)Note=(Note+11)%12;
            if(f.Click)Interface.Draw(this,null);
        }
    }
    public static partial class Interface
    {
        static readonly string[][] fieldNotes={
            new[]{"ОБЛОМКИ    /    ХРАНИЛИЩА","В обломках работает чёрный ящик. Он ищет пилота.","Подберите память через F. В ангаре F3 назначает","найденную оболочку напарнику."},
            new[]{"ОХРАНА    /    ТОННЕЛИ","Охотник читает ионный след на поворотах.","Оборвите видимость, смените высоту и дайте","противнику проскочить под вами."},
            new[]{"ОХРАНА    /    УЗЕЛ","Гнездо приварено к стене, ствол поворачивается.","Уходите с линии огня после появления луча.","Тогда турель не успеет пересчитать упреждение."},
            new[]{"ИРИС    /    ГОЛОС","У всех одинаковый такт. Отдельная нота содержит","лишь адрес своего соседа. Вместе они помнят","тоннель, которого давно нет."},
            new[]{"FURNACE    /    СТРАЖА","Возле плавильных камер энергия остаётся в броне.","Сборщик умеет возвращать уничтоженные аппараты","в бой. Устраните его первым."},
            new[]{"FURNACE    /    ПРИВОД","Поле отводит дальние выстрелы в соседний слой.","На расстоянии 85 м контур перестаёт работать.","В этом же радиусе можно захватить цель ракетами."},
            new[]{"СЕКТОР 07    /    ОБЛОМКИ","Слепок взрыва направлен наружу. Кто-то в ангаре","выбрал уничтожение узла. В последнем сообщении","слышно, как два пилота спорят одним голосом."},
            new[]{"ТЕХНИКА    /    ЛИНЗА","Два слоя совпадают по координатам и расходятся","по времени. Линза переносит импульс корабля,","но блокирует переход в занятый стеной объём."},
            new[]{"ИРИС    /    УЗЕЛ","Пульс в стенах совпадает с ритмом корабельной","телеметрии. Станция пыталась запомнить ещё","один маршрут. На этот раз ваш."},
            new[]{"КОРПУС    /    427","Под обшивкой есть место ещё для одной подписи.","Штамп на стапеле оставляет две строки. Одну","получает машина. Вторая ждёт имя пилота."},
            new[]{"FURNACE    /    ХОЛОД","Вдоль шахты струится металлическая взвесь.","Голубые кольца отводят тепло даже после полного","разогрева. Во время сброса прекратите огонь."},
            new[]{"ТИШИНА    /    СТЕКЛО","Запись полёта отстаёт ровно на три секунды.","Стекло не отражает корпус. Оно собирает его","из предыдущих решений пилота."}
        };
        static void LogPanel(Session s,IOverlay ui)
        {
            float x=s.Width*.5f-528,y=s.Height*.5f-296;
            var p=s.Profile.Atlas;
            ui?.Rect(0,0,s.Width,s.Height,Ink,.86f);ui?.Rect(x,y,1056,592,Ink);
            ui?.Rect(x,y,1056,3,Cyan);
            ui?.Text("БОРТОВОЙ ЖУРНАЛ",x+32,y+26,28,White,0,true);
            ui?.Text("L    /    Удерживайте в полёте до окончания сканирования",x+1020,y+34,16,Cyan,1);
            int count=0;
            for(int i=0;i<12;i++)
            {
                bool known=p.Knows((Finding)i);
                if(known)count++;
                float a=y+88+i*37;
                if(ui==null && s.Input.Cursor.X>=x+32 && s.Input.Cursor.X<=x+385 && s.Input.Cursor.Y>=a && s.Input.Cursor.Y<a+36)s.Note=i;
                ui?.Rect(x+32,a,353,34,i==s.Note?0x204565u:0x0d2536u);
                ui?.Text((i+1).ToString("D2")+"     "+(known?Sortie.Entry((Finding)i):"Сигнал не исследован"),x+48,a+6,16,known?White:Muted,0,i==s.Note);
            }
            if(ui==null)return;
            float a1=x+439;
            var item=fieldNotes[s.Note];
            bool open=p.Knows((Finding)s.Note);
            ui.Text(item[0],a1,y+117,17,Gold,0,true);
            ui.Text(open?Sortie.Entry((Finding)s.Note):"Нет записи",a1,y+173,26,White,0,true);
            if(open)for(int i=1;i<4;i++)ui.Text(item[i],a1,y+224+i*34,18,Ice);
            else
            {
                ui.Text("Подлетите ближе чем на 96 м и наведитесь на объект.",a1,y+262,17,Ice);
                ui.Text("Сканер работает в разведке и сюжетных вылетах.",a1,y+296,17,Ice);
            }
            ui.Text(count+"   /   12    ПОЛУЧЕНО",a1,y+454,16,Cyan,0,true);
            ui.Text("W / S    Выбор         ESC    Назад",x+32,y+548,16,Muted);
        }
        static void ScanHud(Session s,IOverlay ui)
        {
            var g=s.Game;float x=s.Width*.5f;
            ui.Rect(x-159,120,318,39,Ink,.92f);
            ui.Text(!g.Subject.HasValue?"L     /     ПОИСК":(g.Recorded?"ОК   ":"")+Sortie.Entry(g.Subject.Value),x,129,16,Cyan,.5f,true);
            ui.Rect(x-159,157,318*g.ScanAmount,3,Cyan);
        }
    }
}

using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Session
    {
        public sealed class FlightPage
        {
            public readonly string Name,Region,Summary;
            public readonly string[] Directions,Tips;
            public FlightPage(string title,string place,string description,string[] goals,string[] hints)
            {Name=title;Region=place;Summary=description;Directions=goals;Tips=hints;}
        }
        public static readonly FlightPage[] Pages={
            new FlightPage("Обратный рейс","NEXUS   /   ПЕРЕМЫЧКА","Станция отклонила стыковку. Под вашим кодом уже летит другой корабль.",
                new[]{"Доставьте груз из «Тишины»","F    Подключиться к узлу","Tab    Выбрать привод","Идите за лиловым следом"},
                new[]{"Шлюз   /   голубой свет — проход","У турбины держитесь оси.","X    Тормоз перед барьером","7 и 8    Установленные модули"}),
            new FlightPage("Второй голос","GENESIS   /   БЛОК ПАМЯТИ","Два независимых ключа. Один хранит то, что вы забыли.",
                new[]{"4    Разведать левую шахту","6    Занять парный привод","F    Подать питание справа","5    Прикрыть считыватель"},
                new[]{"1    Вернуть в крыло    /    2    Ждать","3    Огонь по захваченной цели","6    Повторить приказ у привода","Без Genesis вылетит зонд 427"}),
            new FlightPage("Пекло","FURNACE   /   ЛИТЕЙНАЯ","Длинный обход выводит к охладителю. По прямой лежит раскалённая жила.",
                new[]{"Tab    Шахта или горячая жила","F    Установить теплоотвод","Уклоняйтесь от прессов","F    Открыть подачу металла"},
                new[]{"Выше 60% лазер остывает медленнее.","На 100% корпус получает урон.","Q или E    Сбросить Клеща","Голубое кольцо снимает жар."}),
            new FlightPage("Сердце кузницы","FURNACE   /   АРХИТЕКТОР","Он собирал наши корабли. Теперь он разбирает их на металл.",
                new[]{"Сбейте три генератора","Войдите в боковые шахты","Найдите сердце внутри","Улетайте по синему следу"},
                new[]{"Огонь с расстояния до 85 м.","Красный луч отмечает удар.","М    Карта меняется в бою.","После взрыва у вас 48 секунд."}),
            new FlightPage("Зеркало","СЕКТОР 07   /   ДВА СЛОЯ","Несущий луч ведёт в наш ангар. На второй частоте он уже разрушен.",
                new[]{"F    Забрать фазовую линзу","Tab    Сменить слой в полёте","F    Подключиться к реле","Вернуться в целый ангар"},
                new[]{"Золото отмечает обломки.","Голубой слой хранит станцию.","Если выход занят, ищите кольцо.","M    Посмотреть оба слоя."}),
            new FlightPage("Раскол","FRACTURE   /   РАЗЛОМ","Окно держит ваше прошлое открытым ровно четыре секунды.",
                new[]{"Лиловый замок   /   Ждите","Золотой   /   Перелетите","Займите его вместе с эхом","F    Войти в синий портал"},
                new[]{"На первом кольце остановитесь.","Услышите сигнал — летите.","Жёлтый портал ведёт назад.","Адрес меняется каждые 5 с."}),
            new FlightPage("Первородный","A-17   /   ОРБИТА","Выйдите через внешний шлюз. Отсюда видно, чего нам стоил Раскол.",
                new[]{"F    Открыть створки","F    Считать буй и антенну","Tab    Выбрать вход в скалу","F    Ответить Первородному"},
                new[]{"Летите вокруг чёрной породы.","За потоком смертельная радиация.","Три запроса помощи в эфире.","F6    Выбрать задание."}),
            new FlightPage("Воссоединение","ЯДРО   /   ПОСЛЕДНИЙ ВЫБОР","Три сигнала претендуют на сеть. Решение останется в вашем мире.",
                new[]{"F    Подключить оба ковчега","Tab    Выбрать будущее","F    Проверить линию связи","F    Подтвердить у ядра"},
                new[]{"Единство    /    Общая память","Свобода    /    Личные маршруты","Наследие    /    Сеть Genesis","Повтор сохранит первый выбор."})
        };
        static readonly FlightPage WakePage=new FlightPage("Солнечный след","A-17   /   СПУТНИК «ГЕЛИОС»","Солнечный ветер огибает поле астероида и оставляет в его тени безопасный след.",
            new[]{"Вне потока губит радиация","Сбейте 3 батареи у шлюза","F    Забрать камень внутри","За 31 с вернитесь в шахту"},
            new[]{"Голубая дымка гасит радиацию.","На разворот без урона есть 1,5 с.","Красный луч   /   Уйдите вбок.","Shift    Форсаж на прямой"});
        public static FlightPage BookFor(Activity mission)=>mission==Activity.SolarWake?WakePage:Pages[(int)mission-(int)Activity.ReturnFlight];
        public static string ChapterName(Activity mission)=>BookFor(mission).Name;
        public FlightPage Book=>BookFor(Choice);
        public bool StoryChosen=>Choice>=Activity.ReturnFlight;
        public bool ResumeStory=>StoryChosen && Choice!=Activity.SolarWake && (int)Choice-(int)Activity.ReturnFlight==Profile.Chapters && Profile.ChapterPoint>0;
        public int Page;
        public void OpenStories()
        {
            Page=Math.Min(Profile.Chapters,Pages.Length-1);
            Mode=ScreenMode.Stories;drag=false;MessageTime=0;
        }
        internal void ReadStories(Frame f)
        {
            if(f.Notes){OpenNotes();return;}
            if(f.Back || f.Stories){Mode=ScreenMode.Bay;return;}
            if(f.Left || f.Previous)Page=(Page+Pages.Length-1)%Pages.Length;
            if(f.Tab || f.Next || f.Right)Page=(Page+1)%Pages.Length;
            if(f.Action)SetMission();
            else if(f.Click)Interface.Draw(this,null);
        }
        public void SetMission()
        {
            if(Page>Profile.Chapters)return;
            Mode=ScreenMode.Bay;
            Choose(Profile.HasParcel?(Activity)((int)Activity.ReturnFlight+Page):Activity.Silence);
        }
        void ArchiveCamera()
        {
            float t=Game.SceneTime;
            var hub=Level.Vault427;
            Vector3 focus;
            if(t<5)
            {
                Eye=hub-Z*(72-6*t)+X*(14-3*t)+Y*(14-t);
                focus=hub+Z*22;
            }
            else if(t<10)
            {
                Eye=hub+Y*12+Z*(8*(t-5)-36)-X*9;
                focus=hub+Y*13-X*34+Z*(8*(t-5)-21);
            }
            else
            {
                float f=Sat((t-10)/6);
                Eye=hub+Rot(Y,-56+62*f).Apply(-Z*(18-9*f))+Y*(6-5*f);
                focus=hub+Y*2;
            }
            Forward=Unit(focus-Eye);Right=Unit(Vector3.Cross(Y,Forward));Up=Vector3.Cross(Forward,Right);
            Lens=t<5?73:t<10?61:48;
        }
    }

    public static partial class Interface
    {
        static void StoryPanel(Session s,IOverlay ui)
        {
            float x=s.Width*.5f-576,y=s.Height*.5f-302;
            var p=s.Profile;
            var b=Session.Pages[s.Page];
            bool received=p.HasParcel,ready=s.Page<=p.Chapters,done=s.Page<p.Chapters;
            bool Hit(float a,float z,float w,float h)=>s.Input.Cursor.X>=a && s.Input.Cursor.X<a+w &&
                s.Input.Cursor.Y>=z && s.Input.Cursor.Y<z+h;
            void Box(float a,float z,float w,float h,uint c,float opacity=1)=>ui?.Rect(a,z,w,h,c,opacity);
            void Text(string v,float a,float z,float size,uint c=White,bool bold=false,float align=0)=>ui?.Text(v,a,z,size,c,align,bold);
            Box(0,0,s.Width,s.Height,0x020710,.64f);
            Box(x,y,1152,604,Ink,.93f);Box(x,y,1152,3,0x977bff);
            Text("II    /    ПО ТУ СТОРОНУ ЯДРА",x+34,y+26,26,White,true);
            Text(p.Code+"     •     ЖУРНАЛ ВЫЛЕТОВ",x+36,y+64,14,Cyan,true);
            bool back=Hit(x+955,y+22,166,42);
            if(ui==null && back){s.Mode=ScreenMode.Bay;return;}
            Box(x+955,y+22,166,42,back?0x275064u:0x122b40u);
            Text("ESC    В АНГАР",x+1038,y+32,15,Ice,true,.5f);
            Box(x+32,y+103,1088,1,0x35536a);
            for(int i=0;i<Session.Pages.Length;i++)
            {
                float a=x+32,z=y+126+50*i;
                bool active=i==s.Page,over=Hit(a,z,360,44);
                if(ui==null && over){s.Page=i;return;}
                Box(a,z,360,44,active?0x23415eu:over?0x1d344bu:0x0f2131u);
                Box(a,z,3,44,active?Cyan:0x344f68);
                Text((i+1).ToString("D2"),a+16,z+13,14,active?Cyan:Muted,true);
                Text(Session.Pages[i].Name,a+60,z+10,18,i<=p.Chapters?White:Muted,active);
                Text(i<p.Chapters?"OK":i>p.Chapters?"—":"›",a+336,z+12,15,i<p.Chapters?Cyan:Gold,true,1);
            }
            Text("W / S   Выбор      •      F5   Журнал",x+33,y+554,16,Muted);
            if(ui==null && Hit(x+180,y+540,188,44)){s.OpenNotes();return;}
            float left=x+444;
            Text(b.Region,left,y+128,15,0xd2b3ff,true);Text(b.Name,left,y+160,32,White,true);
            Text(done?"ЗАПИСЬ В АРХИВЕ":!ready?"ЗАКРЫТО":!received?"НУЖЕН КОНТЕЙНЕР":p.ChapterPoint>0?"СИГНАЛ СОХРАНЁН":"ВЫЛЕТ ДОСТУПЕН",left,y+211,14,ready && received?Cyan:Gold,true);
            Text(!ready?"Завершите предыдущий вылет.":!received?"У стекла остался контейнер с вашим кодом. Заберите его.":b.Summary,left,y+249,16,Ice);
            for(int i=0;i<b.Directions.Length;i++)
            {
                float z=y+310+i*39;
                Box(left,z+6,6,6,i==0?Gold:0x627f99);
                Text(b.Directions[i],left+23,z,17,i==0?White:Muted);
            }
            bool go=ready && Hit(left,y+510,675,58);
            if(ui==null && go){s.SetMission();return;}
            Box(left,y+510,675,58,go?White:ready?Cyan:0x16324a);
            Text(!ready?"ЗАВЕРШИТЕ ПРЕДЫДУЩИЙ ВЫЛЕТ":!received?"ENTER    /    К «ТИШИНЕ»":done?"ENTER    /    ВЫБРАТЬ ДЛЯ ПОВТОРА":"ENTER    /    К ВЫБОРУ КОРАБЛЯ",
                left+337,y+528,18,ready?Ink:Muted,true,.5f);
        }
        static void StoryHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            float x=s.Width*.5f;
            if(g.Speaking && !g.WindEdge && !(g.Orbit && g.StoryPoint>=4 && g.OrbitNear))
            {
                ui.Rect(x-358,s.Height-161,716,41,Ink,.94f);
                ui.Rect(x-358,s.Height-161,3,41,0xca94ff);
                ui.Text(g.StoryRadio,x,s.Height-152,16,White,.5f);
            }
            if(g.Maker)MakerHud(s,ui);
            if(g.MirrorRun)MirrorRunHud(s,ui);
            if(g.Split)SplitHud(s,ui);
            if(g.Orbit && !g.Raid)OrbitHud(s,ui);
            if(g.WindActive)WindHud(s,ui);
            if(g.Finale)FinaleHud(s,ui);
            if(g.Smelting)FurnaceHud(s,ui);
            if(g.Duet)
            {
                if(g.StoryPoint==2 || g.StoryPoint==4)
                {
                    float k=g.StoryPoint==2?g.DataTicks/1200f:Sat(g.PrisonAge/8);
                    ui.Rect(x-155,31,310,43,Ink,.94f);
                    ui.Rect(x-155,71,310*k,3,Cyan);
                    ui.Text(g.StoryPoint==2?"ЗАПИСЬ КАНАЛА":g.SavingPilot?"ДОСТУП ИЗВНЕ":"УДЕРЖАНИЕ",x,40,16,Gold,.5f,true);
                }
                ui.Rect(25,s.Height-293,279,68,Ink,.93f);
                ui.Text("1  В крыло      2  Ждать     3  Огонь",38,s.Height-281,14,White);
                ui.Text("4  Поиск         5  Охрана    6  Привод",38,s.Height-255,14,Cyan);
            }
            if(!g.ReturningHome)return;
            var m=g.LocalMachine;
            if(m>=0)
            {
                var gate=Sortie.Plant427[m];
                bool rotor=gate.Kind==Mechanism.Rotor;
                float phase=gate.Cycle(g.Time);
                bool open=gate.Opening(g.Time)>Pilot.Radius;
                float to=gate.Kind==Mechanism.Curtain?(open?.46f:1):open?.588f:phase<.052f?.052f:1.052f;
                uint color=rotor?Gold:open?Cyan:Red;
                string status=rotor?"ТУРБИНА    /    ПО ЦЕНТРУ":(open?"ПРОХОД    ":"СТОП    ")+Max(.0f,(to-phase)*gate.Period).ToString("F1")+" с";
                ui.Rect(x-148,30,296,39,Ink,.92f);
                ui.Rect(x-148,67,296*(rotor?1:Sat(1-phase)),3,color);
                ui.Text(status,x,39,16,color,.5f,true);
            }
            if(g.StoryPoint==0 || Distance(g.P.Pos,g.DoubleAt)<410)
            {
                float a=s.Width-246;
                ui.Rect(a,116,220,58,Ink,.86f);
                ui.Text("02    /    "+g.Profile.Code,a+110,123,15,0xd6a2ff,.5f,true);
                ui.Text((g.DoubleWaiting?"Ожидает":"В движении")+"    •    "+Round(Distance(g.DoubleAt,g.P.Pos))+" м",a+110,146,14,Ice,.5f);
            }
            if(g.ReadyReturn && g.StoryPoint!=5)
            {
                ui.Rect(x-186,119,372,40,Ink,.96f);
                ui.Text(g.AtReader && g.TrailIndex<11?"Ожидание второго борта":g.StoryObjective,x,128,17,Gold,.5f,true);
            }
        }
        static void RecordHud(Session s,IOverlay ui)
        {
            var g=s.Game;float t=g.SceneTime,w=s.Width,h=s.Height;
            ui.Rect(0,0,w,72,0x020610);ui.Rect(0,h-102,w,102,0x020610);
            ui.Text("NEXUS   /   КАМЕРА 427",38,24,17,Muted,0,true);
            ui.Text(g.Profile.Code+"    /    24 СОВПАДЕНИЯ",w-38,24,17,Cyan,1,true);
            string line=g.StoryWriteFailed?"F    Повторить запись   /   Проверьте место на диске":
                t<3?"Найдены носители с одинаковым кодом.":t<7?"Попытка восстановления № 427.":
                t<12?"Синхронизация завершена.":"Предыдущую копию сохранить.";
            ui.Text(line,w*.5f,h-72,25,White,.5f,true);
            ui.Rect(0,h-4,w*Sat(t/16),4,0xcb9bff);
            if(t>=5 && t<10)
            {
                for(int i=-2;i<=3;i++)
                {
                    var pt=Level.Vault427-X*36+Y*14+Z*(i*20-12);
                    var a=s.Pixel(pt,out float d);
                    if(d<0 || a.X<65 || a.X>w-65 || a.Y<118 || a.Y>h-102)continue;
                    ui.Rect(a.X-51,a.Y-27,102,19,Ink,.95f);
                    ui.Text(g.Profile.Code,a.X,a.Y-26,13,Cyan,.5f,true);
                }
            }
        }
    }
}

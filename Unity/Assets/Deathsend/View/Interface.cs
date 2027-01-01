using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public interface IOverlay
    {
        void Rect(float x,float y,float w,float h,uint color,float alpha=1);
        void Text(string text,float x,float y,float size,uint color,float anchor=0,bool bold=false);
        void Line(float x,float y,float ex,float ey,float size,uint color);
    }
    public static partial class Interface
    {
        const uint Ice=0xdceffd, Muted=0x94afc4, Cyan=0x6cf4ed, Ink=0x06131e, Gold=0xffbd66, Red=0xff715d, White=0xffffff;
        public static void Draw(Session s,IOverlay ui)
        {
            float w=s.Width,h=s.Height,m=w*.5f,mid=h*.5f;
            bool click=ui==null;
            var cursor=s.Input.Cursor;
            void R(float x,float y,float width,float height,uint c,float a=1)=>ui?.Rect(x,y,width,height,c,a);
            void T(string text,float x,float y,float size=18,uint color=Ice,float anchor=0,bool bold=false)=>ui?.Text(text,x,y,size,color,anchor,bold);
            void L(float x,float y,float a,float b,uint c,float t=2)=>ui?.Line(x,y,a,b,t,c);
            void Button(string label,float x,float y,float width,float height,Action action,bool on=false,int size=18)
            {
                bool hover=cursor.X>=x && cursor.X<x+width && cursor.Y>=y && cursor.Y<y+height;
                if(click) { if(hover) action(); return; }
                R(x,y,width,height,on?(hover?White:Cyan):(hover?0x215267u:0x142d3eu),.98f);
                if(!on) R(x,y+height-2,width,2,hover?Cyan:0x35546a);
                T(label,x+width*.5f,y+(height-size)*.5f-1,size,on?Ink:White,.5f,true);
            }
            void Meter(string name,string number,float value,float x,float y,float length,uint tint)
            {
                T(name,x,y,16,Ice,0,true); T(number,x+length,y,16,tint,1,true);
                R(x,y+24,length,5,0x314452); R(x,y+24,length*Sat(value),5,tint);
            }
            void Mark(Vector2 p,float r,uint color)
            {
                L(p.X-r,p.Y,p.X,p.Y-r,color); L(p.X,p.Y-r,p.X+r,p.Y,color);
                L(p.X+r,p.Y,p.X,p.Y+r,color);L(p.X,p.Y+r,p.X-r,p.Y,color);
            }
            void Help() { s.Behind=s.Mode; s.Mode=ScreenMode.Help; }
            if(s.Mode==ScreenMode.Chronicle){ChroniclePanel(s,ui);return;}
            if(s.Mode==ScreenMode.Notes){LogPanel(s,ui);return;}
            if(s.Mode==ScreenMode.Stories){StoryPanel(s,ui);return;}
            if(s.ConsoleOpen){ConsolePanel(s,ui);return;}
            if(s.Mode==ScreenMode.Bay)
            {
                var mind=s.Profile;
                var ship=s.Hull;
                if(s.Inspect)
                {
                    R(0,0,w,86,Ink,.94f);R(0,85,w,1,0x304960);
                    R(34,20,4,46,ship.Tint);
                    T(ship.Name,55,14,27,White,0,true);
                    T($"КОРПУС  0{s.Index+1}   /   06     •     {ship.Class}",55,52,14,ship.Tint);
                    var system=SystemSpec.For(ship);
                    T("G     /     "+system.Name+"     •     "+system.Cooldown/120+" с",m,15,17,ship.Tint,.5f,true);
                    T(system.Help,m,45,16,Ice,.5f);
                    Button("ESC    В АНГАР",w-212,20,178,46,s.ToggleInspect,false,16);
                    bool canChange=s.Choice==Activity.Escort?!mind.Escort.Active:s.Choice!=Activity.Campaign || !mind.Active;
                    if(canChange)
                    {
                        Button("<",34,mid-28,54,56,()=>s.Cycle(-1),false,24);
                        Button(">",w-88,mid-28,54,56,()=>s.Cycle(1),false,24);
                    }
                    R(0,h-73,w,73,Ink,.93f);R(0,h-73,w,1,0x304960);
                    T("ЛКМ    Вращение      /      Колесо    Масштаб      /      R    Сбросить вид",m,h-48,17,Ice,.5f);
                    T(canChange?"A / D     СМЕНИТЬ":"КОРПУС В РЕЙСЕ",34,h-47,15,Muted,0,true);
                    T($"{Round(s.Zoom*100)} %",w-36,h-48,18,ship.Tint,1,true);
                    return;
                }

                float x=w-330,y=mid-188;
                bool campaign=s.Choice==Activity.Campaign,race=s.Choice==Activity.Racing, duel=s.Choice==Activity.Deathmatch;
                R(0,0,w,80,Ink,.94f);R(0,80,w,1,0x34516b);
                for(int i=0;i<3;i++)L(32+9*i,50-i*2,44+9*i,26+i*2,i==1?White:Cyan,5);
                T("DEATHSEND",80,14,28,White,0,true);T("T H E   F R A C T U R E D   C O R E",81,48,11,Cyan,0,true);
                Button("F2    ВСЕЛЕННАЯ",m-350,18,171,44,()=>s.OpenConsole(false),false,15);
                Button("F3    ОСНАЩЕНИЕ",m-171,18,174,44,()=>s.OpenConsole(true),false,15);
                Button("J    АРХИВ",m+11,18,115,44,()=>s.Mode=ScreenMode.Archive,false,15);
                T(mind.Bugs+"   ЖУЧКОВ",w-316,30,16,Gold,1,true);
                Button("F1    ПОМОЩЬ",w-296,18,154,44,Help,false,15);
                Button("ВЫХОД",w-132,18,100,44,()=>s.Quit=true,false,15);
                Button("БОЙ",m-312,97,94,46,()=>s.Choose(Activity.Deathmatch),duel,16);
                Button("ГОНКИ",m-210,97,100,46,()=>s.Choose(Activity.Racing),race,16);
                var next=s.NextPassage;
                bool hot=cursor.X>=m-102 && cursor.X<m+127 && cursor.Y>=97 && cursor.Y<143;
                if(click && hot){s.OpenChronicle();return;}
                R(m-102,97,229,46,hot?White:Gold);
                T("F8   КАМПАНИЯ    "+(next==Passage.Epilogue?"ФИНАЛ":$"{(int)next+1:D2} / {CampaignRoute.Length}"),m+12,111,15,Ink,.5f,true);
                Button(mind.Unlocked?"ГРУЗОВЫЕ РЕЙСЫ":"ГРУЗЫ   /   —",m+135,97,177,46,()=>s.Choose(Activity.Campaign),campaign,15);
                Button("N    /    ИГРА ВДВОЁМ",w-298,97,268,46,s.Network,false,16);
                bool haul=s.Choice==Activity.Haul;
                bool escort=s.Choice==Activity.Escort;
                bool cool=s.Choice==Activity.Cooling,signal=s.Choice==Activity.Resonance,iris=s.Choice==Activity.Prism,hush=s.Choice==Activity.Silence;
                bool shift=s.ShiftSelected,sprint=s.Choice==Activity.Evacuation;
                Button("T   ТИХИЙ ХОД",30,97,142,46,()=>s.Choose(Activity.Haul),haul,14);
                Button("B   РАЗРЫВ",180,97,132,46,()=>s.Choose(Activity.Escort),escort,14);
                if(s.Guest)T("ГОСТЬ    /    БЕЗ СОХРАНЕНИЯ",34,149,13,Gold,0,true);
                R(30,y,300,334,Ink,.925f);R(30,y,3,334,ship.Tint);
                T($"КОРПУС  0{s.Index+1}   /   06",51,y+18,15,ship.Tint,0,true);
                T(ship.Name,51,y+45,ship.Name.Length>13?21:27,White,0,true);
                var part=campaign?mind.Installed(s.Index):Module.Empty;
                T(s.BayShell>0?"ОБЛИК    /    "+Devices.Bodies[s.BayShell]:part==Module.Empty?ship.Class:Continuity.PartName(part)+"   /   ON",51,y+81,17,part==Module.Empty?Muted:Cyan);
                int speed=(int)Round(ship.Speed*(campaign && mind.HasBoost(s.Index)?1.12f:1));
                Meter("СКОРОСТЬ",speed+" м/с",speed/70f,51,y+120,253,ship.Tint);
                Meter("МАНЁВР",ship.Agility+"°/с",ship.Agility/200f,51,y+163,253,ship.Tint);
                int hp=escort && mind.Escort.Active?mind.Escort.Armor:campaign?mind.Integrity(s.Index):ship.Armor;
                Meter("БРОНЯ",hp+" / "+ship.Armor,(float)hp/ship.Armor,51,y+206,253,ship.Tint);
                T("ТРЮМ   /   "+ship.Hold+" ед.",51,y+251,16,White,0,true);
                var spec=SystemSpec.For(ship);
                T(race || sprint?"БЕЗ БОЕВЫХ СИСТЕМ":"G   /   "+spec.Name+"    •    "+spec.Cooldown/120+" с",51,y+278,15,race?Muted:ship.Tint,0,true);
                T(race || sprint?"Откройте осмотр для подробностей":spec.Help,51,y+303,14,Ice);
                R(x,y,300,334,Ink,.925f);R(x+297,y,3,334,campaign?Gold:Cyan);
                T(s.StoryChosen?s.Book.Region:hush?"SILENCE   /   УЗЕЛ 02":iris?"A-17   /   ЧУЖАЯ СТАНЦИЯ":signal?"A-17   /   РАЗВЕДКА":cool?"СЕКТОР 07   /   АВАРИЯ":shift?(sprint?"A-17   /   ТРЕНИРОВКА":"A-17   /   СИГНАЛ БЕДСТВИЯ"):escort?(mind.EscortAvailable?"GENESIS   /   СОПРОВОЖДЕНИЕ":"GENESIS   /   ТРЕНИРОВКА"):haul?"A-17   /   ТРЕНИРОВКА":campaign?"СКРИМ   /   "+(mind.Completed+(mind.Returning>0?0:1)).ToString("D2"):s.Free?"СВОБОДНЫЙ ПОЛЁТ":race?s.Rift?"ТРАССА   /   02":"ТРАССА   /   01":duel?"БОЛЬШОЙ УЗЕЛ":"СЕКТОР   /   07",x+20,y+18,15,campaign?Gold:Cyan,0,true);
                T(s.StoryChosen?s.Book.Name:hush?"Тишина":iris?"Витраж":signal?"Эхо в камне":cool?"Остывание":shift?(sprint?"Эвакуация":"Сдвиг"):escort?"Разрыв":haul?"Тихий ход":campaign?mind.Title:s.Free?s.PlaceName:race?s.TrackName:duel?"Боевой допуск":"Meltdown",x+20,y+48,21,White,0,true);
                string[] info;
                if(s.StoryChosen)info=s.Book.Directions;
                else if(hush)info=mind.QuietRecord==1?new[]{"Связь восстановлена","Войдите в кольцо у стекла","X    Тормоз","F    Поднять груз"}:new[]{
                    mind.IrisCleared?"Ирис передал координаты":"За порталом гаснет карта",
                    "F    Импульс с маяком","Дозорный слышит сигнал","Tab    Тоннель или шахта"};
                else if(iris)info=new[]{
                    mind.ChoirMask==3?"Проход к Матке открыт":mind.ChoirMask>0?"Остался один хор":mind.ContactLogged?"За зовом Ловца скрыт Ирис":"В глубине A-17 оживает Ирис",
                    mind.ChoirMask==3?"Сбейте три зеркала":"Уничтожьте Жнеца и Ткача",
                    mind.ChoirMask==3?"Сместитесь перед залпом":mind.ChoirMask>0?"К сердцу через развилку":"Tab на карте — сменить хор",
                    s.DimIris?"Y    Включить переливы":"Y    Приглушить огни"};
                else if(signal)info=new[]{
                    mind.BoreMask==7?"Сигнал исходит из разлома":mind.BoreMask!=0?$"Зонды в сети    {Continuity.Scans(mind.BoreMask)} / 3":mind.ContactLogged?"Архив открыт. Новый вылет":"Кто-то отвечает из глубины",
                    mind.BoreMask==7?"Уходите с линии выстрела":"Любые два зонда укажут путь",
                    mind.BoreMask==7?"Огонь по открытому ядру":"Tab — сменить частоту",
                    mind.BoreMask==7?"F — забрать запись":"X — тормоз у скважины"};
                else if(cool)info=new[]{
                    "Утечка в кольце охлаждения",
                    "Сбейте три дрона. К насосу!",
                    mind.Power==GridPower.Off?"Обе линии обесточены":"Питание   /   "+mind.GridName,
                    "Tab — выбор, F — подать ток"};
                else if(sprint)info=new[]{
                    "Через кальдеру к шлюзу",
                    "11 ворот   /   Без выбросов",
                    "Shift — форсаж, X — тормоз",
                    mind.BestEvacuation>0?$"Рекорд    {mind.BestEvacuation/120f:F2} с":"Установите личный рекорд"};
                else if(shift)info=new[]{
                    "Проверьте сигнал буровой",
                    $"После обвала   /   {Sortie.EscapeSeconds} с",
                    "M — карта, Tab — смена пути",
                    mind.RecorderSaved?"Самописец уже спасён":"Спасите запись для тренировки"};
                else if(escort)info=new[]{
                    mind.Escort.Active?"DS-"+mind.Child+" ждёт приказа":mind.EscortAvailable?"Первый рейс DS-"+mind.Child:"Проведите SIM-01 к кварцу",
                    "Вернитесь в Genesis вдвоём",
                    "1 — за мной, 2 — ждать",
                    "M — карта, Tab — выбор пути"};
                else if(haul)info=new[]{
                    $"К порталу   /   {s.Planned} ед. кварца",
                    "M — карта, Tab — смена пути",
                    "Подъёмник вызовет охрану",
                    "Без потерь в кампании"};
                else if(campaign && !mind.Unlocked)info=new[]{"Требуется допуск.","Уложитесь в норматив гонки","или победите в бою.","Достаточно одного испытания."};
                else if(campaign && mind.Gateway && mind.Returning==0)info=new[]{
                    mind.Survey?(mind.Cargo>0?"Призма на борту":"Сбейте стража в A-17"):mind.Cargo>0?"Кварц на борту":"Добыча в HOLLOW",
                    $"Груз   {s.Planned} / {ship.Hold}    •    +{mind.Quote(s.Planned)} жучков",
                    $"С грузом в гроте   {Round(ship.Speed*mind.Throttle(s.Index,s.Planned,true))} м/с",
                    mind.Survey?"В литейную за подъёмником":mind.Lift?"Обход или быстрый подъёмник":"Цель рейса   /   Genesis"};
                else if(campaign)info=new[]{
                    mind.Active?"Скрим установлен":mind.Contract<2?"Груз ждёт в NEXUS":"Добыча в HOLLOW",
                    mind.Returning>0?"Оплачено   +"+mind.Returning:"Оплата от "+mind.Pay+" жучков",
                    mind.Drive?"Перемычка открыта":"Доставка откроет перемычку",
                    mind.Child>0?"Genesis    DS-"+mind.Child:mind.Gateway?"Портал HOLLOW открыт":"Портал обесточен"};
                else if(race)info=new[]{s.Rift?"A-17   /   16 ворот в скале":"Орбита   /   10 ворот", $"Норматив   {(s.Rift?Continuity.RiftLimit:Continuity.RaceLimit)} с","Без оружия. Shift — форсаж.",s.TrackBest>0?$"Рекорд    {s.TrackBest/120f:F2} с":"Уложитесь и получите допуск."};
                else if(duel)info=new[]{"Уничтожьте четыре машины.","Тревога — смените курс.","Луч стража — уйдите вбок.","ЛКМ — лазер, ПКМ — ракеты"};
                else if(s.Free)info=new[]{s.Landscape==Region.Hollow?"HOLLOW   /   жилы и провалы":s.Landscape==Region.Nexus?"Литейная и обсерватория":"Сухой док и радиаторная","F    Тайники и порталы","Tab — сменить ориентир","M — карта    /    R — к старту"};
                else info=new[]{"Уничтожьте узлы и реактор.","До выхода   45 секунд","Tab — забрать самописец","Рекорд    "+s.Record};
                for(int i=0;i<info.Length;i++)T(info[i],x+20,y+99+i*33,16,i==0?White:Muted);
                R(x+20,y+241,260,1,0x34516b);
                if(s.StoryChosen || hush)Button("M    ПЛАН ВЫЛЕТА    >",x+20,y+261,260,49,s.Brief,false,15);
                else if(iris)Button("M    СХЕМА ИРИСА    >",x+20,y+261,260,49,s.Brief,false,15);
                else if(signal)Button("M    КАРТА СКВАЖИН   >",x+20,y+261,260,49,s.Brief,false,15);
                else if(cool)Button("M    СХЕМА ПИТАНИЯ   >",x+20,y+261,260,49,s.Brief,false,15);
                else if(s.Free || race)Button(race?"L    ДРУГАЯ ТРАССА    >":"L    СМЕНИТЬ МЕСТО    >",x+20,y+261,260,49,s.ChangeLocation,false,16);
                else if(s.Choice==Activity.Meltdown && mind.Power!=GridPower.Off)
                {
                    T("ПИТАНИЕ   /   СЕКТОР 07",x+20,y+262,15,Cyan,0,true);
                    T(mind.Power==GridPower.Main?"Магистраль открыта":"Сухой док   /   +20 брони",x+20,y+289,16,White);
                }
                else if(shift && mind.RecorderSaved)
                    Button(sprint?"L    ВЕРНУТЬСЯ К МИССИИ":"L    ЗАЕЗД НА ВРЕМЯ    >",x+20,y+261,260,49,s.ChangeShift,false,15);
                else if(shift)
                {
                    T(mind.ShiftCleared?"ШЛЮЗ ДОСТИГНУТ":"САМОПИСЕЦ",x+20,y+260,15,Gold,0,true);
                    T("Доставьте его к шлюзу",x+20,y+288,15,Muted);
                }
                else if(escort)
                {
                    T(mind.EscortAvailable?$"ЗА ДОСТАВКУ   +{Continuity.EscortFee} ЖУЧКОВ":mind.EscortPaid?"РЕЙС ВЫПОЛНЕН":"ПРОБНЫЙ ВЫЛЕТ",x+20,y+260,15,Gold,0,true);
                    T(mind.Escort.Active?(mind.Escort.Loaded?"Кварц на борту":"Транспорт на связи"):
                        mind.EscortAvailable?"Выданы резервные корпуса":mind.EscortPaid?"Повтор без награды":"Задание после запуска Genesis",x+20,y+288,15,Muted);
                }
                else if(haul && !s.CanPlan)
                {
                    T("ТРЮМ ЗАПОЛНЕН",x+20,y+260,15,ship.Tint,0,true);
                    T("Для 4 ед. выберите Warden",x+20,y+288,15,Muted);
                }
                else if(s.CanPlan)Button($"C    КВАРЦ     {s.Planned} / {ship.Hold}    >",x+20,y+261,260,49,s.CycleLoad,false,16);
                else
                {
                    T(mind.Unlocked?"ДОПУСК ПОЛУЧЕН":"КВАЛИФИКАЦИЯ",x+20,y+263,16,mind.Unlocked?Cyan:Gold,0,true);
                    T(mind.Unlocked?"NEXUS   /   локальная копия":"Нужна гонка или бой",x+20,y+291,15,Muted);
                }
                Button("<",m-285,mid+16,47,54,()=>s.Cycle(-1),false,24);
                Button(">",m+238,mid+16,47,54,()=>s.Cycle(1),false,24);
                R(0,h-144,w,144,Ink,.955f);R(0,h-145,w,1,0x305069);
                Button("O   ОСТЫВАНИЕ",30,h-134,185,36,()=>s.Choose(Activity.Cooling),cool,15);
                Button("P   ЭХО В КАМНЕ",222,h-134,182,36,()=>s.Choose(Activity.Resonance),signal,15);
                Button("Z   ТИШИНА",w-358,h-134,160,36,()=>s.Choose(Activity.Silence),hush,15);
                Button("K   ВИТРАЖ",w-190,h-134,160,36,()=>s.Choose(Activity.Prism),iris,15);
                if(campaign && mind.Power!=GridPower.Off)T(mind.Power==GridPower.Dock?"ДОК   /   +20 БРОНИ":mind.Gateway?"МАГИСТРАЛЬ   /   ПОЛНАЯ ТЯГА":"ЛИНИЯ ЖДЁТ ПОРТАЛ",w-42,h-164,14,Cyan,1,true);
                if(s.MessageTime>0)
                {
                    R(m-306,h-184,612,36,Ink,.94f);
                    T(s.Message,m,h-177,15,Gold,.5f);
                }
                Button("F4   ГЛАВА II",m-225,h-134,137,36,s.OpenStories,s.StoryChosen && s.Choice!=Activity.SolarWake,15);
                Button(mind.Atlas.SunstoneSaved?"F7   ОРБИТА   /   OK":"F7   ОРБИТА",m-81,h-134,158,36,()=>s.Choose(Activity.SolarWake),s.Choice==Activity.SolarWake,15);
                Button("I    ОСМОТР",m+84,h-134,132,36,s.ToggleInspect,false,15);
                Button("СВОБОДНЫЙ",30,h-86,122,54,()=>s.Choose(Activity.Explore),s.Free,14);
                Button("MELTDOWN",160,h-86,116,54,()=>s.Choose(Activity.Meltdown),s.Choice==Activity.Meltdown,14);
                Button("H   СДВИГ",284,h-86,120,54,()=>s.Choose(Activity.Shift),shift,15);
                Button(s.ResumeStory || hush && mind.QuietRecord==1 || (iris && mind.ChoirMask!=0) || signal && mind.BoreMask!=0?"ПРОДОЛЖИТЬ   /   ENTER":escort && mind.Escort.Active?"ПРОДОЛЖИТЬ   /   ENTER":campaign&&!mind.Unlocked?"К ИСПЫТАНИЮ":campaign?(mind.Active?"ПРОДОЛЖИТЬ":"УСТАНОВИТЬ СКРИМ"):"ВЫЛЕТ    /    ENTER",
                    m-178,h-90,356,62,()=>{if(campaign&&!mind.Unlocked)s.Choose(Activity.Racing);else s.Launch();},true,19);
                if(campaign && mind.Unlocked && !mind.Active)
                {
                    Button("РЕМОНТ   "+mind.RepairPrice(s.Index),w-372,h-86,138,54,s.Service,false,15);
                    Button("U    МАСТЕРСКАЯ",w-222,h-86,192,54,s.Workshop,false,15);
                }
                else T(escort && mind.Escort.Active?"КОРПУС В РЕЙСЕ":"A / D     ВЫБОР КОРПУСА",w-42,h-70,16,Muted,1,true);
                return;
            }
            var room=s.Room;
            if(s.Mode==ScreenMode.Network || room!=null && s.Mode==ScreenMode.Report)
            {
                float x=m-410,y=mid-228;
                bool result=s.Mode==ScreenMode.Report;
                bool fight=s.Duel;
                R(0,0,w,h,Ink,.65f);R(x-30,y-18,880,492,Ink,.98f);R(x-30,y-18,880,3,Cyan);
                T((fight?"СЕКТОР 07":s.TrackName.ToUpperInvariant())+"     /     2 ПИЛОТА     /     ЛОКАЛЬНАЯ СЕТЬ",x,y+6,15,Cyan,0,true);
                string title=result?room.Result==4?"ВРЕМЯ ВЫШЛО":room.Result==3?"НИЧЬЯ":room.Won?"ПОБЕДА":fight?"ПОБЕДА СОПЕРНИКА":"СОПЕРНИК ФИНИШИРОВАЛ ПЕРВЫМ":
                    room==null?fight?"БОЕВАЯ ДУЭЛЬ":"ГОНКА НА ДВОИХ":room.Other<0?room.Host?"КОМНАТА ОТКРЫТА":"ПОДКЛЮЧЕНИЕ…":"ПИЛОТЫ НА СТАРТЕ";
                T(title,x,y+40,30,White,0,true);
                if(room==null)
                {
                    void Track(bool alt){s.Choose(Activity.Racing);if(alt!=s.Rift)s.ChangeLocation();}
                    Button("ВЕРТИКАЛЬ",x+344,y+34,139,48,()=>Track(false),!fight && !s.Rift,15);
                    Button("РАЗЛОМ",x+491,y+34,136,48,()=>Track(true),!fight && s.Rift,15);
                    Button("ДУЭЛЬ",x+635,y+34,185,48,()=>s.Choose(Activity.Deathmatch),fight,16);
                }
                T(result?fight?$"Счёт    {s.Game.Kills} : {room.Enemy.Kills}      /      {room.Tick/120f:F1} с":$"Время заезда    {room.Tick/120f:F3} с":
                    fight?"Первый до 5 уничтожений или лидер через 3 минуты. ЛКМ — лазер, ПКМ — залп.":
                    $"{(s.Rift?16:10)} ворот по порядку. Первый на финише побеждает. Лимит 3 минуты.",x,y+98,18,Ice);
                R(x,y+140,820,1,0x34516b);
                if(room==null)
                {
                    float b=m+23;
                    T("01     ВЕДУЩИЙ",x,y+164,16,Cyan,0,true);
                    T("02     ВТОРОЙ ПИЛОТ",b,y+164,16,Gold,0,true);
                    T("Выберите свой сетевой адрес",x,y+196,17,Muted);
                    T("Введите адрес ведущего",b,y+196,17,Muted);
                    Button(s.Addresses[s.InterfaceIndex]+"     >",x,y+234,380,51,()=>s.InterfaceIndex=(s.InterfaceIndex+1)%s.Addresses.Count,false,20);
                    R(b,y+234,315,51,0x122938);R(b,y+283,315,2,Cyan);
                    T(s.Destination.Length==0?"192.168.…":s.Destination+(((int)(s.Clock*2)&1)==0?"|":""),b+14,y+246,20,s.Destination.Length==0?Muted:White);
                    Button("СБРОС",b+321,y+234,66,51,()=>s.Destination="",false,13);
                    Button("СОЗДАТЬ КОМНАТУ",x,y+300,380,54,()=>s.Connect(true),true,17);
                    Button("ВОЙТИ    /    ENTER",b,y+300,387,54,()=>s.Connect(false),false,17);
                    T(s.MessageTime>0?s.Message:"Корпус    /    "+s.Hull.Name,x,y+410,17,s.MessageTime>0?Gold:Muted,0,true);
                }
                else if(room.Other<0)
                {
                    T(room.Host?"Сообщите второму пилоту этот адрес":"Соединяемся с ведущим",m,y+175,19,Ice,.5f);
                    T(room.Address,m,y+220,44,White,.5f,true);
                    T(room.Host && room.Address=="127.0.0.1"?"Этот адрес работает только на одном компьютере":"Оба компьютера должны быть в одной сети",m,y+302,17,Gold,.5f);
                    T("Корпус    /    "+s.Hull.Name,x,y+410,17,Muted,0,true);
                }
                else
                {
                    for(int i=0;i<2;i++)
                    {
                        bool mine=i==0,ready=mine?room.MeReady:room.ThemReady;
                        var ship=mine?s.Hull:Hull.All[room.Other];
                        float a=mine?x:m+15;
                        R(a,y+163,395,119,0x102636);R(a,y+163,3,119,mine?Cyan:Gold);
                        T(mine?"ВАШ КОРАБЛЬ":"СОПЕРНИК",a+19,y+177,14,mine?Cyan:Gold,0,true);
                        T(ship.Name,a+19,y+203,22,White,0,true);
                        T(result?fight?$"Уничтожено    {(mine?s.Game.Kills:room.Enemy.Kills)}":$"Ворота    {(mine?s.Game.Gate:room.TheirGate)} / {s.Game.Map.Gates.Count}":ready?"Готов":"Подготовка",a+19,y+246,17,ready?Cyan:Ice);
                    }
                    if(room.Closed)T("Соперник вышел. Результат матча сохранён на экране.",m,y+312,18,Muted,.5f);
                    else if(!room.MeReady)Button(result?"РЕВАНШ    /    ENTER":"ГОТОВ    /    ENTER",x,y+300,820,54,room.Confirm,true);
                    else T("Ждём готовности второго пилота",m,y+315,18,Cyan,.5f,true);
                    T("Матч не влияет на кампанию",x,y+410,17,Muted);
                }
                Button("В АНГАР    /    ESC",x+577,y+396,243,49,s.Leave,false,16);
                return;
            }
            if(s.Mode==ScreenMode.Workshop)
            {
                var mind=s.Profile;
                var current=mind.Installed(s.Index);
                float x=m-420,y=mid-287;
                R(0,0,w,h,Ink,.8f); R(x-36,y-14,912,604,Ink);
                R(x-36,y-14,912,3,Cyan);
                T("МАСТЕРСКАЯ   /   "+s.Hull.Name,x,y+17,24,White,0,true);
                T(mind.Bugs+"   ЖУЧКОВ",x+840,y+22,18,Gold,1,true);
                T("Один модуль на корпус. При замене возвращается половина цены старого.",x,y+75,17,Ice);
                string[] info={"","Скорость без груза   "+s.Hull.Speed+" → "+Round(s.Hull.Speed*1.12f)+" м/с",
                    "Щит при вылете   35 → 70","Ракеты при вылете   6 → 12"};
                for(int i=1;i<=3;i++)
                {
                    var part=(Module)i;
                    float row=y+123+(i-1)*94;
                    bool installed=part==current;
                    R(x,row,840,82,installed?0x143b47u:0x112638u);
                    R(x,row,3,82,installed?Cyan:Muted);
                    T(Continuity.PartName(part),x+22,row+11,20,installed?Cyan:White,0,true);
                    T(info[i],x+22,row+45,16,Muted);
                    T($"{Continuity.Cost(part)} Ж",x+518,row+30,17,Gold,1,true);
                    if(installed)T("УСТАНОВЛЕНО",x+692,row+29,16,Cyan,.5f,true);
                    else
                    {
                        string verb=current==Module.Empty?"КУПИТЬ":"ЗАМЕНИТЬ";
                        Button(verb+"    −"+mind.Price(s.Index,part)+" Ж",x+564,row+15,255,51,()=>s.Equip(part),false,16);
                    }
                }
                T(s.MessageTime>0?s.Message:"Только для кампании. При потере корабля модуль пропадает.",x,y+429,17,s.MessageTime>0?Gold:Muted);
                if(current!=Module.Empty)
                    Button("ПРОДАТЬ МОДУЛЬ    +"+Continuity.Cost(current)/2+" Ж",x,y+496,334,56,()=>s.Equip(Module.Empty),false,16);
                Button("В АНГАР    /    ESC",x+492,y+496,348,56,()=>s.Mode=ScreenMode.Bay,true,17);
                return;
            }
            if(s.Mode==ScreenMode.Archive)
            {
                var a=s.Profile;
                float x=m-385,y=mid-293;
                R(0,0,w,h,Ink,.79f);R(x-36,y-14,842,611,Ink);
                R(x-36,y-14,842,3,Cyan);
                T("АРХИВ   /   "+a.Code,x,y+14,29,White,0,true);
                T("NEXUS     •     УЗЕЛ 01",x+764,y+24,15,Cyan,1,true);
                T("После Раскола единого Разума ты стал самостоятельным фрагментом.",x,y+76,19);
                T("Пока ты помнишь себя, любой исправный корпус может стать твоим.",x,y+107,19);
                string[] names={"01     ДОПУСК","02     ПЕРЕМЫЧКА","03     ПОРТАЛ","04     GENESIS","05     ПРИЗМА","B      РАЗРЫВ","H      СДВИГ","O      ОСТЫВАНИЕ","P      ЭХО В КАМНЕ","K      ВИТРАЖ","Z      ТИШИНА"};
                string[] lines={
                    a.Unlocked?((a.Qualification&3)==3?"Гонка и бой пройдены":(a.Qualification&1)!=0?"Охрана обезврежена":"Пройден тоннель"):"Победи в бою или уложись в норматив трассы",
                    a.Drive?"Привод установлен. Открыт прямой путь в док":"Доставь привод через обходную шахту",
                    a.Gateway?"Открыт проход в HOLLOW. Тяга в гроте ниже":"Доставь стабилизатор на западную станцию",
                    a.Child!=0?$"DS-{a.Child} активен. Материал доставил {a.Code}":"Доставь кварц из HOLLOW на площадку сборки",
                    a.Lift?"Верхняя штольня открыта. Путь к кварцу короче":"Верни призму в литейную и запусти подъёмник",
                    a.EscortPaid?$"DS-{a.Child} завершил первый рейс":a.Escort.Active?"Транспорт ждёт. Продолжи рейс в ангаре":
                        a.Child!=0?$"Проведи DS-{a.Child} через HOLLOW":"Пройди тренировку или создай разум в Genesis",
                    a.RecorderSaved?(a.BestEvacuation>0?$"Заезд через кальдеру    {a.BestEvacuation/120f:F2} с":"Запись спасена. В «Сдвиге» нажмите L"):
                        a.ShiftCleared?"Эвакуация завершена. Найдите самописец":"Проверьте буровую и вернитесь к шлюзу",
                    a.Power==GridPower.Main?"Магистраль открыта. Груз идёт на полной тяге":
                        a.Power==GridPower.Dock?"Ремонтный док восстанавливает до 20 брони":"Найдите утечку и подайте питание на одну линию",
                    a.ContactLogged?"Ответ Ловца записан. Он помнит ваш код, "+a.Code:a.BoreMask==7?"На частоте зондов слышен четвёртый голос":
                        a.BoreMask>0?$"Принято сигналов    {Continuity.Scans(a.BoreMask)} / 3    •    Продолжите поиск":"Найдите три скважины в глубине A-17",
                    a.IrisCleared?"Матка замолчала. Ирис передаёт координаты":
                    a.ChoirMask==3?"Открыт путь к сердцу Ириса":a.ChoirMask>0?"Остался один хор":"Ирис ждёт ответа из глубины A-17",
                    a.DeliveredParcel?"Контейнер доставлен. Продолжение в F4":a.HasParcel?"Поднят контейнер с вашим кодом   /   "+a.Code:a.QuietRecord==1?"Сигнал у стекла":"Подайте импульс в темноте"};
                for(int i=0;i<names.Length;i++)
                {
                    bool done=i==10?a.HasParcel:i==9?a.IrisCleared:i==8?a.ContactLogged:i==7?a.Power!=GridPower.Off:i==6?a.ShiftCleared:i==5?a.EscortPaid:i==0?a.Unlocked:i==4?a.Lift:a.Completed>=i;
                    float yy=y+145+i*27;
                    R(x,yy,764,1,0x294455);
                    T(names[i],x,yy+7,16,done?Cyan:Muted,0,true);
                    T(lines[i],x+202,yy+6,17,done?White:Muted);
                }
                T($"Доставки    {a.Completed}       /       Потеряно корпусов    {a.Losses}       /       Создано разумов    {a.Generation}",x,y+450,16,Gold);
                T(a.Future!=Ending.None?"Итог главы II    /    "+Sortie.FutureName(a.Future)+"    •    F5    Бортовой журнал":"L    Сканировать в полёте     /     F5    Бортовой журнал",x,y+473,15,Cyan);
                Button("В АНГАР     /     ESC",x,y+516,765,53,()=>s.Mode=ScreenMode.Bay,true);
                return;
            }
            if(s.Mode==ScreenMode.Help)
            {
                R(0,0,w,h,Ink,.85f); float x=m-388,y=mid-314;
                R(x-35,y-15,846,658,Ink); R(x-35,y-15,846,3,Cyan);
                T("ПАРАМЕТРЫ ПОЛЁТА",x,y+12,32,White,0,true);
                var keys=new[]{"W / S    A / D","Пробел / Ctrl","Мышь    Q / E","Shift / X","ЛКМ / ПКМ","V / Esc","R","Tab"};
                var actions=new[]{"Ход и стрейф","Подъём и спуск","Прицел и крен","Форсаж и тормоз","Лазер и залп","Камера и пауза","К старту в свободном полёте","Режим в ангаре"};
                for(int i=0;i<keys.Length;i++)
                { T(keys[i],x,y+82+i*40,17,Cyan,0,true); T(actions[i],x+140,y+82+i*40,17,Ice); }
                float r=x+450;
                T("ЧУВСТВИТЕЛЬНОСТЬ",r,y+79,15,Muted,0,true);
                Button("-",r,y+108,52,40,()=>s.Sensitivity=Max(.3f,s.Sensitivity-.1f));
                T(s.Sensitivity.ToString("F1"),r+153,y+115,20,White,.5f,true);
                Button("+",r+254,y+108,52,40,()=>s.Sensitivity=Min(2.4f,s.Sensitivity+.1f));
                T("УГОЛ ОБЗОРА",r,y+168,15,Muted,0,true);
                Button("-",r,y+197,52,40,()=>s.Fov=Max(60,s.Fov-5));
                T(s.Fov+"°",r+153,y+204,20,White,.5f,true);
                Button("+",r+254,y+197,52,40,()=>s.Fov=Min(100,s.Fov+5));
                Button(s.Invert?"ИНВЕРСИЯ   ВКЛ":"ИНВЕРСИЯ   ВЫКЛ",r,y+269,306,44,()=>s.Invert=!s.Invert);
                Button(s.Quiet?"ЗВУК   ВЫКЛ":"ЗВУК   ВКЛ",r,y+325,306,44,()=>s.Quiet=!s.Quiet);
                Button(s.DimIris?"Y    ИРИС   /   ТИХИЙ СВЕТ":"Y    ИРИС   /   ПЕРЕЛИВЫ",r,y+374,306,33,()=>s.DimIris=!s.DimIris,false,14);
                R(x,y+411,766,1,0x35546a);
                T("Z — «Тишина». F — импульс или груз. K — «Витраж». Y — свет Ириса. P — «Эхо в камне».",x,y+418,17);
                T("Напарник     3   Атака     4   Разведка     5   Защита     6   Привод      /      G   Способность",x,y+445,17);
                T("C — объём груза. M — карта. Tab — маршрут. L в ангаре — место или трасса.",x,y+472,17);
                T("F8   Кампания     F2   Вселенная     F3   Оснащение     F4   Глава II     7 / 8   Модули",x,y+499,17,Cyan);
                T("SciFi Reactor Core   /   iedalton, CC BY 4.0   /   Credits.txt",x,y+530,15,Muted);
                Button("НАЗАД    /    ESC",x,y+559,760,55,()=>{s.Mode=s.Behind;s.Save();},true);
                return;
            }
            var game=s.Game;
            if(game==null)return;
            if(s.Mode==ScreenMode.Disconnect)
            {
                R(0,0,w,h,Ink,.68f);R(m-305,mid-117,610,234,Ink);
                T("ПОКИНУТЬ МАТЧ?",m,mid-86,27,White,.5f,true);
                T("Время идёт. При выходе матч завершится для обоих.",m,mid-30,17,Gold,.5f);
                Button("ВЕРНУТЬСЯ    /    ESC",m-270,mid+30,257,54,s.Resume,true,16);
                Button("ВЫЙТИ    /    TAB",m+13,mid+30,257,54,s.Leave,false,16);
                return;
            }
            if(s.Mode==ScreenMode.Map)
            {
                if(!click)s.Chart.Draw(ui,m,mid);
                if(game.CanSelectShaft)Button("TAB    СМЕНИТЬ ПУТЬ",m+201,mid+159,309,43,()=>{game.ToggleRoute();s.RefreshChart();},false,15);
                else if(game.CanTune)Button("TAB    СМЕНИТЬ ЧАСТОТУ",m+201,mid+159,309,43,()=>{game.ToggleRoute();s.RefreshChart();},false,15);
                else if(game.Cooling && !s.Briefing)Button("TAB    ВЫБРАТЬ ЛИНИЮ",m+201,mid+159,309,43,()=>{game.ToggleRoute();s.RefreshChart();},false,15);
                else if(game.CanDivert)Button("TAB    СМЕНИТЬ ПУТЬ",m+201,mid+159,309,43,()=>{game.ToggleRoute();s.RefreshChart();},false,15);
                else if(game.LoadedRun)
                {
                    if(game.CanBypass)Button("TAB    СМЕНИТЬ ПУТЬ",m+201,mid+159,309,43,()=>{game.ToggleRoute();s.RefreshChart();},false,15);
                    else T("В КОЛЬЦЕ ДАТЧИКА",m+355,mid+169,15,Gold,.5f,true);
                }
                Button(s.Briefing?"M    В АНГАР":"M     ПРОДОЛЖИТЬ",m+201,mid+216,309,55,s.CloseMap,true,17);
                return;
            }
            if(s.Mode==ScreenMode.ConfirmLoss)
            {
                R(0,0,w,h,Ink,.84f); R(m-298,mid-168,596,336,Ink);
                R(m-298,mid-168,596,3,Red);
                T("ПОКИНУТЬ КОРПУС?",m,mid-134,29,White,.5f,true);
                T(game.P.Ship.Name+"   /   В трюме   "+game.Hold,m,mid-75,18,Gold,.5f,true);
                T("Корабль, его улучшение и груз будут потеряны.",m,mid-35,18,Ice,.5f);
                T("Останутся разум, жучки и принятые доставки.",m,mid-3,18,Ice,.5f);
                Button("ОТМЕНА   /   ESC",m-265,mid+69,245,55,()=>s.Mode=ScreenMode.Pause,true);
                Button("ПОКИНУТЬ КОРПУС",m+20,mid+69,245,55,s.ConfirmLoss,false,16);
                return;
            }
            if(s.Mode==ScreenMode.Pause || s.Mode==ScreenMode.Report)
            {
                bool pause=s.Mode==ScreenMode.Pause, won=game.State==Phase.Won;
                R(0,0,w,h,Ink,.73f); R(m-242,mid-211,484,422,Ink,.99f); R(m-242,mid-211,484,3,pause||won?Cyan:Red);
                T(pause?"ПАУЗА":game.Burnout?"ПЕРЕГРЕВ":game.TimedOut?"ШЛЮЗ ЗАКРЫТ":won?"ВЫЛЕТ ЗАВЕРШЁН":"СИГНАЛ ПОТЕРЯН",m,mid-173,34,White,.5f,true);
                bool expedition=game.Kind==Activity.Campaign;
                bool saveEscort=game.Escorting && !game.Practice;
                bool home=s.ReportToBay;
                bool chain=!pause && s.TurnPage;
                string result=game.Story?(pause?game.StoryObjective:won?game.StoryResult:game.LossMessage):game.Silent?(pause?game.QuietObjective:won?"На контейнере ваш код   /   "+game.Profile.Code:"Дозорный прервал сигнал"):
                    game.Prism?(pause?game.IrisObjective:won?"Ирис передал координаты второго сердца":game.Throne?"Возврат к сердцу Ириса":"Состояние хоров сохранено"):
                    game.Listening?(pause?game.SignalObjective:won?"Ловец передал ваш код ещё до первого запроса":$"Сигналы сохранены    {game.Readings} / 3"):game.Cooling?(pause?game.CoolingObjective:won?"Питание   /   "+game.Profile.GridName:game.Burnout?"Кольцо не выдержало перегрева":"Корабль потерян"):game.Sprint?$"Эвакуация    /    {game.Gate} из 11    /    {game.Time:F2} с":
                    game.Shifting?(pause?game.ShiftObjective:won?(game.Carrying?"Запись спасена":"Шлюз достигнут")+
                        $"    /    {game.QuakeAge:F1} с":game.TimedOut?"Время эвакуации истекло":"Корабль потерян"):game.Escorting?(pause?game.Instruction:won?game.Callsign+"   /   Кварц доставлен"+
                    (game.Practice?"":"   +"+game.Payout+" жучков"):game.CourierHP==0?"Транспорт потерян":"Корабль прикрытия уничтожен"):game.Drill?$"Кварц    {game.Hold} ед.     /     {game.Run.Ticks/120f:F1} с     /     Урон    {game.Run.Damage}":expedition?(pause?game.Instruction:won?$"Скрим выполнен     +{game.Payout} жучков":
                    game.Profile.Active?"Ошибка записи. Сохранён прошлый рейс":game.Payout>0?"Оплата сохранена. Корпус потерян":"Копия активна. Груз утерян"):
                    game.Kind==Activity.Racing?$"Ворота    {game.Gate} / {game.Map.Gates.Count}     •     {game.Time:F2} с":
                    $"{game.Kills} сбито     /     {game.Score} очков     /     {game.Time:F1} с";
                T(result,m,mid-109,18,Ice,.5f);
                if(won && expedition && game.DockRepair>0)T($"Бесплатный ремонт   +{game.DockRepair} брони",m,mid-84,16,Cyan,.5f,true);
                if(won && game.Kind==Activity.Meltdown && game.Carrying)T("Самописец доставлен    +750",m,mid-84,16,Gold,.5f,true);
                string action=pause?"ПРОДОЛЖИТЬ":chain?(s.NextPassage==Passage.Epilogue?"ЭПИЛОГ":won && !s.Optional?"ДАЛЬШЕ":"К КАМПАНИИ")+"    /    ENTER":
                    home?"В АНГАР    /    ENTER":s.Guided?"ПОВТОРИТЬ    /    ENTER":"ЕЩЁ ВЫЛЕТ";
                Button(action,m-195,mid-56,390,50,()=>{if(pause)s.Resume();else s.ReportAction();},true);
                if(pause && saveEscort)T("Оба корабля останутся здесь до возвращения",m,mid+19,16,Muted,.5f);
                else if(pause && !expedition) Button("ЗАНОВО   /   R",m-195,mid+6,390,48,s.Launch);
                else if(pause)Button("ПОКИНУТЬ КОРПУС…",m-195,mid+6,390,48,()=>s.Mode=ScreenMode.ConfirmLoss,false,16);
                else if(chain && won)T(s.NextPassage==s.Reading && !s.Optional?"ПРОВЕРЬТЕ ЗАПИСЬ ПРОФИЛЯ":
                    s.NextPassage==Passage.Epilogue?"ЭПИЛОГ    /    "+Sortie.FutureName(s.Profile.Future):
                    (game.Shifting && game.Carrying?"ЗАЕЗД ОТКРЫТ     •     ":"")+"ДАЛЕЕ    /    "+Session.Title(s.NextPassage),m,mid+19,16,Cyan,.5f,true);
                else if(game.Raid)T(won?game.StoryWriteFailed?"ПРОВЕРЬТЕ ДОСТУП К ПРОФИЛЮ":"АРТЕФАКТ   /   A-17":game.Stolen?"ENTER   /   ОТ КАМНЯ":"ENTER   /   ПОВТОРИТЬ ВЫЛЕТ",m,mid+19,15,Cyan,.5f,true);
                else if(game.Story)T(won?"F4    /    ЖУРНАЛ ГЛАВЫ":"ENTER    /    К КОНТРОЛЬНОЙ ТОЧКЕ",m,mid+19,15,Cyan,.5f,true);
                else if(game.Silent)T(won?"F4    /    ОБРАТНЫЙ РЕЙС В NEXUS":"ENTER    /    ПОВТОРИТЬ ВЫЛЕТ",m,mid+19,15,won?Cyan:Muted,.5f,true);
                else if(game.Prism)T(won?("МАТКА ПОВЕРЖЕНА   /   "+game.Time.ToString("F1")+" с"):
                    "ENTER    /    К КОНТРОЛЬНОЙ ТОЧКЕ",m,mid+19,15,won?Cyan:Muted,.5f,true);
                else if(game.Listening)T(won?("ОТВЕТ   /   "+game.Profile.Code+"   /   ИСТОЧНИК НЕИЗВЕСТЕН"):
                    "ПОВТОР С ПОСЛЕДНЕГО ЗОНДА",m,mid+19,15,won?Cyan:Muted,.5f,true);
                else if(game.Cooling)T(won?(game.Feed==GridPower.Main?"ОТКРЫТ ПРЯМОЙ ПУТЬ   /   ПОЛНАЯ ТЯГА":"ДОК   /   ДО +20 БРОНИ ПОСЛЕ ДОСТАВКИ"):
                    "РЕШЕНИЕ НЕ ИЗМЕНИЛОСЬ",m,mid+19,15,won?Cyan:Muted,.5f,true);
                else if(game.ShiftWriteFailed)T("ОШИБКА ЗАПИСИ   /   ПРОВЕРЬТЕ ДИСК",m,mid+19,16,Red,.5f,true);
                else if(game.Sprint)T(game.PreviousTime==0 || game.Ticks<game.PreviousTime?"НОВЫЙ РЕКОРД":$"ЛУЧШЕЕ ВРЕМЯ    {s.Profile.BestEvacuation/120f:F2} с",m,mid+19,16,Cyan,.5f,true);
                else if(game.Shifting)T(won && game.Carrying?"ЗАЕЗД ОТКРЫТ   /   В АНГАРЕ H, ЗАТЕМ L":
                    won?"ПОСЛЕ ОБВАЛА TAB   /   К САМОПИСЦУ":"M   /   ВЫБЕРИТЕ ПУТЬ НА КАРТЕ",m,mid+19,15,Gold,.5f,true);
                else if(game.Escorting)T(won?(game.Run.Alert?"ТРЕВОГА":"ТИХАЯ ДОСТАВКА")+
                    $"   /   {game.Time:F1} с   /   БРОНЯ   {game.CourierHP}":game.Practice?"ТРЕНИРОВКА   /   БЕЗ ПОТЕРЬ":"ПАМЯТЬ "+game.Callsign+" СОХРАНЕНА",
                    m,mid+19,16,game.Run.Alert?Gold:Cyan,.5f,true);
                else if(game.Drill || expedition && won && game.Run.Ticks>0)
                    T((game.Run.UsedLift?"ПОДЪЁМНИК":"ОБХОД")+"   /   "+(game.Run.Alert?"ТРЕВОГА":"БЕЗ ТРЕВОГИ")+
                        (game.Drill?"":$"   /   {game.Run.Ticks/120f:F1} с    −{game.Run.Damage}"),m,mid+19,16,game.Run.Alert?Gold:Cyan,.5f,true);
                else if(expedition)T(!won?(game.Profile.Active?"Попробуйте перезапуск":"Загружен резервный корпус"):game.Job==0?$"До дока   {game.DetourMeters} м   →   {game.DirectMeters} м":game.Job==1?"ПОРТАЛ HOLLOW АКТИВЕН":game.Survey?"A-17   /   ПОДЪЁМНИК ВКЛЮЧЁН":"GENESIS   /   DS-"+game.Profile.Child,m,mid+19,16,Gold,.5f,true);
                else if(game.Trial && won)T(s.Profile.Unlocked?"ДОПУСК В КАМПАНИЮ ПОЛУЧЕН":"ОШИБКА ЗАПИСИ",m,mid+20,16,Gold,.5f,true);
                else T(won ? "ЛУЧШИЙ СЧЁТ    "+Math.Max(s.Record,game.Score) :
                    (game.P.Armor<=0 ? "КОРПУС РАЗРУШЕН" : "ВРЕМЯ ВЫШЛО"),m,mid+22,16,Muted,.5f,true);
                if(chain && won)
                {
                    T(s.NextPassage==s.Reading && !s.Optional?"Задание не записано":s.Answer,m,mid+62,15,Gold,.5f);
                    Button("В АНГАР   /   TAB",m-195,mid+89,390,33,s.Dock,false,14);
                }
                else if(!home || pause) Button(expedition || saveEscort?"ОТЛОЖИТЬ РЕЙС   /   TAB":"В АНГАР   /   TAB",m-195,mid+66,390,48,s.Dock);
                else T(game.Profile.Code+"     /     "+game.Profile.Bugs+" ЖУЧКОВ",m,mid+79,16,Muted,.5f);
                if(pause && (expedition || saveEscort) && s.Profile.Status.Length>0)T(s.Profile.Status,m,mid-85,15,Red,.5f);
                Button("УПРАВЛЕНИЕ   /   F1",m-195,mid+126,390,48,Help);
                return;
            }
            if(click) return;
            if(game.BlastScene){BlastHud(s,ui);return;}
            if(game.FinaleScene){FinaleHud(s,ui);return;}
            if(game.ShowingRecord){RecordHud(s,ui);return;}
            Pilot p=game.P;
            bool exit=game.State==Phase.Escape;
            if(game.Hurt>0)
            {
                float a=game.Hurt*2.4f;
                R(0,0,9,h,Red,a);R(w-9,0,9,h,Red,a);R(0,0,w,9,Red,a);R(0,h-9,w,9,Red,a);
            }
            R(25,24,357,75,Ink,.86f);
            R(25,24,3,75,exit?Gold:Cyan);
            T(game.Map.Area(p.Pos),44,34,15,Muted,0,true);
            T(game.Objective,44,59,game.Escorting || game.Cooling || game.Listening || game.Prism || game.Silent || game.Story?18:20,White,0,true);
            if(s.HasMap)
            {
                R(w-246,76,220,32,Ink,.82f);
                T(game.Silent?"M    /    ЛОКАТОР":game.Racing?"M    /    СХЕМА ТРАССЫ":"M    /    КАРТА МИРА",w-136,83,15,Cyan,.5f,true);
                if(game.CanReserve)
                {
                    R(w-246,112,220,32,Ink,.82f);
                    T($"C    КВАРЦ   {s.Profile.Booked} / {p.Ship.Hold}     +{s.Profile.Quote(s.Profile.Booked)} Ж",w-136,119,15,Gold,.5f,true);
                }
            }
            if(game.Rupture)ShiftHud(s,ui);
            if(game.Prism)IrisHud(s,ui);
            if(game.Silent)QuietHud(s,ui);
            if(game.Story)StoryHud(s,ui);
            if(game.Analysing)ScanHud(s,ui);
            if(game.WorldAfter!=Ending.None)
            {
                R(w-246,114,220,32,Ink,.84f);
                T(Sortie.FutureName(game.WorldAfter),w-136,121,15,Cyan,.5f,true);
            }
            if(game.Fault!=Failure.Sound)
            {
                R(w-305,123,279,66,Ink,.95f);
                T(game.FaultName+"   /   СБОЙ",w-165,130,15,Red,.5f,true);
                T("X + U     Ремонт     2 с",w-165,154,15,White,.5f);
                R(w-305,186,279*game.PatchTicks/240f,3,Cyan);
            }
            if(game.Listening)Receiver(s,ui);
            if(game.Cooling)CoolingHud(s,ui);
            if(game.FullThrust)
            {
                R(m-161,27,322,40,Ink,.91f);
                T("МАГИСТРАЛЬ   /   ПОЛНАЯ ТЯГА",m,37,16,Cyan,.5f,true);
            }
            if(exit)
            {
                R(m-207,24,414,72,Ink,.92f);
                T(game.Remaining.ToString("F1")+" с",m,27,30,game.Remaining<10?Red:Gold,.5f,true);
                T(game.Carrying?"САМОПИСЕЦ НА БОРТУ    +750":game.Salvage?"TAB    СРАЗУ К ВЫХОДУ":"TAB    ЗАБРАТЬ САМОПИСЕЦ    +750",m,68,15,Ice,.5f,true);
            }
            R(w-246,24,220,48,Ink,.79f);
            int left=game.IsDuel?(PairMatch.Limit-room.Tick+119)/120:0;
            T(game.Story?game.StoryLabel:game.IsDuel?$"ДУЭЛЬ     {left/60}:{left%60:D2}":room!=null?$"{game.Time:F1} с    /    180 с":game.Silent?(game.AtGlass?"УЗЕЛ   /   02":game.Below?"НИЖНИЙ ПУТЬ":"ВЕРХНИЙ ПУТЬ"):game.Prism?(game.Throne?"ИРИС   /   СЕРДЦЕ":$"ХОРЫ    /    {Continuity.Scans(game.Profile.ChoirMask)} ИЗ 2"):game.Listening?$"ЭХО    /    {game.Readings} ИЗ 3":game.Cooling?"ОСТЫВАНИЕ   /   07":game.Shifting?(game.Carrying?"ЗАПИСЬ НА БОРТУ":"СДВИГ   /   A-17"):game.Sprint?$"ЗАЕЗД   /   {game.Time:F2} с":game.Escorting?$"РАЗРЫВ   /   {(game.HasQuartz?"КВАРЦ":"К ЖИЛЕ")}":game.Drill?$"КВАРЦ  {game.Hold}    /    {game.Time:F1} с":game.Kind==Activity.Campaign?$"ТРЮМ  {game.Hold}/{p.Ship.Hold}   •   {game.Profile.Bugs} Ж":game.Kind==Activity.Racing?$"{game.Time:F1} с    /    {game.Par} с":game.Free?"TAB    /    ОРИЕНТИР":$"{game.Score:D5}    /    {game.Kills} СБИТО",w-136,37,17,White,.5f,true);
            if(room!=null)
            {
                var enemy=room.Rival;
                var projected=s.Pixel(enemy.Pos,out float forward);
                float range=Distance(enemy.Pos,p.Pos);
                if(game.IsDuel && room.State==RoomState.Playing && game.Time>=.72f)
                {
                    R(m-148,24,296,54,Ink,.92f);
                    T("ВЫ",m-126,41,15,Cyan,0,true);T("ЦЕЛЬ",m+126,41,15,Gold,1,true);
                    T(game.Kills.ToString(),m-37,31,28,Cyan,.5f,true);
                    T(":",m,31,28,Muted,.5f,true);
                    T(room.Enemy.Kills.ToString(),m+37,31,28,Gold,.5f,true);
                    if(game.Down>0)
                    {
                        R(m-188,mid-53,376,106,Ink,.91f);
                        T("КОРПУС УНИЧТОЖЕН",m,mid-37,24,White,.5f,true);
                        T($"Возвращение через {game.Down/120f:F1} с",m,mid+7,19,Gold,.5f);
                    }
                    else if(game.Guard>0 || room.Enemy.Down>0)
                    {
                        R(m-153,85,306,32,Ink,.88f);
                        T(game.Guard>0?$"ЗАЩИТА    {game.Guard/120f:F1} с    /    до выстрела":"СОПЕРНИК В РЕЗЕРВЕ",m,91,15,Cyan,.5f,true);
                    }
                    if(room.InSight && game.Down==0 && forward>3 && projected.X>75 && projected.X<w-75)
                    {
                        float top=projected.Y-Min(120, h*2.2f/forward+19);
                        if(top>158 && top<h-122)
                        {
                            uint tone=room.Enemy.Guard>0?Cyan:game.HasLock?Gold:Red;
                            R(projected.X-69,top-30,138,36,Ink,.85f);
                            string mark=room.Enemy.Guard>0?"ЗАЩИТА":game.HasLock?"ЗАХВАТ":"ЦЕЛЬ";
                            T($"{mark}   {range:F0} м",projected.X,top-26,14,tone,.5f,true);
                            R(projected.X-62,top-3,124,4,0x38505c);
                            R(projected.X-62,top-3,124*Sat((room.Enemy.Armor+room.Enemy.Shield)/(enemy.Ship.Armor+35f)),4,tone);
                        }
                    }
                }
                if(!game.IsDuel && range>4 && forward>5 && projected.X>65 && projected.X<w-65 && game.Map.Visible(p.Pos,enemy.Pos))
                {
                    float top=projected.Y-Min(118, h*2.4f/forward+13);
                    if(top>110 && top<h-145 && Abs(projected.X-m)>40)
                    {
                        R(projected.X-37,top-25,74,23,Ink,.89f);
                        T($"{range:F0} м",projected.X,top-24,15,Gold,.5f,true);
                        L(projected.X-7,top,projected.X,top+6,Gold);L(projected.X+7,top,projected.X,top+6,Gold);
                    }
                }
                if(room.State!=RoomState.Playing || game.Time<.72f)
                {
                    R(m-169,27,338,88,Ink,.91f);
                    T(game.IsDuel?"ДУЭЛЬ     /     ДО 5 ОЧКОВ":$"{game.Map.CourseName}     /     {game.Map.Gates.Count} ВОРОТ",m,37,14,Muted,.5f,true);
                    T(room.State==RoomState.Loading?"ПОДГОТОВКА":room.Delay>0?Ceiling(room.Delay).ToString():"СТАРТ",m,57,34,Cyan,.5f,true);
                }
            }
            if(game.Pulse>0)
                R(25,96,357*game.Pulse,3,Cyan);
            if(game.ShowCourse && (!game.Story || game.InRadiation || Distance(game.Goal,p.Pos)>13) && !game.HeartSilent && !(game.Prism && game.InCombat && game.Map.Visible(p.Pos,game.Goal) && Vector3.Dot(p.Forward,Unit(game.Goal-p.Pos))>.975f) && !(game.Listening && (game.FragmentReady || !game.FoundSignal) && game.WithinBand) &&
                !(game.Cooling && game.Kills==Sortie.RepairDrones && game.InSocket) &&
                (!game.Free || Distance(p.Pos,game.Goal)>9) && (!game.IsDuel || game.Down==0 && room.Enemy.Down==0))
            {
                Vector2 place=s.Pixel(game.Hint,out float z);
                var d=place-new Vector2(m,mid);
                if(z<.1f && d.Length()<20) d.X=1000;
                float stretch=Max(Abs(d.X)/(m-86),Abs(d.Y)/(mid-133));
                if(stretch>1 || z<0)d/=Max(.0001f,stretch);
                place=d+new Vector2(m,mid);
                bool targetInView=(game.IsDuel && room.InSight ||
                    !game.IsDuel && (game.Kind==Activity.Deathmatch || game.Cooling || game.Listening || game.Prism || game.Silent || game.Raid) && game.Lock!=null &&
                    Distance(game.Lock.Pos,game.Goal)<1) && stretch<=1 && z>0;
                if(!targetInView)Mark(place,15,exit||game.IsDuel?Gold:Cyan);
                if(d.Length()>42 && !targetInView)
                {
                    string title=z<0 ? "ПОЗАДИ" : game.IsDuel && !room.InSight?"ПРОХОД":game.Free?"МЕТКА":game.Custom?game.Beacon : exit ? (game.Salvage?"ГРУЗ":"ШЛЮЗ") : game.State==Phase.Reactor ? "ЯДРО" : "УЗЕЛ";
                    R(place.X-44,place.Y+19,88,22,Ink,.81f);
                    T(title,place.X,place.Y+22,14,exit?Gold:Cyan,.5f,true);
                }
            }
            // Only unobstructed threats can signal. Keep the reticle and the centre clear.
            Target warning=null;
            foreach(var t in game.Targets)
            {
                if(!t.Alive || Distance(t.Pos,p.Pos)>140 || !game.Map.Visible(p.Pos,t.Pos,t!=game.Reactor))continue;
                var q=s.Pixel(t.Pos,out float d);
                if(d<2 || q.X<40 || q.Y<143 || q.X>w-40 || q.Y>h-40)
                {
                    if(t.Guard!=null && t.Guard.Engaged && (t.Guard.Aiming || Distance(p.Pos,t.Pos)<65) &&
                        (warning==null || t.Guard.Aiming || !warning.Guard.Aiming && Distance(p.Pos,t.Pos)<Distance(p.Pos,warning.Pos)))
                        warning=t;
                    continue;
                }
                float top=q.Y-Min(110, h*t.Radius/(d*Tan(s.Lens*.5f*Deg)*2)+13);
                if(t.Alien)continue; // The receiver shows both charge and health.
                uint c=game.Raid?Red:t.Hostile?Stage.Signal(t.Guard.Role):Gold;
                if(t.Guard!=null && top>142 && !(q.X<480 && top<198 && (game.RadioFlash || game.Crossfire)) && q.X>106 && q.X<w-106 &&
                    (game.Lock==t || t.Guard.Aiming || t.Guard.Breaking || d<60))
                {
                    string name=t.Guard.Role==GuardRole.Hunter?"ПЕРЕХВАТЧИК":t.Guard.Role==GuardRole.Flanker?"ФЛАНКЕР":"СТРАЖ";
                    string tag=t.Guard.Aiming?"ЗАРЯД":t.Guard.Breaking && game.Lock!=t?"ЗАСАДА":game.Lock==t?"ЗАХВАТ":t.Guard.State==Posture.Chase?"ПОГОНЯ":$"{Distance(p.Pos,t.Pos):F0} м";
                    R(q.X-98,top-26,196,26,Ink,.9f);
                    R(q.X-98,top-26,3,26,c);
                    T(name,q.X-86,top-21,14,White,0,true);
                    T(tag,q.X+88,top-21,13,t.Guard.Aiming?Gold:c,1,true);
                    if(t.Guard.Aiming)R(q.X-98,top-29,196*t.Guard.Charge,3,Gold);
                    R(q.X-98,top,196,4,0x384354);R(q.X-98,top,196*t.Hp/t.MaxHp,4,c);
                    continue;
                }
                R(q.X-26,top,52,4,Ink);R(q.X-26,top,52*t.Hp/t.MaxHp,4,c);
                if(game.Lock==t){R(q.X-36,top-25,72,20,Ink,.85f); T("ЗАХВАТ",q.X,top-22,13,Gold,.5f,true);}
            }
            if(warning!=null)
            {
                var bearing=Quaternion.Inverse(p.Rotation).Apply(warning.Pos-p.Pos);
                string side=bearing.Z<0?"СЗАДИ":Abs(bearing.X)>Abs(bearing.Y)?(bearing.X>0?"СПРАВА":"СЛЕВА"):(bearing.Y>0?"СВЕРХУ":"СНИЗУ");
                R(m-106,h-116,212,29,Ink,.9f);
                T((warning.Guard.Aiming?"ЗАРЯД   /   ":"УГРОЗА   /   ")+side,m,h-111,16,Stage.Signal(warning.Guard.Role),.5f,true);
            }
            if(game.Escorting)EscortHud(s,ui);
            if(game.SystemsEnabled){SystemsHud(s,ui);ExpeditionHud(s,ui);}
            if(game.IsDuel && game.Down>0)return;
            var cross=s.Pixel(game.Aim,out float depth);
            if(depth<.2f) cross=new Vector2(m,mid);
            float cx=cross.X,cy=cross.Y;
            uint ink=game.Confirm>0?Gold:White;
            for(int i=0;i<4;i++)
            {
                float a=PI*.5f*i+(game.Confirm>0?PI*.25f:0);
                L(cx+Cos(a)*7,cy+Sin(a)*7,cx+Cos(a)*16,cy+Sin(a)*16,Ink,4);
                L(cx+Cos(a)*7,cy+Sin(a)*7,cx+Cos(a)*16,cy+Sin(a)*16,ink);
            }
            R(cx-1.5f,cy-1.5f,3,3,ink);
            R(25,h-127,279,100,Ink,.89f);R(w-304,h-127,279,100,Ink,.89f);
            if(room!=null && !game.IsDuel)
            {
                Meter("СОПЕРНИК",room.TheirGate+" / "+game.Map.Gates.Count,(float)room.TheirGate/game.Map.Gates.Count,45,h-113,238,Gold);
                T(room.Rival.Ship.Name,45,h-67,16,Muted,0,true);
            }
            else
            {
                Meter("КОРПУС",Ceiling(p.Armor).ToString(),p.Armor/p.Ship.Armor,45,h-113,238,p.Armor<35?Red:White);
                Meter("ЩИТ",p.Shield.ToString(),p.Shield/(game.IsDuel?35:100),45,h-72,238,Cyan);
            }
            if(game.Racing)
            {
                Meter("ТРАССА",game.Gate+" / "+game.Map.Gates.Count,(float)game.Gate/game.Map.Gates.Count,w-282,h-113,238,Cyan);
                T("WASD     Q/E     Shift    X",w-282,h-67,16,White);
            }
            else
            {
            Meter(p.Gun.LockTicks>0?"ПЕРЕГРЕВ":"НАГРЕВ",p.Gun.LockTicks>0?$"{p.Gun.LockTicks/120f:F1} с":$"{p.Gun.Heat*100:F0}%",p.Gun.Heat,w-282,h-113,238,p.Gun.Heat>.78f || p.Gun.LockTicks>0?Red:Gold);
            T("РАКЕТЫ",w-282,h-67,16,White,0,true);
            T(game.SalvoDelay>0?$"{game.SalvoDelay:F1} с":p.Missiles+(game.IsDuel?" / 6":" / 12"),w-44,h-67,17,Gold,1,true);
            }
            R(m-93,h-77,186,49,Ink,.84f);
            T($"{p.Velocity.Length():F0} м/с",m,h-67,19,p.Boosting?Cyan:White,.5f,true);
            R(m-78,h-40,156,3,0x305469); R(m-78,h-40,156*p.Battery,3,Cyan);
            if(game.RadioFlash || game.Crossfire)
            {
                bool sprung=game.Crossfire;
                bool cut=game.Wing?.Guard.Cutting==true;
                uint signal=sprung?Red:Gold;
                float alertY=game.ToastTime>0?144:105;
                R(25,alertY,357,37,Ink,.93f);
                R(25,alertY,3,37,signal);
                for(int i=0;i<5;i++)
                {
                    float len=3+(2-Abs(i-2))*(4+2*Sin(game.Time*17+i));
                    R(42+i*5,alertY+18-len*.5f,3,len,signal);
                }
                T(sprung?"ЗАСАДА": "ТРЕВОГА",77,alertY+9,15,signal,0,true);
                T(sprung?"Уходите с линии огня":cut?"Возможен перехват":"Охрана на связи",365,alertY+9,15,White,1);
            }
            if(game.ToastTime>0)
            {
                R(25,104,357,34,Ink,.91f);
                T(game.Toast,42,111,16,Gold,0,true);
            }
            if(room==null && !game.Story && !game.Silent && !game.Prism && !game.Listening && !game.Cooling && !game.FullThrust && !game.Escorting && !game.Shifting && !game.LoadedRun && game.Time<6 && p.Velocity.Length()<8 && !exit && !s.Input.Controls.Fire)
            {
                R(m-235,28,470,37,Ink,.82f);
                T("WASD   ход     Q/E   крен     Shift   форсаж     F1   помощь",m,37,16,Ice,.5f);
            }
        }
    }
}

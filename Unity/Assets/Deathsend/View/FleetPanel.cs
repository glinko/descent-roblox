using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Interface
    {
        static readonly string[] ArenaTitles={"ВСЕ ПРОТИВ ВСЕХ","КОМАНДНЫЙ БОЙ","ЗАЩИТА РЕАКТОРА","КОНВОЙ"};
        static readonly string[] ArenaDetails={
            "Первый до 20 уничтожений. Через 7 минут побеждает лидер.",
            "Две равные команды до 4 на 4. Победа при 30 уничтожениях или по очкам за 7 минут.",
            "За 4 минуты сбейте узлы А и Б, затем ядро. Защита побеждает по времени.",
            "Доведите транспорт до реакторной за 3 минуты. Противник может остановить его."
        };
        static void NetButton(Session s,IOverlay u,float x,float y,float width,float height,
            string title,Action select,bool active=false,int size=16)
        {
            var p=s.Input.Cursor;
            bool hover=p.X>=x && p.X<x+width && p.Y>=y && p.Y<y+height;
            if(u==null){if(hover)select();return;}
            u.Rect(x,y,width,height,active?(hover?White:Cyan):hover?0x225370u:0x142d3eu);
            u.Rect(x,y+height-2,width,2,active?0x2bada9u:hover?Cyan:0x315168u);
            u.Text(title,x+width*.5f,y+(height-size)*.5f-1,size,active?Ink:White,.5f,true);
        }
        static void NetworkPanel(Session s,IOverlay u)
        {
            float x=s.Width*.5f-442,y=s.Height*.5f-285;
            int pick=s.ArenaChoice;
            bool squad=pick>=0;
            u?.Rect(0,0,s.Width,s.Height,Ink,.64f);
            u?.Rect(x-30,y-18,944,606,Ink,.99f);u?.Rect(x-30,y-18,944,3,Cyan);
            u?.Text("СЕТЕВАЯ ИГРА",x,y+4,29,White,0,true);
            u?.Text("ЛОКАЛЬНАЯ СЕТЬ     /     TAB   РЕЖИМ",x+884,y+12,15,Muted,1,true);
            u?.Text("2   /   ДУЭЛЬ И ГОНКИ",x,y+106,15,Muted,0,true);
            NetButton(s,u,x+320,y+90,180,48,"ВЕРТИКАЛЬ",()=>s.SelectNet(-3),!s.Duel && !s.Rift);
            NetButton(s,u,x+508,y+90,180,48,"РАЗЛОМ",()=>s.SelectNet(-2),!s.Duel && s.Rift);
            NetButton(s,u,x+696,y+90,188,48,"ДУЭЛЬ",()=>s.SelectNet(-1),s.Duel && !squad);
            for(int i=0;i<4;i++)
            {
                int mode=i;
                NetButton(s,u,x+i*223,y+152,215,54,ArenaTitles[i],()=>s.SelectNet(mode),pick==i,15);
            }
            u?.Text(squad?"АРЕНА     /     2–8 ПИЛОТОВ":"ПАРНЫЙ МАТЧ     /     2 ПИЛОТА",x,y+55,16,Cyan,0,true);
            u?.Text(squad?ArenaDetails[pick]:s.Duel?"До 5 уничтожений или до конца трёх минут. ЛКМ — лазер, ПКМ — залп.":
                $"Пройдите {(s.Rift?16:10)} ворот по порядку. Лимит 3 минуты.",x,y+224,17,Ice);
            u?.Rect(x,y+267,884,1,0x34516b);
            float r=x+458;
            u?.Text("ВЕДУЩИЙ    /    ВАШ АДРЕС",x,y+282,15,Cyan,0,true);
            u?.Text("ГОСТЬ    /    ВВЕДИТЕ АДРЕС ВЕДУЩЕГО",r,y+282,15,Gold,0,true);
            NetButton(s,u,x,y+311,425,44,s.Addresses[s.InterfaceIndex]+"     >",()=>s.InterfaceIndex=(s.InterfaceIndex+1)%s.Addresses.Count,false,19);
            u?.Rect(r,y+311,329,44,0x122938);u?.Rect(r,y+353,329,2,Gold);
            u?.Text(s.Destination.Length==0?"192.168.…":s.Destination+(((int)(s.Clock*2)&1)==0?"|":""),r+15,y+320,19,s.Destination.Length==0?Muted:White);
            NetButton(s,u,r+336,y+311,90,44,"СБРОС",()=>s.Destination="",false,14);
            NetButton(s,u,x,y+364,425,52,"СОЗДАТЬ КОМНАТУ    /    N",()=>s.Connect(true),true);
            NetButton(s,u,r,y+364,426,52,"ВОЙТИ    /    ENTER",()=>s.Connect(false));
            u?.Text(s.MessageTime>0?s.Message:squad?"Гостю подойдёт любой из четырёх режимов арены. Правила выбирает ведущий.":
                "Для боя до восьми игроков выберите режим арены на всех компьютерах.",x,y+439,16,s.MessageTime>0?Gold:Muted);
            NetButton(s,u,x,y+495,49,49,"<",()=>s.Cycle(-1));
            u?.Text(s.Hull.Name,x+180,y+508,17,Ice,.5f,true);
            NetButton(s,u,x+311,y+495,49,49,">",()=>s.Cycle(1));
            u?.Text("A / D   КОРАБЛЬ",x+391,y+510,14,Muted);
            NetButton(s,u,x+635,y+495,249,49,"В АНГАР    /    ESC",s.Leave);
        }
        static string Side(ArenaMode mode,int team)=>mode switch
        {
            ArenaMode.Teams=>team==0?"ЯНТАРЬ":"ЛЁД",
            ArenaMode.Reactor=>team==0?"ШТУРМ":"ЗАЩИТА",
            ArenaMode.Convoy=>team==0?"ЭСКОРТ":"ПЕРЕХВАТ",
            _=>"СВОБОДНЫЙ БОЙ"
        };
        static void FleetRows(Session s,IOverlay u,float x,float y,bool score)
        {
            var f=s.Fleet;var b=f.Board;
            bool solo=f.Mode==ArenaMode.Solo;
            u?.Text("БОРТ      /      КОРПУС",x+15,y,14,Muted,0,true);
            u?.Text(solo?"РОЛЬ":"СТОРОНА",x+316,y,14,Muted,0,true);
            if(score)
            {
                u?.Text("СБИТО",x+497,y,14,Muted,.5f);
                u?.Text("ПОТЕРИ",x+591,y,14,Muted,.5f);
                u?.Text(f.Mode==ArenaMode.Convoy?"У ЦЕЛИ":f.Mode==ArenaMode.Reactor?"УРОН УЗЛАМ":"БАЛАНС",x+717,y,14,Muted,.5f);
            }
            u?.Text(score && !f.InLobby?"СТАТУС":"ГОТОВНОСТЬ",x+932,y,14,Muted,1,true);
            for(int i=0;i<8;i++)
            {
                float row=y+27+i*41;
                bool here=f.Listed(i),self=i==f.Seat;
                uint color=solo?(self?Cyan:Ice):((f.Blue>>i)&1)==0?Gold:Cyan;
                u?.Rect(x,row,946,38,self?0x1a374bu:0x0e2333u);
                if(!here){u?.Text($"0{i+1}        —",x+15,row+8,16,Muted);continue;}
                u?.Rect(x,row,3,38,color);
                u?.Text($"0{i+1}",x+15,row+8,16,color,0,true);
                u?.Text(Hull.All[f.Hulls[i]].Name,x+63,row+8,16,White,0,true);
                if(self)u?.Text("ВЫ",x+260,row+9,14,Cyan,0,true);
                u?.Text(solo?(i==0?"ВЕДУЩИЙ":"ПИЛОТ"):Side(f.Mode,(f.Blue>>i)&1),x+316,row+9,15,color,0,true);
                if(score)
                {
                    u?.Text(b.Kills[i].ToString(),x+497,row+7,17,Ice,.5f,true);
                    u?.Text(b.Deaths[i].ToString(),x+591,row+7,17,Muted,.5f);
                    u?.Text(f.Mode==ArenaMode.Convoy?$"{b.Contribution[i]/120f:F1} с":f.Mode==ArenaMode.Reactor?
                        b.Contribution[i].ToString():(b.Kills[i]-b.Deaths[i]).ToString(),x+717,row+7,17,Ice,.5f);
                }
                bool waiting=f.InLobby;
                u?.Text(!waiting?f.Poses[i].Fight.Down>0?"РЕЗЕРВ":"В БОЮ":f.WantsSwap(i)?"ХОЧЕТ ОБМЕН":i==0?"ВЕДУЩИЙ":f.Prepared(i)?"ГОТОВ":"ОЖИДАНИЕ",
                    x+932,row+9,14,f.WantsSwap(i)?Gold:!waiting || f.Prepared(i)?Cyan:Muted,1,true);
            }
        }
        static string FinalScore(FleetRoom f)
        {
            var b=f.Board;
            string reason=f.Mode switch
            {
                ArenaMode.Solo=>b.Result==FleetState.Draw?"Лидеры набрали поровну":$"Борт 0{b.Result}    /    Сбито {b.Kills[b.Result-1]}",
                ArenaMode.Teams=>$"Янтарь   {b.Score(0)}   —   {b.Score(1)}   Лёд",
                ArenaMode.Reactor=>b.Health[2]==0?"Ядро уничтожено":"Осталось прочности ядра    "+Ceiling(b.Health[2]*100f/FleetState.CoreHP)+"%",
                _=>$"Транспорт прошёл {Floor(b.Travel)} из {FleetState.Road} м"
            };
            return reason+$"     /     {b.Tick/120/60}:{b.Tick/120%60:D2}"+
                (f.Mode>=ArenaMode.Reactor?"     /     В реванше стороны меняются ролями":"");
        }
        static void RosterPanel(Session s,IOverlay u)
        {
            float x=s.Width*.5f-473,y=s.Height*.5f-301;
            var f=s.Fleet;bool result=f.State==RoomState.Result;
            string title=ArenaTitles[(int)f.Mode];
            if(result)title=(f.Board.Result==FleetState.Draw?"НИЧЬЯ":f.Board.Won(f.Seat)?"ПОБЕДА":"ПОРАЖЕНИЕ")+"     /     "+title;
            u?.Rect(0,0,s.Width,s.Height,Ink,.64f);
            u?.Rect(x-27,y-18,1000,639,Ink,.99f);u?.Rect(x-27,y-18,1000,3,Cyan);
            u?.Text(title,x,y+1,27,White,0,true);
            u?.Text($"БОРТЫ    {f.Total} / 8",x+946,y+7,18,Cyan,1,true);
            string roles=result?FinalScore(f):ArenaDetails[(int)f.Mode];
            u?.Text(roles,x,y+48,16,Ice);
            FleetRows(s,u,x,y+94,result);
            string hint=f.Closed?"Комната закрыта":f.State==RoomState.Waiting?"Подключение…":!f.Balanced?
                "Выровняйте команды":f.Total<2?"Ждём пилотов":f.CanStart?"Можно начинать":f.Host?"Ждём готовности гостей":f.Prepared(f.Seat)?"Ждём старта":"Подтвердите готовность";
            if(!f.Closed && f.WantsSwap(f.Seat))hint="Ждём обмена с пилотом другой команды";
            u?.Text(hint,x,y+467,18,Gold,0,true);
            u?.Text(f.Address+(f.Address=="127.0.0.1"?"   /   ЭТОТ ПК":"   /   LAN"),x+946,y+467,17,Muted,1,true);
            NetButton(s,u,x,y+527,208,52,"ВЫЙТИ    /    ESC",s.Leave);
            if(!f.InLobby || f.Closed)return;
            if(f.Mode!=ArenaMode.Solo && !f.Prepared(f.Seat))
                NetButton(s,u,x+222,y+527,281,52,f.Total<8?"СМЕНА СТОРОНЫ   /   TAB":
                    f.WantsSwap(f.Seat)?"ОТМЕНИТЬ ОБМЕН   /   TAB":"ОБМЕН   /   TAB",f.SwitchTeam);
            if(!f.Host || f.CanStart)
                NetButton(s,u,x+516,y+527,430,52,(f.Host?result?"РЕВАНШ":"НАЧАТЬ БОЙ":f.Prepared(f.Seat)?"СНЯТЬ ГОТОВНОСТЬ":"ГОТОВ")+"    /    ENTER",f.Confirm,true);
            else u?.Text("Старт после готовности всех гостей",x+946,y+543,17,Muted,1);
        }
        static string FleetTask(FleetRoom f)
        {
            var b=f.Board;
            bool attack=b.Team(f.Seat)==0;
            return f.Mode switch
            {
                ArenaMode.Solo=>"Первый до 20 уничтожений",
                ArenaMode.Teams=>"Команда до 30 уничтожений",
                ArenaMode.Reactor=>b.Exposed?attack?"Уничтожьте ядро":"Защитите ядро":
                    (attack?"Сбейте узел ":"Удержите узел ")+(f.GoalIndex==0?"А":"Б"),
                _=>attack?"Сопровождайте в радиусе 28 м":"Блокируйте в радиусе 16 м"
            };
        }
    }
}

using System;
using System.Numerics;
using static System.MathF;
using static RiftRun.V;

namespace RiftRun
{
    public interface IOverlay
    {
        void Rect(float x,float y,float w,float h,uint color,float alpha=1);
        void Text(string text,float x,float y,float size,uint color,float anchor=0,bool bold=false);
        void Line(float x,float y,float ex,float ey,float size,uint color);
    }
    public static class Interface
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
            if(s.Mode==ScreenMode.Bay)
            {
                float x=w-420,y=mid-253;
                var ship=s.Hull;
                R(0,0,w,80,Ink,.86f); R(0,80,w,1,0x3c6174);
                for(int i=0;i<3;i++) L(40+12*i,51,52+12*i,27,i==2?White:Cyan,6);
                T("RIFT RUN",100,19,36,White,0,true);
                T("АНГАР    /    СЕКТОР  07",300,31,15,Muted,0,true);
                Button("F1    УПРАВЛЕНИЕ",w-341,18,193,44,Help,false,15);
                Button("ВЫХОД",w-136,18,96,44,()=>s.Quit=true,false,15);
                R(x-30,y-11,412,529,Ink,.94f); R(x-30,y-11,412,3,ship.Tint);
                T($"КОРПУС    0{s.Index+1}   /   06",x,y+16,15,ship.Tint,0,true);
                T(ship.Name,x,y+45,ship.Name.Length>13?31:39,White,0,true);
                T(ship.Class,x,y+94,20,Muted);
                Meter("СКОРОСТЬ",ship.Speed+" м/с",ship.Speed/65f,x,y+144,350,ship.Tint);
                Meter("МАНЁВРЕННОСТЬ",ship.Agility+"°/с",ship.Agility/200f,x,y+187,350,ship.Tint);
                Meter("БРОНЯ",ship.Armor.ToString(),ship.Armor/165f,x,y+230,350,ship.Tint);
                R(x,y+286,350,1,0x2e4a58);
                T("РЕЖИМ    /    TAB",x,y+306,15,Muted,0,true);
                Button("МИССИЯ",x,y+334,169,46,()=>s.Free=false,!s.Free,16);
                Button("СВОБОДНЫЙ",x+178,y+334,172,46,()=>s.Free=true,s.Free,16);
                T(s.Free?"Без противников и таймера":"Узлы, реактор и 45 секунд на отход",x,y+395,17,Ice);
                Button("ВЫЛЕТ     /     ENTER",x,y+433,350,58,s.Launch,true,21);
                float left=(w-448)*.5f;
                R(left-251,h-108,502,74,Ink,.91f);
                Button("<",left-240,h-97,62,52,()=>s.Cycle(-1),false,26);
                Button(">",left+178,h-97,62,52,()=>s.Cycle(1),false,26);
                T("ВЫБОР КОРАБЛЯ",left,h-95,18,White,.5f,true);
                T("Мышь — поворот     Колесо — масштаб",left,h-67,15,Muted,.5f);
                if(s.Record>0) T("РЕКОРД   "+s.Record,42,105,18,Gold,0,true);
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
                R(x,y+407,766,1,0x35546a);
                T("Ромб указывает путь. Золотая сфера — узел. Красный маркер — противник.",x,y+428,18);
                T("После подрыва ядра Tab ведёт к самописцу. Доставьте его к шлюзу.",x,y+459,18);
                T("SciFi Reactor Core   /   iedalton, CC BY 4.0   /   Credits.txt",x,y+512,15,Muted);
                Button("НАЗАД    /    ESC",x,y+559,760,55,()=>{s.Mode=s.Behind;s.Save();},true);
                return;
            }
            var game=s.Game;
            if(game==null)return;
            if(s.Mode==ScreenMode.Pause || s.Mode==ScreenMode.Report)
            {
                bool pause=s.Mode==ScreenMode.Pause, won=game.State==Phase.Won;
                R(0,0,w,h,Ink,.73f); R(m-242,mid-211,484,422,Ink,.99f); R(m-242,mid-211,484,3,pause||won?Cyan:Red);
                T(pause?"ПАУЗА":won?"ВЫЛЕТ ЗАВЕРШЁН":"СИГНАЛ ПОТЕРЯН",m,mid-173,34,White,.5f,true);
                T($"{game.Kills} сбито     /     {game.Score} очков     /     {game.Time:F1} с",m,mid-109,18,Ice,.5f);
                if(won && game.Carrying)T("Самописец доставлен    +750",m,mid-84,16,Gold,.5f,true);
                Button(pause?"ПРОДОЛЖИТЬ":"ЕЩЁ ВЫЛЕТ",m-195,mid-56,390,50,()=>{if(pause)s.Resume();else s.Launch();},true);
                if(pause) Button("ЗАНОВО   /   R",m-195,mid+6,390,48,s.Launch);
                else T(won ? "ЛУЧШИЙ СЧЁТ    "+Math.Max(s.Record,game.Score) :
                    (game.P.Armor<=0 ? "КОРПУС РАЗРУШЕН" : "ВРЕМЯ ВЫШЛО"),m,mid+22,16,Muted,.5f,true);
                Button("В АНГАР   /   TAB",m-195,mid+66,390,48,s.Dock);
                Button("УПРАВЛЕНИЕ   /   F1",m-195,mid+126,390,48,Help);
                return;
            }
            if(click) return;
            Pilot p=game.P;
            bool exit=game.State==Phase.Escape;
            if(game.Hurt>0)
            {
                float a=game.Hurt*2.4f;
                R(0,0,9,h,Red,a);R(w-9,0,9,h,Red,a);R(0,0,w,9,Red,a);R(0,h-9,w,9,Red,a);
            }
            R(25,24,357,75,Ink,.86f);
            R(25,24,3,75,exit?Gold:Cyan);
            T(Level.Zone(p.Pos),44,34,15,Muted,0,true);
            T(game.Objective,44,59,20,White,0,true);
            if(exit)
            {
                R(m-207,24,414,72,Ink,.92f);
                T(game.Remaining.ToString("F1")+" с",m,27,30,game.Remaining<10?Red:Gold,.5f,true);
                T(game.Carrying?"САМОПИСЕЦ НА БОРТУ    +750":game.Salvage?"TAB    СРАЗУ К ВЫХОДУ":"TAB    ЗАБРАТЬ САМОПИСЕЦ    +750",m,68,15,Ice,.5f,true);
            }
            R(w-246,24,220,48,Ink,.79f);
            T(game.Free?"V   КАМЕРА    /    F1":$"{game.Score:D5}    /    {game.Kills} СБИТО",w-136,37,17,White,.5f,true);
            if(!game.Free)
            {
                Vector2 place=s.Pixel(game.Hint,out float z);
                var d=place-new Vector2(m,mid);
                if(z<.1f && d.Length()<20) d.X=1000;
                float stretch=Max(Abs(d.X)/(m-86),Abs(d.Y)/(mid-133));
                if(stretch>1 || z<0)d/=Max(.0001f,stretch);
                place=d+new Vector2(m,mid);
                Mark(place,15,exit?Gold:Cyan);
                if(d.Length()>42)
                {
                    string title=z<0 ? "ПОЗАДИ" : exit ? (game.Salvage?"ГРУЗ":"ШЛЮЗ") : game.State==Phase.Reactor ? "ЯДРО" : "УЗЕЛ";
                    R(place.X-44,place.Y+19,88,22,Ink,.81f);
                    T(title,place.X,place.Y+22,14,exit?Gold:Cyan,.5f,true);
                }
            }
            foreach(var t in game.Targets)
            {
                if(!t.Alive || Distance(t.Pos,p.Pos)>140 || !game.Map.Visible(p.Pos,t.Pos,t!=game.Reactor))continue;
                var q=s.Pixel(t.Pos,out float d);
                if(d<2 || q.X<40 || q.Y<143 || q.X>w-40 || q.Y>h-40)continue;
                float top=q.Y-Min(110, h*t.Radius/(d*Tan(s.Lens*.5f*Deg)*2)+13);
                uint c=t.Hostile?Red:Gold;
                R(q.X-26,top,52,4,Ink);R(q.X-26,top,52*t.Hp/t.MaxHp,4,c);
                if(game.Lock==t){R(q.X-36,top-25,72,20,Ink,.85f); T("ЗАХВАТ",q.X,top-22,13,Gold,.5f,true);}
            }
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
            Meter("КОРПУС",Ceiling(p.Armor).ToString(),p.Armor/p.Ship.Armor,45,h-113,238,p.Armor<35?Red:White);
            Meter("ЩИТ",p.Shield.ToString(),p.Shield/100,45,h-72,238,Cyan);
            Meter(p.Gun.LockTicks>0?"ПЕРЕГРЕВ":"НАГРЕВ",p.Gun.LockTicks>0?$"{p.Gun.LockTicks/120f:F1} с":$"{p.Gun.Heat*100:F0}%",p.Gun.Heat,w-282,h-113,238,p.Gun.Heat>.78f || p.Gun.LockTicks>0?Red:Gold);
            T("РАКЕТЫ",w-282,h-67,16,White,0,true);
            T(game.SalvoDelay>0?$"{game.SalvoDelay:F1} с":p.Missiles+" / 12",w-44,h-67,17,Gold,1,true);
            R(m-93,h-77,186,49,Ink,.84f);
            T($"{p.Velocity.Length():F0} м/с",m,h-67,19,p.Boosting?Cyan:White,.5f,true);
            R(m-78,h-40,156,3,0x305469); R(m-78,h-40,156*p.Battery,3,Cyan);
            if(game.ToastTime>0)
            {
                R(25,104,357,34,Ink,.91f);
                T(game.Toast,42,111,16,Gold,0,true);
            }
            if(game.Time<6 && p.Velocity.Length()<8 && !exit && !s.Input.Controls.Fire) { R(m-253,28,506,37,Ink,.82f); T("WASD   ход     Q/E   крен     Shift   форсаж     F1   помощь",m,37,16,Ice,.5f); }
        }
    }
}

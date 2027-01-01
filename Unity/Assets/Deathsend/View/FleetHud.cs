using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Interface
    {
        // Reserve the crosshair, route instruction and previously placed labels.
        // If the column is full, omit the secondary label instead of covering a target.
        internal static bool PlaceTag(ReadOnlySpan<Vector2> tags,Vector2 near,Vector2 cross,Vector2? waypoint,
            float height,out Vector2 tag)
        {
            tag=new Vector2(near.X,Math.Clamp(near.Y,156,height-152));
            for(int step=0;step<4;step++,tag.Y-=32)
            {
                if(tag.Y<156)break;
                if(Abs(tag.X-cross.X)<66 && Abs(tag.Y-cross.Y)<39)continue;
                if(waypoint is Vector2 q && Abs(tag.X-q.X)<104 && Abs(tag.Y-q.Y)<40)continue;
                bool free=true;
                foreach(var taken in tags)
                    if(Abs(tag.X-taken.X)<87 && Abs(tag.Y-taken.Y)<30){free=false;break;}
                if(free)return true;
            }
            return false;
        }
        static bool FleetHud(Session s,IOverlay u)
        {
            var f=s.Fleet;var b=f.Board;var p=s.Game.P;
            float m=s.Width/2,h=s.Height,w=s.Width;
            int left=Math.Max(0,(b.Limit-b.Tick+119)/120);
            int side=b.Team(f.Seat);
            bool solo=f.Mode==ArenaMode.Solo;
            uint tint=solo?White:side==0?Gold:Cyan;
            u.Rect(w-273,24,248,75,Ink,.92f);
            u.Text($"0{f.Seat+1}   /   "+(solo?"БОЙ":Side(f.Mode,side)),w-255,35,15,tint,0,true);
            u.Text($"{left/60}:{left%60:D2}",w-43,32,19,White,1,true);
            u.Text($"Сбито   {b.Kills[f.Seat]}     /     Tab  Счёт",w-255,64,15,Ice);
            if(f.VisibleTable)
            {
                u.Rect(m-490,h*.5f-211,980,420,Ink,.97f);
                u.Text(ArenaTitles[(int)f.Mode]+"     /     TAB   ЗАКРЫТЬ",m-473,h*.5f-196,17,Cyan,0,true);
                FleetRows(s,u,m-473,h*.5f-156,true);
                return true;
            }
            u.Rect(m-195,24,390,75,Ink,.92f);
            if(f.State!=RoomState.Playing || s.Game.Time<.70f)
            {
                u.Text(ArenaTitles[(int)f.Mode],m,32,14,Muted,.5f,true);
                u.Text(f.State==RoomState.Loading?"ПОДГОТОВКА":f.Delay>0?Ceiling(f.Delay).ToString():"СТАРТ",m,51,28,Cyan,.5f,true);
                return false;
            }
            switch(f.Mode)
            {
                case ArenaMode.Solo:
                    int leader=b.Leader();
                    u.Text("ЛИДЕР    /    БОРТ 0"+(leader+1),m,33,15,Muted,.5f,true);
                    u.Text(b.Kills[leader]+"   /   "+b.Goal,m,53,24,White,.5f,true);
                    break;
                case ArenaMode.Teams:
                    u.Text("ЯНТАРЬ",m-108,32,15,Gold,.5f,true);
                    u.Text("ЛЁД",m+108,32,15,Cyan,.5f,true);
                    u.Text(b.Score(0).ToString(),m-108,51,26,White,.5f,true);
                    u.Text(b.Score(1).ToString(),m+108,51,26,White,.5f,true);
                    u.Text("ДО 30",m,53,15,Muted,.5f,true);
                    break;
                case ArenaMode.Reactor:
                    for(int i=0;i<3;i++)
                    {
                        float x=m+(i-1)*121;
                        int hp=b.Health[i];
                        float fill=hp/(float)(i==2?FleetState.CoreHP:FleetState.NodeHP);
                        uint color=hp==0?Muted:i==2 && !b.Exposed?Cyan:Gold;
                        u.Text(i==0?"А":i==1?"Б":"ЯДРО",x,33,14,color,.5f,true);
                        u.Text(i==2 && !b.Exposed?"ЩИТ":hp==0?"СБИТ":Ceiling(fill*100)+"%",x,53,17,White,.5f,true);
                        u.Rect(x-49,82,98,4,Muted,.35f);u.Rect(x-49,82,98*fill,4,color);
                    }
                    break;
                case ArenaMode.Convoy:
                    u.Text(b.Blocked?"ПЕРЕХВАТ":b.Escorted?"В ПУТИ":"ЖДЁТ ЭСКОРТ",m-173,34,16,b.Blocked?Red:Cyan,0,true);
                    u.Text($"{Ceiling(FleetState.Road-b.Travel)} м до цели",m+173,34,16,White,1,true);
                    u.Rect(m-172,72,344,5,Muted,.4f);
                    u.Rect(m-172,72,344*b.Travel/FleetState.Road,5,Gold);
                    for(int i=0;i<=FleetState.Road;i+=40)u.Rect(m-172+i*344f/FleetState.Road,70,1,9,Ice,.68f);
                    break;
            }
            if(s.Game.Down>0)
            {
                u.Rect(m-154,h*.5f-42,308,84,Ink,.92f);
                u.Text("ВОЗВРАТ В БОЙ",m,h*.5f-30,16,Muted,.5f,true);
                u.Text($"{s.Game.Down/120f:F1} с",m,h*.5f-6,27,Cyan,.5f,true);
                return true;
            }
            if(s.Game.Guard>0)u.Text($"ЗАЩИТА    {s.Game.Guard/120f:F1} с",m,104,15,Cyan,.5f,true);
            var center=new Vector2(m,h/2);
            var cross=s.Pixel(s.Game.Aim,out float depth);
            if(depth<.2f)cross=center;
            Vector2? waypoint=null;
            if(f.ShowHint)
            {
                var d=s.Pixel(s.Game.Hint,out float z)-center;
                if(z<=0 && d.Length()<1)d.X=1;
                float n=Max(Abs(d.X)/(m-86),Abs(d.Y)/(h*.5f-155));
                if(z<=0 || n>1)d/=Max(.00001f,n);
                Vector2 q=center+d;
                if(d.Length()<47)q.Y-=67;
                if(Abs(q.X-cross.X)<80 && Abs(q.Y-cross.Y)<44)
                    q.Y=Math.Clamp(cross.Y>218?cross.Y-62:cross.Y+62,156,h-156);
                waypoint=q;
                string label=f.Mode==ArenaMode.Convoy?"КОНВОЙ":f.Mode==ArenaMode.Reactor?
                    f.GoalIndex==2?"ЯДРО":f.GoalIndex==0?"УЗЕЛ А":"УЗЕЛ Б":"ПРОХОД";
                u.Rect(q.X-58,q.Y-13,116,26,Ink,.84f);
                u.Text(z<=0?"ПОЗАДИ":label,q.X,q.Y-10,14,Gold,.5f,true);
                u.Line(q.X-6,q.Y+15,q.X,q.Y+21,2,Gold);u.Line(q.X,q.Y+21,q.X+6,q.Y+15,2,Gold);
            }
            // Keep the pilot under lock legible when several ships line up in a tunnel.
            Span<Vector2> tags=stackalloc Vector2[7];
            int used=0;
            for(int pass=0;pass<3;pass++)
            for(int i=0;i<8;i++)
            {
                if(!f.Listed(i) || i==f.Seat || f.Poses[i].Fight.Down>0)continue;
                bool ally=b.Friend(f.Seat,i),locked=i==f.LockSeat;
                if((locked?0:ally?2:1)!=pass)continue;
                var pos=f.Ships[i].Pos;
                var pt=s.Pixel(pos,out float z);
                if(z<4 || pt.X<54 || pt.X>w-54 || pt.Y<138 || pt.Y>h-117 || !s.Game.Map.Visible(p.Pos,pos))continue;
                var near=pt-new Vector2(0,Math.Clamp(1480/z,31,91)+10);
                if(!PlaceTag(tags.Slice(0,used),near,cross,waypoint,h,out var tag))continue;
                tags[used++]=tag;
                var stat=f.Poses[i].Fight;
                uint color=ally?Cyan:locked?Gold:Red;
                u.Rect(tag.X-41,tag.Y-13,82,25,Ink,.85f);
                u.Text((ally?"+ ":locked?"» ":"× ")+$"0{i+1}"+(stat.Guard>0?"  Щ":""),
                    tag.X,tag.Y-12,15,color,.5f,true);
                u.Rect(tag.X-41,tag.Y+10,82*Sat((stat.Armor+stat.Shield)/(f.Ships[i].Ship.Armor+35f)),3,color);
            }
            return false;
        }
    }
}

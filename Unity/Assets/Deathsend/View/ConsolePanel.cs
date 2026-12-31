using System;
using System.Numerics;
using static System.MathF;

namespace Deathsend
{
    public sealed partial class Session
    {
        public bool RigLocked=>(Profile.Active && Profile.Busy==Index) ||
            (Profile.Escort.Active && Profile.Escort.Model==Index);
        public void SetTool(Tool value)
        {
            if(RigLocked){Notice("Корпус в рейсе");return;}
            Profile.Atlas.Fit(Index,Socket,value);
            if(!Quiet)Play?.Invoke(Cue.System);
        }
        public void SwitchWing()
        {
            if(Profile.Child==0)return;
            Profile.Atlas.ToggleWing();
        }
        void ReadRig(Frame f)
        {
            if(f.Left||f.Right||f.Tab)Socket=1-Socket;
            if(f.Next||f.Previous)ToolId=(ToolId+(f.Next?1:5))%6;
            if(f.Action)SetTool((Tool)(ToolId+1));
            if(f.Erase)SetTool(Tool.None);
            if(f.Wing)SwitchWing();
            if(f.Reset)Profile.Atlas.CyclePrototype();
            if(f.Body && Profile.Child!=0)Profile.Atlas.NextBody();
        }
    }

    public static partial class Interface
    {
        static void ConsolePanel(Session s,IOverlay ui)
        {
            bool rig=s.Mode==ScreenMode.Rig;
            float w=s.Width,h=s.Height,m=w*.5f,ox=m-600,y=h*.5f-270;
            var a=s.Profile.Atlas;var mouse=s.Input.Cursor;
            void Box(float x,float b,float width,float height,uint c=Ink,float opacity=.96f)=>ui?.Rect(x,b,width,height,c,opacity);
            void Label(string t,float x,float b,float size=16,uint tint=Ice,bool bold=false,float align=0)=>ui?.Text(t,x,b,size,tint,align,bold);
            void Key(float x,float b,float width,float height,string t,Action act,bool on=false,bool disabled=false)
            {
                bool over=!disabled&&mouse.X>=x&&mouse.X<x+width&&mouse.Y>=b&&mouse.Y<b+height;
                if(ui==null){if(over)act();return;}
                Box(x,b,width,height,on?over?White:Cyan:over?0x22516cu:0x132c40u);
                Box(x,b,width,2,disabled?0x2a3944u:on?White:over?Cyan:0x375670u);
                Label(t,x+width*.5f,b+height*.5f-10,16,on?Ink:disabled?Muted:White,true,.5f);
            }
            Box(0,0,w,76);Box(0,75,w,1,0x2c485e);
            Label(rig?"ОСНАЩЕНИЕ":"ВСЕЛЕННАЯ",40,15,26,White,true);
            Label("DEATHSEND     /     "+s.Profile.Code,41,48,12,Cyan,true);
            Key(w-525,15,253,44,rig?"F2    КАРТА ВСЕЛЕННОЙ":"F3    ОСНАЩЕНИЕ",()=>s.OpenConsole(!rig));
            Key(w-259,15,219,44,"ESC    В АНГАР",()=>{s.Mode=ScreenMode.Bay;s.Save();});
            Box(0,h-67,w,67);Box(0,h-67,w,1,0x375670);
            bool error=a.WriteError||s.MessageTime>0;
            Label(a.WriteError?"Атлас не записан. Проверьте доступ к файлу.":s.MessageTime>0?s.Message:rig?
                "A / D    Слот        W / S    Устройство        Enter    Поставить        Backspace    Снять        B    Напарник        V    Корпус напарника":
                "ЛКМ    Вращать        Колесо    Масштаб        R    Сброс        A / D    Мир        W / S    Задание        Enter    Выбрать маршрут",
                m,h-44,16,error?Gold:Ice,false,.5f);
            if(rig)
            {
                Box(0,76,w,h-143,Ink,.61f);
                Box(ox,y,394,536);Box(ox+412,y,432,536);Box(ox+862,y,338,536);
                Label("01    /    КОРПУС",ox+22,y+20,14,Cyan,true);
                Label(s.Hull.Name,ox+22,y+47,25,White,true);
                Label("G    "+SystemSpec.For(s.Hull).Name+"   /   встроено",ox+22,y+89,16,s.Hull.Tint);
                for(int i=0;i<2;i++)
                {
                    int j=i;var tool=a.Slot(s.Index,j);
                    Key(ox+22,y+145+i*72,350,58,(7+i)+"      "+Devices.Name(tool)+(a.Upgrade(tool)?"   II":""),()=>s.Socket=j,s.Socket==j);
                }
                Key(ox+22,y+300,350,40,"Снять из слота "+(s.Socket+1),()=>s.SetTool(Tool.None),false,s.RigLocked);
                Label(s.RigLocked?"Корпус уже в рейсе":"Установки хранятся на корпусе",ox+22,y+373,17,Gold,true);
                Key(ox+22,y+406,350,42,a.PersonalHull==0?"R    Облик    /    Заводской":"R    Облик    /    "+Devices.Bodies[a.PersonalHull],a.CyclePrototype,false,(a.Recovered&292)==0);
                Label("Облик для разведки и главы II",ox+22,y+460,15,Muted);
                Label("Уровень II дают чертежи из тайников.",ox+22,y+486,16,Muted);
                float x=ox+434;
                Label("02    /    МОДУЛИ     •     СЛОТ "+(s.Socket+1),x,y+20,14,Cyan,true);
                for(int i=0;i<6;i++)
                {
                    var t=(Tool)(i+1);int j=i;bool mark=s.ToolId==j;
                    string here=t==a.Slot(s.Index,0)?"[7]   ":t==a.Slot(s.Index,1)?"[8]   ":"";
                    Key(x,y+55+i*50,388,44,here+Devices.Name(t)+(a.Upgrade(t)?"   II":""),()=>s.ToolId=j,mark);
                }
                Tool value=(Tool)(s.ToolId+1);
                Label(Devices.Info[s.ToolId],x,y+365,16,White);
                Label(Devices.Grade[s.ToolId],x,y+392,15,a.Upgrade(value)?Cyan:Muted);
                Label("Перезарядка   /   "+Devices.Delay(value)+" с",x,y+420,15,Gold);
                Key(x,y+465,388,48,"ENTER    УСТАНОВИТЬ",()=>s.SetTool(value),!s.RigLocked,s.RigLocked);
                x=ox+884;
                bool child=s.Profile.Child!=0;
                Label("03    /    GENESIS",x,y+20,14,Cyan,true);
                Label(child?"DS-"+s.Profile.Child:"Нет сигнала",x,y+51,24,White,true);
                Label(child?"Уровень "+a.Tier+"   /   Опыт "+a.XP:"Доставьте ядро в Genesis",x,y+95,17,Gold);
                Box(x,y+129,294,5,0x254058);Box(x,y+129,294*Min(1,a.XP/60f),5,Cyan);
                Key(x,y+160,294,45,child && a.Wing?"B     В КРЫЛЕ":"B     В ДОКЕ",s.SwitchWing,child&&a.Wing,!child);
                Key(x,y+216,294,45,"V     "+Devices.Bodies[a.Body],a.NextBody,false,!child|| (a.Recovered&292)==0);
                Label(a.WingMood+"    /    Доверие "+a.Pact,x,y+290,16,Gold);
                Label("1    Следовать     2    Ждать",x,y+325,16);
                Label("Грузов доставлено    "+a.Delivered,x,y+360,16);
                Label(a.Cargo>0?"Образец   /   Шлюз "+Devices.Origin(a.Cargo):"Забирает образцы из тайников",x,y+386,15,Cyan);
                Label("II    24   /   Быстрые залпы",x,y+446,16,Muted);
                Label("III   60   /   Дальнее наведение",x,y+477,16,Muted);
                return;
            }
            Span<Vector2> labels=stackalloc Vector2[6];
            int placed=0;
            for(int j=0;j<Session.Sites.Length;j++)
            {
                int i=(s.SiteId+j)%Session.Sites.Length;
                var p=s.Pixel(s.PlanetAt(i),out float z);bool focus=i==s.SiteId;
                float b=p.Y+Min(1,720/h)*h*1.45f/z*(focus?1.85f:1.42f)*Sqrt(s.Range);
                bool Fits(float top)
                {
                    if(p.X<88 || p.X>w-507 || top<80||top>h-96)return false;
                    for(int q=0;q<Session.Sites.Length;q++)
                    {
                        if(i==q)continue;
                        var other=s.Pixel(s.PlanetAt(q),out _);
                        if(Abs(other.X-p.X)<125 && Abs(other.Y-top-14)<59)return false;
                    }
                    return true;
                }
                if(!Fits(b))b=p.Y-(b-p.Y)-29;
                if(!Fits(b))
                {
                    if(!focus)continue;
                    b=p.Y-14;
                    p.X+=p.X<(w-420)*.5f?148:-148;
                    if(!Fits(b))continue;
                }
                bool overlaps=false;
                for(int q=0;q<placed;q++)if(Abs(labels[q].X-p.X)<175 && Abs(labels[q].Y-b)<32)overlaps=true;
                if(overlaps)continue;
                labels[placed++]=new Vector2(p.X,b);
                var site=Session.Sites[i];
                Box(p.X-87,b,174,29,focus?Cyan:Ink,.94f);
                Label(site.Name,p.X,b+4,16,focus?Ink:White,true,.5f);
            }
            Label("ПОРТАЛЫ",36,99,14,Muted,true);
            Box(36,134,33,2,Cyan);Label("Связь",80,125,15);
            for(int i=0;i<3;i++)Box(36+i*12,160,7,2,Muted);
            Label("Нет связи",80,151,15,Muted);
            float panel=w-418,l=panel+24,cy=h*.5f-265;
            Box(panel,76,418,h-143,0x071623);
            Box(panel,76,2,h-143,0x27445c);
            Label($"0{s.SiteId+1}    /    06",l,cy,14,s.Focus.Tint,true);
            Label(s.Focus.Name,l,cy+24,26,White,true);
            Label(s.History(0),l,cy+69,16,Gold);
            Label(s.History(1),l,cy+93,16,Ice);
            var world=s.SurveyRegion;int mask=a.Explored(world);
            Label("ИССЛЕДОВАНО    "+Session.CountMarks(mask)+" / 4",l,cy+140,14,Cyan,true);
            var list=Expedition.Landmarks[(int)world];
            for(int i=0;i<list.Length;i++)
            {
                float x=l+(i%2)*173,b=cy+166+i/2*23;
                Box(x,b+6,8,8,a.Saw(world,i)?Cyan:0x40566a);
                Label(list[i].Name,x+17,b,15,a.Saw(world,i)?White:Muted);
            }
            int count=s.Focus.Missions.Length;
            Label("ЗАДАНИЯ    /    "+count,l,cy+230,14,Cyan,true);
            for(int i=0;i<count;i++)
            {
                int j=i;var job=s.Focus.Missions[i];bool ok=s.Available(job);
                Key(l,cy+257+i*39,362,34,s.JobName(job)+(ok?"":"   •   закрыто"),()=>s.JobId=j,s.JobId==j);
            }
            if(s.SiteId<3)
            {
                int id=s.SiteId*3;
                string t="Тайники    "+Session.CountMarks((a.Recovered>>id)&7)+" / 3";
                if(count<5)Label(t,l,cy+415,15,Muted);
                else Label(t,l+215,cy+140,14,Muted);
                if(a.Kept(id+2))Label(Devices.Memory[s.SiteId],l,cy+454,14,Gold);
            }
            bool ready=s.Available(s.Proposed);
            Key(l,cy+486,362,46,ready?"ENTER    ПРОЛОЖИТЬ МАРШРУТ":s.Proposed==Activity.ReturnFlight?"Поднимите груз в «Тишине»":s.Proposed==Activity.Evacuation?"Спасите самописец в «Сдвиге»":"Получите допуск в секторе 07",s.SetCourse,ready,!ready);
        }
    }
}

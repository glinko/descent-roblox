using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    // The map holds a snapshot of a paused route, never a second simulation.
    public sealed class FlightChart
    {
        const uint Ink=0x06131e,White=0xf1f8ff,Green=0x6cf4ed,Gold=0xffbd66,Muted=0x94afc4;
        readonly Sortie game;
        readonly List<Vector3> route=new List<Vector3>();
        readonly List<Vector3> alternative=new List<Vector3>();
        public int OtherMeters {get;private set;}
        readonly Vector3 goal,position,heading;
        readonly List<(Vector3 A,Vector3 B)> lines;
        public int Meters {get;}
        public float Yaw {get;private set;}=-30;
        public float Pitch {get;private set;}=32;
        readonly bool briefing;
        public FlightChart(Sortie g,FlightChart previous=null,bool preview=false)
        {
            briefing=preview;
            if(previous!=null){Yaw=previous.Yaw;Pitch=previous.Pitch;}
            game=g; goal=g.Goal;position=g.P.Pos;heading=g.P.Forward;
            lines=new List<(Vector3,Vector3)>(g.Map.Tunnels);
            if(g.Raid)
            {
                lines.Clear();
                lines.Add((Level.Throne,Level.BoreNorth));
                for(int z=200;z<680;z+=40)
                    lines.Add((SolarWind.Spine(true,z,g.Time),SolarWind.Spine(true,z+40,g.Time)));
                lines.Add((Level.IrisPort,Level.Sunstone));
                foreach(var pos in Level.Hardpoints)lines.Add((Level.IrisPort,pos));
            }
            if(g.MirrorRun)foreach(var pair in g.OtherLayer.Tunnels)lines.Add(pair);
            if(g.Silent)
            {
                if(briefing)
                {
                    // The old plan survives only in the bay. In flight the receiver
                    // reconstructs local sections without revealing distant junctions.
                    if(g.AtGlass){lines.Clear();lines.Add((position,goal));}
                    else
                    {
                        var top=g.Below?alternative:route;
                        var bottom=g.Below?route:alternative;
                        top.AddRange(new[]{position,Vector3.Zero,Level.ReturnArch,Level.Lookout});
                        bottom.AddRange(new[]{position,Vector3.Zero,Level.ForkShaft,Level.Underpass,Level.Rise,
                            Level.ReturnArch-V.Y*100,Level.ReturnArch,Level.Lookout});
                        goal=Level.Lookout;
                    }
                    for(int j=1;j<route.Count;j++)Meters+=(int)Distance(route[j-1],route[j]);
                }
                else
                {
                    lines.Clear();
                    bool Seen(Vector3 point)=>Distance(point,position)<60 || g.InSound(point);
                    foreach(var t in g.Map.Tunnels)
                    {
                        int count=(int)Ceiling(Distance(t.A,t.B)/10);
                        for(int j=0;j<count;j++)
                        {
                            var a=Vector3.Lerp(t.A,t.B,j/(float)count);
                            var b=Vector3.Lerp(t.A,t.B,(j+1f)/count);
                            if(Seen((a+b)*.5f))lines.Add((a,b));
                        }
                    }
                    goal=g.ShowCourse && Seen(g.Hint)?g.Hint:position;
                    if(goal!=position){route.Add(position);route.Add(goal);}
                }
            }
            else if(g.CanDivert)
            {
                int Via(Vector3 point,List<Vector3> path)
                {
                    int here=g.Map.Trace(position,point,path);
                    if(point==Level.Origin)return here;
                    var tail=new List<Vector3>();
                    int after=g.Map.Trace(point,Level.Origin,tail);
                    path.AddRange(tail);
                    return here<0 || after<0?-1:here+after;
                }
                Meters=Via(goal,route);
                OtherMeters=Via(g.Salvage?(g.CalderaPassed?Level.Origin:Level.Basin):Level.Lens,alternative);
            }
            else Meters=g.Guidance.Trace(position,goal,route);
            if(briefing && g.Cooling)
            {
                var alternate=new Level();
                alternate.SupplyRing(g.Map.MainOnline?GridPower.Off:GridPower.Main);
                OtherMeters=alternate.Trace(position,goal,alternative);
            }
            if(g.LoadedRun)OtherMeters=g.Alternate.Trace(position,goal,alternative);
        }
        public void Turn(Frame f)
        {
            if(f.Reset){Yaw=-30;Pitch=32;return;}
            if(f.Held && !f.Click)
            {
                Yaw=(Yaw+f.Delta.X*.34f)%360f;
                Pitch=Max(-89,Min(89,Pitch+f.Delta.Y*.32f));
            }
        }
        public void Draw(IOverlay ui,float m,float mid)
        {
            float x=m-512,y=mid-280,r=m+201;
            var map=game.Map;
            bool race=map.Course;
            string world=game.Story?Session.ChapterName(game.Kind).ToUpperInvariant():game.Silent?"SILENCE    /    ТИШИНА":game.Prism?"A-17    /    ИРИС":game.Listening?"A-17    /    ЭХО В КАМНЕ":game.Shifting?"A-17    /    СДВИГ":race?map.CourseName:map.World==Region.Nexus?"NEXUS":map.World==Region.Sector?"СЕКТОР 07":"A-17    /    HOLLOW";
            ui.Rect(0,0,2*m,2*mid,Ink,.86f);
            ui.Rect(x-32,y-23,1088,606,Ink,1);
            ui.Rect(x-32,y-23,1088,3,Green);
            ui.Text(world,x,y,27,White,0,true);
            ui.Text(game.Story?(briefing?"ПЛАН ВЫЛЕТА":"МАРШРУТ    /    ПАУЗА"):game.Silent?(briefing?"СХЕМА ДО ПОТЕРИ СВЯЗИ":"БЛИЖНИЙ ПРИЁМ    /    ПАУЗА"):briefing?(game.Prism?"ВИТРАЖ    /    ПЛАН ВЫЛЕТА":game.Listening?"ЧАСТОТЫ    /    ПЛАН ВЫЛЕТА":"ОСТЫВАНИЕ    /    ПЛАН ВЫЛЕТА"):"СХЕМА МАРШРУТА    /    ПАУЗА",x+664,y+9,15,Muted,1,true);
            ui.Rect(x,y+60,667,411,0x0b2031,1);
            for(int i=1;i<16;i++)ui.Rect(x+i*41.7f,y+60,1,411,0x17354b,.65f);
            for(int i=1;i<10;i++)ui.Rect(x,y+60+i*41,667,1,0x17354b,.65f);
            var rotation=Rot(X,Pitch)*Rot(Y,Yaw);
            var lo=new Vector2(float.PositiveInfinity);
            var hi=new Vector2(float.NegativeInfinity);
            Vector2 Flat(Vector3 p)
            {
                var q=rotation.Apply(p);
                return new Vector2(q.X,-q.Y);
            }
            void Include(Vector3 p)
            {
                var q=Flat(p);
                lo=Vector2.Min(lo,q);hi=Vector2.Max(hi,q);
            }
            foreach(var e in lines){Include(e.A);Include(e.B);}
            if(game.WindActive)
                for(int j=0;j<=28;j++)
                    for(int a=0;a<8;a++)Include(SolarWind.Surface(game.Raid,j/28f,a*PI*.25f,game.Time));
            if(game.Silent && !briefing && game.InSound(game.Buoy))Include(game.Buoy);
            if(game.Silent && !briefing && game.Watch?.Alive==true && game.InSound(game.Watch.Pos))Include(game.Watch.Pos);
            Include(position);Include(goal);
            var scale=Min(589/Max(1,hi.X-lo.X),333/Max(1,hi.Y-lo.Y));
            var pivot=new Vector2(x+333,y+265)-(lo+hi)*(.5f*scale);
            Vector2 Project(Vector3 p)=>pivot+scale*Flat(p);
            void Stroke(Vector2 a,Vector2 b,float width,uint color)
            {
                if((a-b).LengthSquared()>.01f)ui.Line(a.X,a.Y,b.X,b.Y,width,color);
            }
            void Node(Vector2 a,float radius,uint color)=>ui.Rect(a.X-radius,a.Y-radius,2*radius,2*radius,color);
            if(game.WindActive)
            {
                for(int j=0;j<=20;j++)
                {
                    var prev=Project(SolarWind.Surface(game.Raid,j/20f,0,game.Time));
                    for(int i=1;i<=20;i++)
                    {
                        var q=Project(SolarWind.Surface(game.Raid,j/20f,i*PI*.1f,game.Time));
                        Stroke(prev,q,1,0x245869);prev=q;
                    }
                }
            }
            lines.Sort((a,b)=>rotation.Apply(b.A+b.B).Z.CompareTo(rotation.Apply(a.A+a.B).Z));
            foreach(var e in lines)
            {
                var a=Project(e.A);var b=Project(e.B);
                bool ghost=game.MirrorRun && !map.Tunnels.Contains(e);
                uint track=game.MirrorRun?(ghost!=game.Wrecked?0xca7744u:0x3c9fd1u):0x496d87u;
                Stroke(a,b,ghost?5:10,Ink);Stroke(a,b,ghost?2:5,track);Node(a,ghost?1:3,Muted);Node(b,ghost?1:3,Muted);
            }
            if(race)
            {
                for(int i=0;i<map.Gates.Count;i++)
                    Node(Project(map.Gates[i]),3.6f,i<game.Gate?Green:Gold);
            }
            if(map.World==Region.Nexus)
            {
                if(!map.Open)
                {
                    var a=Project(Level.Door);var d=new Vector2(8,8);var e=new Vector2(-8,8);
                    Stroke(a-d,a+d,4,0xff6843);Stroke(a-e,a+e,4,0xff6843);
                }
                Node(Project(Level.Origin),5,Muted);Node(Project(Level.Portal),5,0xb088ff);
                Node(Project(Level.Genesis),5,game.Profile?.Child>0?Green:Muted);
                Node(Project(Level.Foundry),4,0xff955b);
            }
            else if(map.World==Region.Hollow)
            {
                Node(Project(Level.Origin),5,0xb088ff);
                Node(Project(Level.Sill),4,map.Lift?Green:0xff6843);
            }
            else if(!race && !game.Story && !game.Silent && !game.Prism && !game.Listening)Node(Project(Level.Dock),5,0xb088ff);
            for(int i=1;i<alternative.Count;i++)
                Stroke(Project(alternative[i-1]),Project(alternative[i]),3,Gold);
            for(int i=1;i<route.Count;i++)Stroke(Project(route[i-1]),Project(route[i]),4,Green);
            foreach(var gate in game.Portals)Node(Project(gate.At),6,gate.Live?0xbb91ffu:Muted);
            foreach(var bay in map.Secrets)if(bay.Open)Node(Project(bay.Cache),4,Green);
            if(game.Partner)Node(Project(game.Friend),4,0x73a8ff);
            if(game.WorldAfter!=Ending.None)Node(Project(map.Rebuilt),6,Green);
            if(game.Finale)
            {
                Node(Project(Level.ArkOne),5,White);Node(Project(Level.ArkTwo),5,White);
                foreach(var a in Level.Lines)Node(Project(a),4,Gold);
            }
            if(game.Raid)
            {
                Node(Project(Level.Refuge),7,Green);
                Node(Project(Level.Sunstone),7,Gold);
                foreach(var gun in game.Batteries)if(gun.Gun.Alive)Node(Project(gun.Gun.Pos),5,0xff5a48);
            }
            else if(game.Orbit && game.StoryPoint>0)
            {
                for(int i=0;i<3;i++)if((game.Signals&(1<<i))!=0 && !game.Profile.Atlas.Rescued(i))Node(Project(Level.Beacons[i]),6,0xff8643);
                Node(Project(Level.BlackBox),5,Gold);Node(Project(Level.ReceiverDish),6,Green);
                if(game.StoryPoint>=3){Node(Project(Level.BoreNorth),5,White);Node(Project(Level.BoreSide),5,Gold);}
            }
            if(game.MirrorRun)foreach(var knot in Level.Knots)Node(Project(knot),4,White);
            if(game.Maker)foreach(var t in game.Targets)if(t.Alive)Node(Project(t.Pos),t.Guard==null?6:3,Gold);
            if(game.Smelting)
            {
                Node(Project(Level.ColdTap),6,Green);Node(Project(Level.FurnaceTap),6,Gold);
                foreach(var at in Level.Presses)Node(Project(at),4,0xff6035);
            }
            if(game.Duet)
            {
                Node(Project(Level.DuetPlate),6,game.PoweredByWing?Green:0xbf83ff);
                Node(Project(Level.DuetKey),6,Gold);Node(Project(Level.DuetHub),5,White);
            }
            if(game.ReturningHome)
            {
                foreach(var p in new[]{Level.NorthFuse,Level.SouthFuse})
                    Node(Project(p),5,game.HasFuse(p.X<0)?Green:Gold);
                Node(Project(Level.Clutch),4,White);
                Node(Project(game.DoubleAt),6,0xd79bff);
                foreach(var rotor in Sortie.Plant427)Node(Project(rotor.Center),2,0xfc7859);
            }
            if(game.Silent && !game.AtGlass)
            {
                void Mark(Vector3 point,string label,uint tone)
                {
                    var at=Project(point);
                    float a=Math.Clamp(at.X,x+56,x+610),b=Math.Clamp(at.Y-32,y+63,y+445);
                    ui.Rect(a-52,b,104,22,Ink,.94f);
                    ui.Text(label,a,b+3,13,tone,.5f,true);
                    Node(at,4,tone);
                }
                if(briefing)
                {
                    Mark(Level.Lookout,"СВЯЗЬ",Gold);
                    Mark(Vector3.Zero,"РАЗВИЛКА",White);
                    Mark(Level.Underpass,"ШАХТА",game.Below?Green:Gold);
                }
                else
                {
                    if(game.InSound(game.Buoy) && Distance(game.Buoy,position)>12)Mark(game.Buoy,"МАЯК",Green);
                    if(game.Watch?.Alive==true && game.InSound(game.Watch.Pos))Mark(game.Watch.Pos,"ДОЗОРНЫЙ",0xff895f);
                }
            }
            if(game.Prism)
            {
                for(int i=0;i<3;i++)
                {
                    var at=Project(i==2?(game.Throne?Level.Sanctum:Level.Threshold-V.Z*20):Level.Choirs[i]);
                    uint ink=i==2?(game.Throne?0xffc473u:Muted):((game.Profile.ChoirMask & (1<<i))!=0?Green:i==0?0xffab62u:0xcd9cffu);
                    Node(at,6,ink);
                    float px=Math.Clamp(at.X,x+44,x+619),py=Math.Clamp(at.Y+(i==0?17:-41),y+65,y+441);
                    ui.Rect(px-42,py,84,22,Ink,.95f);
                    ui.Text(i==0?"ЖНЕЦ":i==1?"ТКАЧ":game.Throne?"МАТКА":"ЗАТВОР",px,py+3,13,ink,.5f,true);
                }
            }
            if(game.Listening)
            {
                for(int i=0;i<3;i++)
                {
                    bool fixedPoint=game.Logged(i) || game.Readings>=2 || i==game.Channel && game.Pinpointed;
                    var at=Project(fixedPoint?Level.Wells[i]:Level.Mouth(i));
                    uint band=game.Logged(i)?Green:Level.Bands[i];
                    if(fixedPoint)Node(at,6,band);
                    else for(int k=0;k<12;k+=2)
                    {
                        Vector2 Rim(int j)=>at+new Vector2(Cos(j*PI/6),Sin(j*PI/6))*19;
                        Stroke(Rim(k),Rim(k+1),2,band);
                    }
                    float px=Math.Clamp(at.X,x+49,x+618),py=Math.Clamp(at.Y+(i==2?23:-45),y+65,y+440);
                    ui.Rect(px-47,py,94,22,Ink,.94f);
                    ui.Text(Level.WellNames[i],px,py+3,13,band,.5f,true);
                }
            }
            if(game.Cooling)
            {
                var leak=Project(Level.Leak);var pump=Project(Level.Pump);
                var dock=Project(Level.DryDock);
                var hot=Project(Level.Elbow);
                if(briefing){Stroke(leak,hot,3,0xff8257);Stroke(hot,pump,3,0xff8257);}
                Node(leak,5,0xff6850);Node(pump,6,0xffbb56);
                void Label(Vector2 p,string text,uint color,float dy)
                {
                    float sx=Math.Clamp(p.X,x+55,x+612),sy=Math.Clamp(p.Y+dy,y+64,y+443);
                    ui.Rect(sx-52,sy,104,23,Ink,.93f);
                    ui.Text(text,sx,sy+3,13,color,.5f,true);
                }
                Label(dock,"СУХОЙ ДОК",White,15); Label(leak,"УТЕЧКА",0xff9667,-40); Label(pump,"НАСОС",Gold,15);
            }
            if(game.LoadedRun)
            {
                var at=Project(Level.Sill);
                for(int i=0;i<12;i++)
                {
                    Vector2 Ping(int k)=>at+new Vector2(Cos(k*PI/6),Sin(k*PI/6))*9;
                    Stroke(Ping(i),Ping(i+1),2.5f,0xff6554);
                }
            }
            if(map.World==Region.Fault)
            {
                Node(Project(Level.Origin),6,0xb088ff);
                if(map.Sealed)
                {
                    var stop=Project(Level.Fracture);
                    Stroke(stop-new Vector2(8,8),stop+new Vector2(8,8),4,0xff6749);
                    Stroke(stop-new Vector2(8,-8),stop+new Vector2(8,-8),4,0xff6749);
                }
                if(game.CanDivert)
                {
                    Node(Project(Level.Basin),5,0x7cf8d4);
                    Node(Project(Level.Lens),6,0xffbe54);
                }
            }
            var target=Project(goal);
            if(!game.Silent || goal!=position)for(int i=0;i<4;i++)
            {
                Vector2 Corner(int n)=>target+new Vector2(Cos(n*PI/2),Sin(n*PI/2))*12;
                Stroke(Corner(i),Corner(i+1),3,Gold);
            }
            var ship=Project(position);
            if(game.Escorting)
            {
                var tender=Project(game.Courier);
                // Keep the marker readable when both symbols meet at a portal.
                var d=tender-ship;
                if(d.Length()<17)tender=ship+(d.LengthSquared()>.001f?Vector2.Normalize(d):Vector2.UnitX)*17;
                Node(tender,8,Ink);Node(tender,5,0xd297ff);
            }
            var dir=Flat(heading);
            Node(ship,8,Ink);Node(ship,5,White);
            if(dir.LengthSquared()>.01f)
            {
                var v=Vector2.Normalize(dir);
                var left=new Vector2(-v.Y,v.X)*6;
                Stroke(ship+v*19,ship+v*8+left,3,White);
                Stroke(ship+v*19,ship+v*8-left,3,White);
            }
            if(game.Story)
            {
                ui.Text("ДО ЦЕЛИ    /    "+Meters+" м",r,y+7,16,Green,0,true);
                ui.Text(game.StoryObjective,r,y+43,17,White,0,true);
                var story=Session.BookFor(game.Kind);
                for(int i=0;i<story.Directions.Length;i++)
                    ui.Text(story.Directions[i],r,y+114+i*39,16,i==0?Gold:White);
                for(int i=0;i<story.Tips.Length;i++)
                    ui.Text(story.Tips[i],r,y+310+i*36,15,i==0?Green:Muted);
                ui.Text("ЛКМ    Повернуть     /     R    Исходный вид",x,y+513,16,Muted);
                return;
            }
            if(game.Silent)
            {
                ui.Text(briefing && Meters>0?$"ВЫБРАННЫЙ ПУТЬ    /    {Meters} м":game.AtGlass?"УЗЕЛ СВЯЗИ":"ДАЛЬНЯЯ СВЯЗЬ ПОТЕРЯНА",r,y+7,16,Green,0,true);
                ui.Text(game.QuietObjective,r,y+43,17,White,0,true);
                if(game.AtGlass)
                {
                    ui.Text("За стеклом есть сигнал.",r,y+102,16,White);
                    ui.Text("Войдите в кольцо лицом к окну.",r,y+138,16,Muted);
                    ui.Text("X    Затормозить и замереть",r,y+184,16,Green);
                    ui.Text("F    Поднять контейнер",r,y+222,16,Green);
                }
                else
                {
                    for(int i=0;i<2;i++)
                    {
                        float row=y+88+i*82;
                        bool selected=game.Below==(i==1);
                        ui.Rect(r,row,308,70,selected?0x193948u:0x0d2231u);
                        ui.Rect(r,row,3,70,selected?Green:Gold);
                        ui.Text(i==0?"ВЕРХНИЙ ТОННЕЛЬ":"НИЖНЯЯ ШАХТА",r+14,row+9,16,selected?Green:Gold,0,true);
                        ui.Text(i==0?"Короткий путь мимо Дозорного":"Обход под постом охраны",r+14,row+37,15,White);
                    }
                    ui.Text("F    Маяк и импульс",r,y+277,17,Green,0,true);
                    ui.Text("У развилки подайте сигнал.",r,y+315,16,White);
                    ui.Text("Дозорный полетит к маяку.",r,y+344,16,White);
                    ui.Text("Нырните в шахту или атакуйте.",r,y+373,16,White);
                }
                ui.Text("ЛКМ    Повернуть     /     R    Исходный вид",x,y+513,16,Muted);
                return;
            }
            if(game.Prism)
            {
                ui.Text("СТАНЦИЯ    /    "+Meters+" м",r,y+7,16,Green,0,true);
                ui.Text(game.IrisObjective,r,y+42,18,White,0,true);
                for(int i=0;i<3;i++)
                {
                    float row=y+86+i*80;
                    bool done=i<2 && (game.Profile.ChoirMask & (1<<i))!=0;
                    uint ink=done?Green:i==1?0xd1a0ffu:Gold;
                    bool selected=game.Throne?i==2:i==game.Choir;
                    ui.Rect(r,row,308,70,selected?0x193948u:0x0d2231u);
                    ui.Rect(r,row,3,70,ink);
                    ui.Text(i==0?"ЖНЕЦ":i==1?"ТКАЧ":"МАТКА",r+14,row+8,16,ink,0,true);
                    ui.Text(done?"ТИШИНА":selected?"ЦЕЛЬ":i==2?"ЗАКРЫТО":"",r+291,row+10,14,White,1,true);
                    ui.Text(i==0?"Уклоняйтесь от тарана":i==1?"Пропустите сеть мимо":"Сначала сбейте зеркала",r+14,row+38,15,Muted);
                }
                ui.Text(game.CanSwitchChoir?"Tab    Выбрать другой хор":game.Throne?"Затвор сердца открыт":"Идите по бирюзовой линии",r,y+345,16,Gold,0,true);
                ui.Text("Y    Приглушить переливы в полёте",r,y+385,15,White);
                ui.Text("V    Вид из кабины",r,y+413,15,Muted);
                ui.Text("ЛКМ    Повернуть     /     R    Исходный вид",x,y+513,16,Muted);
                return;
            }
            if(game.Listening)
            {
                ui.Text("ГЕОЛОКАЦИЯ    /    "+game.Readings+" ИЗ 3",r,y+7,15,Green,0,true);
                ui.Text(game.SignalObjective,r,y+42,18,White,0,true);
                for(int i=0;i<3;i++)
                {
                    bool selected=game.Channel==i;
                    float top=y+89+i*79;
                    uint ink=game.Logged(i)?Green:Level.Bands[i];
                    ui.Rect(r,top,308,70,selected?0x17384bu:0x0e2231u);
                    ui.Rect(r,top,3,70,ink);
                    ui.Text(Level.WellNames[i],r+16,top+10,16,ink,0,true);
                    ui.Text(game.Logged(i)?"В СЕТИ":selected?"ПРИЁМ":"",r+290,top+12,13,White,1,true);
                    string feature=i==0?"Верхний ярус":i==1?"Боковой грот":"Нижний ствол";
                    ui.Text(feature,r+16,top+38,15,Muted);
                    if(selected)ui.Text(Meters+" м",r+290,top+36,16,White,1,true);
                }
                ui.Text(game.FragmentReady?"F    Забрать ответ у зонда":game.FoundSignal?"Стреляйте после залпа Ловца":game.Readings==2?"Третья скважина обнаружена":"Круги показывают входы в залы",r,y+342,16,Gold,0,true);
                ui.Text(game.FoundSignal?"Красные лучи отмечают залп":game.CanTune?"Два зонда укажут третью точку":"Бирюзовая линия ведёт к цели",r,y+372,15,White);
                ui.Text(game.FoundSignal?"Стрейф в сторону от лучей":"X    Снизьте скорость у зонда",r,y+401,15,Muted);
                ui.Text("ЛКМ    Повернуть     /     R    Исходный вид",x,y+513,16,Muted);
                return;
            }
            if(game.Cooling)
            {
                ui.Text("РАСПРЕДЕЛЕНИЕ ЭНЕРГИИ",r,y+7,15,Green,0,true);
                ui.Text(briefing?(game.Profile.Power==GridPower.Off?"Обе линии обесточены":"Питание   /   "+game.Profile.GridName):game.CoolingObjective,r,y+44,18,White,0,true);
                for(int i=0;i<2;i++)
                {
                    bool main=i==0;
                    bool selected=(briefing?game.Profile.Power:game.Feed)==(main?GridPower.Main:GridPower.Dock);
                    float top=y+94+i*112;
                    uint ink=selected?Green:Muted;
                    ui.Rect(r,top,308,100,selected?0x103442u:0x0e2231u);
                    ui.Rect(r,top,3,100,ink);
                    ui.Text(main?"МАГИСТРАЛЬ":"РЕМОНТНЫЙ ДОК",r+13,top+10,16,ink,0,true);
                    if(briefing)ui.Text((map.MainOnline==main?Meters:OtherMeters)+" м",r+294,top+10,16,White,1,true);
                    else if(selected)ui.Text("ВЫБОР",r+294,top+12,13,ink,1,true);
                    ui.Text(main?"Прямой путь к утечке":"До +20 брони за стыковку",r+13,top+41,16,White);
                    ui.Text(main?"Полная тяга с грузом в NEXUS":"Без затрат после доставки",r+13,top+68,15,Muted);
                }
                ui.Text(briefing?"РАССТОЯНИЕ ОТ ДОКА ДО УТЕЧКИ":game.PowerReady?"НАСОС ЗАПУЩЕН":game.LeakFound?$"ДО ПЕРЕГРЕВА   /   {game.Remaining:F1} с":"ДРОНЫ У РАЗРЫВА",r,y+334,14,Gold,0,true);
                ui.Text(briefing?"Бирюзовый путь доступен сейчас":game.PowerReady?"У насоса нажмите F для подачи":$"До цели по тоннелям    {Meters} м",r,y+369,15,White);
                ui.Text(briefing?"Смена питания после вылета":"Смена линии до подачи безопасна",r,y+397,15,Muted);
                ui.Text("ЛКМ    Повернуть     /     R    Исходный вид",x,y+513,16,Muted);
                return;
            }
            if(game.CanDivert)
            {
                ui.Text("ВЫХОД ИЗ ШАХТЫ",r,y+7,15,Green,0,true);
                ui.Text($"До закрытия    {game.Remaining:F1} с",r,y+46,22,White,0,true);
                for(int i=0;i<2;i++)
                {
                    bool selected=game.Salvage==(i==1);
                    float top=y+100+i*91;
                    uint c=selected?Green:Gold;
                    ui.Rect(r,top,308,78,0x0e2231);
                    ui.Rect(r,top,3,78,c);
                    ui.Text(i==1?"САМОПИСЕЦ":game.CalderaPassed?"К ШЛЮЗУ":"КАЛЬДЕРА",r+14,top+12,16,c,0,true);
                    ui.Text((selected?Meters:OtherMeters)+" м",r+292,top+12,17,White,1,true);
                    ui.Text(i==0?"Уйти без записи":"Запись откроет заезд",r+14,top+43,16,Muted);
                }
                ui.Text("×    ГЛАВНАЯ ШАХТА ЗАВАЛЕНА",r,y+302,15,0xff8050,0,true);
                ui.Text("Бирюзовая линия — ваш маршрут",r,y+350,16,Green);
                ui.Text("Золотая — второй путь к шлюзу",r,y+382,16,Gold);
                ui.Text("ЛКМ    Повернуть     /     R    Исходный вид     /     Esc    Пауза",x,y+513,16,Muted);
                return;
            }
            if(game.LoadedRun)
            {
                bool bypass=game.Run.Bypass;
                ui.Text(game.Escorting?"A-17     /     РАЗРЫВ":"A-17     /     ТИХИЙ ХОД",r,y+7,15,Green,0,true);
                ui.Text(game.Escorting?"К порталу вдвоём":$"К порталу   •   {game.Hold} ед. кварца",r,y+46,22,White,0,true);
                for(int i=0;i<2;i++)
                {
                    float row=y+100+i*91;
                    bool selected=bypass==(i==0);
                    uint c=selected?Green:Gold;
                    ui.Rect(r,row,308,78,0x0e2231);
                    ui.Rect(r,row,3,78,c);
                    ui.Text(i==0?"ОБХОД":"ПОДЪЁМНИК",r+15,row+13,16,c,0,true);
                    int len=selected?Meters:OtherMeters;
                    ui.Text(len<0?"—":len+" м",r+292,row+11,18,White,1,true);
                    string note=game.Run.Alert?(i==0?"Боковая галерея":"Через шахту"):(i==0?"Мимо датчика":"Датчик вызовет патруль");
                    ui.Text(len<0?"Выйдите из кольца":note,r+15,row+43,16,0xc6dbee);
                }
                ui.Text(game.Run.Alert?"ТРЕВОГА   /   ОХРАНА АКТИВНА":"КРАСНОЕ КОЛЬЦО   /   ДАТЧИК",r,y+303,16,0xff8664,0,true);
                ui.Text("Белая стрелка — ваш корабль",r,y+353,16,White);
                ui.Text(game.Escorting?$"Транспорт   /   {game.Separation:F0} м   •   {game.OrderText}":"Бирюзовый путь — выбранный",r,y+388,16,game.Escorting?0xd297ffu:Green);
                ui.Text("ЛКМ    Повернуть     /     R    Исходный вид     /     Esc    Пауза",x,y+513,16,Muted);
                return;
            }
            ui.Text("ТЕКУЩАЯ ЦЕЛЬ",r,y+7,15,Green,0,true);
            ui.Text(game.Objective,r,y+51,game.Escorting?17:20,White,0,true);
            ui.Text(Meters<0?"Маршрут недоступен":$"По коридорам   ≈ {Meters} м",r,y+90,17,Muted);
            string[] labels={"Ваш корабль","Следующий участок","Цель",race?"Оставшиеся ворота":map.World==Region.Sector || game.Shifting?"Шлюз":"Портал"};
            uint[] colors={White,Green,Gold,race?Gold:0xb088ff};
            for(int i=0;i<labels.Length;i++)
            {
                float row=y+148+i*36;
                if(i==1)ui.Rect(r,row+8,18,4,Green);
                else if(i==2)
                {
                    var a=new Vector2(r+8,row+10);
                    for(int j=0;j<4;j++)
                    {
                        Vector2 D(int k)=>a+new Vector2(Cos(k*PI/2),Sin(k*PI/2))*8;
                        Stroke(D(j),D(j+1),2,Gold);
                    }
                }
                else ui.Rect(r+3,row+5,10,10,colors[i]);
                ui.Text(labels[i],r+32,row,17,White);
            }
            ui.Rect(r,y+313,308,1,0x35546a);
            string title,one,two;
            if(game.Shifting)
            {
                title=game.Carrying?"ЗАПИСЬ НА БОРТУ":"ПРОПАЛ СИГНАЛ";
                one=game.Carrying?$"До закрытия    {game.Remaining:F1} с":"Идите вниз по главной шахте.";
                two=game.Carrying?"Возвращайтесь к шлюзу.":"У буровой снизьте скорость.";
            }
            else if(game.Escorting)
            {
                title="РАЗРЫВ   /   "+game.Callsign;
                one=$"Транспорт   {game.Separation:F0} м   /   "+game.OrderText;
                two="1   За мной       2   Ждать";
            }
            else if(race)
            {
                title="ПОРЯДОК ВОРОТ";
                one="Войдите со стороны стрелок.";
                two="На обратном ходу нет зачёта.";
            }
            else if(game.Free)
            {
                title="РАЗВЕДКА    /    F";
                one="Фиолетовый   •   Портал";
                two=game.Ferry?"Ведите напарника к шлюзу.":"Зелёный   •   Открытый тайник";
            }
            else if(map.MainOnline || map.DockOnline)
            {
                title=map.MainOnline?"МАГИСТРАЛЬ":"РЕМОНТНЫЙ ДОК";
                one=map.DockOnline?"Сухой док на западе":map.World==Region.Sector?"Открыт коридор к кольцу":"От портала до Genesis";
                two=map.DockOnline?(game.DockRepair>0?"Ремонт использован":"До +20 брони один раз"):"Питание из сектора 07";
            }
            else if(map.World==Region.Sector)
            {
                title="СЕКТОР 07";
                one="Боковые пути ведут к кольцу.";
                two="Реактор на нижнем ярусе.";
            }
            else if(map.World==Region.Hollow)
            {
                title=map.Lift?"ПОДЪЁМНИК ВКЛЮЧЁН":"ПОЛЕ HOLLOW";one="Базовая тяга снижена до 76%.";
                two=game.Survey?"Призма в нижней жиле.":map.Lift?"Прямой путь в верхней шахте.":"Сбросьте скорость у шахты.";
            }
            else if(!map.Open)
            {
                title="×   ПЕРЕМЫЧКА ЗАКРЫТА";one="Везите привод через шахту.";
                two=$"От приёмника до дока   {game.DetourMeters} м";
            }
            else
            {
                title="ПЕРЕМЫЧКА ОТКРЫТА";
                one=game.Job==0?$"До дока на {game.SavedMeters} м короче.":"Летите по прямой магистрали.";
                two=game.Profile.Gateway?"Портал HOLLOW активен.":"Порталу нужен стабилизатор.";
            }
            ui.Text(title,r,y+344,16,map.World==Region.Nexus && !map.Open?Gold:Green,0,true);
            ui.Text(one,r,y+385,16,game.Escorting?0xd297ffu:White);ui.Text(two,r,y+416,16,Muted);
            ui.Text("ЛКМ    Повернуть     /     R    Исходный вид     /     Esc    Пауза",x,y+513,16,Muted);
        }
    }
}

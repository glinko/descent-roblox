using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    public sealed partial class Session
    {
        public sealed class Site
        {
            public readonly string Name;
            public readonly uint Tint;
            public readonly Vector3 Center;
            public readonly Region World;
            public readonly Activity[] Missions;
            public Site(string label,uint tint,Vector3 pos,Region region,params Activity[] jobs)
            {Name=label;Tint=tint;Center=pos;World=region;Missions=jobs;}
        }
        public static readonly Site[] Sites={
            new Site("Сектор 07",0x62caff,new Vector3(-10,2,1),Region.Sector,Activity.Explore,Activity.Meltdown,Activity.Cooling,Activity.Deathmatch,Activity.Racing),
            new Site("NEXUS",0xffba66,new Vector3(-3,-1,-3),Region.Nexus,Activity.Campaign,Activity.Explore,Activity.Haul,Activity.Escort,Activity.ReturnFlight),
            new Site("Астероид A-17",0x84edcc,new Vector3(2,5.8f,3),Region.Hollow,Activity.Explore,Activity.Shift,Activity.Evacuation,Activity.Racing),
            new Site("Разлом породы",0xdb9374,new Vector3(8.8f,1.4f,-3),Region.Seam,Activity.Resonance),
            new Site("Ирис",0xcc91ff,new Vector3(4.8f,-5.5f,1),Region.Iris,Activity.Prism),
            new Site("За стеклом",0x98b0ff,new Vector3(-7.5f,-6.3f,3),Region.Silence,Activity.Silence)
        };
        public bool ConsoleOpen=>Mode==ScreenMode.Atlas || Mode==ScreenMode.Rig;
        public int SiteId,JobId,Socket,ToolId;
        public float Latitude,Longitude,Range=1;
        bool turning;
        public Site Focus=>Sites[SiteId];
        public Activity Proposed=>Focus.Missions[JobId];
        public bool Available(Activity a)=>a>=Activity.ReturnFlight?Profile.CanFly(a):a==Activity.Campaign?Profile.Unlocked:a!=Activity.Evacuation||Profile.RecorderSaved;
        public Region SurveyRegion=>Proposed==Activity.Shift || Proposed==Activity.Evacuation?Region.Fault:Focus.World;
        public string JobName(Activity a)
        {
            if(a>=Activity.ReturnFlight)return ChapterName(a);
            switch(a)
            {
                case Activity.Campaign:return Profile.Active?"Продолжить рейс":Profile.Title;
                case Activity.Racing:return SiteId==2?"Гонка   /   Разлом":"Гонка   /   Вертикаль";
                case Activity.Deathmatch:return "Боевой допуск";
                case Activity.Explore:return "Свободный полёт";
                case Activity.Haul:return "Тихий ход   /   тренировка";
                case Activity.Escort:return "Разрыв"+(Profile.EscortAvailable||Profile.Escort.Active?"":"   /   симулятор");
                case Activity.Shift:return "Сдвиг";
                case Activity.Evacuation:return "Эвакуация";
                case Activity.Cooling:return "Остывание";
                case Activity.Resonance:return "Эхо в камне";
                case Activity.Prism:return "Витраж";
                case Activity.Silence:return "Тишина";
                default:return "Meltdown";
            }
        }
        public string History(int row)
        {
            var p=Profile;
            switch(SiteId)
            {
                case 0:return row==0?"Сеть   /   "+p.GridName:p.Unlocked?"Допуск в NEXUS получен":"Допуск через гонку или бой";
                case 1:if(row==0 && p.Chapters>0)return "Ангар 427   /   Архив открыт";
                    return row==0?(p.Gateway?"Портал в A-17 стабилен":p.Drive?"Перемычка открыта":"Перемычка обесточена"):
                    p.Child!=0?"Genesis   /   DS-"+p.Child:"Genesis ждёт ядро";
                case 2:return row==0?(p.ShiftCleared?"Обвал пройден":"Разлом нестабилен"):p.RecorderSaved?"Самописец спасён   •   трасса открыта":p.ShiftCleared?"Самописец остался под завалом":"Самописец не доставлен";
                case 3:return row==0?(p.ContactLogged?"Ловец передал ваш код":"Ожидается ответ Ловца"):p.ContactLogged && p.BoreMask==0?"Колодцы   /   3 из 3":"Колодцы   /   "+CountMarks(p.BoreMask)+" из 3";
                case 4:return row==0?(p.IrisCleared?"Матка уничтожена":"Матка охраняет престол"):p.IrisCleared && p.ChoirMask==0?"Хоры   /   2 из 2":"Хоры   /   "+CountMarks(p.ChoirMask)+" из 2";
                default:return row==0?(p.DeliveredParcel?"Контейнер передан в NEXUS":p.HasParcel?"Получена посылка":p.QuietRecord==1?"Достигнуто стекло":"Сигнал за стеклом"):p.HasParcel?"Отражение вышло на связь":"Связь не установлена";
            }
        }
        public static int CountMarks(int n){int c=0;for(;n>0;n>>=1)c+=n&1;return c;}
        public bool Link(int to)=>to==1?Profile.Unlocked:to==2?Profile.Gateway:to==3?Profile.ShiftCleared:to==4?Profile.ContactLogged:Profile.IrisCleared;
        public Vector3 PlanetAt(int n)
        {
            float k=Height*.5f/Tan(19*Deg),d=36;
            float scale=Min(1,720/Height)*Range;
            var v=(Rot(X,Latitude)*Rot(Y,Longitude)).Apply(Sites[n].Center)*scale;
            // Anchor the projected centre in the usable viewport even at ultrawide resolutions.
            return v+d*Z-X*(210*(d+v.Z)/k);
        }
        public void OpenConsole(bool rig)
        {
            Mode=rig?ScreenMode.Rig:ScreenMode.Atlas;drag=turning=false;MessageTime=0;
            if(rig){ToolId=Math.Max(0,(int)Profile.Atlas.Slot(Index,Socket)-1);return;}
            for(int i=0;i<Sites.Length;i++)
            {
                int j=Array.IndexOf(Sites[i].Missions,Choice);
                if(j<0 || Free && Sites[i].World!=Landscape || Choice==Activity.Racing && (i==2)!=Rift)continue;
                SiteId=i;JobId=j;break;
            }
        }
        public void SetCourse()
        {
            if(!Available(Proposed))return;
            if(Proposed==Activity.Explore)Landscape=Focus.World;
            if(Proposed==Activity.Racing)Rift=SiteId==2;
            Choose(Proposed);Mode=ScreenMode.Bay;Notice("Маршрут   /   "+Focus.Name+"   •   "+JobName(Choice));
        }
        void ReadConsole(Frame f)
        {
            bool rig=Mode==ScreenMode.Rig;
            if(f.Back || (rig?f.Rig:f.Atlas)){Mode=ScreenMode.Bay;Save();return;}
            if(rig?f.Atlas:f.Rig){OpenConsole(!rig);return;}
            if(rig)ReadRig(f);
            else
            {
                if(f.Left || f.Right){SiteId=(SiteId+(f.Left?-1:1)+Sites.Length)%Sites.Length;JobId=0;}
                int count=Focus.Missions.Length;
                if(f.Next || f.Previous || f.Tab)JobId=(JobId+count+(f.Previous?-1:1))%count;
                if(f.Reset){Latitude=Longitude=0;Range=1;}
                if(f.Cursor.X<Width-420)
                {
                    Range=Math.Clamp(Range+f.Wheel*.045f,.72f,1.23f);
                    if(f.Click && f.Cursor.Y>90 && f.Cursor.Y<Height-72)
                    {
                        float best=62;
                        for(int i=0;i<Sites.Length;i++)
                        {
                            var xy=Pixel(PlanetAt(i),out _);
                            float r=Vector2.Distance(xy,f.Cursor);
                            if(r<best){SiteId=i;JobId=0;best=r;}
                        }
                        turning=true;
                    }
                }
                if(!f.Held || f.FocusLost)turning=false;
                if(turning){Longitude+=f.Delta.X*.27f;Latitude=Math.Clamp(Latitude+f.Delta.Y*.25f,-68,68);}
                if(f.Action)SetCourse();
            }
            if(f.Click && ConsoleOpen)Interface.Draw(this,null);
        }
    }

    public static partial class Stage
    {
        public static Geometry Sky()
        {
            var g=new Geometry{Texture="sky"};var rng=new Random(147);
            for(int i=0;i<1850;i++)
            {
                float Rand()=>(float)rng.NextDouble();
                float r=.024f+.10f*Pow(Rand(),7);
                g.Panel(new Vector3((Rand()-.5f)*146,(Rand()-.5f)*66,82+Rand()*14),X*r,-Y*r,
                    i%13==0?0x899faf:i%4==0?0x425e86u:0x233b5au);
            }
            return g;
        }
        public static Geometry Planet(int n)
        {
            var g=new Geometry{Texture="world"};
            var tint=Session.Sites[n].Tint;
            Vector3 P(int j,int k)
            {
                float a=j*PI/22,b=k*PI/22-PI*.5f;
                var u=new Vector3(Cos(a)*Cos(b),Sin(b),Sin(a)*Cos(b));
                return u*(n==2||n==3?1+.07f*Sin(u.X*13)*Sin(6*u.Y+9*u.Z):1);
            }
            for(int j=0;j<44;j++)for(int k=0;k<22;k++)
            {
                var a=P(j,k);var b=P(j+1,k);var c=P(j+1,k+1);var d=P(j,k+1);
                if(k>0)g.Tri(a,d,b,tint);if(k<21)g.Tri(b,d,c,tint);
            }
            return g;
        }
        static void Orrery(Session s,IStage v)
        {
            v.Mesh("nebula",new Vector3(0,0,108),Quaternion.Identity,Vector3.One);
            v.Mesh("sky",new Vector3(Sin(s.Longitude*Deg)*2,s.Latitude*.01f,0),Quaternion.Identity,Vector3.One);
            for(int i=1;i<Session.Sites.Length;i++)
            {
                var a=s.PlanetAt(i-1);var b=s.PlanetAt(i);
                var d=b-a;bool open=s.Link(i);
                for(int j=0;j<18;j+=open?18:2)
                {
                    var at=a+d*((j+(open?9:.5f))/18);
                    v.Mesh("orb",at,Face(d),new Vector3(.025f,.025f,d.Length()/(open?2:36)),open?0x398f9cu:0x364959u);
                }
                float t=.5f+.34f*Sin(s.Clock*.86f+i);
                v.Mesh("ring",a+d*.5f,Face(d)*Rot(Y,34),new Vector3(.34f),open?0x8bffebu:0x607385u);
                if(open)v.Mesh("orb",a+d*t,Quaternion.Identity,new Vector3(.092f),0xf5ffeb);
            }
            for(int i=0;i<Session.Sites.Length;i++)
            {
                bool selected=s.SiteId==i;
                var at=s.PlanetAt(i);var site=Session.Sites[i];
                float size=(selected?1.38f:1.1f)*Sqrt(s.Range)*Min(1,720/s.Height);
                v.Mesh("planet"+i,at,Rot(Y,Sin(s.Clock*.14f+i)*16),new Vector3(size));
                var ring=Rot(Z,i%2==1?-23:22)*Rot(X,68);
                if(i!=2 && i!=3)v.Mesh("hairline",at,ring,new Vector3(size*1.61f),site.Tint);
                if(selected)
                {
                    v.Mesh("hairline",at,Quaternion.Identity,new Vector3(size*1.34f),0x68c4d1);
                    v.Mesh("orb",at+ring.Apply(Rot(Z,s.Clock*64).Apply(X*size*1.6f)),ring,new Vector3(.11f),0xffffff);
                }
            }
        }
    }
}

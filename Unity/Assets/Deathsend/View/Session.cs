using System;
using System.Numerics;
using System.IO;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    public enum ScreenMode { Bay, Flight, Pause, Report, Help, Archive, ConfirmLoss, Map, Workshop, Network, Disconnect, Atlas, Rig, Stories, Notes, Chronicle }
    public struct Frame
    {
        public float Dt, Wheel;
        public Vector2 Cursor, Delta;
        public bool Inspect, Click, Held, Back, Action, Left, Right, Tab, Help, Reset, Camera, FocusLost, Log, Chart, Cargo, Workshop;
        public Command Controls;
        public string Text;
        public bool Atlas, Rig, Wind, Mayday, Notes, Chronicle, Stories, Next, Previous, Wing, Body;
        public bool Network, Erase, Location, Haul, Escort, Shift, Cooling, Signal, Prism, Dim, Silence;
    }
    public sealed partial class Session
    {
        public ScreenMode Mode=ScreenMode.Bay, Behind;
        public int Index, Record;
        public Activity Choice=Activity.Racing;
        public Continuity Profile {get;private set;}
        public string Message="";
        public float MessageTime;
        public Region Landscape {get;private set;}
        public bool Rift {get;private set;}
        public int TrackBest=>Rift?Profile.BestRift:Profile.BestRace;
        public string TrackName=>Rift?"Разлом":"Вертикаль";
        public string PlaceName=>Landscape==Region.Hollow?"Астероид A-17":Landscape==Region.Nexus?"Станция NEXUS":"Станция 07";
        public void ChangeLocation()
        {
            if(ShiftSelected)ChangeShift();
            else if(Choice==Activity.Racing)Rift=!Rift;
            else if(Free)Landscape=Landscape==Region.Sector?Region.Hollow:Landscape==Region.Hollow?Region.Nexus:Region.Sector;
        }
        public bool Briefing {get;private set;}
        int tuned=-1,firstChoir;
        bool lowerShaft,planCold;
        void ApplyTuning()
        {
            if(Game.Smelting && Game.ColdCourse!=planCold)Game.ToggleRoute();
            if(Game.CanSelectShaft && lowerShaft!=Game.Below)Game.ToggleRoute();
            if(Game.CanSwitchChoir && firstChoir!=Game.Choir)Game.ToggleRoute();
            if(!Game.CanTune || tuned<0 || Game.Logged(tuned))return;
            for(int j=0;j<3 && Game.Channel!=tuned;j++)Game.ToggleRoute();
        }
        public void Brief()
        {
            if(Mode!=ScreenMode.Bay || (!StoryChosen && Choice!=Activity.Cooling && Choice!=Activity.Resonance && Choice!=Activity.Prism && Choice!=Activity.Silence))return;
            Game=new Sortie(Hull,Choice,Profile);ApplyTuning();
            Briefing=true;Chart=new FlightChart(Game,null,true);Mode=ScreenMode.Map;
        }
        public void CloseMap()
        {
            if(!Briefing){Resume();return;}
            if(Game.Smelting)planCold=Game.ColdCourse;
            if(Game.CanSelectShaft)lowerShaft=Game.Below;
            if(Game.Listening)tuned=Game.Channel;
            if(Game.CanSwitchChoir)firstChoir=Game.Choir;
            Briefing=false;Chart=null;Game=null;Mode=ScreenMode.Bay;
        }
        public bool ShiftSelected=>Choice==Activity.Shift || Choice==Activity.Evacuation;
        public void ChangeShift()
        {
            if(!Profile.RecorderSaved){Notice("Доставьте самописец к шлюзу в «Сдвиге»");return;}
            Choose(Choice==Activity.Shift?Activity.Evacuation:Activity.Shift);
        }
        public bool Free=>Choice==Activity.Explore;
        public bool Inspect {get;private set;}
        public bool Cockpit, Quiet, Invert, Quit, DimIris;
        public float Sensitivity=1,Fov=78;
        public Sortie Game;
        public FlightChart Chart {get;private set;}
        public bool HasMap=>Room==null && Game!=null && Game.Map.Tunnels.Count>0;
        public Action<Cue> Play;
        public int BayShell=>StoryChosen || Free?Profile.Atlas.PersonalHull:0;
        public Hull Hull => Hull.All[Index];
        int reserved;
        public bool CanPlan=>(Choice==Activity.Haul || Choice==Activity.Campaign && Profile.Gateway && !Profile.Active) && Hull.Hold>1;
        public int Planned=>Choice==Activity.Haul?(reserved>0?Math.Min(reserved,Hull.Hold):Hull.Hold):Profile.Active?Profile.Booked:!Profile.Gateway?1:reserved==0?Hull.Hold:Math.Min(Hull.Hold,reserved);
        public void CycleLoad()
        {
            if(CanPlan)reserved=Planned%Hull.Hold+1;
        }
        public bool InFlight => Mode==ScreenMode.Flight;
        public bool Bay => Mode==ScreenMode.Chronicle || Mode==ScreenMode.Notes || Mode==ScreenMode.Stories || ConsoleOpen || Mode==ScreenMode.Bay || Mode==ScreenMode.Network || Mode==ScreenMode.Workshop || Mode==ScreenMode.Archive || (Mode==ScreenMode.Help && Behind==ScreenMode.Bay);
        public Vector3 Eye,Forward,Up,Right;
        public float Lens;
        float boostFov;
        public float Angle=-151, Pitch=-23, Zoom=1, Clock;
        public Frame Input;
        public float Width=1280,Height=720;
        public float Scale=1;
        double remainder;
        Vector2 pending;
        WingOrder pendingOrder;
        bool slotA,slotB,salvo,repair,activate,drag,waitForRelease;
        readonly string primary;
        string settings;
        public Session(string file,int? identity=null)
        {
            primary=file;
            LoadWorld(identity);
        }
        void LoadPilot(string file,int? identity)
        {
            settings=file;
            Profile=new Continuity(string.IsNullOrEmpty(file)?null:Path.Combine(Path.GetDirectoryName(file),"nexus.ds"),identity);
            if(Profile.Unlocked){Choice=Activity.Campaign;Index=Profile.Active?Profile.Busy:Profile.Selected;}
            if(Profile.Status!="")Notice(Profile.Status);
            if(string.IsNullOrEmpty(file) || !File.Exists(file)) return;
            try
            {
                var t=File.ReadAllLines(file);
                if(t.Length<6) return;
                Index=Math.Clamp(int.Parse(t[0]),0,Hull.All.Length-1);
                Sensitivity=Math.Clamp(int.Parse(t[1]),3,24)*.1f;
                Fov=Math.Clamp(int.Parse(t[2]),60,100);
                Quiet=t[3]=="1"; Invert=t[4]=="1"; Record=Math.Max(0,int.Parse(t[5]));
                DimIris=t.Length>6 && t[6]=="1";
                if(Profile.Active)Index=Profile.Busy;
                else if(Profile.Integrity(Index)==0) Index=Profile.Home;
            }
            catch(Exception e) when(e is IOException || e is FormatException || e is OverflowException || e is UnauthorizedAccessException) { }
        }
        public bool SettingsSaved {get;private set;}=true;
        public void Save()
        {
            Game?.SaveKit();
            if(!Profile.Atlas.Flush())Notice("Не удалось записать атлас");
            if(string.IsNullOrEmpty(settings))return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settings));
                File.WriteAllLines(settings+".next",new[]{Index.ToString(),Round(Sensitivity*10).ToString(),Fov.ToString(),
                    Quiet?"1":"0",Invert?"1":"0",Record.ToString(),DimIris?"1":"0"});
                if(File.Exists(settings))File.Replace(settings+".next",settings,null);
                else File.Move(settings+".next",settings);
                SettingsSaved=true;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {SettingsSaved=false;Notice("Не удалось сохранить настройки и рекорд.");}
        }
        public void ToggleInspect()
        {
            if(Mode!=ScreenMode.Bay)return;
            Inspect=!Inspect;
            drag=false;Zoom=1;
        }
        public void Cycle(int d)
        {
            if(Choice==Activity.Escort && Profile.Escort.Active){Notice("Транспорт ждёт назначенный корабль.");return;}
            if(Choice==Activity.Campaign && Profile.Active){Notice("Скрим уже установлен. Продолжите рейс.");return;}
            Index=(Index+d+Hull.All.Length)%Hull.All.Length;Angle=-151; Pitch=-23;Zoom=1;reserved=0;
        }
        public void Notice(string text) { Message=text; MessageTime=4; }
        public void Choose(Activity a)
        {
            if(a>=Activity.ReturnFlight && !Profile.CanFly(a)){Notice("Пройдите предыдущую главу");return;}
            if(a==Activity.Evacuation && !Profile.RecorderSaved)a=Activity.Shift;
            if(Choice!=a)reserved=0;
            Choice=a; MessageTime=0;
            if(a==Activity.Escort && Profile.Escort.Active)Index=Profile.Escort.Model;
            if(a!=Activity.Campaign)return;
            if(Profile.Active)Index=Profile.Busy;
            else if(Profile.Integrity(Index)==0)Index=Profile.Home;
        }
        public void Service()
        {
            if(!Profile.Unlocked || Profile.Active){Notice("Сервис доступен в доке после рейса");return;}
            bool ok=Profile.Service(Index);
            if(ok && !Quiet)Play?.Invoke(Cue.Shield);
            Notice(ok?"Ремонт завершён":Profile.Status.Length>0?Profile.Status:
                Profile.RepairPrice(Index)==0?"Корпус цел":"Не хватает жучков");
        }
        public void Workshop()
        {
            if(Choice!=Activity.Campaign || !Profile.Unlocked || Profile.Active)
            {Notice("Мастерская доступна в кампании между рейсами");return;}
            if(Profile.Integrity(Index)==0){Notice("Сначала восстановите корпус");return;}
            Mode=ScreenMode.Workshop;
            MessageTime=0;
        }
        public void Equip(Module module)
        {
            if(Mode!=ScreenMode.Workshop || Profile.Installed(Index)==module)return;
            if(!Profile.Equip(Index,module))
            {Notice(Profile.Status.Length>0?Profile.Status:"Не хватает жучков");return;}
            if(!Quiet)Play?.Invoke(Cue.Shield);
            Notice(module==Module.Empty?"Модуль продан":Continuity.PartName(module)+"   /   Установлено");
        }
        public void Launch()
        {
            if(Choice==Activity.Campaign)
            {
                if(!Profile.Unlocked){Notice("Пройдите гонку или боевое испытание");return;}
                if(Profile.Active)Index=Profile.Busy;
                else if(!Profile.Begin(Index,Planned))
                {
                    Notice(Profile.Status.Length>0?Profile.Status:"Восстановите корпус или смените его");return;
                }
            }
            if(StoryChosen && !Profile.CanFly(Choice)){OpenStories();return;}
            if(Choice==Activity.Evacuation && !Profile.RecorderSaved){Choose(Activity.Shift);return;}
            if(Choice==Activity.Escort && Profile.Escort.Active)Index=Profile.Escort.Model;
            bool retry=Mode==ScreenMode.Report && Game?.Raid==true && Game.State==Phase.Lost && Game.Stolen;
            Save(); Game=new Sortie(Hull,Choice,Profile,false,Free?Landscape:Rift?Region.Rift:Region.Circuit,Planned); boostFov=0;
            if(retry)Game.RetryExtraction();
            ApplyTuning();tuned=-1;
            Game.Audio=cue=>{if(!Quiet)Play?.Invoke(cue);};
            Resume(); Camera();
        }
        internal void RefreshChart()=>Chart=new FlightChart(Game,Chart,Briefing);
        public void Resume()
        {
            Chart=null;pendingOrder=WingOrder.None;
            Mode=ScreenMode.Flight; pending=Vector2.Zero; slotA=slotB=salvo=repair=activate=false; remainder=0; waitForRelease=Input.Held;
        }
        public void Dock()
        {
            if(Game!=null && !Game.Suspend()){Mode=ScreenMode.Pause;return;}
            if(Game!=null && Game.Trial && Game.State==Phase.Won && Profile.Unlocked)Choose(Activity.Campaign);
            if(Game!=null && Game.Kind==Activity.Campaign && Game.State==Phase.Lost)Index=Profile.Home;
            Game?.SaveKit();
            Mode=ScreenMode.Bay; Game=null; drag=false; reserved=0; Guided=false; Save();
        }
        public void ConfirmLoss()
        {
            if(Mode!=ScreenMode.ConfirmLoss || Game==null)return;
            if(!Game.Abandon()){Mode=ScreenMode.Pause;Notice(Profile.Status);return;}
            Dock();
            Notice("Разум восстановлен в резервном корпусе");
        }
        public void Resize(int w,int h)
        {
            Scale=Min(w/1280f,h/720f); Scale=Max(.1f,Scale);
            Width=w/Scale; Height=h/Scale;
        }
        public void Update(Frame f,int w,int h)
        {
            Resize(w,h);
            f.Cursor/=Scale; Input=f;
            if(Mode==ScreenMode.Network || Room!=null)
            {
                UpdateRoom(f);Camera();return;
            }
            f.Dt=Min(.1f,Max(0,f.Dt));
            Clock+=f.Dt;MessageTime-=f.Dt;
            var mode=Mode;
            if(mode==ScreenMode.Chronicle){ReadChronicle(f);Camera();return;}
            if(mode==ScreenMode.Bay && !Inspect && f.Chronicle){OpenChronicle();Camera();return;}
            if(mode==ScreenMode.Notes){ReadNotes(f);Camera();return;}
            if((mode==ScreenMode.Bay && !Inspect || mode==ScreenMode.Archive) && f.Notes){OpenNotes();Camera();return;}
            if(mode==ScreenMode.Stories){ReadStories(f);Camera();return;}
            if(mode==ScreenMode.Bay && !Inspect && f.Stories){OpenStories();Camera();return;}
            if(ConsoleOpen){ReadConsole(f);Camera();return;}
            if(mode==ScreenMode.Bay && !Inspect && (f.Atlas || f.Rig))
            {OpenConsole(f.Rig);Camera();return;}
            if(f.Dim && (mode==ScreenMode.Bay && Choice==Activity.Prism ||
                mode==ScreenMode.Help || (mode==ScreenMode.Flight || mode==ScreenMode.Pause) && Game?.Prism==true))
                DimIris=!DimIris;
            if(mode==ScreenMode.Bay && Inspect)
            {
                if(f.Back || f.Inspect)ToggleInspect();
                else
                {
                    if(f.Left || f.Right)Cycle(f.Left?-1:1);
                    if(f.Click && f.Cursor.Y>86 && f.Cursor.Y<Height-80 && f.Cursor.X>99 && f.Cursor.X<Width-99)drag=true;
                    if(!f.Held || f.FocusLost)drag=false;
                    if(drag){Angle-=f.Delta.X*.32f;Pitch+=f.Delta.Y*.32f;}
                    Zoom=Min(1.56f,Max(.56f,Zoom+f.Wheel*.06f));
                    if(f.Reset){Angle=-151;Pitch=-23;Zoom=1;}
                    if(f.Click)Interface.Draw(this,null);
                }
                Camera();
                return;
            }
            if(mode==ScreenMode.Bay && f.Inspect)
            {
                ToggleInspect();Camera();return;
            }
            if(mode==ScreenMode.Workshop)
            {
                if(f.Workshop||f.Back||f.Action)Mode=ScreenMode.Bay;
            }
            else if(mode==ScreenMode.Map)
            {
                if(Briefing && (f.Back || f.FocusLost || f.Chart || f.Action))CloseMap();
                else if(f.Back || f.FocusLost){Mode=ScreenMode.Pause;Chart=null;}
                else if(f.Chart || f.Action)Resume();
                else if(f.Tab && (Game.Orbit || Game.Smelting || Game.CanSelectShaft || Game.CanSwitchChoir || Game.CanTune || !Briefing && (Game.Cooling || Game.LoadedRun || Game.CanDivert))){Game.ToggleRoute();RefreshChart();}
                else Chart.Turn(f);
            }
            else if(mode==ScreenMode.ConfirmLoss)
            {
                // Default to safety. Losing focus, pressing Enter or Escape cannot scrap a carrier.
                if(f.Back || f.FocusLost || f.Action)Mode=ScreenMode.Pause;
            }
            else if(mode==ScreenMode.Archive)
            {
                if(f.Action||f.Back||f.Log||f.Help)Mode=ScreenMode.Bay;
            }
            else if(mode==ScreenMode.Help)
            {
                if(f.Action||f.Back||f.Help) { Mode=Behind; Save(); }
            }
            else if((mode==ScreenMode.Flight || mode==ScreenMode.Pause) && f.Chart && HasMap && !f.FocusLost)
            {
                Chart=new FlightChart(Game);
                Mode=ScreenMode.Map;
            }
            else if(f.Help)
            {
                Behind=mode==ScreenMode.Flight ? ScreenMode.Pause : mode;
                Mode=ScreenMode.Help;
            }
            else if(mode==ScreenMode.Bay && f.Network)Network();
            else if(mode==ScreenMode.Bay && f.Log) Mode=ScreenMode.Archive;
            else if(mode==ScreenMode.Bay && f.Workshop)Workshop();
            else if(mode==ScreenMode.Bay)
            {
                if(f.Left || f.Right) Cycle(f.Left ? -1 : 1);
                if(f.Cargo)CycleLoad();
                if(f.Location)ChangeLocation();
                if(f.Prism)Choose(Activity.Prism);
                if(f.Silence)Choose(Activity.Silence);
                if(f.Wind)Choose(Activity.SolarWake);
                if(f.Signal)Choose(Activity.Resonance);
                if(f.Cooling)Choose(Activity.Cooling);
                if(f.Shift)Choose(Activity.Shift);
                if(f.Escort)Choose(Activity.Escort);
                if(f.Haul)Choose(Activity.Haul);
                if(f.Tab) Choose(StoryChosen || Choice==Activity.Silence?Activity.Meltdown:ShiftSelected?Activity.Cooling:(Activity)((int)Choice+1));
                if(f.Chart && (StoryChosen || Choice==Activity.Cooling || Choice==Activity.Resonance || Choice==Activity.Prism || Choice==Activity.Silence))Brief();
                else if(f.Action)
                {
                    if(Choice==Activity.Campaign && !Profile.Unlocked)Choose(Activity.Racing);
                    else Launch();
                }
                if(f.Click && Abs(f.Cursor.X-Width*.5f)<265 && f.Cursor.Y>147 && f.Cursor.Y<Height-168) drag=true;
                if(!f.Held) drag=false;
                if(drag) { Angle-=f.Delta.X*.38f; Pitch+=f.Delta.Y*.34f; }
                Zoom=Min(1.25f,Max(.72f,Zoom+f.Wheel*.06f));
            }
            else if(mode==ScreenMode.Pause)
            {
                if(f.Back||f.Action)Resume();
                else if(f.Tab) Dock();
                else if(f.Reset && Game.Kind!=Activity.Campaign && (!Game.Escorting || Game.Practice))Launch();
            }
            else if(mode==ScreenMode.Report)
            {
                if(f.Back||f.Tab)Dock();
                else if(f.Action)ReportAction();
            }
            else if(f.Back||f.FocusLost) Mode=ScreenMode.Pause;
            else
            {
                if(f.Camera) Cockpit=!Cockpit;
                if(f.Cargo) Game.CycleLoad();
                if(f.Tab) Game.ToggleRoute();
                if(f.Mayday)Game.TuneSOS();
                if(f.Reset && Free) Game.ResetFlight();
                var cmd=f.Controls;
                waitForRelease&=f.Held;
                if(waitForRelease)cmd.Fire=false;
                pending+=new Vector2(f.Delta.X,f.Delta.Y*(Invert?1:-1))*(.0038f*Sensitivity);
                if(cmd.Order!=WingOrder.None)pendingOrder=cmd.Order;
                slotA|=cmd.SlotA;slotB|=cmd.SlotB;salvo|=cmd.Salvo;repair|=cmd.Repair;activate|=cmd.Activate;
                remainder+=f.Dt;
                int ticks=(int)(remainder/Sortie.StepSeconds);
                if(ticks>0)
                {
                    cmd.Look=pending/ticks; pending=Vector2.Zero;
                    for(int i=0;i<ticks;i++)
                    {
                        cmd.Salvo=salvo; salvo=false;cmd.Repair=repair;repair=false;
                        cmd.Order=pendingOrder;pendingOrder=WingOrder.None;
                        cmd.SlotA=slotA;cmd.SlotB=slotB;slotA=slotB=false;
                        cmd.Activate=activate;activate=false;
                        Game.Step(cmd);
                        remainder-=Sortie.StepSeconds;
                    }
                }
                if(ticks>0)
                {
                    Profile.Atlas.Visit(Game.Map.World,Game.P.Pos);
                    if(Game.Free)Landscape=Game.Map.World;
                }
                boostFov+=((Game.P.Boosting?3:0)-boostFov)*(1-Exp(-7*f.Dt));
                if(Game.Ended)
                {
                    Mode=ScreenMode.Report;
                    if(Game.State==Phase.Won && Game.Kind==Activity.Meltdown) Record=Math.Max(Record,Game.Score);
                    Save();
                }
            }
            // Only process actions on the screen that received the click.
            if(f.Click && Mode==mode && !InFlight) Interface.Draw(this,null);
            Camera();
        }
        public void Camera()
        {
            if(Bay)
            {
                Lens=38; Eye=Vector3.Zero; Forward=Z; Right=X; Up=Y;return;
            }
            if(Game==null) return;
            if(Game.BlastScene)
            {
                var focus=Level.Sunstone-Z*48;
                Eye=focus+new Vector3(145,77,-295-Game.BlastAge*37);
                Forward=Unit(focus-Eye);
                Right=Unit(Vector3.Cross(Y,Forward));Up=Vector3.Cross(Forward,Right);Lens=52;return;
            }
            if(Game.ShowingRecord){ArchiveCamera();return;}
            if(Game.FinaleScene)
            {
                var q=Rot(Y,Game.VisionAge*19)*Rot(X,17);
                Eye=Level.Council+q.Apply(Z*46);Forward=Unit(Level.Council-Eye);
                Right=Unit(Vector3.Cross(Y,Forward));Up=Vector3.Cross(Forward,Right);Lens=54;return;
            }
            var p=Game.P;
            Eye=Cockpit ? p.Pos : Game.Map.Camera(p.Pos,p.Up*5.3f-p.Forward*11);
            Forward=Unit(p.Pos+p.Forward*32-Eye);
            Right=Unit(Vector3.Cross(p.Up,Forward));Up=Vector3.Cross(Forward,Right);
            Lens=Fov+boostFov;
        }
        public Vector2 Pixel(Vector3 pos,out float depth)
        {
            Vector3 d=pos-Eye; depth=Vector3.Dot(d,Forward);
            return new Vector2(Width,Height)*.5f+new Vector2(Vector3.Dot(d,Right),-Vector3.Dot(d,Up))*
                (Height*.5f/(Tan(Lens*Deg*.5f)*Max(depth,.1f)));
        }
    }
}

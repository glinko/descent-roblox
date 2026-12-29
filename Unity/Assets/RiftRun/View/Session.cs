using System;
using System.Numerics;
using System.IO;
using static RiftRun.V;
using static System.MathF;

namespace RiftRun
{
    public enum ScreenMode { Bay, Flight, Pause, Report, Help }
    public struct Frame
    {
        public float Dt, Wheel;
        public Vector2 Cursor, Delta;
        public bool Click, Held, Back, Action, Left, Right, Tab, Help, Reset, Camera, FocusLost;
        public Command Controls;
    }
    public sealed class Session
    {
        public ScreenMode Mode=ScreenMode.Bay, Behind;
        public int Index, Record;
        public bool Free, Cockpit, Quiet, Invert, Quit;
        public float Sensitivity=1,Fov=78;
        public Sortie Game;
        public Action<Cue> Play;
        public Hull Hull => Hull.All[Index];
        public bool InFlight => Mode==ScreenMode.Flight;
        public bool Bay => Mode==ScreenMode.Bay || (Mode==ScreenMode.Help && Behind==ScreenMode.Bay);
        public Vector3 Eye,Forward,Up,Right;
        public float Lens;
        float boostFov;
        public float Angle=-151, Pitch=-23, Zoom=1, Clock;
        public Frame Input;
        public float Width=1280,Height=720;
        public float Scale=1;
        double remainder;
        Vector2 pending;
        bool salvo,drag,waitForRelease;
        readonly string settings;
        public Session(string file)
        {
            settings=file;
            if(string.IsNullOrEmpty(file) || !File.Exists(file)) return;
            try
            {
                var t=File.ReadAllLines(file);
                if(t.Length<6) return;
                Index=Math.Clamp(int.Parse(t[0]),0,Hull.All.Length-1);
                Sensitivity=Math.Clamp(int.Parse(t[1]),3,24)*.1f;
                Fov=Math.Clamp(int.Parse(t[2]),60,100);
                Quiet=t[3]=="1"; Invert=t[4]=="1"; Record=Math.Max(0,int.Parse(t[5]));
            }
            catch(Exception e) when(e is IOException || e is FormatException || e is OverflowException || e is UnauthorizedAccessException) { }
        }
        public void Save()
        {
            if(string.IsNullOrEmpty(settings))return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(settings));
                File.WriteAllLines(settings,new[]{Index.ToString(),Round(Sensitivity*10).ToString(),Fov.ToString(),
                    Quiet?"1":"0",Invert?"1":"0",Record.ToString()});
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException) { }
        }
        public void Cycle(int d)
        {
            Index=(Index+d+Hull.All.Length)%Hull.All.Length;Angle=-151; Pitch=-23;Zoom=1;
        }
        public void Launch()
        {
            Save(); Game=new Sortie(Hull,Free); boostFov=0;
            Game.Audio=cue=>{if(!Quiet)Play?.Invoke(cue);};
            Resume(); Camera();
        }
        public void Resume()
        {
            Mode=ScreenMode.Flight; pending=Vector2.Zero; salvo=false; remainder=0; waitForRelease=Input.Held;
        }
        public void Dock() { Mode=ScreenMode.Bay; Game=null; drag=false; Save(); }
        public void Resize(int w,int h)
        {
            Scale=Min(w/1280f,h/720f); Scale=Max(.1f,Scale);
            Width=w/Scale; Height=h/Scale;
        }
        public void Update(Frame f,int w,int h)
        {
            Resize(w,h);
            f.Cursor/=Scale; Input=f;
            f.Dt=Min(.1f,Max(0,f.Dt));
            Clock+=f.Dt;
            var mode=Mode;
            if(mode==ScreenMode.Help)
            {
                if(f.Action||f.Back||f.Help) { Mode=Behind; Save(); }
            }
            else if(f.Help)
            {
                Behind=mode==ScreenMode.Flight ? ScreenMode.Pause : mode;
                Mode=ScreenMode.Help;
            }
            else if(mode==ScreenMode.Bay)
            {
                if(f.Left || f.Right) Cycle(f.Left ? -1 : 1);
                if(f.Tab) Free=!Free;
                if(f.Action) Launch();
                if(f.Click && f.Cursor.X<Width*.65f && f.Cursor.Y>100 && f.Cursor.Y<Height-132) drag=true;
                if(!f.Held) drag=false;
                if(drag) { Angle-=f.Delta.X*.38f; Pitch+=f.Delta.Y*.34f; }
                Zoom=Min(1.25f,Max(.72f,Zoom+f.Wheel*.06f));
            }
            else if(mode==ScreenMode.Pause)
            {
                if(f.Back||f.Action)Resume();
                else if(f.Tab) Dock();
                else if(f.Reset)Launch();
            }
            else if(mode==ScreenMode.Report)
            {
                if(f.Action) Launch();
                if(f.Back||f.Tab) Dock();
            }
            else if(f.Back||f.FocusLost) Mode=ScreenMode.Pause;
            else
            {
                if(f.Camera) Cockpit=!Cockpit;
                if(f.Tab) Game.ToggleRoute();
                if(f.Reset && Free) Game.ResetFlight();
                var cmd=f.Controls;
                waitForRelease&=f.Held;
                if(waitForRelease)cmd.Fire=false;
                pending+=new Vector2(f.Delta.X,f.Delta.Y*(Invert?1:-1))*(.0038f*Sensitivity);
                salvo|=cmd.Salvo;
                remainder+=f.Dt;
                int ticks=(int)(remainder/Sortie.StepSeconds);
                if(ticks>0)
                {
                    cmd.Look=pending/ticks; pending=Vector2.Zero;
                    for(int i=0;i<ticks;i++)
                    {
                        cmd.Salvo=salvo; salvo=false;
                        Game.Step(cmd);
                        remainder-=Sortie.StepSeconds;
                    }
                }
                boostFov+=((Game.P.Boosting?3:0)-boostFov)*(1-Exp(-7*f.Dt));
                if(Game.Ended)
                {
                    Mode=ScreenMode.Report;
                    if(Game.State==Phase.Won) {Record=Math.Max(Record,Game.Score); Save();}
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
                Lens=34; Eye=Vector3.Zero; Forward=Z; Right=X; Up=Y;return;
            }
            if(Game==null) return;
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

using System;
using System.Numerics;
using System.IO;
using Raylib_cs;
using static Raylib_cs.Raylib;
using K=Raylib_cs.KeyboardKey;

namespace RiftRun
{
    internal static class Program
    {
        static readonly string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RiftRun");
        static bool Key(K k)=>IsKeyDown(k);
        static bool Press(K k)=>IsKeyPressed(k);
        static int Axis(K pos,K neg)=>(Key(pos)?1:0)-(Key(neg)?1:0);
        static Frame Input()=>new Frame{
            Dt=GetFrameTime(),Cursor=GetMousePosition(),Delta=GetMouseDelta(),Wheel=GetMouseWheelMove(),
            Back=Press(K.Escape),Action=Press(K.Enter),Tab=Press(K.Tab),Help=Press(K.F1),Camera=Press(K.V),Reset=Press(K.R),
            Click=IsMouseButtonPressed(MouseButton.Left),Held=IsMouseButtonDown(MouseButton.Left),
            Left=Press(K.Left)||Press(K.A),Right=Press(K.Right)||Press(K.D),FocusLost=!IsWindowFocused(),
            Controls=new Command{
                Move=new Vector3(Axis(K.D,K.A),Axis(K.Space,K.LeftControl),Axis(K.W,K.S)),
                Roll=Axis(K.Q,K.E),Brake=Key(K.X),Boost=Key(K.LeftShift),
                Fire=IsMouseButtonDown(MouseButton.Left),Salvo=IsMouseButtonPressed(MouseButton.Right)
            }
        };

        static int Main(string[] args)
        {
            string capture=args.Length==2 && args[0]=="--review"?Path.GetFullPath(args[1]):null;
            try
            {
                Directory.SetCurrentDirectory(AppContext.BaseDirectory);
                bool review=capture!=null;
                if(review)Directory.CreateDirectory(capture);
                SetConfigFlags(review?ConfigFlags.HiddenWindow|ConfigFlags.AlwaysRunWindow:ConfigFlags.ResizableWindow);
                InitWindow(1280,720,"RIFT RUN   /   Сектор 07");
                if(!IsWindowReady()) throw new Exception("OpenGL window not available");
                SetExitKey(K.Null);SetWindowMinSize(800,480);
                if(!review) SetTargetFPS(90);
                var session=new Session(review?null:Path.Combine(Data,"pilot.ini"));
                var view=new Render(session);
                bool suppressDelta=false;
                Sound[] sounds=new Sound[4];
                {
                    InitAudioDevice();
                    if(IsAudioDeviceReady())
                    {
                        string[] ids={"laser-shot","hit-confirm","shield-hit","hull-hit"};
                        for(int i=0;i<ids.Length;i++)
                        {
                            sounds[i]=LoadSound("Content/"+ids[i]+".wav");
                            SetSoundVolume(sounds[i],i==0?.34f:.55f);
                        }
                        if(!review)session.Play=cue=>PlaySound(sounds[(int)cue]);
                    }
                }
                if(review) Review(session,view,capture);
                else
                {
                    while(!WindowShouldClose() && !session.Quit)
                    {
                        bool was=session.InFlight;
                        var input=Input();
                        if(suppressDelta) input.Delta=Vector2.Zero;
                        session.Update(input,GetScreenWidth(),GetScreenHeight());
                        suppressDelta=was!=session.InFlight;
                        if(was!=session.InFlight){ if(session.InFlight)DisableCursor();else EnableCursor(); }
                        view.Draw();
                    }
                    session.Save();
                    EnableCursor();
                }
                if(IsAudioDeviceReady()) {foreach(var sound in sounds) UnloadSound(sound);CloseAudioDevice();}
                CloseWindow();
                return 0;
            }
            catch(Exception ex)
            {
                string dir=capture??Data;
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir,"error.log"),ex.ToString());
                Console.Error.WriteLine(ex);return 1;
            }
        }

        static void Review(Session s,Render view,string dir)
        {
            void Shot(string name)
            {
                s.Resize(GetScreenWidth(),GetScreenHeight());s.Camera();
                view.Draw();view.Draw();
                var frame=LoadImageFromScreen();
                if(!ExportImage(frame,Path.Combine(dir,name+".png"))) throw new IOException(name);
                UnloadImage(frame);
            }
            Shot("hangar");
            for(int i=1;i<6;i++){s.Cycle(1);Shot("ship"+i);}
            s.Cycle(1);s.Launch();Shot("dock");
            s.Cockpit=true;Shot("first-person");s.Cockpit=false;
            var g=s.Game;
            for(int i=0;i<192;i++)g.Step(new Command{Move=V.Z});
            Shot("flight");
            g.P.Pos=Level.RelayA-V.Z*23;g.P.Velocity=Vector3.Zero;
            g.Step(new Command{Fire=true}); Shot("relay");
            g.P.Pos=Level.RelayB-V.Z*26;
            for(int i=0;i<22;i++)g.Step(default);
            Shot("cave");
            g.P.Pos=Level.Core-V.Z*42;
            g.Step(default); Shot("core");
            var clock=System.Diagnostics.Stopwatch.StartNew();
            for(int i=0;i<120;i++)
            {
                g.Step(new Command{Fire=i%28<15});
                g.Step(default);s.Camera();view.Draw();
            }
            clock.Stop();
            File.WriteAllText(Path.Combine(dir,"render.txt"),$"120 test frames at the reactor, 1280x720, {clock.Elapsed.TotalSeconds:F3}s. Hidden window, no frame limit.");
            s.Mode=ScreenMode.Pause;Shot("pause");
            s.Launch(); g=s.Game;
            foreach(var target in new[]{Level.RelayA,Level.RelayB,Level.Core})
            {
                g.P.Pos=target-V.Z*16;
                for(int i=0;i<(target==Level.Core?150:60);i++) g.Step(new Command{Fire=true});
            }
            if(g.State!=Phase.Escape) throw new Exception("Escape test did not start");
            g.P.Pos=Level.Core-V.Z*30; g.ToggleRoute(); g.Step(default); Shot("escape");
            g.P.Pos=Sortie.Recorder;g.Step(default);
            g.P.Pos=Level.Exit;g.Step(default);
            if(g.State!=Phase.Won || !g.Carrying) throw new Exception("Result missing");
            s.Mode=ScreenMode.Report;Shot("report");
            s.Mode=ScreenMode.Help; s.Behind=ScreenMode.Report;Shot("controls");
            s.Dock(); SetWindowSize(960,720);Shot("compact");
            SetWindowSize(1680,720);Shot("wide");
            File.WriteAllText(Path.Combine(dir,"complete.txt"),"All six ships, hangar, flight, chamber, relay, core and overlays rendered.");
        }
    }
}

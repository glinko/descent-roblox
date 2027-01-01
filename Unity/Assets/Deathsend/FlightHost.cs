using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using N = System.Numerics;
using K = UnityEngine.KeyCode;

namespace Deathsend
{
    // Built-in pipeline, Windows target. All simulation and UI state live in Core/View.
    public sealed partial class FlightHost : MonoBehaviour,IStage,IOverlay
    {
        sealed class Part { public Mesh Data; public Material Surface; }
        readonly Dictionary<string,List<Part>> models=new Dictionary<string,List<Part>>();
        readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
        readonly List<string> airframes=new List<string>(2);
        readonly AudioClip[] sounds=new AudioClip[(int)Cue.Answer+1];
        Session session;
        AudioSource source;
        Camera lens;
        MaterialPropertyBlock props;
        GUIStyle label;
        Shader shader,fleetShader;
        string root;
        Vector3 lastMouse;
        bool ignoreMouse;
        System.Threading.Mutex pilotLock;
        bool ownsProfile;
        Level drawn;
        bool gateOpen;
        int geometryRevision;
        static Vector3 U(N.Vector3 v)=>new Vector3(v.X,v.Y,v.Z);
        static Color C(uint rgb,float opacity=1)=>new Color((rgb>>16&255)/255f,(rgb>>8&255)/255f,(rgb&255)/255f,opacity);
        static bool Press(K k)=>Input.GetKeyDown(k);
        static int Axis(K positive,K negative)=>(Input.GetKey(positive)?1:0)-(Input.GetKey(negative)?1:0);

        void Awake()
        {
            var args=Environment.GetCommandLineArgs();
            duelProbe=Array.IndexOf(args,"-dsDuel")>=0;
            pairHost=Array.IndexOf(args,"-dsRaceHost")>=0;
            pairProbe=pairHost || Array.IndexOf(args,"-dsRaceGuest")>=0;
            review=pairProbe || Array.IndexOf(args,"-dsVerify")>=0;
            try { StartFlight(); }
            catch(Exception ex)
            {
                enabled=false;
                Debug.LogException(ex);
                if(review)EndVerification(2);
            }
        }
        void StartFlight()
        {
            root=Path.Combine(Application.streamingAssetsPath,"Deathsend");
            if(!File.Exists(Path.Combine(root,"Striker.rfm")))
                throw new FileNotFoundException("From repository root run python tools/StageFlight.py before opening Unity.");
            if(review && !Application.isEditor)
                Debug.Log("DEATHSEND ASSETS "+FlightFiles.Verify(root,Resources.Load<TextAsset>("DeathsendFiles").text));
            if(!review)
            {
                pilotLock=new System.Threading.Mutex(false,@"Local\Sector07.DEATHSEND.Pilot");
                try{ownsProfile=pilotLock.WaitOne(0);}
                catch(System.Threading.AbandonedMutexException){ownsProfile=true;}
            }
            session=review?new Session(null,416013):new Session(ownsProfile?Path.Combine(Application.persistentDataPath,"pilot.ini"):null);
            session.Guest=!review && !ownsProfile;
            if(!review && ownsProfile)session.OpenChronicle();
            shader=Resources.Load<Shader>("FlightSurface");
            if(shader==null || !shader.isSupported)throw new InvalidOperationException("Missing or unsupported FlightSurface shader");
            fleetShader=Resources.Load<Shader>("FleetSurface");
            if(fleetShader==null || !fleetShader.isSupported)throw new InvalidOperationException("Missing or unsupported FleetSurface shader");
            lens=gameObject.AddComponent<Camera>();
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=C(0x081320);
            lens.nearClipPlane=.08f; lens.farClipPlane=620;
            gameObject.AddComponent<AudioListener>();
            source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            // Leave headroom for laser, impact, shield and explosion on the same frame.
            source.volume=.45f;
            InitSpaces();
            string[] ids={"laser-shot","hit-confirm","shield-hit","hull-hit"};
            for(int i=0;i<ids.Length;i++) sounds[i]=LoadCue(ids[i]);
            sounds[(int)Cue.Radio]=RadioClick();
            sounds[(int)Cue.System]=SystemClick();
            for(int i=0;i<4;i++)sounds[(int)Cue.Fork+i]=EchoPing(i);
            Array.Fill(lastCueFrame,-1);
            session.Play=PlayEffect;
            props=new MaterialPropertyBlock();
            foreach(var g in Stage.BayGeometry())Add("bay",g);
            Add("tines",Stage.Glyph(0));Add("corona",Stage.Glyph(1));Add("helix",Stage.Glyph(2));
            for(int n=0;n<3;n++)
            {
                Add(Stage.Limb(n),Stage.Mandible(n,false));Add(Stage.Vein(n),Stage.Mandible(n,true));
            }
            Add("cornea",Stage.Cornea());Add("offset-gem",Stage.Gem(false));Add("offset-wire",Stage.Gem(true));
            var shell=Stage.Orb();shell.Glow=false;Add("iris-shell",shell);
            Add("sepal",Stage.Sepal(false));Add("sepal-lit",Stage.Sepal(true));
            Add("shale",Stage.Shale());
            Add("impeller",Stage.Impeller());
            Add("welder",Stage.Welder());
            Add("mist",Stage.Mist());
            Add("fin",Stage.Fin());
            for(int i=0;i<Session.Sites.Length;i++)Add("planet"+i,Stage.Planet(i));
            var backdrop=new Geometry{Texture="nebula"};
            backdrop.Panel(N.Vector3.Zero,V.X*170,-V.Y*45,0xffffff);Add("nebula",backdrop);
            var thin=new Geometry{Glow=true};thin.Ring(N.Vector3.Zero,V.Z,1,.012f,0xffffff,64);
            Add("hairline",thin);Add("sky",Stage.Sky());
            for(int i=1;i<=3;i++)
            {
                Add(Stage.RelicKey(i,false),Stage.Relic(i,false));
                Add(Stage.RelicKey(i,true),Stage.Relic(i,true));
            }
            Add("wake",Geometry.Aurora(true));Add("polar",Geometry.Aurora(false));
            Add("sun-hub",Geometry.Helios(false));Add("sun-wire",Geometry.Helios(true));
            Add("sun-gun",Geometry.BatteryMount());
            Add("stars",Geometry.StarShell());Add("dish",Geometry.OrbitalArray());
            Add("giant6",Stage.Planet(0));Add("bands",Geometry.OrbitalBands());
            Add("ark",Geometry.Ark(false));Add("ark-lit",Geometry.Ark(true));
            Add("die",Geometry.CrownWheel(false));Add("die-lit",Geometry.CrownWheel(true));
            Add("forge-ram",Geometry.Ram());
            Add("service-fan",Geometry.Impeller(false));Add("impeller-lit",Geometry.Impeller(true));
            Add("orb",Stage.Orb());Add("ring",Stage.Loop());
            foreach(var fit in Stage.Fittings())Add(fit.Key,fit.Value,fit.Key=="visor"?3:fit.Value.Glow?4:2);
            var plume=new Geometry();
            plume.Rod(N.Vector3.Zero,-V.Z,1,0xffffff,10,.005f);
            Add("plume",plume,4);
            foreach(GuardRole role in System.Enum.GetValues(typeof(GuardRole)))Add(Stage.Chassis(role),Stage.Drone(role));
            lastMouse=Input.mousePosition;
            Application.targetFrameRate=90;
            if(review)BeginVerification();
        }

        readonly int[] lastCueFrame=new int[(int)Cue.Answer+1];
        void PlayEffect(Cue cue)
        {
            // Concurrent impacts can hit a single target within one rendered frame.
            int index=(int)cue;
            if(lastCueFrame[index]==Time.frameCount)return;
            lastCueFrame[index]=Time.frameCount;
            source.PlayOneShot(sounds[index],cue==Cue.Laser?.34f:.55f);
        }

        // Brief double squelch for an intercepted transmission, shared by all guards.
        static AudioClip RadioClick()
        {
            const int rate=22050;
            var data=new float[rate/3];
            var noise=new System.Random(271);
            float hiss=0;
            for(int i=0;i<data.Length;i++)
            {
                float time=(float)i/rate;
                float local=time<.135f?time:time-.135f;
                float envelope=Mathf.Clamp01(local*180)*Mathf.Clamp01((.095f-local)*35);
                hiss=.58f*hiss+.42f*((float)noise.NextDouble()*2-1);
                float ping=Mathf.Sin(2*Mathf.PI*(1140*local-2300*local*local));
                data[i]=envelope*(.28f*ping+.32f*hiss);
            }
            var clip=AudioClip.Create("guard-radio",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        static AudioClip SystemClick()
        {
            const int rate=22050;
            var data=new float[rate/4];
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate;
                data[i]=Mathf.Min(1,t*250)*Mathf.Exp(-19*t)*.42f*Mathf.Sin(2*Mathf.PI*(421*t+1300*t*t));
            }
            var clip=AudioClip.Create("ship-system",data.Length,1,rate,false);
            clip.SetData(data,0);return clip;
        }

        // Non-musical transducer pulses. The delayed reflections distinguish
        // the three survey heads. The contact replies with a descending rasp.
        static AudioClip EchoPing(int band)
        {
            const int rate=22050;
            bool alien=band==3;
            var samples=new float[alien?15500:10000];
            float start=alien?790:band==0?1190:band==1?690:450;
            for(int tap=0;tap<4;tap++)
            {
                float delay=tap*(alien?.067f:.039f+band*.016f);
                float gain=(alien?.41f:.55f)*Mathf.Pow(.47f,tap);
                for(int k=(int)(delay*rate);k<samples.Length;k++)
                {
                    float t=(float)k/rate-delay;
                    if(t<0)continue;
                    float env=Mathf.Min(1,t*230)*Mathf.Exp(-(alien?7:14)*t);
                    float phase=6.2831853f*start*t*(1-(alien?.83f:.29f)*t);
                    samples[k]+=gain*env*(.7f*Mathf.Sin(phase)+.3f*Mathf.Sin(phase*1.712f+(alien?3.1f:0)*Mathf.Sin(t*90)));
                }
            }
            var clip=AudioClip.Create("bore-return-"+band,samples.Length,1,rate,false);
            clip.SetData(samples,0);return clip;
        }

        AudioClip LoadCue(string id)
        {
            // The repository contains four fixed PCM WAV exports, 16-bit mono.
            byte[] b=File.ReadAllBytes(Path.Combine(root,id+".wav"));
            if(b.Length<44 || BitConverter.ToInt32(b,24)!=22050 || BitConverter.ToInt16(b,34)!=16 ||
                BitConverter.ToInt16(b,22)!=1 || BitConverter.ToInt32(b,40)!=b.Length-44)
                throw new InvalidDataException(id);
            var data=new float[(b.Length-44)/2];
            for(int i=0;i<data.Length;i++)data[i]=BitConverter.ToInt16(b,44+i*2)/32768f;
            var clip=AudioClip.Create(id,data.Length,1,22050,false);
            clip.SetData(data,0);
            return clip;
        }
        Texture2D Surface(string key,bool linear=false)
        {
            if(textures.TryGetValue(key,out var cached))return cached;
            string path=Path.Combine(root,key);
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,true,linear){name=key,filterMode=FilterMode.Trilinear};
            if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(path+(File.Exists(path+".png")?".png":".jpg")),true))
                throw new InvalidDataException(path);
            if(!key.StartsWith("Reactor_",StringComparison.Ordinal) &&
                (key.EndsWith("_base",StringComparison.Ordinal) || key.EndsWith("_orm",StringComparison.Ordinal) || key.EndsWith("_normal",StringComparison.Ordinal)))
            {
                tex.anisoLevel=4;
                tex.mipMapBias=key.EndsWith("_base")?-.67f:-.25f;
            }
            textures.Add(key,tex);return tex;
        }
        void Add(string key,Geometry g,int skin=0,int hull=0)
        {
            var mesh=new Mesh{name=key};
            mesh.SetVertices(g.Vertices.ConvertAll(U));
            mesh.SetNormals(g.Normals.ConvertAll(U));
            mesh.SetUVs(0,g.UV.ConvertAll(v=>new Vector2(v.X,1-v.Y)));
            mesh.SetColors(g.Tint.ConvertAll(c=>C(c)));
            mesh.SetTriangles(g.Indices.ConvertAll(i=>(int)i),0,true);
            if(skin==1)mesh.RecalculateTangents();
            if(key=="Venom_Crest" || key=="caudal" || key=="venom-veins")
            {
                var bounds=mesh.bounds;
                bounds.Expand(new Vector3(0,2,1));
                mesh.bounds=bounds;
            }
            if(g.Texture=="wind")mesh.bounds=new Bounds(mesh.bounds.center,mesh.bounds.size+new Vector3(96,96,0));
            mesh.UploadMeshData(true);
            var mat=new Material(skin>0?fleetShader:shader){name=key};
            if(skin>0)
            {
                mat.SetFloat("_Skin",skin);
                mat.SetFloat("_Hull",hull);
                if(skin==1)
                {
                    mat.SetTexture("_MainTex",Surface(g.Texture+"_base"));
                    mat.SetTexture("_Orm",Surface(g.Texture+"_orm",true));
                    mat.SetTexture("_Detail",Surface(g.Texture+"_normal",true));
                }
            }
            else if(g.Texture=="wind")
            {
                var wake=Resources.Load<Shader>("SolarWind");
                if(wake==null || !wake.isSupported)throw new InvalidOperationException("SolarWind unavailable");
                mat.shader=wake;
                mat.SetFloat("_Curve",key=="wake"?1:0);
            }
            else if(key=="mist")
            {
                var vapor=Resources.Load<Shader>("CoolantMist");
                if(vapor==null || !vapor.isSupported)throw new InvalidOperationException("CoolantMist unavailable");
                mat.shader=vapor;
            }
            else if(g.Texture=="world" || g.Texture=="sky" || g.Texture=="nebula")
            {
                var orbits=Resources.Load<Shader>("Atlas");
                if(orbits==null || !orbits.isSupported)throw new InvalidOperationException("Missing atlas material");
                mat.shader=orbits;
                mat.SetFloat("_Body",g.Texture=="nebula"?-2:g.Texture=="sky"?-1:key[key.Length-1]-'0');
            }
            else if(g.Glow)mat.SetFloat("_Mode",3);
            else if(g.Texture=="sonar" || g.Texture=="partition")
            {
                var shader=Resources.Load<Shader>(g.Texture=="sonar"?"Sonar":"Partition");
                if(shader==null || !shader.isSupported)throw new InvalidOperationException(g.Texture+" shader unavailable");
                mat.shader=shader;
            }
            else if(g.Texture=="vitreous" || g.Texture=="cornea")
            {
                var glass=Resources.Load<Shader>(g.Texture=="cornea"?"Cornea":"Vitreous");
                if(glass==null || !glass.isSupported)throw new InvalidOperationException(g.Texture+" shader unavailable");
                mat.shader=glass;
            }
            else if(g.Texture=="flow")
            {
                mat.SetFloat("_Mode",6);
                mat.SetTexture("_MainTex",Mineral());
            }
            else if(g.Texture=="basalt")
            {
                mat.SetFloat("_Mode",5);
                mat.SetTexture("_MainTex",Mineral());
            }
            else if(g.Texture.StartsWith("steel"))
            {
                mat.SetFloat("_Mode",1);
                mat.SetTexture("_Detail",Mineral());
                mat.SetTexture("_MainTex",Surface(g.Texture));
            }
            else if(g.Texture.Length>0)
            {
                mat.SetFloat("_Mode",2);
                mat.SetTexture("_MainTex",Surface(g.Texture+"_base"));
                mat.SetTexture("_Orm",Surface(g.Texture+"_orm",true));
                mat.SetTexture("_Detail",Surface(g.Texture+"_normal",true));
            }
            if(!models.ContainsKey(key))models.Add(key,new List<Part>());
            models[key].Add(new Part{Data=mesh,Surface=mat});
        }
        void ReleaseModel(string key)
        {
            if(!models.TryGetValue(key,out var parts))return;
            foreach(var part in parts){ Destroy(part.Data);Destroy(part.Surface); }
            models.Remove(key);
        }
        void TrimFleet(int keep)
        {
            while(airframes.Count>keep)
            {
                string drop=airframes[0];
                airframes.RemoveAt(0);
                ReleaseModel(drop);
                foreach(var id in new List<string>(textures.Keys))
                    if(id.StartsWith(drop+"_",StringComparison.Ordinal))
                    {
                        Destroy(textures[id]);
                        textures.Remove(id);
                    }
            }
        }
        void LoadAsset(string key)
        {
            // Avoid evicting other pilots' models during the same render pass.
            if(key!="Reactor")
            {
                if(session.Fleet==null)TrimFleet(1);
                airframes.Add(key);
            }
            int index=Array.FindIndex(Hull.All,h=>h.Key==key);
            foreach(var g in Geometry.Read(root,key))
            {
                if(index<0)Add(key,g);
                else
                {
                    g.RefineNormals(key=="Striker" || key=="Obsidian_Warden");
                    Add(key,g,1,index+1);
                }
            }
        }
        static Vector4 Pack(N.Vector4 row)=>new Vector4(row.X,row.Y,row.Z,row.W);
        public void Mesh(string key,N.Vector3 pos,N.Quaternion rotation,N.Vector3 scale,uint tint,TailPose tail=default)
        {
            if(!models.TryGetValue(key,out var parts))
            {
                LoadAsset(key);
                parts=models[key];
            }
            else if(airframes.Count==2 && airframes[0]==key)airframes.Reverse();
            var matrix=Matrix4x4.TRS(U(pos),new Quaternion(rotation.X,rotation.Y,rotation.Z,rotation.W),U(scale));
            props.Clear();
            props.SetColor("_Tint",C(tint));
            if(session.Game?.Orbit==true)props.SetVector("_Sector",new Vector4(0,0,0,3));
            if(session.Game?.Maker==true)
                props.SetVector("_Sector",new Vector4(0,0,0,2));
            if(key=="mist" || key=="cornea" || key=="wake" || key=="polar")props.SetFloat("_Clock",session.Game.Time);
            if(key=="station" && drawn?.World==Region.Silence)
            {
                var g=session.Game;
                var b=g.Buoy;var p=g.P.Pos;
                props.SetVector("_Sound",new Vector4(b.X,b.Y,b.Z,g.PingAge));
                props.SetVector("_Pilot",new Vector4(p.X,p.Y,p.Z,g.Time));
                props.SetVector("_Pulse",new Vector4(Sortie.WaveSpeed,Sortie.WaveLimit,g.Coupled,g.BreakAge));
            }
            if(key=="station" && drawn?.World==Region.Iris)
            {
                var g=session.Game;
                props.SetVector("_Iris",new Vector4(session.DimIris?0:g.Time,session.DimIris?.27f:1,
                    g.InCombat?1:0,g.HeartSilent?1:0));
            }
            if(key=="station" && drawn?.World==Region.Seam)
            {
                var flight=session.Game;
                props.SetVector("_Sector",new Vector4(-1,flight.Time,flight.PingPulse,flight.FoundSignal?1:0));
            }
            if(key=="station" && drawn?.World==Region.Sector)
            {
                var state=session.Game;
                float heat=state.Cooling?state.Temperature:state.State==Phase.Escape?.95f:0;
                props.SetVector("_Sector",new Vector4(1,state.Time,heat,drawn.MainOnline?1:0));
            }
            if(tail.A!=N.Vector4.Zero)
            {
                props.SetVector("_Joint0",Pack(tail.A));props.SetVector("_Joint1",Pack(tail.B));
                props.SetVector("_Joint2",Pack(tail.C));props.SetVector("_Joint3",Pack(tail.D));
            }
            foreach(var item in parts)
                Graphics.DrawMesh(item.Data,matrix,item.Surface,0,lens,0,props,ShadowCastingMode.Off,false,null,LightProbeUsage.Off,null);
            if(pairProbe)TrackPairDraw(key);
        }
        void Update()
        {
            var s=session;
            bool was=s.InFlight;
            bool wing=was && s.Game.Partner;
            var mouse=Input.mousePosition;
            var delta=mouse-lastMouse; lastMouse=mouse;
            var f=new Frame{
                Dt=Time.unscaledDeltaTime,Cursor=new N.Vector2(mouse.x,Screen.height-mouse.y),
                Delta=was ? new N.Vector2(Input.GetAxisRaw("Mouse X")*14,-Input.GetAxisRaw("Mouse Y")*14) : new N.Vector2(delta.x,-delta.y),
                Atlas=Press(K.F2),Rig=Press(K.F3),Stories=Press(K.F4),Notes=Press(K.F5),Mayday=Press(K.F6),Wind=Press(K.F7),Chronicle=Press(K.F8),Next=Press(K.S)||Press(K.DownArrow),Previous=Press(K.W)||Press(K.UpArrow),
                Wing=Press(K.B),Body=Press(K.V),Silence=Press(K.Z),Prism=Press(K.K),Dim=Press(K.Y),Signal=Press(K.P),Cooling=Press(K.O),Shift=Press(K.H),Escort=Press(K.B),Haul=Press(K.T),Inspect=Press(K.I),Wheel=Input.mouseScrollDelta.y,Click=Input.GetMouseButtonDown(0),Held=Input.GetMouseButton(0),
                Action=Press(K.Return),Back=Press(K.Escape),Left=Press(K.LeftArrow)||Press(K.A),Right=Press(K.RightArrow)||Press(K.D),
                Network=Press(K.N),Text=s.Mode==ScreenMode.Network?Input.inputString:null,Erase=Press(K.Backspace),
                Tab=Press(K.Tab),Help=Press(K.F1),Log=Press(K.J),Location=Press(K.L),Workshop=Press(K.U),Chart=Press(K.M),Cargo=Press(K.C),Reset=Press(K.R),Camera=Press(K.V),FocusLost=!Application.isFocused,
                Controls=new Command{Move=new N.Vector3(Axis(K.D,K.A),Axis(K.Space,K.LeftControl),Axis(K.W,K.S)),
                    Roll=Axis(K.Q,K.E),Fire=Input.GetMouseButton(0),Salvo=Input.GetMouseButtonDown(1),
                    Order=Press(K.Alpha1)||Press(K.Keypad1)?WingOrder.Follow:
                        Press(K.Alpha2)||Press(K.Keypad2)?WingOrder.Wait:
                        wing && (Press(K.Alpha3)||Press(K.Keypad3))?WingOrder.Attack:
                        wing && (Press(K.Alpha4)||Press(K.Keypad4))?WingOrder.Scout:
                        wing && (Press(K.Alpha5)||Press(K.Keypad5))?WingOrder.Protect:
                        wing && (Press(K.Alpha6)||Press(K.Keypad6))?WingOrder.Operate:WingOrder.None,
                    SlotA=Press(K.Alpha7)||Press(K.Keypad7)||!wing && (Press(K.Alpha3)||Press(K.Keypad3)),
                    SlotB=Press(K.Alpha8)||Press(K.Keypad8)||!wing && (Press(K.Alpha4)||Press(K.Keypad4)),
                    Fix=Input.GetKey(K.U),Scan=Input.GetKey(K.L),Activate=Press(K.G),Repair=Press(K.F),Brake=Input.GetKey(K.X),Boost=Input.GetKey(K.LeftShift)}
            };
            if(ignoreMouse) f.Delta=N.Vector2.Zero;
            if(review)
            {
                try{ VerifyStep(); }
                catch(Exception ex){ Debug.LogException(ex);EndVerification(2);return; }
            }
            else s.Update(f,Screen.width,Screen.height);
            if(!review)Application.runInBackground=s.Online;
            ignoreMouse=was!=s.InFlight;
            if(ignoreMouse && !review) SetLock(s.InFlight);
            if(s.Quit) { Application.Quit();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#endif
                return;
            }
            lens.transform.SetPositionAndRotation(U(s.Eye),Quaternion.LookRotation(U(s.Forward),U(s.Up)));
            lens.farClipPlane=s.Game?.Orbit==true?2600:620;
            lens.fieldOfView=s.Lens;Interior(s);
            if(s.Fleet==null && airframes.Count>2)TrimFleet(2);
            if(s.Fleet?.State==RoomState.Loading)
                for(int i=0;i<8;i++)if(s.Fleet.Listed(i))
                {
                    string id=Hull.All[s.Fleet.Hulls[i]].Key;
                    if(id!="Striker" && !models.ContainsKey(id))LoadAsset(id);
                }
            if(s.Bay && drawn!=null)
            {
                ReleaseModel("station");
                drawn=null;
            }
            else if(!s.Bay && s.Game!=null && (drawn!=s.Game.Map || gateOpen!=s.Game.Map.Open || geometryRevision!=s.Game.Map.Revision))
            {
                ReleaseModel("station");
                drawn=s.Game.Map;gateOpen=drawn.Open;geometryRevision=drawn.Revision;
                if(drawn.World==Region.Sector && !models.ContainsKey("Reactor"))LoadAsset("Reactor");
                foreach(var g in Geometry.Build(drawn)) Add("station",g);
            }
            Stage.Draw(s,this);
        }
        static void SetLock(bool flight)
        {
            Cursor.lockState=flight?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!flight;
        }
        void OnApplicationFocus(bool focus)
        {
            if(review || session==null || !session.InFlight)return;
            if(session.Online){SetLock(focus);ignoreMouse=true;return;}
            if(focus)return;
            session.Game?.Suspend();session.Save();
            session.Mode=ScreenMode.Pause; SetLock(false);
        }
        void OnDestroy()
        {
            SetLock(false);
            arenaRun?.Dispose();
            session?.Room?.Dispose();
            session?.Fleet?.Dispose();
            session?.Game?.Suspend();
            session?.Save();
            if(ownsProfile)pilotLock.ReleaseMutex();
            pilotLock?.Dispose();
            foreach(var group in models.Values) foreach(var part in group){ Destroy(part.Data);Destroy(part.Surface); }
            foreach(var texture in textures.Values) Destroy(texture);
            ReleaseSpaces();
            foreach(var clip in sounds) if(clip) Destroy(clip);
            if(label!=null && label.font)Destroy(label.font);
        }
        void OnGUI()
        {
            if(session==null || Event.current.type!=EventType.Repaint) return;
            if(label==null)label=new GUIStyle(GUI.skin.label){font=Font.CreateDynamicFontFromOSFont("Segoe UI",28),padding=new RectOffset(),alignment=TextAnchor.MiddleLeft};
            var saved=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(session.Scale,session.Scale,1));
            Interface.Draw(session,this);GUI.matrix=saved;
        }
        public void Text(string text,float x,float y,float size,uint color,float anchor,bool heavy)
        {
            label.fontStyle=heavy?FontStyle.Bold:FontStyle.Normal;
            label.fontSize=Mathf.RoundToInt(size);
            label.normal.textColor=C(color);
            var content=new GUIContent(text);
            float width=label.CalcSize(content).x+4;
            GUI.Label(new Rect(x-width*anchor,y-size*.25f,width,size*1.5f),content,label);
        }
        public void Rect(float x,float y,float w,float h,uint color,float alpha)
        {
            GUI.color=C(color,alpha); GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture); GUI.color=Color.white;
        }
        public void Line(float x,float y,float ex,float ey,float width,uint color)
        {
            var matrix=GUI.matrix;
            var dir=new Vector2(ex-x,ey-y);
            GUIUtility.RotateAroundPivot(Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg,new Vector2(x,y));
            Rect(x,y-width*.5f,dir.magnitude,width,color,1);
            GUI.matrix=matrix;
        }
    }
}

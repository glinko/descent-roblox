using System;
using UnityEngine;
using N=System.Numerics;

namespace Deathsend
{
    public sealed partial class FlightHost
    {
        // Interior beds plus three independent positional voices. No per-frame clip creation.
        const int InteriorCount=(int)Region.Reunion+1;
        readonly AudioClip[] spaces=new AudioClip[InteriorCount+3];
        readonly AudioSource[] beds=new AudioSource[2], emitters=new AudioSource[3];
        readonly AudioLowPassFilter[] lowpass=new AudioLowPassFilter[3];
        int currentBed,regionsHeard,positionsHeard;
        Target lastEngine;
        float previousDistance;
        Level soundWorld;
        static AudioClip RenderAir(int theme)
        {
            const int rate=22050,len=rate*5,fold=rate/4;
            var random=new System.Random(112+theme*59);
            var samples=new float[len+fold];
            float slow=0,wind=0,rust=0;
            const float tau=2*MathF.PI;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;
                float noise=(float)random.NextDouble()*2-1;
                slow+=(noise-slow)*.007f;
                wind+=(noise-wind)*.065f;
                rust+=(noise-rust)*.32f;
                float Sin(float hz)=>MathF.Sin(tau*hz*t);
                float pulse=.5f+.5f*Sin(.4f);
                float rattle=MathF.Pow(.5f+.5f*Sin(1.6f),15);
                float rotor=Sin(64)+.57f*Sin(127.8f)+.18f*Sin(244);
                float grit=wind*3+slow*5;
                float ice=MathF.Sin(tau*206*t+4*Sin(.6f))*.37f+Sin(206.6f)*.23f;
                float a=theme switch
                {
                    0=>.53f*rotor+grit*.65f+wind*rattle,
                    1=>Sin(49)*.54f+(.54f+Sin(.2f)*.22f)*grit+Sin(98.4f)*.24f,
                    2=>grit*(.74f+pulse*.56f)+rust*rattle*.27f,
                    3=>wind*3+Sin(97)*.34f+Sin(194.4f)*.2f,
                    4=>grit+rust*.28f+Sin(61)*.55f,
                    5=>grit+slow*6+(.7f*Sin(44)+rust)*rattle,
                    6=>ice*.58f+grit*(.3f+.65f*pulse)+Sin(51)*.43f,
                    7=>ice+Sin(103)*.4f+wind*(.5f+pulse),
                    8=>slow*2.1f+.12f*ice*pulse,
                    9=>grit*.44f+Sin(42)*.53f+rotor*(.32f+.34f*pulse)+rust*rattle*.5f,
                    10=>wind*.18f+ice*(.4f+.23f*pulse)+Sin(87)*.33f+Sin(87.4f)*.26f,
                    11=>slow*6.3f+rust*.21f+Sin(36)*.71f+Sin(72)*.18f+grit*.27f+rattle*.18f,
                    12=>rotor*.74f+grit*.4f+Sin(34)*.55f+Sin(68)*rattle*.26f,
                    13=>ice*(.52f+.34f*pulse)+wind*.26f+Sin(121)*.44f+Sin(122)*.26f,
                    14=>ice*.41f+wind*.18f+Sin(51)*.45f+Sin(52)*.36f+Sin(153)*.33f*pulse,
                    15=>wind*.18f+Sin(47)*.22f+slow*1.8f+Sin(93.4f)*.16f,
                    16=>ice*.31f+wind*.17f+Sin(58)*.44f+Sin(116)*.4f+Sin(174.2f)*.18f*pulse,
                    InteriorCount=>rotor*.65f+(rust+wind)*rattle*1.7f+Sin(373.2f)*.12f,
                    InteriorCount+1=>grit*.95f+MathF.Sin(tau*128*t+3*Sin(6.6f))*.55f+Sin(256.4f)*.12f,
                    _=>ice*.8f+rust*rattle+MathF.Sin(tau*411*t+Sin(2.6f))*pulse*.23f
                };
                samples[i]=Mathf.Clamp(a*.32f,-.89f,.89f);
            }
            for(int i=0;i<fold;i++)samples[i]=Mathf.Lerp(samples[len+i],samples[i],i/(float)fold);
            Array.Resize(ref samples,len);
            var clip=AudioClip.Create("interior-"+theme,len,1,rate,false);
            if(!clip.SetData(samples,0))throw new InvalidOperationException("Audio data "+theme);
            return clip;
        }
        void InitSpaces()
        {
            for(int i=0;i<spaces.Length;i++)spaces[i]=RenderAir(i);
            AudioSource Voice(GameObject parent)
            {
                var speaker=parent.AddComponent<AudioSource>();
                speaker.playOnAwake=false;speaker.loop=true;speaker.volume=0;speaker.dopplerLevel=0;
                return speaker;
            }
            for(int i=0;i<2;i++)beds[i]=Voice(gameObject);
            for(int i=0;i<3;i++)
            {
                var child=new GameObject("Spatial emitter "+i);
                child.transform.SetParent(transform,false);
                var speaker=emitters[i]=Voice(child);
                speaker.spatialBlend=1;speaker.spread=12;speaker.rolloffMode=AudioRolloffMode.Linear;
                speaker.minDistance=6;speaker.maxDistance=i==1?107:93;
                speaker.clip=spaces[InteriorCount+i];lowpass[i]=child.AddComponent<AudioLowPassFilter>();
            }
        }
        void Interior(Session s)
        {
            bool live=s.InFlight && !s.Quiet && s.Game!=null;
            var g=s.Game;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(!live)
            {
                if(soundWorld==null)return;
                for(int i=0;i<beds.Length;i++)beds[i].Stop();
                for(int i=0;i<emitters.Length;i++){emitters[i].Stop();emitters[i].volume=0;}
                soundWorld=null;lastEngine=null;
                return;
            }
            var level=g.Map;var world=level.World;
            var p=g.P.Pos;
            if(soundWorld!=level)
            {
                soundWorld=level;currentBed=1-currentBed;lastEngine=null;
                var bed=beds[currentBed];bed.Stop();bed.volume=0;bed.clip=spaces[(int)world];bed.Play();
                regionsHeard|=1<<(int)world;
            }
            for(int i=0;i<2;i++)
            {
                var bed=beds[i];
                bed.volume=Mathf.MoveTowards(bed.volume,i==currentBed?.136f:0,dt*.22f);
                if(i!=currentBed && bed.volume==0 && bed.isPlaying)bed.Stop();
            }
            void Place(int index,N.Vector3 at,float gain,float pitch)
            {
                var voice=emitters[index];
                if(gain>0 && V.Distance(s.Eye,at)<voice.maxDistance)
                {
                    if(!voice.isPlaying)voice.Play();
                    voice.transform.position=U(at);voice.pitch=pitch;
                    bool clear=level.Visible(s.Eye,at,false);
                    lowpass[index].cutoffFrequency=clear?12000:780;
                    voice.volume=Mathf.MoveTowards(voice.volume,gain*(clear?1:.31f),dt*.46f);
                    if(voice.volume>0)positionsHeard|=1<<index;
                }
                else if(voice.isPlaying)
                {
                    voice.volume=Mathf.MoveTowards(voice.volume,0,dt*.7f);
                    if(voice.volume<=0)voice.Stop();
                }
            }
            N.Vector3 machine=world==Region.Sector?Level.Dock:Level.Origin;
            void Closer(N.Vector3 pos){if(V.Distance(p,pos)<V.Distance(p,machine))machine=pos;}
            if(g.Smelting)foreach(var at in Level.Presses)Closer(at);
            if(g.ReturningHome)foreach(var rotor in Sortie.Plant427)Closer(rotor.Center);
            if(world==Region.Sector){Closer(Level.Radiator);Closer(Level.DryDock);Closer(Level.Hub);}
            if(world==Region.Nexus){Closer(Level.Foundry);Closer(Level.Genesis);Closer(Level.Freight);}
            if(world==Region.Hollow)Closer(Level.Mine);
            if(g.Racing && g.Gate<level.Gates.Count)machine=level.Gates[g.Gate];
            Place(0,machine+V.Y*5,world==Region.Silence || world==Region.Iris?0:.165f,
                world==Region.Nexus?.75f:g.Racing?1.3f:1);
            Target engine=null;float range=108;
            if(!g.Sleeping)foreach(var t in g.Targets)
            {
                if(!t.Hostile||!t.Alive || t.Type==Actor.Mirror)continue;
                float d=V.Distance(t.Pos,p);if(d>=range)continue;
                range=d;engine=t;
            }
            float closing=engine==lastEngine?Mathf.Clamp((previousDistance-range)/Mathf.Max(dt,.008f),-45,45):0;
            lastEngine=engine;previousDistance=range;
            Place(1,engine?.Pos??p,engine==null?0:.20f+Mathf.Max(0,closing)*.0016f,(engine?.Alien==true?1.2f:.87f)+closing*.004f);
            var node=g.Finale?g.Goal:g.Orbit?g.Goal:g.Split?g.Goal:g.MirrorRun?g.Goal:g.Maker?g.Goal:g.Smelting?Level.ColdTap:g.Duet?g.Friend:g.ReturningHome?g.DoubleAt:world==Region.Iris?Level.Crossing:world==Region.Silence?Level.Lookout:
                world==Region.Seam?g.Well:world==Region.Nexus?Level.Portal:world==Region.Sector?Level.Core:Level.Lens;
            void Near(N.Vector3 pos){if(V.Distance(p,pos)<V.Distance(p,node))node=pos;}
            if(world==Region.Iris){Near(Level.Sanctum);Near(Level.Choirs[0]);Near(Level.Choirs[1]);}
            foreach(var bay in level.Secrets)if(!bay.Open)Near(bay.Cache);
            foreach(var gate in g.Portals)if(gate.Live)Near(gate.At);
            if(g.Snaring)node=g.TrapCenter;
            Place(2,node,g.Racing?0:world==Region.Silence?.082f:.192f,g.Snaring?.71f:world==Region.Iris?1.23f:.91f);
        }
        void ReleaseSpaces()
        {
            foreach(var clip in spaces)if(clip)Destroy(clip);
        }
    }
}

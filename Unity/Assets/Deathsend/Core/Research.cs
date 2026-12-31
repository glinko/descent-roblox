using System;
using System.Numerics;
using static Deathsend.V;
namespace Deathsend
{
    // Entries are stable bit positions. Never use presentation order for save data.
    public enum Finding { Debris, Drone, Gun, Choir, Plating, Dynamo, Ruins, Lens, Prism, Shipyard, Tap, Glass }
    public sealed partial class Expedition
    {
        const int Research=LegacyFields,Trust=Research+1,Orders=Research+2,Prototype=Research+3,Distress=Research+4;
        static int JournalLimit(int i)=>i==Research?4095:i==Trust?100:i==Orders?255:i==Prototype?3:31;
        public int Findings=>data[Research];
        public bool Knows(Finding f)=>(Findings&(1<<(int)f))!=0;
        bool ChangeLog(int i,int value)
        {
            if(WriteError && blocked)return false;
            int old=data[i];
            data[i]=value;dirty=true;
            if(Flush())return true;
            data[i]=old;return false;
        }
        public bool Log(Finding f)=>Knows(f) || ChangeLog(Research,Findings|(1<<(int)f));
    }
    public sealed partial class Sortie
    {
        public bool Analysing {get;private set;}
        public int StudyTicks {get;private set;}
        public Finding? Subject {get;private set;}
        public Vector3 SampleAt {get;private set;}
        public bool Recorded=>Subject.HasValue && Profile.Atlas.Knows(Subject.Value);
        const int ReadDelay=84;
        public float ScanAmount=>Sat((float)StudyTicks/ReadDelay);
        public static string Entry(Finding f)=>f switch{
            Finding.Debris=>"Память обломка",Finding.Drone=>"Охотник",Finding.Gun=>"Часовой",
            Finding.Choir=>"Певчий",Finding.Plating=>"Литейная стража",Finding.Dynamo=>"Привод Архитектора",
            Finding.Ruins=>"Обгоревший ангар",Finding.Lens=>"Фазовая линза",Finding.Prism=>"Узел Ириса",
            Finding.Shipyard=>"Серийный штамп",Finding.Tap=>"Криоконтур",_=>"Чёрное стекло"};
        void ScanField(bool held)
        {
            Analysing=held && Profile!=null && (Story || Free || Prism || Silent || Listening);
            if(!Analysing){Subject=null;StudyTicks=0;return;}
            Finding? best=null;Vector3 aim=default;
            float quality=-1;
            void InspectAt(Finding id,Vector3 at)
            {
                float d=Distance(P.Pos,at);
                if(d>96 || !Map.Visible(P.Pos,at))return;
                float dot=Vector3.Dot(P.Forward,Unit(at-P.Pos));
                if(d>13 && dot<.82f)return;
                float q=(d<13?1:dot)-d*.002f;
                if(q>quality){quality=q;best=id;aim=at;}
            }
            foreach(var t in Targets)
                if(t.Alive)InspectAt(t.Type>=Actor.Dynamo?Finding.Dynamo:t.Type>=Actor.Stoker?Finding.Plating:
                    t.Alien?Finding.Choir:t.Type==Actor.Sentry?Finding.Gun:Finding.Drone,t.Pos);
            foreach(var v in Map.Secrets)InspectAt(v.Wreck?Finding.Debris:Finding.Lens,v.Cache);
            if(MirrorRun)
            {
                InspectAt(Wrecked?Finding.Ruins:Finding.Shipyard,Level.Dock);
                InspectAt(Finding.Lens,Level.Spindle);
            }
            if(Maker)InspectAt(Finding.Shipyard,Level.Anvil);
            if(Smelting)InspectAt(Finding.Tap,Level.ColdTap);
            if(Prism)InspectAt(Finding.Prism,Level.Crossing);
            if(Silent)InspectAt(Finding.Glass,Level.Lookout);
            if(best!=Subject){Subject=best;StudyTicks=0;}
            if(!best.HasValue)return;
            SampleAt=aim;
            if(Recorded){StudyTicks=ReadDelay;return;}
            if(StudyTicks>=ReadDelay)return;
            if(++StudyTicks==ReadDelay)
            {
                bool ok=Profile.Atlas.Log(best.Value);
                Say(ok?"F5   /   "+Entry(best.Value):"Нет записи. Повторите L");
                if(ok)Audio?.Invoke(Cue.Answer);
            }
        }
    }
}

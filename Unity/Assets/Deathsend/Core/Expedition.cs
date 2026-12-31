using System;
using System.IO;
using System.Numerics;

namespace Deathsend
{
    public sealed partial class Continuity
    {
        Expedition atlas;
        public Expedition Atlas=>atlas??=new Expedition(file,Identity,Fault);
    }

    public enum Tool { None, Echo, Veil, Ward, Jump, Menders, Snare }

    // Discovery is account-wide. Keep the legacy flight checkpoint and its rollback independent.
    public sealed partial class Expedition
    {
        const int Worlds=9, Hulls=6, LegacyFields=Worlds+Hulls*2+12, Fields=LegacyFields+5;
        readonly string path;
        readonly int owner;
        bool dirty, recovery, blocked;
        readonly int[] data=new int[Fields];
        const int Finds=Worlds+Hulls*2, Lessons=Finds+1, Loads=Finds+2, Hangar=Finds+3,
                  Hold=Finds+4, Salvage=Finds+5;
        const int CampaignTimer=Salvage+1, EscortTimer=CampaignTimer+3;
        public bool WriteError {get;private set;}
        internal Expedition(string file,int id,bool locked)
        {
            owner=id;
            if(file==null)return;
            path=file+".atlas";
            blocked=locked;
            if(!File.Exists(path)&&!File.Exists(path+".bak"))return;
            if(!Load(path))
            {
                recovery=Load(path+".bak");
                if(!recovery)blocked=WriteError=true;
            }
        }
        static uint Stamp(string s)
        {
            uint hash=2166136261;
            foreach(char c in s)hash=unchecked((hash^c)*16777619);
            return hash;
        }
        bool Load(string name)
        {
            try
            {
                var lines=File.ReadAllLines(name);
                if(lines.Length!=2 || lines[1]!=Stamp(lines[0]).ToString("X8"))return false;
                var items=lines[0].Split(' ');
                bool old=items.Length==LegacyFields+2 && items[0]=="ATLAS1";
                if(!old && (items.Length!=Fields+2 || items[0]!="ATLAS2") || items[1]!=owner.ToString())return false;
                var values=new int[Fields];
                for(int i=0;i<items.Length-2;i++)
                {
                    if(!int.TryParse(items[i+2],out int v) || v<0 || v>(i>=LegacyFields?JournalLimit(i):i<Worlds?255:i<Finds?6:
                        i==Finds?511:i==Lessons?120:i==Loads?999:i==Hold?9:i==Salvage?3:i==CampaignTimer?int.MaxValue:i==EscortTimer?6:i>Salvage?4200:1))return false;
                    values[i]=v;
                }
                for(int i=Worlds;i<Finds;i+=2)if(values[i]!=0 && values[i]==values[i+1])return false;
                if(values[Salvage]!=0 && (values[Finds]&(1<<(values[Salvage]*3-1)))==0)return false;
                if(values[Hold]!=0 && (values[Finds]&(1<<(values[Hold]-1)))==0)return false;
                int model=values[Prototype];
                if(model!=0 && (values[Finds]&(1<<(model*3-1)))==0)return false;
                Array.Copy(values,data,Fields);return true;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){return false;}
        }
        public bool Flush()
        {
            if(!dirty || path==null)return !WriteError;
            if(blocked){WriteError=true;return false;}
            try
            {
                var line="ATLAS2 "+owner+" "+string.Join(" ",data);
                using(var stream=new FileStream(path+".next",FileMode.Create,FileAccess.Write,FileShare.None))
                {
                    using var writer=new StreamWriter(stream);
                    writer.WriteLine(line);writer.WriteLine(Stamp(line).ToString("X8"));writer.Flush();stream.Flush(true);
                }
                if(File.Exists(path))File.Replace(path+".next",path,recovery?null:path+".bak");
                else File.Move(path+".next",path);
                dirty=recovery=WriteError=false;return true;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {WriteError=true;return false;}
        }
        public int Explored(Region region)=>data[(int)region];
        public bool Saw(Region region,int n)=>(Explored(region)&(1<<n))!=0;
        public void Visit(Region world,Vector3 pos)
        {
            if((int)world>=Worlds)return; // Additional story maps keep their own checkpoints.
            var marks=Landmarks[(int)world];
            for(int i=0;i<marks.Length;i++)
                if(!Saw(world,i) && Vector3.DistanceSquared(marks[i].At,pos)<32*32)
                {data[(int)world]|=1<<i;dirty=true;}
        }
        public Tool Slot(int hull,int n)=>(Tool)data[Worlds+hull*2+n];
        public void Fit(int hull,int n,Tool value)
        {
            if(hull<0 || hull>=Hulls || n<0 || n>1 || value<Tool.None || value>Tool.Snare)return;
            int index=Worlds+hull*2+n;
            if(Slot(hull,1-n)==value)data[Worlds+hull*2+1-n]=data[index];
            data[index]=(int)value;dirty=true;Flush();
        }
        public int Recovered=>data[Finds];
        public bool Kept(int id)=>(Recovered&(1<<id))!=0;
        public bool Upgrade(Tool tool)=>tool!=Tool.None && Kept(((int)tool-1)/2*3+((int)tool-1)%2);
        public bool Collect(int id)
        {
            if(id<0||id>=9||Kept(id))return false;
            data[Finds]|=1<<id;dirty=true;Flush();return true;
        }
        public int XP=>data[Lessons];
        public int Tier=>XP>=60?3:XP>=24?2:1;
        public int Delivered=>data[Loads];
        public int Cargo=>data[Hold]==0?0:1+(data[Hold]-1)/3;
        public int FromVault=>data[Hold]-1;
        internal int SavedDelay(bool escort,int id,int slot)
        {
            int off=escort?EscortTimer:CampaignTimer;
            return id>0 && data[off]==id?data[off+1+slot]:0;
        }
        internal void CheckpointKit(bool escort,int id,int left,int right)
        {
            int off=escort?EscortTimer:CampaignTimer;
            if(left==0 && right==0)id=0;
            if(data[off]==id && data[off+1]==left && data[off+2]==right)return;
            data[off]=id;data[off+1]=left;data[off+2]=right;dirty=true;
        }
        public bool Wing=>data[Hangar]==0;
        public int Body=>data[Salvage];
        public void ToggleWing(){data[Hangar]=1-data[Hangar];dirty=true;Flush();}
        public void NextBody()
        {
            do{data[Salvage]=(Body+1)%4;}while(Body!=0 && !Kept(Body*3-1));
            dirty=true;Flush();
        }
        public void Learn(int points)
        {
            if(points<=0 || XP>=120)return;
            data[Lessons]=Math.Min(120,XP+points);dirty=true;
        }
        public void Pickup(int n){if(Cargo!=0 || n<1 || n>9 || !Kept(n-1))return;data[Hold]=n;dirty=true;Flush();}
        public void Unload()
        {
            if(Cargo==0)return;
            data[Loads]=Math.Min(999,Delivered+1);data[Hold]=0;dirty=true;Learn(12);Flush();
        }
        public readonly struct Mark
        {
            public readonly string Name;
            public readonly Vector3 At;
            public Mark(string name,Vector3 pos){Name=name;At=pos;}
        }
        public static readonly Mark[][] Landmarks={
            new[]{new Mark("Док",Level.Dock),new Mark("Узел",Level.Hub),new Mark("Реактор",Level.Core),new Mark("Радиатор",Level.Radiator)},
            new[]{new Mark("Шлюз",Level.Origin),new Mark("Портал",Level.Portal),new Mark("Genesis",Level.Genesis),new Mark("Литейная",Level.Foundry)},
            new[]{new Mark("Вход",Level.Origin),new Mark("Карьер",Level.Basin),new Mark("Линза",Level.Lens),new Mark("Шахта",Level.Bore)},
            Array.Empty<Mark>(),Array.Empty<Mark>(),
            new[]{new Mark("Выход",Level.Origin),new Mark("Карьер",Level.Basin),new Mark("Линза",Level.Lens),new Mark("Шахта",Level.Bore)},
            new[]{new Mark("Вход",Level.Origin),new Mark("I",Level.Wells[0]),new Mark("II",Level.Wells[1]),new Mark("III",Level.Wells[2])},
            new[]{new Mark("Врата",Level.Aperture),new Mark("Хор I",Level.Choirs[0]),new Mark("Хор II",Level.Choirs[1]),new Mark("Матка",Level.Sanctum)},
            new[]{new Mark("Шлюз",Level.QuietDock),new Mark("Развилка",Level.ForkShaft),new Mark("Обход",Level.Underpass),new Mark("Стекло",Level.Lookout)}
        };
    }
}

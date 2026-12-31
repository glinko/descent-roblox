using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Linq;
using static System.Math;

namespace Deathsend
{
    public enum Module { Empty, Thruster, Capacitor, Rack }

    // One file per local universe. Nothing here authorizes a multiplayer admission.
    public sealed partial class Continuity
    {
        public const int RiftLimit=130, RaceLimit=95, DriveFee=24, PortalFee=32;
        public const int Combat=1, Race=2;
        public static readonly string[] Jobs={"Привод перемычки","Стабилизатор портала","Ядро для Genesis","Резонансный кварц"};
        public int Identity {get; private set;}
        public int Seed => 1+(Identity%998);
        public int Qualification {get; private set;}
        public int Bugs {get; private set;}
        public int BestRace {get; private set;}
        public int Completed {get; private set;}
        public int Losses {get; private set;}
        public int Generation {get; private set;}
        public int Child {get; private set;}
        public int Busy {get; private set;}=-1;
        public int Selected {get; private set;}
        public int Home {get; private set;}
        public int Cargo {get; private set;}
        // Slot 12 used to hold only the delivered count. Zero on an old active
        // save retains its original policy of taking as much quartz as fits.
        int booked;
        public int Paid {get; private set;}
        public int MissionNumber {get; private set;}
        public int Upgrades {get; private set;}
        public int Returning {get; private set;}
        public int Shield {get; private set;}
        public int Missiles {get; private set;}
        public bool CacheTaken {get; private set;}
        public int SystemWait {get;private set;}
        public RunRecord Run {get;private set;}
        public int Defeated {get; private set;}
        public bool Away {get; private set;}
        public bool Unlocked=>Qualification!=0;
        public bool Drive=>Completed>=1;
        public bool Gateway=>Completed>=2;
        public int Contract=>Min(3,Completed);
        public int LiftTicket {get;private set;}
        public int BestRift {get;private set;}
        public bool Lift=>LiftTicket>0;
        public bool Survey=>Returning>0?LiftTicket>0 && MissionNumber==LiftTicket:!Lift && Completed>=3;
        public string Title=>Survey?"Глубинная призма":Lift?"Тихий ход":Jobs[Returning>0?Min(3,Completed-1):Contract];
        public int Pay=>Contract==0?DriveFee:Contract==1?PortalFee:Contract==2?48:18;
        public int Quote(int units)=>Pay+Math.Max(0,units-1)*5;
        public int Booked=>!Active?0:booked>0?booked:Contract>=2?Capacity:1;
        public float Throttle(int ship,int units,bool hollow)=>
            (HasBoost(ship)?1.12f:1f)*(hollow?.76f:1f)/(1+units*.048f);
        // One bay per carrier. The first six bits retain the thrusters in older profiles.
        static int Bit(int ship,Module module)=>module==Module.Empty?0:1<<(ship+((int)module-1)*Hull.All.Length);
        public static int Cost(Module module)=>module==Module.Thruster?18:module==Module.Capacitor?20:module==Module.Rack?16:0;
        public static string PartName(Module module)=>module==Module.Thruster?"Усилитель тяги":module==Module.Capacitor?"Конденсатор щита":
            module==Module.Rack?"Ракетная кассета":"Свободный слот";
        public Module Installed(int ship)
        {
            for(var m=Module.Thruster;m<=Module.Rack;m++)
                if((Upgrades&Bit(ship,m))!=0)return m;
            return Module.Empty;
        }
        public bool HasBoost(int i)=>Installed(i)==Module.Thruster;
        public int Price(int ship,Module module)=>Cost(module)-Cost(Installed(ship))/2;
        public bool Equip(int ship,Module module)
        {
            if(!Unlocked || Active || ship<0 || ship>=health.Length || health[ship]==0 ||
                module<Module.Empty || module>Module.Rack || Installed(ship)==module)return false;
            var current=Installed(ship);
            int change=Price(ship,module);
            if(change>Bugs)return false;
            return Commit(()=>{Bugs-=change;Upgrades=(Upgrades&~Bit(ship,current))|Bit(ship,module);});
        }
        public int Integrity(int i)=>health[i];
        public bool Active=>Busy>=0;
        public int Capacity=>Active?Hull.All[Busy].Hold:0;
        public string Code=>"DS-"+Identity.ToString("D6");
        public string Status {get; private set;}="";
        readonly string file;
        readonly int[] health=Hull.All.Select(x=>x.Armor).ToArray();
        public Continuity(string path,int? id=null)
        {
            file=path;Identity=id??new Random().Next(100000,999999);
            if(string.IsNullOrEmpty(file))return;
            if(File.Exists(file) || File.Exists(file+".bak"))
            {
                bool loaded=Load(file);
                if(!loaded && !Load(file+".bak"))
                {
                    Fault=true;Status="Профиль повреждён. Запись отключена.";return;
                }
                if(!loaded) Status="Восстановлена резервная копия";
                else if(Active)Status="Рейс сохранён. Продолжите из дока.";
            }
            else Save();
        }
        public bool Fault {get; private set;}
        int[] Values()=>new[]{Identity,Qualification,Bugs,BestRace,Completed,Losses,Generation,Child,Busy,Selected,Home,Cargo,booked,Paid,MissionNumber,Upgrades,Returning,Away?1:0}
            .Concat(health).Concat(new[]{Shield,Missiles,CacheTaken?1:0,Defeated,BestRift,LiftTicket,SystemWait,Run.Ticks,Run.Damage,Run.Alert?1:0,Run.Bypass?1:0,Run.UsedLift?1:0}).Concat(Escort.Encode()).Concat(StationValues()).ToArray();
        int[] StationValues()
        {
            int rescue=RecorderSaved?2:ShiftCleared?1:0;
            if(ChapterStarted)return new[]{rescue,BestEvacuation,(int)Power,BoreMask,LastBore,ContactLogged?1:0,ChoirMask,IrisCleared?1:0,QuietRecord,Chapters,ChapterPoint};
            if(QuietRecord>0)return new[]{rescue,BestEvacuation,(int)Power,BoreMask,LastBore,ContactLogged?1:0,ChoirMask,IrisCleared?1:0,QuietRecord};
            if(HasIrisData)return new[]{rescue,BestEvacuation,(int)Power,BoreMask,LastBore,ContactLogged?1:0,ChoirMask,IrisCleared?1:0};
            if(HasEchoData)return new[]{rescue,BestEvacuation,(int)Power,BoreMask,LastBore,ContactLogged?1:0};
            if(Power!=GridPower.Off)return new[]{rescue,BestEvacuation,(int)Power};
            return ShiftCleared?new[]{rescue,BestEvacuation}:Array.Empty<int>();
        }
        void Arm(int ship)
        {
            var module=Installed(ship);
            Shield=module==Module.Capacitor?70:35;
            Missiles=module==Module.Rack?12:6;
            CacheTaken=false;Defeated=SystemWait=0;Run=default;
        }
        void Assign(int[] a)
        {
            Identity=a[0];Qualification=a[1];Bugs=a[2];BestRace=a[3];Completed=a[4];
            Losses=a[5];Generation=a[6];Child=a[7];Busy=a[8];Selected=a[9];Home=a[10];Cargo=a[11];
            booked=a[12];Paid=a[13];MissionNumber=a[14];Upgrades=a[15];Returning=a[16];Away=a[17]==1;
            Array.Copy(a,18,health,0,health.Length);
            int tail=18+health.Length;
            bool escort=a.Length>=tail+12+EscortSave.Size;
            int ext=tail+12+(escort?EscortSave.Size:0);
            Escort=escort?EscortSave.Decode(a,tail+12):default;
            Chapters=a.Length==ext+11?a[ext+9]:0;
            ChapterPoint=a.Length==ext+11?a[ext+10]:0;
            QuietRecord=a.Length>=ext+9?a[ext+8]:0;
            bool iris=QuietRecord>0 || a.Length==ext+8;
            ChoirMask=iris?a[ext+6]:0;IrisCleared=iris && a[ext+7]==1;
            bool signal=iris || a.Length==ext+6;
            BoreMask=signal?a[ext+3]:0;LastBore=signal?a[ext+4]:0;ContactLogged=signal && a[ext+5]==1;
            Power=a.Length>=ext+3?(GridPower)a[ext+2]:GridPower.Off;
            ShiftCleared=a.Length>=ext+2 && a[ext]!=0;
            RecorderSaved=ShiftCleared && a[ext]==2;
            BestEvacuation=ShiftCleared?a[ext+1]:0;
            BestRift=a.Length>tail+4?a[tail+4]:0;
            LiftTicket=a.Length>tail+5?a[tail+5]:0;
            SystemWait=a.Length>tail+6?a[tail+6]:0;
            Run=a.Length>tail+6?new RunRecord{Ticks=a[tail+7],Damage=a[tail+8],Alert=a[tail+9]!=0,Bypass=a[tail+10]!=0,UsedLift=a[tail+11]!=0}:default;
            if(a.Length==tail){if(Active)Arm(Busy);return;}
            Shield=a[tail];Missiles=a[tail+1];CacheTaken=a[tail+2]==1;Defeated=a[tail+3];
        }
        static uint Check(byte[] data)
        {
            uint sum=2166136261;
            foreach(var b in data)sum=unchecked((sum^b)*16777619);
            return sum;
        }
        bool preserve,fromBackup;
        bool Load(string path)
        {
            try
            {
                if(!File.Exists(path) || new FileInfo(path).Length>4096)return false;
                var lines=File.ReadAllLines(path);
                if(lines.Length!=3)return false;
                bool previous=lines[0]=="DEATHSEND/1/1";
                bool legacy=lines[0]=="DEATHSEND/2/1";
                bool oldLift=lines[0]=="DEATHSEND/2/2";
                bool epilogue=lines[0]=="DEATHSEND/11/"+Level.Generator;
                bool chapter=epilogue || lines[0]=="DEATHSEND/10/"+Level.Generator;
                bool hush=chapter || lines[0]=="DEATHSEND/9/"+Level.Generator;
                bool iris=hush || lines[0]=="DEATHSEND/8/"+Level.Generator;
                bool signal=iris || lines[0]=="DEATHSEND/7/"+Level.Generator;
                bool station=lines[0]=="DEATHSEND/6/"+Level.Generator;
                bool shift=lines[0]=="DEATHSEND/5/"+Level.Generator;
                bool wing=lines[0]=="DEATHSEND/4/"+Level.Generator;
                if((!previous && !legacy && !oldLift && !wing && !shift && !station && !signal && lines[0]!="DEATHSEND/3/"+Level.Generator) ||
                    lines[2]!=Check(Encoding.UTF8.GetBytes(lines[1])).ToString("X8"))return false;
                var a=lines[1].Split(',').Select(x=>int.Parse(x,CultureInfo.InvariantCulture)).ToArray();
                int tail=18+health.Length;
                if(shift || station || signal)
                {
                    int ext=a.Length-(chapter?11:hush?9:iris?8:signal?6:station?3:2);
                    wing=ext==tail+12+EscortSave.Size;
                    if(!wing && ext!=tail+12)return false;
                    int unlock=a[ext],best=a[ext+1];
                    if(unlock<(shift?1:0) || unlock>2 || (unlock<2 && best!=0) || best>120*86400)return false;
                    if(station && (a[ext+2]<1 || a[ext+2]>2))return false;
                    if(chapter && (epilogue!=(a[ext+9]==8) || a[ext+8]!=2 || !ValidChapter(a[ext+9],a[ext+10])))return false;
                    if(hush && (a[ext+8]<1 || a[ext+8]>2))return false;
                    if(iris && (a[ext+6]>3 || a[ext+7]>1 || (!hush && a[ext+6]==0 && a[ext+7]==0)))return false;
                    bool noSurvey=iris && a[ext+3]==0 && a[ext+4]==0 && a[ext+5]==0;
                    if(signal && (a[ext+2]>2 || !noSurvey && !ValidSignal(a[ext+3],a[ext+4],a[ext+5])))return false;
                }
                if(a.Length!=tail+(previous?0:legacy?4:oldLift?6:wing?12+EscortSave.Size:12)+(chapter?11:hush?9:iris?8:signal?6:station?3:shift?2:0) || a[0]<1 || a[0]>999999 || a[1]>3 || a[8]<-1 || a[8]>=health.Length
                    || a[9]>=health.Length || a[10]>=health.Length || a[11]>4 || a[12]>4 || a[13]>a[14] || a[17]>1
                    || a.Where((x,i)=>i!=8 && x<0).Any())return false;
                if((a[15]>>(health.Length*3))!=0)return false;
                for(int i=0;i<health.Length;i++)
                {
                    if(a[i+18]>Hull.All[i].Armor)return false;
                    int mask=a[15]&(Bit(i,Module.Thruster)|Bit(i,Module.Capacitor)|Bit(i,Module.Rack));
                    if((mask&(mask-1))!=0 || (mask!=0 && a[i+18]==0))return false;
                }
                if(a[8]==-1 && (a[11]!=0 || a[16]!=0 || a[17]!=0))return false;
                if(a[8]>=0 && (a[1]==0 || a[18+a[8]]==0 || Math.Max(a[11],a[12])>Hull.All[a[8]].Hold))return false;
                if(a[4]<2 && (a[12]>1 || a[11]>1))return false;
                if(a[16]>0 && (a[4]==0 || a[13]!=a[14] || a[11]>0 || a[17]!=0))return false;
                if(a[17]!=0 && a[4]<2)return false;
                if(!previous && (a[tail]>100 || a[tail+1]>12 || a[tail+1]%3!=0 || a[tail+2]>1 || a[tail+3]>15))return false;
                if(!legacy && !previous && (a[tail+5]>a[14] || (a[tail+5]>0 && a[4]<4)))return false;
                if(wing && (a[7]==0 || a[4]<3 || !EscortSave.Decode(a,tail+12).Valid(a[0])))return false;
                if(a.Length>=tail+12 &&
                   (a[tail+6]>12*120 || a[tail+7]>120*86400 || a[tail+8]>100000 ||
                    a[tail+9]>1 || a[tail+10]>1 || a[tail+11]>a[tail+9]))return false;
                Assign(a);preserve=previous || legacy || oldLift;fromBackup=path!=file;return true;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is FormatException || e is OverflowException){return false;}
        }
        bool Save()
        {
            if(Fault)return false;
            if(string.IsNullOrEmpty(file))return true;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
                var data=string.Join(",",Values().Select(x=>x.ToString(CultureInfo.InvariantCulture)));
                var content=(Future!=Ending.None?"DEATHSEND/11/":ChapterStarted?"DEATHSEND/10/":QuietRecord>0?"DEATHSEND/9/":HasIrisData?"DEATHSEND/8/":HasEchoData?"DEATHSEND/7/":Power!=GridPower.Off?"DEATHSEND/6/":ShiftCleared?"DEATHSEND/5/":Escort.Present?"DEATHSEND/4/":"DEATHSEND/3/")+Level.Generator+"\n"+data+"\n"+Check(Encoding.UTF8.GetBytes(data)).ToString("X8");
                using(var stream=new FileStream(file+".next",FileMode.Create,FileAccess.Write,FileShare.None))
                {
                    byte[] b=Encoding.UTF8.GetBytes(content);
                    stream.Write(b,0,b.Length);stream.Flush(true);
                }
                // Leave the original, validated profile intact for rollback to 0.8.
                if(preserve && !File.Exists(file+".pre09"))
                    File.Copy(fromBackup?file+".bak":file,file+".pre09");
                if(Escort.Present && !File.Exists(file+".pre10"))
                {
                    string original=fromBackup?file+".bak":file;
                    if(File.Exists(original) && File.ReadLines(original).FirstOrDefault()=="DEATHSEND/3/"+Level.Generator)
                        File.Copy(original,file+".pre10");
                }
                if(Future!=Ending.None && !File.Exists(file+".pre24"))
                {
                    string old=fromBackup?file+".bak":file;
                    if(File.Exists(old) && File.ReadLines(old).FirstOrDefault()=="DEATHSEND/10/"+Level.Generator)
                        File.Copy(old,file+".pre24");
                }
                if(ChapterStarted && !File.Exists(file+".pre17"))
                {
                    string old=fromBackup?file+".bak":file;
                    if(File.Exists(old) && File.ReadLines(old).FirstOrDefault()=="DEATHSEND/9/"+Level.Generator)
                        File.Copy(old,file+".pre17");
                }
                if(QuietRecord>0 && !ChapterStarted && !File.Exists(file+".pre15"))
                {
                    string original=fromBackup?file+".bak":file;
                    if(File.Exists(original) && File.ReadLines(original).FirstOrDefault()!="DEATHSEND/9/"+Level.Generator)
                        File.Copy(original,file+".pre15");
                }
                if(QuietRecord==0 && HasIrisData && !File.Exists(file+".pre14"))
                {
                    string original=fromBackup?file+".bak":file;
                    if(File.Exists(original) && File.ReadLines(original).FirstOrDefault()!="DEATHSEND/8/"+Level.Generator)
                        File.Copy(original,file+".pre14");
                }
                if(QuietRecord==0 && !HasIrisData && HasEchoData && !File.Exists(file+".pre13"))
                {
                    string original=fromBackup?file+".bak":file;
                    if(File.Exists(original) && File.ReadLines(original).FirstOrDefault()!="DEATHSEND/7/"+Level.Generator)
                        File.Copy(original,file+".pre13");
                }
                if(QuietRecord==0 && !HasIrisData && !HasEchoData && Power!=GridPower.Off && !File.Exists(file+".pre12"))
                {
                    string original=fromBackup?file+".bak":file;
                    if(File.Exists(original) && File.ReadLines(original).FirstOrDefault()!="DEATHSEND/6/"+Level.Generator)
                        File.Copy(original,file+".pre12");
                }
                if(QuietRecord==0 && !HasIrisData && !HasEchoData && ShiftCleared && Power==GridPower.Off && !File.Exists(file+".pre11"))
                {
                    string original=fromBackup?file+".bak":file;
                    if(File.Exists(original) && File.ReadLines(original).FirstOrDefault()!="DEATHSEND/5/"+Level.Generator)
                        File.Copy(original,file+".pre11");
                }
                if(File.Exists(file)) File.Replace(file+".next",file,fromBackup?null:file+".bak");
                else File.Move(file+".next",file);
                fromBackup=preserve=false;Status="";return true;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {Status="Нет записи на диск. Проверьте место.";return false;}
        }
        bool Commit(Action change)
        {
            if(Fault)return false;
            var old=Values();change();
            if(Save())return true;
            Assign(old);return false;
        }
        public bool Qualify(Activity kind,int ticks,bool rift=false)
        {
            if(kind!=Activity.Racing && kind!=Activity.Deathmatch || ticks<=0)return false;
            return Commit(()=>{
                if(kind==Activity.Racing)
                {
                    if(rift){if(BestRift==0 || ticks<BestRift)BestRift=ticks;}
                    else if(BestRace==0 || ticks<BestRace)BestRace=ticks;
                    if(ticks<=(rift?RiftLimit:RaceLimit)*120) Qualification|=Race;
                }
                else Qualification|=Combat;
            });
        }
        public bool Begin(int ship,int units=0)
        {
            if(!Unlocked || Active || ship<0 || ship>=health.Length || health[ship]==0)return false;
            int limit=Contract>=2?Hull.All[ship].Hold:1;
            if(units<0 || units>limit)return false;
            return Commit(()=>{Busy=ship;Selected=ship;MissionNumber++;Away=false;Returning=0;booked=units==0?limit:units;Arm(ship);});
        }
        public bool Reserve(int ticket,int units)
        {
            if(!Active || ticket!=MissionNumber || Contract<2 || Cargo>0 || Returning>0 ||
                units<1 || units>Capacity || units==Booked)return false;
            return Commit(()=>booked=units);
        }
        public bool Collect(int ticket)
        {
            if(!Active || MissionNumber!=ticket || Paid==ticket || Cargo>0 || Returning>0)return false;
            if(Contract>=2 && !Away)return false;
            return Commit(()=>Cargo=Booked);
        }
        public bool Cross(int ticket)
        {
            if(!Active || ticket!=MissionNumber || !Gateway || Contract<2 || Returning!=0 || (Away?Cargo==0:Cargo!=0))return false;
            return Commit(()=>Away=!Away);
        }
        public bool Deliver(int ticket)
        {
            if(!Active || ticket!=MissionNumber || ticket==Paid || Cargo<1 || Away || Returning>0)return false;
            return Commit(()=>{
                if(Survey)LiftTicket=ticket;
                int payment=Quote(Cargo);
                Bugs+=payment;booked=Cargo;Cargo=0;Paid=ticket;Returning=payment;
                if(Completed==2)
                {
                    Child=100000+((Identity+32749)%900000);
                    Generation++;
                }
                Completed++;
            });
        }
        public bool Berth(int ticket,int hp)
        {
            if(!Active || ticket!=MissionNumber || ticket!=Paid || Away || Returning==0 || hp<1)return false;
            return Commit(()=>{health[Busy]=Min(Hull.All[Busy].Armor,hp+(Power==GridPower.Dock?ServicePoints:0));Home=Busy;Busy=-1;Returning=0;booked=0;});
        }
        public bool Recover(int ticket)
        {
            if(!Active || ticket!=MissionNumber)return false;
            return Commit(()=>{
                health[Busy]=0;Upgrades&=~Bit(Busy,Installed(Busy));Losses++;Cargo=0;booked=0;Busy=-1;Away=false;Returning=0;
                Home=Array.FindIndex(health,x=>x>0);
                if(Home<0){Home=0;health[0]=Hull.All[0].Armor;}
                Selected=Home;
            });
        }
        public int RepairPrice(int ship)=>health[ship]==0?26:Min(6,(Hull.All[ship].Armor-health[ship]+4)/5);
        public bool Service(int ship)
        {
            int price=RepairPrice(ship);
            if(!Unlocked || Active || price==0 || Bugs<price)return false;
            return Commit(()=>{Bugs-=price;health[ship]=Min(Hull.All[ship].Armor,health[ship]==0?Hull.All[ship].Armor:health[ship]+price*5);});
        }
        public bool PatchHull(int ticket,int hp)
        {
            if(!Active || MissionNumber!=ticket || hp<=0 || hp>=Hull.All[Busy].Armor || Bugs<4)return false;
            return Commit(()=>{Bugs-=4;health[Busy]=Min(Hull.All[Busy].Armor,hp+20);});
        }
        public bool Snapshot(int ticket,int hp,int shield,int missiles,bool cacheTaken,int defeated,int wait,RunRecord run)
        {
            if(!Active || ticket!=MissionNumber || hp<1 || shield<0 || shield>100 ||
                missiles<0 || missiles>12 || missiles%3!=0 || defeated<0 || defeated>15)return false;
            hp=Min(Hull.All[Busy].Armor,hp);
            cacheTaken|=CacheTaken;defeated|=Defeated;
            if(health[Busy]==hp && Shield==shield && Missiles==missiles && CacheTaken==cacheTaken &&
                Defeated==defeated && SystemWait==wait && Run.Equals(run))return true;
            return Commit(()=>{health[Busy]=hp;Shield=shield;Missiles=missiles;CacheTaken=cacheTaken;Defeated=defeated;SystemWait=wait;Run=run;});
        }
    }
}

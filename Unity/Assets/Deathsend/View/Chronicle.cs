using System;
using System.IO;

namespace Deathsend
{
    public sealed partial class Session
    {
        public Passage NextPassage=>CampaignRoute.Next(Profile,Record);
        public Passage Reading {get;private set;}
        public bool Guided {get;private set;}
        public bool SecondWorld {get;private set;}
        public bool CanSwitchWorld=>!string.IsNullOrEmpty(primary) && !Guest;
        public bool CurrentPage=>Reading==NextPassage;
        public int Option {get;private set;}
        public bool Optional=>Reading!=Passage.License && Option!=0;
        public int Options=>Reading==Passage.License?3:
            Reading==Passage.Quartz || Reading==Passage.Cooling && Profile.RecorderSaved?2:1;
        public Activity Scheduled=>Option==0?CampaignRoute.Flight(Reading):
            Reading==Passage.License?Option==1?Activity.Racing:Activity.Deathmatch:
            Reading==Passage.Quartz?Activity.Haul:Activity.Evacuation;
        public bool FixedHull=>Scheduled==Activity.Campaign && Profile.Active ||
            Scheduled==Activity.Escort && Profile.Escort.Active;
        public int JournalHull=>FixedHull?(Scheduled==Activity.Campaign?Profile.Busy:Profile.Escort.Model):Index;
        public bool OnReturn=>Scheduled==Activity.Campaign && Profile.Returning>0;
        public bool Checkpoint=>FixedHull || Scheduled switch
        {
            Activity.Silence=>Profile.QuietRecord==1,
            Activity.Prism=>Profile.ChoirMask!=0,
            Activity.Resonance=>Profile.BoreMask!=0,
            >=Activity.ReturnFlight and <=Activity.Reunion=>Profile.ChapterPoint>0,
            _=>false
        };
        public void OpenChronicle()
        {
            if(Mode!=ScreenMode.Bay || Inspect || Room!=null)return;
            Mode=ScreenMode.Chronicle;drag=false;MessageTime=0;Option=0;
            Reading=NextPassage;
            if(Scheduled==Activity.Campaign && !Profile.Active && Profile.Integrity(Index)==0)Index=Profile.Home;
            if(!SettingsSaved)Notice("Рекорд и настройки не записаны. Проверьте место на диске.");
            else if(Profile.Fault || Profile.Atlas.WriteError)Notice("Проверьте файлы профиля. Не все данные доступны.");
        }
        public void ReadPage(Passage part)
        {
            if(part<0 || part>NextPassage || part==Reading)return;
            Reading=part;Option=0;
        }
        public void ChangeOption()
        {
            if(CurrentPage)Option=(Option+1)%Options;
        }
        public void SelectHull(int sign)
        {
            if(!CurrentPage || FixedHull)return;
            Index=(Index+Hull.All.Length+sign)%Hull.All.Length;
            Angle=-151;Pitch=-23;Zoom=1;reserved=0;
        }
        void ReadChronicle(Frame f)
        {
            if(f.Back || f.Chronicle)Mode=ScreenMode.Bay;
            else if(f.Camera)SwitchWorld();
            else if(f.Action)Proceed();
            else if(f.Previous || f.Wheel>0)ReadPage(Reading-1);
            else if(f.Next || f.Wheel<0)ReadPage(Reading+1);
            else if(f.Tab)ChangeOption();
            else if(f.Left || f.Right)SelectHull(f.Left?-1:1);
            else if(f.Click)Interface.Draw(this,null);
        }
        public void Proceed()
        {
            if(Mode!=ScreenMode.Chronicle)return;
            if(!CurrentPage){ReadPage(NextPassage);return;}
            if(Profile.Fault){Notice(Profile.Status);return;}
            var mission=Scheduled;
            if(mission==Activity.Campaign && Profile.Integrity(JournalHull)==0)
            {Notice("Корпус потерян. Смените корабль или отремонтируйте его в ангаре.");return;}
            if(mission==Activity.Racing)Rift=Option==1;
            if(mission==Activity.Explore)Landscape=Region.Sector;
            Choose(mission);
            if(Choice!=mission)return;
            Guided=mission!=Activity.Explore;
            Launch();
            if(!InFlight)Guided=false;
        }

        public bool ReportToBay=>Game.Escorting || Game.Kind==Activity.Campaign ||
            Game.State==Phase.Won && (Game.Trial || Game.Cooling || Game.Listening || Game.Prism || Game.Silent || Game.Story);
        public bool TurnPage=>Guided && (Game.State==Phase.Won || ReportToBay);
        public void ReportAction()
        {
            if(Mode!=ScreenMode.Report || Room!=null)return;
            if(TurnPage)
            {
                bool missing=Game.State==Phase.Won && !Optional && NextPassage==Reading;
                Dock();
                OpenChronicle();
                if(missing)Notice("Нет подтверждения записи. Проверьте место на диске.");
            }
            else if(ReportToBay)Dock();
            else Launch(); // Includes the in-memory retry at the sunstone.
        }

        // A second pilot has a separate settings file, continuity, atlas and backups.
        // Keep the original paths unchanged. Only an explicit switch writes the selector.
        string SecondFile=>Path.Combine(Path.GetDirectoryName(primary),"World2",Path.GetFileName(primary));
        void LoadWorld(int? identity)
        {
            try
            {
                if(CanSwitchWorld && File.Exists(primary+".world"))
                    SecondWorld=File.ReadAllText(primary+".world")=="2";
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {Notice("Не удалось прочитать выбор мира");}
            LoadPilot(SecondWorld?SecondFile:primary,identity);
        }
        public void SwitchWorld()
        {
            if(!CanSwitchWorld || Mode!=ScreenMode.Chronicle || Game!=null)return;
            Save();
            if(!SettingsSaved){Notice("Не удалось сохранить настройки. Проверьте место на диске.");return;}
            try
            {
                string target=primary+".world";
                File.WriteAllText(target+".next",SecondWorld?"1":"2");
                if(File.Exists(target))File.Replace(target+".next",target,null);
                else File.Move(target+".next",target);
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {Notice("Не удалось сменить мир. Проверьте свободное место.");return;}
            SecondWorld=!SecondWorld;
            Choice=Activity.Racing;Landscape=Region.Sector;Rift=lowerShaft=planCold=false;
            Index=Record=reserved=firstChoir=0;tuned=-1;
            SiteId=JobId=Socket=ToolId=Page=0;
            LoadPilot(SecondWorld?SecondFile:primary,null);
            Mode=ScreenMode.Bay;
            OpenChronicle();
        }
    }
}

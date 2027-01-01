using System;

namespace Deathsend
{
    // The journal is a projection of actual objectives, never a second unlock counter.
    public enum Passage
    {
        License, Drive, Portal, Genesis, Lift, Quartz, Escort,
        Shift, Cooling, Meltdown, Echo, Iris, Silence,
        Archive, Duet, Furnace, Architect, Mirror, Fracture,
        Wake, Origin, Council, Epilogue
    }

    public static class CampaignRoute
    {
        public const int Length=(int)Passage.Epilogue;
        public static Activity Flight(Passage part)=>part switch
        {
            Passage.License=>Activity.Racing,
            Passage.Drive or Passage.Portal or Passage.Genesis or Passage.Lift or Passage.Quartz=>Activity.Campaign,
            Passage.Escort=>Activity.Escort,
            Passage.Shift=>Activity.Shift,
            Passage.Cooling=>Activity.Cooling,
            Passage.Meltdown=>Activity.Meltdown,
            Passage.Echo=>Activity.Resonance,
            Passage.Iris=>Activity.Prism,
            Passage.Silence=>Activity.Silence,
            Passage.Archive=>Activity.ReturnFlight,
            Passage.Duet=>Activity.SecondVoice,
            Passage.Furnace=>Activity.Furnace,
            Passage.Architect=>Activity.Architect,
            Passage.Mirror=>Activity.Reflection,
            Passage.Fracture=>Activity.Fracture,
            Passage.Wake=>Activity.SolarWake,
            Passage.Origin=>Activity.OriginMind,
            Passage.Council=>Activity.Reunion,
            Passage.Epilogue=>Activity.Explore,
            _=>throw new ArgumentOutOfRangeException(nameof(part))
        };

        public static Passage Next(Continuity p,int meltdownBest)
        {
            if(!p.Unlocked)return Passage.License;
            // Deliver pays before touchdown. An active paid ship still has to reach dock.
            int landed=p.Completed-(p.Returning>0?1:0);
            if(landed<1)return Passage.Drive;
            if(landed<2)return Passage.Portal;
            if(landed<3)return Passage.Genesis;
            if(!p.Lift || p.Returning>0 && p.Survey)return Passage.Lift;
            if(landed<5)return Passage.Quartz;
            if(!p.EscortPaid)return Passage.Escort;
            if(!p.ShiftCleared)return Passage.Shift;
            if(p.Power==GridPower.Off)return Passage.Cooling;
            if(meltdownBest<=0)return Passage.Meltdown;
            if(!p.ContactLogged)return Passage.Echo;
            if(!p.IrisCleared)return Passage.Iris;
            if(!p.HasParcel)return Passage.Silence;
            if(p.Chapters<6)return Passage.Archive+p.Chapters;
            if(!p.Atlas.SunstoneSaved)return Passage.Wake;
            if(p.Chapters==6)return Passage.Origin;
            return p.Future==Ending.None?Passage.Council:Passage.Epilogue;
        }
    }
}

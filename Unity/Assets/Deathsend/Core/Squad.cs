using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        const float RadioRange=205;
        const int RadioPause=480;
        Intercept planner;
        Target leader,support;
        int nextCall,flashUntil;
        public int Calls {get;private set;}
        public int Ambushes {get;private set;}
        public bool RadioFlash=>Ticks<flashUntil;
        public bool Crossfire=>support!=null && support.Alive && support.Guard.Breaking;
        public Target Wing=>support!=null && support.Alive && support.Guard.OnDuty?support:null;
        public Target Scout=>leader!=null && leader.Alive && RadioFlash?leader:null;
        internal Sighting LastReport {get;private set;}

        void ResetRadio()
        {
            foreach(var t in Targets)t.Guard?.StandDown();
            planner=null;
            leader=support=null;
            nextCall=flashUntil=0;
            LastReport=default;
        }

        internal void Report(Target source,Sighting report)
        {
            if(Ticks<nextCall || Wing!=null || Crossfire || !source.Alive)return;
            planner??=new Intercept();
            planner.Predict(Map,report);
            float best=float.PositiveInfinity;
            Post choice=default;
            Target selected=null,backup=null;
            float backupCost=float.PositiveInfinity;
            foreach(var t in Targets)
            {
                if(t==source || !t.Alive || t.Guard==null || !t.Guard.Available)continue;
                float distance=Distance(report.Sender,t.Pos);
                if(distance>RadioRange)continue;

                // A turret can cover the reported approach, but never leaves its post.
                bool turret=t.Guard.Role==GuardRole.Warden;
                float cost=Distance(t.Pos,report.Point)+(turret?55:0);
                if(cost<backupCost && cost<192)
                {backupCost=cost;backup=t;}
                if(turret)continue;
                for(int i=0;i<planner.Count;i++)
                {
                    var option=planner[i];
                    float eta=planner.Arrival(Map,t.Pos,option,t.Guard.RunSpeed);
                    // Reject late arrivals instead of teleporting or boosting a slow guard.
                    if(eta+.18f>option.Seconds)continue;
                    float score=eta+(t.Guard.Role==GuardRole.Flanker?0:.4f);
                    if(score>=best)continue;
                    best=score;choice=option;selected=t;
                }
            }
            bool cut=selected!=null;
            selected??=backup;
            if(selected==null)return;
            // One reserved wing per local alarm. Receiving or acting on it never rebroadcasts it.
            leader=source;support=selected;LastReport=report;
            support.Guard.Respond(report,cut,choice);
            Calls++;nextCall=Ticks+RadioPause;flashUntil=Ticks+215;
            Audio?.Invoke(Cue.Radio);
        }

        internal void Spring(Target guard)
        {
            if(support==guard)Ambushes++;
        }
    }

    public sealed partial class Guard
    {
        int reportAt,dutyUntil,breakUntil;
        Post post;
        Vector3 reported;
        public bool OnDuty=>dutyUntil>0;
        public bool Breaking=>breakUntil>clock;
        public bool Cutting=>State==Posture.Intercept || State==Posture.Ambush;
        internal bool Available=>!contact && !OnDuty && (State==Posture.Watch || State==Posture.Patrol || State==Posture.Return);
        internal float RunSpeed=>Hunter?36:29;
        internal Post Assigned=>post;

        internal void Respond(Sighting report,bool cut,Post assignment)
        {
            reportAt=0;
            post=assignment;reported=report.Point;
            State=!Mobile?Posture.Cover:cut?Posture.Intercept:Posture.Assist;
            dutyUntil=report.Tick+(cut?(int)(120*Min(8,assignment.Seconds+3.25f)):540);
        }

        internal void StandDown()
        {
            if(OnDuty)State=Mobile?Posture.Return:Posture.Watch;
            dutyUntil=breakUntil=reportAt=0;
        }

        void Reveal(Sortie s,Target t)
        {
            breakUntil=s.Ticks+152;
            s.Spring(t);
        }

        bool FollowOrder(Sortie s,Target t)
        {
            if(clock>=dutyUntil)
            {
                StandDown();
                return false;
            }
            if(State==Posture.Cover)
            {
                look=Unit(reported-t.Pos);
                return true;
            }
            var goal=Cutting?post.Hide:reported;
            if(Distance(t.Pos,goal)>3)
                Navigate(s,t,goal,RunSpeed);
            else
            {
                desired=Vector3.Zero;
                if(Cutting)
                {
                    State=Posture.Ambush;
                    look=Unit(post.Exit-t.Pos);
                }
                else look=Rot(Y,clock*1.7f).Apply(Z);
            }
            return true;
        }
    }
}

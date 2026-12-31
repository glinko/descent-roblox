using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public enum GuardRole { Hunter, Flanker, Warden }
    public enum Posture { Patrol, Alert, Chase, Attack, Search, Return, Watch, Intercept, Ambush, Assist, Cover }

    public sealed partial class Guard
    {
        const float Dt=Sortie.StepSeconds;
        const int ScanInterval=10, Memory=720, Sweep=205, Windup=95;
        public readonly GuardRole Role;
        public Posture State {get;private set;}
        public Vector3 Heading {get;private set;}
        public Vector3 Sight {get;private set;}
        public float Charge=>charging?Sat(1-(fireAt-clock)/(float)Windup):0;
        public bool Aiming=>charging;
        public bool Engaged=>contact && State!=Posture.Alert;
        public int Fired {get;private set;}
        public int Legs {get;private set;}

        readonly Vector3[] circuit;
        readonly Level.Navigator field;
        readonly int offset;
        Vector3 velocity,desired,look,last,side;
        int clock,known,lostAt,sweepUntil,ready,fireAt,burst,changeAt;
        bool contact,charging,wing;
        int distractedUntil;
        public bool OnCourier=>contact && wing;
        Vector3 Tracked(Sortie s)=>wing?s.Courier:s.P.Pos;
        Vector3 Motion(Sortie s)=>wing?s.CourierVelocity:s.P.Velocity;
        void SwitchTrack(bool courier)
        {
            if(wing==courier)return;
            wing=courier;
            contact=charging=false;burst=0;reportAt=0;
        }
        bool Mobile=>Role!=GuardRole.Warden;
        bool Hunter=>Role==GuardRole.Hunter;
        float WeaponRange=>Mobile?Hunter?64:84:116;

        internal Guard(GuardRole role,int index,Vector3 home,Vector3[] patrol)
        {
            Role=role; offset=index*43;
            State=Mobile?Posture.Patrol:Posture.Watch;
            if(Mobile)
            {
                if(patrol.Length==0)throw new ArgumentException("Missing patrol");
                field=new Level.Navigator();
                circuit=new Vector3[patrol.Length+1];
                patrol.CopyTo(circuit,0);
                circuit[patrol.Length]=home;
            }
            Heading=look=Mobile?Unit(patrol[0]-home):-Z;
        }

        internal void Hit(Sortie s,Target t)
        {
            s.WakePatrol(false);
            if(s.Escorting)
            {
                distractedUntil=s.Ticks+360;
                if(!s.Hidden && s.Map.Visible(t.Pos,s.P.Pos))SwitchTrack(false);
            }
            if(!contact && !s.Hidden && s.Map.Visible(t.Pos,s.P.Pos))
            {
                Acquire(s,t);
            }
        }

        void Acquire(Sortie s,Target t)
        {
            if(!contact)
            {
                bool pounce=State==Posture.Ambush;
                bool support=OnDuty;
                if(pounce)Reveal(s,t);
                ready=s.Ticks+(support?62:State==Posture.Chase || State==Posture.Search ? 42 : 78+offset%21);
                if(!support)reportAt=s.Ticks+30;
                dutyUntil=0;
                fireAt=Math.Max(fireAt,ready);
                changeAt=0;
            }
            contact=true;
            known=s.Ticks; last=Tracked(s);
            look=Unit(last-t.Pos);
            float range=Distance(t.Pos,last);
            State=s.Ticks<ready?Posture.Alert:Mobile && range>(Hunter?37:55)?Posture.Chase:Posture.Attack;
            if(!Mobile)return;
            if(s.Ticks<breakUntil)
            {
                // Break cover towards the mouth while crossing the pilot's aim.
                Navigate(s,t,post.Exit+(post.Hide-post.Exit)*.24f,24);
                look=Unit(last-t.Pos);
                return;
            }

            // A visible gap at a corner may still be too narrow for the hull.
            if(range>5 && !s.Map.ClearLine(t.Pos,last))
            {
                Navigate(s,t,last,Hunter?31:24);
                return;
            }
            float closing=Hunter?36:28;
            desired=look*Clamp((range-(Hunter?20:37))*2,-15,closing);
            if(!Hunter && range<64)
            {
                Vector3 lateral=Unit(side-look*Vector3.Dot(look,side));
                if(clock>=changeAt || lateral==Vector3.Zero || !s.Map.ClearLine(t.Pos,t.Pos+lateral*6))
                {
                    // Score perpendicular lanes by hull clearance. Vertical lanes work in shafts too.
                    Vector3 right=Unit(Vector3.Cross(look,Abs(look.Y)>.86f?X:Y));
                    Vector3 up=Vector3.Cross(right,look);
                    float best=0;
                    Vector3 choice=Vector3.Zero;
                    for(int i=0;i<8;i++)
                    {
                        float angle=(i+offset%8)*PI*.25f;
                        Vector3 lane=right*Cos(angle)+up*Sin(angle);
                        float space=s.Map.Ray(t.Pos,lane,25)-t.Radius;
                        float score=space-8*Vector3.Dot(side,lane);
                        if(space>5 && score>best && s.Map.ClearLine(t.Pos,t.Pos+lane*5))
                        {best=score;choice=lane;}
                    }
                    lateral=side=choice;
                    changeAt=clock+148+offset%45;
                }
                desired+=lateral*13;
            }
        }

        static float Clamp(float f,float low,float high)=>Max(low,Min(high,f));

        void Navigate(Sortie s,Target t,Vector3 goal,float speed)
        {
            var point=s.Map.ClearLine(t.Pos,goal)?goal:s.Map.Guide(t.Pos,goal,field);
            var delta=point-t.Pos;
            desired=Limit(delta*4,speed);
            if(!contact && delta.LengthSquared()>.1f)look=Unit(delta);
        }

        void Investigate(Sortie s,Target t,Wake wake)
        {
            if(contact)
            {
                contact=false; charging=false; burst=0; reportAt=0; breakUntil=0;
                lostAt=clock; State=Mobile?Posture.Chase:Posture.Watch;
            }
            if(Mobile && s.DecoyLive && Distance(t.Pos,s.DecoyPoint)<104 && s.Map.Visible(t.Pos,s.DecoyPoint) && !s.Map.Visible(t.Pos,s.P.Pos))
            {
                StandDown();
                State=Posture.Chase;
                known=lostAt=clock;
                last=s.DecoyPoint;
                s.Followed();
                Navigate(s,t,last,RunSpeed);
                return;
            }
            if(OnDuty && FollowOrder(s,t))return;
            if(!Mobile)
            {
                look=Rot(Y,clock*.24f+offset).Apply(Z);
                return;
            }

            if(State==Posture.Chase || State==Posture.Search)
            {
                if(clock-lostAt<Memory)
                {
                    if(wake.Track(s.Map,t.Pos,clock,ref known,ref last))State=Posture.Chase;
                    if(State==Posture.Chase && Distance(t.Pos,last)>4)
                    {
                        Navigate(s,t,last,Hunter?36:29);
                        return;
                    }
                    if(State!=Posture.Search){State=Posture.Search;sweepUntil=clock+Sweep;}
                    if(clock<sweepUntil)
                    {
                        desired=Vector3.Zero;
                        look=Rot(Y,(clock-sweepUntil)*1.74f).Apply(Z);
                        return;
                    }
                }
                State=Posture.Return;
            }
            var next=circuit[Legs%circuit.Length];
            if(Distance(t.Pos,next)<6)
            {
                State=Posture.Patrol;
                next=circuit[++Legs%circuit.Length];
            }
            Navigate(s,t,next,State==Posture.Return?22:Hunter?14:12);
        }

        void Weapon(Sortie s,Target t)
        {
            if(!contact || s.Hidden && !wing)return;
            var delta=Tracked(s)-t.Pos;
            float range=delta.Length();
            // Tracking has a wider range than firing. Never bank a charge out of range.
            if(range>WeaponRange || range<.01f)
            {
                charging=false;
                burst=0;
                return;
            }
            if(clock<ready || clock<fireAt || !s.Map.Visible(t.Pos,Tracked(s)))return;
            if(!Mobile && !charging)
            {
                Sight=Unit(delta+Limit(Motion(s)*.19f,7));
                charging=true; fireAt=clock+Windup; return;
            }
            Vector3 dir=Mobile?Unit(delta+Motion(s)*Min(range/55,Hunter?.14f:.23f)):Sight;
            float speed=Mobile?Hunter?47:51:68;
            if(s.Map.Ray(t.Pos,dir,range)>=range-Pilot.Radius)
            {
                s.Shots.Add(new Projectile{Pos=t.Pos,Velocity=dir*speed,Source=Role,Damage=Mobile?Hunter?7:5:20});
                Fired++;
            }
            charging=false;
            if(Mobile && ++burst<(Hunter?2:3))
                fireAt=clock+(Hunter?21:29);
            else
            {
                burst=0;
                fireAt=clock+(Mobile?Hunter?221:269:192);
            }
        }

        internal void Step(Sortie s,Target t,Wake wake)
        {
            clock=s.Ticks;
            // Stagger sensors/steering at 12 Hz. Motion, windup cancellation and fire use 120 Hz.
            if((clock+offset)%ScanInterval==0 || (contact && charging &&
                !s.Map.Visible(t.Pos,Tracked(s))))
            {
                float range=contact?126:Mobile?104:116;
                float distance=Distance(s.P.Pos,t.Pos);
                bool pilot=!s.Hidden && distance<range && s.Map.Visible(t.Pos,s.P.Pos);
                bool courier=false;
                if(s.Escorting)
                {
                    // Cover the freighter by getting between it and the guard, or
                    // draw its fire for three seconds. Occluded targets stay hidden.
                    float gap=Distance(s.Courier,t.Pos);
                    courier=gap<range && (!pilot || (clock>=distractedUntil && distance>36 &&
                        gap+(wing?0:9)<distance)) && s.Map.Visible(t.Pos,s.Courier);
                    if(pilot || courier)SwitchTrack(courier);
                }
                if(pilot || courier)
                {
                    Acquire(s,t);
                    if(reportAt>0 && clock>=reportAt)
                    {
                        s.Report(t,new Sighting(last,Motion(s),t.Pos,clock));
                        reportAt=0;
                    }
                }
                else Investigate(s,t,wake);
            }
            if(Mobile)
            {
                Vector3 avoid=Vector3.Zero;
                foreach(var other in s.Targets)
                {
                    if(other==t || !other.Alive || other.Type==Actor.Core)continue;
                    var away=t.Pos-other.Pos;
                    float space=t.Radius+other.Radius+1;
                    if(away.LengthSquared()<space*space)avoid+=Unit(away)*(space-away.Length())*4;
                }
                velocity+=Limit(desired+avoid-velocity,128*Dt);
                s.Map.Move(ref t.Pos,ref velocity,t.Radius,Dt*s.Gravity(t.Pos));
            }
            Weapon(s,t);
            Vector3 direction=charging?Sight:look;
            if(direction!=Vector3.Zero)
            {
                if(Vector3.Dot(Heading,direction)<-.995f)Heading=Rot(Abs(Heading.Y)>.9f?X:Y,9).Apply(Heading);
                Heading=Unit(Vector3.Lerp(Heading,direction,.108f));
            }
        }
    }
}

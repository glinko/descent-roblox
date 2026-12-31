using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        public Target Regent {get;private set;}
        public int AttackClock {get;private set;}
        public int Reflectors {get;private set;}
        public bool Frenzy=>Regent!=null && Regent.Hp<=Regent.MaxHp*.5f;
        public int HeartPhase=>Regent==null?0:Reflectors>0?1:Frenzy?3:2;
        public int Windup=>Regent==null?Choir==0?94:107:Frenzy?78:119;
        public int WindDown=>Regent==null?Choir==0?183:161:Frenzy?104:207;
        public bool Warning=>InCombat && AttackClock>0 && AttackClock<=Windup;
        public bool Ramming=>Guardian?.Type==Actor.Reaper && AttackClock>Windup && AttackClock<Windup+109;
        public float Wind=>Warning?AttackClock/(float)Windup:0;
        public Vector3 Mark {get;private set;}
        public Vector3 OriginShot {get;private set;}
        public Vector3 StrikeAxis {get;private set;}
        public bool Protected(Target t)=>t.Type==Actor.Regent && Reflectors>0;
        int extra;
        bool collided;
        float spin;
        void CrownRegent()
        {
            lastPilot=P.Pos;
            Regent=new Target(Actor.Regent,Level.Sanctum+Z*9,1400,12);
            Targets.Add(Regent);
            for(int i=0;i<3;i++)
                Targets.Add(new Target(Actor.Mirror,MirrorAt(i),175,4.3f));
            Reflectors=3;AttackClock=-90;WaveCount=0;
            Audio?.Invoke(Cue.Answer);Say("Три зеркала питают панцирь");
            Hint=Map.Guide(P.Pos,Goal);
        }
        Vector3 lastPilot;
        Vector3 MirrorAt(int i)
        {
            float angle=spin+i*2*PI/3;
            return Regent.Pos+24*(X*Cos(angle)+Y*Sin(angle))-Z*(6+4*Sin(angle*2));
        }
        void IrisHit(Target t,float previous)
        {
            if(t.Type==Actor.Mirror && !t.Alive)
            {
                if(--Reflectors==0)
                {
                    AttackClock=-114;extra=0;
                    Burst(Regent.Pos,0x88e6ff,84,52);
                    Say("Панцирь рассыпался. Огонь!");
                    Audio?.Invoke(Cue.Answer);
                }
            }
            if(t.Type==Actor.Regent && Frenzy && previous>t.MaxHp*.5f)
            {
                AttackClock=-48;extra=0;
                Say("Матка перешла в ярость");
                Audio?.Invoke(Cue.Answer);
            }
            if(!t.Alive && t.Type!=Actor.Mirror)
            {
                AttackClock=0;extra=0;
                // Delay projectile cleanup until the backwards projectile loop ends.
                Audio?.Invoke(Cue.Hull);
            }
        }
        void StepIris()
        {
            if(!InCombat || IrisWriteFailed)return;
            var body=Regent??Guardian;
            if(!body.Alive)return;
            if(Regent!=null)
            {
                // Keep the living heart solid, including a Blink that would cross it.
                float shell=Regent.Radius+Pilot.Radius+1;
                var from=lastPilot-Regent.Pos;
                var step=P.Pos-lastPilot;
                float contact=Hit(lastPilot,Unit(step),Regent.Pos,shell);
                if(from.LengthSquared()>=shell*shell && contact<step.Length())
                    P.Pos=lastPilot+Unit(step)*Max(0,contact-.002f);
                var outward=P.Pos-Regent.Pos;
                if(outward.LengthSquared()<(shell+.004f)*(shell+.004f))
                {
                    var n=outward==Vector3.Zero?-Z:Unit(outward);
                    P.Pos=Regent.Pos+n*(shell+.005f);
                    P.Velocity-=n*Min(0,Vector3.Dot(n,P.Velocity));
                }
                lastPilot=P.Pos;
                spin+=StepSeconds*.38f;
                for(int j=0;j<3;j++)Targets[j+1].Pos=MirrorAt(j);
            }
            bool ram=body.Type==Actor.Reaper;
            if(!Ramming && (Hidden || !Map.Visible(P.Pos,body.Pos) || Distance(body.Pos,P.Pos)>115))
            {AttackClock=-30;extra=0;return;}
            if(++AttackClock<=0)
            {
                if(Regent==null)
                {
                    var home=Level.Choirs[Choir];
                    var goal=home+(ram?new Vector3(Cos(Time)*15,13*Sin(Time*2),8):
                        new Vector3(Cos(Time)*25,Sin(Time*.84f)*20,16*Sin(Time)));
                    var drift=Limit(2*(goal-body.Pos),ram?27:20);
                    Map.Move(ref body.Pos,ref drift,body.Radius,StepSeconds*Gravity(body.Pos));
                }
                return;
            }
            if(AttackClock==1)
            {
                bool lure=DecoyLive && Map.Visible(body.Pos,DecoyPoint);
                Mark=lure?DecoyPoint:P.Pos;
                if(lure)Followed();
                OriginShot=body.Pos;
                StrikeAxis=Unit(Mark-body.Pos);
                if(StrikeAxis==Vector3.Zero)StrikeAxis=-Z;
                collided=false;
                Audio?.Invoke(Cue.Radio);
            }
            if(AttackClock==Windup+1)
            {
                WaveCount++;
                Audio?.Invoke(Cue.Hull);
                if(!ram)
                {
                    FirePattern(body,false);
                    if(Frenzy)extra=35;
                }
            }
            else if(extra>0 && --extra==0)FirePattern(body,true);
            if(Ramming)
            {
                var velocity=StrikeAxis*86;
                Map.Move(ref body.Pos,ref velocity,body.Radius,StepSeconds*Gravity(body.Pos));
                if(!collided && Distance(body.Pos,P.Pos)<Pilot.Radius+body.Radius && Map.Visible(body.Pos,P.Pos))
                {
                    collided=true;
                    HurtPilot(31,P.Pos);
                }
            }
            if(AttackClock>=Windup+(ram?109:Frenzy?54:14))AttackClock=-WindDown;
        }
        // Weaver stitches two perpendicular lanes. The boss adds an outer wreath,
        // then rotates and contracts it on the second beat of its last phase.
        void FirePattern(Target source,bool second)
        {
            int rays=Regent==null?4:Reflectors>0?5:8;
            float ring=Regent==null?10:Reflectors>0?9:second?8:16;
            Vector3 normal=StrikeAxis;
            Vector3 u=Unit(Vector3.Cross(normal,Abs(normal.Y)>.92f?X:Y)),v=Vector3.Cross(normal,u);
            void Dart(Vector3 goal)
            {
                var heading=Unit(goal-source.Pos);
                Shots.Add(new Projectile{Pos=source.Pos,Velocity=(heading==Vector3.Zero?normal:heading)*(Frenzy?92:73),
                    Source=GuardRole.Warden,Damage=Regent==null?13:17});
            }
            Dart(Mark);
            for(int k=0;k<rays;k++)
            {
                float a=2*PI*k/rays+WaveCount*.48f+(second?.39f:0);
                Dart(Mark+(u*Cos(a)+v*Sin(a))*ring);
            }
        }
    }
}

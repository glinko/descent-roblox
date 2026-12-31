using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        // One repeating gesture: follow the pilot's strafe in reverse, freeze
        // the three bearings, discharge and expose the resonator while venting.
        public const int MarkAt=145, ReleaseAt=232, CloseAt=373, CycleTicks=410;
        public int Beat {get;private set;}
        public int VolleyCount {get;private set;}
        public bool Charging=>Beat>=MarkAt && Beat<ReleaseAt;
        public bool CoreOpen=>Beat>=ReleaseAt && Beat<CloseAt;
        public Vector3 Bearing {get;private set;}
        public Vector3 FanAxis {get;private set;}
        public Vector3 BoltRay(int lane)=>Unit(Bearing+FanAxis*(lane*.22f));
        public float Petals=>Sat(Min(Beat-ReleaseAt+18,CloseAt-Beat+12)/18f);
        public bool BehindStone=>FoundSignal && !Map.Visible(P.Pos,Listener.Pos);
        float bearingAngle;
        Vector3 drift;
        void WakeListener()
        {
            var spawn=Well+Z*29+Y*4;
            Listener=new Target(Actor.Listener,spawn,490,5.1f);
            Targets.Add(Listener);
            Burst(spawn,0xeba6ff,52,18);
            Audio?.Invoke(Cue.Answer);
            Say("Кто-то повторяет ваши манёвры");
            Hint=Map.Guide(P.Pos,spawn);
        }
        void StepListener()
        {
            if(!FoundSignal || !Listener.Alive)return;
            var body=Listener;
            if(Hidden || BehindStone || Distance(P.Pos,body.Pos)>105){Beat=0;return;}
            if(++Beat==CycleTicks) Beat=0;
            if(Beat<MarkAt)
            {
                var aim=DecoyLive?DecoyPoint:P.Pos;
                var offset=Limit((aim-Well)*.64f+P.Velocity*.41f,12);
                bearingAngle+=StepSeconds*.9f;
                var hover=Well+Z*27+X*(Sin(bearingAngle)*10)+Y*(Cos(bearingAngle*1.7f)*8)-offset;
                if(Distance(hover,aim)<17)hover=Well-Z*26;
                drift=Limit((hover-body.Pos)*2.6f,18);
                Map.Move(ref body.Pos,ref drift,body.Radius,StepSeconds*Gravity(body.Pos));
                return;
            }
            if(Beat==MarkAt)
            {
                if(DecoyLive)Followed();
                Bearing=Unit((DecoyLive?DecoyPoint:P.Pos)-body.Pos);
                if(Bearing==Vector3.Zero)Bearing=-Z;
                var side=Unit(Vector3.Cross(Abs(Bearing.Y)>.9f?X:Y,Bearing));
                FanAxis=Rot(Bearing,(VolleyCount%3)*60).Apply(side);
                Audio?.Invoke(Cue.Answer);
            }
            if(Beat!=ReleaseAt)return;
            VolleyCount++;
            for(int lane=-1;lane<=1;lane++)
                Shots.Add(new Projectile{Pos=body.Pos,Velocity=BoltRay(lane)*73,Damage=18});
            Burst(body.Pos,0xff67aa,17,10);
            Audio?.Invoke(Cue.Hull);
        }
    }
}

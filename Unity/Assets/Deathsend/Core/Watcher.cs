using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;
namespace Deathsend
{
    public sealed partial class Sortie
    {
        public Target Watch {get;private set;}
        public bool Tracking=>Watch?.Alive==true && watchUntil>Ticks;
        public Vector3 LastSound {get;private set;}
        public bool WatchCharging=>Watch?.Alive==true && windup>0;
        public float WatchCharge=>windup/96f;
        public Vector3 WatchRay {get;private set;}
        public int WatchShots {get;private set;}
        int watchUntil,windup,recover,heard;
        void StepWatcher()
        {
            if(Watch?.Alive!=true)return;
            var drone=Watch;
            // The guard hears the travelling wave, not the button. It hunts the last
            // source on the bridge and cannot see a pilot behind the shaft walls.
            if(Pulses!=heard && InSound(drone.Pos))
            {
                heard=Pulses;
                if(Buoy.Z>=-45 && Buoy.Z<276 && Buoy.Y> -35)
                {
                    watchUntil=Ticks+860;LastSound=Buoy;
                    Audio?.Invoke(Cue.Radio);
                }
            }
            if(Using(Ability.Radar) && ActiveLeft==Spec.Duration && Distance(Emission,drone.Pos)<SonarRange)
            {
                watchUntil=Ticks+720;LastSound=Emission;
            }
            if(Scanning && Working(Tool.Echo)==840 && Mapped(drone.Pos)){watchUntil=Ticks+720;LastSound=EchoCenter;}
            bool visible=!Hidden && P.Pos.Z>=-34 && P.Pos.Z<270 && P.Pos.Y> -31 && Distance(P.Pos,drone.Pos)<88 && Map.Visible(drone.Pos,P.Pos);
            if(windup>0)
            {
                if(++windup>=96)
                {
                    windup=0;recover=120;WatchShots++;
                    Shots.Add(new Projectile{Pos=drone.Pos,Velocity=WatchRay*87,Source=GuardRole.Warden,Damage=24});
                    Audio?.Invoke(Cue.Hull);
                }
                return;
            }
            bool lure=DecoyLive && Map.Visible(drone.Pos,DecoyPoint) && Distance(drone.Pos,DecoyPoint)<90;
            if(recover>0)recover--;
            else if(visible || lure)
            {
                if(lure)Followed();
                WatchRay=Unit((lure?DecoyPoint:P.Pos)-drone.Pos);
                if(WatchRay==Vector3.Zero)WatchRay=-Z;
                windup=1;Audio?.Invoke(Cue.Radio);return;
            }
            var goal=Tracking?Z*Math.Clamp(LastSound.Z,0,234):drone.Home+Z*(Sin(Time*.54f)*38);
            var velocity=Limit((goal+X*(3*Sin(Time*1.25f))+Y*(3*Cos(Time)) - drone.Pos)*2,Tracking?36:17);
            Map.Move(ref drone.Pos,ref velocity,drone.Radius,StepSeconds*Gravity(drone.Pos));
        }
    }
}

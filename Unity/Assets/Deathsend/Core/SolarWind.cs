using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    // World-space cross sections shared by the field, cockpit, chart and aurora mesh.
    // The straight end sections are capsules, keeping both caps closed in six axes.
    public static class SolarWind
    {
        public const float FlowStart=205,FlowEnd=685,OrbitRadius=234;
        public static float Start(bool raid)=>raid?110:-23;
        public static float End(bool raid)=>raid?818:124;
        public static float Radius(bool raid,float z)
        {
            if(!raid)return OrbitRadius;
            return 77+51*Sat((z-548)/121)+15*Sat((301-z)/96);
        }
        public static float Bend(float z)
        {
            float s=Sin(PI*Sat((z-FlowStart)/(FlowEnd-FlowStart)));
            return s*s;
        }
        public static Vector3 Spine(bool raid,float z,float t)
        {
            if(!raid)return Z*z;
            float k=Bend(z);
            return new Vector3(k*(132+18*Sin(t*.53f-z*.009f)),
                k*(47*Sin((z-430)*.016f)+17*Cos(t*.62f-z*.011f)),z);
        }
        public static Vector3 Surface(bool raid,float u,float angle,float t)
        {
            float first=Start(raid),last=End(raid);
            float a=(u-.2f)/.6f;
            float z=first+Sat(a)*(last-first);
            float cap=(a-Sat(a))*PI*1.5f;
            return Spine(raid,z,t)+Radius(raid,z)*(Z*Sin(cap)+(X*Cos(angle)+Y*Sin(angle))*Cos(cap));
        }
        public static float Margin(bool raid,Vector3 p,float t,out Vector3 axis)
        {
            float z=Math.Clamp(p.Z,Start(raid),End(raid));
            axis=Spine(raid,z,t);
            return Radius(raid,z)-Distance(p,axis);
        }
    }

    public sealed partial class Sortie
    {
        public const string WindWarning="Голубой поток экранирует корабль. За кромкой радиация сожжёт корпус.";
        public const int GraceTicks=180,LethalTicks=660;
        public int Dose {get;private set;}
        public float WindMargin {get;private set;}=300;
        public Vector3 Shelter {get;private set;}
        public bool WindActive=>Orbit && (Raid || StoryPoint>0) && !BlastScene;
        public bool InRadiation=>WindActive && WindMargin<0;
        public bool RadiationLoss {get;private set;}
        public bool WindEdge=>WindActive && WindMargin<36;
        void StepWind()
        {
            if(!WindActive)return;
            bool danger=InRadiation;
            WindMargin=SolarWind.Margin(Raid,P.Pos,Time,out var axis);
            // The original sealed launch lock protrudes from the southern cap.
            if(!Raid && P.Pos.Z< -229 && Abs(P.Pos.X)<=50 && Abs(P.Pos.Y)<=50)WindMargin=90;
            if(!InRadiation)
            {
                Dose=Math.Max(0,Dose-3);
                if(danger){Audio?.Invoke(Cue.System);Hint=WindGuide(Goal);}
                return;
            }
            var outward=Unit(P.Pos-axis);
            Shelter=axis+outward*Max(0,SolarWind.Radius(Raid,axis.Z)-47);
            if(!danger || Ticks%120==0)Audio?.Invoke(Cue.Radio);
            // Magnetic drag only affects the outward component. Braking or steering
            // towards shelter remains responsive even on a fully boosted scout.
            float v=Vector3.Dot(P.Velocity,outward);
            if(v>0)P.Velocity-=outward*v*Sat((-WindMargin-6)/46);
            if(!danger || Ticks%8==0)Hint=WindGuide(Shelter);
            Dose++;
            if(Dose>GraceTicks && (Dose-GraceTicks-1)%60==0)
            {
                // Penetrating particles bypass temporary combat invulnerability.
                float hit=(P.Ship.Armor+35)*.115f;
                float shield=Min(P.Shield,hit);
                P.Shield-=shield;P.Armor=Max(0,P.Armor-hit+shield);Hurt=.23f;
                Audio?.Invoke(shield>0?Cue.Shield:Cue.Hull);
                Burst(P.Pos,0xff8b51,11,14);
            }
            if(Dose>=LethalTicks || P.Armor<=0)
            {
                RadiationLoss=true;State=Phase.Lost;P.Armor=0;P.Shield=0;
            }
        }
        internal Vector3 WindGuide(Vector3 point)
        {
            if(InRadiation)
            {
                if(Map.ClearLine(P.Pos,point))return point;
                // An obstructed radial line can occur behind a port or antenna.
                return Map.Guide(P.Pos,Cell.At(point).Center);
            }
            return Raid && Map.ClearLine(P.Pos,point)?point:Map.Guide(P.Pos,point);
        }
    }
}

using System;
using System.Numerics;
using static System.MathF;

namespace Deathsend
{
    public static class V
    {
        public static readonly Vector3 X=Vector3.UnitX, Y=Vector3.UnitY, Z=Vector3.UnitZ;
        public const float Deg=PI/180f;
        public static float Sat(float a) => Min(1,Max(0,a));
        public static Vector3 Unit(Vector3 v) => v.LengthSquared()<1e-10f ? Vector3.Zero : Vector3.Normalize(v);
        public static Vector3 Limit(Vector3 v,float max) => v.LengthSquared()>max*max ? Unit(v)*max : v;
        public static Quaternion Rot(Vector3 axis,float degrees) => Quaternion.CreateFromAxisAngle(axis,degrees*Deg);
        public static Quaternion Face(Vector3 dir)
        {
            dir=Unit(dir);
            return Quaternion.CreateFromYawPitchRoll(Atan2(dir.X,dir.Z),-Asin(Max(-1,Min(1,dir.Y))),0);
        }
        public static Vector3 Apply(this Quaternion q, Vector3 p) => Vector3.Transform(p,q);
        public static float Distance(Vector3 a,Vector3 b) => (a-b).Length();
        public static float Hit(Vector3 origin,Vector3 dir,Vector3 center,float radius)
        {
            Vector3 v=center-origin;
            float f=Vector3.Dot(dir,v), d=radius*radius-v.LengthSquared()+f*f;
            return d<0 || f+Sqrt(d)<0 ? float.PositiveInfinity : Max(0,f-Sqrt(d));
        }
        public static Vector3 Rgb(uint c) => new Vector3((c>>16)&255,(c>>8)&255,c&255)/255f;
    }

    public sealed class Hull
    {
        public readonly string Key, Name, Class;
        public readonly Ability System;
        public readonly int Speed, Agility, Armor;
        public int Hold => Armor>=150 ? 4 : Armor>=120 ? 3 : Speed>56 || Armor<80 ? 1 : 2;
        public readonly uint Tint;
        public readonly float JetWidth, Tail;
        Hull(Ability system,string key,string role,int speed,int agility,int armor,uint tint,float width,float tail)
        {
            System=system; Key=key; Name=key.Replace('_',' ').ToUpperInvariant(); Class=role;
            Speed=speed; Agility=agility; Armor=armor; Tint=tint; JetWidth=width; Tail=tail;
        }
        public static readonly Hull[] All={
            new Hull(Ability.Radar,"Striker","Перехватчик",52,145,100,0x58e6ff,1.05f,-2.25f),
            new Hull(Ability.Claws,"Brood_Talon","Штурмовик",48,138,130,0xff794d,.83f,-1.78f),
            new Hull(Ability.Surge,"Tideborne_Hunter","Разведчик",61,148,80,0x47f5d5,.57f,-1.44f),
            new Hull(Ability.Decoy,"Venom_Crest","Диверсант",55,171,75,0xbfff57,.48f,-1.24f),
            new Hull(Ability.Blink,"Aether_Sphere","Маневровый дрон",46,190,95,0xb88aff,0,-.65f),
            new Hull(Ability.Plates,"Obsidian_Warden","Тяжёлый страж",43,116,165,0xff5656,.94f,-1.9f)
        };
    }

    public struct Command
    {
        public Vector3 Move;
        public Vector2 Look; // angular displacement in radians during this step
        public WingOrder Order;
        public float Roll;
        public bool Fire, Salvo, Boost, Brake, Scan, Fix, Repair, Activate, SlotA, SlotB;
    }

    public sealed class Pilot
    {
        public const float Radius=3;
        public Hull Ship;
        public Vector3 Pos, Velocity, Angular;
        public Quaternion Rotation=Quaternion.Identity;
        public Vector3 Forward => Rotation.Apply(V.Z);
        public Vector3 Up => Rotation.Apply(V.Y);
        public Vector3 Right => Rotation.Apply(V.X);
        public float Battery=1, Shield=35, Armor;
        public bool Boosting;
        public readonly Laser Gun=new Laser();
        public int Missiles=6;
        public Pilot(Hull ship,Vector3 pos) { Ship=ship; Pos=pos; Armor=ship.Armor; }
        // Part of the integrator state, including when replaying unacknowledged input.
        internal Vector3 filtered;
        public void Step(Level level,Command input,float dt,float thrust=1)
        {
            float turn=Ship.Agility*V.Deg;
            var target=V.Limit(new Vector3(-input.Look.Y,input.Look.X,0)/dt,turn);
            filtered=Vector3.Lerp(filtered,target,1-Exp(-24*dt));
            Angular+=V.Limit(V.Limit(filtered+V.Z*(input.Roll*120*V.Deg),turn)-Angular,700*V.Deg*dt);
            float omega=Angular.Length();
            if(omega>.0001f) Rotation=Quaternion.Normalize(Rotation*Quaternion.CreateFromAxisAngle(Angular/omega,omega*dt));
            var move=input.Brake ? Vector3.Zero : V.Limit(input.Move,1);
            Boosting=input.Boost && move.LengthSquared()>.1f && Battery>(Boosting ? 0 : .15f);
            Battery=V.Sat(Battery+dt*(Boosting ? -.45f : .18f));
            var desired=Rotation.Apply(move)*(Ship.Speed*thrust*(Boosting?1.62f:1));
            bool idle=move.LengthSquared()<.01f;
            float acceleration=input.Brake ? 430 : (idle || Vector3.Dot(desired,Velocity)<0 || Boosting ? 220 : 155);
            Velocity+=V.Limit((desired-Velocity)*(idle?12:9),acceleration)*dt;
            level.Move(ref Pos,ref Velocity,Radius,dt);
        }
    }

    // Fixed 120 Hz simulation. No render-frame rounding, even for interrupted bursts.
    public sealed class Laser
    {
        public const int Damage=35, Period=12, Capacity=360, Recovery=720;
        public int LockTicks {get;private set;}
        public int HeatTicks {get;private set;}
        public float Heat => LockTicks>0 ? LockTicks/(float)Recovery : HeatTicks/(float)Capacity;
        int cooldown;
        internal int Cooldown=>cooldown;
        internal void Restore(int heat,int locked,int cooldownTicks)
        { HeatTicks=heat; LockTicks=locked; cooldown=cooldownTicks; }
        public bool Step(bool held,bool cool=true)
        {
            if(cooldown>0) cooldown--;
            if(LockTicks>0) { if(cool)LockTicks--; return false; }
            if(!held) { if(cool && HeatTicks>0) HeatTicks--; return false; }
            bool shoot=cooldown==0;
            if(shoot) cooldown=Period;
            if(++HeatTicks>=Capacity) { HeatTicks=0; LockTicks=Recovery; }
            return shoot;
        }
    }
}

using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        internal bool IsDuel=>Paired && Kind==Activity.Deathmatch;
        internal int Down,Guard,Reload;
        internal bool Fired,HasLock;
        internal Vector3 EnemyPosition;
        internal bool EnemyAlive;
        internal void SpawnDuel(Vector3 pos,Vector3 toward)
        {
            P.Pos=pos;P.Rotation=Face(toward-pos);
            P.Velocity=P.filtered=P.Angular=Vector3.Zero;
            P.Boosting=false;P.Battery=1;
            P.Gun.Restore(0,0,0);P.Armor=P.Ship.Armor;P.Shield=35;P.Missiles=6;
            Reload=Down=0;SalvoDelay=Hurt=Beam=0;Guard=DuelRound.Grace;
            Aim=Hint=toward;Fired=HasLock=false;
        }
        internal void AimDuel(Vector3 foe,bool alive)
        {
            EnemyAlive=alive;EnemyPosition=foe;
            var d=foe-P.Pos;
            float wall=Map.Ray(P.Pos,P.Forward,500);
            float contact=alive?Hit(P.Pos,P.Forward,foe,Pilot.Radius):float.PositiveInfinity;
            Aim=P.Pos+P.Forward*Min(wall,Max(.1f,contact));
            HasLock=Down==0 && alive && d.LengthSquared()<160*160 &&
                Vector3.Dot(Unit(d),P.Forward)>Cos(20*Deg) && Map.Visible(P.Pos,foe);
        }

        // This step also runs during prediction. It never awards damage, kills or spawns.
        void DuelStep(Command cmd)
        {
            Ticks++;Fired=false;
            Confirm-=StepSeconds;Beam-=StepSeconds;Hurt-=StepSeconds;ToastTime-=StepSeconds;
            for(int i=0;i<Sparks.Length;i++)
                if(Sparks[i].Life>0){Sparks[i].Life-=StepSeconds;Sparks[i].Point+=Sparks[i].Velocity*StepSeconds;}
            if(Down>0)
            {
                // Only the referee can choose a new safe position.
                if(Down>1)Down--;
                return;
            }
            if(Guard>0)Guard--;
            if(Reload>0)Reload--;
            SalvoDelay=Reload*StepSeconds;
            P.Step(Map,cmd,StepSeconds);
            AimDuel(EnemyPosition,EnemyAlive);
            Fired=P.Gun.Step(cmd.Fire);
            if(Fired)
            {
                Guard=0;Beam=.065f;LaserEnd=Aim;
                Audio?.Invoke(Cue.Laser);
            }
        }
    }

    internal sealed class DuelRound
    {
        public const int Goal=5, Grace=240, Respawn=360, Refill=240;
        public const int MaxShots=12;
        readonly Sortie[] players;
        readonly int[] damage=new int[2];
        readonly Vector3[] previous=new Vector3[2];
        readonly Vector3[] pads={Level.Dock,Level.Cave,Level.RelayA,Level.RelayB,Level.Hub};
        public readonly DuelMissile[] Shots=new DuelMissile[MaxShots];
        public int Count {get;private set;}
        public DuelRound(Sortie[] pilots){players=pilots;}

        internal static int Winner(int first,int second,int tick)
        {
            if(first<Goal && second<Goal && tick<PairMatch.Limit)return 0;
            return first==second?3:first>second?1:2;
        }
        void Return(int seat)
        {
            var rival=players[1-seat].P;
            var map=players[seat].Map;
            float best=float.MinValue;
            var chosen=Level.Hub;
            for(int j=0;j<pads.Length;j++)
            {
                var pad=pads[(j+seat)%pads.Length];
                float d=Distance(pad,rival.Pos);
                if(d<22)continue;
                // Prefer cover, with a short trip back into combat.
                float weight=(map.Visible(pad,rival.Pos)?0:200)-Abs(d-112);
                if(weight>best){best=weight;chosen=pad;}
            }
            Vector3 target=map.Guide(chosen,rival.Pos);
            if(Distance(target,chosen)<1)target=rival.Pos;
            players[seat].SpawnDuel(chosen,target);
        }
        void Attack(int seat,Command input)
        {
            var shooter=players[seat];
            var enemy=players[1-seat];
            var p=shooter.P;
            if(shooter.Down>0)return;
            shooter.AimDuel(enemy.P.Pos,enemy.Down==0);
            if(shooter.Fired)
            {
                var d=Hit(p.Pos,p.Forward,enemy.P.Pos,Pilot.Radius);
                float wall=shooter.Map.Ray(p.Pos,p.Forward,500);
                shooter.LaserEnd=shooter.Aim;
                if(enemy.Down==0 && d<wall)damage[1-seat]+=Laser.Damage;
            }
            if(!input.Salvo || !shooter.HasLock || shooter.Reload>0 || p.Missiles<3 || Count>MaxShots-3)return;
            shooter.Guard=0;p.Missiles-=3;shooter.Reload=Refill;
            for(int j=-1;j<=1;j++)
                Shots[Count++]=new DuelMissile{Owner=seat,Offset=j*PI*2/3,Position=p.Pos,
                    Direction=Unit(p.Forward+p.Right*(j*.22f)+p.Up*.08f)};
        }
        void Missiles()
        {
            for(int i=Count-1;i>=0;i--)
            {
                ref var shot=ref Shots[i];
                var target=players[1-shot.Owner];
                var next=shot.Seek(target.P.Pos);
                if(shot.Age<=720 && target.Down==0 && target.Map.Visible(shot.Position,next))
                {
                    // Swept test in the target's frame, including opposing movement.
                    var a=shot.Position-previous[1-shot.Owner];var travel=next-target.P.Pos-a;
                    float near=Sat(-Vector3.Dot(a,travel)/Max(.000001f,travel.LengthSquared()));
                    if((a+near*travel).LengthSquared()>3.3f*3.3f){shot.Position=next;continue;}
                    damage[1-shot.Owner]+=15;
                }
                Shots[i]=Shots[--Count];
            }
        }
        void Apply(int seat)
        {
            var victim=players[seat];
            if(victim.Down>0 || victim.Guard>0 || damage[seat]==0)return;
            var p=victim.P;
            float taken=Min(p.Shield,damage[seat]);p.Shield-=taken;
            p.Armor=Max(0,p.Armor-damage[seat]+taken);
            if(p.Armor>0)return;
            players[1-seat].Kills++;
            victim.Down=Respawn;victim.Beam=0;victim.HasLock=false;
            p.Velocity=p.Angular=Vector3.Zero;p.Boosting=false;
        }
        public int Advance(int tick,Command a,Command b)
        {
            for(int i=0;i<2;i++)
            {
                var pilot=players[i];
                damage[i]=0;
                previous[i]=pilot.P.Pos;
                bool respawn=pilot.Down==1;
                pilot.Step(i==0?a:b);
                if(respawn)Return(i);
            }
            // Resolve both shots against the same completed movement step before awarding either kill.
            // A pilot who has just returned has not yet taken a movement step.
            if(players[0].Guard!=Grace)Attack(0,a);
            if(players[1].Guard!=Grace)Attack(1,b);
            Missiles();Apply(0);Apply(1);
            if(players[0].Down>0 || players[1].Down>0)Count=0;
            return Winner(players[0].Kills,players[1].Kills,tick);
        }
    }

    internal struct DuelMissile
    {
        public int Owner,Age,Target;
        public Vector3 Position,Direction;
        public float Offset;
        public Vector3 Seek(Vector3 target)
        {
            var d=target-Position;
            float phase=Offset+(++Age)*9*Sortie.StepSeconds;
            var axis=Unit(Vector3.Cross(Direction,Abs(Direction.Y)>.9f?X:Y));
            var heading=Unit(d+(axis*Sin(phase)+Vector3.Cross(Direction,axis)*Cos(phase))*Min(1.65f,d.Length()*.09f));
            Direction=Unit(Direction+Limit(heading-Direction,110*Deg*Sortie.StepSeconds));
            return Position+Direction*(72*Sortie.StepSeconds);
        }
    }
}

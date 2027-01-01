using System;
using System.IO;
using System.Numerics;

namespace Deathsend
{
    // Only the referee writes these fields. Both screens derive hit feedback from
    // changes between acknowledged states, not speculative shots or replayed inputs.
    internal struct CombatState
    {
        public int Kills,Armor,Shield,Down,Guard,Missiles,Reload,Heat,Lock,Cooldown;
        public Vector3 End;
        public float Beam;
        public CombatState(Sortie game)
        {
            var p=game.P;
            Kills=game.Kills;Armor=(int)p.Armor;Shield=(int)p.Shield;
            Down=game.Down;Guard=game.Guard;Missiles=p.Missiles;Reload=game.Reload;
            Heat=p.Gun.HeatTicks;Lock=p.Gun.LockTicks;Cooldown=p.Gun.Cooldown;
            End=game.LaserEnd;Beam=MathF.Max(0,game.Beam);
        }
        public bool Same(in CombatState a)=>Kills==a.Kills && Armor==a.Armor && Shield==a.Shield &&
            Down==a.Down && Guard==a.Guard && Missiles==a.Missiles && Reload==a.Reload &&
            Heat==a.Heat && Lock==a.Lock && Cooldown==a.Cooldown;
        public void Restore(Sortie game)
        {
            var p=game.P;
            game.Kills=Kills;p.Armor=Armor;p.Shield=Shield;
            game.Down=Down;game.Guard=Guard;p.Missiles=Missiles;game.Reload=Reload;
            game.SalvoDelay=Reload*Sortie.StepSeconds;
            p.Gun.Restore(Heat,Lock,Cooldown);
            if(Down>0)game.Beam=0;
        }
        public void Write(BinaryWriter w)
        {
            w.Write((byte)Kills);w.Write((byte)Armor);w.Write((byte)Shield);w.Write((ushort)Down);
            w.Write((byte)Guard);w.Write((byte)Missiles);w.Write((byte)Reload);
            w.Write((ushort)Heat);w.Write((ushort)Lock);w.Write((byte)Cooldown);
            WriteVec(w,End);w.Write(Beam);
        }
        public static void WriteVec(BinaryWriter w,Vector3 v){w.Write(v.X);w.Write(v.Y);w.Write(v.Z);}
        public static Vector3 ReadVec(BinaryReader r,float max)
        {
            var v=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            if(!(v.LengthSquared()<=max*max))throw new InvalidDataException("Vector out of range");
            return v;
        }
        public static CombatState Read(BinaryReader r,int maxKills=DuelRound.Goal)
        {
            var a=new CombatState{Kills=r.ReadByte(),Armor=r.ReadByte(),Shield=r.ReadByte(),Down=r.ReadUInt16(),
                Guard=r.ReadByte(),Missiles=r.ReadByte(),Reload=r.ReadByte(),Heat=r.ReadUInt16(),
                Lock=r.ReadUInt16(),Cooldown=r.ReadByte(),End=ReadVec(r,900),Beam=r.ReadSingle()};
            if(a.Kills>maxKills || a.Armor>165 || a.Shield>35 || a.Guard>DuelRound.Grace ||
               a.Down>DuelRound.Respawn || (a.Down>0)!=(a.Armor==0) || a.Missiles>6 || a.Missiles%3!=0 ||
               a.Reload>DuelRound.Refill || a.Heat>=Laser.Capacity || a.Lock>Laser.Recovery ||
               a.Cooldown>Laser.Period || !(a.Beam>=0 && a.Beam<.07f)) throw new InvalidDataException("Invalid combat state");
            return a;
        }
    }
}

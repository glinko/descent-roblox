using System;
using System.Numerics;
using System.IO;

namespace Deathsend
{
    internal sealed partial class PairRoom
    {
        public bool Duel {get;private set;}
        public CombatState Enemy=>rival.Fight;
        public bool InSight {get;private set;}
        public readonly DuelMissile[] Rockets=new DuelMissile[DuelRound.MaxShots];
        public int RocketCount {get;private set;}
        public int LocalSeat=>Host?0:1;
        public float Flash,Impact;
        public Vector3 Wreck;
        public int DamageEvents {get;private set;}
        public int Launches {get;private set;}
        bool pendingSalvo,pendingFire;
        CombatState own;
        int lastGuide;

        void BeginCombat()
        {
            own=new CombatState(Game);Flash=Impact=0;
            lastGuide=-100;RocketCount=DamageEvents=Launches=0;
            TrackEnemy();
        }
        void TrackEnemy()
        {
            Game.AimDuel(Rival.Pos,Enemy.Down==0);
            InSight=Enemy.Down==0 && Game.Map.Visible(Game.P.Pos,Rival.Pos);
            if(InSight)Game.Hint=Rival.Pos;
            else if(Game.Ticks-lastGuide>=10 && Enemy.Down==0)
            {
                Game.Hint=Game.Map.Guide(Game.P.Pos,Rival.Pos);
                lastGuide=Game.Ticks;
            }
        }
        void SendShots(BinaryWriter w)
        {
            RocketCount=referee.Fight.Count;
            w.Write((byte)RocketCount);
            for(int i=0;i<RocketCount;i++)
            {
                var m=Rockets[i]=referee.Fight.Shots[i];
                w.Write((byte)m.Owner);
                CombatState.WriteVec(w,m.Position);CombatState.WriteVec(w,m.Direction);
            }
        }
        void ReadShots(BinaryReader r)
        {
            RocketCount=r.ReadByte();
            if(RocketCount>Rockets.Length)throw new InvalidDataException("Missile limit");
            for(int i=0;i<RocketCount;i++)
            {
                int source=r.ReadByte();
                if(source>1)throw new InvalidDataException("Missile owner");
                Rockets[i]=new DuelMissile{Owner=source,Position=CombatState.ReadVec(r,600),Direction=CombatState.ReadVec(r,1.01f)};
            }
        }
        void CombatFeedback(in FlightPose me,in FlightPose them)
        {
            var a=me.Fight;var b=them.Fight;
            if(b.Down==0 && Enemy.Down>0)
            {
                them.Apply(Rival);
                lastGuide=-100;
            }
            if(a.Missiles<own.Missiles)
            {
                Launches++;Sound?.Invoke(Cue.Shield);
            }
            if(a.Armor<own.Armor || a.Shield<own.Shield)
            {
                Game.Hurt=.27f;
                Sound?.Invoke(a.Armor<own.Armor?Cue.Hull:Cue.Shield);
                Game.Burst(me.Position,a.Shield<own.Shield?0x5de8ffu:0xff7744u,14,16);
            }
            if(b.Armor<Enemy.Armor || b.Shield<Enemy.Shield)
            {
                Game.Confirm=.14f;DamageEvents++;
                Impact=.13f;
                Game.Burst(them.Position,b.Shield<Enemy.Shield?0x72f5ffu:0xff9745u,22,13);
                Sound?.Invoke(Cue.Hit);
            }
            if(b.Down>0 && Enemy.Down==0)
            {
                Wreck=them.Position;Flash=.62f;
                Game.Burst(Wreck,0xff9737,84,35);
                Game.Toast="Цель уничтожена     +1";Game.ToastTime=1.6f;
                Sound?.Invoke(Cue.Hull);
            }
            if(a.Down>0 && own.Down==0)
            {
                Game.Burst(me.Position,0xff8249,75,29);
                Game.ToastTime=0;
                Sound?.Invoke(Cue.Hull);
            }
            if(a.Down==0 && own.Down>0)lastGuide=-100;
            Rival.Armor=b.Armor;Rival.Shield=b.Shield;
            own=a;
        }
    }
}

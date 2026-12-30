using System;
using System.Numerics;

namespace Deathsend
{
    internal static class DuelProbe
    {
        // One pursuing pilot and a target that strafes, fires a short burst, then takes cover.
        // The same frame inputs drive the simulation checks and the two Windows players.
        public static Frame Fly(Session s,float dt,bool pursue)
        {
            var f=new Frame{Dt=dt};
            if(!s.InFlight || s.Room.State!=RoomState.Playing || s.Game.Down>0)return f;
            var room=s.Room;var g=s.Game;var p=g.P;
            if(room.Enemy.Down>0){f.Controls.Brake=true;return f;}
            if(!pursue)
            {
                f.Controls.Fire=g.Time>.45f && g.Time<.60f;
                if(g.Time>.75f && g.Time<1.1f)f.Controls.Move=V.X*.55f;
                else f.Controls.Brake=true;
                return f;
            }
            var aim=room.InSight?room.Rival.Pos:g.Hint;
            var q=Quaternion.Inverse(p.Rotation);
            var d=V.Apply(q,V.Unit(aim-p.Pos));
            var turn=new Vector2(MathF.Atan2(d.X,d.Z),-MathF.Asin(Math.Clamp(d.Y,-1,1)))*MathF.Min(.32f,dt*6.6f);
            f.Delta=turn/.0038f;
            bool chase=!room.InSight || V.Distance(p.Pos,room.Rival.Pos)>50;
            var move=chase?V.Apply(q,V.Limit((aim-p.Pos)/13,1)):Vector3.Zero;
            bool lined=room.InSight && d.Z>.995f;
            f.Controls=new Command{Move=move,Brake=!chase,
                Salvo=lined && g.HasLock && g.Time>.30f && g.P.Missiles>0 && g.SalvoDelay<=0,
                Fire=lined && g.Time>2.15f && room.Enemy.Guard==0};
            return f;
        }
    }
}

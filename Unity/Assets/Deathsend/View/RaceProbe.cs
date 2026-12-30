using System;
using System.Numerics;

namespace Deathsend
{
    // Input-only flight through the real room and HUD. No teleporting to gates.
    internal static class RaceProbe
    {
        public static Frame Fly(Session s,float dt)
        {
            var f=new Frame{Dt=dt};
            var g=s.Game;
            if(!s.InFlight || g==null || g.Ended)return f;
            var p=g.P;
            var aim=V.Distance(p.Pos,g.Goal)<12?g.Goal+g.Map.Directions[g.Gate]*4:g.Hint;
            var q=Quaternion.Inverse(p.Rotation);
            var d=V.Apply(q,V.Unit(aim-p.Pos));
            var turn=new Vector2(MathF.Atan2(d.X,d.Z),-MathF.Asin(Math.Clamp(d.Y,-1,1)))*MathF.Min(.34f,dt*6.7f);
            f.Delta=turn/.0038f;
            f.Controls=new Command{Move=V.Apply(q,V.Limit((aim-p.Pos)/13,1))};
            return f;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3 Bore=At(0,-6,-3), Fracture=At(0,-4,-3);
        public bool Sealed=>World==Region.Fault && !Cells.Contains(Cell.At(Fracture));
        public bool Sprint=>World==Region.Fault && Gates.Count>0;
        // The two return drifts share the upper collector, never the blocked shaft.
        // The drill, caldera and lens use the coordinates of the lower HOLLOW workings.
        internal void FaultDrifts(bool sealedShaft,bool training)
        {
            int height=3+(Seed&1), rear=12+((Seed>>1)&1);
            var quick=new[]{Bore,At(8,-6,-3),Basin,At(8,0,8),At(8,0,-3),Spindle,Origin};
            var deep=new[]{Bore,At(-10,-6,-3),Lens,At(-10,-6,rear),At(-10,height,rear),
                At(-10,height,-3),At(-10,0,-3),Spindle};
            if(!training)
            {
                Path(Array.ConvertAll(quick,Cell.At));
                Path(Array.ConvertAll(deep,Cell.At));
                if(sealedShaft)
                {
                    // Split the centre line as well as the collision volume.
                    Path(N(0,0,-3),N(0,-3,-3));
                    Path(N(0,-5,-3),N(0,-6,-3));
                }
                else Path(N(0,0,-3),N(0,-6,-3));
                Room(0,0,-9);Room(0,0,-3);Room(0,-6,-3);
                Room(8,-6,-3);Room(8,-6,8,2);Room(8,0,8);Room(8,0,-3);
                Room(-10,-6,8);Room(-10,height,rear);Room(-10,height,-3);Room(-10,0,-3);
            }
            if(!training)return;
            // Midpoint splits and pre-turn gates never straddle a bend.
            for(int i=1;i<quick.Length;i++)
            {
                var d=Unit(quick[i]-quick[i-1]);
                if(i!=quick.Length-1)
                {
                    Gates.Add((quick[i-1]+quick[i])*.5f);
                    Directions.Add(d);
                }
                Gates.Add(quick[i]-d*(i==quick.Length-1?5:21));Directions.Add(d);
            }
        }

        public static Level Evacuation(int seed,bool training)
        {
            var map=new Level(Region.Fault,seed,true);
            if(training)map.FaultDrifts(true,true);
            return map;
        }
        internal bool CanEvacuate(Vector3 pos)
        {
            if(!Sealed || !IsClear(pos,Pilot.Radius))return false;
            var points=new List<Vector3>();
            bool Open(Vector3 start,Vector3 end,Vector3 via)
            {
                if(Trace(start,end,points)<=0 || !points.Contains(via))return false;
                foreach(var v in points)if(!IsClear(v,Pilot.Radius))return false;
                for(int i=1;i<points.Count;i++)if(!ClearLine(points[i-1],points[i]))return false;
                return true;
            }
            return Open(pos,Basin,At(8,-6,0)) && Open(Basin,Origin,Sortie.EastVent) &&
                Open(pos,Lens,Sortie.WestVent) && Open(Lens,Origin,At(-10,1,-3));
        }
        string FaultArea(Vector3 p)
        {
            if(p.Z<-114)return "A-17    /    ЭВАКУАЦИЯ";
            if(p.X<-85)return p.Y<-62?"A-17    /    ЧЁРНАЯ ЖИЛА":"A-17    /    СЕВЕРНАЯ АРКА";
            if(p.X>85)return p.Y<-62?"A-17    /    КАЛЬДЕРА":"A-17    /    ВОСТОЧНЫЙ СВОД";
            return p.Y<-82?"A-17    /    БУРОВАЯ":"A-17    /    ГЛАВНАЯ ШАХТА";
        }
    }
}

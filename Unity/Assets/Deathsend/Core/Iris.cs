using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3 Aperture=At(0,0,-21), Crossing=At(0,0,0),
            Sanctum=At(0,0,18), Threshold=At(0,0,7);
        public static readonly Vector3[] Choirs={At(-9,0,4),At(6,6,4)};
        public bool IrisOpen=>World==Region.Iris && Cells.Contains(Cell.At(Threshold));
        void CarveIris(bool open)
        {
            // Four hundred metres of unbroken sightline, then a loop with a vertical return.
            Path(N(0,0,-22),N(0,0,0));
            Room(0,0,0,2);
            Path(N(0,0,0),N(-9,0,0),N(-9,0,4));
            Path(N(0,0,0),N(0,6,0),N(6,6,0),N(6,6,4));
            Path(N(-9,0,4),N(-9,6,4),N(6,6,4));
            Path(N(6,6,4),N(6,0,4),N(0,0,4),N(0,0,0));
            Path(N(-9,0,4),N(0,0,4));
            Room(-9,0,4,2);Room(6,6,4,2);
            Path(N(0,0,4),N(0,0,6));
            if(!open)return;
            Path(N(0,0,6),N(0,0,18));
            Room(0,0,18,3);
        }
        static string IrisArea(Vector3 p)=>p.Z>283?"ИРИС   /   СЕРДЦЕ":p.Z>130?"ИРИС   /   АОРТА":
            p.Z< -50?"A-17   /   ВИТРАЖ":p.X< -95?"ИРИС   /   НИЖНИЙ ХОР":
            p.Y>61?"ИРИС   /   ВЕРХНИЙ ХОР":"ИРИС   /   ПЕРЕКРЁСТОК";
    }
}

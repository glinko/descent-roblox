using System.Numerics;

namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3 Foundry=At(9,-5,-8), Lens=At(-10,-6,8),
            Sill=At(0,5,1), Radiator=At(-11,4,0), Basin=At(8,-6,8), Spindle=At(0,0,-3);
        public bool Lift=>World==Region.Hollow && Cells.Contains(Cell.At(Sill));
        public bool Course=>Sprint || World==Region.Circuit || World==Region.Rift;
        public string CourseName=>Sprint?"ЭВАКУАЦИЯ":World==Region.Rift?"РАЗЛОМ":"ВЕРТИКАЛЬ";
        static Cell N(int a,int b,int c)=>new Cell(a,b,c);

        void ExtendSector()
        {
            // Chart of the original corridors. Keep the reactor cell out of the flyable centre lines.
            Path(N(0,0,-6),N(0,0,0),N(0,0,6),N(0,-4,6),N(0,-4,-6),N(0,0,-6));
            Path(N(0,0,-6),N(-6,0,-6),N(-6,0,0),N(7,0,0),N(7,0,4),N(7,-4,4),N(7,-4,6),N(-6,-4,6),N(-6,-4,0),N(-6,0,0));
            Path(N(0,0,0),N(0,3,0),N(0,3,4),N(7,3,4),N(7,3,0),N(7,0,0));
            Path(N(7,3,4),N(7,0,4));

            Room(-11,4,0,2);Box(-13,-1,-13,-9,1,-9);Room(0,0,-11);
            Path(N(0,0,-6),N(0,0,-11),N(-11,0,-11),N(-11,4,-11),N(-11,4,0),N(0,4,0),N(0,3,0));
            Path(N(-6,0,0),N(-11,0,0),N(-11,4,0));
            Path(N(-11,0,-11),N(-11,0,-6),N(-6,0,-6));
            Room(-11,-4,11);Room(7,-4,11);Room(0,-4,11);
            Path(N(-11,4,0),N(-11,4,11),N(-11,-4,11),N(7,-4,11),N(7,-4,6));
            Path(N(-6,-4,6),N(-6,-4,11));
            Path(N(0,-4,11),N(0,3,11),N(0,3,4));
        }

        void Industry(int dx,int up)
        {
            Box(7,-6,-10,11,-4,-6);Room(-8,up,-9);Room(9,-5,6);
            Path(N(0,0,-9),N(9,0,-9),N(9,-5,-9),N(9,-5,6),N(9,0,6),N(8,0,6));
            if(dx!=9)Path(N(9,-5,-8),N(dx,-5,-8));
            Path(N(dx,-5,-8),N(dx,-5,-3),N(dx,0,-3));
            Path(N(0,0,-9),N(-8,0,-9),N(-8,up,-9),N(-8,up,6),N(-8,0,6));
            Path(N(-8,up,6),N(0,up,6));
        }

        void Abyss(int dx,bool lift)
        {
            // A central drop, two independent approaches to the lens and an ascent via the lower basin.
            Room(-10,-6,8,2);Room(8,-6,8,2);Room(0,-6,-3);Room(-10,-6,-3);
            Room(0,-3,8);Room(-10,0,3);
            Path(N(0,0,-3),N(0,-6,-3),N(-10,-6,-3),N(-10,-6,8),N(8,-6,8),N(8,-6,-3),N(0,-6,-3));
            Path(N(-dx,0,3),N(-10,0,3),N(-10,0,8),N(-10,-6,8));
            if(dx!=8)Path(N(8,-6,8),N(dx,-6,8));
            Path(N(dx,-6,8),N(dx,-6,4),N(dx,0,4));
            Path(N(0,-6,8),N(0,0,8),N(0,0,3));
            Path(N(8,-6,8),N(8,-6,14),N(8,5,14),N(0,5,14),N(0,5,9));
            Room(8,0,14);
            // The single missing plug makes the unlocked link visible on the map as well as solid in flight.
            Path(N(0,5,-3),N(0,5,0));Path(N(0,5,2),N(0,5,9));
            if(lift)Path(N(0,5,0),N(0,5,2));
        }

        static Cell[] RiftCourse(int width)=>new[]{
            N(0,0,-9),N(0,0,1),N(0,-6,1),N(-width,-6,1),N(-width,-6,10),
            N(-width,4,10),N(0,4,10),N(0,4,16),N(width,4,16),N(width,-4,16),
            N(width,-4,5),N(width,3,5),N(width,3,-4),N(0,3,-4),N(0,8,-4),
            N(0,8,-13),N(-width,8,-13)};
    }
}

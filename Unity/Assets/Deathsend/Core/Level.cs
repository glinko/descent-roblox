using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int A,B,C;
        public Cell(int x,int y,int z) { A=x; B=y; C=z; }
        public Vector3 Center => new Vector3(A,B,C)*Level.Size;
        public static Cell At(Vector3 p) => new Cell((int)Floor(p.X/Level.Size+.5f),(int)Floor(p.Y/Level.Size+.5f),(int)Floor(p.Z/Level.Size+.5f));
        public static Cell operator +(Cell a,Cell b)=>new Cell(a.A+b.A,a.B+b.B,a.C+b.C);
        public bool Equals(Cell b)=> A==b.A && B==b.B && C==b.C;
        public override bool Equals(object obj)=>obj is Cell b && Equals(b);
        public override int GetHashCode()=> (A+64)*16384+(B+64)*128+C+64;
        public static readonly Cell[] Axes={new Cell(1,0,0),new Cell(-1,0,0),new Cell(0,1,0),new Cell(0,-1,0),new Cell(0,0,1),new Cell(0,0,-1)};
    }

    // A continuous interior. A single occupancy graph feeds rendering, collision,
    // sight lines, route hints and the flight checks.
    public sealed partial class Level
    {
        public const float Size=20, Half=Size/2;
        public readonly HashSet<Cell> Cells=new HashSet<Cell>();
        public static readonly Vector3 Dock=new Cell(0,0,-6).Center, Hub=Vector3.Zero,
            RelayA=new Cell(-6,0,0).Center, RelayB=new Cell(7,3,4).Center,
            Core=new Cell(0,-4,6).Center+Z*18, Exit=Dock-Z*12, Cave=new Cell(7,0,0).Center;
        public const float CoreRadius=8.7f;
        public static bool Rock(Cell c) => c.A>=4 || (c.B>=2 && c.C>=3);
        public static string Zone(Vector3 p)
        {
            var c=Cell.At(p);
            if(c.A<=-9 && c.B>=2)return "РАДИАТОРНАЯ";
            if(c.C<=-9)return "СУХОЙ ДОК";
            if(c.C>=10)return "КОЛЬЦО ОХЛАЖДЕНИЯ";
            if(Rock(c)) return "КРИСТАЛЬНЫЙ РАЗЛОМ";
            if(c.B<=-2) return "РЕАКТОРНАЯ";
            if(c.B>=2) return "ВЕРХНЯЯ ГАЛЕРЕЯ";
            if(c.C<=-4) return "ШЛЮЗ  01";
            return c.A<=-3 ? "ЭНЕРГОУЗЕЛ" : "ЦЕНТРАЛЬНЫЙ УЗЕЛ";
        }
        void Box(int x1,int y1,int z1,int x2,int y2,int z2)
        {
            for(int x=x1;x<=x2;x++) for(int y=y1;y<=y2;y++) for(int z=z1;z<=z2;z++) Cells.Add(new Cell(x,y,z));
        }
        public Level(Region region=Region.Sector, int seed=17, bool open=false)
        {
            World=region;
            Seed=seed;
            if(region!=Region.Sector) { Generate(open); return; }
            Box(-1,-1,-7,1,1,-5); Box(0,0,-4,0,0,-2); Box(-1,-1,-1,1,1,1);
            Box(-7,-1,-1,-5,1,1); Box(-4,0,0,5,0,0); Box(-6,0,-6,-6,0,-2); Box(-5,0,-6,-2,0,-6);
            Box(6,-1,-1,8,1,1); Box(7,2,0,7,3,2); Box(6,2,3,8,4,5);
            Box(2,3,4,5,3,4); Box(0,3,0,2,3,4); Box(0,2,0,0,2,0);
            Box(0,0,2,0,0,6); Box(0,-3,6,0,-1,6);
            Box(-2,-5,5,2,-3,8);
            Box(-6,-4,0,-6,-2,0); Box(-6,-4,1,-6,-4,6); Box(-5,-4,6,-3,-4,6);
            Box(7,-4,4,7,1,4); Box(7,-4,5,7,-4,6); Box(3,-4,6,6,-4,6);
            Box(7,0,2,7,0,3); Box(0,-4,-4,0,-4,4); Box(0,-4,-6,0,-2,-5);
            ExtendSector();
        }

        public bool IsClear(Vector3 p,float r)
        {
            Vector3 tmp=p,v=Vector3.Zero;
            Resolve(ref tmp,ref v,r);
            return Cells.Contains(Cell.At(p)) && (tmp-p).LengthSquared()<.00001f;
        }
        void Resolve(ref Vector3 p,ref Vector3 velocity,float r)
        {
            // Substeps are shorter than a hull radius. Nearest point normals
            // preserve tangential speed around edges instead of sticking.
            Cell low=Cell.At(p-new Vector3(r)), high=Cell.At(p+new Vector3(r));
            for(int x=low.A;x<=high.A;x++) for(int y=low.B;y<=high.B;y++) for(int z=low.C;z<=high.C;z++)
            {
                var cell=new Cell(x,y,z);
                if(Cells.Contains(cell)) continue;
                var offset=p-cell.Center;
                Push(ref p,ref velocity,offset-Vector3.Clamp(offset,new Vector3(-Half),new Vector3(Half)),r);
            }
            if(World==Region.Sector) Push(ref p,ref velocity,p-Core,r+CoreRadius);
        }
        static void Push(ref Vector3 p,ref Vector3 velocity,Vector3 diff,float r)
        {
            float dist=diff.LengthSquared();
            if(dist>=r*r || dist<1e-10f) return;
            float len=Sqrt(dist); Vector3 n=diff/len;
            p+=n*(r-len+.001f);
            velocity-=n*Min(0,Vector3.Dot(n,velocity));
        }
        public void Move(ref Vector3 p,ref Vector3 velocity,float radius,float dt)
        {
            int count=Math.Max(1,(int)Ceiling(velocity.Length()*dt/(radius*.48f)));
            for(int i=0;i<count;i++)
            {
                p+=velocity*(dt/count);
                Resolve(ref p,ref velocity,radius);
                Resolve(ref p,ref velocity,radius);
            }
        }
        public float Ray(Vector3 p,Vector3 dir,float range,bool includeCore=true)
        {
            float limit=includeCore && World==Region.Sector ? Min(range,Hit(p,dir,Core,CoreRadius)) : range;
            Cell cell=Cell.At(p);
            int sx=dir.X<0?-1:1, sy=dir.Y<0?-1:1, sz=dir.Z<0?-1:1;
            var offset=p-cell.Center;
            float dx=Size/Max(.000001f,Abs(dir.X)),dy=Size/Max(.000001f,Abs(dir.Y)),dz=Size/Max(.000001f,Abs(dir.Z));
            float tx=(.5f-sx*offset.X/Size)*dx,ty=(.5f-sy*offset.Y/Size)*dy,tz=(.5f-sz*offset.Z/Size)*dz;
            for(int i=0;i<80;i++)
            {
                float d=Min(tx,Min(ty,tz));
                if(d>=limit) return limit;
                if(tx<=ty && tx<=tz) { cell+=new Cell(sx,0,0); tx+=dx; }
                else if(ty<=tz) { cell+=new Cell(0,sy,0); ty+=dy; }
                else { cell+=new Cell(0,0,sz); tz+=dz; }
                if(!Cells.Contains(cell)) return Max(0,d);
            }
            return limit;
        }
        public bool Visible(Vector3 a,Vector3 b,bool core=true)
        {
            float len=Distance(a,b);
            return len<.001f || Ray(a,(b-a)/len,len,core)>=len-.01f;
        }
        public Vector3 Camera(Vector3 p, Vector3 offset)
        {
            float d=offset.Length(); Vector3 n=offset/d;
            float distance=Ray(p,n,d+1);
            for(float t=1;t<=Min(d,distance);t+=.5f)
                if(!IsClear(p+n*t,2.58f)) return p+n*Max(.1f,t-.6f);
            return p+n*Min(d,Max(.1f,distance-.72f));
        }

        // Independent route fields keep a moving guard from evicting the pilot's guidance.
        internal sealed class Navigator
        {
            internal readonly Dictionary<Cell,Cell> Next=new Dictionary<Cell,Cell>();
            readonly Queue<Cell> queue=new Queue<Cell>();
            Cell destination;
            int size,revision;
            Level source;
            public void Route(Level map,Vector3 goal)
            {
                var end=Cell.At(goal);
                if(map==source && revision==map.Revision && end.Equals(destination) && size==map.Cells.Count && Next.Count>0)return;
                source=map;revision=map.Revision;destination=end; size=map.Cells.Count; Next.Clear(); queue.Clear();
                Next.Add(end,end); queue.Enqueue(end);
                while(queue.Count>0)
                {
                    Cell here=queue.Dequeue();
                    foreach(var dir in Cell.Axes)
                    {
                        Cell c=here+dir;
                        if(!map.Cells.Contains(c) || Next.ContainsKey(c) || !map.IsClear(c.Center,Pilot.Radius))continue;
                        Next.Add(c,here); queue.Enqueue(c);
                    }
                }
            }
        }
        readonly Navigator pilotRoute=new Navigator();
        Dictionary<Cell,Cell> next=>pilotRoute.Next;
        public void Route(Vector3 goal)=>pilotRoute.Route(this,goal);
        public int Reachable => next.Count;
        // Follow the same passable cells used for guidance. Distance is along the
        // cell centres, not the length of the player's actual flight.
        public int Trace(Vector3 from,Vector3 goal,List<Vector3> points=null)
        {
            points?.Clear();
            Route(goal);
            var cell=Cell.At(from);
            if(!next.ContainsKey(cell))return -1;
            points?.Add(from);
            float length=0;
            Vector3 last=from;
            void AddPoint(Vector3 p)
            {
                if(p==last)return;
                length+=Distance(p,last);
                points?.Add(p);
                last=p;
            }
            if(cell.Equals(Cell.At(goal)))AddPoint(goal);
            else
            {
                AddPoint(cell.Center);
                while(!cell.Equals(next[cell]))
                {
                    cell=next[cell];
                    AddPoint(cell.Center);
                }
                AddPoint(goal);
            }
            return (int)Round(length);
        }
        public Vector3 Guide(Vector3 p,Vector3 goal)=>Guide(p,goal,pilotRoute);
        internal Vector3 Guide(Vector3 p,Vector3 goal,Navigator field)
        {
            field.Route(this,goal);
            var next=field.Next;
            Cell c=Cell.At(p);
            if(!next.ContainsKey(c))
            {
                float best=float.PositiveInfinity;
                foreach(var off in Cell.Axes)
                {
                    var alt=Cell.At(p)+off;
                    if(next.ContainsKey(alt) && Distance(p,alt.Center)<best) { best=Distance(p,alt.Center); c=alt; }
                }
            }
            var result=c.Center;
            for(int i=0;i<12 && next.TryGetValue(c,out var n);i++)
            {
                if(c.Equals(n)) return ClearLine(p,goal) ? goal : result;
                if(!ClearLine(p,n.Center)) break;
                result=n.Center; c=n;
            }
            return result;
        }
        internal bool ClearLine(Vector3 a, Vector3 b)
        {
            if(!Visible(a,b)) return false;
            var dir=Unit(b-a);
            for(float d=1;d<Distance(a,b);d+=1.5f) if(!IsClear(a+dir*d,2.96f)) return false;
            return true;
        }
    }
}

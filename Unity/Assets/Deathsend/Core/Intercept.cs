using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    // The radio does not have a live link to the pilot. All choices are based on
    // the sighting as sent, including the velocity before a potential feint.
    internal readonly struct Sighting
    {
        public readonly Vector3 Point,Velocity,Sender;
        public readonly int Tick;
        public Sighting(Vector3 point,Vector3 velocity,Vector3 sender,int tick)
        {Point=point;Velocity=velocity;Sender=sender;Tick=tick;}
    }

    internal readonly struct Post
    {
        public readonly Vector3 Exit,Hide;
        public readonly float Seconds;
        public Post(Vector3 exit,Vector3 hide,float seconds)
        {Exit=exit;Hide=hide;Seconds=seconds;}
    }

    // Look for a narrow section followed by a side opening. Infer the most likely
    // branch from the reported course, including vertical shafts and blind elbows.
    internal sealed class Intercept
    {
        readonly Level.Navigator field=new Level.Navigator();
        readonly Post[] options=new Post[4];
        int count;
        internal int Count=>count;
        internal Post this[int i]=>options[i];

        static bool Flyable(Level map,Cell cell)=>map.Cells.Contains(cell) && map.IsClear(cell.Center,Pilot.Radius);

        public void Predict(Level map,Sighting report)
        {
            count=0;
            Vector3 course=report.Velocity;
            if(course.LengthSquared()<12*12)course=report.Sender-report.Point;
            var along=Unit(course);
            float alignment=0;
            Cell forward=default;
            foreach(var step in Cell.Axes)
            {
                float score=Vector3.Dot(step.Center/Level.Size,along);
                if(score>alignment){forward=step;alignment=score;}
            }
            if(alignment<.72f)return;
            var axis=forward.Center/Level.Size;
            var cell=Cell.At(report.Point);
            bool narrow=false;
            for(int i=0;i<=11;i++,cell+=forward)
            {
                if(!Flyable(map,cell))return;
                bool shoulder=false;
                float travel=Vector3.Dot(cell.Center-report.Point,axis);
                foreach(var side in Cell.Axes)
                {
                    if(Vector3.Dot(side.Center,axis)!=0 || !Flyable(map,cell+side))continue;
                    shoulder=true;
                    if(!narrow || travel<24)continue;
                    // Sit against the inside corner, out of sight from the approach.
                    var exit=cell.Center;
                    var hide=(cell+side).Center+side.Center*.19f;
                    if(Flyable(map,cell+forward))hide+=axis*6;
                    if(!map.IsClear(hide,3.2f) || !map.ClearLine(hide,exit) ||
                        map.Visible(report.Point,hide))continue;
                    float pace=ClampSpeed(Vector3.Dot(report.Velocity,axis));
                    options[count++]=new Post(exit,hide,travel/pace);
                }
                if(count>0)return;
                narrow=!shoulder;
            }
        }
        static float ClampSpeed(float speed)=>Max(23,Min(78,speed));

        // Prefer the wingman that can reach the pocket by a real side route.
        // A route that passes down the incoming tunnel would give away the trap.
        public float Arrival(Level map,Vector3 from,Post post,float speed)
        {
            float distance=Distance(from,post.Hide);
            if(distance>speed*post.Seconds)return float.PositiveInfinity;
            if(map.ClearLine(from,post.Hide))return distance/speed;
            field.Route(map,post.Hide);
            var cell=Cell.At(from);
            var end=Cell.At(post.Hide);
            distance=Distance(from,cell.Center)+Distance(end.Center,post.Hide);
            while(!cell.Equals(end))
            {
                if(!field.Next.TryGetValue(cell,out var next) || next.Equals(cell))return float.PositiveInfinity;
                cell=next; distance+=Level.Size;
                if(cell.Equals(Cell.At(post.Exit)) || distance>speed*post.Seconds)
                    return float.PositiveInfinity;
            }
            return distance/speed;
        }
    }
}

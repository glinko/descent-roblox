using System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    // The trail is local to this flight. A portal or a checkpoint jump breaks it.
    // Scans can follow only samples in sight; no read of the hidden pilot's destination.
    sealed class Wake
    {
        readonly Vector3[] points=new Vector3[72];
        readonly int[] times=new int[72];
        int cursor,count;
        public void Clear(){cursor=count=0;}
        public void Leave(int tick,Vector3 p)
        {
            if(count>0 && Distance(p,points[cursor])<2.5f)return;
            cursor=(cursor+1)%points.Length;
            points[cursor]=p; times[cursor]=tick;
            if(count<points.Length)count++;
        }
        public bool Track(Level map,Vector3 observer,int tick,ref int known,ref Vector3 aim)
        {
            for(int i=0;i<count;i++)
            {
                int j=(cursor-i+points.Length)%points.Length;
                if(times[j]<=known || tick-times[j]>480)break;
                if(Distance(points[j],observer)>60 || !map.Visible(observer,points[j]))continue;
                known=times[j]; aim=points[j];
                return true;
            }
            return false;
        }
    }

    public sealed partial class Sortie
    {
        Wake wake;
        void Spawn(GuardRole role,Vector3 at,params Vector3[] circuit)
        {
            bool fixedGun=role==GuardRole.Warden;
            var t=new Target(fixedGun?Actor.Sentry:Actor.Drone,at,fixedGun?105:70,fixedGun?3.1f:2.55f);
            t.Guard=new Guard(role,Targets.Count,at,circuit);
            Targets.Add(t);
            wake??=new Wake();
        }

        void StepSecurity()
        {
            if(wake!=null && !Hidden && Ticks%8==0)wake.Leave(Ticks,P.Pos);
            foreach(var t in Targets)
            {
                t.Flash-=StepSeconds;
                if(t.Alive && t.Guard!=null && !Sleeping)t.Guard.Step(this,t,wake);
            }
        }
    }
}

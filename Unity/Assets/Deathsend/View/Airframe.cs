using System;
using System.Numerics;
using System.Collections.Generic;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    // Each transform is a rotation and a translation in the original tail's local YZ plane.
    // Venom's art faces -Z. Its rear spine starts after both wing roots, towards +Z.
    public readonly struct TailPose
    {
        public const float Root=.34f, Segment=.56f;
        public readonly Vector4 A,B,C,D;
        public TailPose(float seconds,float power)
        {
            float phase=seconds*2*PI*1.45f;
            float beat=.12f+.88f*Sat(power);
            Vector4 bone=new Vector4(1,0,0,0);
            Vector4 Joint(int i)
            {
                float z=Root+Segment*i;
                float turn=(.155f+.128f*i)*beat*Sin(phase-i*.74f);
                float c=Cos(turn),s=Sin(turn);
                // The pivot rides on the previous segment. The tip therefore follows
                // an arc and never slides apart or telescopes through the root.
                const float y=-.034f;
                return bone=new Vector4(c,s,bone.Z+(bone.X-c)*y+(bone.Y-s)*z,
                    bone.W+(bone.X-c)*z-(bone.Y-s)*y);
            }
            A=Joint(0);B=Joint(1);C=Joint(2);D=Joint(3);
        }
        // Same smooth hinge weights as FleetSurface. This reference pose also runs in the geometry checks.
        public Vector3 Bend(Vector3 p)
        {
            float t=(p.Z-Root)/Segment;
            Vector4 axis=new Vector4(1,0,0,0);
            float Ease(float f){f=Sat(f);return f*f*(3-2*f);}
            axis=Vector4.Lerp(axis,A,Ease(t+.5f));
            axis=Vector4.Lerp(axis,B,Ease(t-.5f));
            axis=Vector4.Lerp(axis,C,Ease(t-1.5f));
            axis=Vector4.Lerp(axis,D,Ease(t-2.5f));
            return new Vector3(p.X,axis.X*p.Y+axis.Y*p.Z+axis.Z,axis.X*p.Z-axis.Y*p.Y+axis.W);
        }
    }

    public static partial class Stage
    {
        public static readonly Vector3 RadarMount=new Vector3(.1f,1.305f,-1.31f);

        // The same visual parts are fitted to the preview, the player's ship and a remote pilot.
        internal static void Airframe(IStage v,Hull h,Vector3 p,Quaternion q,float scale,float time,float power,uint tint=0xffffff)
        {
            Vector3 size=new Vector3(scale);
            var art=q*ArtRotation(h);
            if(h.Key=="Venom_Crest")
            {
                var bend=new TailPose(time,power);
                v.Mesh(h.Key,p,art,size,tint,bend);
                v.Mesh("caudal",p,art,size,tint,bend);
                v.Mesh("venom-veins",p,art,size,tint,bend);
                return;
            }
            if(h.Key!="Striker")
            {
                v.Mesh(h.Key,p,art,size,tint);
                if(h.Key=="Aether_Sphere")
                {
                    var q1=q*Rot(Z,29*time);
                    v.Mesh("orbit",p,q1,size,tint);
                    v.Mesh("orbit-lights",p,q1,size,tint);
                }
                return;
            }
            // The new closed Striker shell replaces the damaged exterior. No overdraw
            // from the old 17k triangles and no second set of 2K textures under it.
            v.Mesh("armour",p,q,size,tint);
            v.Mesh("visor",p,q,size,tint);
            v.Mesh("beacons",p,q,size,tint);
            var mount=p+q.Apply(RadarMount*scale);
            var spin=q*Rot(Y,19+time*102)*Rot(X,-19);
            v.Mesh("array",mount,spin,size,tint);
            v.Mesh("receiver",mount,spin,size,tint);
        }
    }

    public sealed partial class Geometry
    {
        // Bake a crease-aware normal field only once per loaded ship. Share lighting across
        // UV splits, never weld UVs, and keep distinct normals across hard armour folds.
        internal void RefineNormals(bool hard)
        {
            var first=new Dictionary<Vector3,int>(Vertices.Count);
            var prev=new int[Vertices.Count];
            var weight=new float[Vertices.Count];
            for(int i=0;i<Vertices.Count;i++)
            {
                prev[i]=first.TryGetValue(Vertices[i],out int earlier)?earlier:-1;
                first[Vertices[i]]=i;
            }
            for(int i=0;i<Indices.Count;i+=3)
            {
                int a=Indices[i],b=Indices[i+1],c=Indices[i+2];
                var area=Vector3.Cross(Vertices[b]-Vertices[a],Vertices[c]-Vertices[a]).Length();
                float w=Min(.20f,Sqrt(area));
                weight[a]+=w;weight[b]+=w;weight[c]+=w;
            }
            var raw=Normals.ToArray();
            float cutoff=hard?.82f:.64f;
            for(int i=0;i<raw.Length;i++)
            {
                var n=raw[i];var sum=Vector3.Zero;
                for(int j=first[Vertices[i]];j>=0;j=prev[j])
                    if(Vector3.Dot(n,raw[j])>cutoff)sum+=raw[j]*weight[j];
                if(sum.LengthSquared()>1e-10f)Normals[i]=Unit(Vector3.Lerp(n,Unit(sum),hard?.72f:.87f));
            }
        }
    }
}

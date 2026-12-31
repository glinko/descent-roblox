using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public static partial class Stage
    {
        public static Geometry Sepal(bool veins)
        {
            // A fluted, double-sided chitin plate with a central vein. Its origin
            // is the hinge. The six plates spread radially to expose the eye.
            var g=new Geometry{Glow=veins};
            Vector3 Ridge(float t)=>new Vector3(.62f*Sin(PI*t),2.35f*Sin(PI*t)-1.12f*t,t*6.6f);
            Vector3 Edge(float t,float side)=>Ridge(t)+X*side*(.11f+1.73f*Sin(t*PI))-
                Y*(.17f+.82f*Sin(PI*t))+Z*(side*.31f);
            for(int k=0;k<10;k++)
            {
                float u=k*.1f,v=(k+1)*.1f;
                var a=Ridge(u);var b=Ridge(v);
                if(veins)g.Rod(a,b,.092f,0xffffff,5);
                for(int side=-1;side<=1;side+=2)
                {
                    var c=Edge(u,side);var d=Edge(v,side);
                    if(veins)
                    {
                        if(k%2==1)g.Rod(a,Vector3.Lerp(b,d,.86f),.07f,0xffffff,4,.024f);
                        if(k>=7)g.Rod(c,d,.082f,0xffffff,4);
                    }
                    else
                    {
                        uint shell=side==1?0x77568cu:0x41385au;
                        g.Tri(a,c,b,shell);g.Tri(c,d,b,0x382850);
                        g.Tri(b,c,a,0x826294);g.Tri(b,d,c,0x725786);
                    }
                }
            }
            return g;
        }

        static void DrawListener(Sortie game,IStage view)
        {
            var foe=game.Listener;
            float t=game.Time,bloom=game.Petals;
            var pos=foe.Pos;
            var face=Face(game.Charging || game.CoreOpen?game.Bearing:game.P.Pos-pos);
            uint color=foe.Flash>.074f?0xf1fcffu:game.CoreOpen?0x49f5fbu:game.Charging?0xff415cu:0xd77bffu;
            for(int i=0;i<6;i++)
            {
                var radial=face*Rot(Z,60*i+t*21);
                var hinge=pos+radial.Apply(Y*2.1f-Z*2.25f);
                var q=radial*Rot(X,11-bloom*59+Sin(t*3+i)*2.5f);
                view.Mesh("sepal",hinge,q,Vector3.One);
                view.Mesh("sepal-lit",hinge,q,Vector3.One,color);
                var spine=hinge+radial.Apply(Y*1.65f-Z);
                view.Mesh("plume",spine,radial*Rot(X,19+Sin(t*4+i)*14),new Vector3(.35f,.35f,5.3f),color);
            }
            var eye=pos+face.Apply(Z*(1.05f+bloom*.65f));
            view.Mesh("orb",eye,face,new Vector3(2.32f,2.32f,2.1f),game.CoreOpen?0x16bacfu:color);
            view.Mesh("orb",eye+face.Apply(Z*1.43f),face,new Vector3(.56f,1.93f,1.16f),0xfff5db);
            view.Mesh("ring",pos,face*Rot(Y,Sin(t*2)*25),new Vector3(5.4f+bloom*.94f),color);
            if(!game.Charging)return;
            float charge=(game.Beat-Sortie.MarkAt)/(float)(Sortie.ReleaseAt-Sortie.MarkAt);
            for(int j=-1;j<=1;j++)
            {
                var ray=game.BoltRay(j);
                float d=game.Map.Ray(pos,ray,110);
                view.Mesh("orb",pos+ray*(d*.5f),Face(ray),new Vector3(.04f+.07f*charge,.04f+.07f*charge,d*.5f),0xff4564);
                view.Mesh("ring",pos+ray*d,Face(ray),new Vector3(2.8f-1.9f*charge),0xffad6c);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Geometry
    {
        internal void OpticVertex(Vector3 p)=>Add(p,p,new Vector2(p.X,p.Y),0xffffff);
        internal void OpticStrip(int a,int b,int ring,bool pole)
        {
            Index(a);Index(a+ring);Index(b+ring);
            if(pole)return;
            Index(a);Index(b+ring);Index(b);
        }

        // Continuous skin over each shaft. Its cross section is a rounded square
        // inscribed in a 20 m cell. The cut corners stay outside the camera sweep.
        static List<Geometry> IrisShell(Level l)
        {
            var shell=new Geometry{Texture="vitreous"};
            var parts=new List<Geometry>{shell};
            var axes=Cell.Axes;
            bool Straight(Cell c,int i)
            {
                for(int j=0;j<6;j++)
                    if(l.Cells.Contains(c+axes[j])!=(j/2==i))return false;
                return true;
            }
            foreach(var cell in l.Cells)
            {
                if(shell.Vertices.Count>63000){shell=new Geometry{Texture="vitreous"};parts.Add(shell);}
                int axis=-1;
                for(int j=0;j<3;j++)if(Straight(cell,j)){axis=j;break;}
                if(axis>=0)
                {
                    var forward=axes[axis*2].Center/20;
                    bool start=!Straight(cell+axes[axis*2+1],axis);
                    bool end=!Straight(cell+axes[axis*2],axis);
                    var right=axis==0?Y:X;var up=Vector3.Cross(forward,right);
                    for(int face=0;face<4;face++)
                    {
                        Vector3 a=face==0?right:face==1?up:face==2?-right:-up;
                        Vector3 b=Vector3.Cross(forward,a);
                        const int slices=12;
                        int first=shell.Vertices.Count;
                        for(int j=0;j<=slices;j++)
                        {
                            float angle=(2f*j/slices-1)*PI*.25f,tan=Tan(angle);
                            var corner=(a+b*tan)*10;
                            // Only the outer 4m of each edge curve towards the next face.
                            float h=Max(0,(Abs(tan)-.6f)*2.5f);
                            var arc=corner*(1-.116f*h*h);
                            var normal=-Unit(a+b*Sign(tan)*h*h);
                            void Row(float z,Vector3 p)
                            {
                                var at=cell.Center+p+z*forward;
                                shell.Add(at,normal,new Vector2((float)j/slices,Vector3.Dot(at,forward)/20),0xffffff);
                            }
                            Row(-10,start?corner:arc);
                            Row(-7,arc);Row(7,arc);
                            Row(10,end?corner:arc);
                            if(j==0)continue;
                            for(int k=0;k<3;k++)
                            {
                                int p=first+(j-1)*4+k;
                                shell.Index(p);shell.Index(p+1);shell.Index(p+5);
                                shell.Index(p);shell.Index(p+5);shell.Index(p+4);
                            }
                        }
                    }
                    continue;
                }
                foreach(var face in axes)
                {
                    if(l.Cells.Contains(cell+face))continue;
                    var n=-face.Center/20;
                    var u=Abs(n.Y)>.9f?X:Unit(Vector3.Cross(Y,n));
                    var v=Vector3.Cross(n,u);
                    shell.Panel(cell.Center-n*10,u*10,v*10,0x555555);
                }
            }
            return parts;
        }
    }
}

using System;
using System.Numerics;
using System.Collections.Generic;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    public sealed partial class Geometry
    {
        static readonly uint[] Basalt={0x415674,0x48586c,0x45526a,0x54647d,0x445675};
        static readonly uint[] Oxide={0x98503a,0x815346,0x744239,0x875140,0x7d453a};
        static readonly uint[] Slate={0x3b645f,0x335760,0x526771,0x405d60,0x4b676e};

        // Trim only solid/solid corners. The bevel stops before the collision sphere can reach its face.
        static void Fillet(Level l,Cell c,Cell face,Vector3 p,Vector3 n,Geometry g,uint tint)
        {
            foreach(var side in Cell.Axes)
            {
                if(face.GetHashCode()>=side.GetHashCode() || l.Cells.Contains(c+side))continue;
                Vector3 b=-side.Center/Level.Size;
                if(Vector3.Dot(n,b)!=0)continue;
                var edge=p-b*10;
                var along=Unit(Vector3.Cross(b,n))*10;
                var u=edge+b*4.6f;var v=edge+n*4.6f;
                var center=edge+(b+n)*(2.05f+.43f*((c.GetHashCode()&7)/7f));
                g.Tri(u-along,v-along,center,tint);g.Tri(v-along,v+along,center,tint);
                g.Tri(v+along,u+along,center,tint);g.Tri(u+along,u-along,center,tint);
                g.Tri(edge+along,u+along,v+along,tint);g.Tri(edge-along,v-along,u-along,tint);
            }
        }
        static void Outcrop(Geometry shell,Geometry glow,Vector3 p,Vector3 u,Vector3 v,Vector3 n,Random rng,bool hot)
        {
            float R()=>(float)rng.NextDouble();
            uint baseColor=hot?0xe96b2au:0x247891u, tip=hot?0xffd06bu:0x76fff3u;
            var cluster=p+u*(R()*7-3.5f)+v*(R()*8-4);
            for(int i=-1;i<=1;i++)
            {
                float h=i==0?2.25f:1.12f+R()*.68f;
                var a=cluster+i*u*.72f;
                var b=a+n*h+u*(i*.8f+R()-.5f)+v*(R()*2-1);
                shell.Rod(a,b,.44f*h,baseColor,5,.23f*h);
                glow.Rod(b,b+(b-a)*.20f,.23f*h,tip,5,0);
                glow.Rod(a+u*.23f*h,b+u*.23f*h,.045f,tip,3);
            }
        }

        static void Machinery(Geometry shell,Geometry glow,Vector3 p,Vector3 n,Vector3 u,Vector3 v,int pattern,uint light)
        {
            var a=p+n*.34f;
            if(pattern==0)
            {
                // Fan well, inset vanes, standoff ring, amber inspection marks.
                shell.Panel(a,u*5.85f,v*5.43f,0x101e30);
                shell.Ring(a+n*.39f,n,4.4f,.65f,0x52627a,12);
                glow.Ring(a+n*.75f,n,4.85f,.078f,light,12);
                for(int k=0;k<8;k++)
                {
                    var ray=Rot(n,45*k).Apply(u);var tangent=Vector3.Cross(n,ray);
                    var hub=a+n*.5f;
                    shell.Tri(hub+ray*.5f,hub+ray*3.71f,hub+tangent*1.92f+ray*2.9f,0x738497);
                    shell.Tri(hub+ray*.5f,hub+tangent*1.92f+ray*2.9f,hub+tangent*.8f,0x35465a);
                }
                glow.Ring(a+n*.64f,n,.8f,.14f,light,8);
            }
            else if(pattern<=4)
            {
                shell.Panel(a-v*2.8f,u*9.7f,v*1.74f,0x131c27);
                for(int j=0;j<2;j++)
                {
                    var pipe=a+n*.57f-v*(2.09f+j*1.46f);
                    shell.Rod(pipe-u*9.8f,pipe+u*9.8f,.56f,j==1?0x58697fu:0x937452u,6);
                    for(int s=-1;s<=1;s+=2)
                        shell.Panel(pipe+n*.57f+u*s*7,u*.39f,v*.7f,0x203043);
                }
                for(int i=0;i<6;i++)
                    glow.Panel(a-v*1.42f-u*(4+.79f*i)+n*.07f,u*.14f,v*.21f+u*.17f,light);
            }
            else if(pattern<=9)
            {
                shell.Panel(a,u*5.25f,v*3.9f,0x233447);
                for(int i=-4;i<=4;i++)
                {
                    float y=.73f*i;
                    shell.Panel(a+v*y+n*.32f,u*4.85f,v*.234f+n*.17f,0x4a5b71);
                }
                glow.Panel(a+n*.12f-u*5.15f,u*.065f,v*3.38f,light);
            }
        }

        static void Landmarks(Level l,List<Geometry> batches)
        {
            var metal=new Geometry();var lit=new Geometry{Glow=true};
            void Brace(Vector3 pos,Vector3 axis,uint accent,int repeats)
            {
                for(int i=0;i<repeats;i++)
                {
                    var at=pos+axis*(i*3.5f);
                    metal.Ring(at,axis,9.42f,.56f,0x394862,8);
                    lit.Ring(at+axis*.59f,axis,9.41f,.115f,accent,8);
                }
            }
            if(l.World==Region.Hollow || l.World==Region.Rift)
            {
                Brace(Level.Origin+Z*31,Z,0xf7b151,3);
                if(l.World==Region.Hollow)
                {
                    Brace(Level.Spindle-Y*52,-Y,0xff914b,2);
                    Brace(Level.Sill-Z*16,Z,l.Lift?0x60ffdcu:0xff5843u,2);
                    Brace(Level.Sill+Z*16,Z,l.Lift?0x60ffdcu:0xff5843u,2);
                    if(!l.Lift)
                        foreach(int side in new[]{-1,1})
                        {
                            var plug=Level.Sill+Z*(side*11.6f);
                            lit.Rod(plug-X*5-Y*5,plug+X*5+Y*5,.22f,0xff8a41);
                            lit.Rod(plug-X*5+Y*5,plug+X*5-Y*5,.22f,0xff8a41);
                        }
                    // Drilling marks around the two entrances, at the perimeter of the chambers.
                    Brace(Level.Lens+X*52,X,0xff993e,2);
                    Brace(Level.Mine+Z*52,Z,0x65fff2,2);
                }
            }
            else if(l.World==Region.Nexus)
            {
                Brace(Level.Origin+Z*31,Z,0x5fffee,2);
                Brace(Level.Foundry+Z*51,Z,0xff9843,3);
                Brace(Level.Portal+Y*31,Y,0xa88bff,2);
            }
            else if(l.World==Region.Sector)
            {
                Brace(Level.Radiator+X*52,X,0x9f88ff,2);
                Brace(Level.Dock-Z*31,-Z,0xffc14f,2);
            }
            // Radial heat exchangers are fixed to the solid cap, leaving the room clear for combat.
            if(l.World==Region.Nexus || l.World==Region.Sector)
            {
                bool forge=l.World==Region.Nexus;
                Vector3 axis=forge?Y:-Y,origin=(forge?Level.Foundry:Level.Radiator)-axis*(forge?29:49);
                uint color=forge?0xff9542u:0x64edffu;
                for(int k=0;k<4;k++)
                {
                    metal.Ring(origin,axis,8+k*5,.74f,0x415574,24);
                    lit.Ring(origin+axis*.25f,axis,8.85f+k*5,.18f,color,24);
                }
                for(int i=0;i<24;i++)
                {
                    var ray=Rot(Y,i*15f).Apply(X);
                    metal.Rod(origin+ray*6,origin+ray*27,.67f,0x65768c,5);
                    lit.Rod(origin+axis*.75f+ray*18,origin+axis*.75f+ray*25,.18f,color,4);
                }
            }
            if(metal.Indices.Count>0)batches.Add(metal);
            if(lit.Indices.Count>0)batches.Add(lit);
        }
    }
}

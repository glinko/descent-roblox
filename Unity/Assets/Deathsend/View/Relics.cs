using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    public static partial class Stage
    {
        // These recovered hulls live in two compact batches each. They never evict a pilot mesh.
        static readonly string[] relicIds={"","relic-vega","relic-ray","relic-blue"};
        static readonly string[] relicLamps={"","vega-light","ray-light","blue-light"};
        public static string RelicKey(int model,bool hot)=>hot?relicLamps[model]:relicIds[model];
        public static Geometry Relic(int model,bool hot)
        {
            var g=new Geometry{Glow=hot};
            uint skin=model==1?0xeb6741u:model==2?0x55b1afu:0x7494fcu;
            uint light=model==1?0xffbb59u:model==2?0x66ffccu:0x9eccffu;
            if(!hot)
            {
                g.Rod(-Z*1.1f,Z*.54f,.53f,Graphite,8,.48f);
                g.Rod(Z*.54f,Z*1.69f,.48f,Silver,8,.056f);
                g.Rod(Z*.35f+Y*.25f,-Z*.49f+Y*.31f,.26f,0x16344a,6,.44f);
                g.Disc(-Z*1.1f,-Z,.54f,Graphite,8);
                g.Disc(-Z*.49f+Y*.31f,-Z,.44f,Steel,6);
            }
            for(int k=-1;k<=1;k+=2)
            {
                Vector3 Pt(float a,float b,float c)=>X*k*a+Y*b+Z*c;
                var nozzle=Pt(model==1?.78f:.58f,-.07f,-1.28f);
                if(hot)
                {
                    g.Disc(nozzle-Z*.015f,-Z,.181f,light,12);
                    g.Ring(nozzle,Z,.222f,.024f,light);
                    g.Rod(Pt(.17f,.51f,.26f),Pt(.3f,.58f,-.37f),.036f,light);
                }
                else
                {
                    g.Rod(nozzle,nozzle+Z*1.27f,.282f,Steel,10,.15f);
                    g.Disc(nozzle,-Z,.28f,Rubber,10);
                    g.Plate(new[]{Pt(.13f,.24f,-1.16f),Pt(.8f,.17f,-1.1f),Pt(.84f,.1f,-.22f),Pt(.23f,.16f,1.22f)},.3f,skin);
                }
                if(model==1)
                {
                    // Split sweep, twin booms and upright stabilisers.
                    if(!hot)
                    {
                        g.Plate(new[]{Pt(.66f,.08f,-.94f),Pt(1.5f,.05f,-.58f),Pt(1.6f,.13f,1.33f),Pt(.49f,.08f,.06f)},.23f,Ice);
                        g.Rod(Pt(1.41f,0,-.78f),Pt(1.57f,.08f,1.48f),.22f,skin,6,.03f);
                        g.Rod(nozzle+Z*.26f,nozzle+Y*.98f,.23f,skin,4,.042f);
                    }
                    else g.Rod(Pt(1.52f,.18f,-.32f),Pt(1.58f,.21f,1.07f),.031f,light);
                }
                else if(model==2)
                {
                    if(!hot)
                    {
                        g.Plate(new[]{Pt(.24f,.15f,.92f),Pt(1.43f,.22f,.39f),Pt(2.1f,.55f,-.77f),Pt(.58f,.1f,-.62f)},.155f,skin);
                        g.Plate(new[]{Pt(.5f,.16f,.66f),Pt(1.44f,.27f,.18f),Pt(1.74f,.45f,-.46f),Pt(.65f,.17f,-.23f)},.11f,Graphite);
                        g.Rod(Pt(.23f,0,-.62f),Pt(.16f,0,-2.12f),.12f,Silver,6,.03f);
                    }
                    else g.Rod(Pt(1.45f,.25f,.39f),Pt(2.1f,.56f,-.77f),.041f,light);
                }
                else
                {
                    var arc=Pt(.91f,0,-.16f);
                    if(!hot)
                    {
                        g.Ring(arc,X,.92f,.17f,skin,22);
                        g.Ring(arc,X,.75f,.086f,Silver,20);
                        for(int j=0;j<3;j++)g.Rod(arc,arc+Rot(X,120*j).Apply(Y*.84f),.065f,Steel);
                        g.Rod(arc-X*.45f,arc+X*.45f,.23f,Steel,12);
                    }
                    else g.Ring(arc+X*k*.165f,X,.91f,.042f,light,24);
                }
            }
            return g;
        }
        static void RecoveryModel(IStage v,int n,Vector3 p,Quaternion q,float scale)
        {
            v.Mesh(RelicKey(n,false),p,q,new Vector3(scale));
            v.Mesh(RelicKey(n,true),p,q,new Vector3(scale));
        }
    }
}

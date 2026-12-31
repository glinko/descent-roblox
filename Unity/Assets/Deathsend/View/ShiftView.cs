using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Geometry
    {
        // Static props stay on the rim of the playable rock volume. The bore,
        // cross and fractured lining line up with the solid cell in the map.
        static void FaultWorks(Level l,List<Geometry> batches)
        {
            var steel=new Geometry();
            var light=new Geometry{Glow=true};
            const uint amber=0xffac48, mint=0x5bf3dc, violet=0xb190ff;
            void Collar(Vector3 center,Vector3 axis,float radius,uint hue,int sides=12)
            {
                steel.Ring(center,axis,radius,.55f,0x283748,sides);
                steel.Ring(center+axis*1.1f,axis,radius,.39f,0x827363,sides);
                light.Ring(center,axis,radius-.48f,.112f,hue,sides);
                for(int j=0;j<4;j++)
                {
                    var dir=Rot(axis,90*j+22.5f).Apply(Abs(axis.Y)>.8f?X:Y);
                    var at=center+dir*(radius-.4f);
                    light.Rod(at-axis*1.6f,at+axis*1.65f,.23f,hue,5);
                }
            }
            // Return junction and hatch. A circle of guide lamps leads back to the airlock.
            Collar(Level.Origin+Z*38,Z,9.35f,mint);
            Collar(Level.Origin+Z*68,Z,9.35f,mint);
            Collar(Level.Origin,Z,10,mint,16);
            Collar(Level.Spindle-Y*34,Y,9.36f,l.Sealed?0xff4f35u:mint);
            if(l.Sealed)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var cap=Level.Fracture+Y*side*12;
                    for(int i=0;i<8;i++)
                    {
                        var radial=Rot(Y,45*i).Apply(X);
                        var tangent=Rot(Y,90).Apply(radial);
                        steel.Rod(cap+radial*8,cap+radial*4+tangent*1.4f+Y*side*1.8f,2.48f,0x925537,5,.49f);
                    }
                    for(int k=-1;k<=1;k+=2)light.Rod(cap-X*4-Z*k*4+Y*side*2,cap+X*4+Z*k*4+Y*side*2,.25f,0xff4833);
                }
            }
            else Collar(Level.Fracture,Y,9.4f,mint);
            // Lower drilling rig. The three jaws point at the buried motor.
            var pit=Level.Bore-Y*26;
            for(int i=0;i<3;i++)
            {
                var arm=Rot(Y,i*120+15).Apply(X);
                steel.Rod(pit+arm*19,pit+arm*19+Y*13,1.55f,0x45647c,7,1.13f);
                steel.Rod(pit+arm*19+Y*13,pit+arm*9+Y*6,1.38f,0xde8245,7,.53f);
                light.Rod(pit+arm*19+Y*12,pit+arm*19+Y*14,1.28f,amber,7);
                Collar(pit+Y*i*2,Y,8+i*2,i==1?amber:mint);
            }
            steel.Rod(pit-Y*4,pit+Y*8,7,0x39434c,12,4);
            light.Ring(pit+Y*8,Y,4,.45f,amber);
            // Mark the two tunnels from both directions.
            Collar(Level.Bore+X*39,X,9.4f,mint);
            Collar(Level.Bore-X*39,X,9.4f,amber);
            Collar(Level.Lens-Z*39,Z,9.4f,amber);
            Collar(Level.Lens+Z*37,Z,9.4f,amber);
            Collar(Level.Basin-Z*56,Z,9.4f,mint);
            Collar(Level.Basin+Y*55,Y,9.4f,amber);
            Collar(Level.Basin+Y*65,Y,9.4f,amber);
            // A descending crown of mineral spires. Leave a central flight corridor.
            for(int i=0;i<26;i++)
            {
                var radial=Rot(Y,360*i/26f).Apply(X);
                var bed=Level.Basin+radial*(35+5*Sin(i*9))-Y*47;
                var tip=bed-radial*3+Y*(14+15*(1+Cos(i*2.6f)));
                steel.Rod(bed,tip,4.5f,i%2==0?0xa34c32u:0x693243u,6,1.85f);
                light.Rod(tip,tip+Y*(3+i%5),1.87f,amber,6,0);
                light.Rod(bed-radial*4.5f,tip-radial*1.85f,.33f,0xff6530,4);
            }
            for(int j=0;j<3;j++)light.Ring(Level.Basin-Y*(40-j*4),Y,16+j*6,.43f,j==1?0xff6a28u:amber,22);
            Collar(Level.Basin+Y*20,Y,10.7f,mint);
            Collar(Level.At(-10,1,-3),Y,9.3f,violet);
            Collar(Level.Spindle-X*58,X,9.34f,violet);
            Collar(Level.Spindle+X*58,X,9.34f,mint);
            batches.Add(steel);batches.Add(light);
        }
    }

    public static partial class Stage
    {
        public static Geometry Shale()
        {
            var g=new Geometry{Texture="basalt"};
            for(int i=0;i<7;i++)
            {
                Vector3 Point(int k)=>Rot(Y,k*360f/7).Apply(X*(.86f+.14f*Sin(8*(k%7))))+Y*(.16f*Cos(k%7));
                var a=Point(i);var b=Point(i+1);
                g.Tri(a,b,Y*.81f+X*.24f,i%2==0?0xe18848u:0x776251u);
                g.Tri(b,a,-Y*.68f-Z*.22f,0x6d4c41);
            }
            return g;
        }
        static void FaultEffects(Sortie g,IStage view)
        {
            float t=g.Time;
            var ship=g.P.Pos;
            void Glow(Vector3 a,Vector3 size,uint c)=>view.Mesh("orb",a,I,size,c);
            void Ring(Vector3 a,Quaternion rotation,float radius,uint color)=>view.Mesh("ring",a,rotation,new Vector3(radius),color);
            if(Distance(ship,Level.Bore)<140)
            {
                if(!g.Rupture)
                {
                    Ring(Level.Bore,Rot(X,90),7.7f,0x54ffe2);
                    Ring(Level.Bore,Rot(Y,t*38)*Rot(X,62),4.6f,0xffab39);
                    Glow(Level.Bore,new Vector3(1.3f,2.1f,1.3f),0xffca6a);
                }
                else if(g.QuakeAge<3)
                {
                    // Tumble once, hit the floor, lose energy on the rebound.
                    for(int i=0;i<23;i++)
                    {
                        float age=Max(0,g.QuakeAge-i%7*.078f);
                        float hit=1.5f+.08f*(i%5);
                        float u=age/hit;
                        float height=u<1?26-53*u*u:-27+Max(0,(u-1)*(1.46f-u))*104;
                        var point=Level.Bore+Y*height+Rot(Y,137*i).Apply(X*(3+i%5+Min(2,age)*(3+i%4)));
                        float size=(.7f+.22f*(i%6))*Sat(3-g.QuakeAge);
                        view.Mesh("shale",point,Rot(X,i*13+age*143)*Rot(Y,i+age*215),new Vector3(size*1.25f,size,size*.82f));
                    }
                }
            }
            if(!g.Rupture)return;
            if(!g.Carrying && Distance(ship,Level.Lens)<122)
            {
                var here=Level.Lens+Y*Sin(t*2)*.54f;
                var spin=Rot(Y,32*t)*Rot(X,21);
                Ring(here,spin,4.3f,0xffbc57);
                Ring(here,spin*Rot(X,90),5.4f,0xff8d35);
                for(int j=-1;j<=1;j++)
                    view.Mesh("orb",here+spin.Apply(Y*j*.95f),spin,new Vector3(1.57f,.72f,1.57f),j==0?0xff7136u:0xffec9fu);
            }
            if(Distance(ship,Level.Origin)<100)
            {
                Ring(Level.Origin,Rot(Z,33*t),7.5f,0x91ffd1);
                for(int i=0;i<6;i++)
                    Glow(Level.Origin+Rot(Z,60*i+33*t).Apply(X*8),new Vector3(.33f,.33f,1.2f),0xbefffc);
            }
            foreach(bool east in BothVents)
            {
                var a=east?Sortie.EastVent:Sortie.WestVent;
                if(Distance(ship,a)>98)continue;
                var axis=east?Y:Z;
                float phase=g.VentPhase(east);
                bool live=g.VentLive(east);
                uint tint=live?0xff4b27u:phase>.55f?0xffbc42u:0x56fada;
                for(int i=0;i<4;i++)
                {
                    var d=Rot(axis,90*i).Apply(X);
                    Glow(a+d*8.4f,new Vector3(.48f),tint);
                    if(!live)continue;
                    view.Mesh("orb",a+d*4.75f+axis*Sin(13*t+i)*1.2f,Face(d),new Vector3(.33f,.43f,4.4f),tint);
                }
            }
        }
        static readonly bool[] BothVents={true,false};
    }

    public static partial class Interface
    {
        static void ShiftHud(Session s,IOverlay ui)
        {
            var g=s.Game;
            float m=s.Width*.5f;
            uint tint=g.Remaining<12?Red:Gold;
            ui.Rect(m-192,24,384,76,Ink,.94f);
            ui.Text($"ШЛЮЗ   /   {g.Remaining:F1} с",m,29,25,tint,.5f,true);
            ui.Text(g.Carrying?"ЗАПИСЬ НА БОРТУ":g.Salvage?"TAB    /    БЕЗ ЗАПИСИ":"TAB    /    К САМОПИСЦУ",m,65,15,White,.5f,true);
            ui.Rect(m-192,96,384*Sat(g.Remaining/Sortie.EscapeSeconds),4,tint);
            if(g.QuakeAge<1.6f)
            {
                float strength=Sat(1.6f-g.QuakeAge);
                ui.Rect(0,0,s.Width,6,Gold,.9f*strength);
                ui.Rect(0,s.Height-6,s.Width,6,Gold,.9f*strength);
            }
            if(!g.NearVent(out bool east))return;
            float u=g.VentPhase(east);
            bool hot=g.VentLive(east);
            uint c=hot?Red:u>.55f?Gold:Cyan;
            float x=s.Width-246;
            ui.Rect(x,114,220,61,Ink,.93f);
            ui.Text(hot?"ВЫБРОС   /   X   ТОРМОЗ":"ОКНО ПРОЛЁТА",x+110,120,15,c,.5f,true);
            ui.Text(hot?$"До конца   {(1-u)*4:F1} с":$"До выброса   {(.68f-u)*4:F1} с",x+110,143,15,White,.5f);
            ui.Rect(x,172,220*(hot?(1-u)/.32f:1-u/.68f),3,c);
        }
    }
}

using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Geometry
    {
        public static Geometry Ram()
        {
            var g=new Geometry();
            for(int j=0;j<5;j++)
            {
                var d=Y*(j*1.33f);
                g.Rod(d,d+Y*1.33f,j==0?9.6f:7.5f,j==0?0xd96735u:j==2?0x1a1b29u:0x644641u,8,j==0?9.6f:7);
                g.Ring(d,Y,j==0?9.6f:7.45f,.16f,0xe49556,8);
            }
            for(int j=0;j<8;j++)
            {
                var a=Rot(Y,45*j).Apply(X*9.6f);
                var b=Rot(Y,45*j+45).Apply(X*9.6f);
                g.Tri(Vector3.Zero,a,b,0x843322);g.Tri(Vector3.Zero,b,a,0x843322);
            }
            return g;
        }
        static void FoundryShell(Level l,List<Geometry> list)
        {
            var light=new Geometry{Glow=true};var beams=new Geometry();
            list.Add(beams);list.Add(light);
            var rand=new System.Random(427);
            foreach(var cell in l.Cells)
            {
                var pos=cell.Center;
                bool hot=Level.Molten(pos);
                if(!hot && cell.B<3)continue;
                foreach(var side in Cell.Axes)
                {
                    if(l.Cells.Contains(cell+side))continue;
                    if(light.Vertices.Count>53500){light=new Geometry{Glow=true};list.Add(light);}
                    if(beams.Vertices.Count>53000){beams=new Geometry();list.Add(beams);}
                    var n=-side.Center/20;
                    var u=Abs(n.Y)>.8f?X:Unit(Vector3.Cross(n,Y));
                    var v=Vector3.Cross(n,u);
                    var center=pos-n*8.83f;
                    if(hot)
                    {
                        if(n.Y>.8f)
                        {
                            light.Panel(center,u*10,v*10,0xad270fu);
                            for(int i=0;i<12;i++)
                            {
                                var k=center+u*((float)rand.NextDouble()*18-9)+v*((float)rand.NextDouble()*18-9)+n*(.06f+.003f*i);
                                light.Panel(k,u*(.4f+rand.Next(2)),v*(.21f+.4f*rand.Next(5)),i%3==0?0xffd062u:0xff5819u);
                            }
                        }
                        else if(rand.Next(3)!=0)
                        {
                            var a=center-u*10;
                            for(int i=1;i<=5;i++)
                            {
                                var b=center+u*(i*4-10)+v*(i==5?0:rand.Next(-5,6));
                                light.Rod(a,b,.43f,0xcd3712,4);
                                light.Rod(a+n*.37f,b+n*.37f,.115f,0xffb339,4);a=b;
                            }
                        }
                    }
                    else
                    {
                        beams.Panel(center,u*10,v*.9f,0x0f314b);
                        light.Panel(center+n*.08f,u*9.93f,v*.14f,0x19c9ff);
                    }
                }
            }
            foreach(var at in Level.Presses)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    var c=at+X*j*9.6f;
                    beams.Rod(c-Y*10,c+Y*10,.72f,0x694336,8);
                    for(int k=-4;k<=4;k++)
                        light.Rod(c-X*j*.72f+Y*k*2-Z*.24f,c-X*j*.72f+Y*(k*2+.76f)-Z*.24f,.17f,0xffaf37,4);
                }
            }
        }
    }
    public static partial class Stage
    {
        static void FoundryFlight(Session s,IStage v)
        {
            var g=s.Game;
            var p=g.P;
            float t=g.Time;
            void Ball(Vector3 a,float r,uint col)=>v.Mesh("orb",a,Quaternion.Identity,new Vector3(r),col);
            void Ring(Vector3 a,Quaternion q,float r,uint col)=>v.Mesh("ring",a,q,new Vector3(r),col);
            void Ray(Vector3 a,Vector3 b,float w,uint col)=>v.Mesh("orb",(a+b)*.5f,Face(b-a),new Vector3(w,w,Distance(a,b)*.51f),col);
            for(int i=0;i<Level.Presses.Length;i++)
            {
                var at=Level.Presses[i];
                if(Distance(p.Pos,at)>172)continue;
                float gap=g.GapAtPress(i);
                for(int side=-1;side<=1;side+=2)
                {
                    var a=at+Y*(side*gap);
                    v.Mesh("forge-ram",a,Rot(X,side>0?0:180),Vector3.One);
                    Ring(a,Rot(X,90),9.23f,gap>4?0x73fff8u:0xff451au);
                }
                Ring(at-Z*7,Rot(Z,t*37),9.54f,gap>4?0x3ca39fu:0xff6216u);
            }
            foreach(var pt in new[]{Level.ColdTap,Level.ChillRing,Level.Quench})
            {
                if(Distance(p.Pos,pt)>158)continue;
                for(int j=0;j<3;j++)
                {
                    var q=Rot(X,90)*Rot(Y,18*Sin(t+j*.7f));
                    Ring(pt+Y*(j-1)*4,q,13.4f,0x5fdaf3);
                }
            }
            if(g.Molten)
            {
                int seed=(int)Floor(p.Pos.Z/20);
                for(int i=0;i<45;i++)
                {
                    var a=new Vector3(Round(p.Pos.X/20)*20+Sin(i*41)*8.2f,
                        Round(p.Pos.Y/20)*20+((i+5*t)%18-9),20*(seed+i%7-2)+8*Cos(i*7));
                    Ray(a,a+Y*(.14f+(i%7)*.095f),.063f,i%3==0?0xffcc49u:0xf75614u);
                }
            }
            foreach(var ai in g.Smiths)
            {
                var enemy=ai.Body;var a=enemy.Pos;
                if(!enemy.Alive || Distance(a,p.Pos)>185)continue;
                bool tick=enemy.Type==Actor.Tick,cast=enemy.Type==Actor.Caster,medic=enemy.Type==Actor.Reclaimer;
                uint c=enemy.Flash>0?0xffffffu:tick?0xff3355u:cast?0xff8d25u:medic?0x49efc9u:0xff4812u;
                var q=Face(p.Pos-a);
                v.Mesh(tick?"kite":medic?"welder":cast?"bastion":"lance",a,q*Rot(Z,t*32),new Vector3(enemy.Radius*.82f),c);
                Ball(a+q.Apply(Z*enemy.Radius*.7f),.69f,c);
                for(int k=0;k<(tick?6:medic?3:cast?2:5);k++)
                {
                    var dir=q.Apply(Rot(Z,(cast?180:tick?60:medic?120:72)*k+t*32).Apply(X));
                    var foot=a+dir*(enemy.Radius+.32f);
                    if(medic)Ring(foot,q,1.8f,c);
                    if(cast)Ray(foot-q.Apply(Y*4),foot+q.Apply(Y*4),.42f,c);
                    if(tick)Ray(foot,foot-dir*.8f+q.Apply(Z*2),.21f,c);
                    if(!medic && !cast && !tick)Ring(foot,q,1.1f,c);
                }
                if(medic && ai.FlareUntil>g.Ticks)Ray(a,ai.Focus,.18f,0x45ffc2);
            }
            if(g.FlameWall)
            {
                for(int i=-5;i<=5;i++)
                {
                    var at=g.FireCenter+X*(i*1.85f);
                    Ray(at-Y*10,at+Y*(8+2*Sin(17*t+i)),.57f,i%2==0?0xff6e17u:0xdf310au);
                }
            }
            if(Distance(g.Goal,p.Pos)<154)
            {
                v.Mesh("offset-gem",g.Goal,Rot(Y,t*50),new Vector3(2));
                Ring(g.Goal,Rot(X,49)*Rot(Y,t*32),4,0xffbd59);
                Ring(g.Goal,Rot(Y,-37*t),4.3f,0xffefd7);
            }
        }
    }
    public static partial class Interface
    {
        static void FurnaceHud(Session s,IOverlay ui)
        {
            var g=s.Game;float x=s.Width*.5f;
            uint color=g.HotMetal?Red:g.InChill?Cyan:Gold;
            ui.Rect(x-164,25,328,62,Ink,.94f);
            ui.Text(g.InChill?"ОХЛАЖДЕНИЕ":g.Molten?"РАСПЛАВ":"КОРПУС",x-145,36,15,color,0,true);
            ui.Text(Round(g.HullHeat*100)+"%",x+145,36,16,White,1,true);
            ui.Rect(x-145,64,290,6,0x253951);ui.Rect(x-145,64,290*g.HullHeat,6,color);
            if(g.ClosestPress>=0)
            {
                bool open=g.GapAtPress(g.ClosestPress)>4;
                ui.Rect(x-104,94,208,32,Ink,.94f);
                ui.Text(open?"ПРЕСС   /   ОТКРЫТ":"ПРЕСС   /   СТОП",x,100,15,open?Cyan:Red,.5f,true);
            }
            foreach(var ai in g.Smiths)
            {
                var t=ai.Body;
                if(!t.Alive || ai.Attached || !g.Map.Visible(g.P.Pos,t.Pos))continue;
                var pt=s.Pixel(t.Pos,out float d);
                if(d<5 || d>146 || pt.X<99 || pt.X>s.Width-99 || pt.Y<213 || pt.Y>s.Height-110)continue;
                float y=pt.Y-Min(98,27+2100/d);
                ui.Rect(pt.X-67,y,134,28,Ink,.91f);
                ui.Text(Sortie.ForgeName(t.Type),pt.X,y+3,15,White,.5f,true);
                ui.Rect(pt.X-67,y+26,134*t.Hp/t.MaxHp,3,t.Type==Actor.Reclaimer?Cyan:Gold);
            }
        }
    }
}

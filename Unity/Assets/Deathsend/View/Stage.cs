using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public interface IStage
    {
        void Mesh(string id,Vector3 position,Quaternion rotation,Vector3 scale,uint tint=0xffffff,TailPose tail=default);
    }
    public static partial class Stage
    {
        public static Geometry Orb()
        {
            var g=new Geometry{Glow=true};
            Vector3 Point(float a,float b)=>new Vector3(Cos(a)*Cos(b),Sin(b),Sin(a)*Cos(b));
            for(int i=0;i<12;i++)for(int j=0;j<6;j++)
            {
                float k=PI/6,a=i*k,b=(j-3)*k;
                Vector3 v=Point(a,b),u=Point(a+k,b),w=Point(a+k,b+k),t=Point(a,b+k);
                g.Tri(v,t,w,0xffffff);g.Tri(v,w,u,0xffffff);
            }
            return g;
        }
        public static Geometry Loop()
        {
            var g=new Geometry{Glow=true}; g.Ring(Vector3.Zero,Z,1,.041f,0xffffff,24); return g;
        }
        // Venom Crest was exported with its central tail spike pointing forward.
        static Quaternion ArtRotation(Hull ship) => ship.Key=="Venom_Crest" ? Rot(Y,180) : Quaternion.Identity;

        public static void Draw(Session s,IStage view)
        {
            void Orb(Vector3 p,float size,uint c)=>view.Mesh("orb",p,Quaternion.Identity,new Vector3(size),c);
            void Ring(Vector3 p,Quaternion q,float r,uint c)=>view.Mesh("ring",p,q,new Vector3(r),c);
            void Line(Vector3 a,Vector3 b,float r,uint c)
            {
                if(Distance(a,b)<.01f) return;
                view.Mesh("orb",(a+b)*.5f,Face(b-a),new Vector3(r,r,Distance(a,b)*.51f),c);
            }
            if(s.Bay)
            {
                if(s.Mode==ScreenMode.Atlas)Orrery(s,view);else Hangar(s,view);
                return;
            }
            var game=s.Game;
            if(game==null)return;
            var p=game.P;
            float t=game.Time;
            if(!game.Gone)view.Mesh("station",Vector3.Zero,Quaternion.Identity,Vector3.One);
            if(game.BlastScene){OrbitFlight(s,view);return;}
            if(game.WorldAfter!=Ending.None)Outpost(game,view);
            if(game.Custom || game.Free) Devices(game,view);
            if(game.Shifting)FaultEffects(game,view);
            if(game.Prism)InsideIris(game,view);
            if(game.Silent)InsideSilence(game,view);
            if(game.ReturningHome)ReturnFlight(s,view);
            if(game.Duet)InsideDuet(s,view);
            if(game.Maker)MakerFlight(s,view);
            if(game.MirrorRun)MirrorRunFlight(s,view);
            if(game.Split)SplitFlight(s,view);
            if(game.Orbit)OrbitFlight(s,view);
            if(game.Finale)FinaleFlight(s,view);
            if(game.Smelting)FoundryFlight(s,view);
            if(game.Listening)Soundings(game,view);
            if(game.Map.World==Region.Sector)Plant(game,view);
            if(game.Escorting && game.CourierHP>0 && game.Separation<175 && Distance(s.Eye,game.Courier)>2.7f)DrawCourier(game,view);
            if(game.SystemsEnabled)
            {
                Systems(game,view,!s.Cockpit && Distance(s.Eye,p.Pos)>4);
                ExpeditionEffects(s,view);
            }
            if(game.Map.World==Region.Sector && Distance(p.Pos,Level.Core)<145)
            {
                view.Mesh("Reactor",Level.Core,Rot(Y,-90),Vector3.One);
                uint hue=game.Reactor.Alive ? (game.State==Phase.Reactor || s.Fleet?.Mode==ArenaMode.Reactor && s.Fleet.Board.Exposed?0xff6f26u:0x49e3ffu) : 0xff3322u;
                Ring(Level.Core-Z*6,Rot(Z,t*35),6.5f,hue);
                for(int i=0;i<6;i++)
                {
                    var ray=Rot(Z,i*60+t*8).Apply(X);
                    Line(Level.Core-Z*6+ray*7,Level.Core-Z*6+ray*8.2f,.13f,hue);
                }
                if(game.Reactor.Alive) Orb(Level.Core-Z*6.6f,1.85f+.15f*Sin(t*5),hue);
                else
                {
                    float age=45-game.Remaining;
                    if(age<1.1f) Ring(Level.Core-Z*8,Quaternion.Identity,1+age*24,0xffb344);
                }
                Ring(Level.Core-Z*7,Rot(Z,-t*54),2.55f,0xfffbed);
            }
            void DrawShip(Pilot p)
            {
                float zoom=Sat(p.Velocity.Length()/p.Ship.Speed);
                if(game.PlayerShell!=0)
                {
                    RecoveryModel(view,game.PlayerShell,p.Pos,p.Rotation,1.35f);
                    var at=p.Pos-p.Forward*1.62f;
                    view.Mesh("plume",at,p.Rotation,new Vector3(.21f,.21f,.42f+zoom*2),0x71eeff);
                    return;
                }
                Airframe(view,p.Ship,p.Pos,p.Rotation,1,t,Sat(p.Velocity.Length()/(p.Ship.Speed*1.48f)));
                float length=.32f+zoom*1.63f+(p.Boosting?1.53f:0);
                for(int j=-1;j<=1;j++)
                {
                    if(j!=0 && p.Ship.JetWidth==0)continue;
                    if(j==0 && p.Ship.JetWidth!=0 && p.Ship.Key!="Striker")continue;
                    bool striker=p.Ship.Key=="Striker";
                    bool venom=p.Ship.Key=="Venom_Crest";
                    float width=venom?1.16f:p.Ship.JetWidth;
                    float tail=venom?.142f:striker?-2.635f:p.Ship.Tail;
                    var nozzle=p.Pos+p.Rotation.Apply(new Vector3(j*width,venom?-.09f:-.14f,tail));
                    float radius=(venom?.105f:striker && j!=0?.17f:.209f);
                    Orb(nozzle,radius,p.Ship.Tint);
                    view.Mesh("plume",nozzle,p.Rotation,new Vector3(radius,radius,length),p.Ship.Tint);
                    Line(nozzle,nozzle-p.Forward*(length*.7f),radius*.66f,0xe2fffb);
                }
            }
            if(game.Down==0 && !s.Cockpit && Distance(s.Eye,p.Pos)>4)DrawShip(p);
            var fleet=s.Fleet;
            if(fleet!=null)
            {
                var b=fleet.Board;
                for(int i=0;i<8;i++)if(fleet.Listed(i) && i!=fleet.Seat)
                {
                    var remote=fleet.Ships[i];var pose=fleet.Poses[i];
                    float flash=fleet.Flashes[i];
                    if(pose.Fight.Down>0)
                    {
                        if(flash>0)
                        {
                            Ring(pose.Position,Face(s.Eye-pose.Position),1+(.6f-flash)*13,0xff823b);
                            Orb(pose.Position,5*flash,0xffaf59);
                        }
                        continue;
                    }
                    if(Distance(remote.Pos,s.Eye)<3 || !game.Map.Visible(s.Eye,remote.Pos))continue;
                    DrawShip(remote);
                    uint tone=b.Friend(fleet.Seat,i)?0x63f9ffu:0xff663bu;
                    if(flash>0 || pose.Fight.Guard>0)
                        Ring(remote.Pos,Face(s.Eye-remote.Pos),3.45f,flash>0?0xffff95u:tone);
                    if(pose.Fight.Beam>0)Beam(remote,pose.Fight.End,tone);
                }
                for(int i=0;i<b.Count;i++)
                {
                    var shot=b.Shots[i];
                    Orb(shot.Position,.38f,0xffefb2);
                    Line(shot.Position,shot.Position-shot.Direction*4.2f,.21f,b.Friend(fleet.Seat,shot.Owner)?0x80f9ffu:0xff5837u);
                }
                if(b.Mode==ArenaMode.Reactor)
                {
                    for(int i=0;i<2;i++)
                    {
                        Vector3 center=FleetState.Node(i);
                        if(Distance(center,p.Pos)>158)continue;
                        Ring(center,Rot(X,90),4.7f,b.Health[i]==0?0x39485cu:0xffc673u);
                        if(b.Health[i]==0)continue;
                        Orb(center,2.6f,0xffbb47);
                        Ring(center,Rot(Y,t*55)*Rot(X,55),3.8f,0xffffaa);
                        Ring(center,Rot(Y,-t*61)*Rot(Z,19),3.55f,0xff8f4b);
                        Line(center-Y*6,center+Y*6,.13f,0xff853b);
                    }
                    if(!b.Exposed && Distance(p.Pos,Level.Core)<130)
                        for(int j=0;j<5;j++)Ring(Level.Core,Rot(Y,t*20+j*36),10.6f,0x56d9fd);
                }
                if(b.Mode==ArenaMode.Convoy)
                {
                    var center=b.Cargo;var q=Face(b.Direction);
                    uint tint=b.Blocked?0xff533bu:b.Escorted?0x6ffbdfu:0xffb753u;
                    // The escort can pass between our camera and our hull. Keep its beacon visible.
                    var eyeToShip=p.Pos-s.Eye;
                    float k=Sat(Vector3.Dot(center-s.Eye,eyeToShip)/Max(.01f,eyeToShip.LengthSquared()));
                    if(Distance(center,s.Eye+eyeToShip*k)>4.5f)
                    {
                        view.Mesh("courier",center,q,new Vector3(1.85f));
                        view.Mesh("courier-light",center,q,new Vector3(1.85f),tint);
                        for(int j=-1;j<=1;j+=2)
                        {
                            var tail=center+q.Apply(new Vector3(2.15f*j,-.1f,-2.97f));
                            Line(tail,tail-b.Direction*(b.Escorted && !b.Blocked?4:.64f),.37f,tint);
                        }
                    }
                    Ring(center,q,5.2f+.16f*Sin(4*t),tint);
                    for(int j=1;j<=4;j++)if(b.Travel+j*9<FleetState.Road)
                        Orb(FleetState.Along(b.Travel+j*9),.32f,tint);
                }
            }
            var rival=s.Room?.Rival;
            if(rival!=null && s.Room.Enemy.Down==0 && Distance(rival.Pos,p.Pos)>(game.IsDuel?1:4) && Distance(rival.Pos,s.Eye)>3)DrawShip(rival);
            if(game.IsDuel && fleet==null)
            {
                var room=s.Room;
                if(room.Enemy.Down==0 && (room.Impact>0 || room.Enemy.Guard>0))
                {
                    uint hue=room.Impact>0?0xff994bu:0x76ecffu;
                    Ring(rival.Pos,Face(s.Eye-rival.Pos),3.3f+room.Impact*6,hue);
                }
                if(room.Flash>0)
                {
                    float phase=1-room.Flash/.62f;
                    Ring(room.Wreck,Face(s.Eye-room.Wreck),1+phase*8,0xff7633);
                    Orb(room.Wreck,3.5f*(1-phase),phase<.28f?0xfff6c3u:0xff8c3au);
                }
                for(int i=0;i<room.RocketCount;i++)
                {
                    var shot=room.Rockets[i];
                    uint c=shot.Owner==room.LocalSeat?0x80f9ffu:0xff5837u;
                    Orb(shot.Position,.38f,0xffefb2);
                    Line(shot.Position,shot.Position-shot.Direction*4.2f,.21f,c);
                }
                if(room.Enemy.Beam>0 && room.Enemy.Down==0)
                {
                    Beam(rival,room.Enemy.End,0xff663b);
                }
            }
            foreach(var target in game.Targets)
            {
                if(!target.Alive || target.Type==Actor.Core || Distance(p.Pos,target.Pos)>160) continue;
                var q=Face(p.Pos-target.Pos);
                var a=target.Pos;
                if(game.Raid || game.Prism || game.Silent || game.Smelting || target.Type>=Actor.Dynamo)continue;
                if(target.Type==Actor.Listener){DrawListener(game,view);continue;}
                if(target.Hostile)
                {
                    var guard=target.Guard;
                    float radius=target.Radius;
                    uint tone=target.Flash>0?0xffffffu:Signal(guard.Role);
                    var facing=Face(guard.Heading);
                    float roll=guard.Role==GuardRole.Flanker?Sin(t*3)*18:guard.Role==GuardRole.Warden?t*19:t*58;
                    view.Mesh(game.Cooling?"welder":Chassis(guard.Role),a,facing*Rot(Z,roll),new Vector3(radius*.9f),target.Flash>0?0xffdf8cu:0xffffffu);
                    var eye=a+guard.Heading*(radius*.51f);
                    Orb(eye,radius*(.26f+guard.Charge*.18f),tone);
                    Orb(eye+guard.Heading*(radius*.21f),radius*.135f,0xfff8d7);
                    Ring(a-guard.Heading*(radius*.62f),facing,radius*.32f,tone);
                    if(target==game.Scout)
                    {
                        float pulse=(game.Time*2)%1;
                        Ring(a,facing,radius*(1.04f+.39f*pulse),0xffbe5e);
                    }
                    if(guard.Aiming)
                    {
                        var endPoint=a+guard.Sight*game.Map.Ray(a,guard.Sight,126);
                        Line(a,endPoint,.028f+.048f*guard.Charge,0xff7335);
                        Ring(a,Face(guard.Sight),radius*(1.47f-guard.Charge*.98f),0xffcc56);
                    }
                }
                else
                {
                    Orb(a,1.7f,target.Flash>0?0xffffffu:0xff9932u);
                    Ring(a,Rot(Y,t*70),3.7f,0xffb74b);Ring(a,Rot(Y,-t*50)*Rot(X,70),3.35f,0xffdc86);
                    Ring(a,q,2.25f,0xfff3cf);
                    Line(a-Y*6,a+Y*6,.12f,0xffb230);
                }
            }
            foreach(var item in game.Supplies)
            {
                if(item.Used || Distance(p.Pos,item.Pos)>145)continue;
                var a=item.Pos+Y*(Sin(t*2)*.48f);
                uint c=item.Ammo?0xffaf59u:0x57ffb2u;
                var q=Face(p.Pos-a);
                Ring(a,q,1.99f,c);
                if(item.Salvage)
                {
                    Ring(a,q*Rot(X,60),1.5f,0xff8053);
                    Orb(a,.77f,0xffd58b);
                }
                else if(item.Ammo)
                {
                    for(int j=-1;j<=1;j++)
                        Line(a+q.Apply(X*(j*.65f)-Y),a+q.Apply(X*(j*.65f)+Y),.19f,c);
                }
                else
                {
                    Line(a-q.Apply(X)*1.25f,a+q.Apply(X)*1.25f,.28f,c);
                    Line(a-q.Apply(Y)*1.25f,a+q.Apply(Y)*1.25f,.28f,c);
                }
            }
            if(game.State==Phase.Escape && !game.Carrying)
            {
                var a=Sortie.Recorder;
                Ring(a,Rot(Y,t*75),3.2f,0xffb345);
                Ring(a,Rot(Z,t*110)*Rot(X,59),3.4f,0xffe194);
                view.Mesh("orb",a,Rot(Y,t*54),new Vector3(1,1.5f,1),0xffd86d);
            }
            foreach(var shot in game.Shots)
            {
                bool foe=shot.Lock==null;
                uint trail=foe?(game.Prism?0xff4116u:game.Listening?0xff529eu:Signal(shot.Source)):0x5ef7ffu;
                Orb(shot.Pos,foe?(shot.Source==GuardRole.Warden?.72f:.42f):.32f,foe?0xffefcdu:0xffea8cu);
                Line(shot.Pos,shot.Pos-shot.Velocity*.058f,.18f,trail);
            }
            foreach(var spark in game.Sparks)
                if(spark.Life>0) Line(spark.Point,spark.Point-spark.Velocity*.06f,spark.Radius*spark.Life/spark.Total,spark.Color);
            void Beam(Pilot ship,Vector3 end,uint hue)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    var muzzle=ship.Pos+ship.Right*(j*1.27f)+ship.Forward*1.4f;
                    Line(muzzle,end,.093f,hue);
                    Orb(muzzle,.27f,0xffffff);
                }
                Orb(end,.46f,0xe9ffff);
            }
            if(game.Beam>0 && game.Down==0)Beam(p,game.LaserEnd,0x69faff);
        }
    }
}

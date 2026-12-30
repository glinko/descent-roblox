using System;
using System.Numerics;
using System.Threading;
using Deathsend;

partial class Run
{
    static void CheckDuel()
    {
        var pilots=new[]{Sortie.Lane(0,0,true),Sortie.Lane(0,1,true)};
        var a=pilots[0];var b=pilots[1];
        var duel=new DuelRound(pilots);
        var fire=new Command{Fire=true};
        var launch=new Command{Salvo=true};
        int tick=0;
        void Next(Command first=default,Command second=default)=>duel.Advance(++tick,first,second);
        for(int i=0;i<80;i++)Next(fire);
        Require(a.Guard==0 && b.Guard==160 && b.P.Armor==100 && b.P.Shield==35,"guard and early cancellation");
        for(int i=0;i<160;i++)Next();
        Next(fire);
        Require(b.P.Shield==0 && b.P.Armor==100,"first hit absorbed");
        for(int i=0;i<11;i++)Next(fire);
        Require(b.P.Armor==100,"cooldown");
        Next(fire);
        Require(b.P.Armor==65,"35 damage");
        for(int i=0;i<24;i++)Next(fire);
        Require(a.Kills==1 && b.Down==360 && b.P.Armor==0,"kill and respawn timer");
        for(int i=0;i<359;i++)Next(fire);
        Require(a.Kills==1 && b.Down==1 && a.P.Gun.LockTicks>0,"no double kill, overheat");
        Next();
        Require(b.Down==0 && b.P.Armor==100 && b.P.Shield==35 && b.Guard==240 &&
            !b.Map.Visible(a.P.Pos,b.P.Pos) && b.Map.IsClear(b.P.Pos,3),"safe respawn");
        a.SpawnDuel(Level.Dock,Level.Cave);b.SpawnDuel(Level.Cave,Level.Dock);
        a.Guard=b.Guard=0;
        Next(new Command{Fire=true,Salvo=true});
        Require(!a.HasLock && b.P.Shield==35 && duel.Count==0 && a.P.Missiles==6,"wall blocks lock and ray");
        a.SpawnDuel(Level.Core-Vector3.UnitX*22,Level.Core);
        b.SpawnDuel(Level.Core+Vector3.UnitX*22,Level.Core);
        a.Guard=b.Guard=0;Next(new Command{Fire=true,Salvo=true});
        Require(!a.HasLock && b.P.Shield==35 && duel.Count==0,"reactor occlusion");
        a.SpawnDuel(-V.Z*23,Level.Hub);b.SpawnDuel(V.Z*23,Level.Hub);
        a.Guard=b.Guard=0;
        Next(launch);
        Require(duel.Count==3 && a.P.Missiles==3 && a.Reload==240,"triple salvo");
        for(int i=0;i<105;i++)Next(launch);
        Require(b.P.Armor==90 && b.P.Shield==0 && duel.Count==0 && a.P.Missiles==3,"guided hits and lockout");
        for(int i=0;i<360;i++)Next(launch);
        Require(b.P.Armor==45 && a.P.Missiles==0,"second salvo");
        for(int i=0;i<120;i++)Next(launch);
        Require(duel.Count==0 && b.P.Armor==45,"ammo enforced");
        a.SpawnDuel(-V.Z*23,Level.Hub);b.SpawnDuel(V.Z*23,Level.Hub);
        a.Kills=b.Kills=4;
        a.P.Armor=b.P.Armor=35;a.P.Shield=b.P.Shield=0;
        int result=duel.Advance(++tick,fire,fire);
        Require(result==3 && a.Kills==5 && b.Kills==5,"simultaneous elimination");
        Require(DuelRound.Winner(3,1,PairMatch.Limit)==1 && DuelRound.Winner(2,2,PairMatch.Limit)==3 &&
            DuelRound.Winner(3,4,PairMatch.Limit-1)==0 && DuelRound.Winner(2,4,PairMatch.Limit)==2,"time results");
        foreach(int side in new[]{1,-1})
        {
            var shot=new Prediction(0,0,true);
            var authority=new PairMatch(0,0,true);
            for(int step=1;step<=156;step++)
            {
                var c=new Command{Move=V.X*side,Fire=true};
                shot.Step(c);
                authority.Add(0,step,c);authority.Add(1,step,default);authority.Advance();
                if(shot.Local.Fired)
                {
                    var pose=authority.State(0);
                    Require(shot.Local.Beam>0 && pose.Position==shot.Local.P.Pos &&
                        MathF.Abs(shot.Local.LaserEnd.X-shot.Local.P.Pos.X)<.01f &&
                        MathF.Abs(pose.Fight.End.X-pose.Position.X)<.01f,"strafing muzzle and confirmed ray");
                }
            }
        }
        foreach(int lag in new[]{6,12,18})
        {
            var match=new PairMatch(0,0,true);
            var shooter=new Prediction(0,0,true);
            var target=new Prediction(0,1,true);
            var frames=new FlightPose[2,821];
            for(int i=1;i<=820;i++)
            {
                var c=new Command{Fire=i>=252 && i<=307,Move=V.X*(i<20?.2f:0)};
                shooter.Step(c);target.Step(default);
                match.Add(0,i,c);match.Add(1,i,default);match.Advance();
                frames[0,i]=match.State(0);frames[1,i]=match.State(1);
                if(i>lag && (i-lag)%4==0)
                {
                    shooter.Commit(i-lag,frames[0,i-lag],false);
                    target.Commit(i-lag,frames[1,i-lag],false);
                }
            }
            Require(shooter.Local.Kills==1 && target.Local.Down==0 && frames[0,820].Matches(new FlightPose(shooter.Local)) &&
                frames[1,820].Matches(new FlightPose(target.Local)),"confirmed respawn and score "+lag);
        }
        Console.WriteLine("PASS • duel, 35 damage, heat, wall and core occlusion, salvos, protection, mutual kills, time limit and strafe rays");
        Console.WriteLine("PASS • duel kill and return with 50/100/150 ms delayed acknowledgements");
    }
    static void CheckDuelRoom()
    {
        var host=new Session(null,870013);
        var guest=new Session(null,872019);
        void Step(Session s,Frame f)=>s.Update(f,1280,720);
        void Pump(Func<bool> ok)
        {
            for(int i=0;i<700 && !ok();i++)
            {
                Step(host,new Frame{Dt=.01f});Step(guest,new Frame{Dt=.01f});
                Thread.Sleep(1);
            }
            Require(ok(),"duel handshake "+host.Message+" "+guest.Message);
        }
        try
        {
            host.Choose(Activity.Racing);host.Network();guest.Network();guest.Index=2;
            Step(host,new Frame{Click=true,Cursor=new Vector2(956,190)});
            Require(host.Duel && !guest.Duel,"mode tab");
            host.InterfaceIndex=host.Addresses.IndexOf("127.0.0.1");
            host.NetworkPort=0;host.Connect(true);
            guest.NetworkPort=host.Room.Port;guest.Destination="127.0.0.1";guest.Connect(false);
            Pump(()=>host.Room?.State==RoomState.Lobby && guest.Room?.State==RoomState.Lobby);
            Require(guest.Duel && guest.Choice==Activity.Deathmatch,"host chooses rules");
            for(int round=1;round<=2;round++)
            {
                Step(host,new Frame{Action=true});Step(guest,new Frame{Action=true});
                Pump(()=>host.InFlight && guest.InFlight);
                Require(host.Game.Kills==0 && guest.Game.Kills==0 && host.Room.RocketCount==0 && guest.Room.RocketCount==0,"clean start");
                int dead=0,missiles=0;
                for(int frame=0;frame<12000 && (host.Mode!=ScreenMode.Report || guest.Mode!=ScreenMode.Report);frame++)
                {
                    if(frame%2==0)Step(host,DuelProbe.Fly(host,1/30f,round==1));
                    Step(guest,DuelProbe.Fly(guest,1/60f,round==2));
                    if(frame%10==0)Thread.Sleep(1);
                    if(host.Room==null || guest.Room==null)throw new Exception("Disconnect "+host.Message+" "+guest.Message);
                    if(host.Game.Down>0 || guest.Game.Down>0)dead++;
                    if(host.Room.RocketCount>0 && guest.Room.RocketCount>0)missiles++;
                }
                var a=host.Room;var b=guest.Room;
                Console.WriteLine($"DUEL {round} • result {a.Result}/{b.Result}, tick {a.Tick}/{b.Tick}, score {a.Game.Kills}/{b.Game.Kills}, launches {a.Launches}/{b.Launches}, damage {a.DamageEvents}/{b.DamageEvents}");
                Require(a.Result==round && b.Result==round && a.Tick==b.Tick && dead>0 && missiles>0,"same duel result");
                Require(a.Enemy.Kills==b.Game.Kills && b.Enemy.Kills==a.Game.Kills &&
                    (round==1?a.Game.Kills:b.Game.Kills)==DuelRound.Goal,"confirmed duel points");
                Require(!host.Profile.Unlocked && !guest.Profile.Unlocked,"duel is not qualification");
            }
            Console.WriteLine("PASS • paired combat via TCP, both winners, rematch, damage, deaths, shields, score and isolation");
        }
        finally{host.Leave();guest.Leave();}
    }
}

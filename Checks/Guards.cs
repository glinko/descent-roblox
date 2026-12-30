using System;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static Sortie GuardRoom(int index,out Target guard)
    {
        var s=new Sortie(Hull.All[0],Activity.Deathmatch,null);
        guard=s.Targets[index];
        s.Targets.Clear();s.Targets.Add(guard);
        s.Supplies.Clear();
        return s;
    }

    static void GuardRoute(bool shaft)
    {
        // Start on the patrol's line of sight, then fly a right angle with normal controls.
        var s=GuardRoom(0,out var t);
        var a=t.Guard;
        if(shaft){s.P.Pos=Level.Hub;t.Pos=Level.At(0,0,-4);}
        int entry=shaft?45:210;
        var corner=s.P.Pos;
        var direction=shaft?Y:-X;
        var end=corner+direction*(shaft?60:94);
        bool lost=false,found=false;
        int firstHidden=0,firstBack=0,hiddenShots=0;
        float far=0;
        for(int i=0;i<120*10 && !s.Ended;i++)
        {
            bool visible=s.Map.Visible(t.Pos,s.P.Pos);
            int fired=a.Fired;
            s.Step(new Command{Move=i<entry?Vector3.Zero:Limit((end-s.P.Pos)/12,1)});
            Require(s.Map.IsClear(t.Pos,t.Radius-.01f),"guard went through bend");
            Require(s.Map.IsClear(s.P.Pos,2.99f),"pilot went through bend");
            if(!visible && !s.Map.Visible(t.Pos,s.P.Pos) && fired!=a.Fired)hiddenShots++;
            if(i>entry && !s.Map.Visible(t.Pos,s.P.Pos))
            {
                if(!lost)firstHidden=i;
                lost=true;
            }
            else if(lost && !found && a.Engaged){found=true;firstBack=i;}
            far=MathF.Max(far,Vector3.Dot(t.Pos-corner,direction));
            if(found && Distance(t.Pos,s.P.Pos)<24 && a.Fired>0)break;
        }
        Console.WriteLine($"AI {(shaft?"shaft":"bend")} hidden={firstHidden} reacquired={firstBack} advanced={far:F1}m blocked shots={hiddenShots}");
        Require(lost && found && firstBack-firstHidden>20 && hiddenShots==0 && a.Fired>0,"corner sight / pursuit");
        Require(far>(shaft?34:67),"interceptor failed to round corner");
    }

    static void CheckGuards()
    {
        Require(new Sortie(Hull.All[0],true).Targets.Count==0 &&
                new Sortie(Hull.All[0],Activity.Deathmatch,null,true).Targets.Count==0 &&
                new Sortie(Hull.All[0],Activity.Racing,null).Targets.Count==0,"solo guards leaked");
        // Observe every route through a full circuit from an unoccupied dead angle.
        foreach(var mode in new[]{Activity.Deathmatch,Activity.Meltdown})
        {
            var line=new Sortie(Hull.All[0],mode,null);
            line.P.Pos=Level.At(-11,-4,11);
            for(int i=0;i<120*75;i++)
            {
                line.Step(default);
                foreach(var t in line.Targets)if(t.Hostile)
                {
                    Require(line.Map.IsClear(t.Pos,t.Radius-.011f),"patrol collision "+t.Home+" at "+t.Pos);
                    Require(t.Guard.Fired==0,"shot through walls");
                }
            }
            foreach(var t in line.Targets)if(t.Hostile)
                Require(t.Type==Actor.Sentry?t.Home==t.Pos:t.Guard.Legs>=4,
                    $"patrol stalled {mode} {t.Home} at {t.Pos} after {t.Guard.Legs}");
        }
        Console.WriteLine("AI two full patrol sets, including vertical links, 75s each, no blocked fire");
        GuardRoute(false);
        GuardRoute(true);

        var game=GuardRoom(0,out var hunter);
        game.P.Pos=Level.At(0,0,-3);
        for(int i=0;i<36;i++)game.Step(default);
        Require(hunter.Guard.State==Posture.Alert && hunter.Guard.Fired==0,"no reaction time");
        for(int i=0;i<184;i++)game.Step(default);
        Require(hunter.Guard.Fired==2 && Distance(hunter.Pos,game.P.Pos)<24,"hunter closing burst");
        game.P.Pos=Level.At(-11,0,-11);
        bool searched=false,returned=false;
        for(int i=0;i<120*10;i++)
        {
            game.Step(default);
            searched|=hunter.Guard.State==Posture.Search;
            returned|=hunter.Guard.State==Posture.Return;
        }
        Require(searched && returned && hunter.Guard.State==Posture.Patrol && hunter.Guard.Fired==2,$"lost contact and sweep {searched}/{returned}/{hunter.Guard.State} shots {hunter.Guard.Fired}");
        game=GuardRoom(2,out var flank);
        flank.Pos=Level.Cave; // Isolate the open-room strafe from the portal approach.
        game.P.Pos=Level.Cave-X*36;
        float lateral=0;
        for(int i=0;i<200;i++)
        {
            game.Step(default);
            lateral=MathF.Max(lateral,new Vector2(flank.Pos.Y,flank.Pos.Z).Length());
            Require(game.Map.IsClear(flank.Pos,flank.Radius-.01f),"strafe went outside");
        }
        Require(lateral>9 && flank.Guard.Fired==3 && Distance(flank.Pos,game.P.Pos)>30,"flanker broadside");
        game=GuardRoom(1,out var gun);
        game.P.Pos=gun.Home+X*20;
        for(int i=0;i<150 && !gun.Guard.Aiming;i++)game.Step(default);
        Require(gun.Guard.Aiming && gun.Guard.Fired==0,"no sight preview");
        var dir=gun.Guard.Sight;
        for(int i=0;i<95;i++)
        {
            game.Step(new Command{Move=i<43?Y:Vector3.Zero});
            Require(gun.Guard.Sight==dir,"aim tracked through windup");
        }
        Require(gun.Guard.Fired==1 && gun.Pos==gun.Home && game.Shots.Count==1 && game.Shots[0].Damage==20,"warden pulse");
        for(int i=0;i<240 && !gun.Guard.Aiming;i++)game.Step(default);
        Require(game.P.Shield==35 && game.P.Pos.Y>10 && game.Shots.Count==1 && game.Shots[0].Pos.X>game.P.Pos.X+20,"failed to dodge frozen line");
        Require(gun.Guard.Aiming,"no second charge");
        game.P.Pos=Level.At(0,-4,3);
        for(int i=0;i<140;i++)game.Step(default);
        Require(!gun.Guard.Aiming && gun.Guard.Fired==1,"charge ignored cover");
        game=GuardRoom(1,out gun);
        game.P.Pos=gun.Home+X*112;
        for(int i=0;i<150 && !gun.Guard.Aiming;i++)game.Step(default);
        Require(gun.Guard.Aiming,"long-range charge");
        game.P.Pos=Level.Hub;
        for(int i=0;i<130;i++)game.Step(default);
        Require(game.Map.Visible(gun.Pos,game.P.Pos) && gun.Guard.Fired==0 && !gun.Guard.Aiming,"stored shot beyond gun range");
        game.P.Pos=gun.Home+X*112;
        for(int i=0;i<70;i++)game.Step(default);
        Require(gun.Guard.Aiming && gun.Guard.Fired==0,"must charge again on return");
        Console.WriteLine($"AI search, return, double shot, triple burst ({lateral:F1}m strafe), warden 95 tick lock, dodge, cover and out-of-range reset");
    }
}

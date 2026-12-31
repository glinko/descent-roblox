using System;
using System.Numerics;
using Deathsend;
using static Deathsend.V;

partial class Run
{
    static void CheckFreightFlights()
    {
        int trips=0;
        for(int i=0;i<6;i++)
        {
            var p=new Continuity(null,530610+i);
            Genesis(p);
            for(int region=0;region<3;region++)
            {
                var g=new Sortie(Hull.All[i],Activity.Explore,p,false,(Region)region);
                var ship=g.P;
                // Fly by steering only. Reaching the dock without the second ship must not count.
                void Fly(Vector3 at,bool cargo)
                {
                    int frame=0;Vector3 aim=ship.Pos;
                    while(Distance(at,ship.Pos)>6 || (cargo?g.Ferry:Distance(at,g.Friend)>16))
                    {
                        if(frame++>8500)throw new Exception($"Timeout {i}/{region}, going home {cargo}, from {ship.Pos} to {at}, friend {g.Friend} next {aim} delivered {p.Atlas.Delivered}");
                        if(frame%6==1)aim=g.Map.Guide(ship.Pos,at);
                        var input=Quaternion.Inverse(ship.Rotation).Apply(Limit((aim-ship.Pos)/19,1));
                        g.Step(new Command {Move=input});
                    }
                }
                foreach(var v in g.Map.Secrets)
                {
                    Fly(v.Cache,false);
                    g.Step(new Command{Repair=true});g.Step(new Command{Repair=true});
                    Require(g.Ferry,"pickup missing "+v.Key);
                    Fly(g.HomeDock,true);
                    trips++;Require(p.Atlas.Delivered==v.Key+1,"delivery missing "+v.Key);
                }
                Require(p.Atlas.Tier==(region==0?2:3),"wing training "+region);
            }
        }
        Require(trips==54,"all nine vaults with every hull");
        Console.WriteLine("PASS physical deliveries "+trips);
    }
}

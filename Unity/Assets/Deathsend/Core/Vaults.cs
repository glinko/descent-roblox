using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    public sealed partial class Level
    {
        public sealed class Vault
        {
            public readonly int Key;
            public readonly Vector3 Mouth,Cache,Exit;
            public bool Open {get;internal set;}
            public bool Wreck=>Key%3==2;
            public Tool Plan=>Wreck?Tool.None:(Tool)(1+Key/3*2+Key%3);
            public string Title=>Wreck?Devices.Bodies[Key/3+1]+"   /   память":Devices.Name(Plan)+"   II";
            public Vault(int id,Vector3 from,Vector3 storage,Vector3 to)
            {Key=id;Mouth=from;Cache=storage;Exit=to;}
        }
        // Keep the blind galleries off the pilot's chart until their black box is recovered.
        public Vault[] Secrets {get;private set;}=Array.Empty<Vault>();
        public int Revision {get;private set;}
        internal void Annexes(Expedition log)
        {
            int id=(int)World*3;
            Vault V(int i,Cell from,Cell storage,Cell to)
            {
                int n=Tunnels.Count;
                Path(from,storage);
                Tunnels.RemoveAt(n);
                Room(storage.A,storage.B,storage.C);
                var bay=new Vault(id+i,from.Center,storage.Center,to.Center);
                if(log.Kept(bay.Key))Release(bay);
                return bay;
            }
            Secrets=World==Region.Sector?new[]{
                V(0,N(0,0,-6),N(4,0,-6),N(4,0,0)),
                V(1,N(-11,4,0),N(-16,4,0),N(-11,0,-6)),
                V(2,N(7,-4,11),N(12,-4,11),N(7,3,4))
            }:World==Region.Nexus?new[]{
                V(0,N(0,0,-9),N(0,-5,-9),N(9,-5,-9)),
                V(1,N(-8,0,6),N(-13,0,6),N(-8,0,-9)),
                V(2,N(8,0,6),N(8,0,12),N(0,0,6))
            }:new[]{
                V(0,N(0,0,-9),N(-5,0,-9),N(-10,-6,-3)),
                V(1,N(8,-6,8),N(13,-6,8),N(8,-6,-3)),
                V(2,N(-10,-6,8),N(-10,-11,8),N(0,-6,-3))
            };
        }
        internal void Release(Vault v)
        {
            if(v.Open)return;
            v.Open=true;
            Tunnels.Add((v.Mouth,v.Cache));
            var here=Cell.At(v.Cache);var end=Cell.At(v.Exit);
            void Dig(Cell c){if(here.Equals(c))return;Path(here,c);here=c;}
            // Start perpendicular to the incoming gallery, back to an existing junction.
            if(v.Cache.Z==v.Mouth.Z)Dig(N(here.A,here.B,end.C));
            Dig(N(end.A,here.B,here.C));Dig(N(end.A,end.B,here.C));Dig(end);
            next.Clear();Revision++;
        }
    }

    public sealed partial class Sortie
    {
        public sealed class Passage
        {
            public readonly Region To;
            public readonly Vector3 At;
            public readonly string Name;
            public readonly bool Live;
            public Passage(Region to,Vector3 at,string name,bool live){To=to;At=at;Name=name;Live=live;}
        }
        public Passage[] Portals {get;private set;}=Array.Empty<Passage>();
        public Passage PortalNearby
        {
            get
            {
                foreach(var gate in Portals)if(Distance(gate.At,P.Pos)<12)return gate;
                return null;
            }
        }
        public string PortalNotice=>PortalNearby==null?"":Ferry?"Сначала доставьте образец к шлюзу":
            PortalNearby.Live?"F    Переход   /   "+PortalNearby.Name:
            Profile.Unlocked?"Портал ждёт стабилизатор из NEXUS":"Нужен допуск за гонку или бой";
        void PrepareTour(Region location)
        {
            if(location==Region.Nexus && Profile?.Power==GridPower.Main)Map.OpenFreightLine();
            if(Profile!=null)Map.Annexes(Profile.Atlas);
            sights=location==Region.Hollow
                    ?new[]{(Level.Lens,"Глубинная призма"),(Level.Basin,"Кальдера"),(Level.Mine,"Кварцевая жила"),(Level.Origin,"Устье шахты")}
                    :location==Region.Nexus
                    ?new[]{(Level.Foundry,"Литейная"),(Level.Genesis,"Площадка Genesis"),(Level.Portal,"Портал"),(Level.Origin,"Док NEXUS")}
                    :new[]{(Level.Radiator,"Радиаторная"),(Level.At(0,-4,11),"Кольцо охлаждения"),(Level.At(-11,0,-11),"Сухой док"),(Level.Dock,"Шлюз 01")};
            if(Profile==null)return;
            Supplies.Clear();RebuildFlight();
            // Bidirectional travel uses the same gates and account permissions as the freight route.
            Portals=location==Region.Sector?new[]{
                new Passage(Region.Nexus,Level.DryDock,"NEXUS",Profile.Unlocked)
            }:location==Region.Nexus?new[]{
                new Passage(Region.Sector,Level.Foundry,"Сектор 07",Profile.Unlocked),
                new Passage(Region.Hollow,Level.Portal,"Астероид A-17",Profile.Gateway)
            }:new[]{new Passage(Region.Nexus,Level.Origin,"NEXUS",Profile.Gateway)};
            var a=Profile.Atlas;
            if(Profile.Child!=0 && a.Wing && a.Cargo==(int)Map.World+1)
            {
                // Returning from the hangar must never deliver a payload for free.
                P.Pos=Map.Secrets[a.FromVault%3].Cache;
                P.Rotation=Face(Map.Secrets[a.FromVault%3].Mouth-P.Pos);
            }
        }
        void Transit(Passage gate)
        {
            if(!gate.Live || Ferry){Say(PortalNotice);return;}
            var from=Map.World;
            Profile.Atlas.Visit(from,P.Pos);Profile.Atlas.Flush();
            Map=new Level(gate.To,Profile.Seed,true);
            if(gate.To==Region.Sector)ConfigureSector();
            waypoint=0;PrepareTour(gate.To);
            Checkpoint=HomeDock;
            if(Profile.Atlas.Cargo!=(int)Map.World+1 || !Profile.Atlas.Wing)
            {
                P.Pos=HomeDock;
                foreach(var other in Portals)if(other.To==from)P.Pos=other.At;
                P.Rotation=Face(Map.Guide(P.Pos,Goal)-P.Pos);
            }
            Shots.Clear();Array.Clear(Sparks,0,Sparks.Length);Beam=0;ClearEffects();
            echoUntil=trapUntil=0;
            P.Velocity=P.Angular=Vector3.Zero;StartPartner();Hint=Map.Guide(P.Pos,Goal);
            Audio?.Invoke(Cue.Fork);Say("Переход   /   "+gate.Name);
        }
        public Level.Vault Nearby {get;private set;}
        public Vector3 HomeDock=>Map.World==Region.Sector?Level.Dock:Level.Origin;
        public string SearchHint=>Nearby==null?PortalNotice:!Nearby.Open?
            "F    Извлечь   /   "+Nearby.Title:!Partner?"Маршрут открыт":
            Profile.Atlas.Cargo!=0?"Груз на борту   /   Шлюз "+Devices.Origin(Profile.Atlas.Cargo):
            Distance(Friend,Nearby.Cache)>18?"1    Подзовите напарника":"F    Загрузить образец в трюм DS-"+Profile.Child;
        void SalvageRoom(bool interact)
        {
            Nearby=null;
            foreach(var v in Map.Secrets)
            {
                if(Vector3.DistanceSquared(P.Pos,v.Cache)>12*12)continue;
                Nearby=v;
                if(!interact)return;
                var log=Profile.Atlas;
                if(!v.Open && log.Collect(v.Key))
                {
                    Map.Release(v);
                    if(Partner)log.Learn(4);
                    Burst(v.Cache,0xffdf86,45,10);
                    Audio?.Invoke(Cue.Answer);
                    Say(v.Wreck?Devices.Memory[v.Key/3]:v.Title+"   /   Проход открыт");
                }
                else if(Partner && log.Cargo==0 && Distance(Friend,v.Cache)<=18)
                {
                    log.Pickup(v.Key+1);Audio?.Invoke(Cue.Radio);
                    Say("Образец на борту   /   Следуйте к шлюзу");
                }
                return;
            }
        }
    }
}

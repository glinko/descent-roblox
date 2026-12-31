using System;
using System.Collections.Generic;
using System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    public enum Region { Sector, Nexus, Hollow, Circuit, Rift, Fault, Seam, Iris, Silence, Service, Chorus, Furnace, Architect, Reflection, Fracture, OriginMind, Reunion }
    public enum Activity { Meltdown, Explore, Campaign, Racing, Deathmatch, Haul, Escort, Shift, Evacuation, Cooling, Resonance, Prism, Silence, ReturnFlight, SecondVoice, Furnace, Architect, Reflection, Fracture, OriginMind, Reunion, SolarWake }
    public sealed partial class Level
    {
        public readonly Region World;
        public readonly int Seed;
        public const int Generator=2;
        public bool Open => World==Region.Nexus && Cells.Contains(new Cell(0,0,1));
        public static readonly Vector3 Origin=At(0,0,-9), Freight=At(0,0,-3),
            Receiver=At(0,0,6), Portal=At(-8,0,6), Genesis=At(8,0,6),
            Mine=At(0,5,9), Door=At(0,0,1);
        public static Vector3 At(int x,int y,int z)=>new Cell(x,y,z).Center;
        public readonly List<Vector3> Gates=new List<Vector3>();
        public readonly List<Vector3> Directions=new List<Vector3>();
        public readonly List<(Vector3 A,Vector3 B)> Tunnels=new List<(Vector3,Vector3)>();
        public bool Stone(Cell cell)=>World==Region.Furnace && (cell.B<0 || cell.B==0 && cell.C%9!=0) || World==Region.Seam || World==Region.Fault || World==Region.Rift || World==Region.Hollow || (World==Region.Sector && Rock(cell));
        public string Area(Vector3 p)
        {
            foreach(var bay in Secrets)if(Distance(bay.Cache,p)<33)
                return bay.Open?"ХРАНИЛИЩЕ   /   ОТКРЫТО":bay.Wreck?"ЗАБЫТЫЙ АНГАР":"АРХИВНЫЙ ОТСЕК";
            if(World==Region.Architect)return p.Z<130?"АРХИТЕКТОР   /   СТАПЕЛЬ":p.Z<340?"КУЗНИЦА   /   ПЛЕЧИ":"АРХИТЕКТОР   /   СЕРДЦЕ";
            if(World==Region.Reflection)return Seed==1?"СЕКТОР 07   /   ОБЛОМКИ":"СЕКТОР 07   /   ДО РАСКОЛА";
            if(World==Region.Fracture)return p.X< -240?"РАСКОЛ   /   ЭХО":p.X>250?"РАСКОЛ   /   ГРАНЬ":"FRACTURE   /   ОКНО";
            if(World==Region.OriginMind)return Satellite?WakeArea(p):OrbitArea(p);
            if(World==Region.Reunion)return p.Z>310?"ЯДРО   /   СОГЛАСИЕ":"ЯДРО   /   ТРИ ЛИНИИ";
            if(World==Region.Furnace)return FurnaceArea(p);
            if(World==Region.Chorus)return ChoirSite(p);
            if(World==Region.Service)return ServiceArea(p);
            if(World==Region.Silence)return QuietArea(p);
            if(World==Region.Iris)return IrisArea(p);
            if(World==Region.Seam)return SeamArea(p);
            if(World==Region.Fault)return FaultArea(p);
            if(Course)return "ТРАССА    /    "+CourseName;
            if(World==Region.Hollow)
            {
                if(p.Y<-58)return p.X<-95?"A-17    /    ПРИЗМА":p.X>95?"A-17    /    КАЛЬДЕРА":"A-17    /    НИЖНЯЯ ЖИЛА";
                if(p.Y>62)return p.Z>125?"A-17    /    КВАРЦ":p.X<-72?"A-17    /    ГЕОДА":"A-17    /    ПОДЪЁМНИК";
                return p.Z<-118?"HOLLOW    /    УСТЬЕ":"A-17    /    ВОРОНКА";
            }
            if(World==Region.Nexus && p.X>65 && p.Y<-45)return "NEXUS    /    ЛИТЕЙНАЯ";
            if(World==Region.Nexus && p.X<-68 && p.Y>45)return "NEXUS    /    ОБСЕРВАТОРИЯ";
            if(World==Region.Sector)return Zone(p);
            if(Distance(p,Genesis)<42)return "NEXUS    /    GENESIS";
            if(Distance(p,Portal)<42)return "NEXUS    /    ПОРТАЛ";
            if(MathF.Abs(p.Y)>22)return "NEXUS    /    ШАХТА";
            return p.Z<-114 ? "NEXUS    /    ДОК" : p.Z>76 ? "NEXUS    /    ПРИЁМНИК" : "NEXUS    /    МАГИСТРАЛЬ";
        }

        void Room(int x,int y,int z,int radius=1)=>Box(x-radius,y-radius,z-radius,x+radius,y+radius,z+radius);
        // Each socket connects exactly one axis. Coincident endpoints are intentional junctions.
        void Path(params Cell[] sockets)
        {
            for(int i=1;i<sockets.Length;i++)
            {
                var a=sockets[i-1];var b=sockets[i];
                if((a.A!=b.A?1:0)+(a.B!=b.B?1:0)+(a.C!=b.C?1:0)!=1)
                    throw new ArgumentException("Unaligned tunnel sockets");
                Tunnels.Add((a.Center,b.Center));
                Box(Math.Min(a.A,b.A),Math.Min(a.B,b.B),Math.Min(a.C,b.C),
                    Math.Max(a.A,b.A),Math.Max(a.B,b.B),Math.Max(a.C,b.C));
            }
        }
        void Generate(bool open)
        {
            if(World==Region.Architect){CarveMaker();return;}
            if(World==Region.Reflection){CarveMirrorRun();return;}
            if(World==Region.Fracture){CarveSplit();return;}
            if(World==Region.OriginMind){CarveOrbit();return;}
            if(World==Region.Reunion){CarveFinale();return;}
            if(World==Region.Furnace){CarveFurnace();return;}
            if(World==Region.Chorus){CarveDuet();return;}
            if(World==Region.Service){CarveService();return;}
            if(World==Region.Silence){CarveQuiet();return;}
            if(World==Region.Iris){CarveIris(open);return;}
            if(World==Region.Seam){CarveSeam();return;}
            if(World==Region.Fault){FaultDrifts(open,false);return;}
            int dx=6+(Seed&3), up=4+((Seed>>2)&1);
            Cell C(int a,int b,int c)=>new Cell(a,b,c);
            if(World==Region.Nexus)
            {
                Room(0,0,-9);Room(0,0,-3);Room(0,0,6);Room(-8,0,6);Room(8,0,6,2);
                Path(C(0,0,-9),C(0,0,0));Path(C(0,0,2),C(0,0,6));
                Path(C(0,0,-3),C(dx,0,-3),C(dx,up,-3),C(dx,up,6),C(0,up,6),C(0,0,6));
                Path(C(-8,0,6),C(8,0,6));
                Path(C(-8,0,6),C(-8,-up,6),C(-8,-up,-3),C(0,-up,-3),C(0,0,-3));
                Room(dx,up,1);Room(-8,-up,1);
                Industry(dx,up);
                if(open)OpenDrive();
            }
            else if(World==Region.Hollow)
            {
                Room(0,0,-9); Room(0,0,-3,2); Room(0,5,9,2);
                Path(C(0,0,-9),C(0,0,-3),C(dx,0,-3),C(dx,0,4),C(dx,5,4),C(dx,5,9),C(0,5,9));
                Path(C(0,0,-3),C(0,5,-3),C(-dx,5,-3),C(-dx,5,9),C(0,5,9));
                Room(-dx,5,3,2);Room(dx,0,1);Room(dx,5,5);
                Path(C(-dx,5,3),C(-dx,0,3),C(dx,0,3));
                Abyss(dx,open);
            }
            else
            {
                Cell[] corners={C(0,0,-9),C(0,0,3),C(0,up,3),C(0,up,10),C(dx,up,10),
                    C(dx,-3,10),C(dx,-3,1),C(-dx,-3,1),C(-dx,-3,-8),C(-dx,0,-8),C(-dx,0,-13)};
                if(World==Region.Rift)corners=RiftCourse(dx);
                Path(corners);
                Room(0,0,-9);Room(-dx,World==Region.Rift?8:0,-13);
                for(int i=1;i<corners.Length;i++)
                {
                    Vector3 b=corners[i].Center, dir=Unit(b-corners[i-1].Center);
                    // The ring is crossed before the bend, with a stopping distance on either side.
                    Gates.Add(b-dir*19);Directions.Add(dir);
                    if(i%2==0) Room(corners[i].A,corners[i].B,corners[i].C);
                }
            }
        }
        public bool OpenDrive()
        {
            if(World!=Region.Nexus || !Cells.Add(Cell.At(Door)))return false;
            Tunnels.Add((Door-Z*Size,Door+Z*Size));
            next.Clear();return true;
        }
    }
}

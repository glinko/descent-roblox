using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Expedition
    {
        // Orders bits 0..2 are the three SOS calls. This is a separate, replayable flight.
        public bool SunstoneSaved=>(Contracts&8)!=0;
        internal bool SaveSunstone()=>SunstoneSaved || ChangeLog(Orders,Contracts|8);
    }
    public sealed partial class Level
    {
        public bool Satellite {get;private set;}
        public static readonly Vector3 IrisPort=At(0,0,34),Sunstone=At(0,0,40),Refuge=At(0,0,6);
        public static readonly Vector3[] Hardpoints={new Vector3(-60,-20,679),new Vector3(60,-20,679),new Vector3(0,60,679)};
        public static bool SatelliteMetal(Cell c)
        {
            int x=Math.Abs(c.A),y=Math.Abs(c.B),z=c.C;
            if(z<35 || z>42)return false;
            int ring=c.A*c.A+c.B*c.B;
            if(z<=36)return ring<=13 || (x<=5 && y==0);
            if(z<=39 && x>=4 && x<=5 && y<=1)return true;
            return ring<=(z==42?6:9);
        }
        public static string WakeArea(Vector3 p)=>p.Z<190?"A-17   /   ПОЛЯРНАЯ ШАХТА":
            p.Z<564?"A-17   /   СОЛНЕЧНЫЙ ВЕТЕР":p.Z<690?"ГЕЛИОС   /   ПЕРИМЕТР":
            p.Z<753?"ГЕЛИОС   /   ШЛЮЗ":"ГЕЛИОС   /   РЕЛИКВАРИЙ";
        internal void CarveSatellite()
        {
            Satellite=true;Cells.Clear();Tunnels.Clear();
            // Outside the visible stream there is space to turn, even after a jump.
            for(int k=-9;k<=54;k++)
            for(int j=-13;j<=13;j++)
            for(int i=-13;i<=18;i++)
            {
                var c=N(i,j,k);
                if(!InCrag(c) && !SatelliteMetal(c))Cells.Add(c);
            }
            Room(0,0,4);Path(N(0,0,4),N(0,0,10));
            for(int z=200;z<680;z+=40)
                Tunnels.Add((SolarWind.Spine(true,z,0),SolarWind.Spine(true,z+40,0)));
            Tunnels.Add((IrisPort,Sunstone));
            foreach(var gun in Hardpoints)Tunnels.Add((IrisPort,gun));
            Revision++;next.Clear();
        }
        internal void OpenSatellite()
        {
            Box(0,0,35,0,0,38);Box(-1,-1,39,1,1,41);
            Revision++;next.Clear();
        }
    }
    public sealed class SunBattery
    {
        public readonly Target Gun;
        public Vector3 Sight,BeamEnd;
        public int Sequence;
        public float Charge=>Sat((Sequence-1)/116f);
        public bool Charging=>Gun.Alive && Sequence>0 && Sequence<=117;
        public bool Firing=>Gun.Alive && Sequence>117 && Sequence<=136;
        public SunBattery(Vector3 pos){Gun=new Target(Actor.Sentry,pos,175,8);Sight=-Z;}
    }
    public sealed partial class Sortie
    {
        public const float BatteryRange=155;
        public const int WakeLimit=31;
        public bool Raid=>Kind==Activity.SolarWake;
        public SunBattery[] Batteries {get;private set;}
        public bool PortOpen=>Raid && StoryPoint>=2;
        public bool Stolen=>Raid && StoryPoint==3;
        public bool BlastScene {get;private set;}
        public bool InRefuge {get;private set;}
        public float BlastAge=>SceneTicks*StepSeconds;
        public bool Gone=>BlastScene && BlastAge>=.55f;
        public bool AtStone=>Raid && StoryPoint==2 && Distance(P.Pos,Level.Sunstone)<13;
        public bool Returning=>Stolen && !BlastScene;
        public string RaidResult=>StoryWriteFailed?"Камень спасён. Ошибка записи атласа":"Солнечный камень доставлен на A-17";
        public string LossMessage=>RadiationLoss?"Корпус сгорел за кромкой потока":BlastScene?"Волна достигла корабля вне шахты":
            Raid?"Батареи «Гелиоса» уничтожили корабль":"Корпус потерян. Сигнал сохранён.";
        public string RaidMarker=>StoryPoint==0?"ШАХТА":Stolen?P.Pos.Z>698?"ВЫХОД":P.Pos.Z<262?"УКРЫТИЕ":"A-17":
            StoryPoint==1?P.Pos.Z<540?"ПОТОК":"ПУШКА":P.Pos.Z<690?"ШЛЮЗ":"КАМЕНЬ";
        public string RaidLabel=>Stolen?"ПОДРЫВ   /   "+Remaining.ToString("F1")+" с":StoryPoint==2?"ГЕЛИОС   /   ВХОД":StoryPoint==1?"БАТАРЕИ   /   "+Kills+" ИЗ 3":"A-17   /   СТАРТ";
        public string RaidInstruction=>StoryPoint==0?"Вылетите через шахту":StoryPoint==1?(P.Pos.Z<540?"По потоку к «Гелиосу»":"Сбейте батареи с 155 м"):
            StoryPoint==2?(AtStone?"F   Извлечь камень   /   31 с":P.Pos.Z<694?"Войдите в голубой шлюз":"Найдите солнечный камень"):
            P.Pos.Z>694?"Разворот. Покиньте спутник":P.Pos.Z>265?"По потоку обратно к A-17":"Спрячьтесь внутри шахты";
        public Vector3 RaidGoal
        {
            get
            {
                float z=P.Pos.Z;
                if(StoryPoint==0)return Level.BoreNorth;
                if(Stolen)
                {
                    if(z>675)return Level.IrisPort-Z*22;
                    if(z>251)return SolarWind.Spine(true,Max(207,z-93),Time);
                    return Level.Refuge;
                }
                if(z<542)return SolarWind.Spine(true,Math.Clamp(z+96,211,621),Time);
                if(!PortOpen)
                {
                    Target closest=null;
                    foreach(var b in Batteries)
                        if(b.Gun.Alive && (closest==null || Distance(b.Gun.Pos,P.Pos)<Distance(closest.Pos,P.Pos)))closest=b.Gun;
                    if(closest!=null)return closest.Pos;
                }
                return z<673?Level.IrisPort:Level.Sunstone;
            }
        }
        void StartRaid()
        {
            Map=new Level(Region.OriginMind);
            Map.CarveSatellite();
            Batteries=new SunBattery[Level.Hardpoints.Length];
            P.Pos=Checkpoint=Level.Throne;
            for(int i=0;i<Batteries.Length;i++)
            {
                var b=new SunBattery(Level.Hardpoints[i]);
                Batteries[i]=b;Targets.Add(b.Gun);
            }
            Broadcast(WindWarning,7,Cue.Answer);
        }
        // A retry preserves the tactical checkpoint only while this sortie is open.
        internal void RetryExtraction()
        {
            if(!Raid || StoryPoint!=0)return;
            foreach(var b in Batteries)b.Gun.Hp=0;
            Kills=3;Score=300;
            P.Pos=Level.Sunstone-Z*15;UnlockPort();
            Hint=Level.Sunstone;Inspect();StartPartner();
            Broadcast("Реликварий. F извлечёт камень и запустит отсчёт.",5);
        }
        void UnlockPort()
        {
            StoryPoint=2;Checkpoint=Level.Sunstone-Z*15;Map.OpenSatellite();
            Audio?.Invoke(Cue.System);Pulse=1;
            Broadcast("Оборона снята. Вход в центре спутника отмечен голубым.",5);
        }
        void StepRaid()
        {
            if(Stolen && Ticks>=deadline){StartBlast(false);return;}
            if(PortOpen)return;
            for(int i=0;i<Batteries.Length;i++)
            {
                var b=Batteries[i];
                if(!b.Gun.Alive)continue;
                var pos=b.Gun.Pos;
                var target=DecoyLive && Map.Visible(pos,DecoyPoint)?DecoyPoint:P.Pos;
                if(b.Sequence==0)
                {
                    if((Ticks+96*i)%288!=0 || Hidden || Distance(pos,target)>188 || !Map.Visible(pos,target))continue;
                    b.Sight=Unit(target-pos);b.Sequence=1;Audio?.Invoke(Cue.Fork);
                }
                else if(++b.Sequence==118)
                {
                    // The turret commits a full second before firing. Rocks and wings stop the beam.
                    float range=Map.Ray(pos,b.Sight,210);
                    float d=Hit(pos,b.Sight,P.Pos,Pilot.Radius+.6f);
                    b.BeamEnd=pos+b.Sight*Min(range,d);
                    if(d<range)HurtPilot(10,b.BeamEnd);
                    else Burst(b.BeamEnd,0xff8336,6,12);
                    Audio?.Invoke(Cue.Laser);
                }
                else if(b.Sequence>136)b.Sequence=0;
            }
        }
        void AdvanceRaid(Command cmd)
        {
            if(StoryPoint==0 && P.Pos.Z>183)
            {
                StoryPoint=1;Pulse=1;Audio?.Invoke(Cue.Answer);
                Hint=RaidGoal;
            }
            if(!PortOpen && Kills==Batteries.Length){UnlockPort();Hint=WindGuide(RaidGoal);return;}
            if(AtStone && cmd.Repair)
            {
                StoryPoint=3;deadline=Ticks+WakeLimit*120;Pulse=1;Score+=500;
                P.Battery=1;RecoverModule();ToastTime=0;
                Hint=WindGuide(RaidGoal);
                Burst(Level.Sunstone,0xffbb52,60,24);
                Broadcast("Срыв магнитного поля! До взрыва 31 с. Укройтесь в шахте A-17.",6,Cue.Crown);
            }
            if(Stolen && Distance(P.Pos,Level.Refuge)<15)StartBlast(true);
        }
        void StartBlast(bool protectedShip)
        {
            InRefuge=protectedShip;BlastScene=true;SceneTicks=0;P.Velocity=Vector3.Zero;
            if(protectedShip)
            {
                StoryWriteFailed=!Profile.Atlas.SaveSunstone();
                Score+=500+(int)(Remaining*10);
            }
            else P.Armor=P.Shield=0;
            Audio?.Invoke(Cue.Radio);
        }
        void AdvanceBlast()
        {
            Ticks++;SceneTicks++;
            if(SceneTicks==66)Audio?.Invoke(Cue.Hull);
            if(SceneTicks==160)Audio?.Invoke(InRefuge?Cue.Answer:Cue.Crown);
            if(SceneTicks<414)return;
            State=InRefuge?Phase.Won:Phase.Lost;
            if(InRefuge)Audio?.Invoke(Cue.Spiral);
        }
    }
}

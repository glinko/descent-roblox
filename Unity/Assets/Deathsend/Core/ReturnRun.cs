using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Level
    {
        // Local coordinates of the maintenance spine behind the NEXUS transfer bridge.
        public static readonly Vector3 Transfer=Door, Switchyard=At(0,0,23),
            NorthFuse=At(-16,8,43), SouthFuse=At(16,-8,43),
            Clutch=At(0,0,58), Sump=At(0,-14,58), Rotunda=At(0,-14,87),
            SignalRoom=At(-14,6,102), Vault427=At(0,6,131), Reader427=Vault427-Z*31;
        public static readonly Vector3[] EchoRoute={
            Door+Z*41,Switchyard,At(0,0,43),Clutch,Sump,Rotunda,At(-14,-14,87),
            At(-14,6,87),SignalRoom,At(0,6,102),At(0,6,127),Vault427};
        void CarveService()
        {
            Room(0,0,-9);Room(0,0,1);Room(0,0,23,2);Room(0,0,43,2);
            Path(N(0,0,-9),N(0,0,1),N(0,0,23),N(0,0,43),N(0,0,58),N(0,-14,58),N(0,-14,87));
            for(int i=-1;i<=1;i+=2)
            {
                Path(N(0,0,23),N(16*i,0,23),N(16*i,-8*i,23),N(16*i,-8*i,43),
                    N(16*i,-8*i,58),N(16*i,0,58),N(0,0,58));
                Room(16*i,-8*i,43,2);Room(16*i,-8*i,23);
                Room(16*i,0,58);
            }
            Room(0,0,58,2);Room(0,-14,58);
            Room(0,-14,87,2);Room(-14,-14,87);Room(-14,6,87);
            Path(N(0,-14,87),N(-14,-14,87),N(-14,6,87),N(-14,6,102),N(0,6,102),N(0,6,131));
            Path(N(0,-14,87),N(9,-14,87),N(9,-14,102),N(9,6,102),N(0,6,102));
            Room(-14,6,102,2);Room(0,6,102,2);Room(9,-14,102);
            Box(-3,4,127,3,8,135);
        }
        static string ServiceArea(Vector3 p)=>p.Z>2520?"NEXUS    /    АНГАР 427":
            p.Z>2080?"NEXUS    /    ПОСЛЕДНИЙ ЗАТВОР":p.Z>1780?"NEXUS    /    РУБКА":
            p.Z>1650?"NEXUS    /    КОЛЛЕКТОР":p.Y< -153?"NEXUS    /    ТУРБИННЫЙ ЗАЛ":
            p.Z>1090?"NEXUS    /    ГЛУБОКАЯ ШАХТА":p.X< -80?"NEXUS    /    ВЕРХНИЙ ПРИВОД":
            p.X>80?"NEXUS    /    НИЖНИЙ ПРИВОД":p.Z>340?"NEXUS    /    РАСПРЕДЕЛИТЕЛЬ":
            p.Z>72?"NEXUS    /    ШЛЮЗ 01":"NEXUS    /    ПЕРЕМЫЧКА";
    }

    public enum Mechanism { IrisLock, Rotor, Curtain }
    public readonly struct Machine
    {
        public readonly Vector3 Center;
        public readonly Mechanism Kind;
        public readonly float Phase,Period;
        public Machine(int a,int b,int c,Mechanism kind,float period,float phase=0)
        {Center=Level.At(a,b,c);Kind=kind;Period=period;Phase=phase;}
        public float Cycle(float time)=>(time/Period+Phase)%1;
        public float Angle(float time)=>Cycle(time)*360;
        public float Opening(float time)
        {
            float t=Cycle(time);
            return Kind==Mechanism.Rotor?5.6f:
                Kind==Mechanism.Curtain?(t<.46f?9.95f:0):
                9.65f*Sat(Min((.64f-t)*6,t*6));
        }
        public bool Danger(Vector3 off,float time)
        {
            off.Z=0;
            if(Kind!=Mechanism.Rotor)return off.Length()+Pilot.Radius>Opening(time);
            if(off.Length()<5.6f-Pilot.Radius)return false;
            var v=Rot(Z,-Angle(time)).Apply(off);
            return Max(Abs(v.X),Abs(v.Y))>=5.6f-Pilot.Radius && Min(Abs(v.X),Abs(v.Y))<3.8f;
        }
    }

    public sealed partial class Sortie
    {
        public static readonly Machine[] Plant427={
            new Machine(0,0,11,Mechanism.IrisLock,6),
            new Machine(0,0,32,Mechanism.Curtain,7,.28f),
            new Machine(-16,8,33,Mechanism.Rotor,5),
            new Machine(16,-8,37,Mechanism.Curtain,4),
            new Machine(0,-14,68,Mechanism.Rotor,4),
            new Machine(0,-14,75,Mechanism.Rotor,3.4f,.12f),
            new Machine(0,-14,81,Mechanism.Curtain,4.8f,.6f),
            new Machine(-14,6,96,Mechanism.IrisLock,4),
            new Machine(9,-14,94,Mechanism.Curtain,3.8f),
            new Machine(0,6,112,Mechanism.IrisLock,4.8f),
            new Machine(0,6,119,Mechanism.Curtain,4.1f,.32f)};
        public bool ReturningHome=>Kind==Activity.ReturnFlight;
        public Vector3 DoubleAt {get;private set;}
        public Quaternion DoublePose {get;private set;}=Quaternion.Identity;
        public int TrailIndex {get;private set;}
        public int BounceCount {get;private set;}
        public bool DoubleWaiting {get;private set;}
        public bool UpperFirst {get;private set;}=true;
        public bool ReturnKey=>StoryPoint>=5;
        public bool AtReader=>StoryPoint==7;
        public bool HasFuse(bool top)=>StoryPoint>=4 || StoryPoint==(top?2:3);
        public bool CanSwap=>StoryPoint==1;
        public static bool ValidReturn(int point)=>point>=1 && point<=7;
        public string ReturnLabel=>StoryPoint==0?"ПЕРЕМЫЧКА":StoryPoint==1?"ПРИВОДЫ    0 / 2":StoryPoint<4?
            "ПРИВОДЫ    1 / 2":StoryPoint==4?"СИНХРОНИЗАЦИЯ":StoryPoint==5?"КОЛЛЕКТОР":StoryPoint==6?"РУБКА":"АНГАР   /   427";
        public string ReturnMarker=>StoryPoint==0?"ГРУЗ":StoryPoint<4?"ПРИВОД":StoryPoint==4?"МУФТА":StoryPoint==6?"СВЯЗЬ":AtReader?"АРХИВ":"СЛЕД";
        public int LocalMachine
        {
            get
            {
                int index=-1;
                float length=98;
                for(int i=0;i<Plant427.Length;i++)
                {
                    var a=Plant427[i].Center;
                    float d=Distance(a,P.Pos);
                    if(d<length && Vector3.Dot(P.Forward,a-P.Pos)>-2 && Map.Visible(P.Pos,a)){length=d;index=i;}
                }
                return index;
            }
        }
        Vector3 ReturnGoal=>StoryPoint==0?Level.Transfer:StoryPoint<4?
            (UpperFirst?Level.NorthFuse:Level.SouthFuse):StoryPoint==4?Level.Clutch:
            StoryPoint==5?Level.Rotunda:StoryPoint==6?Level.SignalRoom:Level.Reader427;
        public bool ReadyReturn=>Distance(P.Pos,ReturnGoal)<12;
        public string ReturnObjective=>StoryPoint==0?(ReadyReturn?"F   Передать контейнер":"Доставьте груз к перемычке"):
            StoryPoint<4?(ReadyReturn?"F   Включить привод":UpperFirst?"Включите верхний привод":"Включите нижний привод"):
            StoryPoint==4?(ReadyReturn?"F   Открыть глубокую шахту":"Встретьте двойника у муфты"):
            StoryPoint==5?"За двойником в коллектор":StoryPoint==6?(ReadyReturn?"F   Вызвать двойника":"Доберитесь до рубки"):
            ReadyReturn?"F   Прочитать контейнер":"Найдите заброшенный ангар";
        void SwapLocks()
        {
            if(!CanSwap)return;
            UpperFirst=!UpperFirst;Hint=Map.Guide(P.Pos,Goal);
            Say(UpperFirst?"Маршрут к верхнему приводу":"Маршрут к нижнему приводу");
        }
        static Vector3 Restart427(int point)=>point==0?Level.Origin:point==1?Level.Transfer:point==2?Level.NorthFuse:
            point==3?Level.SouthFuse:point==4?Level.Clutch-Z*26:point==5?Level.Clutch:point==6?Level.Rotunda:Level.SignalRoom;
        void StartReturn()
        {
            State=Phase.Contract;Map=new Level(Region.Service);
            UpperFirst=StoryPoint!=2;
            P.Pos=Checkpoint=Restart427(StoryPoint);
            TrailIndex=AtReader?8:StoryPoint==6?5:StoryPoint>=4?3:StoryPoint>1?1:0;
            DoubleAt=Level.EchoRoute[TrailIndex];
            if(StoryPoint<4)
            {
                Spawn(GuardRole.Warden,Level.Switchyard+X*28+Y*12);
                Spawn(GuardRole.Hunter,Level.At(0,0,43),Level.At(0,0,43),Level.Switchyard);
            }
            foreach(int i in new[]{-1,1})
            {
                var at=i<0?Level.NorthFuse:Level.SouthFuse;
                if(!HasFuse(i<0))
                {
                    Spawn(GuardRole.Warden,at+X*(i*26)+Y*18);
                    Spawn(GuardRole.Flanker,at-Z*23,at+Z*25,at-Z*25);
                }
                Supplies.Add(new Supply(at+X*10));Supplies.Add(new Supply(at-X*10,true));
            }
            if(StoryPoint<6)
            {
                Spawn(GuardRole.Hunter,Level.Clutch+Y*23,Level.Clutch,Level.Clutch+Z*21);
                Spawn(GuardRole.Warden,Level.Rotunda+X*30-Y*8);
            }
            if(!AtReader)
            {
                Spawn(GuardRole.Flanker,Level.SignalRoom-X*16,Level.SignalRoom-Z*23,Level.SignalRoom+Z*18);
                Spawn(GuardRole.Warden,Level.SignalRoom+Z*28+Y*11);
            }
            Supplies.Add(new Supply(Level.Sump+Z*5));
            Supplies.Add(new Supply(Level.Rotunda-Y*6));
            Supplies.Add(new Supply(Level.SignalRoom+Y*5));
        }
        int lastImpact=-300;
        void Chase(Vector3 before)
        {
            if(Ticks==1)Broadcast(StoryPoint==0?"Стыковка отклонена. Ваш корабль уже внутри станции.":"Связь восстановлена. Вторая отметка — ваш код.",6);
            if(Ticks==790 && StoryPoint==0)Broadcast("NEXUS   /   Внутренний борт "+Profile.Code+" запрашивает открытие шлюза.");
            foreach(var rotor in Plant427)
            {
                var c=rotor.Center;
                float side=before.Z-c.Z;
                if(side==0 || side*(P.Pos.Z-c.Z)>0 || Abs(P.Pos.Z-c.Z)>44 ||
                    Abs(P.Pos.X-c.X)>10 || Abs(P.Pos.Y-c.Y)>10 || !rotor.Danger(P.Pos-c,Time))continue;
                P.Pos.Z=c.Z+Sign(side)*3.25f;
                P.Velocity.Z=0;
                if(Ticks-lastImpact>=110)
                {
                    lastImpact=Ticks;BounceCount++;
                    HurtPilot(rotor.Kind==Mechanism.Rotor?12:6,c);
                    Say(rotor.Kind==Mechanism.Rotor?"Держитесь в центре турбины":"Красный барьер. Дождитесь окна");
                }
            }
            // The two locks protect the descending shaft and the approach to the archive.
            if(!ReturnKey && Abs(P.Pos.X)<12 && Abs(P.Pos.Z-1160)<10 && before.Y>=-48 && P.Pos.Y< -48)
            {P.Pos.Y=-47;P.Velocity.Y=0;Say("Включите оба привода и муфту");}
            if(!AtReader && P.Pos.Z>2096 && before.Z<=2096 && Abs(P.Pos.X)<10 && Abs(P.Pos.Y-120)<10)
            {P.Pos.Z=2095;P.Velocity.Z=0;Say("Нужен сигнал из рубки");}
            if(StoryPoint==0 && P.Pos.Z>50){P.Pos.Z=50;P.Velocity.Z=0;Say("F   Передайте груз у перемычки");}
            int limit=StoryPoint==0?0:StoryPoint<=4?3:StoryPoint==5?5:StoryPoint==6?8:11;
            var route=Level.EchoRoute;
            float gap=Distance(P.Pos,DoubleAt);
            DoubleWaiting=TrailIndex>=limit || gap>125;
            if(!DoubleWaiting)
            {
                var dir=route[TrailIndex+1]-DoubleAt;
                var speed=gap<28?68:gap<78?48:25;
                DoublePose=Quaternion.Slerp(DoublePose,Face(dir),.055f);
                DoubleAt+=Limit(dir,speed*StepSeconds);
                if(Distance(DoubleAt,route[TrailIndex+1])<.02f)
                {
                    DoubleAt=route[++TrailIndex];
                    if(TrailIndex==1)Broadcast("Он уходит к муфте. Два привода по бокам питают шахту.",6);
                    if(TrailIndex==3)Broadcast("Он ждёт. Истребители стреляют только по нам.");
                    if(TrailIndex==5)Broadcast("Сигнал уходит в верхнюю рубку.");
                }
            }
            else if(gap>7 && StoryPoint!=0)DoublePose=Quaternion.Slerp(DoublePose,Face(P.Pos-DoubleAt),.025f);
            // A pilot who takes the other branch can rendezvous at the next node.
            // The echo flies there through the tunnel, never through the intervening rock.
            if(DoubleWaiting && TrailIndex<limit && (Distance(P.Pos,route[limit])<110 || TrailIndex<3 && StoryPoint>=2 || StoryPoint>=6 && TrailIndex<5 || AtReader))
            {
                var dir=route[TrailIndex+1]-DoubleAt;
                DoublePose=Quaternion.Slerp(DoublePose,Face(dir),.07f);
                DoubleAt+=Limit(dir,88*StepSeconds);
                if(Distance(DoubleAt,route[TrailIndex+1])<.02f)DoubleAt=route[++TrailIndex];
                DoubleWaiting=false;
            }
        }
        void AdvanceReturn(bool key)
        {
            if(!ReadyReturn || !key && (StoryPoint!=5 || StoryWriteFailed))return;
            int point=StoryPoint==1?(UpperFirst?2:3):StoryPoint==2 || StoryPoint==3?4:StoryPoint+1;
            if(AtReader)
            {
                if(TrailIndex<11){Say("Ждём второй корабль");return;}
                ShowingRecord=true;P.Velocity=P.Angular=Vector3.Zero;Shots.Clear();
                Beam=Hurt=Confirm=0; Audio?.Invoke(Cue.Crown);return;
            }
            if(!RecordPoint(point,Restart427(point)))return;
            if(point==1)Broadcast("Контейнер принят. На радаре второй "+Profile.Code+". Tab   /   сменить привод.",7);
            else if(point<4){UpperFirst=point==3;Broadcast("Первая блокировка снята. Второй привод на другом уровне.");}
            else if(point==4)Broadcast("Шахта запитана. Подойдите к муфте.");
            else if(point==5)Broadcast("Муфта раскрыта. Спускайтесь за ним. В турбинах держите центр.");
            else if(point==6)Broadcast("Слева — шлюз. Справа — обход с барьером.");
            else
            {
                Targets.Clear();Shots.Clear();
                Broadcast("Двадцать четыре запроса на стыковку. Один код.",7,Cue.Answer);
            }
            Hint=Map.Guide(P.Pos,Goal);Burst(Checkpoint,0xb288ff,24,13);
        }
    }
}

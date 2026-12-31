using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3 Anvil=At(0,0,6), MatrixSeat=At(0,0,33);
        public static readonly Vector3[] Bearings={At(4,2,12),At(-4,-2,12)};
        void CarveMaker()
        {
            Room(0,0,-9);Path(N(0,0,-9),N(0,0,0),N(0,0,6));
            Box(-6,-5,-4,6,5,6);
        }
        // The two shoulder plates retract first. The axial die retracts last.
        // Each motion only opens cells. Ships already inside keep their clearance.
        public void Unfold(int phase)
        {
            if(phase==1)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    Room(4*i,2*i,12);
                    Path(N(0,0,4),N(i*4,0,4),N(i*4,i*2,4),N(i*4,i*2,12));
                }
            }
            if(phase==2)
            {
                Path(N(0,0,6),N(0,0,16),N(0,-5,16),N(0,-5,24),N(0,0,24),N(0,0,33));
                Room(0,0,16);Room(0,-5,16);Room(0,-5,24);Room(0,0,24);Room(0,0,33,2);
                for(int i=-1;i<=1;i+=2)
                    Path(N(i*4,i*2,12),N(i*4,i*2,16),N(i*4,0,16),N(0,0,16));
            }
            next.Clear();Revision++;
        }
    }

    public sealed partial class Sortie
    {
        public bool Maker=>Kind==Activity.Architect;
        public bool Collapsing=>Maker && deadline>0;
        public int MachineHits {get;private set;}
        public int FiredLances {get;private set;}
        public Vector3 LanceAim {get;private set;}
        public Vector3 LanceAt {get;private set;}
        public int StrikeIn=>lanceTick-Ticks;
        int lanceTick=-1,lastCrush=-200,phaseTick;
        public float OpenTime=>(Ticks-phaseTick)*StepSeconds;
        public static string PartName(Actor a)=>a==Actor.Dynamo?"Генератор":a==Actor.Coupler?"Привод":"Матрица";
        public bool Insulated(Target t)=>t.Type>=Actor.Dynamo && Distance(P.Pos,t.Pos)>85;
        public string MakerMark=>Collapsing?"ВЫХОД":StoryPoint==0?"ЩИТ":StoryPoint==1?"ПЛЕЧО":"СЕРДЦЕ";
        public string MakerLabel=>Collapsing?"ОБВАЛ   /   "+Ceiling(Remaining)+" С":StoryPoint==0?"АРХИТЕКТОР   /   I":StoryPoint==1?"ПЕРЕСТРОЙКА   /   II":"СЕРДЦЕ   /   III";
        public string MakerText=>Collapsing?"К стартовому шлюзу":StoryPoint==0?"Сбейте генераторы щита":StoryPoint==1?"Уничтожьте оба привода":"Разрушьте матрицу";
        Target NextPart()
        {
            Target best=null;float d=float.MaxValue;
            foreach(var t in Targets)
            {
                if(!t.Alive || t.Type<Actor.Dynamo)continue;
                float l=Distance(t.Pos,P.Pos);
                if(l<d){best=t;d=l;}
            }
            return best;
        }
        public Vector3 MakerGoal=>Collapsing?Level.Origin:NextPart()?.Pos??Level.Anvil;
        void StartMaker()
        {
            Map=new Level(Region.Architect);
            for(int i=1;i<=StoryPoint;i++)Map.Unfold(i);
            P.Pos=Checkpoint=StoryPoint==0?Level.Origin:StoryPoint==1?Z*17:Level.At(0,0,9);
            ArmMachine();
        }
        void ArmMachine()
        {
            phaseTick=Ticks;lanceTick=-1;
            if(StoryPoint==0)
            {
                for(int i=0;i<3;i++)
                    Targets.Add(new Target(Actor.Dynamo,Z*93+Rot(Z,i*120).Apply(Y)*75,245,6.2f));
                Broadcast("GENESIS   /   Сто девяносто метров. Это целый завод.");
            }
            if(StoryPoint==1)
            {
                foreach(var p in Level.Bearings)
                {
                    Targets.Add(new Target(Actor.Coupler,p+Z*13,245,5));
                    Spawn(GuardRole.Hunter,p-Y*6,p+Y*9,p-Z*20);
                }
                Broadcast("Плечи разошлись. За каждым манипулятором есть привод.",6,Cue.Fork);
            }
            if(StoryPoint==2)
            {
                Targets.Add(new Target(Actor.Matrix,Level.MatrixSeat,700,10));
                Spawn(GuardRole.Warden,Level.At(0,-5,16)+X*10);
                Spawn(GuardRole.Flanker,Level.At(0,0,24)+Y*5,Level.At(0,0,24)-X*12,Level.At(0,0,24)+Y*15);
                Broadcast("Под штампом открылся ход. Матрица у него внутри.",6,Cue.Fork);
            }
        }
        // Pose shared by the contact solver and rendering.
        public void Manipulator(int id,out Vector3 a,out Vector3 b,out Vector3 c)
        {
            float theta=Time*24+id*90;
            a=Z*118+Rot(Z,theta).Apply(X)*89;
            b=Z*65+Rot(Z,theta+14).Apply(X)*79;
            c=Z*(37+17*Sin(Time*1.8f+id))+Rot(Z,theta+32).Apply(X)*(29+17*Sin(Time*1.3f+id));
        }
        public static readonly Vector3[] Drums={Level.At(0,0,11),Level.At(0,-5,20),Level.At(0,0,28)};
        public Vector3 DrumAxis(int i)=>Rot(Z,i*71+Time*(i==1?-92:78)).Apply(X);
        void PressArm(Vector3 a,Vector3 b,float radius)
        {
            Vector3 ab=b-a;
            var near=a+ab*Sat(Vector3.Dot(ab,P.Pos-a)/ab.LengthSquared());
            if(Distance(near,P.Pos)>radius+Pilot.Radius || Ticks-lastCrush<120)return;
            lastCrush=Ticks;MachineHits++;HurtPilot(10,near);
            P.Velocity+=Unit(P.Pos-near)*21;
        }
        void StepMaker()
        {
            if(P.Pos.Z<130 && !Collapsing)
            {
                for(int i=0;i<4;i++)
                {
                    Manipulator(i,out var a,out var b,out var c);
                    PressArm(a,b,4);PressArm(b,c,3.25f);
                }
            }
            if(StoryPoint==2)
            {
                for(int i=0;i<Drums.Length;i++)
                {
                    var dir=DrumAxis(i);
                    for(int side=-1;side<=1;side+=2)
                        PressArm(Drums[i]+dir*side*5.8f,Drums[i]+dir*side*9.8f,1.3f);
                }
            }
            if(Collapsing)
            {
                if(Ticks%30==0)
                {
                    var at=P.Pos-P.Forward*10+Y*7*Sin(Time*6)+X*5*Cos(Time*3);
                    Burst(at,0xff7726,12,18);
                }
                return;
            }
            if(lanceTick>0 && StrikeIn==0)
            {
                var aim=Unit(LanceAim-LanceAt);
                Shots.Add(new Projectile{Pos=LanceAt,Velocity=aim*86,Damage=11,Source=GuardRole.Warden});
                Burst(LanceAt,0xff5332,13,22);FiredLances++;Audio?.Invoke(Cue.Crown);
            }
            if(Ticks-phaseTick<100 || lanceTick>0 && StrikeIn> -175)return;
            var t=NextPart();
            if(t==null || Distance(P.Pos,t.Pos)>150 || !Map.Visible(P.Pos,t.Pos))return;
            LanceAt=t.Pos;LanceAim=P.Pos+P.Velocity*.21f;lanceTick=Ticks+92;
        }
        void AdvanceMaker(Command cmd)
        {
            if(StoryWriteFailed && !cmd.Repair)return;
            if(Collapsing)
            {
                if(Distance(P.Pos,Level.Origin)<12)FinishChapter();
                else if(Remaining<=0)State=Phase.Lost;
                return;
            }
            if(NextPart()!=null)return;
            if(StoryPoint<2)
            {
                if(!RecordPoint(StoryPoint+1,P.Pos))return;
                Map.Unfold(StoryPoint);ArmMachine();Hint=Map.Guide(P.Pos,Goal);
                P.Shield=Max(P.Shield,25);
                return;
            }
            Shots.Clear();lanceTick=-1;deadline=Ticks+48*120;
            Burst(Level.MatrixSeat,0xff692a,120,51);Hint=Map.Guide(P.Pos,Goal);
            Broadcast("Матрица 427   /   Я изготовил каждый ваш корпус. И твой тоже.",9,Cue.Crown);
            Score+=600;
        }
    }
}

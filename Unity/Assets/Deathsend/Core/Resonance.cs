using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    // The three survey chambers belong only to this expedition. They never change
    // a courier's seed, the lift layout or a competitive course.
    public sealed partial class Level
    {
        public static readonly Vector3[] Wells={At(-8,3,1),At(8,0,1),At(0,-5,10)};
        public static readonly string[] WellNames={"ВИЛКА","КОРОНА","СПИРАЛЬ"};
        public static readonly uint[] Bands={0x61e8ff,0xffac51,0xdb90ff};
        static readonly Vector3[] mouths={At(-8,3,-2),At(8,0,-2),At(0,-5,7)};
        public static Vector3 Mouth(int channel)=>mouths[channel];

        void CarveSeam()
        {
            Room(0,0,-9);Room(0,0,-3);
            Path(N(0,0,-9),N(0,0,-3));
            Path(N(0,0,-3),N(-4,0,-3),N(-4,3,-3),N(-8,3,-3),N(-8,3,1));
            Path(N(0,0,-3),N(8,0,-3),N(8,0,1));
            Path(N(0,0,-3),N(0,-5,-3),N(0,-5,10));
            // A high bridge and a descending pair of shafts complete the loop.
            Path(N(-8,3,1),N(-8,3,5),N(0,3,5),N(8,3,5),N(8,0,5),N(8,0,1));
            Path(N(-8,3,5),N(-8,-5,5),N(-8,-5,10),N(0,-5,10),
                N(8,-5,10),N(8,-5,5),N(8,0,5));
            foreach(var well in Wells){var c=Cell.At(well);Room(c.A,c.B,c.C,2);}
        }
        internal static string SeamArea(Vector3 p)
        {
            for(int i=0;i<3;i++)if(Distance(p,Wells[i])<67)return "A-17    /    "+WellNames[i];
            return p.Z< -115?"A-17    /    УСТЬЕ":p.Y< -45?"A-17    /    СЛЕПОЙ СТВОЛ":
                p.Y>35?"A-17    /    ВЕРХНИЙ МОСТ":"A-17    /    РАЗВИЛКА";
        }
    }

    public sealed partial class Continuity
    {
        public int BoreMask {get;private set;}
        public int LastBore {get;private set;}
        public bool ContactLogged {get;private set;}
        public bool HasEchoData=>BoreMask!=0 || ContactLogged;
        public static int Scans(int bits)=>(bits&1)+((bits>>1)&1)+((bits>>2)&1);
        static bool ValidSignal(int mask,int last,int complete)=>mask>=0 && mask<=7 && last>=0 && last<3 &&
            (complete==0 || complete==1) && (mask==0?complete==1 && last==0:(mask&(1<<last))!=0);
        internal bool LogWell(int i)
        {
            if(i<0 || i>2 || (BoreMask&(1<<i))!=0)return false;
            return Commit(()=>{BoreMask|=1<<i;LastBore=i;});
        }
        internal bool DecodeSignal()=>BoreMask==7 && Commit(()=>{BoreMask=LastBore=0;ContactLogged=true;});
    }

    public sealed partial class Sortie
    {
        public const int SyncTicks=150;
        public bool Listening=>Kind==Activity.Resonance;
        public int Channel {get;private set;}
        public int Scanned {get;private set;}
        public int Readings=>Continuity.Scans(Scanned);
        public bool Logged(int index)=>(Scanned&(1<<index))!=0;
        public bool CanTune=>Listening && Readings<2 && !Ended && !EchoWriteFailed;
        public Vector3 Well=>Level.Wells[Channel];
        public int SampleTicks {get;private set;}
        public float WellDistance=>Distance(P.Pos,Well);
        public bool WithinBand=>WellDistance<11;
        public bool EchoWriteFailed {get;private set;}
        public Target Listener {get;private set;}
        public bool FoundSignal=>Listener!=null;
        public bool FragmentReady=>FoundSignal && !Listener.Alive;
        public bool Pinpointed=>Readings>=2 || (WellDistance<82 && Map.Visible(P.Pos,Well));
        public Vector3 SignalGoal=>Listener?.Alive==true?Listener.Pos:Pinpointed?Well:Level.Mouth(Channel);
        public string SignalMarker=>FragmentReady?"ЗАПИСЬ":FoundSignal?"ЛОВЕЦ":Pinpointed?"ЗОНД":"ОТКЛИК";
        public string SignalObjective=>EchoWriteFailed?"F    Повторить запись":FragmentReady?
            (WithinBand?"F    Расшифровать ответ":"Вернитесь к скважине"):FoundSignal?
            (CoreOpen?"Огонь по ядру!":Charging?"Уходите с луча!":"Дождитесь раскрытия"):
            WithinBand?(P.Velocity.Length()>7?"X    Погасите скорость":"Синхронизация зонда"):
            Readings==2?"Найдите источник ответа":"Исследуйте скважины   "+Readings+" / 3";
        public float PingPulse=>Sat(1-(Ticks-lastPing)/92f);
        int nextPing,lastPing=-120;
        void StartSignal()
        {
            State=Phase.Contract;
            Map=new Level(Region.Seam);
            Scanned=Profile.BoreMask;
            Channel=Readings==0?0:Profile.LastBore;
            P.Pos=Checkpoint=Readings==0?Level.Origin:Well;
            if(Scanned==7)WakeListener();
            else
            {
                if(Readings!=0)NextChannel();
                Say(Readings==0?"Устье   /   Незнакомый сигнал":"Зонды в сети   /   "+Readings+" из 3");
            }
            P.Rotation=Face(Map.Guide(P.Pos,SignalGoal)-P.Pos);
        }
        void NextChannel()
        {
            do Channel=(Channel+1)%3;while(Logged(Channel));
            SampleTicks=0;
            Hint=Map.Guide(P.Pos,Goal);
            nextPing=Ticks+1;
        }
        void TuneNext()
        {
            if(!CanTune)return;
            NextChannel();
            Say("Канал   /   "+Level.WellNames[Channel]);
        }
        void AdvanceSignal(bool confirm)
        {
            if(FoundSignal)
            {
                if(!FragmentReady)return;
                if(!recovered)
                {
                    recovered=true;
                    Shots.Clear();
                    Burst(Listener.Pos,0xe369ff,65,27);
                    Audio?.Invoke(Cue.Answer);
                    Say("Ловец распался. Ответ в скважине");
                    Hint=Map.Guide(P.Pos,Well);
                }
                if(!confirm)return;
                if(!WithinBand){Say("Подлетите к зонду");return;}
                EchoWriteFailed=!Profile.DecodeSignal();
                if(EchoWriteFailed){Say("Нет записи на диск. Повторите F");return;}
                State=Phase.Won;Audio?.Invoke(Cue.System);
                return;
            }
            if(Ticks>=nextPing)
            {
                lastPing=Ticks;
                nextPing=Ticks+50+(int)Min(155,WellDistance*.61f);
                Audio?.Invoke((Cue)((int)Cue.Fork+Channel));
            }
            if(EchoWriteFailed)
            {
                if(!confirm)return;
            }
            else
            {
                // Proximity wins over the receiver dial. A pilot may discover
                // any well first, even if flying with the sound off.
                for(int i=0;i<3;i++)
                    if(!Logged(i) && i!=Channel && Distance(P.Pos,Level.Wells[i])<20)
                    {Channel=i;SampleTicks=0;nextPing=Ticks+1;Hint=Well;}
                if(!WithinBand || P.Velocity.Length()>7){SampleTicks=0;return;}
                if(++SampleTicks<SyncTicks)return;
            }
            EchoWriteFailed=!Profile.LogWell(Channel);
            if(EchoWriteFailed){Say("Нет записи на диск. Повторите F");return;}
            Checkpoint=Well;Scanned=Profile.BoreMask;
            Burst(Well,Level.Bands[Channel],34,15);
            Audio?.Invoke(Cue.System);
            SampleTicks=0;
            if(Scanned==7){WakeListener();return;}
            NextChannel();
            Say(Readings==2?"Координаты третьей вычислены":"Первый зонд слышит второй");
        }
        bool recovered;
    }
}

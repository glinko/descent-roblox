using System;
using System.Numerics;
using static System.MathF;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Level
    {
        public static readonly Vector3 DuetFork=At(0,0,0), DuetPost=At(-8,0,0),DuetPlate=At(-8,6,14),
            DuetKey=At(8,-6,14),DuetHub=At(0,-6,28),DuetPrison=At(0,-6,39),DuetSource=At(0,6,50);
        void CarveDuet()
        {
            Room(0,0,-9);Room(0,0,0,2);
            Path(N(0,0,-9),N(0,0,0));
            for(int i=-1;i<=1;i+=2)
            {
                Path(N(0,0,0),N(8*i,0,0),N(8*i,-6*i,0),N(8*i,-6*i,14));
                Room(8*i,0,0);Room(8*i,-6*i,0);Room(8*i,-6*i,14,2);
            }
            Path(N(8,-6,14),N(8,-6,28),N(0,-6,28),N(0,-6,39),N(0,6,39),N(0,6,50));
            Room(8,-6,28);Room(0,-6,28,2);Room(0,-6,39,2);Room(0,6,39);Room(0,6,50,2);
        }
        static string ChoirSite(Vector3 p)=>p.Z>910?"GENESIS   /   ПАМЯТЬ":p.Z>700?"GENESIS   /   ЛОВУШКА":
            p.Z>370?"GENESIS   /   СЧИТЫВАТЕЛЬ":p.X< -55?"GENESIS   /   ПРИВОД I":p.X>55?"GENESIS   /   ПРИВОД II":"GENESIS   /   РАЗВИЛКА";
    }
    public sealed partial class Sortie
    {
        public bool Duet=>Kind==Activity.SecondVoice;
        public bool PoweredByWing=>Formation==WingOrder.Operate && Distance(friend,Level.DuetPlate)<9;
        public Vector3 RescueSpot=>Level.DuetPrison+Y*13;
        public bool SavingPilot=>Duet && StoryPoint==4 && PrisonAge>2.5f;
        public int RecoveryTicks {get;private set;}
        public float PrisonAge=>RecoveryTicks*StepSeconds;
        public int DataTicks {get;private set;}
        public bool GateCaptured=>Formation==WingOrder.Protect && Distance(friend,Level.DuetHub)<17;
        public bool InSocketPair=>Distance(P.Pos,Level.DuetKey)<11;
        public bool WingRebelled {get;private set;}
        public bool DeviceFired {get;private set;}
        int rescueHold,rememberAt;
        bool waveStarted;
        public string VoiceMarker=>StoryPoint==0?"ВЫЗОВ":StoryPoint==1?"КЛЮЧ II":StoryPoint==2?"УЗЕЛ":
            StoryPoint==3?"ЗАПИСЬ":StoryPoint==4?"ПОЛЕ":"ПАМЯТЬ";
        Vector3 VoiceGoal=>StoryPoint==0?Level.DuetFork:StoryPoint==1?Level.DuetKey:
            StoryPoint==2?Level.DuetHub:StoryPoint<5?Level.DuetPrison:Level.DuetSource;
        public string VoiceGoalText=>StoryPoint switch{
            0=>Distance(P.Pos,Level.DuetFork)>48?"Летите к развилке":Formation==WingOrder.Scout?"Дождитесь разведчика":"4   Разведать левую шахту",
            1=>Formation!=WingOrder.Operate?"6   Занять левый привод":!InSocketPair?"К правому приводу":PoweredByWing?"F   Замкнуть оба контура":"Ждите сигнал напарника",
            2=>Distance(P.Pos,Level.DuetHub)>42?"Летите к считывателю":Formation!=WingOrder.Protect?"5   Защищать считыватель":!GateCaptured?"Напарник занимает позицию":$"Прикрывайте узел   {DataTicks/12}%",
            3=>Distance(P.Pos,Level.DuetPrison)>12?"Проверьте ячейку памяти":"F   Считать запись",
            4=>SavingPilot?"Напарник снимает захват":"Корабль обездвижен",
            _=>Distance(P.Pos,Level.DuetSource)>12?"Поднимайтесь за сигналом":"F   Открыть канал FURNACE"
        };
        void StartVoice()
        {
            Map=new Level(Region.Chorus);
            P.Pos=Checkpoint=StoryPoint switch{0=>Level.Origin,1=>Level.DuetFork,2=>Level.DuetKey,3=>Level.DuetHub,_=>Level.DuetPrison};
            if(StoryPoint<2)Spawn(GuardRole.Warden,Level.DuetKey+X*21+Y*10);
            if(StoryPoint<=2)Supplies.Add(new Supply(Level.DuetHub+Y*5));
            if(StoryPoint==4)RecoveryTicks=1;
        }
        void StepVoice(Vector3 before)
        {
            if(Ticks==1 && StoryPoint==4){StationKeeping=true;Formation=WingOrder.Wait;}
            if(Ticks==1)Broadcast(WingId+(LoanWing?"   /   Временный зонд из ангара 427 на связи.":"   /   Слушаю. По левому каналу кто-то дышит."));
            if(StoryPoint<2 && P.Pos.Z>336 && before.Z<=336)
            {P.Pos.Z=335;P.Velocity.Z=0;Say("Нужны два ключа");}
            if(StoryPoint<3 && P.Pos.Z>616 && before.Z<=616)
            {P.Pos.Z=615;P.Velocity.Z=0;Say("Дождитесь передачи");}
            if(StoryPoint<5 && P.Pos.Y> -64 && before.Y<=-64 && P.Pos.Z>710)
            {P.Pos.Y=-65;P.Velocity.Y=0;}
            if(StoryPoint==4)
            {
                P.Pos=Level.DuetPrison;P.Velocity=Vector3.Zero;RecoveryTicks++;
                if(SavingPilot && !WingRebelled)
                {
                    WingRebelled=true;StationKeeping=false;Formation=WingOrder.Follow;
                    Broadcast(WingId+"   /   Отменяю приказ. Я тебя здесь не оставлю.",6,Cue.Answer);
                }
            }
            if(StoryPoint==5 && rememberAt==0)rememberAt=Ticks;
            if(rememberAt!=0 && Ticks-rememberAt==360)Broadcast(WingId+"   /   Я помню это место. Хотя никогда здесь не был.",8,Cue.Answer);
        }
        void AdvanceVoice(Command cmd)
        {
            bool key=cmd.Repair;
            if(StoryWriteFailed && !key)return;
            switch(StoryPoint)
            {
                case 0:
                    if(WingPing && Formation==WingOrder.Scout && OnStation && Distance(P.Pos,Level.DuetFork)<50 &&
                        RecordPoint(1,Level.DuetFork))
                        Broadcast("За развилкой два ключа. Пошлите напарника налево, идите направо.",7);
                    break;
                case 1:
                    if(!InSocketPair || !key)return;
                    if(!PoweredByWing){Say("6   Нужен второй ключ");return;}
                    if(RecordPoint(2,Level.DuetKey))
                    {
                        DeviceFired=true;Burst(Level.DuetKey,0x62ffcc,48,18);
                        Broadcast("Оба ключа приняты. 1 — верните напарника, 5 — охранять считыватель.",8);
                        OrderWing(WingOrder.Follow);
                    }
                    break;
                case 2:
                    if(!GateCaptured || Distance(P.Pos,Level.DuetHub)>44)return;
                    if(!waveStarted)
                    {
                        waveStarted=true;
                        Spawn(GuardRole.Hunter,Level.DuetHub+Z*75,Level.DuetHub,Level.DuetHub+Z*68);
                        Spawn(GuardRole.Flanker,Level.DuetHub+X*78,Level.DuetHub+X*15,Level.DuetHub);
                        Broadcast("Напарник копирует данные. Защитите его. 3 — огонь по захваченной цели.",6);
                    }
                    if(DataTicks==600)
                        Spawn(GuardRole.Hunter,Level.DuetHub+Z*94,Level.DuetHub,Level.DuetHub+Z*74);
                    DataTicks=Math.Min(1200,DataTicks+1);
                    if(DataTicks>=1200 && RecordPoint(3,Level.DuetHub))
                        Broadcast("Считыватель подключён. Оставьте напарника на посту и проверьте ячейку.",8);
                    break;
                case 3:
                    if(!key || Distance(P.Pos,Level.DuetPrison)>12)return;
                    if(!RecordPoint(4,Level.DuetPrison))return;
                    Targets.Clear();Shots.Clear();P.Pos=Level.DuetPrison;P.Velocity=Vector3.Zero;
                    Formation=WingOrder.Wait;StationKeeping=true;
                    Broadcast("ЗАХВАТ   /   Тяга отключена. Напарнику приказано ждать.",3,Cue.Hull);
                    break;
                case 4:
                    if(!SavingPilot || Distance(friend,RescueSpot)>9)return;
                    if(++rescueHold>=240 && RecordPoint(5,Level.DuetPrison))
                    {
                        Burst(P.Pos+Y*8,0x71ffce,58,17);P.Shield=Max(35,P.Shield);
                        Broadcast("Захват снят. Восходящая шахта открыта.",3);
                    }
                    break;
                case 5:
                    if(key && Distance(P.Pos,Level.DuetSource)<12)
                    {
                        if(Ticks-rememberAt>=840)FinishChapter();else Say("Дождитесь ответа напарника");
                    }
                    break;
            }
        }
    }
}

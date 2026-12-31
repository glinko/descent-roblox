using System;
using System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    // Chapter progress shares the atomic pilot transaction. A replay cannot
    // overwrite an in-progress later mission, an active contract or a wing load.
    public sealed partial class Continuity
    {
        public int Chapters {get;private set;}
        public int ChapterPoint {get;private set;}
        bool ChapterStarted=>Chapters!=0 || ChapterPoint!=0;
        public bool DeliveredParcel=>Chapters>0 || ChapterPoint>0;
        // Once all slots are complete the checkpoint stores the permanent branch.
        public Ending Future=>Chapters==8?(Ending)ChapterPoint:Ending.None;
        static bool ValidChapter(int completed,int point)
        {
            if(point<0)return false;
            return completed switch
            {
                0=>Sortie.ValidReturn(point),
                1=>point<=5,2=>point<=3,3=>point<=2,4=>point<=4,
                5=>point<=4,6=>point<=6,7=>point<=3,8=>point>=1 && point<=3,
                _=>false
            };
        }
        internal bool ConfirmWorld(Ending future)
        {
            if(Chapters!=7 || future<Ending.Union || future>Ending.Legacy)return false;
            return Commit(()=>{Chapters=8;ChapterPoint=(int)future;});
        }
        public bool CanFly(Activity flight)=>flight==Activity.SolarWake || HasParcel && flight>=Activity.ReturnFlight && flight<=Activity.Reunion &&
            (int)flight-(int)Activity.ReturnFlight<=Chapters;
        internal bool SaveChapter(Activity flight,int point,bool finish=false)
        {
            if(flight==Activity.SolarWake || !CanFly(flight) || finish && flight==Activity.Reunion)return false;
            int n=(int)flight-(int)Activity.ReturnFlight;
            if(n<Chapters || !finish && point==ChapterPoint)return true;
            int done=finish?n+1:n;
            int next=finish?0:point;
            return ValidChapter(done,next) && Commit(()=>{Chapters=done;ChapterPoint=next;});
        }
    }

    public sealed partial class Sortie
    {
        public bool Story=>Kind>=Activity.ReturnFlight;
        public int ChapterNumber=>(int)Kind-(int)Activity.ReturnFlight;
        public bool StoryWriteFailed {get;private set;}
        public int StoryPoint {get;private set;}
        public bool ShowingRecord {get;private set;}
        public int SceneTicks {get;private set;}
        public float SceneTime=>SceneTicks*StepSeconds;
        public const int RecordDuration=120*16;
        public string StoryMarker=>InRadiation?"ПОТОК":Raid?RaidMarker:Finale?FinaleMark:Orbit?OrbitMark:Split?SplitMark:MirrorRun?MirrorRunMark:Maker?MakerMark:Smelting?FurnaceMark:Duet?VoiceMarker:ReturnMarker;
        public string StoryObjective=>InRadiation?"Вернитесь в голубой поток":Raid?RaidInstruction:StoryWriteFailed?"F   Повторить запись":Finale?FinaleText:Orbit?OrbitText:Split?SplitText:MirrorRun?MirrorRunText:Maker?MakerText:Smelting?FurnaceText:Duet?VoiceGoalText:ReturnObjective;
        public Vector3 StoryGoal=>InRadiation?Shelter: Raid?RaidGoal:Finale?FinaleGoal:Orbit?OrbitGoal:Split?SplitGoal:MirrorRun?MirrorRunGoal:Maker?MakerGoal:Smelting?FurnaceGoal:Duet?VoiceGoal:ReturnGoal;
        public string StoryResult=>Raid?RaidResult:Finale?EndingText:Orbit?"Сохранён первый голос   /   Три пути к ядру":Split?"FRACTURE   /   Опознана подпись Первородного":MirrorRun?"Зеркало   /   Уцелела запись первого раскола":Maker?"Чертёж найден   /   Все корабли создал Архитектор":Smelting?"Кузница   /   Канал Архитектора открыт":Duet?"Восстановлен канал FURNACE":"Архив 427   /   "+Profile.Code;
        public string StoryLabel=>Raid?RaidLabel:Finale?FinaleLabel:Orbit?OrbitLabel:Split?SplitLabel:MirrorRun?MirrorRunLabel:Maker?MakerLabel:Smelting?FurnaceLabel:Duet?"ГОЛОС   /   "+(StoryPoint+1)+" ИЗ 6":ReturnLabel;
        public string StoryRadio {get;private set;}="";
        public int RadioEnd {get;private set;}
        public bool Speaking=>Ticks<RadioEnd;
        void Broadcast(string text,int seconds=5,Cue sound=Cue.Radio)
        {
            StoryRadio=text;RadioEnd=Ticks+120*seconds;Audio?.Invoke(sound);
        }
        void StartStory()
        {
            if(Profile==null || !Profile.CanFly(Kind))throw new InvalidOperationException("Chapter locked");
            StoryPoint=!Raid && ChapterNumber==Profile.Chapters?Profile.ChapterPoint:0;
            State=Phase.Contract;
            if(Raid)StartRaid();else if(Maker)StartMaker();else if(MirrorRun)StartMirrorRun();else if(Split)StartSplit();else if(Orbit)StartOrbit();else if(Finale)StartFinale();else if(Smelting)StartFurnace();else if(Duet)StartVoice();else StartReturn();
        }
        void StepStory(Vector3 before,Command cmd)
        {
            if(Orbit){StepWind();if(Ended)return;}
            if(Raid)StepRaid();else if(Maker)StepMaker();else if(MirrorRun)StepMirrorRun();else if(Split)StepSplit();else if(Orbit)StepOrbit();else if(Finale)StepFinale();else if(Smelting)StepFurnace(before);else if(Duet)StepVoice(before);else Chase(before);
        }
        void StoryRoute(){if(Finale)PickFuture();else if(Orbit && !Raid)SelectBore();else if(MirrorRun)PhaseLens();else if(Smelting)ChooseCooling();else if(ReturningHome)SwapLocks();}
        void AdvanceStory(Command cmd)
        {
            if(InRadiation)return;
            if(Raid)AdvanceRaid(cmd);else if(Maker)AdvanceMaker(cmd);else if(MirrorRun)AdvanceMirrorRun(cmd);else if(Split)AdvanceSplit(cmd);else if(Orbit)AdvanceOrbit(cmd);else if(Finale)AdvanceFinale(cmd);else if(Smelting)AdvanceFurnace(cmd);else if(Duet)AdvanceVoice(cmd);else AdvanceReturn(cmd.Repair);
        }
        bool RecordPoint(int point,Vector3 checkpoint)
        {
            StoryWriteFailed=!Profile.SaveChapter(Kind,point);
            if(StoryWriteFailed)return false;
            StoryPoint=point;Checkpoint=checkpoint;
            Hint=Map.Guide(P.Pos,Goal);
            Pulse=1;Audio?.Invoke(Cue.System);
            return true;
        }
        void FinishChapter()
        {
            StoryWriteFailed=!Profile.SaveChapter(Kind,0,true);
            if(!StoryWriteFailed)
            {
                if(Partner && !LoanWing && ChapterNumber<4)Profile.Atlas.AllyMoment(ChapterNumber);
                State=Phase.Won;ShowingRecord=false;Audio?.Invoke(Cue.Spiral);
            }
        }
        void RunRecordScene(Command cmd)
        {
            Ticks++;
            if(SceneTicks==360 || SceneTicks==840 || SceneTicks==1440)Audio?.Invoke(Cue.Answer);
            if(SceneTicks<RecordDuration)SceneTicks++;
            if(SceneTicks>=RecordDuration && (!StoryWriteFailed || cmd.Repair))
                FinishChapter();
        }
    }
}

using System;
using System.Numerics;
using static Deathsend.V;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        public WingOrder Formation {get;private set;}
        public Target WingLock {get;private set;}
        public Vector3 WingPoint {get;private set;}
        public bool LoanWing=>Duet && (Profile.Child==0 || !Profile.Atlas.Wing);
        public int WingTier=>LoanWing?1:Profile.Atlas.Tier;
        public string WingId=>LoanWing?"Зонд 427":"DS-"+Profile.Child;
        public string FormationName=>Formation==WingOrder.Attack?"АТАКА":Formation==WingOrder.Scout?"ПОИСК":
            Formation==WingOrder.Protect?"ЗАЩИТА":Formation==WingOrder.Operate?"ПРИВОД":
            StationKeeping?"ЖДУ":CarryingSample?"ГРУЗ   "+Devices.Origin(Profile.Atlas.Cargo):"В КРЫЛЕ";
        public bool OnStation=>Partner && Distance(friend,WingPoint)<10;
        public int Contacts {get;private set;}
        public int ScoutUntil {get;private set;}
        public bool WingPing=>Partner && Ticks<ScoutUntil;
        bool scannedByWing;
        void ClearWingTask()
        {
            Formation=WingOrder.Follow;WingLock=null;WingPoint=friend;
            Contacts=ScoutUntil=0;scannedByWing=false;
        }
        Vector3 PointAhead()
        {
            float d=Map.Ray(P.Pos,P.Forward,131);
            var point=P.Pos+P.Forward*MathF.Max(0,d-6);
            return Map.IsClear(point,3)?point:P.Pos;
        }
        void OrderWing(WingOrder command)
        {
            if(command==WingOrder.None || command==WingOrder.Sensor || Duet && StoryPoint==4)return;
            var mark=Lock;
            if(command==WingOrder.Attack && (mark==null || !mark.Hostile || !mark.Alive))
            {Say("3   Наведитесь на противника");return;}
            if(command==WingOrder.Operate && (!Duet || StoryPoint!=1))
            {Say("Рядом нет парного привода");return;}
            Formation=command;StationKeeping=command==WingOrder.Wait;
            WingLock=command==WingOrder.Attack?mark:null;
            WingPoint=command switch{
                WingOrder.Wait=>friend,
                WingOrder.Operate=>Level.DuetPlate,
                WingOrder.Protect=>Duet && StoryPoint==2?Level.DuetHub:Distance(P.Pos,Goal)<155 && Map.Visible(P.Pos,Goal)?Goal:P.Pos,
                WingOrder.Scout=>Duet && StoryPoint<=1?Level.DuetPost:PointAhead(),
                WingOrder.Attack=>mark.Pos,
                _=>P.Pos};
            scannedByWing=false;
            bool close=!LoanWing && Profile.Atlas.Pact>=24;
            string reply=command switch{
                WingOrder.Attack=>"Цель вижу", WingOrder.Protect=>"Прикрою узел",
                WingOrder.Operate=>"Лечу к приводу", WingOrder.Scout=>"Проверю тоннель",
                WingOrder.Wait=>close?"Жду. Возвращайся.":"Держу позицию", _=>close?"Снова вместе":"Иду за тобой"};
            Say(WingId+"   /   "+reply);Audio?.Invoke(Cue.Radio);
        }
        void PlanWingTask(WingOrder command)
        {
            OrderWing(command);
            if(Formation==WingOrder.Attack)
            {
                if(WingLock==null || !WingLock.Alive || !Targets.Contains(WingLock))
                {ClearWingTask();Say("Цель потеряна. Возвращаюсь.");}
                else WingPoint=WingLock.Pos;
            }
            if(Formation==WingOrder.Scout && OnStation && (!scannedByWing || !WingPing && Duet && StoryPoint==0))
            {
                scannedByWing=true;ScoutUntil=Ticks+1200;Contacts=0;
                foreach(var t in Targets)if(t.Alive && t.Hostile && Distance(friend,t.Pos)<145)Contacts++;
                Say(WingId+"   /   Контакты   "+Contacts);
                Audio?.Invoke(Cue.Fork);
            }
            if(StationKeeping || Ticks%8!=0 && command==WingOrder.None)return;
            var to=WingPoint;
            if(Formation==WingOrder.Follow)
            {
                to=P.Pos;var offset=to+P.Right*7+P.Forward*3;
                if(Map.IsClear(offset,2) && Map.ClearLine(to,offset))to=offset;
            }
            if(Formation==WingOrder.Attack && Distance(friend,to)<34 && Map.Visible(friend,to))to=friend;
            if(Duet && SavingPilot)to=RescueSpot;
            destination=Map.Guide(friend,to,friendRoute);
        }
    }
}

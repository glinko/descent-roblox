using System;
using System.Numerics;
using static Deathsend.V;
using static System.MathF;

namespace Deathsend
{
    public sealed partial class Sortie
    {
        public bool Partner {get;private set;}
        public bool StationKeeping {get;private set;}
        public Vector3 Friend=>friend;
        public Quaternion FriendPose {get;private set;}=Quaternion.Identity;
        public Vector3 SalvoPoint {get;private set;}
        public bool WingFiring=>Ticks<flashOff;
        public int WingStrikes {get;private set;}
        public bool Ferry=>Partner && Free && Profile.Atlas.Cargo==(int)Map.World+1;
        public bool CarryingSample=>Partner && Profile.Atlas.Cargo!=0;
        Vector3 friend,friendVel,destination;
        Level.Navigator friendRoute;
        Level homeMap;
        int nextVolley,flashOff,course;
        void StartPartner()
        {
            // Do not duplicate the courier on a scripted escort, or reveal the pilot during the quiet encounter.
            Partner=Profile!=null && Profile.Child>0 && Profile.Atlas.Wing && !Paired &&
                !Racing && !Trial && !Escorting && !Silent && !Drill && !Shifting;
            if(!Partner)return;
            homeMap=Map;friendRoute=new Level.Navigator();
            var spawn=P.Pos+P.Right*6+P.Forward*3;
            friend=Map.IsClear(spawn,2)&&Map.ClearLine(P.Pos,spawn)?spawn:P.Pos;
            friendVel=Vector3.Zero;destination=friend;FriendPose=P.Rotation;
            StationKeeping=false;nextVolley=Ticks+90;flashOff=0;
        }
        void FlyFriend(WingOrder command)
        {
            if(homeMap!=Map)StartPartner();
            var a=Profile.Atlas;
            if(command==WingOrder.Wait || command==WingOrder.Follow)
            {
                StationKeeping=command==WingOrder.Wait;
                Say("DS-"+Profile.Child+(StationKeeping?"   /   Держу позицию":"   /   Иду за тобой"));
                Audio?.Invoke(Cue.Radio);
            }
            if(!StationKeeping && (Ticks%8==0 || command==WingOrder.Follow))
            {
                var to=P.Pos;var offset=to+P.Right*7+P.Forward*3;
                if(Map.IsClear(offset,2) && Map.ClearLine(to,offset))to=offset;
                destination=Map.Guide(friend,to,friendRoute);
            }
            var want=StationKeeping?Vector3.Zero:Limit((destination-friend)*4,71+a.Tier*6);
            friendVel+=Limit(want-friendVel,195*StepSeconds);
            Map.Move(ref friend,ref friendVel,1.8f,StepSeconds);
            if(friendVel.LengthSquared()>9)FriendPose=Quaternion.Slerp(FriendPose,Face(friendVel),.06f);
            if(Ferry && Distance(friend,HomeDock)<21 && Distance(P.Pos,HomeDock)<25)
            {
                a.Unload();Say("DS-"+Profile.Child+"   /   Образец доставлен   +12 опыта");
                Audio?.Invoke(Cue.Shield);Burst(friend,0x76efff,24,11);
            }
            if(Free && !StationKeeping && Ticks%30==0 && Distance(friend,P.Pos)<27 && P.Velocity.LengthSquared()>100)
            {
                if(++course%80==0)a.Learn(1);
            }
            if(Hidden || Sleeping || Ticks<nextVolley || Ticks%12!=0 || Distance(friend,P.Pos)>112)return;
            Target best=null;
            float closest=a.Tier==3?96:68;
            foreach(var t in Targets)
            {
                if(!t.Alive || !t.Hostile || t.Type==Actor.Listener && !CoreOpen || Prism && Protected(t))continue;
                float d=Distance(friend,t.Pos);
                if(d>closest || !Map.Visible(friend,t.Pos))continue;
                closest=d;best=t;
            }
            if(best==null)return;
            SalvoPoint=best.Pos;flashOff=Ticks+16;
            nextVolley=Ticks+(a.Tier==1?192:120);
            FriendPose=Face(SalvoPoint-friend);
            Damage(best,a.Tier==3?17:12,best.Pos);
            WingStrikes++;a.Learn(best.Alive?1:4);
        }
    }
}

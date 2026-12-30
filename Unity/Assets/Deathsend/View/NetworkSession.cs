using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Numerics;

namespace Deathsend
{
    public sealed partial class Session
    {
        internal PairRoom Room {get;private set;}
        internal List<string> Addresses {get;private set;}
        internal int InterfaceIndex;
        internal string Destination="";
        internal bool Guest {get;set;}
        internal bool Duel=>Room?.Duel??Choice==Activity.Deathmatch;
        internal int NetworkPort=PairLink.Port;
        internal void Network()
        {
            if(Choice!=Activity.Deathmatch)Choose(Activity.Racing);
            drag=false;Mode=ScreenMode.Network;
            Addresses=PairLink.Local();
            InterfaceIndex=0;
        }
        internal void Connect(bool host)
        {
            if(Room!=null || Mode!=ScreenMode.Network)return;
            var ip=host?Addresses[InterfaceIndex]:Destination;
            if(!PairLink.Private(ip,out _)){Notice("Введите локальный IPv4 ведущего");return;}
            try
            {
                Room=new PairRoom(host,ip,Index,NetworkPort,Duel,Rift){Sound=cue=>{if(!Quiet)Play?.Invoke(cue);}};
                MessageTime=0;
            }
            catch(Exception e) when(e is SocketException || e is NotSupportedException || e is UnauthorizedAccessException)
            {Notice(host?"Адрес занят или недоступен":"Не удалось подключиться");}
        }
        internal void Leave()
        {
            Room?.Dispose();Room=null;Game=null;
            Mode=ScreenMode.Bay;MessageTime=0;drag=false;boostFov=0;
        }
        void UpdateRoom(Frame f)
        {
            var mode=Mode;
            Clock+=f.Dt;MessageTime-=f.Dt;
            if(mode==ScreenMode.Network && Room==null)
            {
                if(f.Back){Leave();return;}
                if(f.Location && !Duel)ChangeLocation();
                if(f.Tab)Choose(Duel?Activity.Racing:Activity.Deathmatch);
                if(f.Erase && Destination.Length>0)Destination=Destination.Substring(0,Destination.Length-1);
                foreach(char c in f.Text??"")
                {
                    if(Destination.Length>=15)break;
                    if(c>='0' && c<='9')Destination+=c;
                    else if(c=='.' || c==',')Destination+=".";
                }
                if(f.Action)Connect(false);
                else if(f.Click)Interface.Draw(this,null);
                return;
            }
            if(mode==ScreenMode.Disconnect)
            {
                if(f.Back || f.Action)Mode=ScreenMode.Flight;
                else if(f.Tab){Leave();return;}
            }
            else if(mode==ScreenMode.Flight)
            {
                if(f.Back)Mode=ScreenMode.Disconnect;
                if(f.Camera)Cockpit=!Cockpit;
            }
            else if(f.Back){Leave();return;}
            else if(f.Action)Room.Confirm();
            if(f.Click && mode==Mode && !InFlight)Interface.Draw(this,null);
            if(Room==null || Room.Closed)return;
            bool active=InFlight && !f.FocusLost;
            var look=active?new Vector2(f.Delta.X,f.Delta.Y*(Invert?1:-1))*(.0038f*Sensitivity):default;
            Room.Update(f.Dt,look,active?f.Controls:new Command{Brake=true});
            if(Room.Closed)
            {
                if(Room.State==RoomState.Result)return;
                string failure=Room.Failure;
                Leave();Network();Notice(failure);return;
            }
            if(Room.State==RoomState.Lobby){Choice=Room.Duel?Activity.Deathmatch:Activity.Racing;if(!Room.Duel)Rift=Room.Rift;}
            if(Room.Game==null)return;
            if(Game!=Room.Game)
            {
                Game=Room.Game;
                boostFov=0;
                Mode=ScreenMode.Flight;
            }
            boostFov+=((Game.P.Boosting?3:0)-boostFov)*(1-MathF.Exp(-7*f.Dt));
            if(Room.State==RoomState.Result)Mode=ScreenMode.Report;
        }
    }
}

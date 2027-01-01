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
        internal int NetworkPort=PairLink.Port, FleetPort=FleetRoom.Port;
        internal FleetRoom Fleet {get;private set;}
        internal bool Online=>Room!=null || Fleet!=null;
        internal int ArenaChoice=-1;
        internal void SelectNet(int choice)
        {
            if(Online)return;
            ArenaChoice=choice<0?-1:choice;
            Choose(choice< -1?Activity.Racing:Activity.Deathmatch);
            if(choice< -1 && Rift!=(choice==-2))ChangeLocation();
        }
        internal void Network()
        {
            ArenaChoice=-1;
            if(Choice!=Activity.Deathmatch)Choose(Activity.Racing);
            drag=false;Mode=ScreenMode.Network;
            Addresses=PairLink.Local();
            InterfaceIndex=0;
        }
        internal void Connect(bool host)
        {
            if(Online || Mode!=ScreenMode.Network)return;
            var ip=host?Addresses[InterfaceIndex]:Destination;
            if(!PairLink.Private(ip,out _)){Notice("Введите локальный IPv4 ведущего");return;}
            try
            {
                if(ArenaChoice>=0)Fleet=new FleetRoom(host,ip,Index,(ArenaMode)ArenaChoice,FleetPort){Sound=cue=>{if(!Quiet)Play?.Invoke(cue);}};
                else Room=new PairRoom(host,ip,Index,NetworkPort,Duel,Rift){Sound=cue=>{if(!Quiet)Play?.Invoke(cue);}};
                MessageTime=0;
            }
            catch(Exception e) when(e is SocketException || e is NotSupportedException || e is UnauthorizedAccessException)
            {Notice(host?"Адрес занят или недоступен":"Не удалось подключиться");}
        }
        internal void Leave()
        {
            Room?.Dispose();Room=null;Fleet?.Dispose();Fleet=null;Game=null;
            Mode=ScreenMode.Bay;MessageTime=0;drag=false;boostFov=0;
        }
        void UpdateRoom(Frame f)
        {
            var mode=Mode;
            Clock+=f.Dt;MessageTime-=f.Dt;
            if(mode==ScreenMode.Network && !Online)
            {
                if(f.Back){Leave();return;}
                if(f.Location && !Duel)ChangeLocation();
                if(f.Tab)SelectNet(!Duel?(Rift?-1:-2):ArenaChoice==3?-3:ArenaChoice+1);
                if(f.Left || f.Right)Cycle(f.Left?-1:1);
                if(f.Network){Connect(true);return;}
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
                if(f.Tab && Fleet!=null)Fleet.VisibleTable=!Fleet.VisibleTable;
            }
            else if(f.Back){Leave();return;}
            else if(Fleet!=null)
            {
                if(f.Action)Fleet.Confirm();
                else if(f.Tab)Fleet.SwitchTeam();
            }
            else if(f.Action)Room.Confirm();
            if(f.Click && mode==Mode && !InFlight)Interface.Draw(this,null);
            if(!Online)return;
            bool active=InFlight && !f.FocusLost;
            var look=active?new Vector2(f.Delta.X,f.Delta.Y*(Invert?1:-1))*(.0038f*Sensitivity):default;
            Command cmd=active?f.Controls:new Command{Brake=true};
            if(Fleet!=null)
            {
                Fleet.Update(f.Dt,look,cmd);
                if(Fleet.Closed)
                {
                    if(Fleet.State==RoomState.Result)return;
                    int choice=ArenaChoice;
                    string error=Fleet.Failure;Leave();Network();SelectNet(choice);Notice(error);return;
                }
                ArenaChoice=(int)Fleet.Mode;
                PresentMatch(Fleet.Game,Fleet.State,f.Dt);
                return;
            }
            if(Room.Closed)return;
            Room.Update(f.Dt,look,cmd);
            if(Room.Closed)
            {
                if(Room.State==RoomState.Result)return;
                string failure=Room.Failure;
                Leave();Network();Notice(failure);return;
            }
            if(Room.State==RoomState.Lobby){Choice=Room.Duel?Activity.Deathmatch:Activity.Racing;if(!Room.Duel)Rift=Room.Rift;}
            PresentMatch(Room.Game,Room.State,f.Dt);
        }
        void PresentMatch(Sortie game,RoomState state,float dt)
        {
            if(game==null)return;
            if(Game!=game)
            {
                Game=game;
                boostFov=0;
                Mode=ScreenMode.Flight;
            }
            boostFov+=((Game.P.Boosting?3:0)-boostFov)*(1-MathF.Exp(-7*dt));
            if(state==RoomState.Result)Mode=ScreenMode.Report;
        }
    }
}

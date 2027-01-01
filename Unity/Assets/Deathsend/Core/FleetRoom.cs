using System;
using System.IO;
using System.Net.Sockets;
using System.Numerics;

namespace Deathsend
{
    // One private TCP stream per guest. No discovery or public listener.
    internal sealed partial class FleetRoom : IDisposable
    {
        public const int Port=PairLink.Port+1;
        const int Version=0x44531b02;
        const byte Join=1,Roster=2,Ready=3,Swap=4,Load=5,Loaded=6,Start=7,Input=8,Snapshot=9,Ping=10;
        sealed class Peer
        {
            public readonly PairLink Link;
            public readonly Action<byte,BinaryReader> Read;
            public float Silence,Waiting;
            public int Received,Applied;
            public readonly Command[] Queue=new Command[PairMatch.Capacity];
            public Peer(PairLink link,Action<byte,BinaryReader> read){Link=link;Read=read;}
        }
        readonly Peer[] peers=new Peer[8];
        readonly PairLink endpoint;
        readonly int hull;
        float heartbeat;
        int loaded,roundNumber;
        bool announced,dirty;
        public readonly bool Host;
        public string Address=>endpoint.Address;
        public int BoundPort=>endpoint.BoundPort;
        public RoomState State {get;private set;}
        public ArenaMode Mode {get;private set;}
        public int Seat {get;private set;}
        public int Mask {get;private set;}
        public int Blue {get;private set;}
        public int ReadyMask {get;private set;}
        public int SwapMask {get;private set;}
        public bool WantsSwap(int i)=>(SwapMask&(1<<i))!=0;
        public readonly int[] Hulls=new int[8];
        public bool Closed {get;private set;}
        public string Failure {get;private set;}="";
        public float Delay {get;private set;}
        public Action<Cue> Sound;
        public bool Listed(int i)=>(Mask&(1<<i))!=0;
        public bool Prepared(int i)=>(ReadyMask&(1<<i))!=0;
        public int Total=>Count(Mask);
        public bool Balanced=>Mode==ArenaMode.Solo || Count(Blue&Mask)*2==Total;
        public bool CanStart=>Host && InLobby && Total>=2 && Balanced && (ReadyMask&Mask)==(Mask&~1);
        public bool InLobby=>State==RoomState.Lobby || State==RoomState.Result;
        public bool VisibleTable;
        public static int Count(int bits)
        {
            int n=0;
            for(;bits!=0;bits&=bits-1)n++;
            return n;
        }
        public FleetRoom(bool host,string ip,int model,ArenaMode mode,int port=Port)
        {
            Host=host;Mode=mode;hull=model;
            endpoint=new PairLink(host,ip,port,true);
            if(host){Seat=0;Mask=1;Hulls[0]=model;State=RoomState.Lobby;}
            else peers[0]=new Peer(endpoint,(op,r)=>FromHost(op,r));
        }
        void Admit()
        {
            var link=endpoint.AcceptPilot();
            if(link==null)return;
            if(State==RoomState.Lobby)
                for(int i=1;i<8;i++)if(peers[i]==null)
                {
                    int id=i;
                    peers[i]=new Peer(link,(op,r)=>FromGuest(id,op,r));
                    return;
                }
            link.Dispose();
        }
        void Drop(int id)
        {
            peers[id].Link.Dispose();peers[id]=null;
            if(!Listed(id))return;
            int keep=~(1<<id);
            SwapMask=0;
            Mask&=keep;ReadyMask&=keep;Blue&=keep;loaded&=keep;
            if(InLobby)dirty=true;
            else authority.Leave(id);
        }
        void RequestSide(int i)
        {
            if(Mode==ArenaMode.Solo || !InLobby || Prepared(i))return;
            int bit=1<<i,next=Blue^bit;
            if(Count(next&Mask)>4 || Count(~next&Mask)>4)
            {
                // At capacity both pilots must consent, and neither can already be ready.
                if(Total!=8)return;
                SwapMask^=bit;dirty=true;
                if(!WantsSwap(i))return;
                for(int j=0;j<8;j++)if(WantsSwap(j) && ((Blue>>i)&1)!=((Blue>>j)&1))
                {
                    Blue=next^(1<<j);
                    SwapMask&=~(bit|(1<<j));
                    break;
                }
                return;
            }
            Blue=next;dirty=true;
        }
        public void SwitchTeam()
        {
            if(Closed || !InLobby || Prepared(Seat) || Mode==ArenaMode.Solo)return;
            if(Host)RequestSide(0);
            else {endpoint.Begin(Swap);endpoint.End();}
        }
        public void Confirm()
        {
            if(Closed || !InLobby)return;
            if(!Host)
            {
                var w=endpoint.Begin(Ready);w.Write(!Prepared(Seat));endpoint.End();return;
            }
            if(!CanStart)return;
            if(State==RoomState.Result && (Mode==ArenaMode.Reactor || Mode==ArenaMode.Convoy))Blue^=Mask;
            roundNumber++;
            for(int i=1;i<8;i++)if(peers[i]!=null && !Listed(i))Drop(i);
            ReadyMask=0;SwapMask=0;dirty=false;
            SendRoster(Load);
            Prepare();
        }
        void SendRoster(byte op)
        {
            for(int i=1;i<8;i++)if(Listed(i))
            {
                PairLink link=peers[i].Link;
                var w=link.Begin(op);
                w.Write(Version);w.Write((byte)Mode);w.Write((byte)i);w.Write((byte)Mask);
                w.Write((byte)Blue);w.Write((byte)ReadyMask);w.Write((byte)SwapMask);w.Write(roundNumber);
                for(int j=0;j<8;j++)if(Listed(j))w.Write((byte)Hulls[j]);
                link.End();
            }
        }
        void Prepare()
        {
            ResetFlight();
            loaded=0;State=RoomState.Loading;VisibleTable=false;
            foreach(var peer in peers)if(peer!=null){peer.Received=peer.Applied=0;peer.Waiting=0;}
        }
        void Countdown(){State=RoomState.Countdown;Delay=3;}
        void FromGuest(int i,byte op,BinaryReader r)
        {
            int bit=1<<i;
            var peer=peers[i];
            if(!Listed(i))
            {
                if(op!=Join || r.ReadInt32()!=Version)throw new InvalidDataException();
                int model=r.ReadByte();
                if(model>=Hull.All.Length)throw new InvalidDataException();
                Hulls[i]=model;
                if(Count(Blue)<Count(Mask&~Blue))Blue|=bit;
                Mask|=bit;dirty=true;
                return;
            }
            if(op==Ping)return;
            if(op==Ready)
            {
                bool yes=r.ReadBoolean();
                if(InLobby){SwapMask&=~bit;ReadyMask=yes?ReadyMask|bit:ReadyMask&~bit;dirty=true;}
                return;
            }
            if(op==Swap){RequestSide(i);return;}
            if(op==Loaded && State==RoomState.Loading){loaded|=bit;return;}
            if(op==Input && (State==RoomState.Countdown || State==RoomState.Playing || State==RoomState.Result))
            {
                int number=r.ReadInt32(),first=r.ReadInt32(),count=r.ReadByte();
                if(number!=roundNumber || first!=peer.Received+1 || count<1 || count>30 ||
                    first+count-peer.Applied>PairMatch.Capacity)throw new InvalidDataException();
                for(int j=0;j<count;j++)peer.Queue[++peer.Received%PairMatch.Capacity]=FlightPose.ReadInput(r);
                return;
            }
            throw new InvalidDataException();
        }
        void FromHost(byte op,BinaryReader r)
        {
            if(op==Ping)return;
            if((op==Roster || op==Load) && (InLobby || State==RoomState.Waiting))
            {
                if(r.ReadInt32()!=Version)throw new InvalidDataException();
                Mode=(ArenaMode)r.ReadByte();Seat=r.ReadByte();Mask=r.ReadByte();
                Blue=r.ReadByte();ReadyMask=r.ReadByte();SwapMask=r.ReadByte();roundNumber=r.ReadInt32();
                if(Mode>ArenaMode.Convoy || Seat<1 || Seat>=8 || !Listed(Seat) || !Listed(0) ||
                    (Blue&~Mask)!=0 || (ReadyMask&~Mask)!=0 || (SwapMask&(~Mask|ReadyMask))!=0 || Count(Blue)>4 || Count(Mask&~Blue)>4)
                    throw new InvalidDataException();
                for(int j=0;j<8;j++)if(Listed(j))
                {
                    Hulls[j]=r.ReadByte();
                    if(Hulls[j]>=Hull.All.Length)throw new InvalidDataException();
                }
                if(Hulls[Seat]!=hull)throw new InvalidDataException();
                if(op==Load)
                {
                    if(!Balanced || Total<2)throw new InvalidDataException();
                    Prepare();
                }
                else if(State==RoomState.Waiting)State=RoomState.Lobby;
                return;
            }
            if(op==Start && State==RoomState.Loading){Countdown();return;}
            if(op==Snapshot && (State==RoomState.Playing || State==RoomState.Countdown))
            {
                State=RoomState.Playing;Delay=0;ReadSnapshot(r);return;
            }
            throw new InvalidDataException();
        }
        static bool LinkError(Exception e)=>e is SocketException || e is IOException ||
            e is InvalidDataException || e is ObjectDisposedException;
        void Poll(bool send,float dt)
        {
            for(int i=Host?1:0;i<(Host?8:1);i++)
            {
                var p=peers[i];if(p==null)continue;
                try
                {
                    if(send)
                    {
                        if(heartbeat>=1 && (!Host || Listed(i))){p.Link.Begin(Ping);p.Link.End();}
                        p.Link.Send();
                    }
                    else
                    {
                        p.Silence+=dt;
                        if(p.Link.Receive(p.Read)>0)p.Silence=0;
                        if(Host && !Listed(i))p.Waiting+=dt;
                        if(p.Silence>(State==RoomState.Loading?45:10) || Host && !Listed(i) && p.Waiting>8)
                            throw new IOException();
                    }
                }
                catch(Exception e) when(Host && LinkError(e)){Drop(i);}
            }
        }
        public void Update(float dt,Vector2 look,Command cmd)
        {
            if(Closed)return;
            try
            {
                dt=Math.Clamp(dt,0,.25f);heartbeat+=dt;
                var before=State;
                if(Host)Admit();
                else if(!announced)
                {
                    if(!endpoint.Open())
                    {
                        if(heartbeat>8)throw new IOException();
                        return;
                    }
                    var w=endpoint.Begin(Join);w.Write(Version);w.Write((byte)hull);endpoint.End();
                    announced=true;
                }
                Poll(false,dt);
                if(Host && dirty){dirty=false;SendRoster(Roster);}
                if(State==RoomState.Loading && before==State)
                {
                    if(!Host && loaded==0){endpoint.Begin(Loaded);endpoint.End();loaded=1;}
                    if(Host && loaded==(Mask&~1))
                    {
                        for(int i=1;i<8;i++)if(Listed(i)){peers[i].Link.Begin(Start);peers[i].Link.End();}
                        Countdown();
                    }
                }
                if(State==RoomState.Countdown && before==State)
                {
                    int old=(int)MathF.Ceiling(Delay);
                    Delay=MathF.Max(0,Delay-dt);
                    if(old!=(int)MathF.Ceiling(Delay))Sound?.Invoke(Delay==0?Cue.Shield:Cue.Hit);
                    if(Delay==0){State=RoomState.Playing;look=default;}
                }
                if(State==RoomState.Playing)Drive(dt,look,cmd);
                Poll(true,dt);
                if(heartbeat>=1)heartbeat=0;
            }
            catch(Exception e) when(LinkError(e))
            {
                Failure=e is InvalidDataException?"Данные матча не совпали. Проверьте версию.":
                    State==RoomState.Waiting?"Проверьте адрес, места и режим сети.":"Связь с ведущим потеряна";
                Dispose();
            }
        }
        public void Dispose()
        {
            if(Closed)return;
            Closed=true;
            foreach(var peer in peers)peer?.Link.Dispose();
            if(Host)endpoint.Dispose();
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Deathsend
{
    // Direct IPv4 link on the interface explicitly selected by the player.
    // A single reliable ordered stream. No discovery, broadcast, port mapping or public service.
    internal sealed class PairLink : IDisposable
    {
        public const int Port=39716;
        public static bool Private(string text,out IPAddress address)
        {
            address=null;
            if(string.IsNullOrEmpty(text) || text.Length>15 || !IPAddress.TryParse(text,out var ip) ||
                ip.AddressFamily!=AddressFamily.InterNetwork || ip.ToString()!=text)return false;
            var b=ip.GetAddressBytes();
            if(!ip.Equals(IPAddress.Loopback) && b[0]!=10 && !(b[0]==192 && b[1]==168) &&
                !(b[0]==172 && b[1]>=16 && b[1]<=31))return false;
            address=ip;return true;
        }
        public static List<string> Local()
        {
            var list=new List<string>();
            try
            {
                foreach(var net in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if(net.OperationalStatus!=OperationalStatus.Up || net.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                    foreach(var item in net.GetIPProperties().UnicastAddresses)
                    {
                        string text=item.Address.ToString();
                        if(Private(text,out _) && !list.Contains(text))list.Add(text);
                    }
                }
            }
            catch(Exception e) when(e is NetworkInformationException || e is NotSupportedException || e is SocketException) { }
            list.Add("127.0.0.1");
            return list;
        }

        readonly int frameLimit;
        readonly byte[] incoming=new byte[32768], outgoing=new byte[32768];
        readonly MemoryStream payload=new MemoryStream(1024);
        readonly BinaryWriter writer;
        readonly BinaryReader reader;
        Socket gate, peer;
        IAsyncResult dialing;
        int used,queued;
        public bool Connected {get;private set;}
        public string Address {get;private set;}
        public int BoundPort {get;private set;}
        public PairLink(bool host,string ip,int port,bool squad=false)
        {
            frameLimit=squad?4096:1024;
            if(!Private(ip,out var local))throw new ArgumentException("Private IPv4 only");
            Address=ip;
            writer=new BinaryWriter(payload);
            reader=new BinaryReader(new MemoryStream(incoming,false));
            var socket=new Socket(AddressFamily.InterNetwork,SocketType.Stream,ProtocolType.Tcp);
            try
            {
                if(host)
                {
                    gate=socket; gate.ExclusiveAddressUse=true;
                    gate.Bind(new IPEndPoint(local,port));
                    BoundPort=((IPEndPoint)gate.LocalEndPoint).Port;
                    gate.Listen(squad?8:1);
                }
                else
                {
                    peer=socket;
                    dialing=peer.BeginConnect(new IPEndPoint(local,port),null,null);
                }
            }
            catch { Dispose();throw; }
        }
        PairLink(Socket socket,string ip)
        {
            frameLimit=4096;
            writer=new BinaryWriter(payload);
            reader=new BinaryReader(new MemoryStream(incoming,false));
            Address=ip;peer=socket;
            peer.NoDelay=true;peer.Blocking=false;Connected=true;
        }
        // Leave the listening socket on the selected interface for the next pilot.
        public PairLink AcceptPilot()
        {
            if(!gate.Poll(0,SelectMode.SelectRead))return null;
            Socket socket=gate.Accept();
            try
            {
                string ip=((IPEndPoint)socket.RemoteEndPoint).Address.ToString();
                if(Private(ip,out _))return new PairLink(socket,ip);
                socket.Dispose();return null;
            }
            catch {socket.Dispose();throw;}
        }
        public bool Open()
        {
            if(Connected)return true;
            if(gate!=null)
            {
                if(!gate.Poll(0,SelectMode.SelectRead))return false;
                peer=gate.Accept();
                var text=((IPEndPoint)peer.RemoteEndPoint).Address.ToString();
                if(!Private(text,out _)){peer.Dispose();peer=null;return false;}
                Address=text; gate.Dispose();gate=null;
            }
            else
            {
                if(!dialing.IsCompleted)return false;
                peer.EndConnect(dialing);dialing=null;
            }
            peer.NoDelay=true;peer.Blocking=false;
            return Connected=true;
        }

        public BinaryWriter Begin(byte op)
        {
            payload.SetLength(0);payload.Position=0;writer.Write(op);return writer;
        }
        public void End()
        {
            int count=(int)payload.Length;
            if(count>frameLimit || queued+count+2>outgoing.Length)throw new InvalidDataException("Backlog");
            outgoing[queued++]=(byte)count;outgoing[queued++]=(byte)(count>>8);
            Buffer.BlockCopy(payload.GetBuffer(),0,outgoing,queued,count);queued+=count;
        }
        public void Send()
        {
            if(queued==0 || !peer.Poll(0,SelectMode.SelectWrite))return;
            int size=peer.Send(outgoing,0,queued,SocketFlags.None,out var error);
            if(error==SocketError.WouldBlock)return;
            if(error!=SocketError.Success || size<=0)throw new IOException();
            queued-=size;
            if(queued>0)Buffer.BlockCopy(outgoing,size,outgoing,0,queued);
        }
        public int Receive(Action<byte,BinaryReader> handler)
        {
            if(peer.Poll(0,SelectMode.SelectRead))
            {
                int n=peer.Receive(incoming,used,incoming.Length-used,SocketFlags.None,out var error);
                if(error!=SocketError.WouldBlock)
                {
                    if(error!=SocketError.Success || n<=0)throw new IOException();
                    used+=n;
                }
            }
            int handled=0,offset=0;
            while(used-offset>=2 && handled<96)
            {
                int size=incoming[offset]+(incoming[offset+1]<<8);
                if(size<1 || size>frameLimit)throw new InvalidDataException("Invalid frame size");
                if(offset+size+2>used)break;
                offset+=2;
                reader.BaseStream.Position=offset;
                handler(reader.ReadByte(),reader);
                if(reader.BaseStream.Position!=offset+size)throw new InvalidDataException("Unexpected frame");
                offset+=size;handled++;
            }
            used-=offset;
            if(used>0 && offset>0)Buffer.BlockCopy(incoming,offset,incoming,0,used);
            return handled;
        }
        public void Dispose()
        {
            gate?.Dispose();peer?.Dispose();gate=peer=null;
            reader.Dispose();writer.Dispose();Connected=false;
        }
    }
}

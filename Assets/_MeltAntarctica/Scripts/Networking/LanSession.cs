using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace MeltAntarctica
{
    [Serializable] public class WireMessage { public const int CurrentProtocol=16; public int protocol=CurrentProtocol, id; public string type; public Command command; public NetSnapshot snapshot; }
    [Serializable] public class NetSnapshot
    {
        public VolumeSnapshot volume;public AutomationState automation;public float[] remaining;public string surface;public Worker[] players;public bool secondRegion,coastReward,baseReward;public long zonesCleared;public float elapsed;
        public static NetSnapshot From(ExpeditionState state)
        {
            var result=new NetSnapshot{remaining=new float[state.ice.Length],surface=state.volume==null?SurfaceCodec.Encode(state.surface):null,volume=state.volume==null?null:VolumeSnapshot.From(state),players=state.players,secondRegion=state.secondRegion,coastReward=state.coastReward,baseReward=state.baseReward,zonesCleared=state.zonesCleared,elapsed=state.elapsed};
            result.automation=state.automation;for(int i=0;i<result.remaining.Length;i++)result.remaining[i]=state.ice[i].remaining;
            return result;
        }
        public ExpeditionState Apply(ExpeditionState current)
        {
            if(remaining==null||remaining.Length!=IceLandscape.Count)throw new System.IO.InvalidDataException("Invalid landscape snapshot");
            foreach(float v in remaining)if(!Expedition.Finite(v)||v<0||v>1)throw new System.IO.InvalidDataException("Invalid melt value");
            SaveStore.ValidatePlayers(players);if(!Expedition.Finite(elapsed)||elapsed<0)throw new System.IO.InvalidDataException("Invalid session time");
            automation?.Validate();float[] decoded=volume==null?SurfaceCodec.Decode(surface,current?.surface):null;
            current=current??Expedition.Create(volume==null?4:5,false);
            if(volume!=null)volume.Apply(current);
            current.automation=automation;current.players=players;current.secondRegion=secondRegion;current.coastReward=coastReward;current.baseReward=baseReward;current.zonesCleared=zonesCleared;current.elapsed=elapsed;
            if(decoded!=null)current.surface=decoded;
            for(int i=0;i<remaining.Length;i++)current.ice[i].remaining=remaining[i];
            return current;
        }
    }
    public sealed class LanSession : IDisposable
    {
        public const int Port=28787;
        sealed class Peer : IDisposable
        {
            public TcpClient socket; public int id; public float lastInput=-1, lastSeen, window; public int requests;
            readonly List<byte> bytes=new List<byte>();
            public Peer(TcpClient s,int i) { socket=s; id=i; socket.NoDelay=true; socket.SendTimeout=100; }
            public void Send(WireMessage msg)
            {
                byte[] data=Encoding.UTF8.GetBytes(JsonUtility.ToJson(msg)); byte[] header=BitConverter.GetBytes(data.Length);
                var stream=socket.GetStream(); stream.Write(header,0,4); stream.Write(data,0,data.Length);
            }
            public void Receive(Action<WireMessage> handle)
            {
                var stream=socket.GetStream(); int available=socket.Available;
                if(available>16777216) throw new System.IO.IOException("Receive limit");
                if(available>0) { var b=new byte[available]; int n=stream.Read(b,0,b.Length); for(int i=0;i<n;i++) bytes.Add(b[i]); }
                int count=0;
                while(bytes.Count>=4&&count++<32) {
                    int length=BitConverter.ToInt32(bytes.GetRange(0,4).ToArray(),0);
                    if(length<2||length>8388608) throw new System.IO.IOException("Invalid frame");
                    if(bytes.Count<length+4) break;
                    string json=Encoding.UTF8.GetString(bytes.GetRange(4,length).ToArray()); bytes.RemoveRange(0,length+4);
                    var msg=JsonUtility.FromJson<WireMessage>(json); if(msg==null||msg.protocol!=WireMessage.CurrentProtocol) throw new System.IO.IOException("Protocol mismatch"); handle(msg);
                }
                if(socket.Client.Poll(0,SelectMode.SelectRead)&&socket.Available==0) throw new System.IO.IOException("Disconnected");
            }
            public void Dispose() { socket.Close(); }
        }
        readonly List<Peer> peers=new List<Peer>(); TcpListener listener; Peer server;
        public Expedition authority; public ExpeditionState snapshot; public int localId; public string status=""; public bool IsHost=>authority!=null;
        public bool IsConnected=>IsHost||server!=null;
        public int BoundPort=>listener==null?0:((IPEndPoint)listener.LocalEndpoint).Port;
        float nextSnapshot;
        public void Host(Expedition game,bool online,int port=Port)
        {
            authority=game; localId=0; snapshot=game.state;
            if(online) { listener=new TcpListener(IPAddress.Any,port); listener.Start(4); status="LAN : "+BoundPort; }
        }
        public void Join(string address,int port=Port)
        {
            // Bounded connect timeout, numeric IP only; avoids hidden DNS requests.
            if(!IPAddress.TryParse(address,out var ip)) throw new ArgumentException("Use IPv4 / IPv6 address");
            var client=new TcpClient(ip.AddressFamily); var pending=client.ConnectAsync(ip,port);
            if(!pending.Wait(2000)) { client.Close(); throw new TimeoutException("Connection timeout"); }
            pending.GetAwaiter().GetResult(); server=new Peer(client,-1); localId=-1; status="Connecting";
        }
        public void Send(Command command)
        {
            if(IsHost){if(command?.kind=="input")authority.ApplyLocalInput(command);else authority.Apply(0,command,.1f);}
            else try { server?.Send(new WireMessage { type="command",command=command }); } catch(Exception e) { status=e.Message; server?.Dispose(); server=null; }
        }
        public void Pump(float now)
        {
            if(listener!=null&&listener.Pending()) {
                var socket=listener.AcceptTcpClient();
                int free=-1; for(int id=1;id<4;id++) if(authority.Player(id)==null) { free=id; break; }
                if(free<0) socket.Close();
                else { var peer=new Peer(socket,free) {lastSeen=now}; peers.Add(peer); authority.AddPlayer(free); peer.Send(new WireMessage {type="welcome",id=free}); }
            }
            NetSnapshot cachedFrame=null;
            for(int i=peers.Count-1;i>=0;i--) {
                var p=peers[i];
                try {
                    p.Receive(msg=> {
                        if(now-p.window>=1) {p.window=now;p.requests=0;} if(++p.requests>45) throw new System.IO.IOException("Rate limit");
                        p.lastSeen=now;
                        if(msg.type!="command"||msg.command==null) throw new System.IO.IOException("Invalid command");
                        if(msg.command.kind=="input") { float dt=Mathf.Clamp(now-p.lastInput,0,.2f); p.lastInput=now; authority.Apply(p.id,msg.command,dt); }
                        else authority.Apply(p.id,msg.command);
                    });
                    if(now-p.lastSeen>(p.lastInput<0?30:10)) throw new System.IO.IOException("Timeout");
                    if(now>=nextSnapshot){cachedFrame=cachedFrame??NetSnapshot.From(authority.state);p.Send(new WireMessage {type="state",snapshot=cachedFrame,id=p.id});}
                } catch(Exception e) { status="Player "+p.id+": "+e.Message; p.Dispose(); peers.RemoveAt(i); authority.state.players=Array.FindAll(authority.state.players,w=>w.id!=p.id); }
            }
            if(IsHost) { snapshot=authority.state; if(now>=nextSnapshot) nextSnapshot=now+.2f; }
            else if(server!=null) try {
                server.Receive(msg=> {
                    if(msg.type=="welcome") {localId=msg.id;status="Connected";}
                    if(msg.type=="state") {if(msg.snapshot==null)throw new System.IO.InvalidDataException("Missing snapshot");snapshot=msg.snapshot.Apply(snapshot);localId=msg.id;}
                });
            } catch(Exception e) { status="Disconnected: "+e.Message; server.Dispose(); server=null; }
        }
        public void Dispose() { foreach(var p in peers) p.Dispose(); peers.Clear(); server?.Dispose(); listener?.Stop(); authority=null; }
    }
    public interface IPlatformServices { string PlayerId { get; } void UnlockAchievement(string id); }
    public interface IVoiceService { bool PushToTalk { get; set; } void SetMuted(int playerId,bool muted); void SetVolume(int playerId,float volume); }
}

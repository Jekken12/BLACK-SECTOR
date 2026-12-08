using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;

namespace StrikeZone
{
    public sealed class LanSession : IMatchTransport
    {
        public const int DefaultPort = 7777;
        public const int DiscoveryPort = 7778;
        readonly int protocolVersion;

        public LanSession(bool detailedMap = false, bool distribution = false) => protocolVersion = MatchProtocol.Version(detailedMap, distribution);
        const string Magic = "SZLA";
        const int MaxPacket = 12000;
        const int MaxStateBytes = 24000;
        const int Budget = 32;

        [Serializable]
        sealed class Packet
        {
            public string magic = Magic;
            public int version;
            public string kind, token, name, error;
            public int sequence, echo, port, occupancy, capacity;
        }

        [Serializable]
        sealed class InputPacket
        {
            public string magic = Magic;
            public int version;
            public string kind = "input", token, match;
            public int sequence, echo;
            public CombatInput input;
        }

        [Serializable]
        sealed class StatePacket
        {
            public string magic = Magic;
            public int version;
            public string kind = "state", token;
            public int sequence, echo, slot;
            public DuelFrame frame;
        }

        sealed class Peer
        {
            public IPEndPoint address;
            public string token, name, match;
            public int sequence;
            public float heard, inputAt, ping;
            public CombatInput input;
        }

        readonly Peer[] peers = new Peer[DuelFrame.MaxPlayers];
        int capacity;

        UdpClient game, discovery;
        IPEndPoint remote;
        string token, nickname;
        int sequence, received, measuredEcho;
        float now, heard, sendAt, rejectAt, discoveryAt;
        bool pendingClientClock;
        readonly float[] sendTimes = new float[64];
        readonly List<MatchRoom> rooms = new();

        public bool Host { get; private set; }
        public bool Active => game != null;
        public bool Connected { get; private set; }
        public bool HasGuest => Host && peers.Skip(1).Any(peer => peer != null);
        public int LocalSlot { get; private set; }
        public string Endpoint => Host ? LocalAddresses() : remote?.Address.ToString();
        public int Port { get; private set; }
        public string Error { get; private set; }
        public string Guest => NameFor(1);
        public float PingMs { get; private set; }
        public CombatInput RemoteInput => peers[1]?.input ?? default;
        public string NameFor(int slot) => peers[slot]?.name;
        public float LatencyFor(int slot) => peers[slot]?.ping ?? 0;
        public CombatInput InputFor(int slot, string match)
        {
            var peer = peers[slot];
            return peer != null && now - peer.inputAt < .32f && (peer.match ?? "") == (match ?? "") ? peer.input : default;
        }
        public DuelFrame Received { get; private set; }
        public IReadOnlyList<MatchRoom> Rooms => rooms;

        public static bool ParseAddress(string text, out IPAddress address)
        {
            text = text?.Trim();
            if (string.Equals(text, "localhost", StringComparison.OrdinalIgnoreCase)) text = "127.0.0.1";
            address = null;
            if (string.IsNullOrEmpty(text)) return false;
            var parts = text.Split('.');
            if (parts.Length != 4) return false;
            var octets = new byte[4];
            for (int index = 0; index < parts.Length; index++)
                if (parts[index].Length == 0 || parts[index].Length > 3 ||
                    !byte.TryParse(parts[index], System.Globalization.NumberStyles.None, null, out octets[index])) return false;
            if (octets[0] == 0 || octets[0] >= 224) return false;
            address = new IPAddress(octets);
            return true;
        }

        public static bool ValidPort(int port) => port >= 1024 && port <= 65535 && port != DiscoveryPort;

        public static string LocalAddresses()
        {
            var addresses = new List<string>();
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up) continue;
                foreach (var address in adapter.GetIPProperties().UnicastAddresses)
                    if (address.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address.Address))
                        addresses.Add(address.Address.ToString());
            }
            return addresses.Count > 0 ? string.Join("  ·  ", addresses) : "127.0.0.1";
        }

        public bool StartHost(int port) => StartHost(port, new MatchRules { capacity = 2 }, null);

        public bool StartHost(int port, MatchRules rules, string name)
        {
            Close();
            Error = null;
            if (!ValidPort(port)) { Error = "El puerto debe estar entre 1024 y 65535 y ser distinto de 7778."; return false; }
            if (rules == null || !rules.Valid) { Error = "Configuración de sala inválida."; return false; }
            try
            {
                game = Open(port);
                capacity = rules.ConnectionCapacity;
                Host = Connected = true;
                Port = port;
                try { discovery = Open(DiscoveryPort); }
                catch (SocketException) { Error = "La detección automática no está disponible. Usa la dirección IP."; }
                return true;
            }
            catch (SocketException)
            {
                Error = "No se pudo abrir el puerto UDP. Comprueba si otra aplicación lo usa.";
                return false;
            }
        }

        public bool StartClient(string address, int port, string name)
        {
            Close();
            Error = null;
            if (!ParseAddress(address, out var ip) || !ValidPort(port) || !ProfileStore.ValidDisplay(name))
            { Error = "Introduce una dirección IPv4 o localhost y un puerto válido."; return false; }
            try
            {
                game = Open(0);
                remote = new IPEndPoint(ip, port);
                Port = port;
                token = Guid.NewGuid().ToString("N");
                nickname = name;
                pendingClientClock = true;
                return true;
            }
            catch (SocketException) { Error = "No se pudo abrir la conexión local."; return false; }
        }

        public void Search()
        {
            if (Active) return;
            StopSearch();
            rooms.Clear();
            Error = null;
            try
            {
                discovery = Open(0);
                discovery.EnableBroadcast = true;
                discoveryAt = 0;
            }
            catch (SocketException) { Error = "No se pudo abrir la búsqueda. Usa la conexión manual."; }
        }

        public void StopSearch()
        {
            if (Host) return;
            discovery?.Dispose();
            discovery = null;
        }

        public void Update(float time, DuelFrame authoritative, CombatInput input)
        {
            now = time;
            if (game != null)
            {
                if (pendingClientClock)
                {
                    pendingClientClock = false;
                    heard = now;
                }
                Read(game, (header, data, from) => ReceiveGame(header, data, from, authoritative),!Host);
                if (!Active) return;
                if (Host)
                {
                    for (int slot = 1; slot < capacity; slot++)
                        if (peers[slot] != null && now - peers[slot].heard > 5) peers[slot] = null;
                    if (authoritative != null && now >= sendAt)
                    {
                        sendAt = now + (authoritative.InCombat ? .04f : .08f);
                        sequence++;
                        sendTimes[sequence & 63] = now;
                        for (int slot = 1; slot < capacity; slot++)
                        {
                            var peer = peers[slot];
                            if (peer != null)
                                Send(game, peer.address, new StatePacket { version = protocolVersion, token = peer.token,
                                    sequence = sequence, echo = peer.sequence, slot = slot, frame = authoritative });
                        }
                    }
                }
                if (!Host && remote != null && now - heard > (Connected ? 5f : 4f))
                    Fail(Connected ? "Se perdió la conexión con el anfitrión." : "El anfitrión no respondió. Revisa la IP y el puerto.");
                if (!Host && remote != null && now >= sendAt)
                {
                    sendAt = now + (Connected ? .032f : .35f);
                    if (!Connected)
                        Send(game, remote, new Packet { version = protocolVersion, kind = "join", token = token, name = nickname });
                    else
                    {
                        sequence++;
                        sendTimes[sequence & 63] = now;
                        Send(game, remote, new InputPacket { version = protocolVersion, token = token, match = Received?.match, sequence = sequence, echo = received, input = input });
                    }
                }
            }

            if (discovery == null) return;
            Read(discovery, (header, _, from) => ReceiveDiscovery(header, from, authoritative));
            if (!Host && now >= discoveryAt)
            {
                discoveryAt = now + 1.25f;
                var query = new Packet { version = protocolVersion, kind = "discover", sequence = ++sequence };
                sendTimes[sequence & 63] = now;
                Send(discovery, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort), query);
                Send(discovery, new IPEndPoint(IPAddress.Loopback, DiscoveryPort), query);
            }
            rooms.RemoveAll(room => now - room.Seen > 4f);
        }

        void ReceiveGame(Packet header, string data, IPEndPoint from, DuelFrame authoritative)
        {
            if (Host)
            {
                int slot = Array.FindIndex(peers, 1, capacity - 1, peer => peer != null && peer.address.Equals(from));
                if (header.kind == "join")
                {
                    if (header.version != protocolVersion) { Reject(from, header.token,"Versión del juego incompatible."); return; }
                    if (!ProfileStore.ValidDisplay(header.name) || !Guid.TryParseExact(header.token,"N",out _)) return;
                    if (slot > 0)
                    {
                        if (peers[slot].token == header.token) peers[slot].heard = now;
                        return;
                    }
                    int available = Array.FindIndex(peers,1,capacity - 1,peer => peer == null);
                    if (available < 0 || authoritative?.phase != MatchPhase.Lobby)
                        Reject(from,header.token,"La sala está llena o la partida ya comenzó.");
                    else if (string.Equals(authoritative.host,header.name,StringComparison.OrdinalIgnoreCase) ||
                        peers.Any(peer => string.Equals(peer?.name,header.name,StringComparison.OrdinalIgnoreCase)))
                        Reject(from,header.token,"El alias ya está en uso en esta sala.");
                    else peers[available] = new Peer { address = from, token = header.token, name = header.name, heard = now };
                    return;
                }

                if (slot < 1 || header.version != protocolVersion || peers[slot].token != header.token) return;
                var source = peers[slot];
                if (header.kind == "bye") { peers[slot] = null; return; }
                if (header.kind != "input" || header.sequence <= source.sequence) return;
                var message = JsonUtility.FromJson<InputPacket>(data);
                if (message == null || !message.input.Valid) return;
                source.heard = now;
                source.sequence = message.sequence;
                if ((message.match ?? "") != (authoritative?.match ?? "")) return;
                source.match = message.match;
                source.input = message.input;
                source.inputAt = now;
                if (message.echo > 0 && message.echo <= sequence && sequence - message.echo < 64)
                    source.ping = Mathf.Max(0,(now - sendTimes[message.echo & 63]) * 1000);
                return;
            }
            if (remote == null || !remote.Equals(from) || token != header.token) return;
            if (!Host && header.kind == "reject") { Fail(header.error is "Versión del juego incompatible." or "El alias ya está en uso en esta sala." ? header.error : "La sala está llena o el duelo ya comenzó."); return; }
            if (header.version != protocolVersion) return;
            if (header.kind == "bye") { Fail("El anfitrión cerró la sala."); return; }
            if (header.sequence <= received) return;
            if (header.kind == "state")
            {
                var packet = JsonUtility.FromJson<StatePacket>(data);
                if (packet?.frame == null || !packet.frame.Valid || packet.slot < 1 || packet.slot >= packet.frame.rules.ConnectionCapacity) return;
                LocalSlot = packet.slot;
                heard = now;
                received = packet.sequence;
                Received = packet.frame;
                Connected = true;
                if (packet.echo > measuredEcho && packet.echo <= sequence && sequence - packet.echo < 64)
                {
                    measuredEcho = packet.echo;
                    PingMs = Mathf.Max(0, (now - sendTimes[packet.echo & 63]) * 1000f);
                }
            }
        }

        void Reject(IPEndPoint from, string proposedToken, string reason)
        {
            if (now < rejectAt || !Guid.TryParseExact(proposedToken, "N", out _)) return;
            rejectAt = now + 0.08f;
            Send(game, from, new Packet { version = protocolVersion, kind = "reject", token = proposedToken, error = reason });
        }

        void ReceiveDiscovery(Packet header, IPEndPoint from, DuelFrame frame)
        {
            if (header.version != protocolVersion) return;
            if (Host && header.kind == "discover" && now >= discoveryAt && frame != null)
            {
                discoveryAt = now + 0.04f;
                Send(discovery, from, new Packet
                {
                    version = protocolVersion, kind = "offer", name = frame.rules.room, token = frame.host, port = Port, echo = header.sequence,
                    error = frame.phase == MatchPhase.Lobby ? "Sala de espera" : "En partida", occupancy = (frame.rules.exhibition ? 0 : 1) + peers.Count(peer => peer != null), capacity = frame.rules.capacity
                });
                return;
            }
            if (Host || header.kind != "offer" || !ValidPort(header.port) || !ProfileStore.ValidDisplay(header.name) ||
                !ProfileStore.ValidDisplay(header.token) || header.occupancy < 0 || header.capacity < 2 || header.capacity > 8 || header.occupancy > header.capacity ||
                header.echo <= 0 || header.echo > sequence || sequence - header.echo >= 64 ||
                (header.error != "Sala de espera" && header.error != "En partida")) return;
            var room = rooms.Find(entry => entry.Address == from.Address.ToString() && entry.Port == header.port);
            if (room == null)
            {
                if (rooms.Count >= 24) return;
                room = new MatchRoom { Address = from.Address.ToString(), Port = header.port };
                rooms.Add(room);
            }
            room.Seen = now;
            room.Name = header.name;
            room.Host = header.token;
            room.Occupancy = header.occupancy;
            room.Capacity = header.capacity;
            room.Status = header.error;
            room.Latency = (now - sendTimes[header.echo & 63]) * 1000f;
        }

        static UdpClient Open(int port)
        {
            var client = new UdpClient(AddressFamily.InterNetwork);
            try
            {
                client.Client.ExclusiveAddressUse = true;
                client.Client.Bind(new IPEndPoint(IPAddress.Any, port));
                client.Client.Blocking = false;
                return client;
            }
            catch { client.Dispose(); throw; }
        }

        static void Read(UdpClient socket, Action<Packet, string, IPEndPoint> handler, bool allowCompressed = false)
        {
            var from = new IPEndPoint(IPAddress.Any, 0);
            var rawSocket = socket.Client;
            if (rawSocket == null) return;
            for (int index = 0; index < Budget; index++)
            {
                try
                {
                    if (!rawSocket.Poll(0, SelectMode.SelectRead)) return;
                    var bytes = socket.Receive(ref from);
                    if (bytes.Length == 0 || bytes.Length > MaxPacket || bytes[0] == 0 && !allowCompressed) continue;
                    string data = Decode(bytes);
                    var header = JsonUtility.FromJson<Packet>(data);
                    if (header?.magic == Magic && header.version > 0) handler(header, data, from);
                }
                catch (SocketException) { return; }
                catch (ObjectDisposedException) { return; }
                catch (ArgumentException) { }
                catch (InvalidDataException) { }
            }
        }

        static void Send(UdpClient socket, IPEndPoint endpoint, object packet)
        {
            try
            {
                var bytes = Encode(packet);
                if (bytes.Length <= MaxPacket) socket.Send(bytes, bytes.Length, endpoint);
            }
            catch (SocketException) { }
        }

        static byte[] Encode(object packet)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(packet));
            if (packet is not StatePacket) return bytes;
            using var output = new MemoryStream();
            output.WriteByte(0);
            using (var stream = new DeflateStream(output,System.IO.Compression.CompressionLevel.Fastest,true)) stream.Write(bytes,0,bytes.Length);
            return output.ToArray();
        }

        static string Decode(byte[] bytes)
        {
            if (bytes[0] != 0) return Encoding.UTF8.GetString(bytes);
            using var input = new MemoryStream(bytes,1,bytes.Length - 1);
            using var stream = new DeflateStream(input,CompressionMode.Decompress);
            var buffer = new byte[MaxStateBytes + 1];
            int length = 0, count;
            while ((count = stream.Read(buffer,length,buffer.Length - length)) > 0) length += count;
            if (length > MaxStateBytes) throw new InvalidDataException("Instantánea fuera de límite.");
            return Encoding.UTF8.GetString(buffer,0,length);
        }

        void Fail(string message)
        {
            Close();
            Error = message;
        }

        public void Kick(int slot)
        {
            if (!Host || slot <= 0 || slot >= capacity || peers[slot] == null) return;
            var peer = peers[slot];
            peers[slot] = null;
            for (int repeat = 0; repeat < 3; repeat++)
                Send(game,peer.address,new Packet { version = protocolVersion, kind = "bye", token = peer.token });
        }

        public void Close()
        {
            if (game != null && remote != null)
                for (int repeat = 0; repeat < 3; repeat++) Send(game, remote, new Packet { version = protocolVersion, kind = "bye", token = token });
            if (game != null && Host)
                foreach (var peer in peers)
                    if (peer != null) Send(game, peer.address, new Packet { version = protocolVersion, kind = "bye", token = peer.token });
            game?.Dispose();
            discovery?.Dispose();
            game = discovery = null;
            Host = Connected = pendingClientClock = false;
            Received = null;
            sendAt = rejectAt = discoveryAt = 0;
            sequence = measuredEcho = 0;
            PingMs = 0;
            remote = null;
            token = null;
            received = LocalSlot = 0;
            Array.Clear(peers,0,peers.Length);
        }

        public void Dispose() => Close();
    }
}

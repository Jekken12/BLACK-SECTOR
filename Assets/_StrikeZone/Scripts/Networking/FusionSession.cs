using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using UnityEngine;

namespace StrikeZone
{
    public sealed class FusionSession : IMatchTransport, INetworkRunnerCallbacks
    {
        const int SnapshotKey = 0x4253;
        const string Lobby = "black-sector";
        const int Limit = 24000;
        readonly int version;
        readonly string region;
        readonly List<MatchRoom> rooms = new();
        readonly PlayerRef[] peers = new PlayerRef[DuelFrame.MaxPlayers];
        readonly string[] names = new string[DuelFrame.MaxPlayers];
        readonly FusionFighterInput[] inputs = new FusionFighterInput[DuelFrame.MaxPlayers];
        readonly float[] inputTimes = new float[DuelFrame.MaxPlayers];
        NetworkRunner runner;
        bool searching, open, busy;
        int capacity, sequence, receivedSequence;
        float now, nextSnapshot;
        CombatInput localInput;

        [Serializable]
        sealed class Snapshot
        {
            public int version, slot, sequence;
            public DuelFrame frame;
        }

        public FusionSession(bool detailed, string region, bool distribution = false)
        {
            version = MatchProtocol.Version(detailed, distribution);
            this.region = region;
        }

        public bool Host { get; private set; }
        public bool Active { get; private set; }
        public bool Connected => Active && runner != null && runner.IsRunning && (Host || Received != null);
        public int LocalSlot { get; private set; }
        public string Error { get; private set; }
        public string Endpoint { get; private set; }
        public float PingMs => Connected && !Host ? Mathf.Max(0,(float)runner.GetPlayerRtt(PlayerRef.None) * 1000) : 0;
        public DuelFrame Received { get; private set; }
        public IReadOnlyList<MatchRoom> Rooms => rooms;

        public string NameFor(int slot) => names[slot];
        public float LatencyFor(int slot) => slot > 0 && Connected && peers[slot] != PlayerRef.None ?
            Mathf.Clamp((float)runner.GetPlayerRtt(peers[slot]) * 1000,0,10000) : 0;

        public CombatInput InputFor(int slot, string match) =>
            now - inputTimes[slot] <= .35f && inputs[slot].round == Round(match) ? inputs[slot].Unpack() : default;

        static int Round(string match) => Guid.TryParseExact(match,"N",out var id) ? BitConverter.ToInt32(id.ToByteArray(),0) : 0;

        public bool StartHost(int port, MatchRules rules, string name)
        {
            if (!rules.Valid || !ProfileStore.ValidDisplay(name)) return false;
            capacity = rules.ConnectionCapacity;
            return Begin(true,Guid.NewGuid().ToString("N").Substring(0,10).ToUpperInvariant(),name,rules);
        }

        public bool StartClient(string code, int port, string name)
        {
            code = code?.Trim().ToUpperInvariant();
            if (code == null || code.Length != 10 || !ulong.TryParse(code,System.Globalization.NumberStyles.HexNumber,null,out _) ||
                !ProfileStore.ValidDisplay(name))
            {
                Error = "El código debe contener 10 caracteres hexadecimales.";
                return false;
            }
            return Begin(false,code,name,null);
        }

        bool Begin(bool host, string code, string name, MatchRules rules)
        {
            Close();
            if (!TrySettings(out var app)) return false;
            Host = host;
            Active = busy = true;
            open = host;
            Endpoint = code;
            names[0] = host ? name : null;
            var peer = CreateRunner();
            _ = Join(peer,app,host,name,rules);
            return true;
        }

        bool TrySettings(out FusionAppSettings settings)
        {
            settings = PhotonAppSettings.Global?.AppSettings?.GetCopy();
            if (settings == null || string.IsNullOrWhiteSpace(settings.AppIdFusion))
            {
                Error = "Falta App Id Fusion en PhotonAppSettings.";
                return false;
            }
            settings.FixedRegion = region;
            settings.AppVersion = "BlackSector-1.0-" + version;
            return true;
        }

        NetworkRunner CreateRunner()
        {
            var owner = new GameObject("BLACK SECTOR · Photon Fusion");
            UnityEngine.Object.DontDestroyOnLoad(owner);
            runner = owner.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            runner.AddCallbacks(this);
            return runner;
        }

        async Task Join(NetworkRunner peer, FusionAppSettings settings, bool host, string name, MatchRules rules)
        {
            try
            {
                var args = new StartGameArgs
                {
                    GameMode = host ? GameMode.Host : GameMode.Client,
                    SessionName = Endpoint,
                    CustomLobbyName = Lobby,
                    CustomPhotonAppSettings = settings,
                    SceneManager = peer.gameObject.AddComponent<NetworkSceneManagerDefault>(),
                    EnableClientSessionCreation = false,
                    ConnectionToken = Encoding.UTF8.GetBytes(version + "\n" + name)
                };
                if (host)
                {
                    args.PlayerCount = rules.ConnectionCapacity;
                    args.IsVisible = !rules.privateRoom;
                    args.IsOpen = true;
                    args.SessionProperties = new Dictionary<string,SessionProperty> { ["label"] = rules.room, ["host"] = name, ["spectator"] = rules.exhibition ? 1 : 0 };
                }
                var outcome = await peer.StartGame(args);
                if (peer != runner) return;
                busy = false;
                if (!outcome.Ok) { Fail(ConnectionError(outcome.ShutdownReason, "No se pudo conectar con Photon")); return; }
                if (host)
                {
                    var sampler = peer.gameObject.AddComponent<FusionInputSampler>();
                    sampler.Session = this;
                    peer.AddGlobal(sampler);
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning("BLACK SECTOR Fusion: " + error.GetType().Name);
                if (peer == runner) Fail("Photon no pudo iniciar la sesión.");
            }
        }

        public void Search()
        {
            if (Active) return;
            Close();
            rooms.Clear();
            if (!TrySettings(out var app)) return;
            searching = true;
            _ = JoinLobby(CreateRunner(),app);
        }

        async Task JoinLobby(NetworkRunner peer, FusionAppSettings app)
        {
            try
            {
                var status = await peer.JoinSessionLobby(SessionLobby.Custom,Lobby,customAppSettings: app);
                if (peer == runner && !status.Ok) Fail("Búsqueda de Photon no disponible (" + status.ShutdownReason + ").");
            }
            catch (Exception error)
            {
                Debug.LogWarning("BLACK SECTOR Fusion: " + error.GetType().Name);
                if (peer == runner) Fail("No se pudo consultar el lobby de Photon.");
            }
        }

        public void StopSearch() { if (searching) Close(); }

        public void Update(float time, DuelFrame authoritative, CombatInput input)
        {
            now = time;
            localInput = input;
            if (!Host || busy || !Connected || authoritative == null || !runner.SessionInfo.IsValid) return;
            bool wantsOpen = authoritative.phase == MatchPhase.Lobby;
            if (open != wantsOpen)
            {
                open = wantsOpen;
                runner.SessionInfo.IsOpen = open;
            }
            if (time < nextSnapshot) return;
            nextSnapshot = time + .0833f;
            sequence++;
            for (int slot = 1; slot < peers.Length; slot++)
            {
                if (peers[slot] == PlayerRef.None) continue;
                var state = new Snapshot { version = version, slot = slot, sequence = sequence, frame = authoritative };
                var payload = Encode(state);
                runner.SendReliableDataToPlayer(peers[slot],ReliableKey.FromInts(SnapshotKey,sequence,slot,version),payload);
            }
        }

        internal void CaptureInputs(NetworkRunner active)
        {
            if (active != runner || !Host) return;
            for (int slot = 1; slot < peers.Length; slot++)
            {
                if (peers[slot] == PlayerRef.None || !active.TryGetInputForPlayer<FusionFighterInput>(peers[slot],out var input) ||
                    !input.Unpack().Valid) continue;
                inputTimes[slot] = now;
                inputs[slot] = input;
            }
        }

        public void OnInput(NetworkRunner active, NetworkInput input)
        {
            if (active == runner) input.Set(FusionFighterInput.Pack(localInput,Round(Received?.match)));
        }

        public void OnConnectRequest(NetworkRunner active, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            if (active != runner || !Host || !open || !NameFromToken(token,out var name) ||
                Array.Exists(names,value => string.Equals(value,name,StringComparison.OrdinalIgnoreCase))) request.Refuse();
            else request.Accept();
        }

        bool NameFromToken(byte[] token, out string name)
        {
            name = null;
            if (token == null || token.Length > 96) return false;
            string[] parts = Encoding.UTF8.GetString(token).Split('\n');
            if (parts.Length != 2 || !int.TryParse(parts[0],out var protocol) || protocol != version ||
                !ProfileStore.ValidDisplay(parts[1])) return false;
            name = parts[1];
            return true;
        }

        public void OnPlayerJoined(NetworkRunner active, PlayerRef player)
        {
            if (active != runner || !Host || player == active.LocalPlayer) return;
            int slot = Array.FindIndex(peers,1,capacity - 1,peer => peer == PlayerRef.None);
            if (!open || slot <= 0 || !NameFromToken(active.GetPlayerConnectionToken(player),out string name) ||
                Array.Exists(names,value => string.Equals(value,name,StringComparison.OrdinalIgnoreCase)))
            {
                active.Disconnect(player);
                return;
            }
            peers[slot] = player;
            names[slot] = name;
        }

        public void OnPlayerLeft(NetworkRunner active, PlayerRef player)
        {
            if (active != runner || !Host) return;
            int slot = Array.IndexOf(peers,player);
            if (slot <= 0) return;
            peers[slot] = PlayerRef.None;
            names[slot] = null;
            inputs[slot] = default;
        }

        public void OnReliableDataReceived(NetworkRunner active, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
        {
            if (active != runner || Host || !Active || data.Length == 0 || data.Length > Limit) return;
            key.GetInts(out int marker, out int incomingSequence, out int slot, out int incomingVersion);
            if (marker != SnapshotKey || incomingVersion != version || incomingSequence <= receivedSequence ||
                slot < 1 || slot >= DuelFrame.MaxPlayers) return;
            try
            {
                var state = Decode(data);
                if (state?.frame == null || state.version != incomingVersion || state.sequence != incomingSequence ||
                    state.slot != slot || !state.frame.Valid || slot >= state.frame.rules.ConnectionCapacity) return;
                receivedSequence = state.sequence;
                LocalSlot = state.slot;
                Received = state.frame;
            }
            catch (Exception error) when (error is IOException || error is ArgumentException) { }
        }

        static byte[] Encode(Snapshot state)
        {
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(state));
            using var output = new MemoryStream();
            using (var stream = new DeflateStream(output,System.IO.Compression.CompressionLevel.Fastest,true)) stream.Write(bytes,0,bytes.Length);
            return output.ToArray();
        }

        static Snapshot Decode(ReadOnlySpan<byte> data)
        {
            using var input = new MemoryStream(data.ToArray());
            using var stream = new DeflateStream(input,CompressionMode.Decompress);
            var buffer = new byte[Limit + 1];
            int length = 0, count;
            while ((count = stream.Read(buffer,length,buffer.Length - length)) > 0) length += count;
            return length <= Limit ? JsonUtility.FromJson<Snapshot>(Encoding.UTF8.GetString(buffer,0,length)) : null;
        }

        public void OnSessionListUpdated(NetworkRunner active,List<SessionInfo> sessions)
        {
            if (active != runner || !searching) return;
            rooms.Clear();
            foreach (var session in sessions)
            {
                if (!session.IsOpen || !session.IsVisible || session.PlayerCount >= session.MaxPlayers) continue;
                string label = session.Properties.TryGetValue("label",out var title) ? title.PropertyValue as string : null;
                string host = session.Properties.TryGetValue("host",out var owner) ? owner.PropertyValue as string : null;
                if (!ProfileStore.ValidDisplay(label) || !ProfileStore.ValidDisplay(host)) continue;
                int spectator = session.Properties.TryGetValue("spectator",out var property) && property.IsInt && (int)property == 1 ? 1 : 0;
                rooms.Add(new MatchRoom { Name = label, Host = host, Address = session.Name,
                    Capacity = session.MaxPlayers - spectator, Occupancy = Mathf.Max(0,session.PlayerCount - spectator), Status = "Sala de espera" });
            }
        }

        public void OnShutdown(NetworkRunner active, ShutdownReason reason)
        {
            if (active != runner) return;
            runner = null;
            Active = Host = searching = busy = false;
            Error = ConnectionError(reason, "La sesión de Photon terminó");
            if (active != null) UnityEngine.Object.Destroy(active.gameObject);
        }

        static string ConnectionError(ShutdownReason reason, string fallback) => reason switch
        {
            ShutdownReason.IncompatibleConfiguration => "Versión del juego incompatible.",
            ShutdownReason.GameNotFound => "No se encontró la sala. Verifica el código, la región y que ambos equipos usen la misma compilación.",
            _ => fallback + " (" + reason + ")."
        };

        public void OnHostMigration(NetworkRunner active, HostMigrationToken token)
        {
            if (active == runner) Fail("El anfitrión se desconectó.");
        }

        public void OnDisconnectedFromServer(NetworkRunner active, NetDisconnectReason reason)
        {
            if (active == runner) Fail("Se perdió la conexión con el anfitrión.");
        }

        void Fail(string message) { Close(); Error = message; }

        public void Kick(int slot)
        {
            if (!Host || !Connected || slot <= 0 || slot >= capacity || peers[slot] == PlayerRef.None) return;
            runner.Disconnect(peers[slot]);
        }

        public void Close()
        {
            var old = runner;
            runner = null;
            Active = Host = searching = busy = open = false;
            Error = null;
            Received = null;
            LocalSlot = sequence = receivedSequence = 0;
            nextSnapshot = 0;
            Array.Clear(peers,0,peers.Length);
            Array.Clear(names,0,names.Length);
            Array.Clear(inputs,0,inputs.Length);
            if (old != null) _ = old.Shutdown();
        }

        public void Dispose() => Close();
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnConnectFailed(NetworkRunner runner,NetAddress address,NetConnectFailedReason reason) { }
        public void OnInputMissing(NetworkRunner runner,PlayerRef player,NetworkInput input) { }
        public void OnObjectEnterAOI(NetworkRunner runner,NetworkObject obj,PlayerRef player) { }
        public void OnObjectExitAOI(NetworkRunner runner,NetworkObject obj,PlayerRef player) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner,Dictionary<string,object> data) { }
        public void OnReliableDataProgress(NetworkRunner runner,PlayerRef player,ReliableKey key,float progress) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
    }
}

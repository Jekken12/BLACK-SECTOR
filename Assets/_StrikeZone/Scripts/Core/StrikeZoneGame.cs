using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    public enum GamePage { Splash, Login, Register, Guest, Admin, Menu, Network, Create, Search, Join, Lobby, Profile, Settings, Controls, Credits, Arena, Results, Loadout, SpectatorRoom }
    public enum SpectatorHostMode { None, Independent, Exhibition }

    [RequireComponent(typeof(StrikeZoneInterface))]
    public sealed class StrikeZoneGame : MonoBehaviour
    {
        public const string BootScene = "Boot";
#if UNITY_EDITOR
        public static Func<ArenaLayout, OperatorVisual> InternalArtPreview;
        public static Func<bool> InternalArtAvailable;
        bool useInternalArt;
#endif
        public const string ArenaScene = "Arena_Industrial";
        public const string TrainingScene = "TrainingGround";
        public WeaponSpec[] weapons;
        public ProfileStore Profiles { get; private set; }
        public ExhibitionAuth Access { get; private set; }
        public GameOptions Options { get; private set; }
        public IMatchTransport Lan { get; private set; }
        public bool OnlineSelected { get; private set; }
        public string Region { get; set; } = "sa";
        public SpectatorHostMode HostMode { get; private set; }
        public bool CanHostIndependentSpectator => !Access.Central && Access.Guest;
        public bool CanManageSpectatorRoom => HostMode != SpectatorHostMode.None && Spectating && CanUseHostMode(HostMode);
        public GamePage SpectatorPanel => HostMode == SpectatorHostMode.Independent ? GamePage.SpectatorRoom : GamePage.Admin;
        public bool Spectating => Lan.Host && authoritative?.rules.exhibition == true;
        public bool CanStart => Lan.Host && Lan.Connected && Frame?.phase == MatchPhase.Lobby && Frame.AllReady;
        public bool Loading => sceneLoad != null && !sceneLoad.isDone;
        public float LoadProgress => Loading ? Mathf.Clamp01(sceneLoad.progress / .9f) : 1;
        public DuelFrame Frame => Training || Lan.Host ? authoritative : Lan.Received ?? disconnectedResult;
        public GamePage Page { get; private set; }
        public GamePage ReturnPage { get; private set; }
        public bool Training { get; private set; }
        public PracticeBotMode PracticeMode => Training && simulation != null ? simulation.PracticeMode : PracticeBotMode.Off;

        public bool SetPracticeBot(PracticeBotMode mode) => Training && simulation?.SetPracticeBot(mode) == true;
        public bool RestorePracticeBot(bool respawn) => Training && simulation?.RestorePracticeBot(respawn) == true;
        public bool PracticeAttacks => Training && simulation?.PracticeAttacks == true;
        public void SetPracticeAttacks(bool enabled)
        {
            if (Training) simulation?.SetPracticeAttacks(enabled);
        }
        public void ResetPracticeStats()
        {
            if (Training) simulation?.ResetPracticeStats();
        }
        public bool Paused { get; private set; }
        public bool Scoreboard { get; private set; }
        public bool Ready => input.ready;
        public bool Rematch => input.rematch;
        public int PreferredLoadout => Options.loadout;
        public bool WaitingToRespawn => !Spectating && arenaLoaded && Frame?.InCombat == true &&
            Frame.Fighter(Slot).spawn > 0 && Frame.Fighter(Slot).health == 0;
        public int Slot => localSlot;
        public bool HoldingFinalElimination => clock < finalEliminationUntil;
        public ArenaPresentation Presentation => presentation;
        public SpectatorDirector Observer => spectator;
        public int NearbySupply => arena == null || Frame == null || Spectating ? -1 :
            simulation?.NearbySupply(Slot) ?? SupplyPoints.NearbyForClient(arena, Frame, Slot, weapons);
        public bool Projecting { get; private set; }
        SpectatorDirector spectator;
        public bool HasSecondDisplay => Display.displays.Length > 1;

        public void ToggleProjection()
        {
            if (!CanManageSpectatorRoom) return;
            if (!Projecting && !HasSecondDisplay) { Message = "Solo se detecta una pantalla. Usa Ver partida."; return; }
            Projecting = !Projecting;
            if (Projecting) Display.displays[1].Activate();
            if (arena?.playerCamera != null) ConfigureDisplays();
            if (Projecting) Navigate(SpectatorPanel);
            else if (arenaLoaded) Navigate(GamePage.Arena);
        }
        public string Message { get; set; }
        public string HostAddress { get; private set; }
        public int HostPort { get; private set; }

        static StrikeZoneGame instance;
        DuelFrame authoritative, disconnectedResult, lastRemoteFrame;
        ArenaPresentation presentation;
        DuelSimulation simulation;
        ArenaLayout arena;
        CombatInput input;
        float clock, accumulator, splashEnd, loadDeadline, resultsDeadline, finalEliminationUntil;
        string presentedFinal;
        int seenSpawn;
        readonly CombatInput[] allInputs = new CombatInput[DuelFrame.MaxPlayers];
        bool detailedMap, distribution;
        OperatorVisual installedArt;
        AsyncOperation sceneLoad;
        string seenMatch, loadedMatch, pendingScene, recordedMatch;
        bool arenaLoaded;
        int localSlot;
        Camera menuCamera;
        Transform audioPose;

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            Profiles = new ProfileStore(LegacyData.ProfilesDirectory());
            Access = new ExhibitionAuth(this,Profiles);
            Options = new GameOptions();
            Options.Apply(true);
            installedArt = Resources.Load<OperatorVisual>("BlackSector/OperatorVisual");
            detailedMap = DetailedArena.Usable(installedArt);
            distribution = Resources.Load<TextAsset>("BlackSector/Distribution") != null;
#if UNITY_EDITOR
            useInternalArt = InternalArtAvailable?.Invoke() == true;
            detailedMap |= useInternalArt;
#endif
            Lan = new LanSession(detailedMap,distribution);
            var configuredWeapons = weapons;
            weapons = new WeaponSpec[WeaponSpec.Count];
            for (int i = 0; i < weapons.Length; i++)
                weapons[i] = configuredWeapons != null && i < configuredWeapons.Length && configuredWeapons[i] != null
                    ? configuredWeapons[i] : WeaponSpec.Create(i);
            input.loadoutRequest = Options.loadout + 1;
            menuCamera = new GameObject("Cámara de interfaz").AddComponent<Camera>();
            menuCamera.transform.SetParent(transform, false);
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = new Color(.031f,.031f,.031f);
            menuCamera.cullingMask = 0;
            audioPose = new GameObject("Escucha persistente").transform;
            audioPose.SetParent(transform, false);
            audioPose.gameObject.AddComponent<AudioListener>();
            SceneManager.sceneLoaded += Loaded;
            Navigate(GamePage.Splash);
            splashEnd = Time.unscaledTime + 1.35f;
            Application.runInBackground = true;
            BroadcastDisplay.Attach(this);
        }

        void Update()
        {
            if (instance != this) return;
            if (Page == GamePage.Splash && (Time.unscaledTime >= splashEnd || Keyboard.current?.anyKey.wasPressedThisFrame == true)) Navigate(GamePage.Login);
            clock = Time.unscaledTime;
            var keyboard = Keyboard.current;
            Scoreboard = (Page == GamePage.Arena || Spectating && Page == SpectatorPanel) && !Paused && Options.Controls.Held(keyboard, DuelControl.Scoreboard);
            TrackSpawn();
            ReadInput(keyboard);
            bool wasClient = Lan.Active && !Lan.Host;
            if (Lan.Received != null) lastRemoteFrame = Lan.Received;
            if (!Training) Lan.Update(clock, authoritative, input);
            if (Lan.Connected && !Lan.Host) localSlot = Lan.LocalSlot;
            input.resultSeen = Frame?.phase == MatchPhase.Finished;
            bool disconnected = !Training && !Lan.Active && !string.IsNullOrEmpty(Lan.Error) &&
                (Page == GamePage.Join || Page == GamePage.Lobby || Page == GamePage.Loadout || Page == GamePage.Arena);
            if ((wasClient && !Lan.Active) || disconnected)
            {
                if (lastRemoteFrame?.phase == MatchPhase.Finished)
                {
                    disconnectedResult = lastRemoteFrame;
                    Navigate(GamePage.Results, Lan.Error);
                }
                else { var error = Lan.Error; Leave(false); Navigate(GamePage.Menu,error ?? "El anfitrión cerró la partida."); }
            }
            else if (Page == GamePage.Join && Lan.Connected)
                Navigate(GamePage.Lobby);
            if (Lan.Host) UpdateHostLobby();
            if (Lan.Host || Training)
            {
                if (simulation != null && !(Training && Paused) &&
                    (Training || authoritative.phase != MatchPhase.Countdown || EveryoneReadyForArena()))
                {
                    const float step = 1f / 60;
                    accumulator = Mathf.Min(.1f, accumulator + Time.unscaledDeltaTime);
                    while (accumulator >= step)
                    {
                        allInputs[0] = input;
                        for (int slot = 1; slot < allInputs.Length; slot++)
                            allInputs[slot] = Training ? default : Lan.InputFor(slot,authoritative.match);
                        simulation.Tick(step,allInputs);
                        if (!simulation.IsReady)
                        {
                            Leave(false);
                            Message = "El escenario perdió sus apariciones seguras.";
                            return;
                        }
                        accumulator -= step;
                    }
                }
            }
            var frame = Frame;
            if (frame == null) return;
            SynchronizeScene(frame);
            TrackSpawn();
            if (arenaLoaded && !Spectating && Page == GamePage.Arena) ApplyCursor();
            if (arenaLoaded && presentation != null && frame.phase != MatchPhase.Loading && frame.phase != MatchPhase.Lobby)
            {
                if (Spectating && spectator != null)
                {
                    spectator.Update(frame,arena.playerCamera,Page == GamePage.Arena && Application.isFocused,Time.unscaledDeltaTime);
                    var target = frame.Fighter(spectator.Target);
                    if (spectator.Target >= 0) presentation.Render(frame,spectator.Target,target.yaw,target.pitch,Options,Time.unscaledDeltaTime,spectator);
                    else presentation.HideViews();
                    ApplyCursor();
                }
                else presentation.Render(frame,Slot,input.yaw,input.pitch,Options,Time.unscaledDeltaTime);
            }
            if (frame.phase != MatchPhase.Finished) return;
            if (presentedFinal != frame.match)
            {
                presentedFinal = frame.match;
                if (arenaLoaded && frame.reason is EndReason.KillLimit or EndReason.SuddenDeath)
                    finalEliminationUntil = clock + 1.15f;
            }
            if (!HoldingFinalElimination && Page != GamePage.Results && (!Spectating || Page != SpectatorPanel || !Projecting))
            {
                Paused = false;
                Navigate(GamePage.Results);
                SaveResult(frame);
            }
        }

        bool Everyone(Predicate<ParticipantFrame> condition)
        {
            var frame = Frame;
            if (frame == null || frame.ConnectedCount < 2) return false;
            foreach (var participant in frame.players)
                if (participant.connected && !participant.spectator && !condition(participant)) return false;
            return true;
        }

        bool EveryoneReadyForArena()
        {
            if (!input.arenaReady) return false;
            for (int slot = 1; slot < DuelFrame.MaxPlayers; slot++)
                if (authoritative.players[slot].connected && !Lan.InputFor(slot,authoritative.match).arenaReady) return false;
            return true;
        }

        void UpdateHostLobby()
        {
            if (authoritative == null) return;
            bool requestedLobby = input.lobby;
            bool resultsReceived = true;
            var players = authoritative.players;
            for (int slot = 0; slot < players.Length; slot++)
            {
                string name = slot == 0 ? authoritative.host : Lan.NameFor(slot);
                var current = slot == 0 ? input : Lan.InputFor(slot,authoritative.match);
                ref var player = ref players[slot];
                if (authoritative.phase == MatchPhase.Lobby) player.name = name;
                player.connected = !string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(player.name);
                player.ready = player.connected && current.ready;
                player.rematch = player.connected && current.rematch;
                LoadoutCatalog.TrySelect(ref player, current.loadoutRequest, authoritative.phase == MatchPhase.Lobby);
                player.latency = Lan.LatencyFor(slot);
                if (!Spectating) requestedLobby |= player.connected && current.lobby;
                if (slot > 0 && player.connected && !current.resultSeen) resultsReceived = false;
            }

            if (authoritative.InCombat && authoritative.ConnectedCount < 2)
                FinishRound(EndReason.Departure);
            else if (authoritative.phase == MatchPhase.Countdown &&
                (authoritative.ConnectedCount < 2 || clock >= loadDeadline && !EveryoneReadyForArena()))
            {
                BackToLobby();
                Message = "La ronda se canceló porque no se completó la preparación de los combatientes.";
            }
            else if (authoritative.phase == MatchPhase.Finished)
            {
                if (resultsDeadline == 0) resultsDeadline = clock + 3;
                if (requestedLobby && (resultsReceived || Spectating && clock >= resultsDeadline)) BackToLobby();
                else if (Everyone(player => player.rematch)) PrepareMatch(true);
            }
        }

        void TrackSpawn()
        {
            var frame = Frame;
            if (frame == null || !frame.InArena) return;
            var local = frame.Fighter(Slot);
            if (local.spawn == 0 || (frame.match == seenMatch && local.spawn == seenSpawn)) return;
            seenMatch = frame.match;
            seenSpawn = local.spawn;
            input.yaw = local.yaw;
            input.pitch = local.pitch;
            input.weapon = 0;
        }

        void ReadInput(Keyboard keys)
        {
            input.autoReload = Options.autoReload;
            input.horizontal = input.vertical = 0;
            input.trigger = input.aiming = input.sprint = input.crouch = false;
            if (WaitingToRespawn) input.weapon = 0;
            var mouse = Mouse.current;
            if (Spectating || !arenaLoaded || Page != GamePage.Arena || Paused || !Application.isFocused ||
                Frame?.InCombat != true || Frame.Fighter(Slot).health == 0 || keys == null || mouse == null) return;
            var motion = mouse.delta.ReadValue() * Options.sensitivity;
            input.yaw = Mathf.Repeat(input.yaw + motion.x, 360);
            input.pitch = Mathf.Clamp(input.pitch + motion.y * (Options.invert ? 1 : -1), -86, 86);
            var controls = Options.Controls;
            input.horizontal = (controls.Held(keys, DuelControl.Right) ? 1 : 0) - (controls.Held(keys, DuelControl.Left) ? 1 : 0);
            input.vertical = (controls.Held(keys, DuelControl.Forward) ? 1 : 0) - (controls.Held(keys, DuelControl.Back) ? 1 : 0);
            input.sprint = controls.Held(keys, DuelControl.Run);
            input.crouch = controls.Held(keys, DuelControl.Crouch);
            input.aiming = mouse.rightButton.isPressed;
            input.trigger = mouse.leftButton.isPressed;
            if (mouse.leftButton.wasPressedThisFrame) input.fire++;
            if (controls.Pressed(keys, DuelControl.Jump)) input.jump++;
            if (controls.Pressed(keys, DuelControl.Reload)) input.reload++;
            if (controls.Pressed(keys, DuelControl.Interact)) input.interact++;
            if (controls.Pressed(keys, DuelControl.Primary)) input.weapon = 0;
            if (controls.Pressed(keys, DuelControl.Secondary)) input.weapon = 1;
            var scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > .01f) input.weapon = (input.weapon + 1) % LoadoutCatalog.Slots;
        }

        public void SelectLoadout(int selection)
        {
            bool lobby = Frame?.phase == MatchPhase.Lobby;
            if (Spectating || !LoadoutCatalog.Valid(selection) || !(lobby || WaitingToRespawn || Training && Paused)) return;
            Options.SaveLoadout(selection);
            if (lobby) input.ready = false;
            input.loadoutRequest = selection + 1;
            if (Training) input.weapon = 0;
        }

        public void Navigate(GamePage next, string message = null)
        {
            if (Page == GamePage.Search && next != GamePage.Search) Lan.StopSearch();
            Page = next;
            Message = message;
            ApplyCursor();
        }

        public void OpenSecondary(GamePage page)
        {
            ReturnPage = Page;
            Navigate(page);
        }

        public void CloseSecondary() => Navigate(ReturnPage);
        public void TogglePause()
        {
            Paused = !Paused;
            ApplyCursor();
        }

        void ApplyCursor()
        {
            bool locked = Page == GamePage.Arena && !Paused && !WaitingToRespawn && arenaLoaded && (!Spectating || spectator?.Free == true);
            var lockMode = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != lockMode) Cursor.lockState = lockMode;
            if (Cursor.visible == locked) Cursor.visible = !locked;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && !Spectating && Page == GamePage.Arena && !Paused) TogglePause();
        }

        DuelFrame NewLobby(MatchRules rules)
        {
            var frame = new DuelFrame { host = Profiles.Current.displayName, rules = rules };
            for (int slot = 0; slot < frame.players.Length; slot++)
            {
                string name = slot == 0 ? frame.host : Lan.NameFor(slot);
                frame.players[slot] = new ParticipantFrame
                {
                    name = name, connected = !string.IsNullOrEmpty(name), spectator = slot == 0 && rules.exhibition,
                    selectedLoadout = slot == 0 ? Options.loadout : 0
                };
            }
            return frame;
        }

        public void SelectNetwork(bool online, SpectatorHostMode mode = SpectatorHostMode.None)
        {
            if (Lan.Active || !CanUseHostMode(mode)) return;
            Lan.Dispose();
            HostMode = mode;
            OnlineSelected = online;
            Lan = online ? new FusionSession(detailedMap,Region,distribution) : new LanSession(detailedMap,distribution);
            Navigate(GamePage.Network);
        }

        bool CanUseHostMode(SpectatorHostMode mode) => mode switch
        {
            SpectatorHostMode.None => true,
            SpectatorHostMode.Independent => CanHostIndependentSpectator,
            SpectatorHostMode.Exhibition => Access.IsAdmin,
            _ => false
        };

        public void ChangeRegion()
        {
            if (!OnlineSelected || Lan.Active) return;
            Region = Region switch { "" => "sa", "sa" => "us", "us" => "eu", "eu" => "asia", _ => "" };
            Lan.Dispose();
            Lan = new FusionSession(detailedMap,Region,distribution);
            Message = null;
        }

        public bool Host(MatchRules rules, int port)
        {
            if (Lan.Active || !CanUseHostMode(HostMode))
            { Message = "El perfil actual no puede abrir esta sala."; return false; }
            rules.exhibition = HostMode != SpectatorHostMode.None;
            if (!Application.CanStreamedLevelBeLoaded(MapCatalog.For(rules.mapId).Scene))
            { Message = "La escena seleccionada no está incluida."; return false; }
            if (!rules.Valid) { Message = "Revisa el nombre, la duración, el límite y la reaparición."; return false; }
            if (!Lan.StartHost(port,rules,Profiles.Current.displayName)) { Message = Lan.Error; return false; }
            HostPort = port;
            localSlot = 0;
            HostAddress = Lan.Endpoint;
            input = new CombatInput { loadoutRequest = Options.loadout + 1 };
            authoritative = NewLobby(rules);
            Navigate(GamePage.Lobby, Lan.Error);
            return true;
        }

        public void Search()
        {
            Lan.Search();
            if (Page != GamePage.Search) Navigate(GamePage.Search, Lan.Error);
            else Message = Lan.Error;
        }

        public void Join(string address, int port)
        {
            if (!Lan.StartClient(address, port, Profiles.Current.displayName))
            {
                Navigate(GamePage.Join, Lan.Error);
                return;
            }
            input = new CombatInput { loadoutRequest = Options.loadout + 1 };
            localSlot = 1;
            HostAddress = address;
            HostPort = port;
            Navigate(GamePage.Join, "Conectando…");
        }

        public void CancelJoin(GamePage previous)
        {
            if (Page != GamePage.Join || Lan.Connected) return;
            if (Lan.Active) Lan.Close();
            if (previous == GamePage.Search) Search();
            else Navigate(GamePage.Network);
        }

        public void ToggleReady() => input.ready = !input.ready;
        public void ToggleRematch() => input.rematch = !input.rematch;
        public void RequestLobby()
        {
            if (Lan.Active) { input.lobby = true; input.rematch = false; Message = "Volviendo a la sala…"; }
            else Leave(false);
        }

        public void StartMatch()
        {
            if (!CanStart) return;
            if (Spectating) SpectatorAction(() => { if (CanStart) PrepareMatch(false); });
            else PrepareMatch(false);
        }

        public void AdminFinish() => SpectatorAction(() => { if (Frame?.InCombat == true) FinishRound(EndReason.Administrative); });
        public void AdminNextRound() => SpectatorAction(() =>
        {
            var phase = Frame?.phase;
            if (phase == MatchPhase.Loading || phase == MatchPhase.Rematch || phase == MatchPhase.Countdown)
            {
                BackToLobby();
                return;
            }
            if (Frame?.InCombat == true) FinishRound(EndReason.Administrative);
            RequestLobby();
        });
        public void AdminPreset(int preset) => SpectatorAction(() =>
        {
            if (Frame?.phase != MatchPhase.Lobby || preset < 0 || preset > 2) return;
            var rules = Frame.rules;
            rules.duration = preset == 0 ? 180 : preset == 1 ? 300 : 600;
            rules.limit = preset == 0 ? 15 : preset == 1 ? 20 : 30;
            rules.respawn = 3;
            rules.suddenDeath = preset != 0;
        });
        public void AdminKick(int slot) => SpectatorAction(() => Lan.Kick(slot));
        void SpectatorAction(Action action)
        {
            if (!CanManageSpectatorRoom) return;
            if (HostMode == SpectatorHostMode.Independent)
            {
                action();
                return;
            }
            var session = Lan;
            var currentRules = authoritative.rules;
            Access.AdminStatus((status,error) =>
            {
                if (error != null || status == null) { Message = error ?? "El servidor no confirmó la sesión."; return; }
                if (CanManageSpectatorRoom && ReferenceEquals(session, Lan) && ReferenceEquals(currentRules, authoritative?.rules))
                    action();
            });
        }
        void FinishRound(EndReason reason)
        {
            var leaders = authoritative.Leaders(true);
            simulation?.Finish(leaders.Length == 1 ? leaders[0] : -1, reason);
        }

        public void StartTraining()
        {
            Lan.Close();
            Training = true;
            localSlot = 0;
            authoritative = NewLobby(new MatchRules());
            PrepareMatch(false);
        }

        void PrepareMatch(bool rematch)
        {
            input.ready = input.rematch = input.lobby = false;
            input.weapon = 0;
            var previous = authoritative;
            authoritative = NewLobby(previous.rules);
            for (int slot = 1; slot < authoritative.players.Length; slot++)
                if (authoritative.players[slot].connected)
                    authoritative.players[slot].selectedLoadout = previous.players[slot].selectedLoadout;
            authoritative.match = Guid.NewGuid().ToString("N");
            authoritative.phase = rematch ? MatchPhase.Rematch : MatchPhase.Loading;
            authoritative.remaining = 5;
            loadDeadline = clock + 40;
            resultsDeadline = 0;
            ReleaseArena();
            Load(Training ? TrainingScene : MapCatalog.For(authoritative.rules.mapId).Scene);
            Navigate(Projecting && Spectating ? SpectatorPanel : GamePage.Arena, "Cargando arena…");
        }

        void BackToLobby()
        {
            var rules = authoritative.rules;
            input.ready = input.rematch = input.lobby = false;
            authoritative = NewLobby(rules);
            resultsDeadline = 0;
            ReleaseArena();
            Load(BootScene);
            Navigate(GamePage.Lobby);
        }

        void SynchronizeScene(DuelFrame frame)
        {
            if (!Lan.Host && !Training && Lan.Active)
            {
                if (frame.phase == MatchPhase.Lobby)
                {
                    if (Page != GamePage.Lobby && !(Page == GamePage.Loadout && ReturnPage == GamePage.Lobby))
                    {
                        input.ready = input.rematch = input.lobby = false;
                        ReleaseArena();
                        Load(BootScene);
                        Navigate(GamePage.Lobby);
                    }
                    return;
                }
                string target = MapCatalog.For(frame.rules.mapId).Scene;
                if ((pendingScene != target && !arenaLoaded) ||
                    (arenaLoaded && loadedMatch != null && frame.match != loadedMatch))
                {
                    ReleaseArena();
                    input.weapon = 0;
                    input.ready = input.rematch = input.lobby = false;
                    Load(target);
                    Navigate(GamePage.Arena, "Cargando arena…");
                }
            }
        }

        void Load(string scene)
        {
            if (pendingScene == scene) return;
            if (scene == BootScene && SceneManager.GetActiveScene().name == scene && pendingScene == null) return;
            pendingScene = scene;
            sceneLoad = SceneManager.LoadSceneAsync(scene);
        }

        void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (pendingScene != null && pendingScene != scene.name) return;
            pendingScene = null;
            sceneLoad = null;
            if (scene.name != TrainingScene && (Frame == null || scene.name != MapCatalog.For(Frame.rules.mapId).Scene)) return;
            if (!Training && !Lan.Active) { Load(BootScene); return; }
            arena = FindAnyObjectByType<ArenaLayout>();
            if (arena == null)
            {
                Leave(false);
                Message = "La escena de arena está incompleta.";
                return;
            }
            arena.EnsurePopulated();
            var visualOperator = DetailedArena.Apply(arena,installedArt);
#if UNITY_EDITOR
            if (useInternalArt) visualOperator = InternalArtPreview?.Invoke(arena);
#endif
            if (visualOperator == null)
            {
                Leave(false);
                Message = "La fábrica detallada no está preparada o no tiene apariciones válidas.";
                return;
            }
            if (arena.playerCamera == null)
            {
                Debug.LogError("Strike Zone: no se encontró una cámara configurada en " + scene.name);
                Leave(false);
                Message = "La escena carece de una cámara válida.";
                return;
            }
            if (Training || Lan.Host)
            {
                simulation = new DuelSimulation(arena, weapons, authoritative);
                if (!simulation.IsReady)
                {
                    Leave(false);
                    Message = "No hay puntos de aparición seguros en esta escena.";
                    return;
                }
                if (Training) simulation.SetPracticeBot(PracticeBotMode.Stationary);
                authoritative.phase = Training ? MatchPhase.Playing : MatchPhase.Countdown;
                authoritative.remaining = Training ? 900 : 5;
            }
            else
            {
                loadedMatch = Frame?.match;
                seenSpawn = 0;
            }
            foreach (var sceneRoot in scene.GetRootGameObjects())
                foreach (var listener in sceneRoot.GetComponentsInChildren<AudioListener>(true))
                    listener.enabled = false;
            menuCamera.gameObject.SetActive(false);
            arenaLoaded = true;
            input.arenaReady = true;
            presentation = new ArenaPresentation(arena,weapons,Slot,visualOperator);
            if (Spectating)
            {
                spectator = new SpectatorDirector(arena);
                ConfigureDisplays();
            }
            Message = null;
            ApplyCursor();
        }

        void LateUpdate()
        {
            if (audioPose == null) return;
            var camera = arena != null && presentation?.VisualReady == true ? arena.playerCamera : menuCamera;
            if (camera != null)
                audioPose.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
        }

        void ConfigureDisplays()
        {
            arena.playerCamera.targetDisplay = Projecting ? 1 : 0;
            menuCamera.gameObject.SetActive(Projecting);
        }

        void ReleaseArena()
        {
            arenaLoaded = false;
            spectator = null;
            input.arenaReady = false;
            seenMatch = loadedMatch = null;
            seenSpawn = 0;
            if (arena != null && arena.playerCamera != null) arena.playerCamera.gameObject.SetActive(false);
            arena = null;
            simulation = null;
            presentation?.Dispose();
            presentation = null;
            menuCamera.gameObject.SetActive(true);
            Paused = false;
            accumulator = 0;
            finalEliminationUntil = 0;
        }

        public void Leave(bool recordDeparture)
        {
            var frame = Frame;
            if (recordDeparture && !Spectating && !Training && frame?.InCombat == true)
            {
                var error = Profiles.Record(frame.match, false, false, true, frame.Fighter(Slot), frame.elapsed, OnlineSelected);
                if (error != null) Debug.LogWarning(error);
            }
            if (frame?.phase == MatchPhase.Finished) SaveResult(frame);
            Lan.Close();
            Training = false;
            Projecting = false;
            HostMode = SpectatorHostMode.None;
            authoritative = disconnectedResult = lastRemoteFrame = null;
            input = new CombatInput { loadoutRequest = Options.loadout + 1 };
            localSlot = 0;
            ReleaseArena();
            Load(BootScene);
            Navigate(GamePage.Menu);
        }

        void SaveResult(DuelFrame frame)
        {
            if (Training || Spectating || frame.match == recordedMatch || frame.phase != MatchPhase.Finished) return;
            string error = Profiles.Record(frame.match, frame.winner == Slot, frame.winner >= 0 && frame.winner != Slot, false, frame.Fighter(Slot), frame.elapsed, OnlineSelected);
            if (error == null) recordedMatch = frame.match;
            else Message = error;
        }

        void OnApplicationQuit()
        {
            if (instance != this) return;
            var frame = Frame;
            if (!Training && !Spectating && frame?.InCombat == true)
                Profiles.Record(frame.match, false, false, true, frame.Fighter(Slot), frame.elapsed, OnlineSelected);
            Lan?.Close();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= Loaded;
            Lan?.Dispose();
            presentation?.Dispose();
            instance = null;
        }
    }
}

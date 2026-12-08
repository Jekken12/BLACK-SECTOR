using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using Fusion.Menu;
using Fusion.Photon.Realtime;
using Fusion.Sockets;

#pragma warning disable 1998
#pragma warning disable 4014

namespace SimpleFPS
{
    public class MenuConnectionBehaviour : FusionMenuConnectionBehaviour
    {
        public NetworkRunner    RunnerPrefab;
        public MenuUIController UIController;

        public override string       SessionName    => _runner != null && _runner.IsRunning == true ? _runner.SessionInfo.Name : default;
        public override int          MaxPlayerCount => _runner != null && _runner.IsRunning == true ? _runner.SessionInfo.MaxPlayers : default;
        public override string       Region         => _runner != null && _runner.IsRunning == true ? _runner.SessionInfo.Region : default;
        public override string       AppVersion     => PhotonAppSettings.Global.AppSettings.AppVersion;
        public override List<string> Usernames      => default;
        public override bool         IsConnected    => _runner != null ? _runner.IsConnectedToServer : default;
        public override int          Ping           => _runner != null && _runner.IsRunning == true ? Mathf.RoundToInt((float)(_runner.GetPlayerRtt(PlayerRef.None) * 1000.0)) : default;

        private NetworkRunner _runner;

        public override async Task<List<FusionMenuOnlineRegion>> RequestAvailableOnlineRegionsAsync(FusionMenuConnectArgs connectArgs)
        {
            List<FusionMenuOnlineRegion> regions = new List<FusionMenuOnlineRegion>();
            foreach (var region in UIController.Config.AvailableRegions)
            {
                regions.Add(new FusionMenuOnlineRegion { Code = region, Ping = 0 });
            }

            return regions;
        }

        protected override async Task<ConnectResult> ConnectAsyncInternal(FusionMenuConnectArgs connectionArgs)
        {
            if (string.IsNullOrEmpty(PhotonAppSettings.Global.AppSettings.AppIdFusion) == true)
            {
                await UIController.PopupAsync("The Fusion AppId is missing in PhotonAppSettings. Please follow setup instructions before running the game.", "Game not configured");
                UIController.Show<FusionMenuUIMain>();
                return ConnectionFail(ConnectFailReason.UserRequest);
            }

            _runner = CreateRunner();

            var appSettings = PhotonAppSettings.Global.AppSettings.GetCopy();
            appSettings.FixedRegion = connectionArgs.Region;

            var startGameArgs = new StartGameArgs()
            {
                SessionName = connectionArgs.Session,
                PlayerCount = connectionArgs.MaxPlayerCount,
                GameMode = GetGameMode(connectionArgs),
                CustomPhotonAppSettings = appSettings
            };

            if (connectionArgs.Creating == false && string.IsNullOrEmpty(connectionArgs.Session) == true)
            {
                startGameArgs.EnableClientSessionCreation = false;

                var randomJoinResult = await StartRunner(startGameArgs);
                if (randomJoinResult.Success)
                    return await StartGame(connectionArgs.Scene.SceneName);

                if (randomJoinResult.FailReason == ConnectFailReason.UserRequest)
                    return ConnectionFail(randomJoinResult.FailReason);

                connectionArgs.Creating = true;

                _runner = CreateRunner();

                startGameArgs.EnableClientSessionCreation = true;
                startGameArgs.SessionName = UIController.Config.CodeGenerator.Create();
                startGameArgs.GameMode = GetGameMode(connectionArgs);
            }

            var result = await StartRunner(startGameArgs);
            if (result.Success)
                return await StartGame(connectionArgs.Scene.SceneName);

            await DisconnectAsync(result.FailReason);
            return ConnectionFail(result.FailReason);
        }

        protected override async Task DisconnectAsyncInternal(int reason)
        {
            var runner = _runner;
            _runner = null;

            if (runner != null)
            {
                Scene sceneToUnload = default;

                if (runner.IsSceneAuthority == true && runner.TryGetSceneInfo(out NetworkSceneInfo sceneInfo) == true)
                {
                    for (int i = sceneInfo.Scenes.Length - 1; i >= 0; --i)
                    {
                        SceneRef sceneRef = sceneInfo.Scenes[i];
                        await runner.UnloadScene(sceneRef);
                    }
                }
                else
                {
                    sceneToUnload = runner.SceneManager.MainRunnerScene;
                }

                await runner.Shutdown();

                if (sceneToUnload.IsValid() == true && sceneToUnload.isLoaded == true && sceneToUnload != gameObject.scene)
                {
                    SceneManager.SetActiveScene(gameObject.scene);
                    SceneManager.UnloadSceneAsync(sceneToUnload);
                }
            }

            if (reason != ConnectFailReason.UserRequest)
            {
                await UIController.PopupAsync(reason.ToString(), "Disconnected");
            }

            UIController.OnGameStopped();
        }

        private GameMode GetGameMode(FusionMenuConnectArgs connectionArgs)
        {
            if (UIController.SelectedGameMode == GameMode.AutoHostOrClient)
                return connectionArgs.Creating ? GameMode.Host : GameMode.Client;

            return UIController.SelectedGameMode;
        }

        private NetworkRunner CreateRunner()
        {
            var runner = GameObject.Instantiate(RunnerPrefab);
            runner.ProvideInput = true;
            return runner;
        }

        private async Task<ConnectResult> StartRunner(StartGameArgs args)
        {
            var result = await _runner.StartGame(args);
            return new ConnectResult() { Success = _runner.IsRunning, FailReason = ConnectFailReason.Disconnect };
        }

        private async Task<ConnectResult> StartGame(string sceneName)
        {
            try
            {
                _runner.AddCallbacks(new MenuConnectionCallbacks(UIController, sceneName));
                if (_runner.IsSceneAuthority)
                {
                    await _runner.LoadScene(sceneName, LoadSceneMode.Additive, LocalPhysicsMode.None, true);
                }
                UIController.OnGameStarted();
                return ConnectionSuccess();
            }
            catch (ArgumentException e)
            {
                Debug.LogError($"Failed to load scene. {e}.");
                await DisconnectAsync(ConnectFailReason.Disconnect);
                return ConnectionFail(ConnectFailReason.Disconnect);
            }
        }

        private static ConnectResult ConnectionSuccess() => new ConnectResult() { Success = true };
        private static ConnectResult ConnectionFail(int failReason) => new ConnectResult() { FailReason = failReason };

        private class MenuConnectionCallbacks : INetworkRunnerCallbacks
        {
            public readonly MenuUIController Controller;
            public readonly string SceneName;

            public MenuConnectionCallbacks(MenuUIController controller, string sceneName)
            {
                Controller = controller;
                SceneName = sceneName;
            }

            public async void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
            {
                if (shutdownReason == ShutdownReason.DisconnectedByPluginLogic)
                {
                    Controller.OnGameStopped();
                    Controller.Show<FusionMenuUIMain>();
                    Controller.PopupAsync("Disconnected from the server.", "Disconnected");

                    if (runner.SceneManager != null)
                    {
                        if (runner.SceneManager.MainRunnerScene.IsValid() == true)
                        {
                            SceneRef sceneRef = runner.SceneManager.GetSceneRef(runner.SceneManager.MainRunnerScene.name);
                            runner.SceneManager.UnloadScene(sceneRef);
                        }
                    }
                }
            }

            void INetworkRunnerCallbacks.OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) {}
            void INetworkRunnerCallbacks.OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) {}
            void INetworkRunnerCallbacks.OnPlayerJoined(NetworkRunner runner, PlayerRef player) {}
            void INetworkRunnerCallbacks.OnPlayerLeft(NetworkRunner runner, PlayerRef player) {}
            void INetworkRunnerCallbacks.OnInput(NetworkRunner runner, NetworkInput input) {}
            void INetworkRunnerCallbacks.OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) {}
            void INetworkRunnerCallbacks.OnConnectedToServer(NetworkRunner runner) {}
            void INetworkRunnerCallbacks.OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) {}
            void INetworkRunnerCallbacks.OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) {}
            void INetworkRunnerCallbacks.OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) {}
            void INetworkRunnerCallbacks.OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) {}
            void INetworkRunnerCallbacks.OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) {}
            void INetworkRunnerCallbacks.OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) {}
            void INetworkRunnerCallbacks.OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) {}
            void INetworkRunnerCallbacks.OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) {}
            void INetworkRunnerCallbacks.OnSceneLoadStart(NetworkRunner runner) {}
            void INetworkRunnerCallbacks.OnSceneLoadDone(NetworkRunner runner) {}
        }
    }
}


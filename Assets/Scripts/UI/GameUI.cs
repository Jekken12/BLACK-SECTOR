using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SimpleFPS
{
    /// <summary>
    /// Main UI script that stores references to other elements (views).
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public Gameplay       Gameplay;
        [HideInInspector]
        public NetworkRunner  Runner;

        public UIPlayerView   PlayerView;
        public UIGameplayView GameplayView;
        public UIGameOverView GameOverView;
        public GameObject     ScoreboardView;
        public GameObject     MenuView;
        public UISettingsView SettingsView;
        public GameObject     DisconnectedView;

        public InputActions   InputActions { get; private set; }

        // Called from NetworkEvents on NetworkRunner object
        public void OnRunnerShutdown(NetworkRunner runner, ShutdownReason reason)
        {
            if (GameOverView.gameObject.activeSelf)
                return; // Regular shutdown - GameOver already active

            ScoreboardView.SetActive(false);
            SettingsView.gameObject.SetActive(false);
            MenuView.gameObject.SetActive(false);

            DisconnectedView.SetActive(true);
        }

        public void GoToMenu()
        {
            if (Runner != null)
            {
                Runner.Shutdown();
            }

            SceneManager.LoadScene("Startup");
        }

        private void Awake()
        {
            PlayerView.gameObject.SetActive(false);
            MenuView.SetActive(false);
            SettingsView.gameObject.SetActive(false);
            DisconnectedView.SetActive(false);

            SettingsView.LoadSettings();

            // Make sure the cursor starts unlocked
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnEnable()
        {
            // InputActions class is auto-generated from the InputSystem_Actions asset.
            InputActions ??= new InputActions();
            InputActions.Enable();
        }

        private void OnDisable()
        {
            InputActions.Disable();
        }

        private void Update()
        {
            if (Application.isBatchMode == true)
                return;

            if (Gameplay.Object == null || Gameplay.Object.IsValid == false)
                return;

            Runner = Gameplay.Runner;

            bool gameplayActive = Gameplay.State < EGameplayState.Finished;

            ScoreboardView.SetActive(gameplayActive && InputActions.Player.Scoreboard.IsPressed());

            if (gameplayActive && InputActions.Player.Escape.WasPressedThisFrame())
            {
                MenuView.SetActive(!MenuView.activeSelf);
            }

            GameplayView.gameObject.SetActive(gameplayActive);
            GameOverView.gameObject.SetActive(gameplayActive == false);

            var playerObject = Runner.GetPlayerObject(Runner.LocalPlayer);
            if (playerObject != null)
            {
                var player = playerObject.GetComponent<Player>();
                var playerData = Gameplay.PlayerData.Get(Runner.LocalPlayer);

                PlayerView.UpdatePlayer(player, playerData);
                PlayerView.gameObject.SetActive(gameplayActive);
            }
            else
            {
                PlayerView.gameObject.SetActive(false);
            }
        }
    }
}

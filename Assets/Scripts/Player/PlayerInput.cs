using UnityEngine;
using Fusion;
using Fusion.Addons.SimpleKCC;

namespace SimpleFPS
{
    public enum EInputButton
    {
        Jump,
        Fire,
        Reload,
        Pistol,
        Rifle,
        Shotgun,
        Spray,
    }

    /// <summary>
    /// Input structure sent over network to the server.
    /// </summary>
    public struct NetworkedInput : INetworkInput
    {
        public Vector2        MoveDirection;
        public Vector2        LookRotationDelta;
        public NetworkButtons Buttons;
    }

    /// <summary>
    /// Handles player input.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerInput : NetworkBehaviour, IBeforeUpdate
    {
        public static float LookSensitivity;

        private NetworkedInput _accumulatedInput;
        private Vector2Accumulator _lookRotationAccumulator = new Vector2Accumulator(0.02f, true);

        private InputActions _inputActions;

        public override void Spawned()
        {
            if (HasInputAuthority == false)
                return;

            // Register to Fusion input poll callback.
            var networkEvents = Runner.GetComponent<NetworkEvents>();
            networkEvents.OnInput.AddListener(OnInput);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (runner == null)
                return;

            var networkEvents = runner.GetComponent<NetworkEvents>();
            if (networkEvents != null)
            {
                networkEvents.OnInput.RemoveListener(OnInput);
            }
        }

        void IBeforeUpdate.BeforeUpdate()
        {
            // This method is called BEFORE ANY FixedUpdateNetwork() and is used to accumulate input from Keyboard/Mouse.
            // Input accumulation is mandatory - this method is called multiple times before new forward FixedUpdateNetwork() - common if rendering speed is faster than Fusion simulation.

            if (HasInputAuthority == false)
                return;

            // Escape action is used for locking/unlocking cursor in game view.
            if (_inputActions.Player.Escape.WasPressedThisFrame())
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            // Accumulate input only if the cursor is locked.
            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            var playerActions = _inputActions.Player;

            var lookValue = playerActions.Look.ReadValue<Vector2>();
            var lookRotationDelta = new Vector2(-lookValue.y, lookValue.x) * LookSensitivity / 60f;
            _lookRotationAccumulator.Accumulate(lookRotationDelta);

            _accumulatedInput.Buttons.Set(EInputButton.Fire, playerActions.Fire.IsPressed());

            _accumulatedInput.MoveDirection = playerActions.Move.ReadValue<Vector2>();

            _accumulatedInput.Buttons.Set(EInputButton.Jump, playerActions.Jump.IsPressed());
            _accumulatedInput.Buttons.Set(EInputButton.Reload, playerActions.Reload.IsPressed());
            _accumulatedInput.Buttons.Set(EInputButton.Pistol, playerActions.Weapon1.IsPressed());
            _accumulatedInput.Buttons.Set(EInputButton.Rifle, playerActions.Weapon2.IsPressed());
            _accumulatedInput.Buttons.Set(EInputButton.Shotgun, playerActions.Weapon3.IsPressed());
            _accumulatedInput.Buttons.Set(EInputButton.Spray, playerActions.Spray.IsPressed());
        }

        private void OnEnable()
        {
            // InputActions class is auto-generated from the InputSystem_Actions asset.
            _inputActions ??= new InputActions();
            _inputActions.Enable();
        }

        private void OnDisable()
        {
            _inputActions.Disable();
        }

        private void OnInput(NetworkRunner runner, NetworkInput networkInput)
        {
            // Mouse movement (delta values) is aligned to engine update.
            // To get perfectly smooth interpolated look, we need to align the mouse input with Fusion ticks.
            _accumulatedInput.LookRotationDelta = _lookRotationAccumulator.ConsumeTickAligned(runner);

            // Fusion polls accumulated input. This callback can be executed multiple times in a row if there is a performance spike.
            networkInput.Set(_accumulatedInput);
        }
    }
}

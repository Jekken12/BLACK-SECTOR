using Fusion;

namespace StrikeZone
{
    public struct FusionFighterInput : INetworkInput
    {
        public float horizontal, vertical, yaw, pitch;
        public int weapon, jump, fire, reload, interact, loadoutRequest, round, flags;

        public static FusionFighterInput Pack(CombatInput input, int round)
        {
            return new FusionFighterInput
            {
                horizontal = input.horizontal, vertical = input.vertical, yaw = input.yaw, pitch = input.pitch,
                weapon = input.weapon, jump = input.jump, fire = input.fire, reload = input.reload, interact = input.interact, loadoutRequest = input.loadoutRequest,
                round = round, flags = (input.sprint ? 1 : 0) | (input.crouch ? 2 : 0) | (input.aiming ? 4 : 0) |
                   (input.trigger ? 8 : 0) | (input.autoReload ? 16 : 0) | (input.ready ? 32 : 0) |
                   (input.rematch ? 64 : 0) | (input.lobby ? 128 : 0) | (input.arenaReady ? 256 : 0) | (input.resultSeen ? 512 : 0)
            };
        }

        public CombatInput Unpack() => new()
        {
            horizontal = horizontal, vertical = vertical, yaw = yaw, pitch = pitch, weapon = weapon,
            jump = jump, fire = fire, reload = reload, interact = interact, loadoutRequest = loadoutRequest,
            sprint = (flags & 1) != 0, crouch = (flags & 2) != 0, aiming = (flags & 4) != 0, trigger = (flags & 8) != 0,
            autoReload = (flags & 16) != 0, ready = (flags & 32) != 0, rematch = (flags & 64) != 0,
            lobby = (flags & 128) != 0, arenaReady = (flags & 256) != 0, resultSeen = (flags & 512) != 0
        };
    }

    public sealed class FusionInputSampler : SimulationBehaviour
    {
        internal FusionSession Session;
        public override void FixedUpdateNetwork()
        {
            if (Runner.IsServer && Runner.IsForward) Session?.CaptureInputs(Runner);
        }
    }
}

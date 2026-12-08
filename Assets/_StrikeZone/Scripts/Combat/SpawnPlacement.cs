using UnityEngine;

namespace StrikeZone
{
    public static class SpawnPlacement
    {
        public const float Height = 1.78f;
        public const float Radius = .31f;
        public const float Skin = .045f;
        public const string MotorLayer = "Player";
        public const int EnvironmentMask = 1 << 0;

        public static bool TryResolve(Vector3 marker, out Vector3 feet)
        {
            feet = default;
            if (!Physics.Raycast(marker + Vector3.up * .55f, Vector3.down, out var floor,
                2.25f, EnvironmentMask, QueryTriggerInteraction.Ignore) || floor.normal.y < .76f)
                return false;

            feet = floor.point + Vector3.up * (Skin + .015f);
            return HasHeadroom(feet, Height);
        }

        public static bool HasHeadroom(Vector3 feet, float height)
        {
            return !Physics.CheckCapsule(feet + Vector3.up * Radius, feet + Vector3.up * (height - Radius),
                Radius - .015f, EnvironmentMask, QueryTriggerInteraction.Ignore);
        }

        public static bool HasGround(Vector3 feet)
        {
            return Physics.SphereCast(feet + Vector3.up * (Radius + .045f), Radius * .76f, Vector3.down,
                out var floor, .24f, EnvironmentMask, QueryTriggerInteraction.Ignore) && floor.normal.y >= .67f;
        }
    }
}

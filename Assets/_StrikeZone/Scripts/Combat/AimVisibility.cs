using UnityEngine;

namespace StrikeZone
{
    public static class AimVisibility
    {
        static readonly int WorldMask = ~LayerMask.GetMask(SpawnPlacement.MotorLayer, "FirstPersonView", "Ignore Raycast");

        public static float Obstruction(Ray ray, float range) =>
            Physics.Raycast(ray, out var hit, range, WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : range;

        public static bool Eligible(ParticipantFrame player) =>
            player.connected && !player.spectator && player.fighter.health > 0 && player.fighter.spawn > 0;

        public static float CapsuleDistance(Ray ray, Vector3 feet, bool crouched)
        {
            float radius = SpawnPlacement.Radius;
            float bottom = radius;
            float top = (crouched ? DuelSimulation.Crouching : SpawnPlacement.Height) - radius;
            Vector3 origin = ray.origin - feet;
            Vector3 direction = ray.direction;
            float distance = Mathf.Min(Sphere(origin - Vector3.up * bottom, direction, radius),
                Sphere(origin - Vector3.up * top, direction, radius));
            float a = direction.x * direction.x + direction.z * direction.z;
            if (a < .00001f) return distance;
            float halfB = origin.x * direction.x + origin.z * direction.z;
            float c = origin.x * origin.x + origin.z * origin.z - radius * radius;
            float discriminant = halfB * halfB - a * c;
            if (discriminant < 0) return distance;
            float near = (-halfB - Mathf.Sqrt(discriminant)) / a;
            float y = origin.y + direction.y * near;
            return near >= 0 && y >= bottom && y <= top ? Mathf.Min(near, distance) : distance;
        }

        static float Sphere(Vector3 origin, Vector3 direction, float radius)
        {
            float halfB = Vector3.Dot(origin, direction);
            float discriminant = halfB * halfB + radius * radius - origin.sqrMagnitude;
            if (discriminant < 0) return float.PositiveInfinity;
            float near = -halfB - Mathf.Sqrt(discriminant);
            return near >= 0 ? near : float.PositiveInfinity;
        }
    }
}

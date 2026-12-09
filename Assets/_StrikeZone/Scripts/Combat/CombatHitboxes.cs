using UnityEngine;

namespace StrikeZone
{
    static class CombatHitboxes
    {
        public static bool TryHit(Ray ray, FighterFrame frame, float elapsed, float maximum,
            out float distance, out Vector3 normal, out HitZone zone)
        {
            distance = maximum;
            normal = default;
            zone = default;
            Vector3 center = frame.position + Vector3.up * .9f - ray.origin;
            float alongRay = Mathf.Clamp(Vector3.Dot(center, ray.direction), 0, maximum);
            if ((center - ray.direction * alongRay).sqrMagnitude > 1.21f) return false;
            var facing = Quaternion.Euler(0, frame.yaw, 0);
            var inverse = Quaternion.Inverse(facing);
            float height = frame.crouch ? .68f : 1f;
            Vector3 origin = inverse * (ray.origin - frame.position);
            Vector3 direction = inverse * ray.direction;
            origin.y /= height;
            direction.y /= height;
            float nearest = maximum;
            Vector3 surface = default;
            HitZone nearestZone = default;
            bool hit = false;

            // These volumes follow the root, shoulders and hips of the existing third-person poses.
            Volume(HitZone.Head, new(0, 1.64f, .01f), new(.15f, .16f, .15f));
            Volume(HitZone.Torso, new(0, 1.20f, 0), new(.255f, .32f, .165f));
            Volume(HitZone.Torso, new(0, .94f, 0), new(.23f, .14f, .16f));
            Limb(HitZone.Arms, new(-.29f, 1.39f, 0), new(.09f, .25f, .095f), -.21f,
                Quaternion.Euler(-70 + frame.pitch * .45f, 0, 12));
            Limb(HitZone.Arms, new(.29f, 1.39f, 0), new(.09f, .25f, .095f), -.21f,
                Quaternion.Euler((frame.reload > 0 ? -37 : -77) + frame.pitch * .6f, 0, -4));
            float stride = Mathf.Sin(elapsed * (frame.sprint ? 15 : 10)) * frame.speed * 5;
            Limb(HitZone.Legs, new(-.15f, .94f, 0), new(.103f, .43f, .14f), -.43f,
                Quaternion.Euler(frame.grounded ? stride : 22, 0, 0));
            Limb(HitZone.Legs, new(.15f, .94f, 0), new(.103f, .43f, .14f), -.43f,
                Quaternion.Euler(frame.grounded ? -stride : -16, 0, 0));

            distance = nearest;
            normal = facing * new Vector3(surface.x, surface.y / height, surface.z).normalized;
            zone = nearestZone;
            return hit;

            void Volume(HitZone candidate, Vector3 center, Vector3 radii) =>
                Intersect(candidate, origin - center, direction, radii, Quaternion.identity);

            void Limb(HitZone candidate, Vector3 joint, Vector3 radii, float offset, Quaternion rotation)
            {
                var local = Quaternion.Inverse(rotation);
                Intersect(candidate, local * (origin - joint) - Vector3.up * offset, local * direction, radii, rotation);
            }

            void Intersect(HitZone candidate, Vector3 from, Vector3 along, Vector3 radii, Quaternion rotation)
            {
                var scale = new Vector3(1 / radii.x, 1 / radii.y, 1 / radii.z);
                Vector3 start = Vector3.Scale(from, scale);
                Vector3 step = Vector3.Scale(along, scale);
                float a = step.sqrMagnitude, halfB = Vector3.Dot(start, step), c = start.sqrMagnitude - 1;
                float discriminant = halfB * halfB - a * c;
                if (discriminant < 0) return;
                float root = Mathf.Sqrt(discriminant);
                float enter = (-halfB - root) / a;
                float contact = enter >= 0 ? enter : (-halfB + root) / a;
                if (contact < 0 || contact >= nearest) return;
                nearest = contact;
                surface = rotation * Vector3.Scale(start + step * contact, scale);
                nearestZone = candidate;
                hit = true;
            }
        }
    }
}

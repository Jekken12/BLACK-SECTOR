using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace StrikeZone
{
    public static class DetailedArena
    {
        public static bool Usable(OperatorVisual art) => art != null && art.factory != null &&
            art.arms != null && art.opponent != null && art.target != null && art.candidates != null && art.candidates.Length >= 2;

        public static OperatorVisual Apply(ArenaLayout layout, OperatorVisual art)
        {
            if (!Usable(art)) return null;

            var retained = new HashSet<GameObject> { layout.playerCamera.gameObject };
            foreach (var pickup in layout.pickupModels) retained.Add(pickup.gameObject);
            var old = layout.transform.Cast<Transform>().Select(item => item.gameObject)
                .Where(item => item.activeSelf && !retained.Contains(item)).ToArray();
            foreach (var item in old) item.SetActive(false);
            var factory = Object.Instantiate(art.factory, layout.transform, false);
            Physics.SyncTransforms();

            var spawns = art.candidates.Where(marker => SpawnPlacement.TryResolve(marker, out _)).ToArray();
            if (spawns.Length < 2 || layout.training && !TryTrainingLane(spawns, out _, out _, out _))
            {
                factory.SetActive(false);
                Object.Destroy(factory);
                foreach (var item in old) item.SetActive(true);
                Physics.SyncTransforms();
                Debug.LogError("Strike Zone: la copia de Deathmatch no proporciona apariciones seguras o un carril de práctica.", layout);
                return null;
            }

            layout.spawns = spawns;
            layout.spawnLookAt = art.inspectionPoint;
            layout.recoveryY = spawns.Min(point => point.y) - 5;
            if (layout.training) PlaceTraining(layout, art.target, spawns);
            else
            {
                var first = spawns[0];
                var farthest = spawns.OrderByDescending(point => (point - first).sqrMagnitude).First();
                layout.spawns = new[] { first, farthest }.Concat(spawns.Where(point => point != first && point != farthest)).ToArray();
                for (int i = 0; i < layout.pickupPositions.Length; i++)
                    layout.pickupPositions[i] = PickupAt(spawns[(i + 1) * spawns.Length / (layout.pickupPositions.Length + 1)]);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = art.ambientSky;
            RenderSettings.ambientEquatorColor = art.ambientEquator;
            RenderSettings.ambientGroundColor = art.ambientGround;
            RenderSettings.skybox = art.skybox;
            if (art.skybox != null) layout.playerCamera.clearFlags = CameraClearFlags.Skybox;
            var cameraData = layout.playerCamera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (cameraData == null) cameraData = layout.playerCamera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            Physics.SyncTransforms();
            return art;
        }

        static Vector3 PickupAt(Vector3 marker)
        {
            return SpawnPlacement.TryResolve(marker, out var feet) ? feet + Vector3.up * .38f : marker + Vector3.up * .38f;
        }

        static void PlaceTraining(ArenaLayout layout, GameObject model, Vector3[] spawns)
        {
            TryTrainingLane(spawns, out var start, out var direction, out float range);
            layout.spawns = new[] { start }.Concat(spawns.Where(point => point != start)).ToArray();
            layout.spawnLookAt = start + direction * range;
            layout.targets = new Transform[4];
            layout.targetIndicators = new Renderer[4];
            layout.targetTravel = new Vector3[4];
            var side = Vector3.Cross(Vector3.up, direction);
            for (int i = 0; i < layout.targets.Length; i++)
            {
                float offset = Mathf.Lerp(range * .3f,range * .85f,i / 3f);
                var linePoint = start + direction * offset;
                var candidate = linePoint + side * (i % 2 == 0 ? -.72f : .72f);
                if (!SpawnPlacement.TryResolve(candidate,out var feet))
                {
                    candidate = linePoint;
                    if (!SpawnPlacement.TryResolve(candidate,out feet)) feet = linePoint;
                }
                var target = Object.Instantiate(model, layout.transform, false);
                target.name = $"Blanco {i + 1} · {offset:0} m";
                target.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(-direction));
                layout.targets[i] = target.transform;
                layout.targetIndicators[i] = target.GetComponent<Renderer>();
                if (i >= 2 && SpawnPlacement.TryResolve(candidate + side * .5f,out _) &&
                    SpawnPlacement.TryResolve(candidate - side * .5f,out _))
                    layout.targetTravel[i] = side * .5f;
            }
            for (int i = 0; i < layout.pickupPositions.Length; i++)
            {
                var candidate = start - direction * .75f + side * (i - 2) * .65f;
                layout.pickupPositions[i] = PickupAt(SpawnPlacement.TryResolve(candidate,out _) ? candidate : start + direction * (i + 1) * .35f);
            }
        }

        static bool TryTrainingLane(Vector3[] spawns, out Vector3 start, out Vector3 direction, out float range)
        {
            start = direction = default;
            range = 0;
            foreach (var point in spawns)
            for (int segment = 0; segment < 16; segment++)
            {
                var forward = Quaternion.Euler(0, segment * 22.5f, 0) * Vector3.forward;
                float clear = 22;
                for (int height = 1; height <= 2; height++)
                {
                    if (Physics.SphereCast(point + Vector3.up * (height * .65f), .17f, forward, out var wall,
                        clear, SpawnPlacement.EnvironmentMask, QueryTriggerInteraction.Ignore))
                        clear = wall.distance;
                }
                for (float distance = 3; distance < clear; distance += 1)
                    if (!SpawnPlacement.TryResolve(point + forward * distance,out _)) { clear = distance; break; }
                if (clear <= range) continue;
                range = clear;
                start = point;
                direction = forward;
            }
            return range >= 8;
        }
    }
}

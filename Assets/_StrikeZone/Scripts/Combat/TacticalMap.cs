using System;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StrikeZone
{
    public sealed class TacticalMap : IDisposable
    {
        public Bounds Bounds { get; }
        public Texture2D Floor { get; }
        public Vector3[] Supplies { get; }

        public TacticalMap(ArenaLayout arena)
        {
            Bounds = BoundsFor(arena);
            Supplies = arena.pickupPositions;
            var size = Fit(new Vector2(112,112));
            int width = Mathf.Max(1,Mathf.RoundToInt(size.x));
            int height = Mathf.Max(1,Mathf.RoundToInt(size.y));
            var levels = arena.spawns.Select(point => Mathf.Round(point.y * 2) * .5f).Distinct().OrderBy(y => y).ToArray();
            var cells = new byte[width * height];
            Physics.SyncTransforms();
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                float worldX = Mathf.Lerp(Bounds.min.x,Bounds.max.x,(x + .5f) / width);
                float worldZ = Mathf.Lerp(Bounds.min.z,Bounds.max.z,(z + .5f) / height);
                for (int level = 0; level < levels.Length; level++)
                {
                    if (!SpawnPlacement.TryResolve(new Vector3(worldX,levels[level],worldZ),out var feet)) continue;
                    cells[z * width + x] = feet.y <= levels[0] + 1.25f ? (byte)1 : (byte)2;
                    break;
                }
            }
            var colors = new Color32[cells.Length];
            var voidColor = new Color32(12,20,23,255);
            var ground = new Color32(47,63,66,255);
            var raised = new Color32(69,89,94,255);
            var edge = new Color32(91,113,117,255);
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                int i = z * width + x;
                bool IsBoundary() => x == 0 || x == width - 1 || z == 0 || z == height - 1 ||
                    cells[i - 1] == 0 || cells[i + 1] == 0 || cells[i - width] == 0 || cells[i + width] == 0;
                colors[i] = cells[i] == 0 ? voidColor : IsBoundary() ? edge : cells[i] == 1 ? ground : raised;
            }
            Floor = new Texture2D(width,height,TextureFormat.RGBA32,false)
            {
                name = "Plano táctico",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Floor.SetPixels32(colors);
            Floor.Apply(false,true);
        }

        public static Bounds BoundsFor(ArenaLayout arena)
        {
            var bounds = new Bounds(arena.spawnLookAt,Vector3.zero);
            foreach (var spawn in arena.spawns) bounds.Encapsulate(spawn);
            foreach (var supply in arena.pickupPositions) bounds.Encapsulate(supply);
            bounds.Expand(new Vector3(12,20,12));
            return bounds;
        }

        public Vector2 Fit(Vector2 area)
        {
            float scale = Mathf.Min(area.x / Bounds.size.x, area.y / Bounds.size.z);
            return new Vector2(Bounds.size.x,Bounds.size.z) * scale;
        }

        public Vector2 Project(Vector3 world) => new(Mathf.InverseLerp(Bounds.min.x,Bounds.max.x,world.x),
            Mathf.InverseLerp(Bounds.min.z,Bounds.max.z,world.z));

        public static bool ShowPlayer(DuelFrame frame, int slot, int localSlot, bool spectator)
        {
            if (!spectator && slot != localSlot) return false;
            var player = frame.players[slot];
            return player.connected && !player.spectator && !player.practiceTarget && player.fighter.spawn > 0;
        }

        public void Dispose() => Object.Destroy(Floor);
    }
}

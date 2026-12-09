using System;
using UnityEngine;

namespace StrikeZone
{
    public static class OperatorPalette
    {
        static readonly Color32[] Colors =
        {
            new(82, 143, 255, 255), new(248, 76, 87, 255), new(107, 215, 70, 255), new(252, 218, 60, 255),
            new(255, 144, 52, 255), new(191, 111, 255, 255), new(55, 219, 229, 255), new(236, 240, 247, 255)
        };
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        // Slot 8 is used only when slot 0 belongs to the spectator.
        public static Color ForSlot(int slot) => slot >= 0 ? Colors[slot % Colors.Length] : Color.white;

        public static string Alias(DuelFrame state, int slot) => $"P{slot + 1:00} · {state.players[slot].name}";

        public static void Apply(AnimatedRig rig, int slot)
        {
            var color = ForSlot(slot);
            var properties = new MaterialPropertyBlock();
            foreach (var renderer in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int index = 0; index < materials.Length; index++)
                {
                    var material = materials[index];
                    if (material == null || !material.HasProperty(BaseColor)) continue;
                    bool upper = material.name.StartsWith("Man_Cloth_Up", StringComparison.Ordinal);
                    bool lower = material.name.StartsWith("Man_Cloth_Down", StringComparison.Ordinal);
                    if (!upper && !lower) continue;
                    renderer.GetPropertyBlock(properties, index);
                    properties.SetColor(BaseColor, upper ? color : Color.Lerp(Color.white, color, .55f));
                    // The original jacket albedo is near black. Keep its normal and surface maps for fabric detail.
                    if (upper && material.HasProperty(BaseMap)) properties.SetTexture(BaseMap, Texture2D.whiteTexture);
                    renderer.SetPropertyBlock(properties, index);
                }
            }
        }
    }
}

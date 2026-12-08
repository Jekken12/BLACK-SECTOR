using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StrikeZone.Editor
{
    [InitializeOnLoad]
    internal static class InternalArtPreview
    {
        static InternalArtPreview()
        {
            StrikeZoneGame.InternalArtPreview = layout =>
            {
                var visual = Load();
                WarmWeaponVariants(visual);
                return DetailedArena.Apply(layout,visual);
            };
            StrikeZoneGame.InternalArtAvailable = () => DetailedArena.Usable(Load());
            StrikeZoneInterface.InternalAudio = Load;
            StrikeZoneInterface.EditorWallpaper = () => AssetDatabase.LoadAssetAtPath<Texture2D>(BlackSectorBuild.Wallpaper);
            StrikeZoneInterface.EditorFont = () => AssetDatabase.LoadAssetAtPath<Font>(BlackSectorBuild.BrandFont);
        }

        static readonly HashSet<Material> Compiled = new();

        static void WarmWeaponVariants(OperatorVisual visual)
        {
            if (visual == null || visual.arms == null) return;
            foreach (var renderer in visual.arms.GetComponentsInChildren<Renderer>(true))
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null || !Compiled.Add(material)) continue;
                int pass = material.FindPass("ForwardLit");
                if (pass < 0 && material.passCount > 0) pass = 0;
                if (pass >= 0 && !ShaderUtil.IsPassCompiled(material,pass)) ShaderUtil.CompilePass(material,pass,true);
            }
        }

        static OperatorVisual Load() => AssetDatabase.LoadAssetAtPath<OperatorVisual>(InternalArtBake.Asset);
    }
}

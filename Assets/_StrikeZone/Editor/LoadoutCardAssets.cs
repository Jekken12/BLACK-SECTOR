using System;
using UnityEditor;
using UnityEngine;

namespace StrikeZone.Editor
{
    internal static class LoadoutCardAssets
    {
        static readonly string[] Sources = { "M4.png", "escopeta.png" };
        internal static string SourcePath(int index) => "Assets/_StrikeZone/Art/UI/" + Sources[index];

        internal static void Validate()
        {
            var catalog = Resources.Load<LoadoutCardArt>(LoadoutCardArt.ResourcePath);
            if (catalog == null || catalog.images == null || catalog.images.Length != LoadoutCatalog.Count)
                throw new InvalidOperationException("Falta el catálogo PNG de equipamiento en Resources.");
            for (int i = 0; i < Sources.Length; i++)
            {
                string path = SourcePath(i);
                var image = catalog.images[i];
                if (image.texture == null || AssetDatabase.GetAssetPath(image.texture) != path ||
                    image.uv.width <= 0 || image.uv.height <= 0 || image.uv.xMin < 0 || image.uv.yMin < 0 ||
                    image.uv.xMax > 1.0001f || image.uv.yMax > 1.0001f)
                    throw new InvalidOperationException("Revisa la referencia PNG y su encuadre: " + path);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer ||
                    !importer.DoesSourceTextureHaveAlpha() || !importer.alphaIsTransparency || importer.mipmapEnabled ||
                    importer.npotScale != TextureImporterNPOTScale.None)
                    throw new InvalidOperationException("Revisa la importación alfa y la proporción de " + path);
            }
        }

        internal static void ValidatePacked(string[] paths)
        {
            for (int i = 0; i < Sources.Length; i++)
                if (Array.IndexOf(paths, SourcePath(i)) < 0)
                    throw new InvalidOperationException("Falta el PNG de equipamiento en el jugador: " + SourcePath(i));
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Fusion;
using Fusion.Photon.Realtime;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace StrikeZone.Editor
{
    public static class BlackSectorBuild
    {
        public const string Wallpaper = "Assets/_StrikeZone/Art/UI/MenuBackground.png";
        public const string BrandFont = "Assets/Fonts/FontData/Barlow-Bold.ttf";
        internal const string StagingRoot = "Assets/_StrikeZone/BlackSectorBuildStaging";
        const string DistributionArt = "Assets/ExternalAssets/BlackSector/OperatorVisual.asset";
        const string DistributionWallpaper = "Assets/ExternalAssets/BlackSector/MenuBackground.png";
        const string Rights = "Docs/ReleaseAssetApprovals.md";

        [MenuItem("Tools/Strike Zone/Validate Photon")]
        public static void ValidatePhoton()
        {
            var settings = PhotonAppSettings.Global;
            if (settings == null || !Guid.TryParse(settings.AppSettings.AppIdFusion,out _))
                throw new InvalidOperationException("El campo App Id Fusion falta o su formato no es válido.");
            if (!NetworkProjectConfig.Global.AssembliesToWeave.Contains("StrikeZone.Runtime"))
                throw new InvalidOperationException("Falta StrikeZone.Runtime en Assemblies To Weave de Fusion.");
            Debug.Log("BLACK SECTOR: configuración local de Fusion válida. SDK " + typeof(NetworkRunner).Assembly.GetName().Version +
                ". La conectividad se comprueba al crear una sala online.");
        }

        internal static void ConfigureWallpaper()
        {
            ConfigureTexture(Wallpaper);
            if (File.Exists(DistributionWallpaper)) ConfigureTexture(DistributionWallpaper);
        }

        static void ConfigureTexture(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                throw new InvalidOperationException("No se encontró MenuBackground.png en la ruta configurada.");
            if (importer.mipmapEnabled || importer.textureType != TextureImporterType.Default || importer.maxTextureSize < 3840 ||
                !importer.sRGBTexture || importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.mipmapEnabled = false;
                importer.sRGBTexture = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureType = TextureImporterType.Default;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }
        }

        [MenuItem("Tools/Strike Zone/Build Development Windows")]
        public static void BuildDevelopment() => Build(false);

        [MenuItem("Tools/Strike Zone/Build Distribution Windows")]
        public static void BuildDistribution() => Build(true);

        static void Build(bool distribute)
        {
            var source = distribute ? DistributionArt : InternalArtBake.Asset;
            var wallpaper = distribute ? DistributionWallpaper : Wallpaper;
            if (distribute)
            {
                if (!File.Exists(Rights) || string.IsNullOrWhiteSpace(File.ReadAllText(Rights)) || !File.Exists(wallpaper) || !File.Exists(source))
                    throw new InvalidOperationException("Distribución pendiente de los permisos del wallpaper y de un conjunto de arte autorizado.");
                var dependencies = AssetDatabase.GetDependencies(new[] { source, wallpaper },true);
                var restricted = dependencies.Where(Restricted).ToArray();
                if (restricted.Length > 0)
                    throw new InvalidOperationException("El arte distribuible mantiene dependencias internas: " + string.Join(", ",restricted));
            }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ProjectSetup.Setup();
            ValidatePhoton();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            var visual = AssetDatabase.LoadAssetAtPath<OperatorVisual>(source);
            WeaponAudioDiagnostics.Validate(visual);
            if (!DetailedArena.Usable(visual)) throw new InvalidOperationException("Faltan la fábrica, el operador, los brazos o los blancos.");
            if (AssetDatabase.IsValidFolder(StagingRoot))
                throw new InvalidOperationException("Existe una preparación anterior. Revisa " + StagingRoot + " antes de recompilar.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Falta Windows Build Support x86-64.");

            AssetDatabase.CreateFolder("Assets/_StrikeZone","BlackSectorBuildStaging");
            string output = distribute ? "Builds/Windows/BlackSector" : $"Builds/Development/BlackSector-v{PlayerSettings.bundleVersion}";
            try
            {
                string resources = StagingRoot + "/Resources";
                AssetDatabase.CreateFolder(StagingRoot,"Resources");
                AssetDatabase.CreateFolder(resources,"BlackSector");
                Stage(source,wallpaper,resources + "/BlackSector",distribute);
                Directory.CreateDirectory(output);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                    target = BuildTarget.StandaloneWindows64,
                    locationPathName = output + "/BlackSector.exe",
                    options = BuildOptions.StrictMode | BuildOptions.DetailedBuildReport | (distribute ? BuildOptions.None : BuildOptions.Development)
                });
                if (report.summary.result != BuildResult.Succeeded || !File.Exists(output + "/BlackSector.exe"))
                    throw new InvalidOperationException($"Build incompleto ({report.summary.result}, {report.summary.totalErrors} errores).");
                var packed = report.packedAssets.SelectMany(asset => asset.contents).Select(asset => asset.sourceAssetPath)
                    .Where(path => !string.IsNullOrEmpty(path)).Distinct().OrderBy(path => path).ToArray();
                Directory.CreateDirectory("Logs");
                File.WriteAllLines(distribute ? "Logs/BlackSector-DistributionAssets.txt" : "Logs/BlackSector-DevelopmentAssets.txt",packed);
                LoadoutCardAssets.ValidatePacked(packed);
                WeaponAudioDiagnostics.ValidatePacked(packed,
                    AssetDatabase.LoadAssetAtPath<OperatorVisual>(resources + "/BlackSector/OperatorVisual.asset"));
                if (!distribute && visual.healthSupplyMesh != null && !packed.Contains(AssetDatabase.GetAssetPath(visual.healthSupplyMesh)))
                    throw new InvalidOperationException("El build interno no incluyó la malla del botiquín.");
                if (distribute && packed.Any(Restricted))
                    throw new InvalidOperationException("La auditoría final detectó recursos internos. La carpeta generada requiere revisión.");
                string notice = "Docs/ASSET_LICENSES.md";
                if (File.Exists(notice)) File.Copy(notice,output + "/Asset-Licenses.md",true);
                if (distribute)
                {
                    const string zip = "Builds/Exhibition/BlackSector_Game.zip";
                    Directory.CreateDirectory(Path.GetDirectoryName(zip));
                    string pending = zip + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        ZipFile.CreateFromDirectory(output,pending,System.IO.Compression.CompressionLevel.Optimal,true);
                        if (File.Exists(zip)) File.Replace(pending,zip,null);
                        else File.Move(pending,zip);
                    }
                    finally { if (File.Exists(pending)) File.Delete(pending); }
                    Debug.Log("BLACK SECTOR: ZIP en " + zip);
                }
                Debug.Log("BLACK SECTOR: build en " + output + "/BlackSector.exe");
            }
            finally { AssetDatabase.DeleteAsset(StagingRoot); }
        }

        static bool Restricted(string path) =>
            (path.StartsWith("Assets/3rdParty/",StringComparison.Ordinal) && !path.StartsWith("Assets/3rdParty/TextMesh Pro/",StringComparison.Ordinal)) ||
            path.StartsWith(InternalArtBake.Folder + "/",StringComparison.Ordinal) ||
            path.StartsWith("Assets/Scenes/Deathmatch",StringComparison.Ordinal) ||
            path.StartsWith("Assets/Models/",StringComparison.Ordinal) ||
            path.StartsWith("Assets/Animations/",StringComparison.Ordinal) ||
            path.StartsWith("Assets/Prefabs/",StringComparison.Ordinal) || path == Wallpaper;

        static void Stage(string source, string wallpaper, string destination, bool distribute)
        {
            var map = new Dictionary<string,string>();
            Copy(source,"OperatorVisual.asset");
            Copy(wallpaper,"MenuBackground.png");
            const string fontLicense = "Assets/Fonts/FontData/Barlow-OFL.txt";
            if (File.Exists(BrandFont) && (!distribute || File.Exists(fontLicense)))
            {
                Copy(BrandFont,"Barlow-Bold.ttf");
                if (File.Exists(fontLicense)) Copy(fontLicense,"Barlow-OFL.txt");
            }
            if (distribute)
            {
                File.WriteAllText(destination + "/Distribution.txt","approved-release");
                AssetDatabase.ImportAsset(destination + "/Distribution.txt");
            }
            foreach (string dependency in AssetDatabase.GetDependencies(source,true))
            {
                if (dependency != source && dependency.StartsWith(InternalArtBake.Folder + "/",StringComparison.Ordinal))
                    Copy(dependency,Path.GetFileName(dependency));
            }
            foreach (string path in map.Values)
            {
                if (path.EndsWith(".prefab",StringComparison.Ordinal))
                {
                    var prefab = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        foreach (var component in prefab.GetComponentsInChildren<Component>(true))
                            if (component != null) Remap(component);
                        PrefabUtility.SaveAsPrefabAsset(prefab,path);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(prefab); }
                }
                else if (path.EndsWith(".asset",StringComparison.Ordinal) || path.EndsWith(".mat",StringComparison.Ordinal))
                    foreach (var instance in AssetDatabase.LoadAllAssetsAtPath(path)) Remap(instance);
            }
            AssetDatabase.SaveAssets();
            string[] stale = AssetDatabase.GetDependencies(destination + "/OperatorVisual.asset",true)
                .Where(path => path.StartsWith(InternalArtBake.Folder + "/",StringComparison.Ordinal)).ToArray();
            if (stale.Length != 0) throw new InvalidOperationException("Faltan referencias en la copia de build: " + string.Join(", ",stale));

            void Copy(string original, string filename)
            {
                string path = destination + "/" + filename;
                if (!AssetDatabase.CopyAsset(original,path)) throw new IOException("No se pudo preparar " + original);
                map.Add(original,path);
            }

            void Remap(Object component)
            {
                var serialized = new SerializedObject(component);
                var entry = serialized.GetIterator();
                bool changed = false;
                while (entry.Next(true))
                {
                    if (entry.propertyType != SerializedPropertyType.ObjectReference || entry.objectReferenceValue == null) continue;
                    if (!map.TryGetValue(AssetDatabase.GetAssetPath(entry.objectReferenceValue),out string newPath)) continue;
                    var sourceObject = entry.objectReferenceValue;
                    var copy = AssetDatabase.LoadAllAssetsAtPath(newPath)
                        .FirstOrDefault(instance => instance.GetType() == sourceObject.GetType() && instance.name == sourceObject.name);
                    copy ??= AssetDatabase.LoadAssetAtPath(newPath,sourceObject.GetType());
                    if (copy == null) continue;
                    entry.objectReferenceValue = copy;
                    changed = true;
                }
                if (changed) serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    sealed class BlackSectorBuildGuard : BuildPlayerProcessor
    {
        public override void PrepareForBuild(BuildPlayerContext context)
        {
            var options = context.BuildPlayerOptions;
            if (options.target != BuildTarget.StandaloneWindows64 ||
                (options.options & BuildOptions.IncludeTestAssemblies) != 0) return;

            const string boot = "Assets/_StrikeZone/Scenes/" + StrikeZoneGame.BootScene + ".unity";
            bool includesBoot = options.scenes is { Length: > 0 }
                ? options.scenes.Contains(boot)
                : SceneManager.GetActiveScene().path == boot;
            if (!includesBoot) return;

            var visual = AssetDatabase.LoadAssetAtPath<OperatorVisual>(
                BlackSectorBuild.StagingRoot + "/Resources/BlackSector/OperatorVisual.asset");
            if (!DetailedArena.Usable(visual))
                throw new BuildFailedException("Falta el recurso que define el perfil de red de BLACK SECTOR. " +
                    "Usa Tools > Strike Zone > Build Development Windows o el flujo autorizado Build Distribution Windows.");
        }
    }
}

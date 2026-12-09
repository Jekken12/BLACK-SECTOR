using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StrikeZone.Editor
{
    public static class ProjectSetup
    {
        const string Root = "Assets/_StrikeZone";
        const string Product = LegacyData.Product;
        static readonly string[] SceneNames = { StrikeZoneGame.BootScene, StrikeZoneGame.ArenaScene, StrikeZoneGame.TrainingScene };
        static string ScenePath(string name) => $"{Root}/Scenes/{name}.unity";

        [MenuItem("Tools/Strike Zone/Setup Project")]
        public static void Setup()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = SceneManager.GetActiveScene().path;
            EnsureFolder(Root + "/Materials");
            EnsureFolder(Root + "/Prefabs");
            EnsureFolder(Root + "/ScriptableObjects");
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(Root + "/Art/Icons");
            var weaponSpecs = CreateWeapons();
            var bootPrefab = CreateBootPrefab(weaponSpecs);
            CreateBootScene(bootPrefab, weaponSpecs);
            BlackSectorBuild.ConfigureWallpaper();
            foreach (string arena in SceneNames.Skip(1))
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath(arena)) == null)
                    throw new FileNotFoundException("Falta una escena de BLACK SECTOR: " + ScenePath(arena));
            ConfigureLayers();
            InternalArtBake.Prepare();
            PlayerSettings.productName = Product;
            PlayerSettings.companyName = "StrikeZone";
            PlayerSettings.bundleVersion = "1.2.3";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            var icon = CreateIcon("BlackSector", -1).texture;
            var iconCount = PlayerSettings.GetIconSizes(UnityEditor.Build.NamedBuildTarget.Standalone, IconKind.Application).Length;
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Standalone, Enumerable.Repeat(icon, iconCount).ToArray(), IconKind.Application);
            var current = EditorBuildSettings.scenes;
            EditorBuildSettings.scenes = SceneNames.Select(name => new EditorBuildSettingsScene(ScenePath(name), true))
                .Concat(current.Where(scene => AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path) != null && !SceneNames.Any(name => scene.path == ScenePath(name)))
                    .Select(scene => new EditorBuildSettingsScene(scene.path, false))).ToArray();
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(previous) && File.Exists(previous)) EditorSceneManager.OpenScene(previous);
            else EditorSceneManager.OpenScene(ScenePath(StrikeZoneGame.BootScene));
            Validate();
        }

        [MenuItem("Tools/Strike Zone/Validate Project")]
        public static void Validate()
        {
            if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null)
                throw new InvalidOperationException("El proyecto debe tener URP configurado.");
            string[] configured = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (!configured.SequenceEqual(SceneNames.Select(ScenePath)))
                throw new InvalidOperationException("Ejecuta Setup Project para configurar las escenas de Strike Zone.");
            foreach (string name in SceneNames)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath(name)) == null)
                    throw new FileNotFoundException("Escena requerida: " + ScenePath(name));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Boot.prefab")?.GetComponent<StrikeZoneGame>();
            if (prefab == null || prefab.weapons == null || prefab.weapons.Length != WeaponSpec.Count || prefab.weapons.Any(weapon => weapon == null))
                throw new InvalidOperationException("Faltan las referencias de armas del prefab Boot.");
            if (AssetDatabase.GetDependencies(ScenePath(StrikeZoneGame.BootScene), false).Contains(AssetDatabase.GetAssetPath(prefab)))
                throw new InvalidOperationException("Boot aún enlaza el prefab inicial. Ejecuta Setup Project para reparar la instancia.");
            var dependencies = AssetDatabase.GetDependencies(configured, true);
            var restricted = dependencies.Where(path => path.StartsWith("Assets/3rdParty/", StringComparison.Ordinal) ||
                path.StartsWith("Assets/Photon/", StringComparison.Ordinal) || path.StartsWith("Assets/Models/", StringComparison.Ordinal) ||
                path.StartsWith("Assets/Animations/", StringComparison.Ordinal) || path.StartsWith("Assets/Prefabs/", StringComparison.Ordinal) ||
                path.StartsWith(InternalArtBake.Folder + "/", StringComparison.Ordinal)).ToArray();
            if (restricted.Length != 0)
                throw new InvalidOperationException("Las escenas referencian recursos del ejemplo: " + string.Join(", ", restricted));
            int motorLayer = LayerMask.NameToLayer(SpawnPlacement.MotorLayer);
            if (motorLayer < 0 || Physics.GetIgnoreLayerCollision(motorLayer, 0))
                throw new InvalidOperationException("La capa Player debe colisionar con Default.");
            LoadoutCardAssets.Validate();
            if (Resources.Load<AudioClip>("Exhibition/FinalCombatMenu") == null)
                throw new InvalidOperationException("Falta la pista de menú.");
            var internalArt = AssetDatabase.LoadAssetAtPath<OperatorVisual>(InternalArtBake.Asset);
            WeaponAudioDiagnostics.Validate(internalArt);
            Debug.Log("Strike Zone: configuración, catálogo de combate y dependencias de escenas verificados.");
        }

        [MenuItem("Tools/Strike Zone/Build Windows")]
        public static void BuildWindows() => BlackSectorBuild.BuildDevelopment();

        public static void SetupAndBuild()
        {
            Setup();
            BuildWindows();
        }

        [MenuItem("Tools/Strike Zone/Open Arena")]
        public static void OpenArena()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/{StrikeZoneGame.ArenaScene}.prefab") == null) Setup();
            EditorSceneManager.OpenScene(ScenePath(StrikeZoneGame.ArenaScene));
        }

        [MenuItem("Tools/Strike Zone/Run Tests")]
        public static void RunTests()
        {
            var api = ScriptableObject.CreateInstance<UnityEditor.TestTools.TestRunner.Api.TestRunnerApi>();
            api.Execute(new UnityEditor.TestTools.TestRunner.Api.ExecutionSettings(
                new UnityEditor.TestTools.TestRunner.Api.Filter
                {
                    assemblyNames = new[] { "StrikeZone.EditModeTests" },
                    testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.EditMode
                },
                new UnityEditor.TestTools.TestRunner.Api.Filter
                {
                    assemblyNames = new[] { "StrikeZone.PlayModeTests" },
                    testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.PlayMode
                }));
        }

        static void ConfigureLayers()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == "FirstPersonView") return;
            for (int i = 8; i < layers.arraySize; i++)
            {
                var entry = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(entry.stringValue)) continue;
                entry.stringValue = "FirstPersonView";
                settings.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
            throw new InvalidOperationException("No hay una capa disponible para FirstPersonView.");
        }

        static WeaponSpec[] CreateWeapons()
        {
            string[] ids = { "Pistol", "Rifle", "Shotgun" };
            var weapons = new WeaponSpec[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                string path = Root + "/ScriptableObjects/" + ids[i] + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<WeaponSpec>(path);
                if (existing != null)
                {
                    if (existing.icon == null || existing.icon.name != ids[i] + "-BlackSector")
                    {
                        existing.icon = CreateIcon(ids[i] + "-BlackSector", i);
                        EditorUtility.SetDirty(existing);
                    }
                    weapons[i] = existing;
                    continue;
                }
                var weapon = WeaponSpec.Create(i);
                weapon.name = ids[i];
                weapon.icon = CreateIcon(ids[i] + "-BlackSector", i);
                AssetDatabase.CreateAsset(weapon, path);
                weapons[i] = weapon;
            }
            return weapons;
        }

        static Sprite CreateIcon(string id, int weapon)
        {
            string path = Root + "/Art/Icons/" + id + ".png";
            if (!File.Exists(path))
            {
                const int width = 128;
                var texture = new Texture2D(width,width,TextureFormat.RGBA32,false);
                var orange = new Color32(120,223,56,255);
                var ink = new Color32(13,20,28,255);
                for (int y = 0; y < width; y++)
                for (int x = 0; x < width; x++)
                {
                    bool center = x >= 26 && x <= 101 && y >= 26 && y <= 101;
                    bool mark = x >= 53 && x <= 74 || y >= 53 && y <= 74;
                    bool gun = (x > 23 && x < 85 + weapon * 9 && y > 64 && y < 81) ||
                        (x > 33 && x < 49 && y > 36 && y <= 64) ||
                        (weapon == 1 && x > 55 && x < 67 && y > 42 && y < 68);
                    texture.SetPixel(x,y,weapon < 0 ? (!center || mark ? orange : ink) : (gun ? orange : Color.clear));
                }
                texture.Apply();
                File.WriteAllBytes(path,texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static GameObject CreateBootPrefab(WeaponSpec[] weapons)
        {
            const string path = Root + "/Prefabs/Boot.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                var game = existing.GetComponent<StrikeZoneGame>();
                if (game.weapons == null || !game.weapons.SequenceEqual(weapons))
                {
                    game.weapons = weapons;
                    EditorUtility.SetDirty(game);
                }
                return existing;
            }
            var root = new GameObject("Strike Zone");
            root.AddComponent<StrikeZoneGame>().weapons = weapons;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root,path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static void CreateBootScene(GameObject prefab, WeaponSpec[] weapons)
        {
            var path = ScenePath(StrikeZoneGame.BootScene);
            if (File.Exists(path))
            {
                var existing = EditorSceneManager.OpenScene(path);
                foreach (var root in existing.GetRootGameObjects())
                {
                    var game = root.GetComponent<StrikeZoneGame>();
                    if (game == null) continue;
                    bool isTemplate = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == AssetDatabase.GetAssetPath(prefab);
                    if (isTemplate) PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    if (!isTemplate && game.weapons != null && game.weapons.SequenceEqual(weapons)) continue;
                    game.weapons = weapons;
                    EditorSceneManager.MarkSceneDirty(existing);
                    EditorSceneManager.SaveScene(existing);
                }
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boot = UnityEngine.Object.Instantiate(prefab);
            boot.name = prefab.name;
            SceneManager.MoveGameObjectToScene(boot,scene);
            EditorSceneManager.SaveScene(scene,path);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0,path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
        }
    }
}

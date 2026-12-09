using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace StrikeZone.Editor
{
    internal static class InternalArtBake
    {
        internal const string Folder = "Assets/_StrikeZone/Editor/InternalArt";
        internal const string Asset = Folder + "/OperatorVisual.asset";
        const string OriginalScene = "Assets/Scenes/Deathmatch.unity";
        const string VisualScene = Folder + "/Deathmatch_Visuals.unity";
        static readonly string[] Weapons = { "Pistol", "Rifle", "Shotgun" };

        internal static void Prepare()
        {
            var cached = AssetDatabase.LoadAssetAtPath<OperatorVisual>(Asset);
            if (cached != null && cached.factory != null && cached.arms != null && cached.opponent != null && cached.target != null)
            {
                if (cached.healthSupplyMesh == null) SetSupplyArt(cached);
                return;
            }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_StrikeZone/Editor", "InternalArt");
            var data = cached != null ? cached : ScriptableObject.CreateInstance<OperatorVisual>();
            if (cached == null) AssetDatabase.CreateAsset(data, Asset);
            CaptureFactory(data);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            CaptureOperators(data);
            data.target = BuildTarget();
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Settings/AudioMixer.mixer");
            data.effects = mixer?.FindMatchingGroups("Effects").FirstOrDefault();
            data.ambienceGroup = data.effects;
            data.interfaceGroup = mixer?.FindMatchingGroups("UI").FirstOrDefault();
            data.musicGroup = mixer?.FindMatchingGroups("Music").FirstOrDefault();
            data.step = FindClip("footstep_concrete_run_11");
            data.jump = FindClip("voice_male_b_effort_jump_03");
            data.impact = FindClip("bullet_impact_concrete_brick_03");
            data.characterImpact = FindClip("bullet_impact_body_flesh_02");
            data.menuClick = FindClip("ui_button_simple_click_05");
            data.pickup = FindClip("pickup");
            SetSupplyArt(data);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log("Strike Zone: arte de Simple FPS preparado para desarrollo interno en Play Mode.");
        }

        static void SetSupplyArt(OperatorVisual visual)
        {
            const string medkitPath = "Assets/3rdParty/Cybernetic Walrus/Factory Interior/Prefabs/Medkit_01_Prefab_01.prefab";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(medkitPath);
            var model = source?.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(mesh => mesh.name == "Medkit_01_LOD0");
            if (model == null || !model.TryGetComponent<MeshRenderer>(out var renderer)) return;
            visual.healthSupplyMesh = model.sharedMesh;
            visual.healthSupplyMaterials = renderer.sharedMaterials;
            EditorUtility.SetDirty(visual);
            AssetDatabase.SaveAssetIfDirty(visual);
        }

        static void CaptureFactory(OperatorVisual data)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(VisualScene) == null && !AssetDatabase.CopyAsset(OriginalScene, VisualScene))
                throw new InvalidOperationException("No se pudo copiar Deathmatch.");
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(VisualScene, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var roots = scene.GetRootGameObjects();
                var originalSpawns = roots.SelectMany(root => root.GetComponentsInChildren<SimpleFPS.SpawnPoint>(true))
                    .Select(spawn => spawn.transform.position).ToArray();
                if (originalSpawns.Length > 1) data.candidates = originalSpawns;
                data.ambientSky = RenderSettings.ambientSkyColor;
                data.ambientEquator = RenderSettings.ambientEquatorColor;
                data.ambientGround = RenderSettings.ambientGroundColor;
                data.skybox = RenderSettings.skybox;
                var ambient = roots.FirstOrDefault(root => root.name == "AmbientSound");
                if (ambient != null) data.ambience = Clip(ambient.GetComponentInChildren<AudioSource>());
                var world = roots.FirstOrDefault(root => root.name == "Fábrica · arte visual");
                if (world == null)
                {
                    world = new GameObject("Fábrica · arte visual");
                    foreach (var volume in roots.Where(root => !KeepWorldRoot(root)).SelectMany(root => root.GetComponentsInChildren<Volume>(true)))
                    {
                        if (!volume.isGlobal || volume.sharedProfile == null) continue;
                        var stage = new GameObject(volume.name);
                        stage.transform.SetParent(world.transform, false);
                        var visualVolume = stage.AddComponent<Volume>();
                        visualVolume.isGlobal = true;
                        visualVolume.sharedProfile = volume.sharedProfile;
                        visualVolume.priority = volume.priority;
                        visualVolume.weight = volume.weight;
                    }
                    foreach (var root in roots)
                    {
                        if (KeepWorldRoot(root))
                        {
                            Unpack(root);
                            root.transform.SetParent(world.transform, true);
                        }
                        else Object.DestroyImmediate(root);
                    }
                }
                if (world.transform.childCount < 3 || data.candidates == null || data.candidates.Length < 2)
                    throw new InvalidOperationException("La copia visual no contiene fábrica, contenedores y apariciones.");
                Strip(world, true);
                var colliders = world.GetComponentsInChildren<Collider>(false).Where(collider => collider.enabled && !collider.isTrigger).ToArray();
                if (colliders.Length == 0) throw new InvalidOperationException("La fábrica copiada carece de colisiones.");
                var bounds = colliders[0].bounds;
                foreach (var collider in colliders) bounds.Encapsulate(collider.bounds);
                data.inspectionPoint = data.candidates.Aggregate(Vector3.zero, (sum, point) => sum + point) / data.candidates.Length + Vector3.up;
                if (!bounds.Contains(data.inspectionPoint)) data.inspectionPoint = bounds.center;
                data.factory = Save(world, "Factory");
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static bool KeepWorldRoot(GameObject root) => root.name is "Factory" or "Containers" or "Props" or "Lighting";

        static void CaptureOperators(OperatorVisual data)
        {
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var player = SpawnPrefab("Assets/Prefabs/Player.prefab", preview).GetComponent<SimpleFPS.Player>();
                if (player == null || player.Weapons == null) throw new InvalidOperationException("No se encontró el rig de Simple FPS.");
                var sourceWeapons = Weapons.Select(name => SpawnPrefab("Assets/Prefabs/Weapons/" + name + ".prefab", preview)
                    .GetComponent<SimpleFPS.Weapon>()).ToArray();
                if (sourceWeapons.Any(weapon => weapon == null)) throw new InvalidOperationException("Falta un arma de Simple FPS.");
                data.shots = sourceWeapons.Select(weapon => Clip(weapon.FireSound)).ToArray();
                data.reloads = sourceWeapons.Select(weapon => Clip(weapon.ReloadingSound)).ToArray();
                data.empty = sourceWeapons.Select(weapon => Clip(weapon.EmptyClipSound)).ToArray();
                data.switchWeapon = Clip(player.Weapons.SwitchSound);
                data.arms = ExportRig(player, sourceWeapons, true, preview);
                data.opponent = ExportRig(player, sourceWeapons, false, preview);
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        static GameObject ExportRig(SimpleFPS.Player player, SimpleFPS.Weapon[] originals, bool first, Scene scene)
        {
            var source = first ? player.FirstPersonRoot : player.ThirdPersonRoot;
            var setup = first ? player.Weapons.FirstPersonSetup : player.Weapons.ThirdPersonSetup;
            string name = first ? "FirstPersonArms" : "Opponent";
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            var clone = Object.Instantiate(source, root.transform, false);
            clone.name = source.name;
            clone.SetActive(true);
            var origin = first ? player.CameraHandle : player.transform;
            clone.transform.SetLocalPositionAndRotation(origin.InverseTransformPoint(source.transform.position),
                Quaternion.Inverse(origin.rotation) * source.transform.rotation);
            Unpack(root);
            var animator = Relative(setup.Animator.transform).GetComponent<Animator>();
            var handle = Relative(setup.WeaponHandle);
            var hand = setup.LeftHandSnap != null ? Relative(setup.LeftHandSnap.transform) : null;
            if (animator == null || handle == null) throw new InvalidOperationException("La jerarquía del rig no coincide.");
            var carried = new GameObject[originals.Length];
            var weaponAnimators = new Animator[originals.Length];
            var leftGrips = new Transform[originals.Length];
            var muzzles = new Transform[originals.Length];
            for (int i = 0; i < originals.Length; i++)
            {
                var weapon = Object.Instantiate(originals[i].gameObject, handle, false).GetComponent<SimpleFPS.Weapon>();
                var pivot = first ? weapon.FirstPersonPivot : weapon.ThirdPersonPivot;
                weapon.transform.SetLocalPositionAndRotation(pivot.localRotation * pivot.localPosition, pivot.localRotation);
                carried[i] = weapon.gameObject;
                weaponAnimators[i] = weapon.WeaponAnimator;
                leftGrips[i] = weapon.LeftHandHandle;
                muzzles[i] = weapon.MuzzleTransform;
                carried[i].SetActive(i == 0);
            }
            Unpack(root);
            Strip(root, false);
            foreach (var controller in root.GetComponentsInChildren<Animator>(true))
            {
                controller.applyRootMotion = false;
                controller.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            if (first) foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            var rig = root.AddComponent<AnimatedRig>();
            rig.firstPerson = first;
            rig.animator = animator;
            rig.carried = carried;
            rig.weaponAnimators = weaponAnimators;
            rig.leftGrips = leftGrips;
            rig.muzzles = muzzles;
            rig.hands = originals.Select(weapon => weapon.HandsAnimatorController).ToArray();
            rig.hand = hand;
            return Save(root, name);

            Transform Relative(Transform original)
            {
                if (!original.IsChildOf(source.transform) && original != source.transform)
                    throw new InvalidOperationException("El controlador original no pertenece al rig de " + name);
                string path = AnimationUtility.CalculateTransformPath(original, source.transform);
                return string.IsNullOrEmpty(path) ? clone.transform : clone.transform.Find(path);
            }
        }

        static void Unpack(GameObject root)
        {
            foreach (var item in root.GetComponentsInChildren<Transform>(true))
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(item.gameObject))
                    PrefabUtility.UnpackPrefabInstance(item.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        static void Strip(GameObject root, bool world)
        {
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(node.gameObject);
            foreach (var component in root.GetComponentsInChildren<Component>(true).Reverse())
            {
                if (component == null || component is Transform || component is MeshFilter || component is Renderer ||
                    world && (component is Collider || component is Light || component is ReflectionProbe || component is Volume ||
                        component is LightProbeGroup || component is UnityEngine.Rendering.Universal.DecalProjector ||
                        component is UnityEngine.Rendering.Universal.UniversalAdditionalLightData) ||
                    !world && component is Animator)
                    continue;
                Object.DestroyImmediate(component);
            }
            if (world) foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                if (!collider.isTrigger) collider.gameObject.layer = 0;
        }

        static GameObject SpawnPrefab(string path, Scene scene) =>
            (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);

        static GameObject Save(GameObject root, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + name + ".prefab", out bool success);
            if (!success || prefab == null) throw new InvalidOperationException("No se guardó el prefab " + name);
            return prefab;
        }

        static AudioClip Clip(AudioSource source) => source == null ? null : source.clip ?? source.resource as AudioClip;

        static AudioClip FindClip(string name)
        {
            var path = AssetDatabase.FindAssets(name + " t:AudioClip", new[] { "Assets/3rdParty" })
                .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            return path == null ? null : AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static GameObject BuildTarget() => InternalTrainingTarget.Build(Folder);
    }
}

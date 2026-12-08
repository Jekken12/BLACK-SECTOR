using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StrikeZone.Tests
{
    public sealed class StableExhibitionTests
    {
        [TestCase(-1, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 0)]
        [TestCase(1, 1)]
        public void SavedLoadoutResolvesToAnActiveClass(int stored, int expected)
        {
            const string key = "sz.loadout";
            bool existed = PlayerPrefs.HasKey(key);
            int previous = PlayerPrefs.GetInt(key);
            try
            {
                PlayerPrefs.SetInt(key, stored);
                Assert.That(new GameOptions().loadout, Is.EqualTo(expected));
                Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo(expected));
            }
            finally
            {
                if (existed) PlayerPrefs.SetInt(key, previous);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void BootAndOperatorUseThreeOriginalWeaponReferences()
        {
            var art = AssetDatabase.LoadAssetAtPath<OperatorVisual>(
                "Assets/_StrikeZone/Editor/InternalArt/OperatorVisual.asset");
            var boot = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_StrikeZone/Prefabs/Boot.prefab");
            var specs = boot.GetComponent<StrikeZoneGame>().weapons;
            Assert.That(specs.Length, Is.EqualTo(3));
            Assert.That(art.arms.GetComponent<AnimatedRig>().carried.Length, Is.EqualTo(3));
            Assert.That(art.opponent.GetComponent<AnimatedRig>().carried.Length, Is.EqualTo(3));
            string[] fireGuids =
            {
                "ada807241eefef54681c5e9f2e838300",
                "8f04b3ff514c3254898fc3754113a032",
                "91a5e612c16fffc4a890c03753f68e2f"
            };
            string[] prefabNames = { "Pistol", "Rifle", "Shotgun" };
            var audio = new WeaponAudio(specs, art);
            for (int id = 0; id < specs.Length; id++)
            {
                var fire = audio.Clip(id, WeaponSound.Fire);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/" + prefabNames[id] + ".prefab");
                var weapon = System.Array.Find(prefab.GetComponents<MonoBehaviour>(),
                    component => component != null && component.GetType().FullName == "SimpleFPS.Weapon");
                Assert.That(weapon, Is.Not.Null);
                var source = (AudioSource)new SerializedObject(weapon).FindProperty("FireSound").objectReferenceValue;
                Assert.That(fire, Is.Not.Null);
                Assert.That(fire, Is.SameAs(source.clip != null ? source.clip : source.resource as AudioClip));
                Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(fire)), Is.EqualTo(fireGuids[id]));
                Assert.That(audio.Clip(id, WeaponSound.Reload), Is.SameAs(art.reloads[id]).And.Not.Null);
                Assert.That(audio.Clip(id, WeaponSound.Empty), Is.SameAs(art.empty[id]).And.Not.Null);
                Assert.That(audio.Clip(id, WeaponSound.Equip), Is.SameAs(art.switchWeapon).And.Not.Null);
            }

            var scene = EditorSceneManager.OpenPreviewScene("Assets/_StrikeZone/Scenes/Boot.unity");
            try
            {
                var root = System.Array.Find(scene.GetRootGameObjects(), item => item.GetComponent<StrikeZoneGame>() != null);
                Assert.That(root.GetComponent<StrikeZoneGame>().weapons, Is.EqualTo(specs));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void LoadoutCardsUseOnlyTheTwoSuppliedImages()
        {
            var catalog = Resources.Load<LoadoutCardArt>(LoadoutCardArt.ResourcePath);
            Assert.That(catalog.images.Length, Is.EqualTo(2));
            string[] files = { "M4.png", "escopeta.png" };
            for (int id = 0; id < files.Length; id++)
            {
                var image = catalog.images[id];
                var path = "Assets/_StrikeZone/Art/UI/" + files[id];
                Assert.That(image.texture, Is.SameAs(AssetDatabase.LoadAssetAtPath<Texture2D>(path)));
                Assert.That(image.uv.width, Is.GreaterThan(.8f));
                Assert.That(((TextureImporter)AssetImporter.GetAtPath(path)).DoesSourceTextureHaveAlpha(), Is.True);
            }
            Assert.That(Resources.Load<GameObject>("FinalPolish/Smg-View"), Is.Null);
            Assert.That(Resources.Load<GameObject>("FinalPolish/Sniper-View"), Is.Null);
            Assert.That(Resources.Load<GameObject>("FinalPolish/Knife-View"), Is.Null);
        }
    }
}

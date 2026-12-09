using UnityEngine;

namespace StrikeZone
{
    public sealed class GameOptions
    {
        public float master, effects, music, ui, ambience, sensitivity, fov, sway, crosshair;
        public bool invert, bob, autoReload, fullscreen, vsync, shadows;
        public int resolution, quality, cap, shadowQuality;
        public float brightness, exposure;
        public bool bloom, postProcessing, reducedMotion, trainingMusic, blood, minimap;
        public int loadout { get; private set; }
        public static readonly Vector2Int[] Sizes = { new(1280,720), new(1366,768), new(1600,900), new(1920,1080) };
        public static readonly int[] Caps = { 60, 120, 144, 0 };

        public ControlBindings Controls { get; } = new();

        public GameOptions() => Load();

        public void Load()
        {
            master = Volume("master", .8f); effects = Volume("effects", .85f); music = Mathf.Clamp01(Read("music", .65f));
            ui = Read("ui", .40f); ambience = Read("ambience", .20f);
            sensitivity = Read("sensitivity", .18f); fov = Read("fov", 78); sway = Read("sway", .55f); crosshair = Read("crosshair", 1);
            invert = Toggle("invert", false); bob = Toggle("bob", true); autoReload = Toggle("autoReload", true);
            fullscreen = Toggle("fullscreen", false); vsync = Toggle("vsync", false); shadows = Toggle("shadows", true);
            resolution = Mathf.Clamp(PlayerPrefs.GetInt("sz.resolution", 0), 0, Sizes.Length - 1);
            quality = Mathf.Clamp(PlayerPrefs.GetInt("sz.quality", QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
            brightness = Mathf.Clamp(Read("brightness", .08f), -.10f, .30f);
            exposure = Mathf.Clamp(Read("exposure", .22f), -.75f, 1);
            shadowQuality = Mathf.Clamp(PlayerPrefs.GetInt("sz.shadowQuality",1),0,2);
            bloom = Toggle("bloom", false); postProcessing = Toggle("postProcessing", true);
            reducedMotion = Toggle("reducedMotion", false);
            trainingMusic = Toggle("trainingMusic",false);
            blood = Toggle("blood",false);
            minimap = Toggle("minimap",true);
            int savedLoadout = PlayerPrefs.GetInt("sz.loadout", 0);
            loadout = LoadoutCatalog.Normalize(savedLoadout);
            if (savedLoadout != loadout)
            {
                PlayerPrefs.SetInt("sz.loadout", loadout);
                PlayerPrefs.Save();
            }
            cap = Mathf.Clamp(PlayerPrefs.GetInt("sz.cap", 0), 0, Caps.Length - 1);
        }

        public void Reset()
        {
            foreach (string key in new[] { "master", "effects", "music", "ui", "ambience", "sensitivity", "fov", "sway",
                "crosshair", "invert", "bob", "autoReload", "fullscreen", "vsync", "shadows", "resolution", "quality", "cap", "brightness", "exposure", "bloom", "postProcessing", "reducedMotion", "shadowQuality", "trainingMusic", "blood", "minimap" })
                PlayerPrefs.DeleteKey("sz." + key);
            Controls.Reset();
            Load();
            Apply(true);
            PlayerPrefs.Save();
        }

        public void Save()
        {
            Write("master", master); Write("effects", effects); Write("music", music); Write("ui", ui); Write("ambience", ambience);
            Write("sensitivity", sensitivity); Write("fov", fov); Write("sway", sway); Write("crosshair", crosshair);
            Write("invert", invert); Write("bob", bob); Write("autoReload", autoReload); Write("fullscreen", fullscreen);
            Write("vsync", vsync); Write("shadows", shadows);
            Write("brightness", brightness); Write("exposure", exposure); Write("bloom", bloom);
            Write("postProcessing", postProcessing); Write("reducedMotion", reducedMotion);
            Write("trainingMusic",trainingMusic);
            Write("blood",blood);
            Write("minimap",minimap);
            PlayerPrefs.SetInt("sz.resolution", resolution);
            PlayerPrefs.SetInt("sz.quality", quality);
            PlayerPrefs.SetInt("sz.cap", cap);
            PlayerPrefs.SetInt("sz.shadowQuality",shadowQuality);
            Apply(true);
            PlayerPrefs.Save();
        }

        public void SaveLoadout(int selection)
        {
            if (!LoadoutCatalog.Valid(selection)) return;
            loadout = selection;
            PlayerPrefs.SetInt("sz.loadout", selection);
            PlayerPrefs.Save();
        }

        public void Apply(bool changeScreen)
        {
            if (QualitySettings.GetQualityLevel() != quality) QualitySettings.SetQualityLevel(quality, true);
            QualitySettings.vSyncCount = vsync ? 1 : 0;
            Application.targetFrameRate = Caps[cap] == 0 ? -1 : Caps[cap];
            AudioListener.volume = master;
            if (changeScreen && !Application.isEditor)
            {
                var size = Sizes[resolution];
                Screen.SetResolution(size.x, size.y, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            }
        }

        static float Volume(string key, float fallback)
        {
            float value = Read(key, fallback);
            return float.IsFinite(value) ? Mathf.Clamp01(value) : fallback;
        }

        static float Read(string key, float fallback) => PlayerPrefs.GetFloat("sz." + key, fallback);
        static bool Toggle(string key, bool fallback) => PlayerPrefs.GetInt("sz." + key, fallback ? 1 : 0) != 0;
        static void Write(string key, float value) => PlayerPrefs.SetFloat("sz." + key, value);
        static void Write(string key, bool value) => PlayerPrefs.SetInt("sz." + key, value ? 1 : 0);
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StrikeZone
{
    public sealed class ArenaLighting
    {
        readonly UniversalAdditionalCameraData camera;
        readonly VolumeProfile profile;
        readonly ColorAdjustments grading;
        readonly Bloom bloom;
        readonly Color initialSky, initialMid, initialFloor;

        public ArenaLighting(Camera gameCamera)
        {
            camera = gameCamera.GetUniversalAdditionalCameraData();
            var settings = new GameObject("Exposición de BLACK SECTOR");
            settings.transform.SetParent(gameCamera.transform,false);
            var volume = settings.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10000;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            grading = profile.Add<ColorAdjustments>();
            bloom = profile.Add<Bloom>();
            initialSky = RenderSettings.ambientSkyColor;
            initialMid = RenderSettings.ambientEquatorColor;
            initialFloor = RenderSettings.ambientGroundColor;
        }

        public void Apply(GameOptions options)
        {
            camera.renderPostProcessing = options.postProcessing;
            grading.postExposure.Override(Mathf.Clamp(options.exposure,-.75f,1));
            bloom.intensity.Override(options.bloom ? .13f : 0);
            bloom.threshold.Override(1.2f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Lift(initialSky,.24f,options.brightness);
            RenderSettings.ambientEquatorColor = Lift(initialMid,.20f,options.brightness);
            RenderSettings.ambientGroundColor = Lift(initialFloor,.16f,options.brightness);
        }

        static Color Lift(Color source, float minimum, float lift)
        {
            return new Color(Mathf.Clamp01(Mathf.Max(minimum,source.r) + lift),
                Mathf.Clamp01(Mathf.Max(minimum,source.g) + lift),
                Mathf.Clamp01(Mathf.Max(minimum,source.b) + lift),1);
        }

        public void Dispose() => Object.Destroy(profile);
    }
}

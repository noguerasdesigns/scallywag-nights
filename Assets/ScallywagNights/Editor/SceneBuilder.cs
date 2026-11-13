// Builds Scenes/Miami2099.unity: night lighting (moon, gradient night sky, fog, bloom, fixed exposure),
// the game bootstrap and build settings. Clear skies, no weather — the established New Miami 2099 look.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.EditorTools
{
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/ScallywagNights/Scenes/Miami2099.unity";
        const string ProfilePath = "Assets/ScallywagNights/Generated/NightVolume.asset";

        [MenuItem("Scallywag Nights/Setup/Build Scene")]
        public static string Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var moonGo = new GameObject("Moon");
            var moon = moonGo.AddComponent<Light>(); moon.type = LightType.Directional;
            moonGo.transform.rotation = Quaternion.Euler(38, -132, 0);
            moon.lightUnit = LightUnit.Lux; moon.intensity = 6f; moon.useColorTemperature = true; moon.colorTemperature = 9500; moon.color = new Color(0.8f, 0.85f, 1f);
            moon.shadows = LightShadows.Soft;
            var hd = moonGo.AddComponent<HDAdditionalLightData>();

            // Sky-glow fill from the opposite side, so walls facing away from the moon are not black.
            var fillGo = new GameObject("City Glow"); var fill = fillGo.AddComponent<Light>(); fill.type = LightType.Directional;
            fillGo.transform.rotation = Quaternion.Euler(55, 60, 0); fill.lightUnit = LightUnit.Lux; fill.intensity = 2.6f; fill.color = new Color(0.75f, 0.5f, 0.85f); fill.shadows = LightShadows.None;
            fillGo.AddComponent<HDAdditionalLightData>();

            var volGo = new GameObject("Night Volume");
            var vol = volGo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10; vol.sharedProfile = Profile();

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = 0.08f; cam.farClipPlane = 4000; cam.fieldOfView = 62;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<HDAdditionalCameraData>();
            camGo.transform.position = new Vector3(2922, 40, -164);

            new GameObject("Game").AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.runInBackground = true;
            PlayerSettings.productName = "Scallywag Nights"; PlayerSettings.companyName = "Nogueras Designs";
            return "scene ok " + ScenePath;
        }

        static VolumeProfile Profile()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, ProfilePath);
            T Add<T>() where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }

            var env = Add<VisualEnvironment>();
            env.skyType.Override((int)SkyType.Gradient);
            env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            var sky = Add<GradientSky>();
            sky.top.Override(new Color(0.03f, 0.025f, 0.08f));
            sky.middle.Override(new Color(0.26f, 0.13f, 0.30f));     // the original's purple-magenta city glow at the horizon
            sky.bottom.Override(new Color(0.08f, 0.06f, 0.10f));
            sky.gradientDiffusion.Override(2.2f);
            sky.skyIntensityMode.Override(SkyIntensityMode.Exposure);
            sky.exposure.Override(2.6f);
            var exp = Add<Exposure>();
            exp.mode.Override(ExposureMode.Fixed);
            exp.fixedExposure.Override(0.1f);
            var fog = Add<Fog>();
            fog.enabled.Override(true);
            fog.meanFreePath.Override(420f);
            fog.baseHeight.Override(0f); fog.maximumHeight.Override(260f);
            fog.colorMode.Override(FogColorMode.ConstantColor);
            fog.color.Override(new Color(0.17f, 0.13f, 0.21f));
            var bloom = Add<Bloom>(); bloom.intensity.Override(0.18f); bloom.scatter.Override(0.65f);
            var tone = Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            var ssr = Add<ScreenSpaceReflection>(); ssr.enabled.Override(true);
            var mb = Add<MotionBlur>(); mb.intensity.Override(0f);
            var vig = Add<Vignette>(); vig.intensity.Override(0.22f);
            var grain = Add<FilmGrain>(); grain.intensity.Override(0.12f);
            var ca = Add<ColorAdjustments>(); ca.contrast.Override(8f); ca.saturation.Override(-6f);
            var ao = Add<ScreenSpaceAmbientOcclusion>(); ao.intensity.Override(0.6f);
            EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
            return p;
        }

        [MenuItem("Scallywag Nights/Setup/Run All")]
        public static string RunAll()
        {
            var a = CityMaterialBuilder.Build();
            var b = CharacterBuilder.Build();
            var c = Build();
            return a + "\n" + c + "\n" + b;
        }
    }
}

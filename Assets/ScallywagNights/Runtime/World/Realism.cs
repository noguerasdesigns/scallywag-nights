// Physically motivated night atmosphere layered over the authored grade (MiamiNoir, priority 30):
//   * volumetric fog: humid Miami air that every streetlight, neon sign and headlight scatters into (halos, cones)
//   * aerial haze: distant towers fade into the night instead of standing out razor sharp
//   * screen-space reflections from rough-wet surfaces (the authored threshold only reflected mirror-smooth ones)
//   * contact shadows and micro-shadowing so people, kerbs and props sit on the ground
//   * bloom only from things that are actually bright, a touch of lens character
// Options ▸ "Realistic lighting" switches it off for slower machines.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal sealed class Realism : MonoBehaviour
    {
        const string Setting = "realismGrade";
        internal static bool Enabled { get => PlayerPrefs.GetInt(Setting, 1) != 0; set => PlayerPrefs.SetInt(Setting, value ? 1 : 0); }

        Volume volume; VolumeProfile profile; Fog fog;

        void Awake()
        {
            volume = gameObject.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 40; volume.weight = 0;
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); volume.sharedProfile = profile;

            fog = profile.Add<Fog>();
            fog.enabled.Override(true);
            fog.meanFreePath.Override(150f);                 // ~ a humid night: 1 km towers read as silhouettes, streets stay clear
            fog.baseHeight.Override(-5f); fog.maximumHeight.Override(140f);
            fog.colorMode.Override(FogColorMode.SkyColor);
            fog.tint.Override(new Color(.85f, .82f, 1.05f));
            fog.mipFogNear.Override(0); fog.mipFogFar.Override(900); fog.mipFogMaxMip.Override(.6f);
            fog.enableVolumetricFog.Override(true);
            fog.albedo.Override(new Color(.82f, .80f, .88f));
            fog.anisotropy.Override(.62f);                    // forward scattering: halos round lamps, glow down the street
            fog.depthExtent.Override(110f);
            fog.globalLightProbeDimmer.Override(.55f);
            fog.multipleScatteringIntensity.Override(.35f);
            fog.denoisingMode.Override(FogDenoisingMode.Both);

            var ssr = profile.Add<ScreenSpaceReflection>();
            ssr.enabled.Override(true);
            // minSmoothness / smoothnessFadeStart are plain properties over private parameters: set them, then mark them overridden
            ssr.minSmoothness = .48f; ssr.smoothnessFadeStart = .58f;
            foreach (var f in new[] { "m_MinSmoothness", "m_SmoothnessFadeStart" })
                if (typeof(ScreenSpaceReflection).GetField(f, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(ssr) is VolumeParameter vp) vp.overrideState = true;
            ssr.reflectSky.Override(true);

            var contact = profile.Add<ContactShadows>();
            contact.enable.Override(true); contact.length.Override(.35f); contact.opacity.Override(.9f); contact.maxDistance.Override(60f); contact.fadeDistance.Override(10f);
            var micro = profile.Add<MicroShadowing>(); micro.enable.Override(true); micro.opacity.Override(.75f);

            var ao = profile.Add<ScreenSpaceAmbientOcclusion>();
            ao.intensity.Override(1.05f); ao.radius.Override(1.4f); ao.directLightingStrength.Override(.25f);

            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(.9f); bloom.intensity.Override(.32f); bloom.scatter.Override(.72f);

            var grain = profile.Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(.12f); grain.response.Override(.85f);
            var ca = profile.Add<ChromaticAberration>(); ca.intensity.Override(.045f);
            var vig = profile.Add<Vignette>(); vig.intensity.Override(.24f); vig.smoothness.Override(.45f); vig.roundness.Override(1f);
            var tone = profile.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            var white = profile.Add<WhiteBalance>(); white.temperature.Override(-6f); white.tint.Override(3f);   // sodium + neon city: slightly cool overall, warm lamps stay warm
        }

        void LateUpdate()
        {
            bool want = Enabled && !Underwater.SeaDwellerCityManager.Away && !SecureSites.SecureSiteManager.Inside && !SecureSites.UndergroundTransit.Inside;
            volume.weight = Mathf.MoveTowards(volume.weight, want ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            // up in the sky (flying, the Skydeck) the haze thins so the skyline still reads
            var cam = Camera.main;
            if (cam && fog != null)
            {
                float height = Mathf.InverseLerp(40f, 400f, cam.transform.position.y);
                float night = WorldTimeManager.NightWeight;
                fog.meanFreePath.value = Mathf.Lerp(Mathf.Lerp(1250f, 2800f, height),
                    Mathf.Lerp(150f, 420f, height), night);
                fog.tint.value = Color.Lerp(new Color(.96f, .99f, 1f), new Color(.85f, .82f, 1.05f), night);
            }
        }

        void OnDestroy()
        {
            if (volume) volume.sharedProfile = null;
            if (!profile) return;
            foreach (var c in profile.components) Destroy(c);
            Destroy(profile);
        }
    }
}

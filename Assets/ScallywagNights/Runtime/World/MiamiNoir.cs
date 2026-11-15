using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // Scene-local HDRP override. The authored profile and surface materials stay untouched.
    internal sealed class MiamiNoir : MonoBehaviour
    {
        const string Setting = "miamiNoirGrade";
        internal static bool Enabled
        {
            get => PlayerPrefs.GetInt(Setting, 1) != 0;
            set => PlayerPrefs.SetInt(Setting, value ? 1 : 0);
        }

        Volume volume;
        VolumeProfile profile;

        void Awake()
        {
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 30;
            volume.weight = 0;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            var color = profile.Add<ColorAdjustments>();
            color.contrast.Override(17f);
            color.saturation.Override(-9f);
            var tones = profile.Add<ShadowsMidtonesHighlights>();
            tones.shadows.Override(new Vector4(.86f, .94f, 1.14f, 0));
            tones.midtones.Override(new Vector4(.99f, 1f, 1.025f, 0));
            tones.highlights.Override(new Vector4(1.09f, 1.02f, .9f, 0));
        }

        void LateUpdate()
        {
            bool requested = Enabled && !Underwater.SeaDwellerCityManager.Away && !SecureSites.SecureSiteManager.Inside;
            volume.weight = Mathf.MoveTowards(volume.weight, requested ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        }

        void OnDestroy()
        {
            if (volume) volume.sharedProfile = null;
            if (!profile) return;
            foreach (var component in profile.components) Destroy(component);
            Destroy(profile);
        }
    }
}

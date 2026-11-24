using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal sealed class WorldTimeManager : MonoBehaviour
    {
        const double Radians = Math.PI / 180;
        const double Latitude = 25.765717 * Radians;
        const double Longitude = -80.219525;
        static readonly TimeZoneInfo Eastern = MiamiZone();
        static WorldTimeManager instance;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        static DateTimeOffset? overrideUtc;
        public static string SetTestTime(string isoTimestamp)
        {
            overrideUtc = string.IsNullOrWhiteSpace(isoTimestamp) ? null : DateTimeOffset.Parse(
                isoTimestamp, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal).ToUniversalTime();
            if (instance) instance.Refresh();
            return ClockLabel;
        }
#endif

        internal static DateTimeOffset UtcNow =>
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            overrideUtc ??
#endif
            DateTimeOffset.UtcNow;

        internal static DateTimeOffset MiamiNow => TimeZoneInfo.ConvertTime(UtcNow, Eastern);
        internal static float NightWeight { get; private set; } = 1;
        internal static float TrafficShare { get; private set; } = 1;
        internal static string Phase { get; private set; } = "Night";
        internal static string ClockLabel
        {
            get
            {
                var miami = MiamiNow;
                var zone = Eastern.IsDaylightSavingTime(miami) ? "EDT" : "EST";
                return miami.ToString("h:mm tt", CultureInfo.InvariantCulture) + " " + zone
                    + miami.ToString("  ·  MMM d", CultureInfo.InvariantCulture) + ", 2099  ·  " + Phase;
            }
        }

        Light sun, moon, cityGlow;
        GradientSky sky;
        Exposure exposure;
        VolumeProfile runtimeProfile;
        float nextRefresh;
        float moonLux, glowLux;
        Color nightTop, nightMiddle, nightBottom;
        float nightExposure, nightSkyExposure;

        static TimeZoneInfo MiamiZone()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("America/New_York"); }
            catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time"); }
        }

        void Start()
        {
            instance = this;
            moon = GameObject.Find("Moon")?.GetComponent<Light>();
            cityGlow = GameObject.Find("City Glow")?.GetComponent<Light>();
            moonLux = moon ? moon.intensity : 0;
            glowLux = cityGlow ? cityGlow.intensity : 0;
            var source = GameObject.Find("Night Volume")?.GetComponent<Volume>();
            if (source)
            {
                runtimeProfile = source.profile;
                if (runtimeProfile.TryGet(out sky))
                {
                    nightTop = sky.top.value;
                    nightMiddle = sky.middle.value;
                    nightBottom = sky.bottom.value;
                    nightSkyExposure = sky.exposure.value;
                }
                if (runtimeProfile.TryGet(out exposure)) nightExposure = exposure.fixedExposure.value;
            }
            sun = new GameObject("Miami Sun").AddComponent<Light>();
            sun.transform.SetParent(transform);
            sun.type = LightType.Directional;
            sun.lightUnit = LightUnit.Lux;
            sun.shadows = LightShadows.Soft;
            sun.useColorTemperature = true;
            if (!sun.GetComponent<HDAdditionalLightData>()) sun.gameObject.AddComponent<HDAdditionalLightData>();
            Refresh();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        void OnApplicationFocus(bool focused) { if (focused && sun) Refresh(); }
        void OnApplicationPause(bool paused) { if (!paused && sun) Refresh(); }

        void Update()
        {
            if (Time.unscaledTime >= nextRefresh) Refresh();
        }

        void Refresh()
        {
            nextRefresh = Time.unscaledTime + 1f;
            var utc = UtcNow;
            var local = TimeZoneInfo.ConvertTime(utc, Eastern);
            Vector3 direction = SunDirection(utc);
            float altitude = Mathf.Asin(direction.y) * Mathf.Rad2Deg;
            float daylight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-6, 12, altitude));
            float direct = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.83f, 24, altitude));
            NightWeight = 1 - daylight;
            bool weekday = local.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
            TrafficShare = local.Hour < 5 ? .45f : weekday && (local.Hour is >= 7 and < 10 or >= 16 and < 19)
                ? 1f : .78f;
            bool rising = direction.x > 0;
            Phase = altitude < -6 ? "Night" : altitude < -.83f ? (rising ? "Dawn" : "Twilight")
                : altitude < 1 ? (rising ? "Sunrise" : "Sunset") : altitude < 7 ? "Golden hour"
                : local.Hour < 11 ? "Morning" : local.Hour < 14 ? "Midday" : "Afternoon";

            if (!sun) return;
            sun.transform.rotation = Quaternion.LookRotation(-direction);
            sun.enabled = direct > 0;
            sun.intensity = direct * 85000;
            sun.colorTemperature = Mathf.Lerp(2300, 6100, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 30, altitude)));
            if (moon) moon.intensity = moonLux * NightWeight;
            if (cityGlow) cityGlow.intensity = glowLux * NightWeight;
            if (exposure) exposure.fixedExposure.Override(Mathf.Lerp(nightExposure, 13.3f,
                Mathf.Log(1 + direct * 1200, 2) / Mathf.Log(1201, 2)));
            if (!sky) return;
            float warmth = daylight * (1 - Mathf.InverseLerp(1, 16, altitude));
            sky.top.Override(Color.Lerp(nightTop, new Color(.16f, .42f, .78f), daylight));
            sky.middle.Override(Color.Lerp(Color.Lerp(nightMiddle, new Color(.64f, .79f, .91f), daylight),
                new Color(.98f, .43f, .23f), warmth));
            sky.bottom.Override(Color.Lerp(nightBottom, new Color(.28f, .42f, .5f), daylight));
            sky.exposure.Override(Mathf.Lerp(nightSkyExposure, 12f, daylight));
        }

        // NOAA fractional-year approximation. World axes are X east, Z north.
        internal static Vector3 SunDirection(DateTimeOffset time)
        {
            var utc = time.UtcDateTime;
            double gamma = 2 * Math.PI / (DateTime.IsLeapYear(utc.Year) ? 366 : 365)
                * (utc.DayOfYear - 1 + (utc.TimeOfDay.TotalHours - 12) / 24);
            double equation = 229.18 * (.000075 + .001868 * Math.Cos(gamma) - .032077 * Math.Sin(gamma)
                - .014615 * Math.Cos(2 * gamma) - .040849 * Math.Sin(2 * gamma));
            double declination = .006918 - .399912 * Math.Cos(gamma) + .070257 * Math.Sin(gamma)
                - .006758 * Math.Cos(2 * gamma) + .000907 * Math.Sin(2 * gamma)
                - .002697 * Math.Cos(3 * gamma) + .00148 * Math.Sin(3 * gamma);
            double hour = (utc.TimeOfDay.TotalMinutes + equation + 4 * Longitude - 720) / 4 * Radians;
            double cosDeclination = Math.Cos(declination);
            return new Vector3((float)(-cosDeclination * Math.Sin(hour)),
                (float)(Math.Sin(Latitude) * Math.Sin(declination) + Math.Cos(Latitude) * cosDeclination * Math.Cos(hour)),
                (float)(Math.Cos(Latitude) * Math.Sin(declination) - Math.Sin(Latitude) * cosDeclination * Math.Cos(hour)));
        }
    }
}

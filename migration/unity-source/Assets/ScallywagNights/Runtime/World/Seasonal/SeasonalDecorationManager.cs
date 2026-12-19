// Seasonal decorations on a real-world calendar. Each season is a date window in US Eastern time, checked every year
// whatever the in-game date: when the window opens the decorations appear, and when it closes the room goes back to
// exactly how it was (the decorations are one extra object; nothing in the room is changed).
//
// Christmas: December 1 00:00 ET through January 7 23:59 ET. From January 8 00:00 the office is back to normal.
// Checked on start and every 30 seconds of play (real time, so a pause or slow motion does not delay it).
using System;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal sealed class SeasonalDecorationManager : MonoBehaviour
    {
        [Serializable]
        internal sealed class Season
        {
            public string name = "Christmas";
            [Tooltip("First day shown (Eastern time), from 00:00")] public int startMonth = 12, startDay = 1;
            [Tooltip("Last day shown (Eastern time), until 23:59:59")] public int endMonth = 1, endDay = 7;
            internal Func<Transform, GameObject> build;   // builds the decorations under the room (once, the first time they are needed)
            internal GameObject root;

            // true when the Eastern-time date falls in the window (the window may wrap over New Year)
            internal bool Covers(DateTime et)
            {
                int d = et.Month * 100 + et.Day, a = startMonth * 100 + startDay, b = endMonth * 100 + endDay;
                return a <= b ? d >= a && d <= b : d >= a || d <= b;
            }
        }

        [Tooltip("Seconds of real time between calendar checks")] public float checkInterval = 30f;
        public Season[] seasons;
        /// Testing override: -1 follows the calendar, 0 forces every season off, 1 forces Christmas on.
        internal static int Force = -1;
        internal static SeasonalDecorationManager Office { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Force = -1; Office = null; }

        float nextCheck;

        internal static SeasonalDecorationManager AttachToOffice(Transform room)
        {
            var m = room.gameObject.AddComponent<SeasonalDecorationManager>();
            m.seasons = new[] { new Season { name = "Christmas", startMonth = 12, startDay = 1, endMonth = 1, endDay = 7, build = ChristmasDecorations.Build } };
            Office = m; return m;
        }

        void Start() => Check();

        void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            Check();
        }

        internal void Check()
        {
            nextCheck = Time.unscaledTime + Mathf.Max(1f, checkInterval);
            if (seasons == null) return;
            var et = EasternNow();
            bool changed = false;
            for (int i = 0; i < seasons.Length; i++)
            {
                var s = seasons[i];
                bool on = Force < 0 ? s.Covers(et) : Force == 1 && i == 0;
                if (on && !s.root && s.build != null) { s.root = s.build(transform); changed = true; }
                if (s.root && s.root.activeSelf != on) { s.root.SetActive(on); changed = true; }
            }
            if (changed) foreach (var p in GetComponentsInChildren<HDAdditionalReflectionData>()) p.RequestRenderNextUpdate();   // the marble and glass reflect the change
        }

        internal string Status()
        {
            var et = EasternNow(); var sb = new System.Text.StringBuilder($"ET {et:yyyy-MM-dd HH:mm} force {Force}");
            foreach (var s in seasons) sb.Append($" | {s.name} window {s.Covers(et)} shown {(s.root && s.root.activeSelf)}");
            return sb.ToString();
        }

        // ---------------------------------------------------------------- Eastern time
        static TimeZoneInfo eastern; static bool looked;
        internal static Func<DateTime> UtcClock = () => DateTime.UtcNow;   // replaceable for tests
        internal static DateTime EasternNow()
        {
            var utc = UtcClock();
            if (!looked)
            {
                looked = true;
                foreach (var id in new[] { "America/New_York", "Eastern Standard Time", "US/Eastern" })
                    try { eastern = TimeZoneInfo.FindSystemTimeZoneById(id); break; } catch { }
            }
            if (eastern != null) try { return TimeZoneInfo.ConvertTimeFromUtc(utc, eastern); } catch { }
            // fallback: US rules (EDT from 2:00 on the second Sunday of March to 2:00 on the first Sunday of November)
            int y = utc.Year;
            DateTime Sunday(int month, int nth) { var d = new DateTime(y, month, 1); while (d.DayOfWeek != DayOfWeek.Sunday) d = d.AddDays(1); return d.AddDays(7 * (nth - 1)); }
            var dstStart = Sunday(3, 2).AddHours(2 + 5); var dstEnd = Sunday(11, 1).AddHours(2 + 4);   // in UTC
            return utc.AddHours(utc >= dstStart && utc < dstEnd ? -4 : -5);
        }
    }
}

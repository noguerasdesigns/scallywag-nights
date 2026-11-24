// Player progress and settings. Three save slots plus an autosave, as versioned JSON in the user's data
// folder (same layout on macOS and Windows), written to a temp file and swapped in so a crash never corrupts
// a save. Settings live in PlayerPrefs. Each campaign keeps its own progress record.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ScallywagNights.Game
{
    [Serializable] public class KV { public string k; public int v; }
    [Serializable] public class TagData { public float x, y, z, nx, ny, nz; }

    [Serializable]
    public class SaveData
    {
        public int version = 2; public string character = "proph", campaign; public float x, y, z, yaw; public int cash = 60; public float health = 100;
        public int weapon; public int[] ammo, reserve; public bool[] owned; public string savedAt;
        public List<string> completed = new List<string>(), flags = new List<string>(); public List<KV> rep = new List<KV>(), fish = new List<KV>();
        public List<TagData> tags = new List<TagData>();
        public float heat; public bool hasLastKnown; public float lkx, lkz;   // an open police investigation
        public List<TagData> damage = new List<TagData>();   // Overtown's building damage (it never repairs)
    }

    public static class GameState
    {
        public static int Cash = 60;
        public static float Volume = 0.8f, Sensitivity = 0.16f; public static bool InvertY;
        public static bool ReduceFlashing;      // Options: calmer club lighting (no strobes or hard flashes)
        public static bool Gore = true;         // Options: blood and gore
        public static bool Invincible = true;   // Options: the player takes no damage (on by default while missions are being play-tested)
        public static string Banner = "", Prompt = ""; static float bannerUntil;
        public static string Campaign;
        public static List<string> Completed = new List<string>(), Flags = new List<string>();
        public static Dictionary<string, int> Reputation = new Dictionary<string, int>(), Fish = new Dictionary<string, int>();
        public static List<TagData> Tags = new List<TagData>(); public static List<TagData> Damage = new List<TagData>();
        public static string SavePath => SlotPath(1);
        public static string SlotPath(int slot) => Path.Combine(Application.persistentDataPath, (Harness ? "harness-" : "") + (slot == 0 ? "autosave.json" : $"save{slot}.json"));
        // Automated test harness (the editor bridge's Diagnostics hooks): its saves go to separate harness-*.json files and its
        // city history lives in memory only, so automated play-tests can never touch the player's own progress.
        public static bool Harness { get; private set; }
        public static void EnterHarness() { if (Harness) return; Harness = true; world = new List<string>(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ClearHarness() { Harness = false; world = null; }   // every Play starts as a real session

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { TestMode = false; Cash = 60; Banner = ""; Prompt = ""; Campaign = null; Completed = new List<string>(); Flags = new List<string>(); Reputation = new Dictionary<string, int>(); Fish = new Dictionary<string, int>(); Tags = new List<TagData>(); Damage = new List<TagData>(); LoadSettings(); }

        public static void ShowBanner(string text, float seconds = 3.5f) { Banner = text; bannerUntil = Time.unscaledTime + seconds; }
        public static string CurrentBanner => Time.unscaledTime < bannerUntil ? Banner : "";

        public static int Rep(string faction) => faction != null && Reputation.TryGetValue(faction, out var v) ? v : 0;
        public static void AddRep(string faction, int d) { if (faction == null) return; Reputation[faction] = Mathf.Clamp(Rep(faction) + d, -100, 100); }
        // City history: every mission ever finished, in any campaign. Drives cross-story events and side-mission unlocks,
        // so what one character did shows up in another character's New Miami. Kept in PlayerPrefs, not in a save slot.
        public static List<string> World { get { if (world == null && Harness) world = new List<string>(); if (world == null) { world = new List<string>(); foreach (var x in PlayerPrefs.GetString("worldHistory", "").Split(',')) if (x.Length > 0) world.Add(x); } return world; } }
        static List<string> world;
        public static void Record(string id) { if (TestMode || id == null || World.Contains(id)) return; World.Add(id); if (Harness) return; PlayerPrefs.SetString("worldHistory", string.Join(",", World)); PlayerPrefs.Save(); }
        public static void ForgetWorld() { world = Harness ? new List<string>() : null; PlayerPrefs.DeleteKey("worldHistory"); }
        public static bool Done(string id) => Completed.Contains(id) || World.Contains(id);
        public static void SetFlag(string f) { if (!Flags.Contains(f)) Flags.Add(f); }
        public static bool Flag(string f) => Flags.Contains(f);

        public static void LoadSettings() { ReduceFlashing = PlayerPrefs.GetInt("reduceFlashing", 0) == 1; Gore = PlayerPrefs.GetInt("gore", 1) == 1; Volume = PlayerPrefs.GetFloat("volume", 0.8f); Sensitivity = PlayerPrefs.GetFloat("sensitivity", 0.16f); InvertY = PlayerPrefs.GetInt("invertY", 0) == 1; Invincible = PlayerPrefs.GetInt("invinciblePlayer", 1) == 1; AudioListener.volume = Volume; }
        public static void SaveSettings() { PlayerPrefs.SetInt("reduceFlashing", ReduceFlashing ? 1 : 0); PlayerPrefs.SetFloat("volume", Volume); PlayerPrefs.SetFloat("sensitivity", Sensitivity); PlayerPrefs.SetInt("invertY", InvertY ? 1 : 0); PlayerPrefs.SetInt("gore", Gore ? 1 : 0); PlayerPrefs.SetInt("invinciblePlayer", Invincible ? 1 : 0); PlayerPrefs.Save(); AudioListener.volume = Volume; }

        // Play-test mode (dev only): nothing is written to save slots or the city history while it's on.
        public static bool TestMode;
        public static SaveData Snapshot()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return null;
            var p = ScallywagNights.World.MirrorCity.SavePosition(Underwater.SeaDwellerCityManager.SavePosition(SecureSites.SecureSiteManager.SavePosition(SecureSites.UndergroundTransit.SavePosition(Traffic.HoverTour.SavePosition(gb.Player.transform.position))))); var w = gb.Player.GetComponent<PlayerWeapons>(); var a = gb.Player.GetComponent<Actor>();
            var d = new SaveData { character = gb.CharacterId, campaign = Campaign, x = p.x, y = p.y, z = p.z, yaw = gb.Player.Yaw, cash = Cash, health = a ? a.health : 100, savedAt = DateTime.Now.ToString("s"), completed = new List<string>(Completed), flags = new List<string>(Flags), tags = new List<TagData>(Tags), damage = new List<TagData>(Damage) };
            foreach (var kv in Reputation) d.rep.Add(new KV { k = kv.Key, v = kv.Value }); foreach (var kv in Fish) d.fish.Add(new KV { k = kv.Key, v = kv.Value });
            if (w) { d.weapon = w.Current; d.ammo = (int[])w.ammo.Clone(); d.reserve = (int[])w.reserve.Clone(); d.owned = (bool[])w.owned.Clone(); }
            d.heat = Police.Heat; if (Police.LastKnown.HasValue) { d.hasLastKnown = true; d.lkx = Police.LastKnown.Value.x; d.lkz = Police.LastKnown.Value.z; }
            return d;
        }

        public static bool Save(int slot = 1, bool quiet = false)
        {
            if (TestMode) { if (!quiet) ShowBanner("Play-test mode · saving is off"); return false; }
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return false;
            var p = ScallywagNights.World.MirrorCity.SavePosition(Underwater.SeaDwellerCityManager.SavePosition(SecureSites.SecureSiteManager.SavePosition(SecureSites.UndergroundTransit.SavePosition(Traffic.HoverTour.SavePosition(gb.Player.transform.position))))); var w = gb.Player.GetComponent<PlayerWeapons>(); var a = gb.Player.GetComponent<Actor>();
            var d = new SaveData { character = gb.CharacterId, campaign = Campaign, x = p.x, y = p.y, z = p.z, yaw = gb.Player.Yaw, cash = Cash, health = a ? a.health : 100, savedAt = DateTime.Now.ToString("s"), completed = new List<string>(Completed), flags = new List<string>(Flags), tags = new List<TagData>(Tags), damage = new List<TagData>(Damage) };
            foreach (var kv in Reputation) d.rep.Add(new KV { k = kv.Key, v = kv.Value }); foreach (var kv in Fish) d.fish.Add(new KV { k = kv.Key, v = kv.Value });
            if (w) { d.weapon = w.Current; d.ammo = w.ammo; d.reserve = w.reserve; d.owned = w.owned; }
            d.heat = Police.Heat; if (Police.LastKnown.HasValue) { d.hasLastKnown = true; d.lkx = Police.LastKnown.Value.x; d.lkz = Police.LastKnown.Value.z; }
            var path = SlotPath(slot); var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(d, true)); if (File.Exists(path)) File.Delete(path); File.Move(tmp, path);
            if (!quiet) ShowBanner(slot == 0 ? "Autosaved" : $"Saved to slot {slot}"); return true;
        }

        public static SaveData Read(int slot = 1) { try { var p = SlotPath(slot); return File.Exists(p) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(p)) : null; } catch { return null; } }

        // Most recent of all slots, for Continue.
        public static int Latest() { int best = -1; DateTime t = DateTime.MinValue; for (int s = 0; s <= 3; s++) { var p = SlotPath(s); if (File.Exists(p) && File.GetLastWriteTime(p) > t) { t = File.GetLastWriteTime(p); best = s; } } return best; }

        public static bool Load(int slot = 1)
        {
            var d = Read(slot); if (d == null) return false;
            PlayerPrefs.SetString("playAs", d.character); Session.Pending = d; Session.Started = true; Time.timeScale = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(0); return true;
        }

        public static void Apply(SaveData d)
        {
            var gb = GameBootstrap.Instance; Cash = d.cash; Campaign = d.campaign;
            Completed = d.completed ?? new List<string>(); Flags = d.flags ?? new List<string>(); Tags = d.tags ?? new List<TagData>(); Damage = d.damage ?? new List<TagData>(); BuildingDamage.Restore();
            Reputation.Clear(); if (d.rep != null) foreach (var kv in d.rep) Reputation[kv.k] = kv.v; Fish.Clear(); if (d.fish != null) foreach (var kv in d.fish) Fish[kv.k] = kv.v;
            gb.Player.Teleport(new Vector3(d.x, d.y + 0.2f, d.z), d.yaw);
            if (Flag(ScallywagNights.World.SkyportTower.ApparelFlag)) Characters.CustomCharacters.ApplyTint(gb.Player.gameObject, 4);
            var a = gb.Player.GetComponent<Actor>(); if (a) a.health = Mathf.Max(10, d.health);
            var w = gb.Player.GetComponent<PlayerWeapons>(); if (w && d.ammo != null && d.ammo.Length == w.ammo.Length) { w.ammo = d.ammo; w.reserve = d.reserve; w.owned = d.owned; w.Select(d.weapon); }
            Police.Heat = d.heat; Police.LastKnown = d.hasLastKnown ? new Vector3(d.lkx, 0, d.lkz) : (Vector3?)null; Police.LastSeen = d.heat > 0 ? Time.time - 30 : -99;
            ShowBanner("Game loaded");
        }
    }

    // What survives a scene reload within one run (menu choices, a save being loaded).
    public static class Session
    {
        public static bool Started; public static SaveData Pending; public static string StartCampaign; public static bool QuickStarted;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Started = false; Pending = null; StartCampaign = null; QuickStarted = false; }
        // Optional developer shortcut for entering the street directly from Unity.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void EditorQuickStart()
        {
            if (!Application.isEditor || PlayerPrefs.GetInt("seenOpening", 0) != 1 || PlayerPrefs.GetInt("editorQuickStart", 0) != 1) return;
            Started = true; QuickStarted = true;
        }
    }
}

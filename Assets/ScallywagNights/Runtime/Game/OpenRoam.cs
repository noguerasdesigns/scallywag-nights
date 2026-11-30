// Open Roam: free play in Brickell and Downtown with no story, no match and no objectives. Everything the city
// already runs is on: traffic and hover cars, pedestrians, stores, Uzer cabs (to places inside the two districts),
// police (snitch-only), the Skydeck, The Sovereign and Scallywag Towers safe havens, fishing, graffiti, the alien
// abductions and the mothership. Players stay inside the two districts' outlines (the same ones the arena uses):
// stray past them at street level and a prompt turns you back, then the game puts you back where you left.
// Up in the air (the Skydeck, the mothership, a high flight) there is no limit.
// You start, and come back after being wasted, in the Scallywag executive office at the top of the tower, where the
// founders sit smoking (SkydeckOfficeGathering); its lift takes you down to the Skydeck.
using UnityEngine;
using ScallywagNights.World;

namespace ScallywagNights.Game
{
    public sealed class OpenRoam : MonoBehaviour
    {
        /// <summary>Set by the main menu: the next scene load starts Open Roam.</summary>
        public static bool Pending;
        public static OpenRoam Instance { get; private set; }
        public static bool Active => Instance != null;

        const float GroundLimit = 60f;      // above this the boundary doesn't apply (tower floors, Skydeck, flights)
        const float Grace = 5f;             // seconds outside before you're put back
        const float FarOut = 90f;           // metres past the last point inside: put back at once
        static readonly int[] Zones = { 1, 2 };   // Brickell, Downtown

        float[][] rings;
        Vector3 lastInside; float lastYaw; bool haveInside; float outsideSince = -1;

        public static void Launch(string character)
        {
            if (!string.IsNullOrEmpty(character)) { PlayerPrefs.SetString("playAs", character); PlayerPrefs.Save(); }
            Pending = true; Arena.ArenaSetup.Pending = false; Arena.ShootingRange.Pending = false;
            Session.Started = true; Session.Pending = null; Time.timeScale = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }

        /// <summary>True if (x, z) is somewhere Open Roam lets you go (always true outside Open Roam).</summary>
        public static bool Allows(Vector3 p) => Instance == null || Instance.Inside(p.x, p.z);

        void Awake()
        {
            Instance = this; Pending = false;
            var w = WorldData.Load(); var list = new System.Collections.Generic.List<float[]>();
            if (w.territories != null) foreach (var t in w.territories) if (System.Array.IndexOf(Zones, t.zone) >= 0 && t.ring != null) list.Add(t.ring);
            rings = list.ToArray();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        System.Collections.IEnumerator Start()
        {
            GameState.ShowBanner("OPEN ROAM · Brickell & Downtown", 4);
            // the office and the Skydeck are built together: wait for them, then move in
            for (float t = 0; t < 20 && !SkydeckDestinations.Office; t += .25f) yield return new WaitForSeconds(.25f);
            for (float t = 0; t < 20 && WorkSite == Site.TattooShop && !(ScallywagEstate.Instance && ScallywagEstate.Instance.ShopReady); t += .25f) yield return new WaitForSeconds(.25f);
            yield return null;
            SpawnAtWork();
        }

        // Where Open Roam starts and respawns: the place being worked on (set by the developer as work moves on).
        internal enum Site { Office, Skydeck, TattooShop }
        internal static Site WorkSite = Site.TattooShop;

        /// <summary>Puts the player at the current work site (start and respawn). False if it isn't built.</summary>
        public static bool SpawnAtWork()
        {
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player) return false;
            Vector3 at; float yaw;
            var estate = ScallywagEstate.Instance;
            if (WorkSite == Site.TattooShop && estate && estate.ShopReady) { at = estate.ShopSpawn; yaw = ScallywagEstate.ShopSpawnYaw; }
            else if (WorkSite == Site.Skydeck && SkydeckVenue.Instance) { at = SkydeckVenue.Instance.SpawnSpot; yaw = SkydeckVenue.Instance.SpawnYaw; }
            else if (!SkydeckDestinations.OfficeSpawn(out at, out yaw)) return false;
            if (PlayerVehicle.Driving) PlayerVehicle.Instance.ForceExit();
            gb.Player.Teleport(at, yaw);
            return true;
        }
        public static bool SpawnInOffice() => SpawnAtWork();

        bool Inside(float x, float z)
        {
            if (rings == null || rings.Length == 0) return true;
            foreach (var r in rings) if (WorldData.InRing(r, x, z)) return true;
            return false;
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player) return;
            var pc = gb.Player; var p = pc.transform.position;
            var me = pc.GetComponent<Actor>(); if (me && me.dead) return;
            if (p.y > GroundLimit || Inside(p.x, p.z))
            {
                if (p.y <= GroundLimit) { lastInside = p; lastYaw = pc.Yaw; haveInside = true; }
                if (outsideSince >= 0) { outsideSince = -1; if (GameState.Prompt.StartsWith("LEAVING")) GameState.Prompt = ""; }
                return;
            }
            if (outsideSince < 0) outsideSince = Time.time;
            GameState.Prompt = "LEAVING BRICKELL & DOWNTOWN · turn back";
            bool farOut = haveInside && (new Vector2(p.x - lastInside.x, p.z - lastInside.z)).magnitude > FarOut;
            if (Time.time - outsideSince > Grace || farOut)
            {
                if (PlayerVehicle.Driving) PlayerVehicle.Instance.ForceExit();
                var back = haveInside ? lastInside : WorldData.Load().StreetSpawn;
                pc.Teleport(back + Vector3.up * .3f, haveInside ? lastYaw + 180 : 180);   // facing back the way you came in
                outsideSince = -1; GameState.Prompt = "";
                GameState.ShowBanner("Back to Brickell & Downtown", 2);
            }
        }
    }
}

// Scallywag Towers, rebuilt as the estate of the most powerful organisation in New Miami.
//
//   Scallywag Industries Headquarters  (the Empire tower, 3095/540): replaces the generic megacity mass with a slender
//       black-stone and smoked-glass supertall on the same 21 x 22 m footprint (so every sky deck still lines up):
//       chamfered black stone corner piers, bronze fins on a 3 m grid, stone sky-lobby bands every 60 m, a three-tier
//       Art Deco crown with gilt ribs and the Scallywag crest, champagne uplighting and a spire with a beacon.
//       A cantilevered sky-arrivals deck for hovercars on the north face at 300 m.
//   Skydeck tower (the existing landmark model): re-clad in the same palette (black stone, bronze, champagne light
//       instead of neon); the two skybridges become bronze-ribbed galleries with marble floors.
//   The podium (68 x 46 m) wraps the HQ core: a triple-height grand lobby (ScallywagEstate.Lobby.cs), the Members'
//       Room and ThaiKy's studio (ScallywagEstate.Interiors.cs), a scenic glass elevator from the lobby to the
//       Skydeck skybridge, and a forecourt on SE 4th Street: grand stair, two fountains, bronze sculpture, clipped
//       boxwood and royal palms, and a porte-cochère with valet.
// Everything on the estate is a safe haven (SafeHavens).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Characters;
using ScallywagNights.Game;
using K = ScallywagNights.World.ArchKit;

namespace ScallywagNights.World
{
    public sealed partial class ScallywagEstate : MonoBehaviour
    {
        public static ScallywagEstate Instance { get; private set; }
        // Podium frame: origin at world (3090, 0, 540); +X east, +Z north (SE 4th Street).
        static readonly Vector3 Origin = new Vector3(3090, 0, 540);
        const float PX = 32, PZ = 23, FL = 1.2f, CEIL = 16.2f, ROOF = 16.8f;
        static readonly Vector3 ShaftAt = new Vector3(5, 0, 0); const float ShaftHX = 10.6f, ShaftHZ = 11f;
        float top = 548.64f;
        Transform root, outside, lobby;
        internal VerticalLift ShopLift { get; private set; }
        readonly List<GameObject> people = new();
        public string Status = "not built";

        IEnumerator Start()
        {
            Instance = this;
            for (int i = 0; i < 600 && (Landmarks.Instance == null || Landmarks.Instance.Tower == null); i++) yield return null;
            var empire = Megacity.Data?.Empire; if (empire != null) top = empire.top;
            root = new GameObject("Scallywag Towers estate").transform; root.SetParent(transform, false); root.position = Origin;
            outside = new GameObject("Exterior").transform; outside.SetParent(root, false);
            lobby = new GameObject("Grand lobby").transform; lobby.SetParent(root, false);
            var t0 = Time.realtimeSinceStartup;
            Try(HeadquartersShaft, "HQ shaft"); yield return null;
            Try(Crown, "crown"); yield return null;
            Try(RestyleSkydeckTower, "skydeck restyle");
            Try(Podium, "podium"); yield return null;
            Try(Forecourt, "forecourt"); yield return null;
            Try(BuildLobby, "lobby"); yield return null;
            Try(BuildLounge, "members' room"); yield return null;
            Try(BuildStudio, "ThaiKy's studio"); yield return null;
            Try(BuildTattooShop, "tattoo shop"); yield return null;
            Try(SkyArrivals, "sky arrivals");
            Try(ScenicElevator, "scenic elevator");
            for (int i = 0; i < 300 && TwinTowers.Instance == null; i++) yield return null;
            Try(RestyleSkybridges, "skybridges");
            Try(BuildTowers, "twin towers");
            Try(Staff, "staff");
            Try(Music, "music");
            ShopReady = shop != null;
            if (!GetComponent<TowerElevators>()) gameObject.AddComponent<TowerElevators>();   // Tower 1 keypads and floor streaming
            Status = $"built in {Time.realtimeSinceStartup - t0:0.0}s · {root.GetComponentsInChildren<Renderer>().Length} renderers · {root.GetComponentsInChildren<Light>().Length} lights · {people.Count} people";
            Debug.Log("[estate] " + Status);
        }
        // The podium, forecourt and porte-cochère, in world space (props and walkers keep out).
        public static bool Footprint(Vector3 world, float margin = 0)
        {
            var l = world - Origin; return l.x > -PX - 16 - margin && l.x < PX + margin && l.z > -PZ - margin && l.z < PZ + 8 + margin;
        }
        void Try(System.Action a, string what) { try { a(); } catch (System.Exception e) { Debug.LogError($"[estate] {what}: {e}"); } }
        void OnDestroy() { if (Instance == this) Instance = null; }

        // helpers in podium space
        Transform B(Transform p, string n, Vector3 c, Vector3 s, Material m, float bevel = .03f, bool solid = true, float yaw = 0) => K.Block(p, n, c, s, m, bevel, solid, yaw == 0 ? null : Quaternion.Euler(0, yaw, 0));

        // ---------- the HQ shaft ----------
        void HeadquartersShaft()
        {
            var t = new GameObject("Scallywag Industries Headquarters").transform; t.SetParent(outside, false); t.localPosition = ShaftAt;
            float h = top - ROOF, mid = ROOF + h / 2;
            B(t, "Curtain wall", new Vector3(0, mid, 0), new Vector3(ShaftHX * 2, h, ShaftHZ * 2), K.Curtain, .05f);
            // corner piers: black stone, chamfered, standing proud of the glass, with a gilt reveal
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 })
            {
                var c = new Vector3(sx * (ShaftHX - .45f), mid, sz * (ShaftHZ - .45f));
                B(t, "Corner pier", c, new Vector3(1.9f, h + .4f, 1.9f), K.BlackStone, .22f, false);
                B(t, "Pier reveal", c + new Vector3(sx * .97f, 0, sz * .2f), new Vector3(.04f, h, .12f), K.Gold, .01f, false);
                B(t, "Pier reveal", c + new Vector3(sx * .2f, 0, sz * .97f), new Vector3(.12f, h, .04f), K.Gold, .01f, false);
                B(t, "Pier grazer", c + new Vector3(sx * 1.0f, 0, -sz * .7f), new Vector3(.05f, h, .05f), K.Champagne, 0, false);
                B(t, "Pier grazer", c + new Vector3(-sx * .7f, 0, sz * 1.0f), new Vector3(.05f, h, .05f), K.Champagne, 0, false);
            }
            // bronze fins on a 3 m grid
            for (float x = -ShaftHX + 3; x < ShaftHX - 1; x += 3)
                foreach (var sz in new[] { -1, 1 }) B(t, "Bronze fin", new Vector3(x, mid, sz * (ShaftHZ + .2f)), new Vector3(.14f, h, .42f), K.Bronze, .04f, false, 0);
            for (float z = -ShaftHZ + 3; z < ShaftHZ - 1; z += 3)
                foreach (var sx in new[] { -1, 1 }) B(t, "Bronze fin", new Vector3(sx * (ShaftHX + .2f), mid, z), new Vector3(.42f, h, .14f), K.Bronze, .04f, false);
            // sky-lobby bands every 60 m: a stone belt with a gilt edge and a line of champagne light under it
            for (float y = ROOF + 60; y < top - 20; y += 60)
            {
                B(t, "Sky lobby band", new Vector3(0, y, 0), new Vector3(ShaftHX * 2 + 1.1f, 1.1f, ShaftHZ * 2 + 1.1f), K.BlackStone, .18f, false);
                B(t, "Band gilt", new Vector3(0, y + .58f, 0), new Vector3(ShaftHX * 2 + 1.16f, .06f, ShaftHZ * 2 + 1.16f), K.Gold, .02f, false);
                B(t, "Band light", new Vector3(0, y - .6f, 0), new Vector3(ShaftHX * 2 + .9f, .05f, ShaftHZ * 2 + .9f), K.Champagne, 0, false);
            }
            // the base meets the podium roof in a stone plinth
            // the base of the shaft washed in warm light from the podium roof
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 })
                K.Lamp(t, new Vector3(sx * (ShaftHX + 3), ROOF + .5f, sz * (ShaftHZ + 3)), 40000, 90, K.Warm, LightType.Spot, new Vector3(-sx * .12f, 1, -sz * .12f), 28);
            B(t, "Shaft plinth", new Vector3(0, ROOF + 1.4f, 0), new Vector3(ShaftHX * 2 + 1.2f, 2.8f, ShaftHZ * 2 + 1.2f), K.BlackStone, .25f, false);
        }

        // ---------- the crown ----------
        void Crown()
        {
            var t = new GameObject("Crown").transform; t.SetParent(outside, false); t.localPosition = ShaftAt + Vector3.up * top;
            (float w, float d, float h)[] tiers = { (ShaftHX * 2 - 2.4f, ShaftHZ * 2 - 2.4f, 19), (13, 13.6f, 14), (8, 8.4f, 10) };
            float y = 0;
            for (int i = 0; i < tiers.Length; i++)
            {
                var (w, d, h) = tiers[i];
                B(t, "Crown tier", new Vector3(0, y + h / 2, 0), new Vector3(w, h, d), K.BlackStone, .3f);
                // stepped gilt ribs on every face, lit from below
                int ribs = i == 0 ? 7 : i == 1 ? 5 : 3;
                for (int k = 0; k < ribs; k++)
                {
                    float f = (k + .5f) / ribs - .5f, rh = h * (1 - Mathf.Abs(f) * .9f);
                    foreach (var s in new[] { -1, 1 })
                    {
                        B(t, "Gilt rib", new Vector3(f * w, y + rh / 2, s * (d / 2 + .12f)), new Vector3(.32f, rh, .26f), K.Gold, .06f, false);
                        B(t, "Gilt rib", new Vector3(s * (w / 2 + .12f), y + rh / 2, f * d), new Vector3(.26f, rh, .32f), K.Gold, .06f, false);
                    }
                }
                B(t, "Tier cornice", new Vector3(0, y + h - .3f, 0), new Vector3(w + .8f, .6f, d + .8f), K.Bronze, .12f, false);
                B(t, "Tier light", new Vector3(0, y + .15f, 0), new Vector3(w + .6f, .08f, d + .6f), K.Champagne, 0, false);
                if (i == 0) foreach (var (dir, yaw) in new[] { (Vector3.forward, 0f), (Vector3.back, 180f), (Vector3.right, 90f), (Vector3.left, 270f) })
                {   // the crest on each face of the first tier, lit, with SCALLYWAG beneath on the street side
                    float off = dir.x != 0 ? w / 2 + .2f : d / 2 + .2f;
                    Crest(t, dir * off + Vector3.up * (y + 11), 6.5f, yaw);
                }
                foreach (var s in new[] { -1, 1 }) foreach (var s2 in new[] { -1, 1 })
                    K.Lamp(t, new Vector3(s * w * .55f, y - .6f, s2 * d * .55f), 30000, 60, K.Warm, LightType.Spot, new Vector3(-s * .25f, 1, -s2 * .25f), 35);
                y += h;
            }
            var spire = K.Lathe("spire", new[] { new Vector2(1.6f, 0), new Vector2(1.2f, 8), new Vector2(.9f, 9), new Vector2(.6f, 30), new Vector2(.35f, 31), new Vector2(.05f, 52) }, 24);
            K.Shape(t, "Spire", spire, Vector3.up * y, K.Gold);
            var beacon = K.Shape(t, "Aircraft beacon", K.Lathe("beacon", new[] { new Vector2(.01f, -.25f), new Vector2(.25f, 0), new Vector2(.01f, .25f) }, 12), Vector3.up * (y + 52.3f), K.Glow("beacon", new Color(1, .08f, .05f) * 20));
            var bl = K.Lamp(t, Vector3.up * (y + 52.3f), 4000, 30, new Color(1, .1f, .05f));
            beacon.gameObject.AddComponent<Beacon>().lamp = beacon.GetComponent<Renderer>(); beacon.GetComponent<Beacon>().glow = bl;
            // the whole crown is solid (a box per tier is enough for anything landing on it)
        }

        // The crest as a plaque: a black stone backing, the gilt insignia, and a halo behind it.
        void Crest(Transform p, Vector3 at, float size, float yaw)
        {
            var g = new GameObject("Scallywag crest").transform; g.SetParent(p, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0, yaw, 0);
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            K.Shape(g, "Insignia", quad, new Vector3(0, 0, .02f), K.Crest, Quaternion.Euler(0, 180, 0), new Vector3(size, size, 1));
            K.Shape(g, "Halo", quad, new Vector3(0, 0, -.02f), K.Glow("crest halo", new Color(1f, .75f, .45f) * .6f), Quaternion.Euler(0, 180, 0), new Vector3(size * 1.08f, size * 1.08f, 1));
        }

        // ---------- the Skydeck tower: same family, same palette ----------
        void RestyleSkydeckTower()
        {
            var tower = Landmarks.Instance ? Landmarks.Instance.Tower : null; if (!tower) return;
            int n = 0;
            foreach (var r in tower.GetComponentsInChildren<Renderer>())
            {
                var name = r.name;
                if (name == "TW_STONE") r.sharedMaterial = K.BlackStone;
                else if (name == "TW_BAND") r.sharedMaterial = K.Bronze;
                else if (name == "TW_INK") r.sharedMaterial = K.DarkBronze;
                else if (name == "TW_STEEL" || name == "TW_RAIL") r.sharedMaterial = K.Gold;
                else if (name.StartsWith("NEON_")) r.sharedMaterial = K.Champagne;   // champagne light instead of neon
                else continue;
                n++;
            }
            Debug.Log($"[estate] Skydeck tower re-clad: {n} parts");
        }

        void RestyleSkybridges()
        {
            var tt = TwinTowers.Instance; if (!tt) return;
            foreach (var r in tt.GetComponentsInChildren<Renderer>())
            {
                if (r.name == "Walkable bridge floor") r.sharedMaterial = K.DecoFloor;
                else if (r.name == "Bridge canopy") r.sharedMaterial = K.DarkBronze;
                else if (r.name == "Bridge light") r.sharedMaterial = K.Champagne;
                else if (r.name.Contains("lobby") || r.name.Contains("entry") || r.name.Contains("link")) r.sharedMaterial = K.BlackStone;
            }
            // bronze ribs over each bridge every 3 m, like the frames of a Deco gallery
            foreach (Transform bridge in tt.transform)
            {
                if (!bridge.name.StartsWith("Skybridge")) continue;
                var floor = bridge.Find("Walkable bridge floor"); if (!floor) continue;
                float span = floor.localScale.x;
                for (float x = -span / 2 + 1; x < span / 2; x += 3)
                {
                    var rib = new GameObject("Gallery rib").transform; rib.SetParent(bridge, false); rib.localPosition = new Vector3(x, 0, 0);
                    foreach (var s in new[] { -1, 1 }) K.Block(rib, "Rib post", new Vector3(0, 1.75f, s * 1.86f), new Vector3(.16f, 3.5f, .1f), K.Bronze, .03f, false);
                    K.Block(rib, "Rib head", new Vector3(0, 3.5f, 0), new Vector3(.16f, .14f, 3.9f), K.Bronze, .03f, false);
                }
            }
        }

        // ---------- the podium shell ----------
        // A wall along one side, with rectangular openings (glazed, with bronze frames and mullions, or left open for doors).
        void Wall(Transform p, string name, bool alongX, float fixedCoord, float from, float to, float y0, float y1, float thick, Material m, params (float a, float b, float lo, float hi, bool glass)[] openings)
        {
            var cuts = new List<(float a, float b, float lo, float hi, bool glass)>(openings); cuts.Sort((x, y) => x.a.CompareTo(y.a));
            Vector3 C(float along, float y) => alongX ? new Vector3(along, y, fixedCoord) : new Vector3(fixedCoord, y, along);
            Vector3 S(float len, float hgt) => alongX ? new Vector3(len, hgt, thick) : new Vector3(thick, hgt, len);
            float cur = from;
            foreach (var o in cuts)
            {
                if (o.a > cur) B(p, name, C((cur + o.a) / 2, (y0 + y1) / 2), S(o.a - cur, y1 - y0), m, .02f);
                if (o.lo > y0) B(p, name + " sill", C((o.a + o.b) / 2, (y0 + o.lo) / 2), S(o.b - o.a, o.lo - y0), m, .02f);
                if (o.hi < y1) B(p, name + " head", C((o.a + o.b) / 2, (o.hi + y1) / 2), S(o.b - o.a, y1 - o.hi), m, .02f);
                if (o.glass)
                {
                    B(p, "Smoked glazing", C((o.a + o.b) / 2, (o.lo + o.hi) / 2), alongX ? new Vector3(o.b - o.a, o.hi - o.lo, .04f) : new Vector3(.04f, o.hi - o.lo, o.b - o.a), K.SmokedGlass, 0);
                    // bronze frame and mullions every ~1.5 m, a transom every 3 m
                    int bays = Mathf.Max(1, Mathf.RoundToInt((o.b - o.a) / 1.5f));
                    for (int k = 0; k <= bays; k++) { float a = Mathf.Lerp(o.a, o.b, k / (float)bays); B(p, "Mullion", C(a, (o.lo + o.hi) / 2), alongX ? new Vector3(.08f, o.hi - o.lo, .2f) : new Vector3(.2f, o.hi - o.lo, .08f), K.Bronze, .02f, false); }
                    int rows = Mathf.Max(1, Mathf.RoundToInt((o.hi - o.lo) / 3));
                    for (int k = 0; k <= rows; k++) { float y = Mathf.Lerp(o.lo, o.hi, k / (float)rows); B(p, "Transom", C((o.a + o.b) / 2, y), alongX ? new Vector3(o.b - o.a, .08f, .2f) : new Vector3(.2f, .08f, o.b - o.a), K.Bronze, .02f, false); }
                }
                cur = o.b;
            }
            if (to > cur) B(p, name, C((cur + to) / 2, (y0 + y1) / 2), S(to - cur, y1 - y0), m, .02f);
        }

        void Podium()
        {
            var p = new GameObject("Podium").transform; p.SetParent(outside, false);
            // floor slab and roof
            B(p, "Ground floor slab", new Vector3(0, FL - .25f, 0), new Vector3(PX * 2, .5f, PZ * 2), K.DecoFloor, .02f);
            // the roof, with a well for the scenic elevator (podium x 15.4..18.6, z -14.9..-10.9)
            foreach (var (x0, x1, z0, z1) in new[] { (-PX - .2f, 15.4f, -PZ - .2f, PZ + .2f), (18.6f, PX + .2f, -PZ - .2f, PZ + .2f), (15.4f, 18.6f, -PZ - .2f, -14.9f), (15.4f, 18.6f, -10.9f, PZ + .2f) })
                B(p, "Roof slab", new Vector3((x0 + x1) / 2, ROOF - .3f, (z0 + z1) / 2), new Vector3(x1 - x0, .6f, z1 - z0), K.BlackStone, .05f);
            float y0 = 0, y1 = ROOF; float t = .7f;
            // north: the entrance portal (open), tall windows, the lounge and studio windows
            Wall(p, "North facade", true, PZ, -PX, PX, y0, y1, t, K.BlackStone,
                (-30, -21, FL + 1, FL + 4.6f, true), (-15, -9, FL + 1.4f, FL + 11, true), (-5, 7, FL, FL + 9.5f, false), (11, 17, FL + 1.4f, FL + 11, true), (23, 30, FL + 1, FL + 4.6f, true));
            Wall(p, "South facade", true, -PZ, -PX, PX, y0, y1, t, K.BlackStone,
                (-30, -21, FL + .8f, FL + 4.6f, true), (-15, -9, FL + .8f, FL + 13, true), (-6, 0, FL + .8f, FL + 13, true), (2, 8, FL + .8f, FL + 13, true), (10, 16, FL + .8f, FL + 13, true));
            Wall(p, "West facade", false, -PX, -PZ, PZ, y0, y1, t, K.BlackStone, (-18, -10, FL + .9f, FL + 4.6f, true), (10, 18, FL + .9f, FL + 4.6f, true));
            Wall(p, "East facade", false, PX, -PZ, PZ, y0, y1, t, K.BlackStone, (-3, 5, FL + 1.2f, FL + 4.4f, true));
            // pilasters: fluted gilt strips between the bays, a bronze cornice and a champagne wash line
            foreach (var x in new[] { -32f, -21, -15, -9, 7, 11, 17, 23, 32 })
                B(p, "Gilt pilaster", new Vector3(x, ROOF / 2, PZ + .42f), new Vector3(.5f, ROOF - .6f, .16f), K.Gold, .05f, false);
            B(p, "Cornice", new Vector3(0, ROOF - .1f, PZ + .45f), new Vector3(PX * 2 + 1.2f, .7f, .5f), K.Bronze, .12f, false);
            B(p, "Cornice light", new Vector3(0, ROOF - .52f, PZ + .66f), new Vector3(PX * 2 + .8f, .05f, .05f), K.Champagne, 0, false);
            // the portal: a stepped Deco frame, a sunburst screen over the doors, the crest and the name
            // a stepped Deco frame round the opening (three nested bands standing proud of the wall)
            for (int i = 0; i < 3; i++) Frame(p, -5 - i * .55f, 7 + i * .55f, 0, FL + 9.5f + i * .45f, PZ + .45f + (2 - i) * .16f, .55f, .3f + (2 - i) * .16f, i == 1 ? K.Gold : K.BlackStone);
            // glazing over the doors and either side of them
            B(p, "Portal glazing", new Vector3(1, FL + 6.4f, PZ - .1f), new Vector3(12, 6.2f, .04f), K.SmokedGlass, 0, false);
            for (float x = -5; x <= 7.01f; x += 1.5f) B(p, "Portal mullion", new Vector3(x, FL + 6.4f, PZ - .05f), new Vector3(.08f, 6.2f, .18f), K.Bronze, .02f, false);
            foreach (var (a, b) in new[] { (-5f, -2.9f), (6.9f, 7f) }) if (b - a > .05f) B(p, "Side light", new Vector3((a + b) / 2, FL + 1.6f, PZ - .1f), new Vector3(b - a, 3.2f, .04f), K.SmokedGlass, 0);
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.Lerp(-70, 70, i / 12f);
                K.Block(p, "Sunburst ray", new Vector3(1, FL + 9.6f, PZ + .9f), new Vector3(.08f, 3.2f, .05f), K.Gold, .01f, false, Quaternion.Euler(0, 0, a));
            }
            Crest(p, new Vector3(1, FL + 12.6f, PZ + .62f), 3.2f, 0);
            var name = Lettering.Build("SCALLYWAG INDUSTRIES", .9f, K.Gold, K.Glow("letter halo", new Color(1f, .8f, .5f) * 1.6f));
            name.SetParent(p, false); name.localPosition = new Vector3(1, ROOF - 1.6f, PZ + .74f); name.localRotation = Quaternion.identity;
            // the entrance doors: three pairs of bronze-framed glass doors that slide apart
            for (int i = 0; i < 3; i++)
            {
                float cx = -2.4f + i * 3.4f + 1;
                foreach (var s in new[] { -1, 1 })
                {
                    var leaf = B(lobby, "Entrance door", new Vector3(cx + s * .75f, FL + 1.5f, PZ - .1f), new Vector3(1.5f, 3f, .08f), K.SmokedGlass, .01f);
                    foreach (var x in new[] { -.71f, .71f }) K.Block(leaf, "Door stile", new Vector3(x, 0, 0), new Vector3(.08f, 3f, .1f), K.Bronze, .02f, false);
                    foreach (var y in new[] { -1.46f, 1.46f, -.2f }) K.Block(leaf, "Door rail", new Vector3(0, y, 0), new Vector3(1.5f, y == -.2f ? .05f : .08f, .1f), K.Bronze, .02f, false);
                    var d = leaf.gameObject.AddComponent<SlideDoor>(); d.travel = s * 1.35f; d.reach = 3.2f;
                }
                B(lobby, "Door transom", new Vector3(cx, FL + 3.15f, PZ - .1f), new Vector3(3.2f, .3f, .3f), K.Bronze, .03f, false);
            }
            // the entrance's warm wash and the facade uplights
            K.Lamp(p, new Vector3(1, FL + 10.8f, PZ + 3), 6000, 24, K.Warm, LightType.Spot, new Vector3(0, -1, -.3f), 70);
            foreach (var x in new[] { -27f, -21, -15, -9, 11, 17, 23, 29 }) K.Lamp(p, new Vector3(x, .3f, PZ + .9f), 14000, 26, K.Warm, LightType.Spot, new Vector3(0, 1, -.06f), 18);
            foreach (var x in new[] { -32f, -21, -15, -9, 7, 11, 17, 23, 32 }) B(p, "Pilaster grazer", new Vector3(x, ROOF / 2, PZ + .52f), new Vector3(.06f, ROOF - .8f, .04f), K.Champagne, 0, false);
            foreach (var x in new[] { -5.6f, 7.6f }) B(p, "Portal grazer", new Vector3(x, FL + 5, PZ + .95f), new Vector3(.05f, 10, .04f), K.Champagne, 0, false);
            B(p, "Portal grazer", new Vector3(1, FL + 10.1f, PZ + .95f), new Vector3(13.2f, .05f, .04f), K.Champagne, 0, false);
        }

        // A rectangular frame of bars round an opening, standing proud of a wall at depth z.
        void Frame(Transform p, float x0, float x1, float y0, float y1, float z, float bar, float depth, Material m)
        {
            B(p, "Frame head", new Vector3((x0 + x1) / 2, y1 + bar / 2, z), new Vector3(x1 - x0 + bar * 2, bar, depth), m, .04f, false);
            foreach (var x in new[] { x0 - bar / 2, x1 + bar / 2 }) B(p, "Frame jamb", new Vector3(x, (y0 + y1 + bar) / 2, z), new Vector3(bar, y1 - y0 + bar, depth), m, .04f, false);
        }

        // ---------- the forecourt on SE 4th Street ----------
        void Forecourt()
        {
            var f = new GameObject("Forecourt").transform; f.SetParent(outside, false);
            // grand stair: six risers across 20 m, ivory treads with black stone cheeks
            for (int i = 0; i < 6; i++)
            {
                float y = FL - (i + 1) * .2f;
                B(f, "Grand stair", new Vector3(1, y / 2 + .1f, PZ + .3f + i * .55f + .275f), new Vector3(20 + i * .5f, y + .2f, .55f), K.Ivory, .02f);
            }
            foreach (var s in new[] { -1, 1 }) B(f, "Stair cheek", new Vector3(1 + s * 10.9f, .7f, PZ + 1.8f), new Vector3(1.2f, 1.4f, 3.6f), K.BlackStone, .08f);
            // a terrace at floor level in front of the doors
            B(f, "Entrance terrace", new Vector3(1, FL - .25f, PZ + .15f), new Vector3(16, .5f, .6f), K.Ivory, .02f);
            // the paving
            B(f, "Forecourt paving", new Vector3(-2, .1f, PZ + 5.85f), new Vector3(PX * 2 + 8, .2f, 4.3f), K.Ivory, .02f);
            // two fountains: black granite basins, a bronze tazza, water, and a light under the water line
            foreach (var x in new[] { -17f, 21f })
            {
                var at = new Vector3(x, 0, PZ + 5);
                K.Shape(f, "Fountain basin", K.Lathe("basin", new[] { new Vector2(3.3f, 0), new Vector2(3.4f, .2f), new Vector2(3.4f, .65f), new Vector2(3.1f, .7f), new Vector2(3.0f, .5f), new Vector2(0, .5f) }, 48), at, K.BlackStone, null, null, true);
                K.Shape(f, "Fountain water", K.Lathe("basin water", new[] { new Vector2(3.0f, .58f), new Vector2(0, .58f) }, 48), at, K.Water);
                K.Shape(f, "Fountain tazza", K.Lathe("tazza", new[] { new Vector2(.45f, .5f), new Vector2(.25f, .8f), new Vector2(.2f, 1.8f), new Vector2(1.2f, 2.1f), new Vector2(1.3f, 2.25f), new Vector2(.2f, 2.3f), new Vector2(.12f, 2.9f), new Vector2(.3f, 3.1f), new Vector2(0, 3.3f) }, 32), at, K.Bronze);
                K.Shape(f, "Tazza water", K.Lathe("tazza water", new[] { new Vector2(1.15f, 2.2f), new Vector2(0, 2.2f) }, 32), at, K.Water);
                K.Lamp(f, at + Vector3.up * .45f, 1800, 9, new Color(.85f, .9f, 1f));
            }
            // bronze sculpture on the stair cheeks: a stacked, twisting column (original abstract)
            foreach (var s in new[] { -1, 1 })
            {
                var at = new Vector3(1 + s * 10.9f, 1.4f, PZ + 1.8f);
                for (int i = 0; i < 7; i++)
                    K.Block(f, "Sculpture block", at + Vector3.up * (.35f + i * .42f), new Vector3(.9f - i * .07f, .38f, .5f - i * .03f), K.Bronze, .08f, false, Quaternion.Euler(0, i * 17 * s, 0));
            }
            // boxwood hedges in black stone planters along the podium, royal palms
            foreach (var (a, b) in new[] { (-31f, -12f), (14f, 31f) })
            {
                B(f, "Planter", new Vector3((a + b) / 2, .35f, PZ + 1.2f), new Vector3(b - a, .7f, 1.5f), K.BlackStone, .06f);
                B(f, "Boxwood", new Vector3((a + b) / 2, .95f, PZ + 1.2f), new Vector3(b - a - .3f, .6f, 1.1f), K.Hedge, .25f, false);
            }
            var art = WorldAssets.Instance;
            if (art && art.palm)
            {
                var frond = StreetProps.BuildFrondMaterial(art.palmFrond, out _);
                foreach (var x in new[] { -28f, -12, 14, 30 })
                {
                    var palm = K.Shape(f, "Royal palm", art.palm, new Vector3(x, .7f, PZ + 3.6f), art.palmTrunk, Quaternion.Euler(0, x * 13, 0), Vector3.one * 1.1f);
                    var mr = palm.GetComponent<MeshRenderer>(); mr.sharedMaterials = art.palm.subMeshCount > 1 ? new[] { art.palmTrunk, frond } : new[] { art.palmTrunk };
                    B(f, "Palm planter", new Vector3(x, .35f, PZ + 3.6f), new Vector3(1.6f, .7f, 1.6f), K.BlackStone, .08f);
                }
            }
            // porte-cochère over the kerb lane on the west: a bronze canopy on four slender columns, champagne downlights
            var pc = new Vector3(-38, 0, PZ + 9.5f);
            B(f, "Porte-cochere canopy", pc + Vector3.up * 5.4f, new Vector3(16, .5f, 9), K.DarkBronze, .12f, false);
            B(f, "Canopy fascia", pc + new Vector3(0, 5.4f, 4.55f), new Vector3(16.1f, .9f, .12f), K.Gold, .03f, false);
            B(f, "Canopy soffit light", pc + new Vector3(0, 5.12f, 0), new Vector3(14.6f, .03f, 7.6f), K.Champagne, 0, false);
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 })
            {
                var c = pc + new Vector3(sx * 7.4f, 0, sz * 4);
                K.Shape(f, "Canopy column", K.Column(.22f, 5.2f), c, K.Bronze, null, null, true);
            }
            foreach (var x in new[] { -5f, 0, 5 }) K.Lamp(f, pc + new Vector3(x, 5, 0), 1500, 10, K.Warm, LightType.Spot, Vector3.down, 90);
            B(f, "Valet podium", pc + new Vector3(6.2f, .6f, -3.2f), new Vector3(.9f, 1.2f, .6f), K.WalnutPlain, .05f);
        }

        // ---------- sky arrivals: the hovercar entrance at 300 m ----------
        void SkyArrivals()
        {
            float y = 300; var t = new GameObject("Sky arrivals · 300 m").transform; t.SetParent(outside, false); t.localPosition = ShaftAt + new Vector3(0, y, ShaftHZ);
            B(t, "Landing deck", new Vector3(0, -.4f, 6), new Vector3(16, .8f, 12), K.BlackStone, .15f);
            B(t, "Deck inlay", new Vector3(0, .01f, 6), new Vector3(15, .02f, 11), K.DecoFloor, 0, false);
            B(t, "Deck edge light", new Vector3(0, -.05f, 12.05f), new Vector3(16, .06f, .06f), K.Champagne, 0, false);
            foreach (var s in new[] { -1, 1 }) B(t, "Deck edge light", new Vector3(s * 8.03f, -.05f, 6), new Vector3(.06f, .06f, 12), K.Champagne, 0, false);
            B(t, "Arrival canopy", new Vector3(0, 6.4f, 3), new Vector3(14, .4f, 6), K.DarkBronze, .1f, false);
            B(t, "Canopy fascia", new Vector3(0, 6.4f, 6.05f), new Vector3(14.1f, .7f, .1f), K.Gold, .02f, false);
            foreach (var s in new[] { -1, 1 })
            {
                K.Shape(t, "Canopy column", K.Column(.2f, 6.2f), new Vector3(s * 6.6f, 0, 5.6f), K.Bronze, null, null, true);
                var leaf = B(t, "Arrival door", new Vector3(s * .8f, 1.5f, .25f), new Vector3(1.6f, 3, .08f), K.SmokedGlass, .01f);
                leaf.gameObject.AddComponent<SlideDoor>().travel = s * 1.5f;
            }
            foreach (var x in new[] { -4f, 4 }) K.Lamp(t, new Vector3(x, 6, 3), 1500, 12, K.Warm, LightType.Spot, Vector3.down, 90);
            var sign = Lettering.Build("SKY ARRIVALS", .55f, K.Gold, K.Glow("letter halo", new Color(1f, .8f, .5f) * 1.6f));
            sign.SetParent(t, false); sign.localPosition = new Vector3(0, 5.3f, .3f);
            Spawn(t, "bodyguard", new Vector3(5.5f, 0, 9.5f), 180, "Sky arrivals valet");
        }

        // ---------- the scenic elevator: lobby to the Skydeck skybridge ----------
        void ScenicElevator()
        {
            var deck = Landmarks.Instance ? Landmarks.Instance.SkydeckCentre : new Vector3(0, 513, 0);
            var bridgeZ = (deck.z - 18f) + 7.8f;   // TwinTowers' skybridge line
            var lower = new Vector3(Origin.x + 17, FL, bridgeZ - 3.7f);
            float travel = deck.y - FL;
            if (NewTowers) VerticalLift.CreateStops(lobby, lower, new[] { 0f, SF - FL }, Quaternion.Euler(0, 180, 0), new[] { "Grand lobby", "Floor 3 · Scallywag Tattoo Co." });   // the tower elevators serve the rest
            else VerticalLift.CreateStops(lobby, lower, new[] { 0f, SF - FL, travel }, Quaternion.Euler(0, 180, 0), new[] { "Grand lobby", "Floor 3 · Scallywag Tattoo Co.", "Skydeck skybridge" });
            foreach (var l in lobby.GetComponentsInChildren<VerticalLift>()) ShopLift = l;
            // the glass-and-bronze car housing in the lobby and the glazed shaft up the face of the HQ tower
            var local = lower - Origin;
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 })
                B(outside, "Elevator shaft post", new Vector3(local.x + sx * 1.55f, (FL + (NewTowers ? CEIL : deck.y)) / 2, local.z + sz * 1.75f), new Vector3(.16f, (NewTowers ? CEIL : deck.y) - FL, .16f), K.Bronze, .03f, false);
            B(outside, "Elevator glazing", new Vector3(local.x + 1.58f, (ROOF + deck.y) / 2, local.z), new Vector3(.03f, deck.y - ROOF, 3.4f), K.SmokedGlass, 0, false);
            for (float y = ROOF + 4; y < deck.y; y += 8)
                B(outside, "Shaft ring", new Vector3(local.x, y, local.z), new Vector3(3.3f, .14f, 3.7f), K.Bronze, .03f, false);
            var sign = Lettering.Build(NewTowers ? "FLOOR 3 · TATTOO" : "SKYDECK", .32f, K.Gold, K.Glow("letter halo", new Color(1f, .8f, .5f) * 1.6f));
            sign.SetParent(lobby, false); sign.localPosition = new Vector3(local.x, FL + 3.4f, local.z + 1.9f);
        }

        // ---------- people ----------
        GameObject Spawn(Transform p, string id, Vector3 local, float yaw, string role, float seat = -1)
        {
            var cast = CharacterCatalog.Instance; if (!cast) return null;
            if (cast.Get(id) == null || !cast.Get(id).prefab) id = CharacterCatalog.StreetCivilians.Length > 0 ? CharacterCatalog.StreetCivilians[Mathf.Abs(role.GetHashCode()) % CharacterCatalog.StreetCivilians.Length] : id;
            var world = p.TransformPoint(local);
            var go = cast.Spawn(id, world, p.rotation * Quaternion.Euler(0, yaw, 0), p); if (!go) return null;
            go.name = role;
            var an = go.GetComponentInChildren<Animator>(); if (an) { an.SetBool("Grounded", true); an.SetFloat("Speed", 0); an.cullingMode = AnimatorCullingMode.CullCompletely; }
            if (seat >= 0) { var poser = go.AddComponent<HumanPoser>(); poser.seatHeight = seat; }
            people.Add(go); return go;
        }
        string Civilian(int i) => CharacterCatalog.StreetCivilians.Length > 0 ? CharacterCatalog.StreetCivilians[(i * 7 + 3) % CharacterCatalog.StreetCivilians.Length] : "dex";
        string Scallywag(int i)
        {
            var cast = CharacterCatalog.Instance; var list = new List<string>();
            if (cast) foreach (var c in cast.characters) if (c != null && c.prefab && c.faction == Factions.Scallywags && !Factions.Invincible(c.id) && c.id != "proph") list.Add(c.id);
            return list.Count > 0 ? list[i % list.Count] : Civilian(i);
        }

        void Staff()
        {
            // lobby: doormen, reception, the concierge, security in black, a few residents
            Spawn(lobby, "bodyguard", new Vector3(-3.5f, FL, PZ - 1.6f), 180, "Lobby security");
            Spawn(lobby, "bodyguard", new Vector3(5.5f, FL, PZ - 1.6f), 180, "Lobby security");
            Spawn(lobby, Civilian(1), new Vector3(-9, FL, 10.9f), 0, "Receptionist");
            Spawn(lobby, Civilian(2), new Vector3(-6.6f, FL, 10.9f), 0, "Receptionist");
            Spawn(lobby, Civilian(3), new Vector3(13, FL, 10.9f), 0, "Concierge");
            Spawn(lobby, Civilian(4), new Vector3(-10.25f, FL, -.4f), 90, "Resident", .46f);
            Spawn(lobby, Civilian(5), new Vector3(-10.25f, FL, 1.9f), 90, "Resident", .46f);
            Spawn(lobby, Scallywag(0), new Vector3(16.5f, FL, 3.2f), 250, "Scallywag member");
            Spawn(lobby, Scallywag(1), new Vector3(15.4f, FL, 4.1f), 70, "Scallywag member");
            Spawn(lobby, Civilian(6), new Vector3(-15.5f, FL + 6, -20.5f), 0, "Executive on the mezzanine");
            // the forecourt
            Spawn(outside, "bodyguard", new Vector3(-32, 0, PZ + 7), 200, "Valet");
            Spawn(outside, "bodyguard", new Vector3(-2.5f, FL, PZ + .2f), 0, "Doorman");
            Spawn(outside, "bodyguard", new Vector3(4.5f, FL, PZ + .2f), 0, "Doorman");
            StaffInteriors();
        }

        // ---------- lobby music: a quiet piano trio, synthesised once ----------
        void Music()
        {
            var clip = PianoTrio();
            var a = new GameObject("Lobby music"); a.transform.SetParent(lobby, false); a.transform.localPosition = new Vector3(1, FL + 6, 0);
            var s = a.AddComponent<AudioSource>(); s.clip = clip; s.loop = true; s.spatialBlend = .85f; s.minDistance = 14; s.maxDistance = 46; s.rolloffMode = AudioRolloffMode.Linear; s.volume = .32f; s.Play();
            var b = new GameObject("Members' Room piano"); b.transform.SetParent(lobby, false); b.transform.localPosition = new Vector3(-25, FL + 1.2f, 14);
            var s2 = b.AddComponent<AudioSource>(); s2.clip = clip; s2.loop = true; s2.spatialBlend = 1; s2.minDistance = 4; s2.maxDistance = 22; s2.rolloffMode = AudioRolloffMode.Linear; s2.volume = .28f; s2.time = 9; s2.Play();
        }

        static AudioClip trio;
        // ii-V-I-VI in C at 66 bpm: soft piano voicings (decaying partials), a walking upright bass, brushes.
        static AudioClip PianoTrio()
        {
            if (trio) return trio;
            const int rate = 32000; float beat = 60f / 66; int bars = 8; int n = (int)(rate * beat * 4 * bars); var d = new float[n];
            int[][] chords = { new[] { 50, 53, 57, 60, 64 }, new[] { 43, 53, 57, 59, 64 }, new[] { 48, 52, 55, 59, 62 }, new[] { 45, 52, 55, 58, 61 } };   // Dm9, G13, Cmaj9, A7b9
            int[][] walk = { new[] { 38, 41, 45, 44 }, new[] { 43, 47, 50, 49 }, new[] { 36, 40, 43, 42 }, new[] { 33, 37, 40, 39 } };
            float Hz(int m) => 440f * Mathf.Pow(2, (m - 69) / 12f);
            var rnd = new System.Random(7);
            void Note(float at, float f, float vel, float len, bool piano)
            {
                int s = (int)(at * rate), e = Mathf.Min(n, s + (int)(len * rate));
                for (int i = s; i < e; i++)
                {
                    float t = (i - s) / (float)rate; float env = piano ? Mathf.Exp(-t * 1.6f) * Mathf.Min(1, t * 400) : Mathf.Exp(-t * 3f) * Mathf.Min(1, t * 200);
                    float w = piano ? Mathf.Sin(2 * Mathf.PI * f * t) + .45f * Mathf.Sin(4 * Mathf.PI * f * t) * Mathf.Exp(-t * 2) + .18f * Mathf.Sin(6 * Mathf.PI * f * t) * Mathf.Exp(-t * 3)
                                    : Mathf.Sin(2 * Mathf.PI * f * t) + .3f * Mathf.Sin(4 * Mathf.PI * f * t);
                    d[i] += w * env * vel;
                }
            }
            for (int bar = 0; bar < bars; bar++)
            {
                var ch = chords[bar % 4]; float b0 = bar * 4 * beat;
                // comping: a chord on 1 and a lighter one on the "and" of 2
                foreach (var (offset, vel) in new[] { (0f, .055f), (1.5f, .035f) })
                    for (int k = 1; k < ch.Length; k++) Note(b0 + offset * beat + k * .012f, Hz(ch[k]), vel * (0.9f + (float)rnd.NextDouble() * .2f), beat * 2.6f, true);
                // a little melody on top in the second half
                if (bar % 2 == 1) foreach (var (o, m) in new[] { (0f, ch[4] + 12), (1f, ch[3] + 12), (2.5f, ch[2] + 12) }) Note(b0 + o * beat, Hz(m), .04f, beat * 1.5f, true);
                for (int q = 0; q < 4; q++) Note(b0 + q * beat, Hz(walk[bar % 4][q]), .16f, beat * .95f, false);
                // brushes: a soft noise swish on 2 and 4
                foreach (var q in new[] { 1, 3 })
                {
                    int s = (int)((b0 + q * beat) * rate);
                    for (int i = 0; i < rate * .18f && s + i < n; i++) d[s + i] += ((float)rnd.NextDouble() * 2 - 1) * .018f * Mathf.Exp(-i / (rate * .06f));
                }
            }
            float peak = 0; foreach (var v in d) peak = Mathf.Max(peak, Mathf.Abs(v)); if (peak > 0) for (int i = 0; i < n; i++) d[i] = d[i] / peak * .8f;
            trio = AudioClip.Create("Scallywag lobby trio", n, 1, rate, false); trio.SetData(d, 0); return trio;
        }

        // Test hooks
        public static string Where(string spot)
        {
            var o = Origin; return spot switch
            {
                "front" => $"{o.x + 1} {o.z + PZ + 26}",
                "lobby" => $"{o.x + 1} {o.z + 15}",
                _ => "front lobby lounge studio office"
            };
        }
    }
}

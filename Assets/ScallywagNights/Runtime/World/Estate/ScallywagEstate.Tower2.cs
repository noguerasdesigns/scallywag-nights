// Scallywag Tower 2 (Operations), floors 1-49: first-pass interiors on the same plate as Tower 1, 52.5 m east, inside the
// Skydeck tower. Floors 1-3 stand at FL + (n - 1) * 5.2, floors 4+ match Tower 1 (ROOF + (n - 4) * FloorH).
// Floor 50 is the VIP office; the rooftop is the Skydeck. Directory: the master plan's Tower 2 list.
// First passes: functional equipment, materials and signage for each department; no people yet.
using System.Collections.Generic;
using UnityEngine;
using K = ScallywagNights.World.ArchKit;
using O = ScallywagNights.World.OfficeKit;

namespace ScallywagNights.World
{
    public sealed partial class ScallywagEstate
    {
        internal static string Tower2Name(int n)
        {
            string[] names = { "", "Grand corporate lobby", "Mezzanine · visitor services", "Security headquarters", "Personnel & administration",
                "General supply warehouse", "Emergency equipment & spares", "Long-term emergency reserves", "Energy generation", "Energy storage & distribution",
                "Emergency power & infrastructure", "Water purification", "Water recycling & treatment", "Water storage & distribution", "Hydroponic vegetables",
                "Fruit & greenhouse", "Vertical farming", "Aquaponics & alt. food", "Seed vault & agri research", "Food processing",
                "Refrigerated food storage", "Hospital & emergency", "Surgical suites", "Regeneration & cybernetics", "Research laboratories",
                "Biological & medical research", "Advanced materials", "Robotics development", "Cybernetic engineering", "AI development",
                "Alien technology research", "Advanced energy research", "Veyr technology analysis", "Engineering & fabrication", "Technology development",
                "Prototype manufacturing", "Hover vehicle development", "Vehicle testing & maintenance", "Main armory", "Equipment & armor storage",
                "Indoor firearm range", "Shooting simulation", "Hand-to-hand combat", "Superpower testing", "Intelligence & surveillance",
                "Communications & data center", "Aerial vehicle hangar", "Executive offices", "Conference & operations", "Strategic war room",
                "VIP office · skybridge", "Skydeck (rooftop)" };
            return n >= 1 && n < names.Length ? names[n] : "Floor " + n;
        }

        internal Transform BuildTower2Floor(int n)
        {
            fr = new System.Random(n * 104729 + 7); fy = FloorY(2, n); fdx = Tower2DX; ftower = 2; fclear = n <= 3 ? 4.6f : 6f;
            floorRoot = new GameObject($"Tower 2 · Floor {n} · {Tower2Name(n)}").transform; floorRoot.SetParent(root, false);
            var t0 = Time.realtimeSinceStartup;
            FloorShell(n);
            // operations floors read as working facilities: an epoxy floor over the shell's finish (offices and the lobby keep stone)
            bool office = n <= 4 || n >= 44 || n == 34;
            if (!office) F("Epoxy floor", P(5, .004f, 0), new Vector3(21.0f, .008f, 21.8f), Epoxy);
            var accent = DeptColour(n);
            F("Dept stripe", P(5, .01f, 8.7f), new Vector3(6, .006f, .12f), K.Glow("dept " + n, accent * 1.2f));
            Sign(floorRoot, "SCALLYWAG INDUSTRIES", .09f, P(5, 3.75f, CZ1 + .2f), 0, K.Glow("dept sign " + n, accent * 1.4f), null);
            switch (n)
            {
                case 1: CorporateLobby(); break;
                case 2: VisitorServices(); break;
                case 3: OpsRoom(true); break;
                case 4: Offices(false); break;
                case 5: case 6: case 7: Warehouse(n); break;
                case 8: Generators(); break;
                case 9: Batteries(); break;
                case 10: OpsRoom(false); break;
                case 11: case 12: case 13: Water(n); break;
                case 14: case 16: GrowRacks(n == 16); break;
                case 15: Greenhouse(); break;
                case 17: Aquaponics(); break;
                case 18: SeedVault(); break;
                case 19: FoodProcessing(); break;
                case 20: ColdStorage(); break;
                case 21: Ward(); break;
                case 22: Surgery(); break;
                case 23: Pods(new Color(.3f, .8f, 1f)); break;
                case 24: case 25: Labs(n == 25); break;
                case 26: MaterialsLab(); break;
                case 27: case 28: Robotics(n == 28); break;
                case 29: case 45: ServerHall(n == 29); break;
                case 30: case 32: Containment(n == 32); break;
                case 31: Reactor(); break;
                case 33: case 35: Fabrication(n == 35); break;
                case 34: Offices(true); break;
                case 36: case 37: case 46: VehicleBay(n); break;
                case 38: case 39: Armory(n == 39); break;
                case 40: Range(); break;
                case 41: case 43: SimChamber(n == 43); break;
                case 42: Dojo(); break;
                case 44: OpsRoom(true); break;
                case 47: Offices(false); break;
                case 48: Conference(false); break;
                case 49: Conference(true); break;
            }
            O.Combine(floorRoot, tr => { for (var x = tr; x && x != floorRoot; x = x.parent) if (x.name.StartsWith("Lettering")) return true; return false; });
            Debug.Log($"[tower2] floor {n} ({Tower2Name(n)}) built in {(Time.realtimeSinceStartup - t0) * 1000:0} ms");
            return floorRoot;
        }

        static Material Epoxy => O.Lit("Epoxy floor", new Color(.09f, .095f, .1f), .75f, 0);
        static Material Steel => O.Lit("Brushed steel", new Color(.55f, .56f, .58f), .7f, 1);
        static Material Titanium => O.Lit("Dark titanium", new Color(.12f, .12f, .13f), .6f, 1);
        static Material WhiteEnamel => O.Lit("White enamel", new Color(.82f, .83f, .84f), .6f, 0);
        static Color DeptColour(int n) => n <= 4 ? new Color(1f, .75f, .4f) : n <= 7 ? new Color(1f, .6f, .2f) : n <= 10 ? new Color(1f, .85f, .2f) : n <= 13 ? new Color(.2f, .6f, 1f)
            : n <= 20 ? new Color(.3f, 1f, .4f) : n <= 23 ? new Color(.9f, .95f, 1f) : n <= 29 ? new Color(.4f, .8f, 1f) : n <= 32 ? new Color(.6f, .3f, 1f)
            : n <= 37 ? new Color(1f, .5f, .2f) : n <= 43 ? new Color(1f, .2f, .15f) : new Color(1f, .75f, .4f);

        // the usable spots round the core: two rows in the south band, a column in each side band, the north corners
        IEnumerable<(Vector3 at, float yaw)> Spots(float px, bool sides = true, bool corners = true, bool south = true, bool ring = true)
        {
            // the outer ring of the 60 m plate: two rows along the north and south glass, two columns along east and west
            if (ring)
            {
                for (float x = -19f; x <= 29.1f; x += Mathf.Max(px, 1.8f)) foreach (var (z, yaw) in new[] { (-24.5f, 0f), (-18.5f, 180f), (18.5f, 0f), (24.5f, 180f) }) yield return (P(x, 0, z), yaw);
                for (float z = -13f; z <= 13.1f; z += Mathf.Max(px, 1.8f)) foreach (var (x, yaw) in new[] { (-19.5f, 90f), (-13f, -90f), (23f, 90f), (29.5f, -90f) }) yield return (P(x, 0, z), yaw);
            }
            if (south) for (float x = -3.8f; x <= 13.9f; x += px) { yield return (P(x, 0, -9.3f), 0); yield return (P(x, 0, -7.0f), 180); }
            if (sides) for (float z = -3.6f; z <= 3.7f; z += px) { yield return (P(-3.0f, 0, z), 90); yield return (P(13.0f, 0, z), -90); }
            if (corners) foreach (var x in new[] { -3.2f, 13.2f }) yield return (P(x, 0, 8.7f), 180);
        }
        Transform Q(Vector3 at, float yaw) { var g = new GameObject("Unit").transform; g.SetParent(floorRoot, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0, yaw, 0); return g; }
        void Bk(Transform g, string n, Vector3 c, Vector3 s, Material m, bool solid = false) { K.Block(g, n, c, s, m, .01f, false); if (solid) Solid(g, c, s); }
        Material Glow(string n, Color c, float k = 1.4f) => K.Glow(n, c * k);

        // ---------------------------------------------------------------- shared pieces
        void Desk(Vector3 at, float yaw, bool screens = true)
        {
            var g = Q(at, yaw);
            Bk(g, "Desk", new Vector3(0, .37f, 0), new Vector3(1.6f, .74f, .8f), O.Ebony, true);
            Bk(g, "Desk top", new Vector3(0, .755f, 0), new Vector3(1.65f, .03f, .82f), Titanium);
            if (screens) foreach (var x in new[] { -.36f, .36f }) { Bk(g, "Monitor", new Vector3(x, 1.08f, -.25f), new Vector3(.6f, .36f, .03f), Titanium); Bk(g, "Screen", new Vector3(x, 1.08f, -.232f), new Vector3(.56f, .32f, .005f), Glow("screen", new Color(.25f, .5f, .7f), .7f)); }
            VipOffice.ExecChair(g, "Desk chair", new Vector3(0, 0, .75f), 180, O.BlackTuft, O.BlackHide, .7f, true);
        }
        void Rack(Vector3 at, float yaw, float w, float h, int rows, System.Func<int, Material> crate)
        {
            var g = Q(at, yaw);
            foreach (var x in new[] { -w / 2, w / 2 }) foreach (var z in new[] { -.45f, .45f }) Bk(g, "Upright", new Vector3(x, h / 2, z), new Vector3(.08f, h, .08f), O.Lit("Rack orange", new Color(.8f, .35f, .08f), .4f, 0));
            for (int r = 0; r < rows; r++)
            {
                float y = .15f + r * (h - .2f) / rows; Bk(g, "Beam", new Vector3(0, y, 0), new Vector3(w, .06f, 1.0f), Titanium);
                for (float x = -w / 2 + .45f; x < w / 2 - .3f; x += .85f) if (fr.NextDouble() < .85) Bk(g, "Crate", new Vector3(x, y + .3f, 0), new Vector3(.75f, .55f, .8f), crate(fr.Next(3)));
            }
            Solid(g, new Vector3(0, h / 2, 0), new Vector3(w, h, 1.0f));
        }
        void Tank(Vector3 at, float r, float h, Material m, Color? band = null)
        {
            K.Shape(floorRoot, "Tank", K.Lathe($"tank {r} {h}", new[] { new Vector2(r, 0), new Vector2(r, h), new Vector2(r * .7f, h + r * .25f), new Vector2(0, h + r * .3f) }, 32), at, m, null, null, true);
            if (band.HasValue) K.Shape(floorRoot, "Tank band", K.Lathe($"band {r}", new[] { new Vector2(r + .02f, 0), new Vector2(r + .02f, .08f) }, 32), at + Vector3.up * h * .6f, Glow("band", band.Value, 2));
        }
        void Pipe(Vector3 a, Vector3 b, float r, Material m) => O.Put(floorRoot, "Pipe", O.Tube($"pipe {r}", new List<Vector3> { Vector3.zero, b - a }, r, 10), m, a);
        void Console(Vector3 at, float yaw, Color c)
        {
            var g = Q(at, yaw);
            Bk(g, "Console", new Vector3(0, .5f, 0), new Vector3(1.4f, 1.0f, .7f), Titanium, true);
            K.Block(g, "Console face", new Vector3(0, 1.05f, .1f), new Vector3(1.3f, .04f, .5f), Glow("console " + c, c, .9f), 0, false, Quaternion.Euler(-25, 0, 0));
        }
        void WallScreens(float z, Color c)
        {   // a monitor wall on the south glass
            for (int i = 0; i < 6; i++) for (int r = 0; r < 2; r++)
                {
                    F("Wall screen", P(-1.5f + i * 2.1f, 1.7f + r * 1.15f, z), new Vector3(2.0f, 1.1f, .05f), Titanium);
                    F("Wall screen glow", P(-1.5f + i * 2.1f, 1.7f + r * 1.15f, z + .03f), new Vector3(1.9f, 1.0f, .01f), Glow("wall screen " + ((i + r) % 3), Color.Lerp(c, new Color(.2f, .3f, .45f), ((i * 3 + r) % 3) * .3f), .8f));
                }
        }

        // ---------------------------------------------------------------- floors
        void CorporateLobby()
        {
            Counter(P(1.5f, 0, -8.6f), P(8.5f, 0, -8.6f), 1.1f, Titanium, O.Marble);
            Sign(floorRoot, "SCALLYWAG INDUSTRIES", .55f, P(5, 2.9f, -10.6f), 0, K.Gold, K.Glow("corp halo", new Color(1f, .8f, .5f) * 1.8f));
            WallScreens(-10.55f, new Color(.3f, .6f, .9f));
            foreach (var x in new[] { -2.5f, 12.5f }) { VipOffice.Chesterfield(floorRoot, "Waiting", P(x, 0, -2f), x < 5 ? 90 : -90, O.BlackTuft, O.BlackHide, 2.6f, 3); VipOffice.CoffeeTable(floorRoot, P(x + (x < 5 ? 1.3f : -1.3f), 0, -2f)); }
            for (int i = 0; i < 4; i++) { F("Security gate", P(1.4f + i * 2.4f, .55f, -4.9f), new Vector3(.2f, 1.1f, .9f), Titanium, true); F("Gate glass", P(2.6f + i * 2.4f - 1.2f + .6f, .7f, -4.9f), new Vector3(.02f, .6f, .8f), O.Clear); }
            Plant(P(-4.5f, 0, -10f), 1.3f); Plant(P(14.5f, 0, -10f), 1.3f);
        }
        void VisitorServices()
        {
            for (int i = 0; i < 4; i++) Desk(P(-2.5f + i * 5f, 0, -8.6f), 0);
            Sign(floorRoot, "VISITOR REGISTRATION", .22f, P(5, 3.6f, -10.6f), 0, K.Gold, null);
            VipOffice.Chesterfield(floorRoot, "Waiting", P(-2.8f, 0, 1f), 90, O.Cognac, O.CognacPlain, 3f, 3);
            VipOffice.Chesterfield(floorRoot, "Waiting", P(12.8f, 0, 1f), -90, O.Cognac, O.CognacPlain, 3f, 3);
        }
        void OpsRoom(bool security)
        {
            WallScreens(-10.55f, security ? new Color(.9f, .3f, .2f) : new Color(1f, .8f, .3f));
            for (int i = 0; i < 4; i++) for (int r = 0; r < 2; r++) Desk(P(-2.5f + i * 5f, 0, -8.6f + r * 2.0f), 0);
            foreach (var (at, yaw) in new[] { (P(-3f, 0, 0), 90f), (P(13f, 0, 0), -90f) }) Console(at, yaw, security ? new Color(.9f, .3f, .2f) : new Color(1f, .8f, .3f));
            Sign(floorRoot, security ? "SECURITY OPERATIONS" : "INFRASTRUCTURE CONTROL", .26f, P(5, 3.9f, -10.5f), 0, K.Gold, null);
        }
        void Offices(bool dev)
        {
            for (int i = 0; i < 4; i++) for (int r = 0; r < 2; r++) Desk(P(-2.5f + i * 5f, 0, -9.2f + r * 2.2f), 0);
            Partition(FX0, -1f, CX0, -1f, O.Clear, -2.9f, 1f); Partition(CX1, -1f, FX1, -1f, O.Clear, 12.9f, 1f);
            Desk(P(-3f, 0, -3f), 90); Desk(P(13f, 0, -3f), -90);
            VipOffice.Chesterfield(floorRoot, "Breakout", P(-2.8f, 0, 2.5f), 90, O.Espresso, O.EspressoPlain, 2.4f, 3);
            Sign(floorRoot, dev ? "TECHNOLOGY DEVELOPMENT" : "ADMINISTRATION", .22f, P(5, 3.7f, -10.6f), 0, K.Gold, null);
        }
        void Warehouse(int n)
        {
            var crates = new[] { O.Lit("Crate wood", new Color(.5f, .38f, .22f), .3f, 0), O.Lit("Crate black", new Color(.05f, .05f, .05f), .4f, 0), O.Lit(n == 6 ? "Crate red" : "Crate olive", n == 6 ? new Color(.5f, .06f, .04f) : new Color(.22f, .25f, .14f), .4f, 0) };
            foreach (var z in new[] { -9.6f, -6.6f }) Rack(P(5, 0, z), 0, 19, 3.6f, 4, i => crates[i]);
            foreach (var x in new[] { -3.2f, 13.2f }) Rack(P(x, 0, 0), 90, 9, 3.4f, 3, i => crates[(i + 1) % 3]);
            F("Forklift body", P(9.8f, .6f, 8.6f), new Vector3(1.2f, 1.0f, 2.0f), O.Lit("Forklift yellow", new Color(.85f, .62f, .05f), .5f, 0), true);
            F("Forklift mast", P(9.8f, 1.4f, 7.5f), new Vector3(.9f, 2.6f, .12f), O.Iron);
            if (n == 7) for (int i = 0; i < 8; i++) Tank(P(-4.5f + (i % 4) * .7f, 0, 8.2f + (i / 4) * .7f), .28f, .9f, O.Lit("Drum blue", new Color(.06f, .15f, .4f), .5f, 0));
        }
        void Generators()
        {
            for (int i = 0; i < 4; i++)
            {
                var at = P(-2.3f + i * 4.6f, 0, -8.6f);
                F("Generator", at + new Vector3(0, .9f, 0), new Vector3(3.4f, 1.8f, 1.8f), O.Lit("Generator green", new Color(.08f, .2f, .14f), .5f, .3f), true);
                F("Generator panel", at + new Vector3(0, 1.2f, .92f), new Vector3(1.0f, .5f, .02f), Glow("gen panel", new Color(.3f, 1f, .5f), .8f));
                Pipe(at + new Vector3(0, 1.8f, 0), at + new Vector3(0, 4.1f, 0), .18f, Steel);
            }
            Pipe(P(-4.5f, 3.9f, -8.6f), P(14.5f, 3.9f, -8.6f), .2f, Steel);
            foreach (var x in new[] { -3f, 13f }) for (int i = 0; i < 3; i++) F("Switchgear", P(x, 1.1f, -3.5f + i * 3f), new Vector3(.8f, 2.2f, 2.4f), Titanium, true);
            Sign(floorRoot, "ENERGY GENERATION", .26f, P(5, 3.6f, -10.6f), 0, K.Gold, null);
        }
        void Batteries()
        {
            foreach (var (at, yaw) in Spots(1.6f)) { var g = Q(at, yaw); Bk(g, "Battery cabinet", new Vector3(0, 1.1f, 0), new Vector3(1.2f, 2.2f, .9f), Titanium, true); Bk(g, "Charge bar", new Vector3(0, 1.6f, .46f), new Vector3(.9f, .06f, .01f), Glow("charge", new Color(.3f, 1f, .4f), 1.6f)); }
            Sign(floorRoot, "ENERGY STORAGE", .26f, P(5, 3.6f, -10.6f), 0, K.Gold, null);
        }
        void Water(int n)
        {
            var blue = new Color(.2f, .6f, 1f);
            if (n == 13) { for (int i = 0; i < 4; i++) Tank(P(-2.3f + i * 4.6f, 0, -8.3f), 1.7f, 3.4f, Steel, blue); }
            else if (n == 12) { foreach (var x in new[] { 0f, 10f }) { F("Basin", P(x, .45f, -8.2f), new Vector3(8, .9f, 4), O.Lit("Concrete", new Color(.4f, .4f, .41f), .2f, 0), true); F("Basin water", P(x, .86f, -8.2f), new Vector3(7.6f, .02f, 3.6f), PoolWater); } }
            else for (int i = 0; i < 6; i++) { Tank(P(-3.3f + i * 3.6f, 0, -9.2f), .7f, 2.6f, WhiteEnamel, blue); Tank(P(-3.3f + i * 3.6f, 0, -6.8f), .5f, 1.8f, Steel); }
            Pipe(P(-4.5f, 3.6f, -7.6f), P(14.5f, 3.6f, -7.6f), .16f, O.Lit("Pipe blue", new Color(.1f, .25f, .6f), .6f, 0));
            foreach (var x in new[] { -3f, 13f }) Console(P(x, 0, 0), x < 5 ? 90 : -90, blue);
            Sign(floorRoot, n == 11 ? "WATER PURIFICATION" : n == 12 ? "WATER RECYCLING" : "WATER STORAGE", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void GrowRacks(bool vertical)
        {
            var leaf = O.Lit("Leaf green", new Color(.12f, .4f, .1f), .3f, 0); var grow = Glow("grow light", new Color(1f, .3f, .9f), 1.2f);
            foreach (var (at, yaw) in Spots(2.4f, true, false))
            {
                var g = Q(at, yaw); int tiers = vertical ? 4 : 2;
                for (int t = 0; t < tiers; t++)
                {
                    float y = .5f + t * .85f;
                    Bk(g, "Grow tray", new Vector3(0, y, 0), new Vector3(2.0f, .12f, .8f), WhiteEnamel);
                    for (float x = -.8f; x <= .81f; x += .4f) Bk(g, "Plants", new Vector3(x, y + .14f, 0), new Vector3(.3f, .16f, .6f), leaf);
                    Bk(g, "Grow light", new Vector3(0, y + .65f, 0), new Vector3(1.9f, .03f, .15f), grow);
                }
                Solid(g, new Vector3(0, tiers * .45f, 0), new Vector3(2.0f, tiers * .9f, .8f));
            }
            K.Lamp(floorRoot, P(5, 3, -8), 1200, 12, new Color(1f, .5f, .9f));
            Sign(floorRoot, vertical ? "VERTICAL FARM" : "HYDROPONICS", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Greenhouse()
        {
            F("Soil beds", P(5, .3f, -8.2f), new Vector3(19, .6f, 4.2f), K.Soil, true);
            for (int i = 0; i < 8; i++) Plant(P(-3.5f + i * 2.5f, .6f, -8.2f), 1.2f);
            foreach (var x in new[] { -3f, 13f }) for (int i = 0; i < 3; i++) Plant(P(x, 0, -3 + i * 3), 1.1f);
            Sign(floorRoot, "GREENHOUSE", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Aquaponics()
        {
            for (int i = 0; i < 4; i++) { Tank(P(-2.3f + i * 4.6f, 0, -9.1f), 1.0f, 1.0f, O.Clear); F("Tank water", P(-2.3f + i * 4.6f, .8f, -9.1f), new Vector3(1.8f, .02f, 1.8f), PoolWater); }
            foreach (var (at, yaw) in Spots(2.4f, true, false)) if (at.z > -8) { var g = Q(at, yaw); Bk(g, "Grow bed", new Vector3(0, .5f, 0), new Vector3(2.0f, .3f, .8f), WhiteEnamel, true); Bk(g, "Greens", new Vector3(0, .7f, 0), new Vector3(1.9f, .14f, .7f), O.Lit("Leaf green", new Color(.12f, .4f, .1f), .3f, 0)); }
            Sign(floorRoot, "AQUAPONICS", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void SeedVault()
        {
            foreach (var x in new[] { -3f, 13f }) for (int i = 0; i < 4; i++) { F("Seed drawers", P(x, 1.1f, -3.6f + i * 2.4f), new Vector3(1.0f, 2.2f, 2.2f), Steel, true); }
            for (int i = 0; i < 4; i++) Desk(P(-2.3f + i * 4.6f, 0, -8.6f), 0);
            F("Vault door", P(5, 1.4f, -10.6f), new Vector3(2.6f, 2.6f, .2f), Titanium);
            K.Shape(floorRoot, "Vault wheel", O.Ring(.6f, .05f, 24, 8), P(5, 1.4f, -10.45f), K.Gold, Quaternion.Euler(90, 0, 0));
            Sign(floorRoot, "SEED VAULT", .26f, P(5, 3.7f, -10.6f), 0, K.Gold, null);
        }
        void FoodProcessing()
        {
            for (int i = 0; i < 4; i++) { F("Prep table", P(-2.3f + i * 4.6f, .45f, -7.2f), new Vector3(3.6f, .9f, 1.0f), Steel, true); }
            F("Conveyor", P(5, .8f, -9.6f), new Vector3(18, .12f, .7f), O.Iron, true);
            for (int i = 0; i < 16; i++) F("Package", P(-3.5f + i * 1.15f, .96f, -9.6f), new Vector3(.4f, .2f, .3f), O.Lit("Carton", new Color(.6f, .5f, .35f), .3f, 0));
            foreach (var x in new[] { -3f, 13f }) for (int i = 0; i < 2; i++) F("Oven", P(x, 1f, -2f + i * 3f), new Vector3(1.0f, 2.0f, 1.6f), Steel, true);
            Sign(floorRoot, "FOOD PROCESSING", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void ColdStorage()
        {
            var frost = O.Lit("Frost panel", new Color(.75f, .85f, .9f), .8f, 0);
            foreach (var z in new[] { -9.6f, -6.6f }) Rack(P(5, 0, z), 0, 19, 3.2f, 4, i => i == 0 ? WhiteEnamel : O.Lit("Carton", new Color(.6f, .5f, .35f), .3f, 0));
            foreach (var x in new[] { -5.2f, 15.2f }) F("Cold wall", P(x, 2, 0), new Vector3(.06f, 4, 10), frost);
            K.Lamp(floorRoot, P(5, 3.5f, -8), 1200, 12, new Color(.7f, .85f, 1f));
            Sign(floorRoot, "COLD STORAGE  · -18°C", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Ward()
        {
            foreach (var (at, yaw) in Spots(2.6f))
            {
                var g = Q(at, yaw);
                Bk(g, "Bed frame", new Vector3(0, .4f, 0), new Vector3(1.0f, .5f, 2.1f), Steel, true); Bk(g, "Mattress", new Vector3(0, .7f, 0), new Vector3(.95f, .14f, 2.0f), WhiteEnamel);
                Bk(g, "Monitor", new Vector3(.7f, 1.5f, -.9f), new Vector3(.5f, .35f, .04f), Titanium); Bk(g, "Vitals", new Vector3(.7f, 1.5f, -.875f), new Vector3(.46f, .3f, .005f), Glow("vitals", new Color(.3f, 1f, .5f), .8f));
                Bk(g, "Curtain", new Vector3(-.75f, 1.2f, 0), new Vector3(.03f, 2.2f, 2.2f), O.Lit("Curtain blue", new Color(.3f, .4f, .5f), .2f, 0));
            }
            F("White floor", P(5, .006f, 0), new Vector3(21, .006f, 21.8f), WhiteEnamel);
            Sign(floorRoot, "SCALLYWAG MEDICAL", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Surgery()
        {
            foreach (var x in new[] { .5f, 9.5f })
            {
                F("Operating table", P(x, .85f, -8.2f), new Vector3(.8f, .12f, 2.2f), WhiteEnamel, true); F("Table column", P(x, .4f, -8.2f), new Vector3(.4f, .8f, .4f), Steel);
                K.Shape(floorRoot, "Surgical light", K.Lathe("surg light", new[] { new Vector2(.05f, .1f), new Vector2(.45f, 0), new Vector2(.45f, -.04f), new Vector2(0, -.04f) }, 24), P(x, 2.6f, -8.2f), WhiteEnamel);
                K.Lamp(floorRoot, P(x, 2.5f, -8.2f), 1500, 4, Color.white, LightType.Spot, Vector3.down, 50);
                Partition(x + 4.3f, FZ0, x + 4.3f, CZ0, O.Clear);
            }
            F("White floor", P(5, .006f, 0), new Vector3(21, .006f, 21.8f), WhiteEnamel);
            Sign(floorRoot, "SURGICAL SUITES", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Pods(Color c)
        {
            foreach (var (at, yaw) in Spots(2.6f))
            {
                K.Shape(floorRoot, "Regen pod", K.Lathe("regen pod", new[] { new Vector2(.6f, 0), new Vector2(.6f, .3f), new Vector2(.55f, 2.1f), new Vector2(.3f, 2.4f), new Vector2(0, 2.45f) }, 28), at, O.Clear, null, null, true);
                K.Shape(floorRoot, "Pod fluid", K.Lathe("pod fluid", new[] { new Vector2(.5f, .3f), new Vector2(.48f, 2.0f), new Vector2(0, 2.0f) }, 20), at, Glow("regen fluid", c, .6f));
                K.Shape(floorRoot, "Pod base", K.Lathe("pod base", new[] { new Vector2(.7f, 0), new Vector2(.7f, .3f), new Vector2(0, .3f) }, 28), at, Titanium);
            }
            Sign(floorRoot, "REGENERATION · CYBERNETICS", .24f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Labs(bool bio, bool south = true)
        {
            foreach (var (at, yaw) in Spots(3.2f, true, false, south))
            {
                var g = Q(at, yaw);
                Bk(g, "Lab bench", new Vector3(0, .45f, 0), new Vector3(2.6f, .9f, .9f), WhiteEnamel, true); Bk(g, "Bench top", new Vector3(0, .92f, 0), new Vector3(2.65f, .04f, .92f), Titanium);
                Bk(g, "Fume hood", new Vector3(-.6f, 1.6f, -.2f), new Vector3(1.2f, 1.3f, .5f), O.Clear); Bk(g, "Hood frame", new Vector3(-.6f, 2.3f, -.2f), new Vector3(1.25f, .12f, .55f), Steel);
                for (int i = 0; i < 5; i++) K.Shape(g, "Flask", K.Lathe("flask", new[] { new Vector2(.06f, 0), new Vector2(.07f, .08f), new Vector2(.02f, .18f), new Vector2(.02f, .24f), new Vector2(0, .24f) }, 12), new Vector3(.4f + i * .16f, .94f, .1f), Glow("reagent " + (i % 3), Color.HSVToRGB((i * .23f + (bio ? .3f : 0)) % 1, .7f, 1), .7f));
            }
            Sign(floorRoot, bio ? "BIOLOGICAL RESEARCH" : "RESEARCH LABORATORIES", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void MaterialsLab()
        {
            for (int i = 0; i < 4; i++) { var at = P(-2.3f + i * 4.6f, 0, -8.4f); F("Test rig frame", at + new Vector3(0, 1.3f, 0), new Vector3(1.6f, 2.6f, 1.2f), Titanium, true); F("Sample", at + new Vector3(0, 1.2f, 0), new Vector3(.3f, .9f, .3f), Glow("sample", new Color(.6f, .8f, 1f), .7f)); }
            Labs(false, false);
        }
        void Robotics(bool cyber)
        {
            foreach (var (at, yaw) in Spots(3.6f, true, false))
            {
                var g = Q(at, yaw);
                Bk(g, "Pedestal", new Vector3(0, .4f, 0), new Vector3(.8f, .8f, .8f), Titanium, true);
                if (!cyber)
                {
                    K.Block(g, "Arm lower", new Vector3(0, 1.3f, .1f), new Vector3(.22f, 1.1f, .22f), O.Lit("Robot orange", new Color(.9f, .4f, .05f), .5f, .2f), .03f, false, Quaternion.Euler(15, 0, 0));
                    K.Block(g, "Arm upper", new Vector3(0, 1.95f, .5f), new Vector3(.18f, .18f, .9f), O.Lit("Robot orange", new Color(.9f, .4f, .05f), .5f, .2f), .03f, false, Quaternion.Euler(-20, 0, 0));
                }
                else
                {
                    Bk(g, "Workbench", new Vector3(0, .9f, .9f), new Vector3(1.8f, .06f, .8f), Titanium);
                    Bk(g, "Cyber limb", new Vector3(0, .98f, .9f), new Vector3(.12f, .1f, .7f), Steel); Bk(g, "Limb glow", new Vector3(0, 1.04f, .9f), new Vector3(.03f, .02f, .6f), Glow("cyber", new Color(.3f, .8f, 1f), 2f));
                }
            }
            Sign(floorRoot, cyber ? "CYBERNETIC ENGINEERING" : "ROBOTICS", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void ServerHall(bool ai)
        {
            foreach (var (at, yaw) in Spots(1.0f, true, false)) { var g = Q(at, yaw); Bk(g, "Server rack", new Vector3(0, 1.1f, 0), new Vector3(.75f, 2.2f, 1.0f), Titanium, true); Bk(g, "Rack lights", new Vector3(0, 1.1f, .51f), new Vector3(.5f, 1.8f, .005f), Glow("rack leds", ai ? new Color(.6f, .3f, 1f) : new Color(.2f, .7f, 1f), .7f)); }
            if (ai) { K.Shape(floorRoot, "AI core", K.Lathe("ai core", new[] { new Vector2(.0f, 0), new Vector2(.6f, .6f), new Vector2(0, 1.2f) }, 24), P(5, 1.2f, 8.4f), Glow("ai core", new Color(.6f, .3f, 1f), 2.5f)); }
            Sign(floorRoot, ai ? "ARTIFICIAL INTELLIGENCE" : "DATA CENTER", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Containment(bool veyr)
        {
            var c = veyr ? new Color(.3f, 1f, .7f) : new Color(.6f, .3f, 1f);
            foreach (var x in new[] { -1.5f, 5f, 11.5f })
            {
                var at = P(x, 0, -8.2f);
                K.Shape(floorRoot, "Containment", K.Lathe("containment", new[] { new Vector2(1.1f, 0), new Vector2(1.1f, 3.2f), new Vector2(0, 3.2f) }, 32), at, O.Clear, null, null, true);
                K.Shape(floorRoot, "Containment ring", O.Ring(1.15f, .08f, 32, 8), at + Vector3.up * .1f, Titanium);
                K.Shape(floorRoot, "Containment ring", O.Ring(1.15f, .08f, 32, 8), at + Vector3.up * 3.1f, Titanium);
                K.Block(floorRoot, "Artifact", at + Vector3.up * 1.6f, new Vector3(.5f, .9f, .5f), Glow("artifact " + veyr, c, 2.2f), .1f, false, Quaternion.Euler(20, 35, 10));
                K.Lamp(floorRoot, at + Vector3.up * 1.6f, 500, 5, c);
            }
            foreach (var x in new[] { -3f, 13f }) for (int i = 0; i < 2; i++) Console(P(x, 0, -1.5f + i * 3), x < 5 ? 90 : -90, c);
            Sign(floorRoot, veyr ? "VEYR TECHNOLOGY ANALYSIS" : "ALIEN TECHNOLOGY RESEARCH", .24f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Reactor()
        {
            var c = new Color(1f, .6f, .2f);
            K.Shape(floorRoot, "Reactor ring", O.Ring(2.2f, .35f, 40, 12), P(5, 2.0f, -8.2f), Titanium, Quaternion.Euler(90, 0, 0));
            K.Shape(floorRoot, "Reactor core", K.Lathe("reactor core", new[] { new Vector2(0, -.9f), new Vector2(.8f, 0), new Vector2(0, .9f) }, 32), P(5, 2.0f, -8.2f), Glow("reactor", c, 3f));
            K.Lamp(floorRoot, P(5, 2, -7.5f), 2000, 9, c);
            foreach (var x in new[] { -3f, 13f }) for (int i = 0; i < 2; i++) Console(P(x, 0, -1.5f + i * 3), x < 5 ? 90 : -90, c);
            Sign(floorRoot, "ADVANCED ENERGY RESEARCH", .24f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Fabrication(bool prototype)
        {
            foreach (var (at, yaw) in Spots(3.6f, true, false))
            {
                var g = Q(at, yaw);
                Bk(g, "Machine", new Vector3(0, .9f, 0), new Vector3(2.0f, 1.8f, 1.2f), O.Lit("Machine grey", new Color(.3f, .32f, .34f), .5f, .4f), true);
                Bk(g, "Machine window", new Vector3(0, 1.1f, .61f), new Vector3(1.0f, .6f, .01f), O.Clear);
                Bk(g, "Machine status", new Vector3(.8f, 1.6f, .61f), new Vector3(.2f, .2f, .01f), Glow("machine status", new Color(1f, .6f, .2f), 1.2f));
            }
            Sign(floorRoot, prototype ? "PROTOTYPE MANUFACTURING" : "ENGINEERING & FABRICATION", .24f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void VehicleBay(int n)
        {
            var paint = O.Lit("Hovercar black", new Color(.03f, .03f, .035f), .92f, .6f);
            foreach (var x in n == 46 ? new[] { -1f, 5f, 11f } : new[] { 0f, 10f })
            {
                var at = P(x, 0, -8.1f);
                F("Bay pad", at + Vector3.up * .01f, new Vector3(4.6f, .02f, 4.2f), Glow("bay pad", new Color(1f, .6f, .2f), .3f));
                K.Block(floorRoot, "Hovercar body", at + new Vector3(0, .9f, 0), new Vector3(1.9f, .55f, 4.2f), paint, .25f, false);
                K.Block(floorRoot, "Hovercar canopy", at + new Vector3(0, 1.3f, -.2f), new Vector3(1.5f, .4f, 1.8f), O.Smoked, .2f, false);
                foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1.5f, 1.5f }) K.Shape(floorRoot, "Thruster", O.Ring(.3f, .07f, 20, 6), at + new Vector3(sx * .95f, .6f, sz), Glow("thruster", new Color(.3f, .7f, 1f), 1.5f));
                Solid(floorRoot, at + Vector3.up * .9f, new Vector3(2.0f, 1.2f, 4.3f));
            }
            Rack(P(-3.2f, 0, 0), 90, 8, 2.6f, 3, i => i == 0 ? Titanium : Steel);
            Sign(floorRoot, n == 46 ? "PRIVATE HANGAR" : n == 36 ? "HOVER VEHICLE DEVELOPMENT" : "VEHICLE TESTING", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Armory(bool storage, bool full = true)
        {
            // John Wick-style display: walnut and black steel cabinets with lit glass doors, weapons silhouetted inside
            foreach (var (at, yaw) in Spots(1.8f, true, false, full))
            {
                var g = Q(at, yaw);
                Bk(g, "Cabinet", new Vector3(0, 1.2f, 0), new Vector3(1.6f, 2.4f, .6f), K.Walnut, true);
                Bk(g, "Cabinet glass", new Vector3(0, 1.3f, .31f), new Vector3(1.4f, 2.0f, .01f), O.Clear);
                Bk(g, "Cabinet light", new Vector3(0, 2.25f, .2f), new Vector3(1.3f, .02f, .05f), Glow("armory light", new Color(1f, .78f, .5f), 3f));
                for (int r = 0; r < 4; r++)
                {
                    if (storage) Bk(g, "Armor plate", new Vector3(0, .6f + r * .45f, .12f), new Vector3(.6f, .35f, .12f), Titanium);
                    else { Bk(g, "Rifle", new Vector3(0, .6f + r * .45f, .2f), new Vector3(1.1f, .07f, .03f), O.Iron); Bk(g, "Stock", new Vector3(-.45f, .57f + r * .45f, .2f), new Vector3(.25f, .12f, .03f), K.WalnutPlain); }
                }
            }
            if (!full) return;
            Counter(P(-4f, 0, 8.8f), P(-1f, 0, 8.8f), .95f, K.Walnut, O.Lit("Leather top", new Color(.15f, .06f, .03f), .4f, 0));
            Sign(floorRoot, storage ? "EQUIPMENT & ARMOR" : "THE ARMORY", .3f, P(5, 3.9f, -10.6f), 0, K.Gold, K.Glow("armory halo", new Color(1f, .8f, .5f) * 1.2f));
        }
        void Range()
        {
            for (int i = 0; i < 6; i++)
            {
                float x = -3f + i * 3.4f;
                F("Lane divider", P(x - 1.7f, 1.1f, -8.6f), new Vector3(.08f, 2.2f, 3.6f), Titanium, true);
                F("Target", P(x, 1.4f, -10.5f), new Vector3(.6f, .9f, .02f), O.Paper);
                F("Target ring", P(x, 1.45f, -10.49f), new Vector3(.2f, .2f, .005f), O.Lit("Target red", new Color(.6f, .05f, .03f), .3f, 0));
                F("Shooting bench", P(x, .45f, -6.6f), new Vector3(1.6f, .9f, .6f), K.WalnutPlain, true);
            }
            Sign(floorRoot, "FIREARM RANGE", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void SimChamber(bool powers)
        {
            var c = powers ? new Color(1f, .3f, .2f) : new Color(.2f, .8f, 1f);
            F("Sim floor", P(5, .01f, -8.1f), new Vector3(20.4f, .01f, 5), Glow("sim floor " + powers, c, .15f));
            for (float x = -4.8f; x <= 14.8f; x += 1.2f) F("Grid line", P(x, .02f, -8.1f), new Vector3(.02f, .005f, 5), Glow("grid " + powers, c, 1.2f));
            for (float z = -10.6f; z <= -5.6f; z += 1.2f) F("Grid line", P(5, .02f, z), new Vector3(20.4f, .005f, .02f), Glow("grid " + powers, c, 1.2f));
            if (powers) Partition(FX0, CZ0 - .2f, CX0, CZ0 - .2f, O.Clear, -2.9f, 1.2f);
            foreach (var x in new[] { -3f, 13f }) Console(P(x, 0, 0), x < 5 ? 90 : -90, c);
            Sign(floorRoot, powers ? "SUPERPOWER TESTING" : "COMBAT SIMULATION", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Dojo()
        {
            F("Mats", P(5, .03f, -8.1f), new Vector3(16, .06f, 5), O.Lit("Mat blue", new Color(.05f, .07f, .12f), .2f, 0));
            for (int i = 0; i < 5; i++) { F("Bag", P(-3.5f + i * 4.6f > 14 ? 14 : -3.5f + i * 4.6f, 1.6f, -10.0f), new Vector3(.4f, 1.2f, .4f), O.BlackHide); F("Bag chain", P(-3.5f + i * 4.6f > 14 ? 14 : -3.5f + i * 4.6f, 3.0f, -10.0f), new Vector3(.03f, 1.6f, .03f), O.Iron); }
            F("Mirror wall", P(15.2f, 1.5f, 0), new Vector3(.03f, 2.6f, 10), K.Mirror);
            Shelves(P(-4.9f, 0, 0), 90, 4f, 1.2f, 2, (at, q) => F("Gloves", at + Vector3.up * .08f, new Vector3(.25f, .15f, .2f), O.Lit("Glove red", new Color(.5f, .04f, .03f), .4f, 0), false, q.eulerAngles.y));
            Sign(floorRoot, "COMBAT TRAINING", .26f, P(5, 3.9f, -10.6f), 0, K.Gold, null);
        }
        void Conference(bool war)
        {
            // the long table in the south band; the war room adds the holographic city, territory screens and lit weapons lockers
            F("Table", P(5, .74f, -8.2f), new Vector3(14, .08f, 2.4f), war ? K.BlackStone : O.Ebony, true);
            F("Table base", P(5, .37f, -8.2f), new Vector3(12, .7f, 1.2f), Titanium);
            for (int i = 0; i < 7; i++) foreach (var s in new[] { -1, 1 }) VipOffice.ExecChair(floorRoot, "Leadership chair", P(-.6f + i * 1.9f, 0, -8.2f + s * 1.7f), s > 0 ? 180 : 0, O.BlackTuft, O.BlackHide, .9f, true);
            VipOffice.ExecChair(floorRoot, "Head chair", P(-2.9f, 0, -8.2f), 90, O.Cognac, O.CognacPlain, 1.0f, true);
            if (war)
            {
                F("Holo map", P(5, .82f, -8.2f), new Vector3(10, .01f, 1.8f), Glow("holo city", new Color(.3f, .75f, 1f), .9f));
                string[] turf = { "BRICKELL · SCALLYWAGS", "LITTLE HAVANA · OCHO KINGS", "DOWNTOWN · THE DOGS", "EDGEWATER · THE DRAGONS", "OVERTOWN · OT BOYS", "PORT · POLICE" };
                for (int i = 0; i < 6; i++)
                {
                    F("Territory screen", P(-1.5f + i * 2.6f, 2.6f, -10.55f), new Vector3(2.4f, 1.3f, .05f), Titanium);
                    F("Territory glow", P(-1.5f + i * 2.6f, 2.6f, -10.52f), new Vector3(2.3f, 1.2f, .01f), Glow("turf " + i, i == 0 ? new Color(1f, .75f, .3f) : new Color(.6f, .15f, .12f), .7f));
                    Sign(floorRoot, turf[i], .07f, P(-1.5f + i * 2.6f, 2.6f, -10.5f), 0, K.Glow("turf text", Color.white * 1.2f), null);
                }
                Armory(false, false);   // the lit weapons lockers round the side bands
            }
            Sign(floorRoot, war ? "STRATEGIC WAR ROOM" : "OPERATIONS CENTER", .3f, P(5, 3.9f, -10.6f), 0, K.Gold, K.Glow("war halo", new Color(1f, .8f, .5f) * 1.2f));
        }
    }
}

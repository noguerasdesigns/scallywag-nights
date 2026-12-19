// Scallywag Tower 1, floors 4-49: first-pass interiors inside the HQ shaft, built one floor at a time (floor streaming).
// Floor n stands at ROOF + (n - 4) * FloorH in podium space; the plate is the shaft (x -5.6..15.6, z -11..11) round the
// elevator core (x -0.5..10.5, z -5.5..5.5), whose north face carries the elevator landing on every floor.
// Bands round the core: south (z -10.7..-5.5), west (x -5.3..-0.5), east (x 10.5..15.3), north either side of the landing.
// The directory follows the master plan (Tower 1 — Residences and Luxury Living). Floors 1, 2, 3 and 50 are the grand
// lobby, its mezzanine, Scallywag Tattoo Co. and the VIP office; TowerElevators carries the player between them all.
// These are first passes: architecture, materials and furniture, no people yet.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Game;
using K = ScallywagNights.World.ArchKit;
using O = ScallywagNights.World.OfficeKit;

namespace ScallywagNights.World
{
    public sealed partial class ScallywagEstate
    {
        internal const float FloorH = 9f;   // 50 floors that out-top the city (the Skyport crown is 420 m): double-height storeys
        float fclear = 6f;                  // this floor's clear height (Tower 2's floors 1-3 are lower)
        const float FX0 = -5.3f, FX1 = 15.3f, FZ0 = -10.7f, FZ1 = 10.7f, CX0 = -.5f, CX1 = 10.5f, CZ0 = -5.5f, CZ1 = 5.5f;
        internal static float FloorY(int n) => ROOF + (n - 4) * FloorH;
        internal const float Tower2DX = 86f;   // Tower 2: the same plan 86 m east (60 m towers, the 26 m VIP office bridge between)
        internal static float FloorY(int tower, int n) => tower == 2 && n <= 3 ? FL + (n - 1) * 5.2f : FloorY(n);
        internal static string TowerFloorName(int tower, int n) => tower == 2 ? Tower2Name(n) : Tower1Name(n);

        internal static string Tower1Name(int n)
        {
            switch (n)
            {
                case 1: return "Grand residential lobby";
                case 2: return "Lobby mezzanine · concierge";
                case 3: return "Scallywag Tattoo Co.";
                case 4: return "Barbershop & grooming";
                case 5: return "Designer clothing boutiques";
                case 6: return "Accessories & jewelry";
                case 7: return "Fine dining restaurant";
                case 8: return "Private dining · steakhouse";
                case 9: return "Cigar & whiskey club";
                case 10: return "Casino";
                case 11: return "Private cinema";
                case 12: return "Indoor pool & thermal spa";
                case 13: return "Sauna, massage & wellness";
                case 14: return "Fitness center";
                case 15: return "Sports & recreation";
                case 16: return "Luxury hotel rooms";
                case 17: return "Premium hotel rooms";
                case 18: return "Executive hotel suites";
                case 19: return "Presidential suites";
                case 46: return "Private Scallywag residences";
                case 47: return "Scallywag penthouses";
                case 48: return "Leadership penthouses";
                case 49: return "Private leadership lounge";
                case 50: return "VIP office · skybridge";
            }
            if (n >= 20 && n <= 29) return "Luxury residences";
            if (n >= 30 && n <= 39) return "Premium residences";
            if (n >= 40 && n <= 45) return "Executive residences";
            return "Floor " + n;
        }

        // ---------------------------------------------------------------- the shaft
        bool shaftOpened;
        // The HQ curtain wall was one solid box: give it thin walls instead so its floors can be walked.
        void OpenShaft()
        {
            if (shaftOpened) return; shaftOpened = true;
            var hq = outside ? outside.Find("Scallywag Industries Headquarters") : null; if (!hq) return;
            var cw = hq.Find("Curtain wall"); if (cw && cw.GetComponent<BoxCollider>() is { } box) Destroy(box);
            float h = top - ROOF, mid = ROOF + h / 2;
            foreach (var (c, s) in new[] { (new Vector3(-ShaftHX, mid, 0), new Vector3(.3f, h, ShaftHZ * 2)), (new Vector3(ShaftHX, mid, 0), new Vector3(.3f, h, ShaftHZ * 2)),
                                          (new Vector3(0, mid, -ShaftHZ), new Vector3(ShaftHX * 2, h, .3f)), (new Vector3(0, mid, ShaftHZ), new Vector3(ShaftHX * 2, h, .3f)) })
            { var g = new GameObject("Curtain wall collider"); g.transform.SetParent(hq, false); g.transform.localPosition = c; g.AddComponent<BoxCollider>().size = s; }
        }

        // ---------------------------------------------------------------- one floor
        System.Random fr;
        Transform floorRoot; float fy, fdx; int ftower = 1;
        internal Transform BuildTowerFloor(int tower, int n) => tower == 2 ? BuildTower2Floor(n) : BuildTower1Floor(n);
        internal Transform BuildTower1Floor(int n)
        {
            OpenShaft();
            fr = new System.Random(n * 7919 + 13); fy = FloorY(n); fdx = 0; ftower = 1; fclear = 6f;
            floorRoot = new GameObject($"Tower 1 · Floor {n} · {Tower1Name(n)}").transform; floorRoot.SetParent(root, false);
            var t0 = Time.realtimeSinceStartup;
            FloorShell(n);
            switch (n)
            {
                case 4: Barbershop(); break;
                case 5: Boutiques(false); break;
                case 6: Boutiques(true); break;
                case 7: Dining(false); break;
                case 8: Dining(true); break;
                case 9: CigarClub(); break;
                case 10: Casino(); break;
                case 11: Cinema(); break;
                case 12: PoolSpa(); break;
                case 13: Wellness(); break;
                case 14: Fitness(); break;
                case 15: Sports(); break;
                case 49: LeadershipLounge(); break;
                default:
                    if (n >= 16 && n <= 19) Hotel(n - 15);
                    else if (n >= 20 && n <= 45) Residences(n >= 40 ? 2 : n >= 30 ? 1 : 0);
                    else if (n >= 46 && n <= 48) Penthouse(n - 45);
                    break;
            }
            if (n != 12 && n != 50) RingLounges(n);
            if (n == 50) SkyLobby();
            O.Combine(floorRoot, tr => { for (var x = tr; x && x != floorRoot; x = x.parent) if (x.name.StartsWith("Lettering")) return true; return false; });
            Debug.Log($"[tower1] floor {n} ({Tower1Name(n)}) built in {(Time.realtimeSinceStartup - t0) * 1000:0} ms");
            return floorRoot;
        }
        internal Vector3 FloorArrival(int n) => ShopWorld(new Vector3(5, FloorY(n) + .05f, 7.2f));
        internal Vector3 FloorArrival(int tower, int n) => ShopWorld(new Vector3(5 + (tower == 2 ? Tower2DX : 0), FloorY(tower, n) + .05f, 7.2f));

        Vector3 P(float x, float y, float z) => new Vector3(x + fdx, fy + y, z);
        Transform F(string n, Vector3 c, Vector3 s, Material m, bool solid = false, float yaw = 0) => K.Block(floorRoot, n, c, s, m, .01f, false, yaw == 0 ? null : Quaternion.Euler(0, yaw, 0)).Also(solid ? s : Vector3.zero);
        void FSolid(Vector3 c, Vector3 s, float yaw = 0) => Solid(floorRoot, c, s, yaw);
        T Pick<T>(params T[] options) => options[fr.Next(options.Length)];
        float Rnd(float a, float b) => a + (float)fr.NextDouble() * (b - a);

        static Material PoolWater => O.Lit("Tower pool water", new Color(.03f, .17f, .2f), .97f, 0);
        Material floorMat, wallMat, accentMat;
        void FloorShell(int n)
        {
            // slab, finish, ceiling with a cove, the core with its two elevator doors, window mullions and sills
            const float ph = TowerHalf - .3f;   // the plate reaches the curtain wall
            K.Shape(floorRoot, "Floor slab", RoundedSlab(ph, ph, TowerR - .3f, -.31f, -.01f), Vector3.zero, K.BlackStone).localPosition = P(5, 0, 0);
            var sc = new GameObject("Slab collider"); sc.transform.SetParent(floorRoot, false); sc.transform.localPosition = P(5, -.16f, 0); sc.AddComponent<BoxCollider>().size = new Vector3(ph * 2, .3f, ph * 2);
            floorMat = n >= 46 ? Pick(K.Ivory, O.Marble) : n >= 16 ? Pick(O.Planks, K.WalnutPlain, K.Ivory, O.Marble) : Pick(O.Planks, K.DecoFloor, O.Marble);
            wallMat = Pick(K.Walnut, O.Panelling, K.Plaster);
            accentMat = Pick(K.Gold, K.Bronze);
            K.Shape(floorRoot, "Floor finish", RoundedSlab(ph - .02f, ph - .02f, TowerR - .32f, -.01f, 0), Vector3.zero, floorMat).localPosition = P(5, 0, 0);
            K.Shape(floorRoot, "Ceiling", RoundedSlab(ph, ph, TowerR - .3f, fclear, fclear + .1f), Vector3.zero, ftower == 2 && n > 4 && n < 44 ? O.Ceiling : n >= 16 ? K.Plaster : O.Ceiling).localPosition = P(5, 0, 0);
            K.Shape(floorRoot, "Cove light", RoundedTube(ph - .25f, ph - .25f, TowerR - .55f, fclear - .08f, fclear - .05f), Vector3.zero, O.Cove).localPosition = P(5, 0, 0);
            // core walls
            foreach (var (c, s) in new[] { (P(5, fclear / 2, CZ0), new Vector3(11, fclear, .3f)), (P(CX0, fclear / 2, 0), new Vector3(.3f, fclear, 11)), (P(CX1, fclear / 2, 0), new Vector3(.3f, fclear, 11)) })
                K.Block(floorRoot, "Core wall", c, s, wallMat, .01f, true);
            K.Block(floorRoot, "Core wall N", P(5, fclear / 2, CZ1), new Vector3(11, fclear, .3f), K.BlackStone, .01f, true);
            foreach (var x in new[] { 2.5f, 7.5f })
            {
                F("Elevator frame", P(x, 1.4f, CZ1 + .17f), new Vector3(1.9f, 2.9f, .04f), K.Gold);
                foreach (var s in new[] { -1, 1 }) F("Elevator door", P(x + s * .4f, 1.35f, CZ1 + .2f), new Vector3(.79f, 2.7f, .03f), K.DarkBronze);
                F("Floor indicator", P(x, 3.1f, CZ1 + .2f), new Vector3(.7f, .26f, .02f), K.Glow("lift indicator", new Color(1f, .7f, .35f) * 1.4f));
                Sign(floorRoot, n.ToString(), .16f, P(x, 3.1f, CZ1 + .22f), 0, K.Glow("lift digits", new Color(.05f, .02f, 0) * 1), null);
                F("Call panel", P(x + 1.1f, 1.2f, CZ1 + .19f), new Vector3(.18f, .32f, .02f), K.Gold);
            }
            Sign(floorRoot, $"{n}", .55f, P(5, 3.05f, CZ1 + .2f), 0, K.Gold, K.Glow("floor halo", new Color(1f, .8f, .5f) * 1.2f));
            Sign(floorRoot, TowerFloorName(ftower, n).ToUpper(), .13f, P(5, 2.55f, CZ1 + .2f), 0, K.Gold, null);
            Sign(floorRoot, "SCALLYWAG TOWER " + ftower, .07f, P(5, 2.33f, CZ1 + .2f), 0, K.Gold, null);
            // the landing: a rug and two consoles with lamps
            F("Landing rug", P(5, .008f, 7.3f), new Vector3(6.2f, .012f, 2.8f), RedRug(6.2f, 2.8f));
            VipOffice.Console(floorRoot, P(.9f, 0, 6.0f), 0); VipOffice.TableLamp(floorRoot, P(.9f, .82f, 6.0f), .9f);
            VipOffice.Console(floorRoot, P(9.1f, 0, 6.0f), 0); VipOffice.TableLamp(floorRoot, P(9.1f, .82f, 6.0f), .9f);
            // the glass line: bronze mullions every 3 m and a black marble sill
            // the glass line from inside: bronze mullions every 1.5 m on the straight runs, a black marble sill all round
            for (float a = -(TowerHalf - TowerR); a <= TowerHalf - TowerR + .01f; a += 1.5f)
                foreach (var (dx2, dz2, sx, sz) in new[] { (a, ph, .08f, .1f), (a, -ph, .08f, .1f), (ph, a, .1f, .08f), (-ph, a, .1f, .08f) })
                    F("Mullion", P(5 + dx2, fclear / 2, dz2), new Vector3(sx, fclear, sz), K.DarkBronze);
            K.Shape(floorRoot, "Sill", RoundedTube(ph, ph, TowerR - .3f, 0, .12f), Vector3.zero, K.BlackStone).localPosition = P(5, 0, 0);
            // light: a warm grid and the landing
            foreach (var (x, z) in new[] { (-3f, -8f), (5f, -8f), (13f, -8f), (-3f, 0f), (13f, 0f), (-3f, 8.5f), (13f, 8.5f) }) K.Lamp(floorRoot, P(x, fclear - .4f, z), 900, 10, K.Warm);
            K.Lamp(floorRoot, P(5, fclear - .4f, 7.6f), 700, 8, K.Warm);
            foreach (var (x, z) in new[] { (-15f, -20f), (5f, -20f), (25f, -20f), (-15f, 20f), (5f, 20f), (25f, 20f), (-18f, 0f), (28f, 0f) }) K.Lamp(floorRoot, P(x, fclear - .5f, z), 1400, 14, K.Warm);
            var look = new GameObject("Floor look"); look.transform.SetParent(floorRoot, false); look.transform.localPosition = P(5, fclear / 2, 0);
            var box = look.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(TowerHalf * 2, fclear, TowerHalf * 2);
            var v = look.AddComponent<Volume>(); v.isGlobal = false; v.priority = 50; v.blendDistance = .4f;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>(); prof.name = "Tower floor look";
            var ex = prof.Add<Exposure>(true); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(5);
            var ind = prof.Add<IndirectLightingController>(true); ind.indirectDiffuseLightingMultiplier.Override(.3f);
            v.sharedProfile = prof; look.AddComponent<FloorLook>().profile = prof;
        }

        // The plate's outer ring (between the core layout and the glass on the 60 m towers): window lounges every 7 m
        // along each face, alternating sofas, dining tables and reading corners, with palms at the corners.
        void RingLounges(int n)
        {
            var tuft = Pick(O.Cognac, O.BlackTuft, O.Espresso); var plain = tuft == O.Cognac ? O.CognacPlain : tuft == O.Espresso ? O.EspressoPlain : O.BlackHide;
            var c = P(5, 0, 0);
            for (int side = 0; side < 4; side++)
            {
                var q = Quaternion.Euler(0, side * 90, 0); float yawOut = side * 90;   // side 0 faces +z
                Vector3 At(float a, float d) => c + q * new Vector3(a, 0, d);
                for (int i = -3; i <= 3; i++)
                {
                    float along = i * 7f; int kind = (i + side + n + 9) % 3;
                    if (kind == 0)
                    {
                        Rug(At(along, 25.6f), 4.4f, 3.4f, n % 2 == 0);
                        VipOffice.Chesterfield(floorRoot, "Window sofa", At(along, 24.4f), yawOut, tuft, plain, 2.6f, 3);
                        VipOffice.CoffeeTable(floorRoot, At(along, 26.2f));
                    }
                    else if (kind == 1) RoundTable(At(along, 25.6f), .55f, Pick(O.Marble, K.WalnutPlain), 4, plain);
                    else
                    {
                        VipOffice.Wingback(floorRoot, "Window chair", At(along - .8f, 26.4f), yawOut + 200, O.Cognac, O.CognacPlain);
                        VipOffice.Wingback(floorRoot, "Window chair", At(along + .8f, 26.4f), yawOut + 160, O.Cognac, O.CognacPlain);
                        VipOffice.FloorLamp(floorRoot, At(along + 1.8f, 25.2f));
                    }
                }
                Plant(At(26.5f, 26.5f), 1.2f);
            }
        }

        // Floor 50: the sky lobby, the way through to the skybridge (the door in the facing wall, south of the core)
        void SkyLobby()
        {
            float door = ftower == 1 ? 1 : -1, wallX = 5 + door * (TowerHalf - .3f);
            Rug(P(5 + door * 14, 0, -13.4f), 26, 3.0f);
            Sign(floorRoot, ftower == 1 ? "SKYBRIDGE · VIP OFFICE · TOWER 2" : "SKYBRIDGE · VIP OFFICE · TOWER 1", .2f, P(5 + door * 22, 3.6f, -11.0f), 180, K.Gold, K.Glow("sky halo", new Color(1f, .8f, .5f) * 1.2f));
            for (int i = 0; i < 4; i++) Plant(P(5 + door * (12 + i * 5), 0, -16.4f), 1.3f);
            VipOffice.Chesterfield(floorRoot, "Sky lobby sofa", P(5 - door * 16, 0, -20f), 0, O.BlackTuft, O.BlackHide, 3.0f, 3);
            VipOffice.Chesterfield(floorRoot, "Sky lobby sofa", P(5 - door * 16, 0, 20f), 180, O.BlackTuft, O.BlackHide, 3.0f, 3);
            Chandelier(floorRoot, P(5 + door * 20, fclear, -13.4f), 1.8f, .6f, 1600);
        }

        // ---------------------------------------------------------------- props
        void Chair(Vector3 at, float yaw, Material seat)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            K.Block(floorRoot, "Chair seat", at + Vector3.up * .46f, new Vector3(.48f, .08f, .48f), seat, .03f, false, q);
            K.Block(floorRoot, "Chair back", at + q * new Vector3(0, .82f, -.22f), new Vector3(.46f, .66f, .06f), seat, .03f, false, q);
            foreach (var (x, z) in new[] { (-.2f, -.2f), (.2f, -.2f), (-.2f, .2f), (.2f, .2f) }) K.Block(floorRoot, "Chair leg", at + q * new Vector3(x, .21f, z), new Vector3(.035f, .42f, .035f), K.WalnutPlain, .005f, false, q);
            FSolid(at + Vector3.up * .45f, new Vector3(.5f, .9f, .5f), yaw);
        }
        void RoundTable(Vector3 at, float r, Material top, int chairs, Material seat)
        {
            K.Shape(floorRoot, "Table", K.Lathe("round table " + r, new[] { new Vector2(r * .4f, 0), new Vector2(.06f, .05f), new Vector2(.05f, .72f), new Vector2(r, .73f), new Vector2(r, .76f), new Vector2(0, .76f) }, 40), at, top);
            FSolid(at + Vector3.up * .38f, new Vector3(r * 1.6f, .76f, r * 1.6f));
            for (int i = 0; i < chairs; i++) { float a = i * 360f / chairs + 45; var d = Quaternion.Euler(0, a, 0) * Vector3.forward; Chair(at + d * (r + .38f), a + 180, seat); }
        }
        void Plant(Vector3 at, float s = 1)
        {
            K.Shape(floorRoot, "Planter", K.Lathe("tower planter", new[] { new Vector2(.25f, 0), new Vector2(.3f, .55f), new Vector2(.32f, .57f), new Vector2(0, .57f) }, 24), at, K.BlackStone, null, Vector3.one * s);
            for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(-50 + (i % 3) * 10, i * 45 + Rnd(0, 20), 0); K.Block(floorRoot, "Frond", at + Vector3.up * (1.0f * s) + q * new Vector3(0, 0, .4f * s), new Vector3(.14f, .02f, .85f) * s, K.Hedge, .005f, false, q); }
            K.Block(floorRoot, "Stem", at + Vector3.up * .75f * s, new Vector3(.05f, .5f, .05f) * s, K.WalnutPlain, .01f, false);
            FSolid(at + Vector3.up * .3f, new Vector3(.6f, .6f, .6f) * s);
        }
        void Counter(Vector3 a, Vector3 b, float h, Material body, Material top)
        {
            var mid = (a + b) / 2; var d = b - a; float len = d.magnitude; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 90;
            var q = Quaternion.Euler(0, yaw, 0);
            K.Block(floorRoot, "Counter", mid + Vector3.up * h / 2, new Vector3(len, h, .6f), body, .01f, false, q);
            K.Block(floorRoot, "Counter top", mid + Vector3.up * (h + .025f), new Vector3(len + .06f, .05f, .66f), top, .01f, false, q);
            FSolid(mid + Vector3.up * h / 2, new Vector3(len, h, .62f), yaw);
        }
        void Partition(float x0, float z0, float x1, float z1, Material m, float doorAt = float.NaN, float doorW = 1.0f)
        {   // a full-height wall along x or z, with an optional door gap centred at doorAt
            bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float a = alongX ? x0 : z0, b = alongX ? x1 : z1, fixedC = alongX ? z0 : x0;
            void Piece(float p, float q)
            {
                if (q - p < .05f) return; float c = (p + q) / 2;
                var at = alongX ? P(c, fclear / 2, fixedC) : P(fixedC, fclear / 2, c); var s = alongX ? new Vector3(q - p, fclear, .14f) : new Vector3(.14f, fclear, q - p);
                K.Block(floorRoot, "Partition", at, s, m, .01f, true);
            }
            if (float.IsNaN(doorAt)) Piece(Mathf.Min(a, b), Mathf.Max(a, b));
            else
            {
                Piece(Mathf.Min(a, b), doorAt - doorW / 2); Piece(doorAt + doorW / 2, Mathf.Max(a, b));
                var head = alongX ? P(doorAt, 2.5f + (fclear - 2.5f) / 2, fixedC) : P(fixedC, 2.5f + (fclear - 2.5f) / 2, doorAt);
                K.Block(floorRoot, "Door head", head, alongX ? new Vector3(doorW, fclear - 2.5f, .14f) : new Vector3(.14f, fclear - 2.5f, doorW), m, .01f, false);
            }
        }
        void Art(Vector3 at, float yaw, float w, float h) => VipOffice.ArtFrame(floorRoot, "Art", at, yaw, w, h, K.Painting(fr.Next(1000)), .06f, accentMat);
        void Rug(Vector3 at, float w, float d, bool red = true) => F("Rug", at + Vector3.up * .008f, new Vector3(w, .012f, d), red ? RedRug(w, d) : O.Wool);
        void Shelves(Vector3 at, float yaw, float w, float h, int rows, System.Action<Vector3, Quaternion> item)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            K.Block(floorRoot, "Shelf back", at + q * new Vector3(0, h / 2, -.18f), new Vector3(w, h, .04f), O.Ebony, .005f, false, q);
            for (int r = 0; r <= rows; r++)
            {
                float y = .1f + r * (h - .2f) / rows;
                K.Block(floorRoot, "Shelf", at + q * new Vector3(0, y, 0), new Vector3(w, .03f, .38f), O.Ebony, .005f, false, q);
                if (r < rows && item != null) for (float x = -w / 2 + .25f; x < w / 2 - .15f; x += .45f) item(at + q * new Vector3(x, y + .02f, 0), q);
            }
            FSolid(at + q * new Vector3(0, h / 2, -.05f), new Vector3(w, h, .45f), yaw);
        }

        // ---------------------------------------------------------------- floors 4-15: services and entertainment
        void Barbershop()
        {
            // eight barber chairs along the south glass facing mirrors on walnut consoles; a waiting bench; a shave bar
            for (int i = 0; i < 8; i++)
            {
                float x = -3.6f + i * 2.4f;
                VipOffice.ExecChair(floorRoot, "Barber chair", P(x, 0, -8.2f), 180, O.Cognac, O.CognacPlain, .6f, false);
                F("Mirror", P(x, 1.65f, -10.55f), new Vector3(1.0f, 1.4f, .03f), K.Mirror);
                F("Mirror frame", P(x, 1.65f, -10.58f), new Vector3(1.12f, 1.52f, .02f), accentMat);
                Counter(P(x - .6f, 0, -10.2f), P(x + .6f, 0, -10.2f), .85f, O.Ebony, O.Marble);
                VipOffice.Bottle(floorRoot, P(x + .3f, .92f, -10.2f), i % 3, fr);
                K.Lamp(floorRoot, P(x, 2.6f, -9.6f), 250, 4, K.Warm, LightType.Spot, Vector3.down, 70);
            }
            VipOffice.Chesterfield(floorRoot, "Waiting bench", P(-3f, 0, 1.5f), 90, O.BlackTuft, O.BlackHide, 2.6f, 3);
            VipOffice.Chesterfield(floorRoot, "Waiting bench", P(13f, 0, 1.5f), -90, O.BlackTuft, O.BlackHide, 2.6f, 3);
            Counter(P(11.5f, 0, 9.6f), P(15f, 0, 9.6f), 1.05f, O.Ebony, O.Marble);   // the shave bar / reception
            Shelves(P(-4.9f, 0, 8f), 90, 3f, 2.2f, 4, (at, q) => VipOffice.Bottle(floorRoot, at, fr.Next(3), fr));
            Sign(floorRoot, "SCALLYWAG GROOMING", .3f, P(5, 3.6f, -10.6f), 0, K.Gold, K.Glow("groom halo", new Color(1f, .8f, .5f) * 1.2f));
            Plant(P(-4.5f, 0, -4.5f)); Plant(P(14.5f, 0, -4.5f));
        }
        void Boutiques(bool jewelry)
        {
            var colours = new[] { new Color(.05f, .05f, .06f), new Color(.6f, .55f, .48f), new Color(.35f, .05f, .05f), new Color(.08f, .1f, .2f), new Color(.85f, .82f, .76f) };
            // three boutiques: south band split by glass partitions, each with its own name over the door
            string[] names = jewelry ? new[] { "SCALLYWAG FINE JEWELRY", "TIMEPIECES", "LEATHER GOODS" } : new[] { "MAISON NOIR", "BRICKELL TAILORS", "SCALLYWAG ATELIER" };
            for (int b = 0; b < 3; b++)
            {
                float x0 = FX0 + b * 6.87f, x1 = x0 + 6.87f, cx = (x0 + x1) / 2;
                if (b > 0) Partition(x0, FZ0, x0, CZ0 - .1f, O.Smoked, -6.3f, 1.2f);
                Sign(floorRoot, names[b], .16f, P(cx, 3.6f, CZ0 - .3f), 180, K.Gold, null);
                if (!jewelry)
                {
                    for (int r = 0; r < 2; r++)
                    {
                        var rz = -9.8f + r * 1.6f; F("Rail", P(cx, 1.6f, rz), new Vector3(4.6f, .03f, .03f), O.Brass);
                        foreach (var sx in new[] { -2.3f, 2.3f }) F("Rail post", P(cx + sx, .8f, rz), new Vector3(.03f, 1.6f, .03f), O.Brass);
                        for (float x = -2.1f; x < 2.1f; x += .26f) { int ci = fr.Next(colours.Length); F("Garment", P(cx + x, 1.05f, rz), new Vector3(.05f, 1.0f, .5f), O.Lit("Cloth " + ci, colours[ci], .2f, 0)); }
                    }
                    F("Plinth", P(cx, .45f, -6.6f), new Vector3(1.2f, .9f, .6f), O.Marble, true);
                    F("Folded knitwear", P(cx - .3f, .95f, -6.6f), new Vector3(.4f, .1f, .3f), O.Lit("Cloth 1", colours[1], .2f, 0));
                }
                else
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var at = P(cx - 2 + i * 2, 0, -8.4f);
                        F("Vitrine", at + Vector3.up * .45f, new Vector3(1.3f, .9f, .7f), O.Ebony, true);
                        F("Vitrine glass", at + Vector3.up * 1.12f, new Vector3(1.28f, .42f, .68f), O.Clear);
                        F("Vitrine light", at + Vector3.up * 1.32f, new Vector3(1.1f, .01f, .5f), K.Glow("vitrine light", new Color(1f, .95f, .85f) * 3f));
                        for (int k = 0; k < 6; k++) K.Shape(floorRoot, "Piece", K.Lathe("jewel", new[] { new Vector2(.02f, 0), new Vector2(.03f, .01f), new Vector2(.02f, .02f) }, 12), at + new Vector3(-.45f + k * .18f, .92f, 0), k % 2 == 0 ? K.Gold : O.Lit("Platinum", new Color(.75f, .75f, .78f), .9f, 1));
                    }
                    VipOffice.Wingback(floorRoot, "Client chair", P(cx - 1, 0, -6.4f), 180, O.Cognac, O.CognacPlain);
                }
                K.Lamp(floorRoot, P(cx, fclear - .4f, -8.2f), 600, 6, K.Warm, LightType.Spot, Vector3.down, 100);
            }
            // fitting rooms and lounge in the side bands
            for (int i = 0; i < 4; i++) Partition(FX0, -4f + i * 1.8f, -2.4f, -4f + i * 1.8f, K.Walnut);
            for (int i = 0; i < 3; i++) F("Fitting curtain", P(-2.4f, 1.4f, -3.1f + i * 1.8f), new Vector3(.04f, 2.8f, 1.6f), O.Velvet);
            VipOffice.Chesterfield(floorRoot, "Lounge", P(13f, 0, 0), -90, O.Espresso, O.EspressoPlain, 2.4f, 3);
            Plant(P(12.5f, 0, 9.5f)); Plant(P(-2.5f, 0, 9.5f));
        }
        void Dining(bool steakhouse)
        {
            var top = steakhouse ? K.WalnutPlain : O.Marble; var seat = steakhouse ? O.CognacPlain : O.BlackHide;
            foreach (var (x, z) in new[] { (-3f, -8.6f), (1.5f, -8.6f), (8.5f, -8.6f), (13f, -8.6f), (-3f, -1f), (13f, -1f), (-3f, 3.5f), (13f, 3.5f) }) RoundTable(P(x, 0, z), .55f, top, 4, seat);
            // the bar (fine dining) or the meat locker window and private rooms (steakhouse)
            if (!steakhouse)
            {
                Counter(P(11.6f, 0, 9.8f), P(15f, 0, 9.8f), 1.05f, O.Ebony, O.Marble);
                Shelves(P(13.3f, 0, 10.5f), 180, 3.2f, 2.4f, 4, (at, q) => VipOffice.Bottle(floorRoot, at, fr.Next(3), fr));
                foreach (var x in new[] { -3f, 13f }) Chandelier(floorRoot, P(x, fclear, -8.6f), 1.6f, .45f, 1400);
            }
            else
            {
                F("Aging locker glass", P(5, 1.4f, -10.4f), new Vector3(6, 2.4f, .05f), O.Clear);
                for (int i = 0; i < 6; i++) F("Dry-aged cut", P(2.6f + i * .95f, 1.6f, -10.6f), new Vector3(.4f, .5f, .2f), O.Lit("Aged beef", new Color(.35f, .08f, .06f), .3f, 0));
                F("Locker light", P(5, 2.5f, -10.5f), new Vector3(5.6f, .02f, .05f), K.Glow("locker", new Color(1f, .5f, .4f) * 2f));
                Partition(FX0, CZ0 - .1f, CX0, CZ0 - .1f, K.Walnut, -2.9f, 1.2f); Partition(CX1, CZ0 - .1f, FX1, CZ0 - .1f, K.Walnut, 12.9f, 1.2f);
                Partition(FX0, 5.6f, CX0, 5.6f, K.Walnut, -2.9f, 1.2f); Partition(CX1, 5.6f, FX1, 5.6f, K.Walnut, 12.9f, 1.2f);
                Sign(floorRoot, "THE CUT · PRIME STEAKHOUSE", .2f, P(5, 3.6f, -10.6f), 0, K.Gold, null);
            }
            for (int i = 0; i < 3; i++) Art(P(-5.2f, 2.2f, -3 + i * 3), 90, 1.2f, 1.5f);
            Sign(floorRoot, steakhouse ? "PRIVATE DINING" : "MARCEAU · FINE DINING", .22f, P(5, 3.7f, CZ1 + .2f + 0.01f), 0, K.Gold, null);
            Plant(P(9.5f, 0, 9.8f)); Plant(P(.5f, 0, 9.8f));
        }
        void CigarClub()
        {
            Rug(P(5, 0, -8.2f), 10, 4.2f);
            for (int i = 0; i < 3; i++)
            {
                float x = -1.8f + i * 6.8f - (i == 2 ? 0 : 0);
                VipOffice.Chesterfield(floorRoot, "Club sofa", P(x, 0, -9.9f), 0, O.Espresso, O.EspressoPlain, 2.4f, 3);
                VipOffice.CoffeeTable(floorRoot, P(x, 0, -8.4f)); VipOffice.Ashtray(floorRoot, P(x + .2f, .46f, -8.4f));
                VipOffice.Wingback(floorRoot, "Club chair", P(x - .8f, 0, -6.8f), 180, O.Cognac, O.CognacPlain);
                VipOffice.Wingback(floorRoot, "Club chair", P(x + .8f, 0, -6.8f), 180, O.Cognac, O.CognacPlain);
            }
            // the humidor (cedar and glass) in the west band, the whiskey bar in the east
            Partition(FX0, -1f, CX0 - .2f, -1f, O.Smoked, -2.9f, 1f);
            for (int i = 0; i < 2; i++) Shelves(P(-4.9f, 0, -4.6f + i * 2.0f), 90, 1.6f, 2.2f, 5, (at, q) => F("Cigar box", at + Vector3.up * .05f, new Vector3(.3f, .08f, .22f), O.Cedar, false, q.eulerAngles.y));
            Counter(P(13.2f, 0, -4.5f), P(13.2f, 0, 4.5f), 1.05f, O.Ebony, O.Marble);
            Shelves(P(15f, 0, 0), -90, 6f, 2.6f, 5, (at, q) => VipOffice.Bottle(floorRoot, at, fr.Next(3), fr));
            for (int i = 0; i < 5; i++) VipOffice.Stool(floorRoot, "Bar stool", P(12.2f, 0, -3.6f + i * 1.8f), 90);
            Sign(floorRoot, "THE HUMIDOR · CIGAR & WHISKEY", .2f, P(5, 3.6f, -10.6f), 0, K.Gold, null);
            for (int i = 0; i < 4; i++) Art(P(-5.2f, 2.2f, 3 + i * 2), 90, 1.2f, 1.4f);
        }
        void Casino()
        {
            var felt = O.Lit("Casino felt", new Color(.04f, .18f, .1f), .1f, 0);
            // slot rows in the side bands, tables in the south band, a cashier cage by the landing
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 5; i++)
                {
                    float x = side == 0 ? -4.4f : 14.4f, z = -4.2f + i * 2.1f, yaw = side == 0 ? 90 : -90; var q = Quaternion.Euler(0, yaw, 0);
                    var at = P(x, 0, z);
                    K.Block(floorRoot, "Slot cabinet", at + Vector3.up * .8f, new Vector3(.75f, 1.6f, .6f), O.Lacquer, .03f, false, q);
                    K.Block(floorRoot, "Slot screen", at + q * new Vector3(0, 1.15f, .31f), new Vector3(.6f, .6f, .02f), K.Glow("slot " + (i % 3), Color.HSVToRGB(.08f + i * .12f, .7f, 1) * 1.4f), 0, false, q);
                    K.Block(floorRoot, "Slot topper", at + q * new Vector3(0, 1.75f, .1f), new Vector3(.7f, .3f, .3f), K.Glow("slot top", new Color(1f, .75f, .3f) * 1.8f), .02f, false, q);
                    VipOffice.Stool(floorRoot, "Slot stool", at + q * new Vector3(0, 0, .85f), yaw + 180);
                    FSolid(at + Vector3.up * .8f, new Vector3(.75f, 1.6f, .6f), yaw);
                }
            foreach (var x in new[] { -2f, 5f, 12f })
            {
                var at = P(x, 0, -8.2f);
                K.Shape(floorRoot, "Card table", K.Lathe("card table", new[] { new Vector2(.4f, 0), new Vector2(.12f, .05f), new Vector2(.1f, .74f), new Vector2(1.1f, .76f), new Vector2(1.15f, .82f), new Vector2(0, .82f) }, 40), at, O.Ebony, null, new Vector3(1, 1, .65f));
                F("Felt", at + Vector3.up * .825f, new Vector3(2.0f, .01f, 1.3f), felt);
                FSolid(at + Vector3.up * .42f, new Vector3(2.3f, .84f, 1.5f));
                for (int k = 0; k < 6; k++) { float a = 200 + k * 28; var d = Quaternion.Euler(0, a, 0) * Vector3.forward; VipOffice.Stool(floorRoot, "Table stool", at + new Vector3(d.x * 1.45f, 0, d.z * .95f), a + 180); }
                if (x == 5) K.Shape(floorRoot, "Roulette wheel", K.Lathe("roulette", new[] { new Vector2(.42f, 0), new Vector2(.42f, .06f), new Vector2(.3f, .03f), new Vector2(.05f, .08f), new Vector2(0, .1f) }, 36), at + new Vector3(0, .83f, 0), K.WalnutPlain);
                K.Lamp(floorRoot, at + Vector3.up * 3.2f, 700, 5, K.Warm, LightType.Spot, Vector3.down, 80);
            }
            Counter(P(11.4f, 0, 8.4f), P(15f, 0, 8.4f), 1.1f, O.Ebony, O.Marble);
            F("Cage bars", P(13.2f, 1.9f, 8.4f), new Vector3(3.6f, 1.4f, .03f), K.Gold);
            Sign(floorRoot, "CASHIER", .16f, P(13.2f, 2.9f, 8.3f), 180, K.Gold, null);
            Sign(floorRoot, "SCALLYWAG CASINO", .4f, P(5, 3.5f, -10.6f), 0, K.Gold, K.Glow("casino halo", new Color(1f, .7f, .3f) * 2f));
            Rug(P(5, 0, -8.2f), 18, 4.6f);
        }
        void Cinema()
        {
            // the screening room fills the south band: screen on the south glass, three tiers of recliners
            Partition(FX0, CZ0 - .1f, CX0, CZ0 - .1f, O.Velvet, -2.9f, 1.2f); Partition(CX1, CZ0 - .1f, FX1, CZ0 - .1f, O.Velvet, 12.9f, 1.2f);
            F("Screen", P(5, 2.2f, -10.6f), new Vector3(14, 3.6f, .04f), K.Glow("cinema screen", new Color(.55f, .6f, .7f) * .9f));
            F("Screen frame", P(5, 2.2f, -10.66f), new Vector3(14.4f, 4.0f, .04f), O.Lacquer);
            for (int row = 0; row < 3; row++)
            {
                float z = -8.4f + row * 1.0f, rise = row * .25f;
                F("Tier", P(5, rise / 2, z), new Vector3(20, rise + .01f, 1.0f), O.Wool, true);
                for (int i = 0; i < 7; i++) VipOffice.Wingback(floorRoot, "Recliner", P(-1f + i * 2f, rise, z), 180, O.BlackTuft, O.BlackHide, false);
            }
            foreach (var x in new[] { -5f, 15f }) F("Acoustic wall", P(x, fclear / 2, -8.2f), new Vector3(.12f, fclear, 5), O.Velvet);
            K.Lamp(floorRoot, P(5, fclear - .3f, -7.5f), 200, 9, new Color(.4f, .5f, .9f));
            Counter(P(-4.6f, 0, 2f), P(-4.6f, 0, -2f), 1.0f, O.Lacquer, O.Marble);   // the concession
            Sign(floorRoot, "SCREENING ROOM", .22f, P(5, 3.7f, CZ0 - .3f), 180, K.Gold, null);
            VipOffice.Chesterfield(floorRoot, "Lobby sofa", P(13.2f, 0, 0), -90, O.Espresso, O.EspressoPlain, 2.6f, 3);
        }
        void PoolSpa()
        {
            // a lap pool along the south glass, loungers, two thermal tubs in the side bands
            F("Pool surround", P(5, .075f, -8.1f), new Vector3(20.6f, .15f, 5.2f), K.Ivory, true);
            F("Pool water", P(5, .16f, -8.5f), new Vector3(17, .02f, 3.0f), PoolWater);
            F("Pool edge", P(5, .16f, -6.95f), new Vector3(17.2f, .03f, .1f), K.Gold);
            K.Lamp(floorRoot, P(5, .2f, -8.3f), 1200, 9, new Color(.4f, .8f, 1f));
            for (int i = 0; i < 6; i++)
            {
                var at = P(-3.6f + i * 3.4f, .15f, -6.3f);
                K.Block(floorRoot, "Lounger", at + Vector3.up * .2f, new Vector3(.7f, .12f, 1.9f), O.Lit("Towel white", new Color(.85f, .84f, .8f), .1f, 0), .04f, false, Quaternion.Euler(0, 90, 0));
                K.Block(floorRoot, "Lounger back", at + new Vector3(-.75f, .45f, 0), new Vector3(.12f, .6f, .68f), O.Lit("Towel white", new Color(.85f, .84f, .8f), .1f, 0), .03f, false, Quaternion.Euler(0, 0, 30));
            }
            foreach (var x in new[] { -3f, 13f })
            {
                K.Shape(floorRoot, "Thermal tub", K.Lathe("thermal tub", new[] { new Vector2(1.4f, 0), new Vector2(1.45f, .6f), new Vector2(1.3f, .62f), new Vector2(1.25f, .1f), new Vector2(0, .1f) }, 40), P(x, 0, 0), K.Ivory, null, null, true);
                F("Tub water", P(x, .5f, 0), new Vector3(2.4f, .01f, 2.4f), PoolWater);
                Plant(P(x, 0, 3.4f));
            }
            Sign(floorRoot, "THERMAL SPA", .3f, P(5, 3.6f, -10.6f), 0, K.Gold, null);
        }
        void Wellness()
        {
            // two cedar saunas, a steam room in glass, four massage rooms
            foreach (var x in new[] { -2.9f, 12.9f })
            {
                F("Sauna", P(x, 1.25f, -8.3f), new Vector3(4, 2.5f, 3.6f), O.Cedar, true);
                F("Sauna door", P(x, 1.0f, -6.48f), new Vector3(.8f, 2.0f, .04f), O.Smoked);
                Sign(floorRoot, "SAUNA", .12f, P(x, 2.25f, -6.46f), 0, K.Gold, null);
            }
            F("Steam room", P(5, 1.3f, -8.4f), new Vector3(5, 2.6f, 3.6f), O.Smoked, true);
            K.Lamp(floorRoot, P(5, 1.8f, -8.4f), 300, 5, new Color(.6f, .8f, 1f));
            for (int i = 0; i < 4; i++)
            {
                float z = -4.4f + i * 2.4f, x = i < 2 ? -3f : 13f; float zz = i < 2 ? z : z - 4.8f;
                F("Massage table", P(x, .4f, zz + 1), new Vector3(1.9f, .12f, .7f), O.Lit("Towel white", new Color(.85f, .84f, .8f), .1f, 0), true);
                F("Table base", P(x, .2f, zz + 1), new Vector3(1.6f, .4f, .5f), O.Cedar);
                Partition(i < 2 ? FX0 : CX1, zz + 2.2f, i < 2 ? CX0 : FX1, zz + 2.2f, O.Panelling, i < 2 ? -1.2f : 11.2f, 1.0f);
            }
            for (int i = 0; i < 5; i++) K.Shape(floorRoot, "Candle", K.Lathe("candle", new[] { new Vector2(.04f, 0), new Vector2(.04f, .12f), new Vector2(0, .12f) }, 10), P(-4.6f + i * .3f, .9f, 9.5f), O.Cream);
            Sign(floorRoot, "WELLNESS", .3f, P(5, 3.6f, -10.6f), 0, K.Gold, null);
        }
        void Fitness()
        {
            var rubber = O.Lit("Gym rubber", new Color(.03f, .03f, .035f), .15f, 0);
            F("Rubber floor", P(5, .01f, -8.1f), new Vector3(20.6f, .02f, 5.2f), rubber);
            for (int i = 0; i < 7; i++)
            {   // treadmills facing the glass
                var at = P(-3.6f + i * 2.9f, 0, -9.2f);
                F("Treadmill deck", at + new Vector3(0, .2f, 0), new Vector3(.8f, .2f, 1.9f), O.Iron, true);
                F("Treadmill belt", at + new Vector3(0, .31f, 0), new Vector3(.6f, .02f, 1.7f), rubber);
                F("Treadmill post", at + new Vector3(0, .8f, -.85f), new Vector3(.7f, 1.1f, .06f), O.Iron);
                F("Treadmill screen", at + new Vector3(0, 1.35f, -.86f), new Vector3(.4f, .25f, .02f), K.Glow("gym screen", new Color(.3f, .6f, .9f) * .8f));
            }
            for (int i = 0; i < 3; i++)
            {   // benches and racks in the south band's second row
                var at = P(-2f + i * 7f, 0, -6.4f);
                F("Bench", at + Vector3.up * .45f, new Vector3(1.3f, .1f, .35f), O.BlackHide, true);
                foreach (var sx in new[] { -.9f, .9f }) F("Rack upright", at + new Vector3(sx, 1.1f, -.4f), new Vector3(.08f, 2.2f, .08f), O.Iron);
                F("Bar", at + new Vector3(0, 1.4f, -.4f), new Vector3(2.2f, .04f, .04f), K.Bronze);
                foreach (var sx in new[] { -1f, 1f }) F("Plate", at + new Vector3(sx, 1.4f, -.4f), new Vector3(.06f, .45f, .45f), O.Iron);
            }
            Shelves(P(-4.9f, 0, 0), 90, 4f, 1.0f, 2, (at, q) => F("Dumbbell", at + Vector3.up * .06f, new Vector3(.32f, .12f, .12f), O.Iron, false, q.eulerAngles.y));
            F("Mirror wall", P(15.2f, 1.5f, 0), new Vector3(.03f, 2.6f, 10), K.Mirror);
            F("Mat", P(13f, .01f, 0), new Vector3(3.6f, .02f, 9), O.Lit("Mat blue", new Color(.05f, .07f, .12f), .2f, 0));
            Sign(floorRoot, "SCALLYWAG ATHLETIC CLUB", .26f, P(5, 3.6f, -10.6f), 0, K.Gold, null);
        }
        void Sports()
        {
            // a half court in the south band, a golf simulator bay west, table games east
            var court = O.Lit("Court maple", new Color(.62f, .42f, .22f), .55f, 0);
            F("Court", P(5, .01f, -8.1f), new Vector3(20.4f, .02f, 5.0f), court);
            foreach (var (c, s) in new[] { (P(5, .025f, -8.1f), new Vector3(.05f, .005f, 5f)), (P(5, .025f, -5.65f), new Vector3(20.4f, .005f, .05f)) }) F("Court line", c, s, O.Lit("Line white", Color.white * .9f, .4f, 0));
            F("Hoop post", P(14.8f, 1.6f, -8.1f), new Vector3(.12f, 3.2f, .12f), O.Iron);
            F("Backboard", P(14.6f, 3.0f, -8.1f), new Vector3(.04f, 1.0f, 1.6f), O.Clear);
            K.Shape(floorRoot, "Hoop", O.Ring(.23f, .015f, 24, 6), P(14.3f, 2.95f, -8.1f), K.Bronze);
            F("Simulator screen", P(-5.2f, 1.6f, 0), new Vector3(.04f, 2.6f, 4), K.Glow("golf sim", new Color(.35f, .6f, .35f) * .9f));
            F("Turf", P(-3f, .01f, 0), new Vector3(4.2f, .02f, 4), O.Lit("Turf", new Color(.08f, .25f, .08f), .1f, 0));
            foreach (var z in new[] { -2.5f, 2.5f })
            {
                var at = P(13f, 0, z);
                F("Pool table", at + Vector3.up * .78f, new Vector3(1.4f, .1f, 2.6f), O.Lit("Casino felt", new Color(.04f, .18f, .1f), .1f, 0), true);
                F("Pool table body", at + Vector3.up * .4f, new Vector3(1.55f, .7f, 2.75f), O.Ebony);
            }
            Sign(floorRoot, "RECREATION", .3f, P(5, 3.6f, -10.6f), 0, K.Gold, null);
        }

        // ---------------------------------------------------------------- hotel and residences
        // A unit fills one half of the plate (west: s = -1, east: s = +1), wrapped round the core:
        // living and dining in the south band, bedroom and bathroom in the side band, kitchen in the north corner.
        void Unit(int side, int tier, bool hotel)
        {
            float cx(float x) => side < 0 ? x : 10 - x;     // mirror about x = 5
            float yawS(float yaw) => side < 0 ? yaw : -yaw;
            var sofaT = Pick(O.Cognac, O.BlackTuft, O.Espresso); var sofaP = sofaT == O.Cognac ? O.CognacPlain : sofaT == O.Espresso ? O.EspressoPlain : O.BlackHide;
            var linen = O.Lit("Linen " + tier, Pick(new Color(.85f, .83f, .78f), new Color(.2f, .2f, .22f), new Color(.6f, .55f, .48f)), .15f, 0);
            // walls: the unit's door from the landing; the south band split between units; a bathroom pod; the bedroom/kitchen wall
            Partition(cx(.3f), CZ1, cx(.3f), FZ1, wallMat, 7.4f, 1.1f);
            Partition(5, FZ0, 5, CZ0, wallMat);
            Partition(cx(FX0), CZ0, cx(-2.5f), CZ0, wallMat);
            Partition(cx(-2.5f), CZ0, cx(-2.5f), -1.2f, wallMat, -3.4f, .9f);
            Partition(cx(FX0), -1.2f, cx(-2.5f), -1.2f, wallMat);
            Partition(cx(FX0), CZ1, cx(CX0), CZ1, wallMat, cx(-2.2f), 1.0f);
            // living room: sofa facing a media wall, rug, coffee table, art; dining table by the glass
            float lx = cx(1.8f);
            Rug(P(lx, 0, -8.1f), 4.2f, 3.2f, tier > 0);
            VipOffice.Chesterfield(floorRoot, "Sofa", P(lx, 0, -6.4f), 180, sofaT, sofaP, 2.6f, 3);
            VipOffice.CoffeeTable(floorRoot, P(lx, 0, -8.0f));
            F("Media console", P(lx, .3f, -10.45f), new Vector3(2.6f, .6f, .45f), O.Ebony, true);
            F("Screen", P(lx, 1.55f, -10.62f), new Vector3(2.0f, 1.15f, .04f), O.Lacquer);
            float dx = cx(-3.6f); RoundTable(P(dx, 0, -8.4f), .5f, tier >= 2 ? O.Marble : K.WalnutPlain, 4, sofaP);
            Art(P(5 - side * .1f, 2.2f, -8.1f), side < 0 ? -90 : 90, 1.6f, 1.2f);
            if (!hotel) Plant(P(cx(4.1f), 0, -10.1f));
            // bedroom (side band, north of the bath): bed against the core wall, nightstands, wardrobe, armchair by the glass
            float bz = 2.6f; var bedYaw = yawS(-90);
            var q = Quaternion.Euler(0, bedYaw, 0); var bed = P(cx(-1.75f), 0, bz);
            F("Bed base", bed + Vector3.up * .22f, new Vector3(2.1f, .44f, 1.9f), O.Ebony, true);
            F("Mattress", bed + Vector3.up * .55f, new Vector3(2.0f, .22f, 1.8f), linen);
            F("Duvet", bed + q * new Vector3(0, .68f, .25f), new Vector3(1.3f, .06f, 1.84f), linen);
            F("Headboard", bed + q * new Vector3(0, .9f, -1.0f), new Vector3(2.3f, 1.4f, .1f), sofaT, false, bedYaw);
            foreach (var s2 in new[] { -1, 1 })
            {
                F("Pillow", bed + q * new Vector3(s2 * .45f, .72f, -.75f), new Vector3(.6f, .14f, .35f), linen, false, bedYaw);
                var ns = bed + q * new Vector3(s2 * 1.4f, 0, -.75f);
                F("Nightstand", ns + Vector3.up * .28f, new Vector3(.5f, .56f, .45f), O.Ebony, true, bedYaw);
                VipOffice.TableLamp(floorRoot, ns + Vector3.up * .56f, .8f);
            }
            F("Wardrobe", P(cx(-4.0f), 1.2f, 5.0f), new Vector3(2.4f, 2.4f, .6f), wallMat == K.Plaster ? O.Ebony : O.Lacquer, true);
            VipOffice.Wingback(floorRoot, "Bedroom chair", P(cx(-4.3f), 0, -.2f), yawS(60), O.Cognac, O.CognacPlain);
            // bathroom pod: tub, vanity with mirror, WC
            var tile = Pick(K.Ivory, O.Marble);
            F("Bath floor", P(cx(-3.9f), .012f, -3.35f), new Vector3(2.75f, .01f, 4.2f), tile);
            K.Shape(floorRoot, "Bathtub", K.Lathe("tub", new[] { new Vector2(.5f, 0), new Vector2(.55f, .55f), new Vector2(.5f, .57f), new Vector2(.45f, .1f), new Vector2(0, .1f) }, 32), P(cx(-4.0f), 0, -4.5f), K.Ivory, null, new Vector3(1, 1, 1.45f), true);
            F("Vanity", P(cx(-3.9f), .45f, -1.55f), new Vector3(1.6f, .9f, .5f), O.Ebony, true);
            F("Vanity top", P(cx(-3.9f), .92f, -1.55f), new Vector3(1.65f, .04f, .54f), tile);
            F("Vanity mirror", P(cx(-3.9f), 1.7f, -1.3f), new Vector3(1.4f, 1.0f, .02f), K.Mirror);
            F("WC", P(cx(-2.95f), .2f, -2.6f), new Vector3(.4f, .4f, .6f), K.Ivory, true);
            // kitchen in the north corner: a run along the glass, fridge, island with stools (hotel rooms get a bar)
            Counter(P(cx(-5.0f), 0, 10.1f), P(cx(-.6f), 0, 10.1f), .9f, Pick(O.Lacquer, O.Ebony, K.WalnutPlain), tile);
            F("Fridge", P(cx(-4.85f), 1.0f, 6.3f), new Vector3(.7f, 2.0f, .75f), O.Lit("Steel", new Color(.6f, .6f, .62f), .7f, 1), true);
            if (!hotel)
            {
                Counter(P(cx(-3.6f), 0, 8.2f), P(cx(-1.4f), 0, 8.2f), .92f, O.Ebony, tile);
                for (int i = 0; i < 3; i++) VipOffice.Stool(floorRoot, "Island stool", P(cx(-3.2f + i * .75f), 0, 7.5f), 0);
            }
            else { VipOffice.Sideboard(floorRoot, P(cx(-2.7f), 0, 8.0f), 2.0f); }
            if (tier >= 1) Shelves(P(cx(-.95f), 0, -.2f), yawS(-90), 2.0f, 2.4f, 5, (at, qq) => VipOffice.Books(floorRoot, at, 5, fr.Next(50)));
            if (tier >= 2) { VipOffice.Decanter(floorRoot, P(cx(-3.0f), .92f, 10.1f)); Art(P(cx(-5.15f), 2.0f, 2.6f), yawS(90), 1.3f, 1.0f); }
        }
        void Hotel(int tier)
        {
            // 16-17: four rooms per floor; 18: two suites; 19: one presidential suite. Rooms reuse the unit at smaller scale.
            if (tier <= 2)
            {
                Unit(-1, tier - 1, true); Unit(1, tier - 1, true);
            }
            else { Unit(-1, 2, tier == 3); Unit(1, 2, tier == 3); }
            Sign(floorRoot, tier == 4 ? "PRESIDENTIAL SUITE" : tier == 3 ? "EXECUTIVE SUITES" : "SCALLYWAG HOTEL", .16f, P(5, 3.65f, CZ1 + .2f), 0, K.Gold, null);
        }
        void Residences(int tier) { Unit(-1, tier, false); Unit(1, tier, false); }
        void Penthouse(int tier)
        {
            // one residence over the whole floor: the private apartment west, a pool terrace south-east, a salon and piano east
            Unit(-1, 2, false);
            F("Pool surround", P(10.15f, .075f, -8.1f), new Vector3(10.2f, .15f, 5.2f), K.Ivory, true);
            F("Pool water", P(10.4f, .16f, -8.6f), new Vector3(8.6f, .02f, 2.8f), PoolWater);
            F("Pool edge", P(10.4f, .16f, -7.15f), new Vector3(8.8f, .03f, .1f), K.Gold);
            K.Lamp(floorRoot, P(10.4f, .3f, -8.6f), 600, 7, new Color(.4f, .8f, 1f));
            for (int i = 0; i < 3; i++) K.Block(floorRoot, "Lounger", P(7.5f + i * 2.6f, .35f, -6.2f), new Vector3(.7f, .12f, 1.8f), O.Lit("Towel white", new Color(.85f, .84f, .8f), .1f, 0), .04f, false, Quaternion.Euler(0, 90, 0));
            Rug(P(12.9f, 0, -1), 3.6f, 4f);
            VipOffice.Chesterfield(floorRoot, "Salon sofa", P(14.6f, 0, -1), -90, tier == 3 ? O.BlackTuft : O.Cognac, tier == 3 ? O.BlackHide : O.CognacPlain, 3.0f, 3);
            VipOffice.CoffeeTable(floorRoot, P(13.0f, 0, -1));
            K.Shape(floorRoot, "Grand piano", K.Lathe("piano body", new[] { new Vector2(.75f, 0), new Vector2(.75f, .3f), new Vector2(0, .3f) }, 30), P(12.6f, .7f, 3.4f), O.Lacquer, null, new Vector3(1, 1, 1.4f));
            F("Piano legs", P(12.6f, .35f, 3.4f), new Vector3(1.1f, .7f, 1.5f), O.Lacquer, true);
            RoundTable(P(12.5f, 0, 8.3f), .7f, O.Marble, 6, O.CognacPlain);
            Chandelier(floorRoot, P(12.5f, fclear, 8.3f), 1.6f, .5f, 1400);
            Sign(floorRoot, tier == 3 ? "LEADERSHIP PENTHOUSE" : tier == 2 ? "SCALLYWAG PENTHOUSE" : "SCALLYWAG RESIDENCES", .16f, P(5, 3.65f, CZ1 + .2f), 0, K.Gold, null);
        }
        void LeadershipLounge()
        {
            Rug(P(5, 0, -8), 12, 4.2f);
            VipOffice.Chesterfield(floorRoot, "Lounge sofa", P(5, 0, -9.9f), 0, O.Cognac, O.CognacPlain, 3.2f, 3);
            VipOffice.Chesterfield(floorRoot, "Lounge sofa", P(5, 0, -6.2f), 180, O.Cognac, O.CognacPlain, 3.2f, 3);
            VipOffice.CoffeeTable(floorRoot, P(5, 0, -8.05f)); VipOffice.Globe(floorRoot, P(-3.5f, 0, -9.5f), 1);
            foreach (var x in new[] { -2f, 12f }) { VipOffice.Wingback(floorRoot, "Wingback", P(x, 0, -8f), x < 5 ? 90 : -90, O.Espresso, O.EspressoPlain); VipOffice.FloorLamp(floorRoot, P(x, 0, -9.6f)); }
            F("Fireplace", P(-5.0f, .9f, 0), new Vector3(.5f, 1.8f, 3), K.BlackStone, true);
            F("Fire glow", P(-4.74f, .5f, 0), new Vector3(.02f, .4f, 2.2f), K.Ember);
            Counter(P(13.4f, 0, -3.5f), P(13.4f, 0, 3.5f), 1.05f, O.Ebony, O.Marble);
            Shelves(P(15f, 0, 0), -90, 5f, 2.6f, 5, (at, q) => VipOffice.Bottle(floorRoot, at, fr.Next(3), fr));
            Chandelier(floorRoot, P(5, fclear, -8), 1.8f, .55f, 1800);
            Sign(floorRoot, "LEADERSHIP ONLY", .18f, P(5, 3.65f, CZ1 + .2f), 0, K.Gold, null);
        }
    }

    static class TransformExtensions
    {   // Block helper: add a furniture collider (layer 2: the camera passes through) when size is non-zero
        internal static Transform Also(this Transform t, Vector3 solidSize)
        {
            if (solidSize != Vector3.zero) { var g = new GameObject("Collider"); g.transform.SetParent(t, false); g.layer = 2; g.AddComponent<BoxCollider>().size = solidSize; }
            return t;
        }
    }

    // Interior exposure for a tower floor: brighter by day so the view reads, lower at night for the lamps.
    internal sealed class FloorLook : MonoBehaviour
    {
        internal VolumeProfile profile; float next;
        void Update()
        {
            if (Time.time < next || !profile) return; next = Time.time + 1;
            if (profile.TryGet<Exposure>(out var ex)) ex.fixedExposure.Override(Mathf.Lerp(10f, 3.4f, WorldTimeManager.NightWeight));
        }
    }
}

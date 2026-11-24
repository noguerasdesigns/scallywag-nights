// Ocho Nights (the Little Havana nightclub, Club Medianoche's room): the showcase nightclub interior, laid out from the
// nightclub kit (Resources/Bodega/nightclub.glb) plus pieces of the bar, clothing and bodega kits. Everything here is
// the room: architecture, furniture, the lighting rig and the small goods on the bar and the tables. The show (lights
// that follow the music) and the people live in ClubLife (OchoNightsLife.cs). The club's music is not touched here:
// ClubVenue still loads and plays it exactly as before.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // Everything the show and the crowd need to know about the room, in the club's local frame (x across, z in from the
    // shopfront, y up).
    internal sealed class ClubLayout
    {
        public string name = "Ocho Nights"; public int zone;
        public float W, D, H, ceil;
        public Vector3 floorCentre, floorSize;   // dance floor
        public Vector3 djSpot, djFacing = Vector3.back, djTalk; public Vector3[] decks;   // DJ stands at djSpot, hands at the decks
        public Vector3 counter;                    // where the player buys drinks
        public readonly List<(Transform yoke, Transform head, Light light, Renderer beam)> movers = new();
        public readonly List<Renderer> floorTiles = new();
        public readonly List<Renderer> ledWall = new();
        public readonly List<Renderer> neon = new();
        public readonly List<(Light light, Renderer face)> strobes = new();
        public readonly List<Light> washes = new(), house = new(), restroomLights = new();
        public Transform mirrorBall; public Light ledGlow;
        public readonly List<ClubSeat> seats = new();
        public readonly List<Spot> danceSpots = new(), barSpots = new(), groupSpots = new();
        public readonly List<Vector3> nodes = new();
        public readonly List<(int a, int b)> edges = new();
        public Vector3 bartenderA, bartenderB;          // the bartenders walk between these behind the bar
        public Vector3 security, securityFacing, host, hostFacing, vipGuard, vipGuardFacing, coatAttendant, coatFacing;
        public Vector3 holo; public Vector3 detector;
        public Vector3[] queue;                          // outside, front of the line first
        public Vector3 street;                           // where leavers walk off to
        public int nEntranceOut, nDoor, nDetector, nInside, nRestroomA, nRestroomB, nRestroomAIn, nRestroomBIn, nStaff, nStaffIn, nVipIn, nVipGate;
        public Collider vipGate; public Bounds vipArea;
        public readonly List<AutoDoor> doors = new();
        public readonly List<Vector3> cleanStops = new();
    }
    internal struct Spot { public Vector3 p; public Vector3 facing; public int node; public bool taken; }
    internal sealed class ClubSeat { public Seat shared; public Vector3 p; public Vector3 facing; public float height; public bool vip; public bool taken; public int node; public bool stool; }

    internal static partial class BodegaInterior
    {
        public static bool IsOchoNights(StoreData d) => d != null && (d.id == "calle-ocho-7" || d.id == "skycity/" + SkyCity.Site + "/6");

        static Material cementMat, muralMat, tagMat, spillMat, clubWallMat;

        // a wall between two floor points, both faces finished, with a collider
        static void Wall(Transform parent, Vector3 a, Vector3 b, float h, float t, Color tintA, Color tintB, Result res)
        {
            var d = b - a; float len = d.magnitude; if (len < .05f) return;
            var go = new GameObject("club wall"); go.transform.SetParent(parent, false);
            go.transform.localPosition = (a + b) / 2 + Vector3.up * h / 2; go.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(d.normalized, Vector3.up), Vector3.up);
            var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(len, h, t);
            Surface(go.transform, new Vector3(0, 0, t / 2 + .001f), Vector3.forward, Vector3.up, len, h, clubWallMat, tintA, res);
            Surface(go.transform, new Vector3(0, 0, -t / 2 - .001f), Vector3.back, Vector3.up, len, h, clubWallMat, tintB, res);
        }

        static Material ClipMat(string tex, float cutoff)
        {
            var m = new Material(Shader.Find("HDRP/Lit")) { name = "Club " + tex };
            var t = Resources.Load<Texture2D>("Bodega/" + tex); if (t) m.SetTexture("_BaseColorMap", t);
            m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", cutoff); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Smoothness", .2f); HDMaterial.ValidateMaterial(m); return m;
        }

        static void Decal(Transform root, Material m, Vector3 centre, Vector3 normal, Vector3 up, float w, float h, Result res)
        {
            var mesh = new Mesh { name = "club decal" };
            var right = Vector3.Cross(up, -normal).normalized; var c = centre + normal * .003f;
            mesh.vertices = new[] { c - right * w / 2 - up * h / 2, c - right * w / 2 + up * h / 2, c + right * w / 2 + up * h / 2, c + right * w / 2 - up * h / 2 };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            mesh.normals = new[] { normal, normal, normal, normal }; mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; mesh.RecalculateTangents(); mesh.RecalculateBounds(); res.owned.Add(mesh);
            var go = new GameObject("decal"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Light ClubLight(Transform root, Vector3 at, Color c, float lumens, float range, LightType type = LightType.Point, float volumetric = 0)
        {
            var go = new GameObject("club light"); go.transform.SetParent(root, false); go.transform.localPosition = at;
            var l = go.AddComponent<Light>(); l.type = type; l.range = range; l.lightUnit = LightUnit.Lumen; l.intensity = lumens; l.color = c; l.shadows = LightShadows.None;
            var hd = go.AddComponent<HDAdditionalLightData>(); hd.volumetricDimmer = volumetric; hd.affectsVolumetric = volumetric > 0;
            return l;
        }

        static VolumeProfile clubProfile;
        internal static float ClubEV = 5.2f;
        static VolumeProfile ClubProfile()
        {
            if (clubProfile) return clubProfile;
            clubProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var ex = clubProfile.Add<Exposure>(true); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(ClubEV);
            var fog = clubProfile.Add<Fog>(true);   // the haze machine
            fog.enabled.Override(true); fog.meanFreePath.Override(16f); fog.colorMode.Override(FogColorMode.ConstantColor); fog.color.Override(new Color(.012f, .01f, .016f));
            fog.enableVolumetricFog.Override(true); fog.albedo.Override(new Color(.85f, .85f, .9f)); fog.anisotropy.Override(.72f); fog.depthExtent.Override(32f);
            fog.globalLightProbeDimmer.Override(.15f); fog.maximumHeight.Override(140f); fog.baseHeight.Override(-5f);
            var bloom = clubProfile.Add<Bloom>(true); bloom.intensity.Override(.35f); bloom.threshold.Override(.9f); bloom.scatter.Override(.72f);
            return clubProfile;
        }
        internal static void SetClubEV(float ev) { ClubEV = ev; if (clubProfile && clubProfile.TryGet<Exposure>(out var ex)) ex.fixedExposure.Override(ev); }

        internal static ClubLayout BuildOchoNights(Transform R, StoreData d, float W, float D, float H, Result res)
        {
            Load(); LoadShopSurfaces();
            if (!cementMat) { cementMat = Tiled("cement_tile", null, .55f, .8f); muralMat = Tiled("mural_calle_ocho", null, .2f, 1); tagMat = ClipMat("tag_ocho", .35f); spillMat = ClipMat("spill", .2f); clubWallMat = Tiled("wall_paint", null, .25f, 3f); }
            bool elevated = d.id.StartsWith("skycity/", System.StringComparison.Ordinal);
            var L = new ClubLayout { W = W, D = D, H = H, zone = d.zone, name = elevated ? d.name : "Ocho Nights" };
            var rnd = new System.Random(d.seed * 41 + 3);
            var root = new GameObject("Ocho Nights fit-out").transform; root.SetParent(R, false);
            var fx = new GameObject("Fixtures").transform; fx.SetParent(root, false);
            var items = new List<(Part p, Matrix4x4 m)>(); var shelves = new List<Shelf>();
            float xL = -W / 2 + .12f, xR = W / 2 - .12f, zB = D - .12f, zP = 2.6f, y0 = FloorY;
            Color plum = new Color(.16f, .1f, .14f), plumLight = new Color(.3f, .2f, .26f), tileWhite = new Color(.86f, .86f, .84f), black = new Color(.05f, .05f, .055f);

            // ================================================================ shell
            Surface(root, new Vector3(0, y0, zP / 2), Vector3.up, Vector3.forward, W - .24f, zP, terrazzoMat, Color.white, res);
            Surface(root, new Vector3(0, y0, (zP + D) / 2), Vector3.up, Vector3.forward, W - .24f, D - zP - .1f, cementMat, new Color(.8f, .78f, .76f), res);
            if (!elevated) Surface(root, new Vector3(xL + .002f, H / 2, D / 2), Vector3.right, Vector3.up, D - .1f, H, clubWallMat, plum, res);
            if (!elevated) Surface(root, new Vector3(xR - .002f, H / 2, D / 2), Vector3.left, Vector3.up, D - .1f, H, clubWallMat, plum, res);
            Surface(root, new Vector3(0, H / 2, zB - .002f), Vector3.back, Vector3.up, W - .24f, H, clubWallMat, black, res);
            L.ceil = H - .002f;
            Surface(root, new Vector3(0, L.ceil, D / 2), Vector3.down, Vector3.forward, W - .24f, D - .1f, clubWallMat, new Color(.03f, .03f, .035f), res);
            // the vestibule partition: security and the coat check in front, the club behind, a 2.8 m opening in the middle
            Wall(fx, new Vector3(xL, 0, zP), new Vector3(-1.4f, 0, zP), H, .14f, plum, plumLight, res);
            Wall(fx, new Vector3(1.4f, 0, zP), new Vector3(xR, 0, zP), H, .14f, plum, plumLight, res);

            // ================================================================ vestibule: line, security, host, coat check
            foreach (float x in new[] { -.95f, .95f })
            {
                Place(fx, "stanchion", new Vector3(x, y0, .6f), Vector3.forward, res); Place(fx, "stanchion", new Vector3(x, y0, 2.1f), Vector3.forward, res);
                Place(fx, "velvet_rope", new Vector3(x, y0, .6f), Vector3.right, res);
            }
            var det = Place(fx, "metal_detector", new Vector3(0, y0, 1.35f), Vector3.back, res, false);
            if (det) foreach (float x in new[] { -.42f, .42f }) { var bc = det.AddComponent<BoxCollider>(); bc.center = new Vector3(x, 1.05f, 0); bc.size = new Vector3(.12f, 2.1f, .5f); }
            L.detector = new Vector3(0, y0, 1.35f);
            Place(fx, "host_podium", new Vector3(1.6f, y0, 1.3f), Vector3.left, res);
            L.host = new Vector3(2.05f, y0, 1.3f); L.hostFacing = Vector3.left;
            L.security = new Vector3(-1.5f, y0, 1.45f); L.securityFacing = Vector3.right;
            Place(fx, "coat_check_counter", new Vector3(-3.4f, y0, 1.35f), Vector3.right, res);
            var rail = Place(fx, "coat_rail", new Vector3(-5.6f, y0, 1.35f), Vector3.right, res, false);
            if (rail) HangRail(items, rail.transform, new Vector3(-.75f, 1.762f, 0), Vector3.right, 1.5f, "jacket", .95f, rnd);
            if (rail) HangRail(items, rail.transform, new Vector3(-.78f, 1.762f, 0), Vector3.right, .5f, "hoodie", .9f, rnd);
            L.coatAttendant = new Vector3(-4.35f, y0, 1.35f); L.coatFacing = Vector3.right;
            Place(fx, "club_sign_4", new Vector3(-3.4f, 2.45f, 1.35f), Vector3.right, res, false);
            Place(fx, "event_screen", new Vector3(4.2f, 1.75f, zP - .075f), Vector3.back, res, false);
            if (!elevated) Place(fx, "neon_ocho_nights", new Vector3(4.15f, 2.95f, zP - .075f), Vector3.back, res, false);
            Place(fx, "neon_palm_text", new Vector3(-3.6f, 3.0f, zP - .075f), Vector3.back, res, false);
            Place(fx, "club_poster_0", new Vector3(xR - .005f, 1.15f, .9f), Vector3.left, res, false);
            Place(fx, "club_poster_1", new Vector3(xR - .005f, 1.15f, 1.75f), Vector3.left, res, false);
            Place(fx, "club_poster_7", new Vector3(-1.9f, 1.25f, zP - .075f), Vector3.back, res, false);
            Place(fx, "club_sign_7", new Vector3(xR - .005f, 2.35f, 1.3f), Vector3.left, res, false);
            PolyHaven(fx, "potted_plant_04", new Vector3(3.3f, y0, .55f), Vector3.back, res);
            PolyHaven(fx, "potted_plant_04", new Vector3(-2.2f, y0, .5f), Vector3.back, res);
            Place(fx, "dome_camera", new Vector3(0, L.ceil, 1.9f), Vector3.forward, res, false);

            // ================================================================ VIP: booth, lounge chairs, rope with a guarded gap
            float xVip = xL + 3.0f;
            var booth = OnWall(fx, "vip_booth", new Vector3(xL, y0, 4.45f), Vector3.right, res, false);
            if (booth)
            {
                AddBoothColliders(booth.transform);
                var tb = Place(fx, "vip_table", booth.transform.parent.InverseTransformPoint(booth.transform.TransformPoint(new Vector3(0, 0, -.35f))), Vector3.forward, res);
                if (tb) { VipTableDressing(items, tb.transform, rnd, true); }
                for (int k = 0; k < 6; k++)
                {
                    float a = Mathf.Deg2Rad * (22 + k * 27);
                    var local = new Vector3(-1.22f * Mathf.Cos(a), 0, -1.22f * Mathf.Sin(a));
                    var p = booth.transform.parent.InverseTransformPoint(booth.transform.TransformPoint(local));
                    var face = booth.transform.parent.InverseTransformDirection(booth.transform.TransformDirection((new Vector3(0, 0, -.3f) - local).normalized));
                    L.seats.Add(new ClubSeat { p = new Vector3(p.x, y0, p.z), facing = Flat(face), height = .47f, vip = true });
                }
            }
            foreach (int s in new[] { -1, 1 })
            {
                var c = Place(fx, "lounge_chair", new Vector3(xL + 1.45f + s * .78f, y0, 6.25f), new Vector3(-s, 0, 0), res);
                if (c) L.seats.Add(new ClubSeat { p = new Vector3(xL + 1.45f + s * .78f - s * .03f, y0, 6.25f), facing = new Vector3(-s, 0, 0), height = .43f, vip = true });
            }
            var vt2 = Place(fx, "vip_table", new Vector3(xL + 1.45f, y0, 6.25f), Vector3.forward, res); if (vt2) VipTableDressing(items, vt2.transform, rnd, false);
            foreach (var (z0, z1) in new[] { (2.9f, 4.4f), (5.4f, 6.9f) })
            {
                Place(fx, "stanchion", new Vector3(xVip, y0, z0), Vector3.forward, res); Place(fx, "stanchion", new Vector3(xVip, y0, z1), Vector3.forward, res);
                Place(fx, "velvet_rope", new Vector3(xVip, y0, z0), Vector3.right, res);
            }
            Place(fx, "velvet_rope", new Vector3(xVip, y0, 6.9f), Vector3.forward, res); Place(fx, "stanchion", new Vector3(xVip - 1.5f, y0, 6.9f), Vector3.forward, res);
            Place(fx, "velvet_rope", new Vector3(xVip - 1.5f, y0, 6.9f), Vector3.forward, res);
            {
                var g = new GameObject("VIP gate"); g.transform.SetParent(fx, false); g.transform.localPosition = new Vector3(xVip, 1f, 4.9f);
                var bc = g.AddComponent<BoxCollider>(); bc.size = new Vector3(.3f, 2f, 1f); L.vipGate = bc;
                L.vipArea = new Bounds(new Vector3((xL + xVip) / 2, 1, 4.9f), new Vector3(xVip - xL, 2, 4.2f));
            }
            L.vipGuard = new Vector3(xVip + .45f, y0, 4.15f); L.vipGuardFacing = Vector3.right;
            if (!elevated) Decal(root, muralMat, new Vector3(xL + .003f, 2.3f, 4.6f), Vector3.right, Vector3.up, 3.6f, 1.8f, res);
            Place(fx, "neon_vip", new Vector3(xL + .01f, 2.65f, 6.75f), Vector3.right, res, false);
            Place(fx, "dome_camera", new Vector3(xL + 1.2f, L.ceil, 3.2f), Vector3.forward, res, false);

            // lounge against the partition: a sofa and a low table
            var sofa = Place(fx, "lounge_sofa", new Vector3(-2.65f, y0, zP + .07f + .43f), Vector3.forward, res);
            if (sofa) foreach (float x in new[] { -.6f, 0f, .6f }) L.seats.Add(new ClubSeat { p = new Vector3(-2.65f + x, y0, zP + .55f), facing = Vector3.forward, height = .43f });
            var lt = Place(fx, "vip_table", new Vector3(-2.65f, y0, 4.15f), Vector3.forward, res); if (lt) VipTableDressing(items, lt.transform, rnd, false);
            Decal(root, tagMat, new Vector3(3.9f, 2.0f, zP + .072f), Vector3.forward, Vector3.up, 3.0f, 1.5f, res);

            // ================================================================ restrooms (back left) and the emergency exit
            float zR = D - 2.7f, xRw = xL + 3.3f, xDiv = xL + 1.65f;
            Color restroom = new Color(.82f, .8f, .78f);
            Wall(fx, new Vector3(xL, 0, zR), new Vector3(xL + .5f, 0, zR), H, .12f, restroom, plum, res);
            Wall(fx, new Vector3(xL + 1.4f, 0, zR), new Vector3(xL + 2.15f, 0, zR), H, .12f, restroom, plum, res);
            Wall(fx, new Vector3(xL + 3.05f, 0, zR), new Vector3(xRw, 0, zR), H, .12f, restroom, plum, res);
            Wall(fx, new Vector3(xRw, 0, zR), new Vector3(xRw, 0, zB), H, .12f, restroom, plum, res);
            Wall(fx, new Vector3(xDiv, 0, zR), new Vector3(xDiv, 0, zB), H, .1f, restroom, restroom, res);
            Surface(root, new Vector3((xL + xRw) / 2, y0 + .002f, (zR + zB) / 2), Vector3.up, Vector3.forward, xRw - xL, zB - zR, terrazzoMat, Color.white, res);
            foreach (var (x, sign, room) in new[] { (xL + .95f, 0, 0), (xL + 2.6f, 1, 1) })
            {
                Place(fx, "door_frame", new Vector3(x, y0, zR), Vector3.back, res, false);
                var leaf = Place(fx, "door_leaf", new Vector3(x - .43f, y0, zR), Vector3.back, res);
                if (leaf) { var ad = leaf.AddComponent<AutoDoor>(); ad.swing = 95; L.doors.Add(ad); }
                Place(fx, "club_sign_" + sign, new Vector3(x, 2.35f, zR - .07f), Vector3.back, res, false);
                // inside: a stall with a toilet at the back, a vanity with a lit mirror along the divider, a hand dryer
                float xs = room == 0 ? xL + .52f : xRw - .52f, xv = room == 0 ? xDiv - .06f : xDiv + .06f; var inward = room == 0 ? Vector3.left : Vector3.right;
                var stall = Place(fx, "toilet_stall", new Vector3(xs, y0, zB - 1.16f), Vector3.back, res);
                Place(fx, "toilet", new Vector3(xs, y0, zB - .36f), Vector3.back, res);
                OnWall(fx, "sink_vanity", new Vector3(xv, y0, zR + 1.05f), inward, res);
                OnWall(fx, "mirror_lit", new Vector3(xv, 1.6f, zR + 1.05f), inward, res, false);
                OnWall(fx, "hand_dryer", new Vector3(room == 0 ? xL : xRw - .06f, 1.25f, zR + .55f), room == 0 ? Vector3.right : Vector3.left, res, false);
                L.restroomLights.Add(ClubLight(root, new Vector3((room == 0 ? (xL + xDiv) : (xDiv + xRw)) / 2, L.ceil - .3f, (zR + zB) / 2), new Color(.95f, .97f, 1f), 2200, 4));
            }
            Place(fx, "club_sign_6", new Vector3(xL + 1.78f, 1.6f, zR - .07f), Vector3.back, res, false);   // BAÑOS
            OnWall(fx, "door_exit", new Vector3(xL, y0, 8.15f), Vector3.right, res);
            OnWall(fx, "exit_sign", new Vector3(xL, 2.42f, 8.15f), Vector3.right, res, false);

            // ================================================================ staff / storage room (back right)
            float zS = D - 2.9f, xS = xR - 2.6f;
            Wall(fx, new Vector3(xS, 0, zS), new Vector3(xR - 1.35f, 0, zS), H, .12f, new Color(.55f, .55f, .52f), plum, res);
            Wall(fx, new Vector3(xR - .45f, 0, zS), new Vector3(xR, 0, zS), H, .12f, new Color(.55f, .55f, .52f), plum, res);
            Wall(fx, new Vector3(xS, 0, zS), new Vector3(xS, 0, zB), H, .12f, plum, new Color(.55f, .55f, .52f), res);
            Surface(root, new Vector3((xS + xR) / 2, y0 + .002f, (zS + zB) / 2), Vector3.up, Vector3.forward, xR - xS, zB - zS, concreteMat, new Color(.6f, .6f, .58f), res);
            {
                float x = xR - .9f;
                Place(fx, "door_frame", new Vector3(x, y0, zS), Vector3.back, res, false);
                var leaf = Place(fx, "door_leaf", new Vector3(x - .43f, y0, zS), Vector3.back, res);
                if (leaf) { var ad = leaf.AddComponent<AutoDoor>(); ad.swing = -95; L.doors.Add(ad); }
                Place(fx, "club_sign_3", new Vector3(x, 2.35f, zS - .07f), Vector3.back, res, false);
                OnWall(fx, "exit_sign", new Vector3(x, 2.6f, zS - .06f), Vector3.back, res, false);
                PolyHaven(fx, "steel_frame_shelves_01", new Vector3(xS + .75f, y0, zB - .35f), Vector3.back, res);
                PolyHaven(fx, "steel_frame_shelves_02", new Vector3(xS + 1.85f, y0, zB - .35f), Vector3.back, res);
                for (int k = 0; k < 3; k++) Place(fx, "keg", new Vector3(xS + .35f + k * .46f, y0, zS + .45f), Vector3.forward, res);
                Place(fx, "keg", new Vector3(xS + .58f, y0 + .63f, zS + .45f), Quaternion.Euler(0, 30, 0) * Vector3.forward, res);
                for (int k = 0; k < 4; k++) Place(fx, "bottle_crate", new Vector3(xR - .35f, y0 + (k % 2) * .3f, zS + .9f + (k / 2) * .32f), Vector3.left, res);
                Place(fx, "glass_rack", new Vector3(xS + .5f, y0, zB - 1.2f), Vector3.forward, res);
                Place(fx, "carton_large", new Vector3(xS + 1.2f, y0, zB - 1.25f), Quaternion.Euler(0, 12, 0) * Vector3.forward, res, false);
                Place(fx, "gun_safe", new Vector3(xR - .5f, y0, zB - 1.35f), Vector3.left, res);   // the night's takings
                L.restroomLights.Add(ClubLight(root, new Vector3((xS + xR) / 2, L.ceil - .3f, (zS + zB) / 2), new Color(1f, .95f, .85f), 2400, 5));
            }

            // ================================================================ the bar (right side)
            float xBar = xR - .53f - 1.0f - .59f;
            for (int k = 0; k < 2; k++)
            {
                float z = 4.4f + k * 2.4f;
                var bb = OnWall(fx, "club_backbar", new Vector3(xR, y0, z), Vector3.left, res);
                if (bb) ClubBackBar(bb.transform, shelves, items, rnd);
                var bc = Place(fx, "club_bar", new Vector3(xBar, y0, z), Vector3.left, res); if (!bc) continue;
                var t = bc.transform;
                BarTop(items, t, rnd, k);
                for (int s = 0; s < 4; s++)
                {
                    float lx = -.9f + s * .6f;
                    var sp = fx.InverseTransformPoint(t.TransformPoint(new Vector3(lx, 0, .82f)));
                    Place(fx, "bar_stool", sp, Vector3.left, res);
                    L.seats.Add(new ClubSeat { p = new Vector3(sp.x, y0, sp.z), facing = Vector3.right, height = .8f, stool = true });
                }
                L.barSpots.Add(new Spot { p = new Vector3(xBar - .95f, y0, z + 1.2f), facing = Vector3.right });
            }
            Wall(fx, new Vector3(xBar + .6f, 0, 3.18f), new Vector3(xR, 0, 3.18f), 1.1f, .1f, plum, plum, res);   // closes the bartenders' aisle at the front
            L.counter = new Vector3(xBar - 1.2f, 0, 5.6f);
            L.bartenderA = new Vector3(xR - 1.05f, y0, 3.7f); L.bartenderB = new Vector3(xR - 1.05f, y0, 7.9f);
            for (float z = 3.8f; z < 8.0f; z += 1.2f) Place(fx, "pendant_lamp", new Vector3(xBar, L.ceil, z), Vector3.forward, res, false);
            L.house.Add(ClubLight(root, new Vector3(xBar - .2f, L.ceil - .9f, 4.6f), new Color(1f, .7f, .45f), 700, 5));
            L.house.Add(ClubLight(root, new Vector3(xBar - .2f, L.ceil - .9f, 7.0f), new Color(1f, .7f, .45f), 700, 5));
            Place(fx, "neon_bar", new Vector3(xR - .01f, 3.15f, 5.6f), Vector3.left, res, false);
            Place(fx, "neon_crown", new Vector3(xR - .01f, 3.1f, 3.7f), Vector3.left, res, false);
            Place(fx, "neon_salsa", new Vector3(xR - .01f, 3.1f, 7.6f), Vector3.left, res, false);
            Place(fx, "dome_camera", new Vector3(xBar, L.ceil, 6.0f), Vector3.forward, res, false);
            // standing tables
            foreach (var tp in new[] { new Vector3(2.35f, y0, 3.4f), new Vector3(2.85f, y0, 8.8f) })
            {
                var ct = Place(fx, "cocktail_table", tp, Vector3.forward, res); if (!ct) continue;
                CocktailDressing(items, ct.transform, rnd);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.1f + .4f; var p = tp + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .62f;
                    L.groupSpots.Add(new Spot { p = p, facing = Flat(tp - p) });
                }
                L.cleanStops.Add(tp + new Vector3(.55f, 0, -.3f));
            }
            L.cleanStops.Add(new Vector3(-2.65f, y0, 4.3f)); L.cleanStops.Add(new Vector3(xBar - 1.0f, y0, 3.6f)); L.cleanStops.Add(new Vector3(xBar - 1.0f, y0, 7.9f));

            // ================================================================ dance floor, DJ riser, sound, LED wall
            float fx0 = -.3f, fz0 = 6.4f; int nx = 5, nz = 4;
            L.floorCentre = new Vector3(fx0, 0, fz0); L.floorSize = new Vector3(nx, .4f, nz);
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    var tile = Place(fx, "led_floor_tile", new Vector3(fx0 - nx / 2f + .5f + i, y0, fz0 - nz / 2f + .5f + k), Vector3.forward, res);
                    if (tile) { var mr = tile.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; L.floorTiles.Add(mr); }
                }
            for (float x = fx0 - nx / 2f + .45f; x < fx0 + nx / 2f - .3f; x += .82f)
                for (float z = fz0 - nz / 2f + .45f; z < fz0 + nz / 2f - .3f; z += .8f)
                    L.danceSpots.Add(new Spot { p = new Vector3(x + Rand(rnd, -.18f, .18f), y0 + .082f, z + Rand(rnd, -.18f, .18f)), facing = Vector3.forward });
            float rx = .35f, rz = zB - 1.15f;
            var riser = Place(fx, "stage_riser", new Vector3(rx, y0, rz), Vector3.back, res, false);
            if (riser)
            {   // walkable: the deck and two steps (the model's steps are on its local -x end, room +x after the turn)
                foreach (var (c, s) in new[] { (new Vector3(0, .22f, 0), new Vector3(4.8f, .44f, 2.3f)), (new Vector3(-2.55f, .15f, .6f), new Vector3(.3f, .3f, .9f)), (new Vector3(-2.85f, .075f, .6f), new Vector3(.3f, .15f, .9f)) })
                { var bc = riser.AddComponent<BoxCollider>(); bc.center = c; bc.size = s; }
            }
            var dj = Place(fx, "dj_booth", new Vector3(rx, y0 + .45f, zB - .93f), Vector3.back, res);
            if (dj)
            {
                dj.transform.localScale = new Vector3(1, 1, .8f);
                float top = y0 + .45f + 1.0f, zt = zB - .93f + .18f;
                Place(fx, "cdj", new Vector3(rx - .43f, top, zt), Vector3.forward, res, false);
                Place(fx, "mixer", new Vector3(rx, top, zt), Vector3.forward, res, false);
                Place(fx, "cdj", new Vector3(rx + .43f, top, zt), Vector3.forward, res, false);
                Place(fx, "laptop", new Vector3(rx + .9f, top, zt + .02f), Quaternion.Euler(0, 200, 0) * Vector3.forward, res, false);
                Place(fx, "turntable", new Vector3(rx - .95f, top, zt), Vector3.forward, res, false);
                Place(fx, "headphones", new Vector3(rx - .2f, top, zt + .2f), Quaternion.Euler(0, 70, 0) * Vector3.forward, res, false);
                L.decks = new[] { new Vector3(rx - .43f, top + .12f, zt - .05f), new Vector3(rx, top + .12f, zt), new Vector3(rx + .43f, top + .12f, zt - .05f) };
                L.djSpot = new Vector3(rx, y0 + .45f, zt + .48f); L.djTalk = new Vector3(rx, 0, zB - 2.3f - .8f);
                foreach (int s in new[] { -1, 1 }) Place(fx, "monitor_wedge", new Vector3(rx + s * 1.25f, y0 + .45f, zt + .55f), Vector3.forward, res, false);
            }
            foreach (int s in new[] { -1, 1 })
            {
                var sp = new Vector3(rx + s * 2.8f, y0, zB - .9f);
                Place(fx, "subwoofer", sp, Vector3.back, res); Place(fx, "speaker_top", sp + Vector3.up * .66f, Vector3.back, res, false);
                Place(fx, "subwoofer", sp + new Vector3(s * .66f, 0, 0), Vector3.back, res);
            }
            for (int i = 0; i < 9; i++)
                for (int j = 0; j < 4; j++)
                {
                    var p = OnWall(fx, "led_wall_panel", new Vector3(rx + (i - 4) * .5f, 1.2f + j * .5f, zB), Vector3.back, res, false);
                    if (p) { var mr = p.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; L.ledWall.Add(mr); }
                }
            L.ledGlow = ClubLight(root, new Vector3(rx, 2.2f, zB - 1.6f), Color.magenta, 1200, 7);
            {
                Place(fx, "holo_pedestal", new Vector3(-2.75f, y0, 9.35f), Vector3.back, res);
                L.holo = new Vector3(-2.75f, y0 + .19f, 9.35f);
            }

            // ================================================================ lighting rig over the floor
            float ty = H - .35f, tx0 = fx0 - nx / 2f - .2f, tx1 = fx0 + nx / 2f + .2f, tz0 = fz0 - nz / 2f - .2f, tz1 = fz0 + nz / 2f + .2f;
            foreach (float z in new[] { tz0, tz1 })
                for (int k = 0; k < 2; k++) { var tr = Place(fx, "truss_3m", new Vector3(Mathf.Lerp(tx0, tx1, .25f + .5f * k), ty, z), Vector3.forward, res, false); if (tr) tr.transform.localScale = new Vector3((tx1 - tx0) / 6f, 1, 1); }
            foreach (float x in new[] { tx0, tx1 })
                for (int k = 0; k < 2; k++) { var tr = Place(fx, "truss_3m", new Vector3(x, ty, Mathf.Lerp(tz0, tz1, .25f + .5f * k)), Vector3.right, res, false); if (tr) tr.transform.localScale = new Vector3((tz1 - tz0) / 6f, 1, 1); }
            foreach (var hp in new[] { new Vector3(tx0 + .6f, 0, tz0), new Vector3(fx0, 0, tz0), new Vector3(tx1 - .6f, 0, tz0), new Vector3(tx0 + .6f, 0, tz1), new Vector3(fx0, 0, tz1), new Vector3(tx1 - .6f, 0, tz1) })
                L.movers.Add(MovingHead(fx, root, new Vector3(hp.x, ty - .17f, hp.z), res));
            foreach (var (p, aim) in new[] { (new Vector3(tx0, ty - .2f, tz0), new Vector3(xL, 1.6f, 4.5f)), (new Vector3(tx1, ty - .2f, tz0), new Vector3(xR, 1.8f, 5.0f)), (new Vector3(tx0, ty - .2f, tz1), new Vector3(xL + 1f, 1.5f, 9.0f)), (new Vector3(tx1, ty - .2f, tz1), new Vector3(xR - 2f, 1.5f, zS)) })
            {
                var par = Place(fx, "par_can", p, (aim - p).normalized, res, false);
                var wl = ClubLight(root, p, Color.white, 900, 9, LightType.Spot); wl.spotAngle = 40; wl.innerSpotAngle = 18; wl.transform.localRotation = Quaternion.LookRotation(aim - p); L.washes.Add(wl);
            }
            foreach (float x in new[] { tx0, tx1 })
            {
                var st = Place(fx, "strobe_panel", new Vector3(x, ty - .3f, fz0), Quaternion.Euler(90, 0, 0), res);
                var sl = ClubLight(root, new Vector3(x, ty - .45f, fz0), Color.white, 0, 9);
                L.strobes.Add((sl, st ? st.GetComponent<MeshRenderer>() : null));
            }
            var ball = Place(fx, "mirror_ball", new Vector3(fx0, H - .95f, fz0), Vector3.forward, res, false); if (ball) L.mirrorBall = ball.transform;
            L.house.Add(ClubLight(root, new Vector3(-2.6f, L.ceil - .5f, 3.6f), new Color(1f, .55f, .35f), 450, 5));
            L.house.Add(ClubLight(root, new Vector3(xL + 1.1f, L.ceil - .9f, 4.45f), new Color(1f, .58f, .3f), 1400, 4.5f));
            L.house.Add(ClubLight(root, new Vector3(xL + 1.45f, L.ceil - 1.0f, 6.25f), new Color(1f, .5f, .35f), 900, 3.5f));
            Place(fx, "pendant_lamp", new Vector3(xL + 1.1f, L.ceil, 4.45f), Vector3.forward, res, false);
            Place(fx, "pendant_lamp", new Vector3(xL + 1.45f, L.ceil, 6.25f), Vector3.forward, res, false);
            L.house.Add(ClubLight(root, new Vector3(0, L.ceil - .4f, 1.4f), new Color(1f, .75f, .6f), 300, 5));
            L.house.Add(ClubLight(root, new Vector3(-3.6f, L.ceil - .4f, 1.3f), new Color(1f, .75f, .6f), 220, 4));
            L.house.Add(ClubLight(root, new Vector3(-2.6f, L.ceil - .5f, 8.9f), new Color(.6f, .4f, 1f), 400, 5));

            // neon: every glowing tube in the room (the show animates them gently)
            foreach (var mr in fx.GetComponentsInChildren<MeshRenderer>())
                if (mr.gameObject.name.StartsWith("neon_")) { mr.shadowCastingMode = ShadowCastingMode.Off; L.neon.Add(mr); }

            // ---- lived-in: spilled drinks by the bar and the floor's edge, a dropped napkin
            Decal(root, spillMat, new Vector3(xBar - 1.0f, y0 + .002f, 5.2f), Vector3.up, Vector3.forward, .7f, .7f, res);
            Decal(root, spillMat, new Vector3(fx0 + 2.7f, y0 + .002f, 8.6f), Vector3.up, Vector3.right, .55f, .55f, res);
            Decal(root, spillMat, new Vector3(-1.2f, y0 + .002f, 3.9f), Vector3.up, Vector3.forward, .45f, .45f, res);

            // ================================================================ walking graph (aisles), queue outside
            int N(Vector3 p) { L.nodes.Add(new Vector3(p.x, y0, p.z)); return L.nodes.Count - 1; }
            L.nEntranceOut = N(new Vector3(.4f, 0, -.9f)); L.nDoor = N(new Vector3(0, 0, .35f)); L.nDetector = N(new Vector3(0, 0, 1.35f)); L.nInside = N(new Vector3(0, 0, 3.1f));
            int nLounge = N(new Vector3(-1.9f, 0, 4.0f)), nBarA = N(new Vector3(xBar - 1.45f, 0, 3.8f)), nBarB = N(new Vector3(xBar - 1.45f, 0, 5.6f)), nBarC = N(new Vector3(xBar - 1.45f, 0, 7.8f));
            int nFloorF = N(new Vector3(fx0, 0, 4.0f)); L.nVipGate = N(new Vector3(xVip + .55f, 0, 4.9f)); L.nVipIn = N(new Vector3(xVip - .9f, 0, 4.9f));
            int nLeft = N(new Vector3(xVip + .45f, 0, 6.6f)), nBackL = N(new Vector3(-3.0f, 0, 8.75f));
            L.nRestroomA = N(new Vector3(xL + .95f, 0, zR - .55f)); L.nRestroomB = N(new Vector3(xL + 2.6f, 0, zR - .55f));
            L.nRestroomAIn = N(new Vector3(xL + .75f, 0, zR + .7f)); L.nRestroomBIn = N(new Vector3(xRw - .75f, 0, zR + .7f));
            int nBackR = N(new Vector3(1.9f, 0, 8.95f)), nDj = N(new Vector3(rx, 0, rz - 1.55f)), nRight = N(new Vector3(xBar - 1.45f, 0, 6.6f));
            L.nStaff = N(new Vector3(xR - .9f, 0, zS - .5f)); L.nStaffIn = N(new Vector3(xR - 1.1f, 0, zS + .8f));
            int nAisleBack = N(new Vector3(xR - 1.05f, 0, 8.3f));
            foreach (var (a, b) in new[] { (L.nEntranceOut, L.nDoor), (L.nDoor, L.nDetector), (L.nDetector, L.nInside), (L.nInside, nLounge), (L.nInside, nFloorF), (L.nInside, nBarA),
                (nBarA, nBarB), (nBarB, nRight), (nRight, nBarC), (nBarC, nBackR), (nBackR, nDj), (nDj, nBackL), (nBackL, L.nRestroomA), (nBackL, L.nRestroomB), (L.nRestroomA, L.nRestroomAIn), (L.nRestroomB, L.nRestroomBIn),
                (nLounge, L.nVipGate), (L.nVipGate, L.nVipIn), (L.nVipGate, nLeft), (nLeft, nBackL), (nFloorF, nLounge), (nFloorF, nBarA), (nBackR, L.nStaff), (L.nStaff, L.nStaffIn), (L.nStaff, nAisleBack), (nBarC, L.nStaff) })
                L.edges.Add((a, b));
            // every place people go is reached from its nearest aisle node
            int Nearest(Vector3 p) { int best = 0; float bd = 1e9f; for (int i = 0; i < L.nodes.Count; i++) { if (i == L.nEntranceOut || i == L.nDoor || i == L.nDetector || i == L.nRestroomAIn || i == L.nRestroomBIn || i == L.nStaffIn || (i == L.nVipIn) != L.vipArea.Contains(new Vector3(p.x, 1, p.z))) continue; float dd = (L.nodes[i] - p).sqrMagnitude; if (dd < bd) { bd = dd; best = i; } } return best; }
            for (int i = 0; i < L.danceSpots.Count; i++) { var s = L.danceSpots[i]; s.node = Nearest(s.p); L.danceSpots[i] = s; }
            for (int i = 0; i < L.barSpots.Count; i++) { var s = L.barSpots[i]; s.node = Nearest(s.p); L.barSpots[i] = s; }
            for (int i = 0; i < L.groupSpots.Count; i++) { var s = L.groupSpots[i]; s.node = Nearest(s.p); L.groupSpots[i] = s; }
            foreach (var s in L.seats) s.node = s.vip ? L.nVipIn : Nearest(s.p);
            L.queue = new Vector3[6]; for (int k = 0; k < 6; k++) L.queue[k] = new Vector3(2.3f + k * .72f, 0, -1.0f);
            L.street = new Vector3(-6.5f, 0, -2.2f);
            foreach (int s in new[] { 0, 1 }) { Place(fx, "stanchion", new Vector3(1.9f + s * 3.0f, 0, -1.55f), Vector3.forward, res); }
            Place(fx, "velvet_rope", new Vector3(3.4f, 0, -1.55f), Vector3.forward, res); Place(fx, "stanchion", new Vector3(3.4f, 0, -1.55f), Vector3.forward, res);
            Place(fx, "velvet_rope", new Vector3(4.9f, 0, -1.55f), Vector3.forward, res);

            // ---- the haze and the club's own exposure
            {
                var vgo = new GameObject("Club exposure and haze"); vgo.transform.SetParent(root, false); vgo.transform.localPosition = new Vector3(0, H / 2, D / 2);
                var bc = vgo.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(W - .3f, H, D - .3f);
                var vol = vgo.AddComponent<Volume>(); vol.isGlobal = false; vol.priority = 50; vol.blendDistance = 1.5f; vol.sharedProfile = ClubProfile();
            }
            // ---- small goods (glasses, bottles, garments, candles): built when the player is close, merged per material
            if (items.Count > 0) shelves.Add(new Shelf { items = items, family = "items" });
            var contents = root.gameObject.AddComponent<BodegaContents>();
            var th = ThemeFor(5, rnd); th.damage = 0;
            contents.Setup(shelves, d.seed, th, d.zone, new List<Light>(), W, D, H);
            res.report.Add($"Ocho Nights: {L.seats.Count} seats, {L.danceSpots.Count} dance spots, {L.movers.Count} moving heads, {items.Count} small goods");
            return L;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        static void AddBoothColliders(Transform booth)
        {   // the curved booth: a seat ring and a back ring of boxes, so people and the player can sit/stand around it
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * (i + .5f) / 6; var dir = new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a));
                var seat = booth.gameObject.AddComponent<BoxCollider>(); seat.center = dir * 1.22f + Vector3.up * .23f; seat.size = new Vector3(.5f, .46f, .5f);
                var back = booth.gameObject.AddComponent<BoxCollider>(); back.center = dir * 1.5f + Vector3.up * .5f; back.size = new Vector3(.6f, 1.0f, .2f);
            }
        }

        static void VipTableDressing(List<(Part p, Matrix4x4 m)> items, Transform t, System.Random r, bool bottle)
        {
            float top = .505f;
            if (bottle) Put(items, "ice_bucket", At(t, new Vector3(0, top, 0), Quaternion.identity));
            Put(items, "candle_jar", At(t, new Vector3(.18f, top, -.15f), Quaternion.identity));
            string[] g = { "glass_flute", "glass_flute", "glass_rocks", "glass_martini", "glass_highball" };
            int n = 3 + r.Next(3);
            for (int k = 0; k < n; k++) { float a = k * 1.3f + .5f; Put(items, g[r.Next(g.Length)], At(t, new Vector3(Mathf.Cos(a) * .3f, top, Mathf.Sin(a) * .3f), Quaternion.Euler(0, r.Next(360), 0))); }
            Put(items, "napkin_stack", At(t, new Vector3(-.22f, top, .12f), Quaternion.Euler(0, r.Next(-20, 20), 0)));
            if (r.Next(2) == 0) Put(items, "ashtray", At(t, new Vector3(-.05f, top, -.28f), Quaternion.identity));
            Put(items, "menu_tent", At(t, new Vector3(.05f, top, .25f), Quaternion.Euler(0, r.Next(360), 0)));
        }
        static void CocktailDressing(List<(Part p, Matrix4x4 m)> items, Transform t, System.Random r)
        {
            float top = 1.072f;
            Put(items, "candle_jar", At(t, new Vector3(0, top, 0), Quaternion.identity));
            string[] g = { "glass_highball", "glass_rocks", "glass_martini", "beer_bottle", "glass_empty" };
            for (int k = 0; k < 3; k++) { float a = k * 2.1f + .2f; Put(items, g[r.Next(g.Length)], At(t, new Vector3(Mathf.Cos(a) * .19f, top, Mathf.Sin(a) * .19f), Quaternion.Euler(0, r.Next(360), 0))); }
            Put(items, "napkin_stack", At(t, new Vector3(-.12f, top, .14f), Quaternion.identity));
        }
        static void BarTop(List<(Part p, Matrix4x4 m)> items, Transform t, System.Random r, int section)
        {
            float top = 1.11f;   // customer side +z, bartender side -z
            Put(items, "bar_mat", At(t, new Vector3(section == 0 ? .7f : -.6f, top, -.05f), Quaternion.identity));
            Put(items, "napkin_stack", At(t, new Vector3(-1.0f, top, .15f), Quaternion.identity));
            Put(items, "menu_tent", At(t, new Vector3(.0f, top, .2f), Quaternion.Euler(0, 90, 0)));
            Put(items, "candle_jar", At(t, new Vector3(.45f, top, .22f), Quaternion.identity));
            if (section == 0) { Put(items, "tip_jar", At(t, new Vector3(-.3f, top, -.1f), Quaternion.identity)); Put(items, "bar_pos", At(t, new Vector3(1.0f, top, -.2f), Quaternion.Euler(0, 180, 0))); }
            else Put(items, "cocktail_shaker", At(t, new Vector3(-.55f, top + .012f, -.05f), Quaternion.identity));
            string[] g = { "glass_highball", "glass_rocks", "glass_martini", "glass_shot", "beer_bottle", "glass_empty", "glass_flute" };
            for (int s = 0; s < 4; s++)
            {
                if (r.Next(3) == 0) continue;
                float lx = -.9f + s * .6f + Rand(r, -.08f, .08f);
                Put(items, g[r.Next(g.Length)], At(t, new Vector3(lx, top, .25f + Rand(r, -.04f, .04f)), Quaternion.Euler(0, r.Next(360), 0)));
            }
            // the bartenders' working shelf: glasses racked and a few bottles in the speed rail
            for (int k = 0; k < 2; k++) Put(items, "glass_rack", At(t, new Vector3(-.9f + k * .55f, .875f, -.42f), Quaternion.identity));
            for (int k = 0; k < 6; k++) Put(items, "liquor_" + r.Next(8), At(t, new Vector3(-1.05f + k * .1f, .58f, -.58f), Quaternion.identity));
        }
        static void ClubBackBar(Transform bb, List<Shelf> shelves, List<(Part p, Matrix4x4 m)> items, System.Random r)
        {
            foreach (var y in new[] { 1.258f, 1.608f, 1.958f, 2.308f })
                shelves.Add(new Shelf { frame = Frame(bb, new Vector3(-1.1f, y, .235f), Vector3.right, Vector3.back, 2.2f), length = 2.2f, depth = .2f, height = .33f, family = "liquor" });
            for (int k = 0; k < 5; k++) Put(items, k % 2 == 0 ? "champagne" : "liquor_" + r.Next(8), At(bb, new Vector3(-1.0f + k * .45f, .93f, .4f), Quaternion.Euler(0, r.Next(360), 0)));
            Put(items, "glass_rack", At(bb, new Vector3(.8f, .93f, .3f), Quaternion.identity));
            Put(items, "ice_bucket", At(bb, new Vector3(.2f, .93f, .32f), Quaternion.identity));
        }

        static (Transform yoke, Transform head, Light light, Renderer beam) MovingHead(Transform fx, Transform root, Vector3 at, Result res)
        {
            // hangs under the truss: base up, yoke pans about the base, the head tilts in the yoke; the beam is the head's +z
            var rig = new GameObject("Moving head").transform; rig.SetParent(fx, false); rig.localPosition = at; rig.localRotation = Quaternion.Euler(180, 0, 0);
            var b = Place(rig, "moving_head_base", Vector3.zero, Vector3.forward, res, false);
            var y = Place(rig, "moving_head_yoke", new Vector3(0, .14f, 0), Vector3.forward, res, false);
            Transform yoke = y ? y.transform : rig, head = null;
            var h = Place(yoke, "moving_head_head", new Vector3(0, .2f, 0), Vector3.forward, res, false); if (h) head = h.transform;
            if (head) Place(head, "moving_head_lens", Vector3.zero, Vector3.forward, res, false);
            Light l = null; Renderer beam = null;
            if (head)
            {
                var lg = new GameObject("beam light"); lg.transform.SetParent(head, false); lg.transform.localPosition = new Vector3(0, 0, .16f);
                l = lg.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 12; l.innerSpotAngle = 4; l.range = 11; l.lightUnit = LightUnit.Lumen; l.intensity = 2500; l.shadows = LightShadows.None;
                var hd = lg.AddComponent<HDAdditionalLightData>(); hd.volumetricDimmer = .5f; hd.affectsVolumetric = true;
                beam = BeamCone(head, res);
            }
            return (yoke, head, l, beam);
        }

        static Material beamMat; static Texture2D beamTex;
        internal static Material BeamMaterial()
        {
            if (beamMat) return beamMat;
            beamTex = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "beam fade" };
            for (int j = 0; j < 64; j++) { float v = j / 63f, a = Mathf.Pow(1 - v, 1.6f) * Mathf.SmoothStep(0, 1, v * 12); for (int i = 0; i < 4; i++) beamTex.SetPixel(i, j, new Color(a, a, a, a)); }
            beamTex.Apply();
            beamMat = new Material(Shader.Find("HDRP/Unlit")) { name = "club beam (additive)" };
            beamMat.SetTexture("_UnlitColorMap", beamTex); beamMat.SetColor("_UnlitColor", Color.white);
            beamMat.SetFloat("_SurfaceType", 1); beamMat.SetFloat("_BlendMode", 1); beamMat.SetFloat("_DoubleSidedEnable", 1); beamMat.SetFloat("_ZWrite", 0);
            beamMat.SetFloat("_TransparentZWrite", 0); beamMat.SetFloat("_CullMode", 0); beamMat.renderQueue = 3000;
            HDMaterial.ValidateMaterial(beamMat);
            return beamMat;
        }
        static Renderer BeamCone(Transform head, Result res)
        {
            const int seg = 16; float len = 6f, r0 = .07f, r1 = .7f;
            var mesh = new Mesh { name = "beam cone" }; var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int k = 0; k <= 1; k++) for (int i = 0; i <= seg; i++) { float a = i * Mathf.PI * 2 / seg, r = k == 0 ? r0 : r1; v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, .16f + k * len)); uv.Add(new Vector2(i / (float)seg, k)); }
            for (int i = 0; i < seg; i++) { int a = i, b = i + 1, c = seg + 1 + i + 1, d = seg + 1 + i; tri.AddRange(new[] { a, c, b, a, d, c }); }
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); res.owned.Add(mesh);
            var go = new GameObject("beam"); go.transform.SetParent(head, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = new Material(BeamMaterial()); mr.shadowCastingMode = ShadowCastingMode.Off;
            return mr;
        }
    }
}

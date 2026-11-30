// The Scallywag Skydeck, rebuilt: a rooftop entertainment complex on the Playground tower (the entertainment tower;
// the Empire tower beside it is the corporate headquarters).
//
// Plan (metres, venue frame: origin at the centre of the tower's original oval deck at deck level, +x east towards
// Biscayne Bay, +z north towards the helipad):
//   · a black-marble deck: the original oval (x -18.9 … 18.9, z -23 … 23) plus a terrace cantilevered 21 m east;
//   · an infinity pool (x 12 … 38, z -14 … 6) spilling into a trough over the east edge, with a sun shelf of in-water
//     loungers along its west side;
//   · the Pavilion on the west: a crescent (centre -30, -4) with a long curved cocktail bar under a deep canopy whose
//     roof is an upper terrace reached by a stair; glass upper floors with gold floor lines; the executive office
//     sits on top; lift lobbies at either end of the bar (the lobby lift, the executive lift, the skybridge arrival);
//   · lounges between the bar and the pool; cabanas, a dance floor and an elevated DJ stage to the north; the
//     helipad beyond; a raised, gated Scallywag VIP terrace with a private bar and cigar lounge on the south-east.
// The old deck surface, furniture, pool, dome and rails of the tower model are clipped away (Clip); the tower shaft,
// the helipad and the skybridge hall stay.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Game;
using V = ScallywagNights.World.VenueKit;
using K = ScallywagNights.World.OfficeKit;

namespace ScallywagNights.World
{
    internal sealed partial class SkydeckVenue : MonoBehaviour
    {
        internal const bool Enabled = true;
        internal static SkydeckVenue Instance { get; private set; }
        internal static readonly Vector2 PavC = new(-30, -4);
        internal const float FacadeR = 22, CanopyR = 31, PavA = 43, CanopyY = 4.4f, TerraceY = 4.9f, PavTop = 12.95f;
        internal const float PoolX0 = 12, PoolX1 = 38, PoolZ0 = -14, PoolZ1 = 6, WaterY = -.03f, PoolFloor = -1.5f, ShelfX = 15.5f, ShelfY = -.32f;
        internal static readonly Vector3 LiftLocal = new(-13.2f, 0, -10), ExecLiftLocal = new(-12.6f, 0, -15), PortalLocal = new(-10f, 0, 15.5f), OfficeLocal = new(-20, 13.5f, -4);
        internal static readonly Vector3 StageLocal = new(26, 0, 18);

        Transform root, statics, moving;
        List<Vector2> outline, poolHole;
        readonly List<Light> stageLights = new(); readonly List<Transform> movers = new();
        Material ledWall, danceFloor;
        HDAdditionalReflectionData probe; float nextProbe;

        internal Vector3 World(Vector3 local) => root.TransformPoint(local);
        internal Vector3 LiftSpot => World(LiftLocal);
        internal Vector3 ArrivalSpot => World(new Vector3(-10.4f, .2f, -10.6f));
        internal Vector3 SpawnSpot => World(new Vector3(-1.0f, .2f, -4.6f));   // between the bar and the lounges, looking over the pool
        internal float SpawnYaw => 82;
        internal Vector3 ExecLiftSpot => World(ExecLiftLocal);
        internal Vector3 PortalSpot => World(PortalLocal);
        internal Vector3 OfficeOrigin => World(OfficeLocal);
        internal Vector3 MusicSpot => World(StageLocal + new Vector3(0, 3, -2));
        internal bool OnDeck(Vector3 p) { var l = root.InverseTransformPoint(p); return l.y > -2.5f && l.y < 8 && V.Inside(outline, new Vector2(l.x, l.z)); }

        // ---------------------------------------------------------------- clipping the old deck
        // Drops every triangle that lies wholly at or above the deck (the old furniture, pool, dome, rails and surface),
        // keeping the helipad. Called on each tower mesh after it is raised, before colliders are made from it.
        internal static void Clip(MeshFilter mf, float deckY)
        {
            if (!Enabled || !mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) return;
            var n = mf.name; if (n == "TW_PAD" || n == "TW_HULL" || n == "TW_YGLASS" || n == "TW_QUAY" || n == "TW_WOOD" || n == "BAY_WATER") return;
            var mesh = mf.sharedMesh; var v = mesh.vertices; var t = mf.transform; bool any = false;
            var keep = new List<int>[mesh.subMeshCount];
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var tri = mesh.GetTriangles(s); keep[s] = new List<int>(tri.Length);
                for (int i = 0; i < tri.Length; i += 3)
                {
                    float y = Mathf.Min(t.TransformPoint(v[tri[i]]).y, Mathf.Min(t.TransformPoint(v[tri[i + 1]]).y, t.TransformPoint(v[tri[i + 2]]).y));
                    if (y >= deckY - .3f) { any = true; continue; }
                    keep[s].Add(tri[i]); keep[s].Add(tri[i + 1]); keep[s].Add(tri[i + 2]);
                }
            }
            if (!any) return;
            for (int s = 0; s < mesh.subMeshCount; s++) mesh.SetTriangles(keep[s], s);
            mesh.RecalculateBounds();
        }

        // ---------------------------------------------------------------- building
        internal static SkydeckVenue Build(Landmarks lm)
        {
            var go = new GameObject("Scallywag Skydeck");
            go.transform.SetParent(lm.transform, true);
            go.transform.SetPositionAndRotation(lm.TowerLocal(157.7f, 110f, 0) + lm.VenueShift, Quaternion.identity);
            var v = go.AddComponent<SkydeckVenue>(); Instance = v; v.root = go.transform;
            v.statics = new GameObject("Architecture").transform; v.statics.SetParent(v.root, false);
            v.moving = new GameObject("Animated").transform; v.moving.SetParent(v.root, false);
            float t0 = Time.realtimeSinceStartup;
            var timing = new System.Text.StringBuilder(); float last = t0;
            void Step(string n, System.Action a) { a(); float now = Time.realtimeSinceStartup; timing.Append($"{n} {now - last:0.00} "); last = now; }
            Step("deck", v.Deck); Step("pavilion", v.Pavilion); Step("pool", v.Pool); Step("bar", v.Bar); Step("stage", v.Stage); Step("lounges", v.Lounges);
            Step("cabanas", v.Cabanas); Step("vip", v.Vip); Step("gardens", v.Gardens); Step("lighting", v.Lighting); Step("atmosphere", v.Atmosphere);
            Debug.Log("[Skydeck] timing " + timing);
            int batches = OfficeKit.Combine(v.statics, tr => tr.GetComponentInParent<VipOffice.Keep>() != null);
            Debug.Log($"[Skydeck] built in {Time.realtimeSinceStartup - t0:0.00}s: {batches} batches, {go.GetComponentsInChildren<Seat>().Length} seats, {go.GetComponentsInChildren<Light>().Length} lights");
            return v;
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        Transform Group(string name, Vector3 local, float yaw = 0, Transform parent = null)
        {
            var g = new GameObject(name).transform; g.SetParent(parent ? parent : statics, false); g.localPosition = local; g.localRotation = Quaternion.Euler(0, yaw, 0); return g;
        }
        static Transform Bx(Transform p, string n, Vector3 at, Vector3 size, Material m, float r = .01f, bool collide = false, Quaternion? rot = null, float puff = 0, bool shadows = true)
            => K.Box(p, n, at, size, m, r, collide, rot, puff, shadows);
        static Transform Sh(Transform p, string n, Mesh mesh, Material m, Vector3 at, Quaternion? rot = null, Vector3? scale = null, bool collide = false, bool shadows = true)
        {
            var t = K.Put(p, n, mesh, m, at, rot, scale, false, shadows);
            if (collide) t.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            return t;
        }
        static Vector3 OnArc(float r, float deg, float y = 0) { float a = deg * Mathf.Deg2Rad; return new Vector3(PavC.x + Mathf.Cos(a) * r, y, PavC.y + Mathf.Sin(a) * r); }
        static Quaternion FacingCentre(Vector3 p) { var d = new Vector3(PavC.x - p.x, 0, PavC.y - p.z); return Quaternion.LookRotation(d); }
        static List<Vector3> Lift(List<Vector2> p, float y) { var r = new List<Vector3>(); foreach (var q in p) r.Add(new Vector3(q.x, y, q.y)); return r; }

        // ---------------------------------------------------------------- the deck
        void Deck()
        {
            outline = new List<Vector2>();
            V.Append(outline, new List<Vector2> { new(40, -16) });
            V.Append(outline, V.Arc(new Vector2(30, 12), 10, 0, 90, 12).GetRange(0, 1));   // (40, 12)
            V.Append(outline, V.Arc(new Vector2(30, 12), 10, 0, 90, 12));
            V.Append(outline, V.Bezier(new Vector2(30, 22), new Vector2(15, 22), new Vector2(5, 22.3f), new Vector2(0, 23), 8));
            V.Append(outline, V.EllipseArc(Vector2.zero, 18.9f, 23, 90, 270, 48));
            V.Append(outline, V.Bezier(new Vector2(0, -23), new Vector2(5, -24.5f), new Vector2(10, -26), new Vector2(18, -26), 8));
            V.Append(outline, V.Arc(new Vector2(30, -16), 10, 270, 360, 12));
            if ((outline[0] - outline[outline.Count - 1]).sqrMagnitude < 1e-4f) outline.RemoveAt(outline.Count - 1);
            poolHole = V.RoundedRect(PoolX0, PoolZ0, 39.5f, PoolZ1, 1.5f, 6, true, false);
            var d = Group("Deck", Vector3.zero);
            Sh(d, "Deck paving", V.Prism("deck", outline, new List<List<Vector2>> { poolHole }, -.6f, 0), V.Paving, Vector3.zero, null, null, true);
            Sh(d, "Deck soffit", V.Prism("deck soffit", outline, null, -.68f, -.6f, false, true, false), K.DarkBronze, Vector3.zero);
            // a gold line traces the slab edge, as on the canopies above
            Sh(d, "Deck edge light", K.Tube("deck edge", Lift(V.Offset(outline, .015f), 0), .022f, 6, true), V.GoldLine, new Vector3(0, -.18f, 0), null, null, false, false);
            // the connection from the skybridge hall onto the deck (the hall's own promenade is not built: TwinTowers)
            Bx(d, "Skybridge landing", new Vector3(-18.6f, -.3f, -12.5f), new Vector3(3.2f, .6f, 6.4f), V.Paving, 0, true);
            // perimeter glass, except across the skybridge landing and the helipad
            var rail = new List<Vector2>(V.Offset(outline, -.12f));
            var runs = new List<List<Vector2>>(); var run = new List<Vector2>();
            foreach (var q in rail)
            {
                bool gap = q.x < -15 && q.y > -16.5f && q.y < -8.5f || Mathf.Abs(q.x + .5f) < 8.5f && q.y > 20.5f || q.x > 7.5f && q.y < -14.5f;   // landing · helipad · VIP (own rail)
                if (gap) { if (run.Count > 1) runs.Add(run); run = new List<Vector2>(); } else run.Add(q);
            }
            if (run.Count > 1) runs.Add(run);
            int k = 0; foreach (var r in runs) V.Balustrade(d, "Perimeter glass " + k++, r, 0, false);
        }

        // ---------------------------------------------------------------- the Pavilion
        void Pavilion()
        {
            var p = Group("Pavilion", Vector3.zero);
            var marble = K.Marble; var soffit = K.Lit("Skydeck champagne soffit", new Color(.5f, .4f, .28f), .32f, 0);
            float barA = 21.3f;   // the bar's back wall spans ±barA; lobbies lie beyond it to ±PavA
            // ground floor: the back-bar wall of dark marble, core walls behind it, slender bronze columns in the lobbies
            Sh(p, "Back bar wall", V.Band("back bar wall", PavC, FacadeR - .35f, FacadeR, -barA, barA, 0, CanopyY), marble, Vector3.zero, null, null, true);
            foreach (float a in new[] { -barA, barA })
                Sh(p, "Core wall", V.Band("core wall " + a, PavC, 11.5f, FacadeR, a - .6f * Mathf.Sign(a), a, 0, CanopyY), marble, Vector3.zero, null, null, true);
            var col = K.Turned("pavilion column", new[] { new Vector2(0, 0), new Vector2(.32f, 0), new Vector2(.32f, .08f), new Vector2(.24f, .14f), new Vector2(.22f, CanopyY - .1f), new Vector2(.3f, CanopyY), new Vector2(0, CanopyY) }, 28);
            foreach (float a in new[] { -40f, -32f, -25f, 25f, 32f, 40f })
            { var at = OnArc(FacadeR, a); Sh(p, "Column", col, K.Bronze, at); K.Collider(p, at + Vector3.up * 2.2f, new Vector3(.6f, 4.4f, .6f)); }
            // lobby walls at the oval's edge (glass), with lift doors set in marble
            LiftPortal(p, "Lobby lift", new Vector3(-16.1f, 0, -10f), 90, "SKYDECK · LOBBY");
            LiftPortal(p, "Executive lift", new Vector3(-15.2f, 0, -15.2f), 70, "EXECUTIVE");
            // the canopy / first floor plate: walkable roof terrace above, warm soffit below, gold lines on its edge
            Sh(p, "Canopy slab", V.Band("canopy slab", PavC, 10, CanopyR, -PavA, PavA, CanopyY, TerraceY, 72, true, false, true, true, true), V.Paving, Vector3.zero, null, null, true);
            Sh(p, "Canopy soffit", V.Band("canopy soffit", PavC, 10, CanopyR - .02f, -PavA + .2f, PavA - .2f, CanopyY - .01f, CanopyY, 72, false, true, false, false, false), soffit, Vector3.zero);
            foreach (float y in new[] { CanopyY + .03f, TerraceY - .03f })
                Sh(p, "Canopy gold line", K.Tube("canopy line " + y, Lift(V.Arc(PavC, CanopyR + .02f, -PavA, PavA, 72), 0), .025f, 6), V.GoldLine, new Vector3(0, y, 0), null, null, false, false);
            var pin = K.Turned("canopy pin", new[] { new Vector2(0, 0), new Vector2(.06f, 0), new Vector2(.06f, .004f), new Vector2(0, .004f) }, 16);
            foreach (float r in new[] { 24.2f, 27.3f, 29.8f })
                for (float a = -PavA + 2; a <= PavA - 2; a += 360f * 2.1f / (2 * Mathf.PI * r)) Sh(p, "Soffit downlight", pin, V.SoftGold, OnArc(r, a, CanopyY - .015f), null, null, false, false);
            // upper floors: floor-to-ceiling glass on the curve, a balcony lip with a gold line, end walls and a roof
            Sh(p, "Upper facade", V.Band("upper facade", PavC, FacadeR - .15f, FacadeR, -PavA, PavA, TerraceY, PavTop), ArchKit.Curtain, Vector3.zero, null, null, true);
            foreach (float a in new[] { -PavA, PavA })
                Sh(p, "Upper end wall", V.Band("upper end " + a, PavC, 9.5f, FacadeR, a - .5f * Mathf.Sign(a), a, TerraceY, PavTop), ArchKit.Curtain, Vector3.zero);
            Sh(p, "Upper west wall", V.Prism("upper west", new List<Vector2> { new(-23.2f, -12.3f), new(-22.6f, -12.3f), new(-22.6f, 4.3f), new(-23.2f, 4.3f) }, null, TerraceY, PavTop), ArchKit.Curtain, Vector3.zero);
            Sh(p, "Balcony lip", V.Band("balcony lip", PavC, FacadeR, FacadeR + 1.6f, -PavA, PavA, 8.8f, 9.0f), V.Paving, Vector3.zero);
            Sh(p, "Balcony gold line", K.Tube("balcony line", Lift(V.Arc(PavC, FacadeR + 1.62f, -PavA, PavA, 64), 0), .022f, 6), V.GoldLine, new Vector3(0, 8.9f, 0), null, null, false, false);
            Sh(p, "Pavilion roof", V.Band("pavilion roof", PavC, 9.5f, FacadeR + .2f, -PavA - .5f, PavA + .5f, PavTop - .25f, PavTop), K.DarkBronze, Vector3.zero);
            Sh(p, "Roof gold line", K.Tube("roof line", Lift(V.Arc(PavC, FacadeR + .22f, -PavA, PavA, 64), 0), .022f, 6), V.GoldLine, new Vector3(0, PavTop - .1f, 0), null, null, false, false);
            // the roof terrace: glass along the edge and the ends, planters with palms, loungers; the stair up from the deck
            V.Balustrade(p, "Terrace glass", Lift2(V.Arc(PavC, CanopyR - .15f, -PavA + .3f, PavA - .3f, 48)), TerraceY, false);
            V.Balustrade(p, "Terrace end glass", new List<Vector2> { Flat(OnArc(FacadeR + .1f, -PavA + .3f)), Flat(OnArc(CanopyR - .15f, -PavA + .3f)) }, TerraceY, false);
            V.Balustrade(p, "Terrace end glass", new List<Vector2> { Flat(OnArc(FacadeR + 3.0f, PavA - .3f)), Flat(OnArc(CanopyR - .15f, PavA - .3f)) }, TerraceY, false);
            for (float a = -36; a <= 36; a += 12) { var at = OnArc(28.6f, a, TerraceY); Planter(p, at, 1.3f, a * 7 + 3, true); }
            for (float a = -30; a <= 30; a += 12) { var at = OnArc(25.2f, a, TerraceY); Lounger(p, "Terrace lounger", at, Yaw(FacingAway(at)), V.Ivory); }
            TerraceStair(p);
        }
        static List<Vector2> Lift2(List<Vector2> p) => p;
        static Vector2 Flat(Vector3 p) => new(p.x, p.z);
        static Quaternion Yaw(float y) => Quaternion.Euler(0, y, 0);
        static float FacingAway(Vector3 p) => Mathf.Atan2(p.x - PavC.x, p.z - PavC.y) * Mathf.Rad2Deg;

        // Straight stair from the deck up to the north end of the canopy terrace, running in towards the pavilion.
        void TerraceStair(Transform p)
        {
            const float a = PavA + 3.2f, w = 2.3f; const int steps = 28; float rise = TerraceY / steps, r0 = CanopyR + 1.6f, r1 = FacadeR + 2.6f, run = (r0 - r1) / steps;
            var s = Group("Terrace stair", Vector3.zero, 0, p);
            var dirOut = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0, Mathf.Sin(a * Mathf.Deg2Rad)); var rot = Quaternion.LookRotation(-dirOut);
            for (int i = 0; i < steps; i++)
            {
                float r = r0 - run * (i + .5f), y = rise * (i + 1);
                var at = new Vector3(PavC.x, 0, PavC.y) + dirOut * r;
                Bx(s, "Step", at + Vector3.up * (y / 2), new Vector3(w, y, run + .01f), V.Paving, .004f, true, rot);
                Bx(s, "Step light", at + Vector3.up * (y + .001f) + dirOut * (run * .45f), new Vector3(w - .1f, .004f, .02f), V.GoldLine, 0, false, rot, 0, false);
            }
            // landing joining the terrace end
            var land = new Vector3(PavC.x, 0, PavC.y) + dirOut * ((r1 + FacadeR) / 2);
            Bx(s, "Landing", land + Vector3.up * (TerraceY - .25f), new Vector3(w + 1.0f, .5f, r1 - FacadeR + .4f), V.Paving, .01f, true, rot);
            var side = Vector3.Cross(Vector3.up, dirOut).normalized;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                var path = new List<Vector2>(); var off = side * sgn * (w / 2 + .03f);
                path.Add(Flat(new Vector3(PavC.x, 0, PavC.y) + dirOut * r0 + off)); path.Add(Flat(new Vector3(PavC.x, 0, PavC.y) + dirOut * r1 + off));
                // a raked glass rail: panels stepped up the flight
                for (int i = 0; i < 7; i++)
                {
                    float f0 = i / 7f, f1 = (i + 1) / 7f; var q0 = Vector2.Lerp(path[0], path[1], f0); var q1 = Vector2.Lerp(path[0], path[1], f1);
                    V.Balustrade(s, "Stair glass", new List<Vector2> { q0, q1 }, TerraceY * f0, false, 1.0f);
                }
            }
        }

        void LiftPortal(Transform p, string name, Vector3 at, float yaw, string label)
        {
            var g = Group(name, at, yaw, p);   // +z faces into the lobby
            Bx(g, "Marble surround", new Vector3(0, 1.75f, -.1f), new Vector3(2.6f, 3.5f, .2f), K.Marble, .01f, true);
            Bx(g, "Portal frame", new Vector3(0, 1.4f, .01f), new Vector3(1.9f, 2.8f, .04f), K.DarkBronze, .01f);
            for (int s = -1; s <= 1; s += 2) Bx(g, "Lift door", new Vector3(s * .44f, 1.32f, .035f), new Vector3(.86f, 2.6f, .025f), K.Bronze, .005f);
            Bx(g, "Indicator", new Vector3(0, 2.86f, .04f), new Vector3(.5f, .045f, .01f), V.SoftGold, 0, false, null, 0, false);
            var sign = Lettering.Build(label, .1f, K.Brass, null); sign.SetParent(g, false); sign.localPosition = new Vector3(0, 3.15f, .02f); sign.gameObject.AddComponent<VipOffice.Keep>();
        }
        // ---------------------------------------------------------------- shared furniture
        // A planter of black stone with a palm (or a clipped shrub), lit from below.
        void Planter(Transform p, Vector3 at, float size, float seed, bool palm)
        {
            var g = Group("Planter", at, seed, p);
            Bx(g, "Planter", new Vector3(0, .35f, 0), new Vector3(size, .7f, size), K.Marble, .03f, true);
            Bx(g, "Soil", new Vector3(0, .69f, 0), new Vector3(size - .12f, .02f, size - .12f), ArchKit.Soil, 0);
            Bx(g, "Planter light", new Vector3(0, .03f, size / 2 + .005f), new Vector3(size - .2f, .02f, .01f), V.SoftGold, 0, false, null, 0, false);
            if (palm) Palm(g, new Vector3(0, .7f, 0), .55f + Mathf.Repeat(seed * .37f, 1) * .2f, seed);
            for (int i = 0; i < 3; i++) Bx(g, "Shrub", new Vector3(Mathf.Cos(i * 2.1f + seed) * size * .25f, .82f, Mathf.Sin(i * 2.1f + seed) * size * .25f), new Vector3(.5f, .35f, .5f), ArchKit.Hedge, .2f, false, null, .06f);
        }
        void Palm(Transform p, Vector3 at, float scale, float seed)
        {
            var art = WorldAssets.Instance; if (!art || !art.palm) return;
            var g = new GameObject("Royal palm"); g.transform.SetParent(p, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, seed * 41, 0); g.transform.localScale = Vector3.one * scale;
            g.AddComponent<MeshFilter>().sharedMesh = art.palm;
            var mats = art.palm.subMeshCount >= 2 ? new[] { art.palmTrunk, Fronds() } : new[] { art.palmTrunk };
            g.AddComponent<MeshRenderer>().sharedMaterials = mats;
            g.AddComponent<VipOffice.Keep>();
        }
        static Material fronds; static Texture2D frondTex;
        static Material Fronds() { if (!fronds) { var art = WorldAssets.Instance; fronds = art.palmFrond ? StreetProps.BuildFrondMaterial(art.palmFrond, out frondTex) : art.palmFrond; } return fronds; }

        // A sun lounger: teak frame, white cushion, a rolled navy towel; usable (lounge pose).
        void Lounger(Transform p, string name, Vector3 at, Quaternion rot, Material cushion, bool inWater = false)
        {
            var g = Group(name, at, 0, p); g.localRotation = rot;   // the sitter faces +z (towards the foot)
            if (!inWater) foreach (int sx in new[] { -1, 1 }) foreach (float z in new[] { -.85f, .8f }) Bx(g, "Leg", new Vector3(sx * .3f, .1f, z), new Vector3(.05f, .2f, .05f), K.Brass, .01f);
            float baseY = inWater ? .3f : .2f;
            if (inWater) Bx(g, "Plinth", new Vector3(0, .15f, 0), new Vector3(.74f, .3f, 1.97f), V.WhiteLeather, .03f);
            Bx(g, "Frame", new Vector3(0, baseY + .06f, 0), new Vector3(.72f, .12f, 1.95f), inWater ? V.WhiteLeather : V.Teak, .03f);
            Bx(g, "Cushion", new Vector3(0, baseY + .17f, .25f), new Vector3(.68f, .1f, 1.35f), cushion, .04f, false, null, .02f);
            var back = Group("Back", new Vector3(0, baseY + .12f, -.55f), 0, g); back.localRotation = Quaternion.Euler(-38, 0, 0);
            Bx(back, "Back cushion", new Vector3(0, .02f, -.32f), new Vector3(.68f, .1f, .7f), cushion, .04f, false, null, .02f);
            Sh(g, "Towel", K.Tube("towel roll", new List<Vector3> { new(-.25f, 0, 0), new(.25f, 0, 0) }, .06f, 12), V.Towel, new Vector3(0, baseY + .31f, -.8f));
            K.Collider(g, new Vector3(0, baseY / 2 + .15f, 0), new Vector3(.74f, baseY + .3f, 2f)); g.GetChild(g.childCount - 1).gameObject.layer = 2;
            var seat = Group("Lounger seat", Vector3.zero, 0, g).gameObject.AddComponent<Seat>(); seat.pose = SeatPose.Lounge; seat.facing = 0;
            seat.positions = new[] { new Vector3(0, baseY + .24f, -.05f) }; seat.entry = seat.exit = new Vector3(.95f, 0, 0);
        }
    }
}

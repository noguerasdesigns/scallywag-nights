// Little Havana, built properly: the district's streamed block walls are replaced by painted-stucco buildings with real
// architectural detail — window openings with trim, sills and glass you can see rooms behind, wrought-iron grilles,
// wooden shutters and doors, storefront bays with awnings, cornices and parapets, Spanish barrel-tile eaves,
// downspouts, wall lamps and window AC units. The stucco shell is built with the cell; the fine detail is built only
// for cells near the camera and dropped again as they fall away, so the whole district costs about what it did.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal static class HavanaArchitecture
    {
        public const int Zone = 5;
        public static bool Enabled = true;
        public static int CellsDetailed => detailed.Count;

        // a layer belongs to Little Havana: walls carry style*16+variant*8+zone, ground floors carry the zone
        // statics outlive a play session in the editor while the materials and lights made in it do not
        public static void Reset() { cells.Clear(); detailed.Clear(); mats = null; pool.Clear(); stores = null; }
        public static bool Owns(int kind, int sub) => Enabled && (kind == 6 && sub % 8 == Zone || kind == 9 && sub == Zone);

        struct Facade
        {
            public Vector3 a;            // bottom of the start edge (world)
            public Vector3 t, n;         // along the wall, outward
            public float length, y0, y1; // bottom and top heights
            public bool ground;          // the street storey (kind 9) or the floors above (kind 6)
            public float along;          // running distance round the building (texture continuity)
            public int building;         // a stable number per building: colour, style
            public float buildingTop;
        }

        class CellFacades { public string key; public Transform root; public List<Facade> list; public Vector3 centre; public GameObject detail; public List<Mesh> meshes = new(); public List<Glow> glows = new(); }
        struct Glow { public Vector3 at, dir; public float lumen, range; public bool spot; }
        static List<Glow> glows;
        static readonly Dictionary<string, CellFacades> cells = new();
        static readonly HashSet<string> detailed = new();

        // ------------------------------------------------------------------ materials
        enum M { Stucco0, Stucco1, Stucco2, Stucco3, Stucco4, Stucco5, Stucco6, Trim, GlassDark, GlassLit, ShopLit, Wood0, Wood1, Wood2, Iron, Awning0, Awning1, Awning2, Awning3, Tile, Concrete, Metal, Lamp, Sign, Count }
        static Material[] mats;
        static readonly Color[] Paint =
        {
            new(0.93f, 0.87f, 0.74f), new(0.90f, 0.62f, 0.52f), new(0.66f, 0.82f, 0.73f), new(0.96f, 0.82f, 0.50f),
            new(0.63f, 0.76f, 0.86f), new(0.92f, 0.71f, 0.73f), new(0.95f, 0.94f, 0.90f),
        };
        static readonly Color[] WoodPaint = { new(0.18f, 0.45f, 0.38f), new(0.20f, 0.36f, 0.58f), new(0.45f, 0.28f, 0.16f) };

        static Texture2D T(string n) => Resources.Load<Texture2D>("Havana/" + n);
        static Material Lit(Color c, string albedo, string normal, float smooth, float metal = 0, string mask = null, float tile = 1, float normalScale = 1)
        {
            var m = new Material(Shader.Find("HDRP/Lit")) { name = "Havana " + albedo };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            var a = albedo != null ? T(albedo) : null; if (a) m.SetTexture("_BaseColorMap", a);
            var nm = normal != null ? T(normal) : null; if (nm) { m.SetTexture("_NormalMap", nm); m.SetFloat("_NormalScale", normalScale); }
            var mk = mask != null ? T(mask) : null; if (mk) { m.SetTexture("_MaskMap", mk); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", smooth * 2); m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1); }
            m.SetTextureScale("_BaseColorMap", Vector2.one / tile);
            return m;
        }
        static void Finish(Material m) { HDMaterial.ValidateMaterial(m); }

        static void MakeMaterials()
        {
            mats = new Material[(int)M.Count];
            var grime = T("grime_detail");
            for (int i = 0; i < 7; i++)
            {
                var m = Lit(Paint[i], "stucco_albedo", "stucco_normal", .22f, 0, "stucco_mask", 3f, .55f);
                m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_DoubleSidedNormalMode", 0); m.SetFloat("_CullMode", 0); m.SetFloat("_CullModeForward", 0); m.EnableKeyword("_DOUBLESIDED_ON");   // walls read solid from either side
                if (grime)
                {   // weathering: rain streaks under the parapet, splash dirt at the foot — mapped over each storey by UV1
                    m.SetTexture("_DetailMap", grime); m.SetFloat("_UVDetail", 1); m.SetFloat("_DetailAlbedoScale", .8f); m.SetFloat("_DetailNormalScale", 0); m.SetFloat("_DetailSmoothnessScale", 1);
                    m.SetTextureScale("_DetailMap", Vector2.one); m.EnableKeyword("_DETAIL_MAP");
                }
                mats[(int)M.Stucco0 + i] = m;
            }
            mats[(int)M.Trim] = Lit(new Color(.96f, .95f, .91f), "stucco_albedo", "stucco_normal", .3f, 0, "stucco_mask", 1.5f, .5f);
            var dark = Lit(new Color(.22f, .23f, .26f), "interior", null, .96f);   // an unlit room: just the glow of the street on the glass and a hint of the room
            dark.SetTexture("_EmissiveColorMap", T("interior")); dark.SetColor("_EmissiveColor", new Color(.45f, .5f, .7f) * .35f); dark.SetFloat("_EmissiveExposureWeight", .4f);
            mats[(int)M.GlassDark] = dark;
            var lit = Lit(new Color(.55f, .5f, .45f), "interior", null, .93f);
            lit.SetTexture("_EmissiveColorMap", T("interior")); lit.SetColor("_EmissiveColor", new Color(1f, .78f, .5f) * 3.5f); lit.SetFloat("_EmissiveExposureWeight", .6f);
            mats[(int)M.GlassLit] = lit;
            var shop = Lit(new Color(.6f, .6f, .58f), "shop_interior", null, .94f);
            shop.SetTexture("_EmissiveColorMap", T("shop_interior")); shop.SetColor("_EmissiveColor", new Color(1f, .9f, .75f) * 4f); shop.SetFloat("_EmissiveExposureWeight", .6f);
            mats[(int)M.ShopLit] = shop;
            for (int i = 0; i < 3; i++) mats[(int)M.Wood0 + i] = Lit(WoodPaint[i], "wood_albedo", "wood_normal", .35f, 0, null, 1);
            var iron = Lit(new Color(.05f, .05f, .055f), "grille", null, .45f, .6f);
            iron.SetFloat("_AlphaCutoffEnable", 1); iron.SetFloat("_AlphaCutoff", .5f); iron.SetFloat("_DoubleSidedEnable", 1); iron.SetFloat("_CullMode", 0); iron.SetFloat("_CullModeForward", 0);
            iron.EnableKeyword("_ALPHATEST_ON"); iron.EnableKeyword("_DOUBLESIDED_ON");
            mats[(int)M.Iron] = iron;
            for (int i = 0; i < 4; i++)
            {
                var aw = Lit(Color.white, $"awning{i}_albedo", "canvas_normal", .12f, 0, null, 1, .6f);
                aw.SetFloat("_DoubleSidedEnable", 1); aw.SetFloat("_CullMode", 0); aw.SetFloat("_CullModeForward", 0); aw.EnableKeyword("_DOUBLESIDED_ON");
                mats[(int)M.Awning0 + i] = aw;
            }
            mats[(int)M.Tile] = Lit(Color.white, "tile_albedo", "tile_normal", .3f, 0, "tile_mask", 1, 1f);
            mats[(int)M.Concrete] = Lit(new Color(.82f, .8f, .76f), "concrete_albedo", "concrete_normal", .2f, 0, null, 2);
            mats[(int)M.Metal] = Lit(new Color(.55f, .56f, .57f), null, null, .5f, .7f);
            var lamp = Lit(new Color(1f, .9f, .7f), null, null, .8f);
            lamp.SetColor("_EmissiveColor", new Color(1f, .8f, .55f) * 25f); lamp.SetFloat("_EmissiveExposureWeight", .7f); mats[(int)M.Lamp] = lamp;
            var sign = Lit(Color.white, "signs", null, .35f);
            sign.SetTexture("_EmissiveColorMap", T("signs")); sign.SetColor("_EmissiveColor", Color.white * .9f); sign.SetFloat("_EmissiveExposureWeight", .5f);
            mats[(int)M.Sign] = sign;
            foreach (var m in mats) Finish(m);
        }

        // ------------------------------------------------------------------ mesh building
        class Builder
        {
            public readonly List<Vector3> v = new(); public readonly List<Vector3> nrm = new(); public readonly List<Vector2> uv = new(), uv1 = new(); public readonly List<int> tri = new();
        }
        static Builder[] B;
        static float uvBase, uvHeight, uvAlong;   // the storey being decorated, for the weathering UVs

        static void Face(M m, Vector3 c, Vector3 N, Vector3 U, float w, float h, Rect? unit = null)
        {
            var b = B[(int)m]; var R = Vector3.Cross(U, -N);
            Vector3 bl = c - R * w * .5f - U * h * .5f, tl = c - R * w * .5f + U * h * .5f, tr = c + R * w * .5f + U * h * .5f, br = c + R * w * .5f - U * h * .5f;
            int s = b.v.Count; b.v.Add(bl); b.v.Add(tl); b.v.Add(tr); b.v.Add(br);
            for (int k = 0; k < 4; k++) b.nrm.Add(N);
            if (unit is Rect r) { b.uv.Add(new Vector2(r.xMin, r.yMin)); b.uv.Add(new Vector2(r.xMin, r.yMax)); b.uv.Add(new Vector2(r.xMax, r.yMax)); b.uv.Add(new Vector2(r.xMax, r.yMin)); }
            else { b.uv.Add(P(bl, R, U)); b.uv.Add(P(tl, R, U)); b.uv.Add(P(tr, R, U)); b.uv.Add(P(br, R, U)); }
            b.uv1.Add(W(bl)); b.uv1.Add(W(tl)); b.uv1.Add(W(tr)); b.uv1.Add(W(br));
            b.tri.Add(s); b.tri.Add(s + 1); b.tri.Add(s + 2); b.tri.Add(s); b.tri.Add(s + 2); b.tri.Add(s + 3);
        }
        static Vector2 P(Vector3 p, Vector3 R, Vector3 U) => new(Vector3.Dot(p, R), Vector3.Dot(p, U));
        static Vector2 W(Vector3 p) => new(uvAlong / 4f, Mathf.Clamp01((p.y - uvBase) / Mathf.Max(.5f, uvHeight)));

        // a quad given by four corners (bl, tl, tr, br as seen from the front)
        static void Quad(M m, Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, bool unitUV = false, float uScale = 1)
        {
            var b = B[(int)m]; var N = Vector3.Cross(tl - bl, br - bl).normalized;
            int s = b.v.Count; b.v.Add(bl); b.v.Add(tl); b.v.Add(tr); b.v.Add(br);
            for (int k = 0; k < 4; k++) b.nrm.Add(N);
            var R = (br - bl).normalized; var U = Vector3.Cross(R, N);
            if (unitUV) { float wl = (br - bl).magnitude * uScale; b.uv.Add(new Vector2(0, 0)); b.uv.Add(new Vector2(0, 1)); b.uv.Add(new Vector2(wl, 1)); b.uv.Add(new Vector2(wl, 0)); }
            else { b.uv.Add(P(bl, R, U)); b.uv.Add(P(tl, R, U)); b.uv.Add(P(tr, R, U)); b.uv.Add(P(br, R, U)); }
            b.uv1.Add(W(bl)); b.uv1.Add(W(tl)); b.uv1.Add(W(tr)); b.uv1.Add(W(br));
            b.tri.Add(s); b.tri.Add(s + 1); b.tri.Add(s + 2); b.tri.Add(s); b.tri.Add(s + 2); b.tri.Add(s + 3);
        }

        // a box in a facade's frame: x along the wall, y up from the storey's foot, z out from the wall face
        static void Box(M m, in Facade f, float x0, float x1, float y0, float y1, float z0, float z1, bool back = false)
        {
            Vector3 c = f.a + f.t * ((x0 + x1) * .5f) + Vector3.up * ((y0 + y1) * .5f) + f.n * ((z0 + z1) * .5f);
            float w = x1 - x0, h = y1 - y0, d = z1 - z0;
            Face(m, c + f.n * d * .5f, f.n, Vector3.up, w, h);
            Face(m, c + Vector3.up * h * .5f, Vector3.up, f.n, w, d);
            Face(m, c - Vector3.up * h * .5f, -Vector3.up, f.n, w, d);
            Face(m, c + f.t * w * .5f, f.t, Vector3.up, d, h);
            Face(m, c - f.t * w * .5f, -f.t, Vector3.up, d, h);
            if (back) Face(m, c - f.n * d * .5f, -f.n, Vector3.up, w, h);
        }
        static Vector3 At(in Facade f, float x, float y, float z) => f.a + f.t * x + Vector3.up * y + f.n * z;

        // ------------------------------------------------------------------ the district's buildings
        static float H(int a, int b) { unchecked { uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffffff) / 16777216f; } }

        // Called by the streamer while it builds a cell: reads the district's wall quads (their renderers are switched
        // off by the streamer; colliders stay) and puts the painted stucco shell in their place.
        public static void Build(string key, List<CityStreamer.Layer> layers, Transform root, List<Mesh> owned)
        {
            if (!Enabled) return;
            ElBosqueExterior.Build(key, root, owned);
            List<Facade> list = null;
            foreach (var l in layers)
            {
                if (l.lines || !Owns(l.kind, l.sub)) continue;
                list ??= new List<Facade>();
                // the source writes every wall face as two triangles: (A bottom, B top, B bottom), (A bottom, A top, B top);
                // faces of one building follow each other and share its uv2. Which side is outside is decided per building
                // by testing just off each wall against the building's own outline (the source winding is not consistent).
                var run = new List<(Vector3 a, Vector3 b, float top, float along, Vector2 u2)>();
                Vector2 runKey = new(float.NaN, 0);
                void Flush()
                {
                    if (run.Count == 0) return;
                    // the source often splits one straight wall into short pieces: join them, so a wall is decorated as one
                    var merged = new List<(Vector3 a, Vector3 b, float top, float along, Vector2 u2)>();
                    foreach (var w in run)
                    {
                        if (merged.Count > 0)
                        {
                            var m = merged[merged.Count - 1];
                            Vector3 d0 = m.b - m.a, d1 = w.b - w.a; d0.y = d1.y = 0;
                            if ((m.b - w.a).sqrMagnitude < .01f && Mathf.Abs(m.top - w.top) < .05f && d0.sqrMagnitude > 1e-4f && d1.sqrMagnitude > 1e-4f && Vector3.Dot(d0.normalized, d1.normalized) > .996f)
                            { merged[merged.Count - 1] = (m.a, w.b, m.top, m.along, m.u2); continue; }
                        }
                        merged.Add(w);
                    }
                    foreach (var w in merged)
                    {
                        var edge = w.b - w.a; edge.y = 0; float len = edge.magnitude; if (len < .25f) continue;
                        var t = edge / len; var n = new Vector3(t.z, 0, -t.x);
                        var mid = (w.a + w.b) * .5f; var probe = mid + n * .15f;
                        if (Inside(run, probe.x, probe.z)) n = -n;
                        var a = w.a;
                        if (Vector3.Dot(Vector3.Cross(Vector3.up, -n), t) < 0) { t = -t; a = new Vector3(w.b.x, w.a.y, w.b.z); }
                        int building = Mathf.RoundToInt(w.u2.x * 1000) * 7919 + Mathf.RoundToInt(w.u2.y * 100) + Mathf.RoundToInt(run[0].a.x * 3) * 31 + Mathf.RoundToInt(run[0].a.z * 3);
                        list.Add(new Facade { a = a, t = t, n = n, length = len, y0 = w.a.y, y1 = w.top, ground = l.kind == 9, along = w.along, building = building, buildingTop = w.a.y + w.u2.y });
                    }
                    run.Clear();
                }
                for (int k = 0; k + 5 < l.i.Length; k += 6)
                {
                    Vector3 p0 = l.p[l.i[k]], p1 = l.p[l.i[k + 1]], p2 = l.p[l.i[k + 2]];
                    if (Mathf.Abs(p0.y - p2.y) > .01f || p1.y <= p0.y + .3f) continue;
                    var u2 = l.uv2[l.i[k]];
                    float along = l.uv[l.i[k]].x;
                    // a new building starts when the uv2 changes or the wall does not continue from the last one
                    if (run.Count > 0 && (u2 != runKey || Closed(run))) Flush();
                    runKey = u2; run.Add((p0, p2, p1.y, along, u2));
                }
                Flush();
            }
            if (list == null || list.Count == 0) return;
            list.RemoveAll(f => ElBosqueExterior.Owns(key, f.a, f.t, f.length));
            if (list.Count == 0) return;
            Dedupe(list);
            list.RemoveAll(InsideStore);   // walk-in shops are built inside the blocks: no stucco walls standing in them
            if (mats == null) MakeMaterials();

            // the stucco shell: each building in one of the district's paints, the street storey and the floors above alike
            B = NewBuilders();
            Vector3 centre = Vector3.zero;
            foreach (var f in list)
            {
                centre += f.a;
                uvBase = f.y0; uvHeight = f.y1 - f.y0; uvAlong = f.along;
                var paint = (M)((int)M.Stucco0 + (int)(H(f.building, 1) * 7));
                Face(paint, f.a + f.t * (f.length * .5f) + Vector3.up * ((f.y1 - f.y0) * .5f), f.n, Vector3.up, f.length, f.y1 - f.y0);
            }
            var shell = Emit("Little Havana stucco", root, owned, true);
            if (shell) shell.isStatic = true;
            cells[key] = new CellFacades { key = key, root = root, list = list, centre = centre / list.Count };
        }

        static bool Closed(List<(Vector3 a, Vector3 b, float top, float along, Vector2 u2)> run) => run.Count > 2 && (run[run.Count - 1].b - run[0].a).sqrMagnitude < .01f;
        static bool Inside(List<(Vector3 a, Vector3 b, float top, float along, Vector2 u2)> run, float x, float z)
        {
            bool c = false;
            foreach (var w in run)
            {
                float xi = w.a.x, zi = w.a.z, xj = w.b.x, zj = w.b.z;
                if ((zi > z) != (zj > z) && x < (xj - xi) * (z - zi) / (zj - zi) + xi) c = !c;
            }
            return c;
        }

        // a viewpoint for checking the work: the n-th street-storey facade (shops first) near a point, seen from the pavement
        public static bool Spot(Vector3 near, int n, bool shops, out Vector3 at, out float yaw)
        {
            var found = new List<(float d, Facade f)>();
            foreach (var c in cells.Values) foreach (var f in c.list)
            {
                if (!f.ground || f.length < 6) continue;
                if (shops != (H(f.building, 2) < .5f && f.length > 4.5f)) continue;
                found.Add(((f.a - near).sqrMagnitude, f));
            }
            found.Sort((x, y) => x.d.CompareTo(y.d));
            at = default; yaw = 0; if (found.Count == 0) return false;
            var g = found[Mathf.Clamp(n, 0, found.Count - 1)].f;
            at = g.a + g.t * (g.length * .5f) + g.n * 9f; at.y = g.y0 + .2f;
            yaw = Quaternion.LookRotation(-g.n).eulerAngles.y; return true;
        }

        static List<(Vector2 o, Vector2 r, Vector2 f, float hw, float d)> stores;
        static bool InsideStore(Facade g)
        {
            if (stores == null)
            {
                stores = new();
                var w = WorldData.Load(); if (w.stores != null) foreach (var d in w.stores)
                {
                    var f = new Vector2(d.inward[0], d.inward[1]).normalized; var r = new Vector2(f.y, -f.x);
                    stores.Add((new Vector2(d.origin[0], d.origin[1]), r, f, d.width / 2, Mathf.Max(6, d.depth)));
                }
            }
            foreach (var t in new[] { .15f, .5f, .85f })
            {
                var p3 = g.a + g.t * (g.length * t); var p = new Vector2(p3.x, p3.z);
                foreach (var st in stores)
                {
                    var q = p - st.o; float x = Vector2.Dot(q, st.r), z = Vector2.Dot(q, st.f);
                    if (Mathf.Abs(x) < st.hw - .05f && z > .05f && z < st.d - .05f) return true;
                }
            }
            return false;
        }

        // the source draws some walls twice (stacked or neighbouring buildings sharing a wall line): keep the longer one
        static void Dedupe(List<Facade> list)
        {
            var drop = new bool[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                if (drop[i]) continue; var f = list[i];
                for (int j = i + 1; j < list.Count; j++)
                {
                    if (drop[j]) continue; var g = list[j];
                    if (g.ground != f.ground || Mathf.Abs(Vector3.Dot(f.t, g.t)) < .99f || Vector3.Dot(f.n, g.n) < .9f) continue;
                    var off = g.a - f.a; off.y = 0;
                    if (Mathf.Abs(Vector3.Dot(off, f.n)) > .35f) continue;
                    float s0 = Vector3.Dot(off, f.t), s1 = s0 + Vector3.Dot(g.t, f.t) * g.length;
                    float lo = Mathf.Max(0, Mathf.Min(s0, s1)), hi = Mathf.Min(f.length, Mathf.Max(s0, s1));
                    if (hi - lo < .4f * Mathf.Min(f.length, g.length)) continue;
                    if (g.length > f.length || (g.length == f.length && g.y1 > f.y1)) { drop[i] = true; break; } else drop[j] = true;
                }
            }
            int w = 0; for (int i = 0; i < list.Count; i++) if (!drop[i]) list[w++] = list[i];
            list.RemoveRange(w, list.Count - w);
        }

        public static void Drop(string key)
        {
            if (!cells.TryGetValue(key, out var c)) return;
            DropDetail(c); cells.Remove(key);
        }

        static void DropDetail(CellFacades c)
        {
            foreach (var m in c.meshes) if (m) Object.Destroy(m);
            c.meshes.Clear(); if (c.detail) Object.Destroy(c.detail); c.detail = null; detailed.Remove(c.key);
        }

        static Builder[] NewBuilders() { var b = new Builder[(int)M.Count]; for (int i = 0; i < b.Length; i++) b[i] = new Builder(); return b; }

        static GameObject Emit(string name, Transform parent, List<Mesh> owned, bool shadows)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            for (int i = 0; i < B.Length; i++)
            {
                var b = B[i]; if (b.tri.Count == 0) continue;
                var mesh = new Mesh { name = name + " " + (M)i, indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(b.v); mesh.SetNormals(b.nrm); mesh.SetUVs(0, b.uv); mesh.SetUVs(1, b.uv1); mesh.SetTriangles(b.tri, 0);
                mesh.RecalculateTangents(); mesh.RecalculateBounds(); owned.Add(mesh);
                var part = new GameObject(((M)i).ToString()); part.transform.SetParent(go.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = part.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[i];
                bool small = i == (int)M.Sign || i == (int)M.Iron || i == (int)M.Lamp || i == (int)M.GlassDark || i == (int)M.GlassLit || i == (int)M.ShopLit || i == (int)M.Metal;
                mr.shadowCastingMode = shadows && !small ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            B = null; return go;
        }

        // ------------------------------------------------------------------ detail near the camera
        public static void Tick(Vector3 eye, float near = 430, float far = 560)
        {
            if (!Enabled || cells.Count == 0) return;
            CellFacades build = null; float best = float.MaxValue;
            foreach (var c in cells.Values)
            {
                if (!c.root) continue;
                var d = c.centre - eye; d.y = 0; float dist = d.magnitude;
                if (c.detail && dist > far) DropDetail(c);
                else if (!c.detail && dist < near && dist < best) { best = dist; build = c; }
            }
            if (build != null) Detail(build);   // one cell per frame
            if (Time.time >= nextLights) { nextLights = Time.time + .35f; PlaceLights(eye); }
        }

        // a small pool of real lights follows the camera: the nearest shop awnings and porch lamps actually light the street
        const int Pool = 20;
        static readonly List<Light> pool = new();
        static float nextLights;
        static readonly List<(float d, Glow g)> near = new();
        static void PlaceLights(Vector3 eye)
        {
            if (pool.Count == 0 || !pool[0])
            {
                pool.Clear(); var holder = new GameObject("Little Havana lights");
                for (int i = 0; i < Pool; i++)
                {
                    var go = new GameObject("lamp " + i); go.transform.SetParent(holder.transform, false);
                    var l = go.AddComponent<Light>(); l.shadows = LightShadows.None; l.lightUnit = LightUnit.Lumen; l.useColorTemperature = true; l.colorTemperature = 2900;
                    go.AddComponent<HDAdditionalLightData>(); l.enabled = false; pool.Add(l);
                }
            }
            near.Clear();
            foreach (var c in cells.Values) if (c.detail) foreach (var g in c.glows) { float d = (g.at - eye).sqrMagnitude; if (d < 90 * 90) near.Add((d, g)); }
            near.Sort((a, b) => a.d.CompareTo(b.d));
            for (int i = 0; i < pool.Count; i++)
            {
                var l = pool[i];
                if (i >= near.Count) { l.enabled = false; continue; }
                var g = near[i].g;
                l.type = g.spot ? LightType.Spot : LightType.Point; l.range = g.range; l.intensity = g.lumen;
                if (g.spot) { l.spotAngle = 130; l.innerSpotAngle = 70; l.transform.rotation = Quaternion.LookRotation(g.dir); }
                l.transform.position = g.at; l.enabled = true;
            }
        }

        static void Detail(CellFacades c)
        {
            B = NewBuilders(); c.glows.Clear(); glows = c.glows;
            foreach (var f in c.list)
            {
                uvBase = f.y0; uvHeight = f.y1 - f.y0; uvAlong = f.along;
                if (f.ground) Street(f); else Upper(f);
            }
            c.detail = Emit("Little Havana detail", c.root, c.meshes, true);
            detailed.Add(c.key);
        }

        // the street storey: shopfront bays with awnings on commercial blocks, otherwise windows with grilles and a door
        static void Street(in Facade f)
        {
            float L = f.length, h = f.y1 - f.y0;
            Box(M.Concrete, f, -.02f, L + .02f, 0, .42f, 0, .045f);                     // plinth
            if (L < 1.6f) return;
            bool shop = H(f.building, 2) < .5f && L > 4.5f;
            if (shop)
            {
                int bays = Mathf.Max(1, Mathf.RoundToInt(L / 3.1f)); float bw = L / bays;
                var canvas = (M)((int)M.Awning0 + (int)(H(f.building, 3) * 4));
                float glassTop = Mathf.Min(3.05f, h - .9f), awn = glassTop + .25f;
                int doorBay = (int)(H(f.building, 4) * bays);
                for (int b = 0; b <= bays; b++) Box(M.Trim, f, b * bw - .22f, b * bw + .22f, 0, h - .05f, 0, .11f);   // pilasters
                for (int b = 0; b < bays; b++)
                {
                    float x0 = b * bw + .22f, x1 = (b + 1) * bw - .22f; if (x1 - x0 < .8f) continue;
                    bool isDoor = b == doorBay;
                    float sill = isDoor ? .02f : .5f;
                    if (!isDoor) Box(M.Wood0 + (int)(H(f.building, 5) * 3), f, x0, x1, .42f, sill, 0, .05f);   // bulkhead
                    // aluminium storefront frame and mullions
                    Box(M.Metal, f, x0, x1, glassTop - .05f, glassTop + .03f, 0, .06f);
                    Box(M.Metal, f, x0, x0 + .06f, sill, glassTop, 0, .06f); Box(M.Metal, f, x1 - .06f, x1, sill, glassTop, 0, .06f);
                    if (!isDoor) Box(M.Metal, f, x0, x1, sill - .04f, sill + .03f, 0, .07f);
                    else { float m = (x0 + x1) * .5f; Box(M.Metal, f, m - .03f, m + .03f, sill, glassTop, 0, .05f); Box(M.Metal, f, m - .25f, m - .2f, 1f, 1.6f, .05f, .08f); Box(M.Concrete, f, x0 - .1f, x1 + .1f, -.02f, .1f, 0, .45f); }
                    var gm = H(f.building * 31 + b, 6) < .8f ? M.ShopLit : M.GlassDark;
                    float gw = x1 - x0, gh = glassTop - sill;
                    Face(gm, At(f, (x0 + x1) * .5f, (sill + glassTop) * .5f, .015f), f.n, Vector3.up, gw, gh, gm == M.ShopLit ? Room(f.building * 7 + b, gw, gh) : Atlas(f.building * 7 + b, gw, gh));
                    // transom
                    Face(M.GlassDark, At(f, (x0 + x1) * .5f, (glassTop + awn) * .5f + .02f, .015f), f.n, Vector3.up, gw, awn - glassTop - .04f, Atlas(f.building + b + 3, gw, .3f));
                    // canvas awning, sloping out over the pavement, with a scalloped-looking valance
                    float drop = .75f, reach = 1.35f;
                    Vector3 bl = At(f, x0 - .05f, awn + .3f, 0), br = At(f, x1 + .05f, awn + .3f, 0), fl = At(f, x0 - .05f, awn + .3f - drop, reach), fr = At(f, x1 + .05f, awn + .3f - drop, reach);
                    Quad(canvas, fl, bl, br, fr, true, .35f);
                    Quad(canvas, fl, fl + Vector3.down * .28f, fr + Vector3.down * .28f, fr, true, .35f);   // valance (two-sided material)
                    Box(M.Metal, f, x0 - .05f, x0, awn + .3f - drop - .02f, awn + .3f - drop + .02f, reach - .02f, reach + .01f);
                }
                Box(M.Wood0 + (int)(H(f.building, 7) * 3), f, .3f, L - .3f, h - .85f, h - .25f, .05f, .1f);   // sign board above the awnings
                {   // the shop's painted name on the board
                    int k = (int)(H(f.building, 16) * 16); float sw = Mathf.Min(L - .8f, 2.6f), sx = L * .5f;
                    Face(M.Sign, At(f, sx, h - .55f, .102f), f.n, Vector3.up, sw, .56f, new Rect((k % 2) * .5f, 1f - (k / 2 + 1) / 8f, .5f, 1f / 8f));
                }
                Box(M.Trim, f, -.05f, L + .05f, h - .22f, h, 0, .14f);                                        // storey band
                for (int b = 0; b < bays; b++) Box(M.Lamp, f, (b + .5f) * bw - .12f, (b + .5f) * bw + .12f, h - .24f, h - .2f, .14f, .3f);
                for (int b = 0; b < bays; b++) glows.Add(new Glow { at = At(f, (b + .5f) * bw, Mathf.Min(3.05f, h - .9f) + .35f, .7f), dir = (Vector3.down * 2f + f.n).normalized, lumen = 320, range = 9, spot = true });
                return;
            }
            // a house front: windows with trim, sills, iron grilles and sometimes shutters; a panelled door on the longer side
            bool door = L > 3.4f && H(f.building, 8) < .55f;
            float doorX = door ? L * (.3f + H(f.building, 9) * .4f) : -10;
            if (door)
            {
                float dw = 1.0f, dh = Mathf.Min(2.35f, h - .6f);
                Box(M.Trim, f, doorX - dw * .5f - .14f, doorX - dw * .5f, 0, dh, 0, .09f); Box(M.Trim, f, doorX + dw * .5f, doorX + dw * .5f + .14f, 0, dh, 0, .09f);   // door casing
                Box(M.Trim, f, doorX - dw * .5f - .2f, doorX + dw * .5f + .2f, dh, dh + .18f, 0, .12f);
                Box(M.Wood0 + (int)(H(f.building, 10) * 3), f, doorX - dw * .5f, doorX + dw * .5f, .12f, dh, .01f, .05f);
                Box(M.Wood0 + (int)(H(f.building, 10) * 3), f, doorX - dw * .5f + .12f, doorX + dw * .5f - .12f, dh * .55f, dh - .15f, .05f, .075f);   // raised panel
                Box(M.Metal, f, doorX + dw * .5f - .16f, doorX + dw * .5f - .1f, 1f, 1.1f, .05f, .11f);       // handle
                Box(M.Concrete, f, doorX - dw * .5f - .25f, doorX + dw * .5f + .25f, -.02f, .14f, 0, .55f);    // step
                Box(M.Lamp, f, doorX + dw * .5f + .32f, doorX + dw * .5f + .48f, dh - .1f, dh + .15f, .06f, .2f);   // porch lamp
                glows.Add(new Glow { at = At(f, doorX + dw * .5f + .4f, dh - .15f, 1.1f), lumen = 22, range = 6 });
                Box(M.Iron, f, doorX + dw * .5f + .3f, doorX + dw * .5f + .5f, dh + .15f, dh + .2f, 0, .22f);
            }
            float ww = 1.1f, wh = Mathf.Min(1.5f, h - 1.6f), sillY = 1f;
            int count = Mathf.Max(1, Mathf.FloorToInt((L - .6f) / 2.6f));
            float step = L / count;
            bool shutters = H(f.building, 11) < .45f;
            for (int i = 0; i < count; i++)
            {
                float x = (i + .5f) * step; if (door && Mathf.Abs(x - doorX) < 1.5f) continue;
                if (x - ww * .5f < .35f || x + ww * .5f > L - .35f || wh < .6f) continue;
                Window(f, x, sillY, ww, wh, true, shutters, H(f.building * 13 + i, 12) < .35f);
            }
            Box(M.Trim, f, -.05f, L + .05f, h - .2f, h, 0, .1f);   // storey band
            if (L > 6f && H(f.building, (int)(f.along * 10)) < .25f) Downspout(f, .12f, 0, h);
        }

        static void Window(in Facade f, float x, float sill, float w, float h, bool grille, bool shutters, bool lit)
        {
            float x0 = x - w * .5f, x1 = x + w * .5f, top = sill + h;
            Box(M.Trim, f, x0 - .11f, x0, sill, top, 0, .1f); Box(M.Trim, f, x1, x1 + .11f, sill, top, 0, .1f);   // jambs
            Box(M.Trim, f, x0 - .15f, x1 + .15f, top, top + .16f, 0, .12f);                                       // head
            Box(M.Trim, f, x0 - .2f, x1 + .2f, sill - .07f, sill, 0, .17f);                                       // sill
            Box(M.Trim, f, x0 - .06f, x1 + .06f, sill - .16f, sill - .07f, 0, .06f);
            // sash: frame and a centre bar, glass set back behind it
            Box(M.Trim, f, x0, x1, top - .05f, top, 0, .05f); Box(M.Trim, f, x0, x1, sill, sill + .05f, 0, .05f);
            Box(M.Trim, f, x - .025f, x + .025f, sill, top, 0, .045f); Box(M.Trim, f, x0, x1, sill + h * .55f - .02f, sill + h * .55f + .02f, 0, .045f);
            Face(lit ? M.GlassLit : M.GlassDark, At(f, x, sill + h * .5f, .012f), f.n, Vector3.up, w, h, Atlas((int)(x * 13) + f.building, w, h));
            if (grille) Face(M.Iron, At(f, x, sill + h * .5f, .16f), f.n, Vector3.up, w + .12f, h + .08f, new Rect(0, 0, 1, 1));
            if (shutters)
            {
                var wood = M.Wood0 + (int)(H(f.building, 14) * 3);
                Box(wood, f, x0 - .15f - w * .5f, x0 - .15f, sill - .02f, top + .02f, .02f, .06f);
                Box(wood, f, x1 + .15f, x1 + .15f + w * .5f, sill - .02f, top + .02f, .02f, .06f);
            }
        }

        static Rect Room(int seed, float w, float h)
        {   // a whole shop room from the interior atlas, cropped to the pane's shape around its centre
            int k = (int)(H(seed, 17) * 4); float u = (k % 2) * .5f, v = (k / 2) * .5f;
            float aspect = w / Mathf.Max(h, .1f), cw = .5f, ch = .5f;
            if (aspect > 1) ch = .5f / aspect; else cw = .5f * aspect;
            return new Rect(u + (.5f - cw) * .5f, v + (.5f - ch) * .5f, cw, ch);
        }

        static Rect Atlas(int seed, float w, float h)
        {   // one of the four rooms in the interior atlas; wide panes take a wider slice so nothing stretches
            int k = (int)(H(seed, 15) * 4); float u = (k % 2) * .5f, v = (k / 2) * .5f;
            float sw = Mathf.Clamp(w / Mathf.Max(h, .1f), .4f, 1f) * .5f;
            return new Rect(u + (.5f - sw) * .5f, v, sw, .5f);
        }

        static void Downspout(in Facade f, float x, float y0, float y1)
        {
            Box(M.Metal, f, x - .045f, x + .045f, y0 + .05f, y1 - .1f, .04f, .13f);
            Box(M.Metal, f, x - .06f, x + .06f, y1 - .25f, y1 - .1f, .02f, .16f);
            Box(M.Metal, f, x - .045f, x + .045f, y0, y0 + .08f, .04f, .4f);   // shoe
        }

        // the floors above: windows per storey, then a cornice and parapet; some roofs get a Spanish tile eave
        static void Upper(in Facade f)
        {
            float L = f.length, h = f.y1 - f.y0;
            bool tileEave = H(f.building, 20) < .4f;
            int floors = Mathf.FloorToInt((h - .7f) / 3.05f);
            for (int s = 0; s < floors && L >= 1.8f; s++)
            {
                float sill = s * 3.05f + .9f, wh = 1.45f, ww = 1.0f;
                int count = Mathf.Max(1, Mathf.FloorToInt((L - .5f) / 2.5f)); float step = L / count;
                bool shutters = H(f.building, 21 + s) < .4f;
                for (int i = 0; i < count; i++)
                {
                    float x = (i + .5f) * step; if (x - ww * .5f < .3f || x + ww * .5f > L - .3f) continue;
                    Window(f, x, sill, ww, wh, false, shutters, H(f.building * 17 + i, 30 + s) < .38f);
                    if (H(f.building * 19 + i, 40 + s) < .14f) Box(M.Metal, f, x - .33f, x + .33f, sill - .55f, sill - .1f, .1f, .6f);   // window AC unit
                    if (s > 0 && H(f.building * 23 + i, 50 + s) < .2f)
                    {   // a little iron balcony
                        Box(M.Concrete, f, x - .85f, x + .85f, sill - .25f, sill - .1f, 0, .75f);
                        Face(M.Iron, At(f, x, sill + .35f, .75f), f.n, Vector3.up, 1.7f, .9f, new Rect(0, 0, 1, .6f));
                        Face(M.Iron, At(f, x - .85f, sill + .35f, .375f), -f.t, Vector3.up, .75f, .9f, new Rect(0, 0, .4f, .6f));
                        Face(M.Iron, At(f, x + .85f, sill + .35f, .375f), f.t, Vector3.up, .75f, .9f, new Rect(0, 0, .4f, .6f));
                    }
                }
                if (s > 0) Box(M.Trim, f, -.03f, L + .03f, s * 3.05f - .12f, s * 3.05f, 0, .07f);   // floor line
            }
            // cornice: a stepped moulding and a coping over the parapet
            Box(M.Trim, f, -.12f, L + .12f, h - .55f, h - .4f, 0, .1f);
            Box(M.Trim, f, -.18f, L + .18f, h - .4f, h - .3f, 0, .17f);
            Box(M.Trim, f, -.25f, L + .25f, h - .14f, h + .04f, -.05f, .24f);
            if (tileEave && h < 4.5f && L > 1.2f)
            {   // barrel-tile roof edge: tiles sloping out from the parapet face, a fascia under them
                float yA = h - .62f, yB = h - .98f, reach = .62f;
                Vector3 bl = At(f, -.3f, yA + .02f, .2f), br = At(f, L + .3f, yA + .02f, .2f), fl = At(f, -.3f, yB, reach), fr = At(f, L + .3f, yB, reach);
                Quad(M.Tile, fl, bl, br, fr, true);
                Quad(M.Tile, fl + Vector3.down * .07f, fl, fr, fr + Vector3.down * .07f, true);
                Quad(M.Trim, fr + Vector3.down * .07f, At(f, L + .3f, yA - .1f, .05f), At(f, -.3f, yA - .1f, .05f), fl + Vector3.down * .07f);   // soffit, facing down
                for (float x = .4f; x < L - .2f; x += .9f) Box(M.Wood2, f, x - .05f, x + .05f, yB - .2f, yB - .02f, 0, reach - .08f);   // rafter tails
            }
            if (L > 6f && h > 1.5f && H(f.building, (int)(f.along * 10) + 1) < .25f) Downspout(f, L - .12f, 0, h - .3f);
        }
    }

    // keeps the near cells detailed; lives on the streamer
    internal sealed class HavanaDetail : MonoBehaviour
    {
        void Update()
        {
            var cam = Camera.main; if (!cam) return;
            HavanaArchitecture.Tick(cam.transform.position);
        }
    }
}

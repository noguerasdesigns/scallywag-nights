// The Scallywag Twin Towers exterior (reconstruction stage 1, after Reference/Scallywag_Towers_Master_Reference.png):
// two identical 50-floor towers with rounded corners, 27 x 27 m, wrapping the floor plates of ScallywagEstate.Floors/
// Tower2 (Tower 1 centred on podium (5, 0), Tower 2 52.5 m east), roof at 439.8 m (floor 50 + one 9 m storey; the user: no height limit on the towers).
// Reflective black glass on a mullion and spandrel grid with warm-lit windows, black marble base and parapet,
// continuous gold light lines from base to roof, the illuminated S logo with tower name signage near the top,
// a stepped crown and antenna on Tower 1, and the Skydeck on Tower 2's roof (Landmarks lowers the deck to the roof).
// Replaces the HQ shaft, its crown, the 300 m sky-arrivals deck, the old skybridges and the circular Playground body.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using K = ScallywagNights.World.ArchKit;
using O = ScallywagNights.World.OfficeKit;

namespace ScallywagNights.World
{
    public sealed partial class ScallywagEstate
    {
        internal const float TowerHalf = 30f, TowerR = 7f;   // 60 x 60 m (the user chose ~60 m for the reference's stocky proportions)
        internal static float RoofY => FloorY(50) + FloorH;            // 439.8 m
        internal static readonly Vector3 T1Centre = new Vector3(5, 0, 0), T2Centre = new Vector3(5 + Tower2DX, 0, 0);
        internal static Vector3 T2World => Origin + T2Centre;
        internal static bool NewTowers = true;

        void BuildTowers()
        {
            if (!NewTowers) return;
            // the old architecture goes
            foreach (var n in new[] { "Scallywag Industries Headquarters", "Crown", "Sky arrivals · 300 m" }) { var t = outside.Find(n); if (t) t.gameObject.SetActive(false); }
            shaftOpened = true;   // the HQ curtain wall is gone with its group: the new shell carries the walls
            foreach (var r in outside.GetComponentsInChildren<Renderer>(true)) if (r.name == "Elevator glazing" || r.name == "Shaft ring") r.gameObject.SetActive(false);
            if (TwinTowers.Instance) TwinTowers.Instance.gameObject.SetActive(false);
            HidePlaygroundBody();
            Tower(1, T1Centre, ROOF); Tower(2, T2Centre, 0);
        }

        // The circular Playground tower body (the raised GLB) is replaced by Tower 2; the quay, the yacht and the helipad stay.
        static void HidePlaygroundBody()
        {
            var tower = Landmarks.Instance ? Landmarks.Instance.Tower : null; if (!tower) return;
            var keep = new HashSet<string> { "TW_HULL", "TW_YGLASS", "NEON_ff3355", "TW_QUAY", "TW_WOOD", "BAY_WATER", "TW_PAD" };
            foreach (var mf in tower.GetComponentsInChildren<MeshFilter>(true))
            {
                if (keep.Contains(mf.name)) continue;
                if (mf.TryGetComponent<Renderer>(out var r)) r.enabled = false;   // TryGetComponent: GetComponent's editor placeholder is not null to `is`
                if (mf.TryGetComponent<Collider>(out var c)) c.enabled = false;
            }
        }

        // ---------------------------------------------------------------- meshes
        // A rounded rectangle (half extents hx, hz, corner radius r) as a perimeter: positions, outward normals, distance along.
        static List<(Vector2 p, Vector2 n, float s)> Perimeter(float hx, float hz, float r, int seg = 8)
        {
            var pts = new List<(Vector2, Vector2, float)>(); float s = 0; Vector2 last = default; bool first = true;
            var corners = new[] { new Vector2(hx - r, -(hz - r)), new Vector2(hx - r, hz - r), new Vector2(-(hx - r), hz - r), new Vector2(-(hx - r), -(hz - r)) };
            for (int c = 0; c < 4; c++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = (-90 + c * 90 + i * 90f / seg) * Mathf.Deg2Rad; var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var p = corners[c] + n * r;
                    if (!first) s += Vector2.Distance(last, p); first = false; last = p; pts.Add((p, n, s));
                }
            s += Vector2.Distance(last, pts[0].Item1); pts.Add((pts[0].Item1, pts[0].Item2, s));
            return pts;
        }
        static readonly Dictionary<string, Mesh> towerMeshes = new();
        // An outward-facing wall round the perimeter from y0 to y1 (UVs in metres: along, up).
        internal static Mesh RoundedTube(float hx, float hz, float r, float y0, float y1)
        {
            string key = $"tube {hx} {hz} {r} {y0} {y1}"; if (towerMeshes.TryGetValue(key, out var m) && m) return m;
            var per = Perimeter(hx, hz, r); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < per.Count; i++)
            {
                var (p, nn, s) = per[i];
                v.Add(new Vector3(p.x, y0, p.y)); v.Add(new Vector3(p.x, y1, p.y));
                n.Add(new Vector3(nn.x, 0, nn.y)); n.Add(new Vector3(nn.x, 0, nn.y));
                uv.Add(new Vector2(s, y0)); uv.Add(new Vector2(s, y1));
            }
            for (int i = 0; i + 1 < per.Count; i++) { int a = i * 2, b = a + 2; t.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b }); }
            m = new Mesh { name = key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds();
            return towerMeshes[key] = m;
        }
        // A closed rounded slab (top, bottom and edge) from y0 to y1.
        internal static Mesh RoundedSlab(float hx, float hz, float r, float y0, float y1)
        {
            string key = $"slab {hx} {hz} {r} {y0} {y1}"; if (towerMeshes.TryGetValue(key, out var m) && m) return m;
            var per = Perimeter(hx, hz, r); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            // edge
            for (int i = 0; i < per.Count; i++) { var (p, nn, s) = per[i]; v.Add(new Vector3(p.x, y0, p.y)); v.Add(new Vector3(p.x, y1, p.y)); n.Add(new Vector3(nn.x, 0, nn.y)); n.Add(new Vector3(nn.x, 0, nn.y)); uv.Add(new Vector2(s, y0)); uv.Add(new Vector2(s, y1)); }
            for (int i = 0; i + 1 < per.Count; i++) { int a = i * 2, b = a + 2; t.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b }); }
            // top and bottom fans
            foreach (var (y, up) in new[] { (y1, true), (y0, false) })
            {
                int c = v.Count; v.Add(new Vector3(0, y, 0)); n.Add(up ? Vector3.up : Vector3.down); uv.Add(Vector2.zero);
                for (int i = 0; i < per.Count; i++) { var p = per[i].p; v.Add(new Vector3(p.x, y, p.y)); n.Add(up ? Vector3.up : Vector3.down); uv.Add(p); }
                for (int i = 0; i + 1 < per.Count; i++) { if (up) t.AddRange(new[] { c, c + 2 + i, c + 1 + i }); else t.AddRange(new[] { c, c + 1 + i, c + 2 + i }); }
            }
            m = new Mesh { name = key }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds();
            return towerMeshes[key] = m;
        }

        // ---------------------------------------------------------------- the facade
        static Material facade;
        // Black reflective glass in 1.5 m bays, a dark titanium spandrel at each 4.5 m floor line, warm-lit rooms behind.
        internal static Material Facade
        {
            get
            {
                if (facade) return facade;
                const int W = 512, H = 1024; const int bays = 6, floors = 2;   // the tile covers 9 m x 18 m: two 9 m storeys
                var baseT = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "tower facade", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
                var emis = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "tower facade lights", wrapMode = TextureWrapMode.Repeat };
                var mask = new Texture2D(W, H, TextureFormat.RGBA32, true, true) { name = "tower facade mask", wrapMode = TextureWrapMode.Repeat };
                var pb = new Color[W * H]; var pe = new Color[W * H]; var pm = new Color[W * H];
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float u = x / (float)W * bays, v = y / (float)H * floors; int bx = (int)u, fy = (int)v; float fu = u - bx, fv = v - fy;
                        bool mullion = fu < .035f || fu > .965f, spandrel = fv < .09f, line = fv > .085f && fv < .095f, transom = fv > .54f && fv < .56f;
                        Color b; Color e = Color.black; float smooth = .95f, metal = .6f;
                        if (spandrel) { b = new Color(.035f, .035f, .04f); smooth = .7f; metal = .9f; }
                        else if (mullion || transom) { b = new Color(.05f, .045f, .04f); smooth = .6f; metal = 1; }
                        else
                        {
                            b = new Color(.012f, .014f, .018f);
                            float h = Hash(bx * 13 + 7, fy * 31 + 3);
                            if (h < .45f)
                            {   // a lit room: warm, brighter towards the ceiling, a little variation per window
                                float k = Mathf.Lerp(.55f, 1f, Hash(bx + 99, fy + 7)) * Mathf.Lerp(.5f, 1f, Mathf.InverseLerp(.09f, 1f, fv));
                                e = Color.Lerp(new Color(1f, .7f, .38f), new Color(1f, .85f, .6f), Hash(bx * 3, fy * 5)) * k;
                                if (h < .08f) e = new Color(.6f, .75f, 1f) * .5f * k;   // the odd cool screen
                            }
                            else e = new Color(.012f, .009f, .006f);
                        }
                        if (line) { b = new Color(.55f, .4f, .2f); e = new Color(1f, .75f, .4f) * .6f; }   // the gold floor line
                        pb[y * W + x] = b; pe[y * W + x] = e; pm[y * W + x] = new Color(metal, 1, 0, smooth);
                    }
                baseT.SetPixels(pb); baseT.Apply(true); emis.SetPixels(pe); emis.Apply(true); mask.SetPixels(pm); mask.Apply(true);
                facade = O.Lit("Tower facade", Color.white, 1, 1, baseT, new Vector2(9, 18), mask);
                facade.SetTexture("_EmissiveColorMap", emis); facade.SetTextureScale("_EmissiveColorMap", new Vector2(1 / 9f, 1 / 18f));
                HDMaterial.SetUseEmissiveIntensity(facade, true); HDMaterial.SetEmissiveColor(facade, Color.white); HDMaterial.SetEmissiveIntensity(facade, FacadeNits, UnityEditor_Nits());
                facade.EnableKeyword("_EMISSIVE_COLOR_MAP");
                try { HDMaterial.ValidateMaterial(facade); } catch { }
                return facade;
            }
        }
        internal static float FacadeNits = 1.1f;
        static EmissiveIntensityUnit UnityEditor_Nits() => EmissiveIntensityUnit.Nits;
        internal static void SetFacadeNits(float nits) { FacadeNits = nits; if (facade) HDMaterial.SetEmissiveIntensity(facade, nits, EmissiveIntensityUnit.Nits); }

        // ---------------------------------------------------------------- one tower
        void Tower(int n, Vector3 c, float y0)
        {
            var g = new GameObject($"Scallywag Tower {n}").transform; g.SetParent(outside, false); g.localPosition = c;
            float hx = TowerHalf, r = TowerR, top = RoofY;
            var gold = K.Glow("tower gold line", new Color(1f, .74f, .38f) * 4f);
            // the curtain wall (seen from outside only: the floors inside look out through it)
            K.Shape(g, "Curtain wall", RoundedTube(hx, hx, r, y0, top), Vector3.zero, Facade);
            foreach (var (cc, s) in new[] { (new Vector3(-hx, 0, 0), new Vector3(.4f, 1, hx * 2)), (new Vector3(hx, 0, 0), new Vector3(.4f, 1, hx * 2)), (new Vector3(0, 0, -hx), new Vector3(hx * 2, 1, .4f)), (new Vector3(0, 0, hx), new Vector3(hx * 2, 1, .4f)) })
            { var w = new GameObject("Wall collider"); w.transform.SetParent(g, false); w.transform.localPosition = cc + Vector3.up * (y0 + top) / 2; w.AddComponent<BoxCollider>().size = new Vector3(s.x, top - y0, s.z); }
            // the base: a black marble plinth (Tower 2 stands on the street; Tower 1 rises from the podium roof)
            float baseH = n == 2 ? 6.5f : 1.2f;
            if (n == 1) K.Shape(g, "Soffit", RoundedSlab(hx, hx, r, y0 - .6f, y0), Vector3.zero, K.BlackStone);   // where the tower overhangs the podium
            K.Shape(g, "Marble base", RoundedTube(hx + .25f, hx + .25f, r + .25f, y0, y0 + baseH), Vector3.zero, K.BlackStone);
            K.Shape(g, "Base gold line", RoundedTube(hx + .3f, hx + .3f, r + .3f, y0 + baseH, y0 + baseH + .12f), Vector3.zero, gold);
            // the gold light lines: at every corner's tangent points and in pairs on each face, base to roof
            for (int side = 0; side < 4; side++)
            {
                var q = Quaternion.Euler(0, side * 90, 0);
                foreach (var along in new[] { -(hx - r), -hx / 3, hx / 3, hx - r })
                {
                    var at = q * new Vector3(along, (y0 + top) / 2, hx + .06f);
                    K.Block(g, "Gold line", at, new Vector3(Mathf.Abs(along) > hx - r - .01f ? .16f : .1f, top - y0, .1f), gold, 0, false, q);
                }
            }
            // the roof: a marble parapet with a gold crest line; Tower 1 carries a stepped crown and antenna, Tower 2 the Skydeck
            K.Shape(g, "Roof slab", RoundedSlab(hx, hx, r, top - .5f, top), Vector3.zero, K.BlackStone, null, null, true);
            float lip = n == 1 ? 1.3f : 0;   // Tower 2's roof is the Skydeck's floor: no parapet over it
            K.Shape(g, "Parapet", RoundedTube(hx + .2f, hx + .2f, r + .2f, top - 1.5f, top + lip), Vector3.zero, K.BlackStone);
            K.Shape(g, "Parapet gold", RoundedTube(hx + .26f, hx + .26f, r + .26f, top + lip - .15f, top + lip), Vector3.zero, gold);
            if (n == 1)
            {
                float cy = top;
                foreach (var (h, half, rr) in new[] { (12f, 22f, 5.5f), (10f, 14f, 3.6f), (8f, 7.5f, 2f) })
                {
                    K.Shape(g, "Crown tier", RoundedTube(half, half, rr, cy, cy + h), Vector3.zero, Facade);
                    K.Shape(g, "Crown cap", RoundedSlab(half, half, rr, cy + h - .3f, cy + h), Vector3.zero, K.BlackStone);
                    K.Shape(g, "Crown gold", RoundedTube(half + .05f, half + .05f, rr + .05f, cy + h - .3f, cy + h - .1f), Vector3.zero, gold);
                    cy += h;
                }
                Antenna(g, new Vector3(0, cy, 0), 34);
            }
            // the logo and the tower's name, on the front (north) and back, near the top
            foreach (var face in new[] { 0f, 180f })
            {
                var q = Quaternion.Euler(0, face, 0); var outN = q * Vector3.forward;
                var panel = q * new Vector3(0, top - 48, hx + .3f);
                K.Block(g, "Logo panel", panel, new Vector3(26, 42, .6f), K.BlackStone, .05f, false, q);
                K.Block(g, "Logo panel frame", panel + outN * .32f + Vector3.up * 21, new Vector3(26.4f, .3f, .05f), gold, 0, false, q);
                K.Block(g, "Logo panel frame", panel + outN * .32f - Vector3.up * 21, new Vector3(26.4f, .3f, .05f), gold, 0, false, q);
                var glow = K.Glow("logo halo", new Color(1f, .75f, .4f) * 2.5f);
                Sign(g, "S", 17f, panel + outN * .35f + Vector3.up * 9f, face, K.Gold, glow);
                Sign(g, "SCALLYWAG", 3.2f, panel + outN * .35f - Vector3.up * 4.6f, face, K.Gold, glow);
                Sign(g, $"TOWER {n}", 2.6f, panel + outN * .35f - Vector3.up * 9.2f, face, K.Gold, glow);
                Sign(g, n == 1 ? "RESIDENCES" : "INDUSTRIES", 2f, panel + outN * .35f - Vector3.up * 13.2f, face, K.Glow("logo sub", new Color(1f, .82f, .55f) * 2f), null);
                K.Lamp(g, panel + outN * 8 + Vector3.up * 4, 30000, 50, K.Warm, LightType.Spot, -outN, 60);
            }
        }
        void Antenna(Transform g, Vector3 at, float h)
        {
            K.Block(g, "Antenna", at + Vector3.up * h / 2, new Vector3(.35f, h, .35f), K.DarkBronze, .05f, false);
            var lamp = K.Block(g, "Beacon", at + Vector3.up * (h + .3f), new Vector3(.6f, .6f, .6f), K.Glow("beacon", new Color(1f, .1f, .05f) * 8f), .2f, false);
            var l = K.Lamp(g, at + Vector3.up * (h + .3f), 4000, 40, new Color(1f, .15f, .1f));
            var b = lamp.gameObject.AddComponent<Beacon>(); b.lamp = lamp.GetComponent<Renderer>(); b.glow = l;
        }
    }
}

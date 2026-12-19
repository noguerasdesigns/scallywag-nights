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
        internal static float VipBridgeZ1 => 2.75f + 9f;   // the office is 18 m deep about z 2.75
        internal static Vector3 T2World => Origin + T2Centre;
        internal static bool NewTowers = true;
        // the floor 50 skybridge: the VIP office (26 x 18 m, ScallywagEstate places it in the 26 m gap) with the residents'
        // corridor along its south side, entering each tower through a door in the facing wall
        internal const float BridgeZ0 = -14.6f, BridgeZ1 = -12.2f, BridgeDoorH = 3.2f, BridgeCorrZ0 = -15.25f, BridgeCorrZ1 = -11.75f;
        internal static float BridgeX => (T1Centre.x + TowerHalf + T2Centre.x - TowerHalf) / 2;   // 48
        internal static Vector3 VipBridgeOrigin => Origin + new Vector3(BridgeX, FloorY(50), 2.75f);

        void BuildTowers()
        {
            if (!NewTowers) return;
            // the old architecture goes
            foreach (var n in new[] { "Scallywag Industries Headquarters", "Crown", "Sky arrivals · 300 m" }) { var t = outside.Find(n); if (t) t.gameObject.SetActive(false); }
            shaftOpened = true;   // the HQ curtain wall is gone with its group: the new shell carries the walls
            foreach (var r in outside.GetComponentsInChildren<Renderer>(true)) if (r.name == "Elevator glazing" || r.name == "Shaft ring") r.gameObject.SetActive(false);
            if (TwinTowers.Instance) TwinTowers.Instance.Hide();   // not SetActive on its object: that is Landmarks, which holds the Skydeck and the VIP office
            HidePlaygroundBody();
            Tower(1, T1Centre, ROOF); Tower(2, T2Centre, 0);
            Skybridge();
            skyLobby1 = BuildTowerFloor(1, 50); skyLobby2 = BuildTowerFloor(2, 50);   // floor 50 of both towers stays built: the bridge leads into it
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
        // An outward-facing wall round the perimeter from y0 to y1 (UVs in metres: along, up). With doorSide (+1 east, -1 west)
        // the straight face on that side gets a door-sized gap between z0 and z1, y0d and y1d (the skybridge's way in).
        internal static Mesh RoundedTube(float hx, float hz, float r, float y0, float y1, int doorSide = 0, float dz0 = 0, float dz1 = 0, float dy0 = 0, float dy1 = 0)
        {
            string key = $"tube {hx} {hz} {r} {y0} {y1} {doorSide} {dz0} {dz1} {dy0} {dy1}"; if (towerMeshes.TryGetValue(key, out var m) && m) return m;
            var per = Perimeter(hx, hz, r);
            if (doorSide != 0)
            {   // split that face at the door's edges
                for (int i = 0; i + 1 < per.Count; i++)
                {
                    var a0 = per[i]; var a1 = per[i + 1];
                    if (Mathf.Abs(a0.p.x - doorSide * hx) > .01f || Mathf.Abs(a1.p.x - doorSide * hx) > .01f) continue;
                    float za = a0.p.y < a1.p.y ? dz0 : dz1, zb = a0.p.y < a1.p.y ? dz1 : dz0;
                    float sa = a0.s + Mathf.Abs(za - a0.p.y), sb = a0.s + Mathf.Abs(zb - a0.p.y);
                    per.Insert(i + 1, (new Vector2(a0.p.x, za), a0.n, sa)); per.Insert(i + 2, (new Vector2(a0.p.x, zb), a0.n, sb));
                    break;
                }
            }
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Quad((Vector2 p, Vector2 n, float s) a, (Vector2 p, Vector2 n, float s) b, float ya, float yb)
            {
                int k = v.Count;
                v.Add(new Vector3(a.p.x, ya, a.p.y)); v.Add(new Vector3(a.p.x, yb, a.p.y)); v.Add(new Vector3(b.p.x, ya, b.p.y)); v.Add(new Vector3(b.p.x, yb, b.p.y));
                foreach (var nn in new[] { a.n, a.n, b.n, b.n }) n.Add(new Vector3(nn.x, 0, nn.y));
                uv.Add(new Vector2(a.s, ya)); uv.Add(new Vector2(a.s, yb)); uv.Add(new Vector2(b.s, ya)); uv.Add(new Vector2(b.s, yb));
                t.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
            }
            for (int i = 0; i + 1 < per.Count; i++)
            {
                var a0 = per[i]; var a1 = per[i + 1];
                bool gap = doorSide != 0 && Mathf.Abs(a0.p.x - doorSide * hx) < .01f && Mathf.Abs(a1.p.x - doorSide * hx) < .01f
                           && Mathf.Min(a0.p.y, a1.p.y) >= Mathf.Min(dz0, dz1) - .01f && Mathf.Max(a0.p.y, a1.p.y) <= Mathf.Max(dz0, dz1) + .01f;
                if (gap) { Quad(a0, a1, y0, dy0); Quad(a0, a1, dy1, y1); }
                else Quad(a0, a1, y0, y1);
            }
            m = new Mesh { name = key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds();
            return towerMeshes[key] = m;
        }
        static Material ledgeMetal;
        static Material LedgeMetal => ledgeMetal ? ledgeMetal : ledgeMetal = O.Lit("Tower ledge titanium", new Color(.07f, .07f, .075f), .72f, 1);
        // Horizontal ledges round the tower at each height: an outward face and a top, standing `out` proud of the glass.
        static Mesh Ledges(float hx, float r, List<float> ys, float o, float h)
        {
            var per = Perimeter(hx + o, hx + o, r + o); var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            foreach (var y in ys)
                for (int i = 0; i + 1 < per.Count; i++)
                {
                    var a = per[i]; var b = per[i + 1]; int k = v.Count;
                    v.Add(new Vector3(a.p.x, y, a.p.y)); v.Add(new Vector3(a.p.x, y + h, a.p.y)); v.Add(new Vector3(b.p.x, y, b.p.y)); v.Add(new Vector3(b.p.x, y + h, b.p.y));
                    foreach (var nn in new[] { a.n, a.n, b.n, b.n }) n.Add(new Vector3(nn.x, 0, nn.y));
                    t.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
                    // the top, back to the glass
                    var ai = a.p - a.n * o; var bi = b.p - b.n * o; k = v.Count;
                    v.Add(new Vector3(a.p.x, y + h, a.p.y)); v.Add(new Vector3(ai.x, y + h, ai.y)); v.Add(new Vector3(b.p.x, y + h, b.p.y)); v.Add(new Vector3(bi.x, y + h, bi.y));
                    for (int j = 0; j < 4; j++) n.Add(Vector3.up);
                    t.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
                }
            var m = new Mesh { name = "tower ledges", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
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
                            float h = Hash(bx * 13 + 7, fy * 31 + 3), floorMood = Hash(fy * 7 + 1, 5);   // some floors are quieter than others
                            if (h < .25f + floorMood * .35f)
                            {   // a lit room: warm, brighter towards the ceiling, a little variation per window
                                float k = Mathf.Lerp(.55f, 1f, Hash(bx + 99, fy + 7)) * Mathf.Lerp(.5f, 1f, Mathf.InverseLerp(.09f, 1f, fv));
                                e = Color.Lerp(new Color(1f, .7f, .38f), new Color(1f, .85f, .6f), Hash(bx * 3, fy * 5)) * k;
                                float blind = Hash(bx * 5 + 2, fy * 11);   // blinds part-drawn: the top of the window dims
                                if (fv > .55f + blind * .4f) e *= .35f;
                                e *= .75f + .25f * Mathf.Sin(fu * Mathf.PI);   // brighter at the middle of the bay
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
            var gold = K.Glow("tower gold line", new Color(1f, .74f, .38f) * 3f);
            // the curtain wall (seen from outside only: the floors inside look out through it)
            int door = n == 1 ? 1 : -1;   // the skybridge leaves Tower 1 on its east face and reaches Tower 2 on its west
            float dy0 = FloorY(50), dy1 = dy0 + BridgeDoorH;
            K.Shape(g, "Curtain wall", RoundedTube(hx, hx, r, y0, top, door, BridgeZ0, BridgeZ1, dy0, dy1), Vector3.zero, Facade);
            void WallBox(Vector3 centre, Vector3 size) { var w = new GameObject("Wall collider"); w.transform.SetParent(g, false); w.transform.localPosition = centre; w.AddComponent<BoxCollider>().size = size; }
            float mid = (y0 + top) / 2, wh = top - y0;
            WallBox(new Vector3(0, mid, -hx), new Vector3(hx * 2, wh, .4f)); WallBox(new Vector3(0, mid, hx), new Vector3(hx * 2, wh, .4f));
            WallBox(new Vector3(-door * hx, mid, 0), new Vector3(.4f, wh, hx * 2));
            float dx = door * hx;   // the bridge side: full height either side of the door, below and above it in the door's span
            WallBox(new Vector3(dx, mid, (-hx + BridgeZ0) / 2), new Vector3(.4f, wh, BridgeZ0 + hx));
            WallBox(new Vector3(dx, mid, (BridgeZ1 + hx) / 2), new Vector3(.4f, wh, hx - BridgeZ1));
            WallBox(new Vector3(dx, (y0 + dy0) / 2, (BridgeZ0 + BridgeZ1) / 2), new Vector3(.4f, dy0 - y0, BridgeZ1 - BridgeZ0));
            WallBox(new Vector3(dx, (dy1 + top) / 2, (BridgeZ0 + BridgeZ1) / 2), new Vector3(.4f, top - dy1, BridgeZ1 - BridgeZ0));
            // the doorway: a gold frame on the facade, sliding glass doors
            K.Block(g, "Bridge door frame", new Vector3(dx + door * .1f, dy1 + .15f, (BridgeZ0 + BridgeZ1) / 2), new Vector3(.25f, .3f, BridgeZ1 - BridgeZ0 + .4f), K.Gold, .02f, false);
            foreach (var z in new[] { BridgeZ0 - .1f, BridgeZ1 + .1f }) K.Block(g, "Bridge door frame", new Vector3(dx + door * .1f, (dy0 + dy1) / 2, z), new Vector3(.25f, BridgeDoorH, .2f), K.Gold, .02f, false);
            foreach (var sgn in new[] { -1, 1 })
            {
                float w = (BridgeZ1 - BridgeZ0) / 2;
                var leaf = K.Block(g, "Bridge door", new Vector3(dx - door * .05f, dy0 + 1.5f, (BridgeZ0 + BridgeZ1) / 2 + sgn * w / 2), new Vector3(.04f, 3f, w), K.SmokedGlass, .005f, true);
                var sd = leaf.gameObject.AddComponent<ShopDoor>(); sd.axis = Vector3.forward; sd.travel = sgn * (w - .1f);
            }
            // depth on the glass: bronze fins standing out every 3 m on the straight faces, a titanium ledge at every floor line
            var fins = new GameObject("Fins and ledges").transform; fins.SetParent(g, false);
            for (int side = 0; side < 4; side++)
            {
                var q = Quaternion.Euler(0, side * 90, 0); bool doorFace = (side == 1 && door == 1) || (side == 3 && door == -1);
                for (float a = -(hx - r) + 1.5f; a < hx - r - 1f; a += 3f)
                {
                    var at = q * new Vector3(a, (y0 + top) / 2, hx + .18f);
                    if (doorFace && at.z > BridgeZ0 - .4f && at.z < BridgeZ1 + .4f) continue;
                    // where the skybridge (corridor and VIP office) meets this face the fins stop above and below it, never through the rooms
                    float b0 = dy0 - .4f, b1 = dy0 + 6.6f;
                    if (doorFace && at.z > BridgeCorrZ0 - .4f && at.z < VipBridgeZ1 + .4f)
                    {
                        K.Block(fins, "Fin", new Vector3(at.x, (y0 + b0) / 2, at.z), new Vector3(.1f, b0 - y0, .36f), K.DarkBronze, 0, false, q, false);
                        K.Block(fins, "Fin", new Vector3(at.x, (b1 + top) / 2, at.z), new Vector3(.1f, top - b1, .36f), K.DarkBronze, 0, false, q, false);
                        continue;
                    }
                    K.Block(fins, "Fin", at, new Vector3(.1f, top - y0, .36f), K.DarkBronze, 0, false, q, false);
                }
            }
            var ys = new List<float>(); for (int f = n == 2 ? 1 : 4; f <= 50; f++) ys.Add(FloorY(n, f) - .2f); ys.Add(top - .2f);
            K.Shape(fins, "Floor ledges", Ledges(hx, r, ys, .22f, .34f), Vector3.zero, LedgeMetal);
            O.Combine(fins, t => false);
            var pg = new GameObject("Tower reflections"); pg.transform.SetParent(g, false); pg.transform.localPosition = new Vector3(0, (y0 + top) / 2, 0);
            pg.AddComponent<ReflectionProbe>();
            var probe = pg.AddComponent<HDAdditionalReflectionData>();
            probe.mode = UnityEngine.Rendering.HighDefinition.ProbeSettings.Mode.Realtime; probe.realtimeMode = UnityEngine.Rendering.HighDefinition.ProbeSettings.RealtimeMode.OnDemand;
            probe.influenceVolume.shape = InfluenceShape.Box; probe.influenceVolume.boxSize = new Vector3(hx * 2 + 8, top - y0 + 20, hx * 2 + 8);
            probe.influenceVolume.boxBlendDistancePositive = Vector3.one * 3; probe.influenceVolume.boxBlendDistanceNegative = Vector3.one * 3;
            probe.RequestRenderNextUpdate();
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
        internal Transform skyLobby1, skyLobby2;
        // The residents' corridor along the bridge's south side (Tower 1 door to Tower 2 door, glass to the south, the office's
        // vestibule door halfway), and the bridge's exterior: gold edges and the crest with VIP OFFICE over the north glass.
        void Skybridge()
        {
            var b = new GameObject("Skybridge · residents' corridor").transform; b.SetParent(outside, false);
            float y = FloorY(50), x0 = T1Centre.x + TowerHalf - .3f, x1 = T2Centre.x - TowerHalf + .3f, cx = (x0 + x1) / 2, len = x1 - x0, z0 = BridgeCorrZ0, z1 = BridgeCorrZ1, zc = (z0 + z1) / 2;
            B(b, "Corridor floor", new Vector3(cx, y - .25f, zc), new Vector3(len, .5f, z1 - z0), K.BlackStone, .02f);
            B(b, "Corridor floor inlay", new Vector3(cx, y + .005f, zc), new Vector3(len, .01f, .4f), K.Gold, 0, false);
            B(b, "Corridor ceiling", new Vector3(cx, y + 3.7f, zc), new Vector3(len, .3f, z1 - z0), O.Ceiling, .01f);
            B(b, "Corridor cove", new Vector3(cx, y + 3.53f, zc), new Vector3(len - .4f, .03f, .08f), O.Cove, 0, false);
            B(b, "South glass", new Vector3(cx, y + 1.85f, z0 + .05f), new Vector3(len, 3.7f, .05f), O.Clear, 0);
            for (float x = x0 + 1.6f; x < x1; x += 3.2f) B(b, "Mullion", new Vector3(x, y + 1.85f, z0 + .05f), new Vector3(.08f, 3.7f, .12f), K.DarkBronze, .01f, false);
            // the north side is the office's back: walnut with the vestibule door in the middle
            float dx0 = BridgeX - 1.0f, dx1 = BridgeX + 1.0f;
            B(b, "Corridor wall", new Vector3((x0 + dx0) / 2, y + 1.85f, z1 - .06f), new Vector3(dx0 - x0, 3.7f, .12f), K.Walnut, .01f);
            B(b, "Corridor wall", new Vector3((dx1 + x1) / 2, y + 1.85f, z1 - .06f), new Vector3(x1 - dx1, 3.7f, .12f), K.Walnut, .01f);
            B(b, "Corridor wall head", new Vector3(BridgeX, y + 3.4f, z1 - .06f), new Vector3(2.0f, .6f, .12f), K.Walnut, .01f);
            Sign(b, "VIP OFFICE", .16f, new Vector3(BridgeX, y + 3.15f, z1 - .14f), 180, K.Gold, null);
            Sign(b, "TOWER 1 · RESIDENCES", .12f, new Vector3(BridgeX - 6, y + 2.4f, z1 - .14f), 180, K.Gold, null);
            Sign(b, "TOWER 2 · SKYDECK", .12f, new Vector3(BridgeX + 6, y + 2.4f, z1 - .14f), 180, K.Gold, null);
            for (float x = x0 + 3; x < x1; x += 5) K.Lamp(b, new Vector3(x, y + 3.3f, zc), 500, 6, K.Warm);
            // the bridge's outside: gold lines along its edges, the crest and VIP OFFICE on a marble pediment over the north glass
            var gold = K.Glow("tower gold line", new Color(1f, .74f, .38f) * 4f);
            float zn = 2.75f + VipOffice.D / 2 + .1f, zs = z0 - .05f, top = y + VipOffice.H + .5f, bottom = y - .5f;
            foreach (var (yy, zz) in new[] { (bottom, zn), (top, zn), (bottom, zs), (top, zs) }) B(b, "Bridge gold edge", new Vector3(cx, yy, zz), new Vector3(len, .12f, .12f), gold, 0, false);
            B(b, "Pediment", new Vector3(BridgeX, top + 2.2f, zn - .3f), new Vector3(10, 4.4f, .6f), K.BlackStone, .05f, false);
            B(b, "Pediment gold", new Vector3(BridgeX, top + 4.4f, zn), new Vector3(10.2f, .2f, .1f), gold, 0, false);
            var glow = K.Glow("logo halo", new Color(1f, .75f, .4f) * 2.5f);
            Sign(b, "S", 2.4f, new Vector3(BridgeX, top + 2.9f, zn + .02f), 0, K.Gold, glow);
            Sign(b, "VIP OFFICE", .8f, new Vector3(BridgeX, top + 1.0f, zn + .02f), 0, K.Gold, glow);
            K.Lamp(b, new Vector3(BridgeX, top + 2, zn + 5), 6000, 14, K.Warm, LightType.Spot, Vector3.back, 60);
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

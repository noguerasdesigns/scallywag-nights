// Geometry for the Skydeck: polygon prisms (with holes, triangulated by ear clipping), curved bands (ring sectors)
// for canopies, floor plates, façades and the bar, smooth outlines, and the deck's own surfaces (large-format black
// marble paving, glass mosaic with moving caustics for the pool, animated water, outdoor fabrics, LED wall).
// Plan coordinates are Vector2 (x east, y = world z north); all UVs are in metres.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal static class VenueKit
    {
        static readonly Dictionary<string, Mesh> meshes = new();

        // ---------------------------------------------------------------- outlines
        internal static List<Vector2> RoundedRect(float x0, float z0, float x1, float z1, float r, int seg = 8, bool roundWest = true, bool roundEast = true)
        {
            var p = new List<Vector2>();
            void Corner(Vector2 c, float a0, bool round)
            {
                if (!round || r <= 0) { p.Add(c + new Vector2(Mathf.Cos(a0 * Mathf.Deg2Rad + Mathf.PI / 4), Mathf.Sin(a0 * Mathf.Deg2Rad + Mathf.PI / 4)) * 0); return; }
                for (int i = 0; i <= seg; i++) { float a = (a0 + 90f * i / seg) * Mathf.Deg2Rad; p.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            }
            // counter-clockwise from the south-east corner
            if (roundEast && r > 0) Corner(new Vector2(x1 - r, z0 + r), 270, true); else p.Add(new Vector2(x1, z0));
            if (roundEast && r > 0) Corner(new Vector2(x1 - r, z1 - r), 0, true); else p.Add(new Vector2(x1, z1));
            if (roundWest && r > 0) Corner(new Vector2(x0 + r, z1 - r), 90, true); else p.Add(new Vector2(x0, z1));
            if (roundWest && r > 0) Corner(new Vector2(x0 + r, z0 + r), 180, true); else p.Add(new Vector2(x0, z0));
            return p;
        }
        internal static List<Vector2> Arc(Vector2 c, float r, float a0, float a1, int seg)
        {
            var p = new List<Vector2>(); for (int i = 0; i <= seg; i++) { float a = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad; p.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); } return p;
        }
        internal static List<Vector2> EllipseArc(Vector2 c, float ax, float bz, float a0, float a1, int seg)
        {
            var p = new List<Vector2>(); for (int i = 0; i <= seg; i++) { float a = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad; p.Add(c + new Vector2(Mathf.Cos(a) * ax, Mathf.Sin(a) * bz)); } return p;
        }
        internal static List<Vector2> Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int seg)
        {
            var p = new List<Vector2>(); for (int i = 0; i <= seg; i++) { float t = i / (float)seg, u = 1 - t; p.Add(u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d); } return p;
        }
        internal static void Append(List<Vector2> to, List<Vector2> pts) { foreach (var q in pts) if (to.Count == 0 || (to[to.Count - 1] - q).sqrMagnitude > 1e-6f) to.Add(q); }
        internal static float Area(List<Vector2> p) { float a = 0; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += (p[j].x * p[i].y - p[i].x * p[j].y); return a * .5f; }
        internal static bool Inside(List<Vector2> poly, Vector2 q)
        {
            bool c = false; for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].y > q.y) != (poly[j].y > q.y) && q.x < (poly[j].x - poly[i].x) * (q.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }
        // Offsets a closed CCW outline outward by d (negative: inward), mitred.
        internal static List<Vector2> Offset(List<Vector2> p, float d)
        {
            var o = new List<Vector2>(); int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                var a = p[(i - 1 + n) % n]; var b = p[i]; var c = p[(i + 1) % n];
                var n1 = new Vector2((b - a).y, -(b - a).x).normalized; var n2 = new Vector2((c - b).y, -(c - b).x).normalized;
                var m = (n1 + n2).normalized; float k = Vector2.Dot(m, n1); o.Add(b + m * d / Mathf.Max(.3f, k));
            }
            return o;
        }

        // ---------------------------------------------------------------- triangulation
        // Ear clipping of a simple CCW polygon; returns triangle indices into poly.
        internal static List<int> Triangulate(List<Vector2> poly)
        {
            var tris = new List<int>(); int n = poly.Count; if (n < 3) return tris;
            var idx = new List<int>(); for (int i = 0; i < n; i++) idx.Add(i);
            if (Area(poly) < 0) idx.Reverse();
            int guard = 0;
            while (idx.Count > 3 && guard++ < 10000)
            {
                bool clipped = false;
                for (int k = 0; k < idx.Count; k++)
                {
                    int i0 = idx[(k - 1 + idx.Count) % idx.Count], i1 = idx[k], i2 = idx[(k + 1) % idx.Count];
                    var a = poly[i0]; var b = poly[i1]; var c = poly[i2];
                    float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (cross <= 1e-7f) continue;   // reflex or degenerate
                    bool any = false;
                    for (int m = 0; m < idx.Count && !any; m++)
                    {
                        int q = idx[m]; if (q == i0 || q == i1 || q == i2) continue; var pnt = poly[q];
                        if ((pnt - a).sqrMagnitude < 1e-10f || (pnt - b).sqrMagnitude < 1e-10f || (pnt - c).sqrMagnitude < 1e-10f) continue;   // bridge duplicates
                        if (InTri(pnt, a, b, c)) any = true;
                    }
                    if (any) continue;
                    tris.Add(i0); tris.Add(i1); tris.Add(i2); idx.RemoveAt(k); clipped = true; break;
                }
                if (!clipped)
                {   // numerically stuck: drop the flattest vertex
                    int worst = 0; float best = float.MaxValue;
                    for (int k = 0; k < idx.Count; k++)
                    {
                        var a = poly[idx[(k - 1 + idx.Count) % idx.Count]]; var b = poly[idx[k]]; var c = poly[idx[(k + 1) % idx.Count]];
                        float cr = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)); if (cr < best) { best = cr; worst = k; }
                    }
                    idx.RemoveAt(worst);
                }
            }
            if (idx.Count == 3) { tris.Add(idx[0]); tris.Add(idx[1]); tris.Add(idx[2]); }
            return tris;
        }
        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; return !(neg && pos);
        }
        // Joins a hole (any winding) into a CCW outer outline through a bridge to the nearest visible outer vertex.
        internal static List<Vector2> MergeHole(List<Vector2> outer, List<Vector2> hole)
        {
            var o = new List<Vector2>(outer); if (Area(o) < 0) o.Reverse();
            var h = new List<Vector2>(hole); if (Area(h) > 0) h.Reverse();   // hole clockwise
            int hi = 0; for (int i = 1; i < h.Count; i++) if (h[i].x > h[hi].x) hi = i;   // rightmost hole vertex
            var hp = h[hi]; int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < o.Count; i++)
            {
                var q = o[i]; if (q.x < hp.x - .01f) continue; float d = (q - hp).sqrMagnitude; if (d >= bd) continue;
                bool blocked = false;
                for (int j = 0; j < o.Count && !blocked; j++) { int k = (j + 1) % o.Count; if (j == i || k == i) continue; if (SegX(hp, q, o[j], o[k])) blocked = true; }
                for (int j = 0; j < h.Count && !blocked; j++) { int k = (j + 1) % h.Count; if (j == hi || k == hi) continue; if (SegX(hp, q, h[j], h[k])) blocked = true; }
                if (!blocked) { bd = d; best = i; }
            }
            if (best < 0) best = 0;
            var r = new List<Vector2>();
            for (int i = 0; i <= best; i++) r.Add(o[i]);
            for (int i = 0; i <= h.Count; i++) r.Add(h[(hi + i) % h.Count]);
            for (int i = best; i < o.Count; i++) r.Add(o[i]);
            return r;
        }
        static bool SegX(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float D(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            float d1 = D(a, b, c), d2 = D(a, b, d), d3 = D(c, d, a), d4 = D(c, d, b);
            return (d1 > 0 && d2 < 0 || d1 < 0 && d2 > 0) && (d3 > 0 && d4 < 0 || d3 < 0 && d4 > 0);
        }

        // ---------------------------------------------------------------- meshes
        sealed class B { internal readonly List<Vector3> v = new(); internal readonly List<Vector2> uv = new(); internal readonly List<int> t = new(); }
        static Mesh Done(string key, B b)
        {
            var m = new Mesh { name = key, indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(b.v); m.SetUVs(0, b.uv); m.SetTriangles(b.t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return meshes[key] = m;
        }
        // A prism from a plan outline (CCW) with optional holes, between y0 and y1. Flat-shaded sides.
        internal static Mesh Prism(string key, List<Vector2> outline, List<List<Vector2>> holes, float y0, float y1, bool top = true, bool bottom = true, bool sides = true)
        {
            key = "prism " + key; if (meshes.TryGetValue(key, out var cached) && cached) return cached;
            var b = new B(); var poly = new List<Vector2>(outline); if (Area(poly) < 0) poly.Reverse();
            if (holes != null) foreach (var h in holes) poly = MergeHole(poly, h);
            var tri = Triangulate(poly);
            void Cap(float y, bool up)
            {
                int s = b.v.Count; foreach (var q in poly) { b.v.Add(new Vector3(q.x, y, q.y)); b.uv.Add(q); }
                for (int i = 0; i < tri.Count; i += 3) { if (up) { b.t.Add(s + tri[i]); b.t.Add(s + tri[i + 2]); b.t.Add(s + tri[i + 1]); } else { b.t.Add(s + tri[i]); b.t.Add(s + tri[i + 1]); b.t.Add(s + tri[i + 2]); } }
            }
            if (top) Cap(y1, true); if (bottom) Cap(y0, false);
            void Side(List<Vector2> ring, bool outward)
            {
                float along = 0;
                for (int i = 0; i < ring.Count; i++)
                {
                    var a = ring[i]; var c = ring[(i + 1) % ring.Count]; float len = (c - a).magnitude; if (len < 1e-5f) continue; int s = b.v.Count;
                    b.v.Add(new Vector3(a.x, y0, a.y)); b.v.Add(new Vector3(c.x, y0, c.y)); b.v.Add(new Vector3(a.x, y1, a.y)); b.v.Add(new Vector3(c.x, y1, c.y));
                    b.uv.Add(new Vector2(along, y0)); b.uv.Add(new Vector2(along + len, y0)); b.uv.Add(new Vector2(along, y1)); b.uv.Add(new Vector2(along + len, y1)); along += len;
                    if (outward) { b.t.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 }); } else { b.t.AddRange(new[] { s, s + 1, s + 2, s + 1, s + 3, s + 2 }); }
                }
            }
            if (sides)
            {
                var o = new List<Vector2>(outline); if (Area(o) < 0) o.Reverse(); Side(o, true);
                if (holes != null) foreach (var h0 in holes) { var h = new List<Vector2>(h0); if (Area(h) < 0) h.Reverse(); Side(h, false); }
            }
            return Done(key, b);
        }
        // A ring sector (curved band) round centre c: radii r0..r1, angles a0..a1 (deg, 0 = east, CCW), heights y0..y1.
        internal static Mesh Band(string key, Vector2 c, float r0, float r1, float a0, float a1, float y0, float y1, int seg = 64, bool top = true, bool bottom = true, bool inner = true, bool outer = true, bool ends = true)
        {
            key = "band " + key; if (meshes.TryGetValue(key, out var cached) && cached) return cached;
            var b = new B();
            Vector3 P(float r, float a, float y) { float t = a * Mathf.Deg2Rad; return new Vector3(c.x + Mathf.Cos(t) * r, y, c.y + Mathf.Sin(t) * r); }
            void Strip(System.Func<int, (Vector3, Vector3, Vector2, Vector2)> at, bool flip)
            {
                int s = b.v.Count;
                for (int i = 0; i <= seg; i++) { var (p0, p1, u0, u1) = at(i); b.v.Add(p0); b.v.Add(p1); b.uv.Add(u0); b.uv.Add(u1); }
                for (int i = 0; i < seg; i++) { int k = s + i * 2; if (!flip) b.t.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 }); else b.t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            }
            float A(int i) => Mathf.Lerp(a0, a1, i / (float)seg);
            float L(float r, int i) => (A(i) - a0) * Mathf.Deg2Rad * r;
            if (top) Strip(i => (P(r0, A(i), y1), P(r1, A(i), y1), new Vector2(P(r0, A(i), y1).x, P(r0, A(i), y1).z), new Vector2(P(r1, A(i), y1).x, P(r1, A(i), y1).z)), false);
            if (bottom) Strip(i => (P(r0, A(i), y0), P(r1, A(i), y0), new Vector2(P(r0, A(i), y0).x, P(r0, A(i), y0).z), new Vector2(P(r1, A(i), y0).x, P(r1, A(i), y0).z)), true);
            if (outer) Strip(i => (P(r1, A(i), y0), P(r1, A(i), y1), new Vector2(L(r1, i), y0), new Vector2(L(r1, i), y1)), true);
            if (inner) Strip(i => (P(r0, A(i), y0), P(r0, A(i), y1), new Vector2(L(r0, i), y0), new Vector2(L(r0, i), y1)), false);
            if (ends)
                foreach (var (a, flip) in new[] { (a0, true), (a1, false) })
                {
                    int s = b.v.Count; b.v.Add(P(r0, a, y0)); b.v.Add(P(r1, a, y0)); b.v.Add(P(r0, a, y1)); b.v.Add(P(r1, a, y1));
                    b.uv.Add(new Vector2(r0, y0)); b.uv.Add(new Vector2(r1, y0)); b.uv.Add(new Vector2(r0, y1)); b.uv.Add(new Vector2(r1, y1));
                    if (!flip) b.t.AddRange(new[] { s, s + 1, s + 2, s + 1, s + 3, s + 2 }); else b.t.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 });
                }
            var m = Done(key, b);
            return FixWinding(m, c, (r0 + r1) / 2, Mathf.Min(a0, a1), Mathf.Max(a0, a1), (y0 + y1) / 2);
        }
        // Makes every face point away from the band's own centre line (so all faces face outward).
        static Mesh FixWinding(Mesh m, Vector2 c, float rMid, float aMin, float aMax, float yMid)
        {
            var v = m.vertices; var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                var a = v[t[i]]; var b = v[t[i + 1]]; var cc = v[t[i + 2]]; var n = Vector3.Cross(b - a, cc - a); var mid = (a + b + cc) / 3;
                float ang = Mathf.Atan2(mid.z - c.y, mid.x - c.x) * Mathf.Rad2Deg;
                while (ang < aMin - 180) ang += 360; while (ang > aMax + 180) ang -= 360;
                ang = Mathf.Clamp(ang, aMin + .5f, aMax - .5f) * Mathf.Deg2Rad;
                var refP = new Vector3(c.x + Mathf.Cos(ang) * rMid, yMid, c.y + Mathf.Sin(ang) * rMid);
                if (Vector3.Dot(n, mid - refP) < 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
            m.triangles = t; m.RecalculateNormals(); m.RecalculateTangents(); return m;
        }
        // A strip of thin glass panels with slim posts along a polyline at a given base height.
        internal static void Balustrade(Transform p, string name, List<Vector2> path, float baseY, bool closed, float height = 1.1f, float gapEvery = 1.6f)
        {
            var g = new GameObject(name).transform; g.SetParent(p, false);
            int n = path.Count, segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                var a = path[i]; var c = path[(i + 1) % n]; var d = c - a; float len = d.magnitude; if (len < .05f) continue;
                var mid = (a + c) / 2; var rot = Quaternion.LookRotation(new Vector3(d.x, 0, d.y)) * Quaternion.Euler(0, 90, 0);
                var glass = OfficeKit.Box(g, "Glass panel", new Vector3(mid.x, baseY + height / 2 + .04f, mid.y), new Vector3(len - .02f, height - .02f, .02f), Glass, 0, true, rot, 0, false);
                OfficeKit.Box(g, "Top rail", new Vector3(mid.x, baseY + height + .045f, mid.y), new Vector3(len + .01f, .04f, .06f), OfficeKit.Brass, .015f, false, rot);
                OfficeKit.Box(g, "Shoe", new Vector3(mid.x, baseY + .025f, mid.y), new Vector3(len, .05f, .08f), OfficeKit.DarkBronze, .01f, false, rot);
            }
        }

        // ---------------------------------------------------------------- materials
        static readonly Dictionary<string, Material> mats = new();
        static readonly Dictionary<string, Texture2D> tex = new();
        static Texture2D Make(string key, int w, int h, System.Func<float, float, Color> f, bool linear = false)
        {
            if (tex.TryGetValue(key, out var t) && t) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = key, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f((x + .5f) / w, (y + .5f) / h);
            t.SetPixels(px); t.Apply(true, false); return tex[key] = t;
        }
        static float N(float u, float v, float f, int o = 4) { float s = 0, a = .5f, n = 0; for (int i = 0; i < o; i++) { s += a * Mathf.PerlinNoise(u * f + 13.1f * i, v * f + 7.3f * i); n += a; a *= .5f; f *= 2; } return s / n; }
        static float H(int a, int b) { unchecked { uint h = (uint)(a * 73856093 ^ b * 19349663); h ^= h >> 13; h *= 1274126177u; h ^= h >> 16; return h / (float)uint.MaxValue; } }

        // Large-format (1.2 m) polished black marble paving: each slab its own veining and tone, hairline joints.
        // The texture covers 4.8 x 4.8 m (4 x 4 slabs, each sampled from a different part of a large vein field).
        internal static Material Paving
        {
            get
            {
                if (mats.TryGetValue("paving", out var m) && m) return m;
                var albedo = Make("paving", 1024, 1024, (u, v) =>
                {
                    int sx = (int)(u * 4), sz = (int)(v * 4); float lu = u * 4 - sx, lv = v * 4 - sz;
                    if (lu < .004f || lv < .004f) return new Color(.012f, .012f, .013f);
                    float ox = H(sx, sz) * 9, oz = H(sz, sx + 3) * 9;
                    float w = N(lu + ox, lv + oz, 1.4f, 3);
                    float vein = Mathf.Pow(1 - Mathf.Clamp01(Mathf.Abs(N(lu * .9f + ox + w * .5f, lv * .9f + oz, 2.1f, 5) - .5f) / .012f), 2) * Mathf.Clamp01((N(lu + oz, lv + ox, 1.2f, 2) - .42f) * 4);
                    float tone = .85f + H(sx * 7, sz * 3) * .3f;
                    var c = new Color(.03f, .029f, .031f) * tone * (.85f + w * .3f);
                    return Color.Lerp(c, new Color(.55f, .53f, .5f), vein * .7f);
                });
                var mask = Make("paving mask", 512, 512, (u, v) =>
                {
                    int sx = (int)(u * 4), sz = (int)(v * 4); float lu = u * 4 - sx, lv = v * 4 - sz;
                    bool joint = lu < .006f || lv < .006f; return new Color(0, joint ? .4f : 1, 0, joint ? .2f : .86f + H(sx, sz) * .06f);
                }, true);
                m = OfficeKit.Lit("Skydeck black marble paving", Color.white, 1, 0, albedo, new Vector2(4.8f, 4.8f), mask, null);
                return mats["paving"] = m;
            }
        }
        // Pool interior: 2.5 cm glass mosaic in turquoise, with moving caustics as emission.
        internal static Material Mosaic
        {
            get
            {
                if (mats.TryGetValue("mosaic", out var m) && m) return m;
                var albedo = Make("mosaic", 512, 512, (u, v) =>
                {
                    float gx = u * 40, gz = v * 40; int ix = (int)gx, iz = (int)gz; float fx = gx - ix, fz = gz - iz;
                    if (fx < .08f || fz < .08f) return new Color(.75f, .78f, .76f);
                    float k = H(ix, iz); return Color.Lerp(new Color(.04f, .34f, .42f), new Color(.12f, .55f, .6f), k) * (.9f + H(iz, ix) * .2f);
                });
                m = OfficeKit.Lit("Skydeck pool mosaic", Color.white, .9f, 0, albedo, new Vector2(1f, 1f));
                m.SetTexture("_EmissiveColorMap", Caustics()); m.EnableKeyword("_EMISSIVE_COLOR_MAP");
                HDMaterial.SetUseEmissiveIntensity(m, true); HDMaterial.SetEmissiveColor(m, new Color(.5f, .95f, 1f)); HDMaterial.SetEmissiveIntensity(m, 3f, EmissiveIntensityUnit.Nits);
                m.SetTextureScale("_EmissiveColorMap", Vector2.one / 2.5f);
                try { HDMaterial.ValidateMaterial(m); } catch { }
                return mats["mosaic"] = m;
            }
        }
        internal static Texture2D Caustics() => Make("caustics", 256, 256, (u, v) =>
        {
            float a = Mathf.Abs(N(u, v, 4, 2) - .5f), b = Mathf.Abs(N(u + .37f, v + .61f, 5, 2) - .5f);
            float k = Mathf.Pow(1 - Mathf.Clamp01(Mathf.Min(a, b) / .06f), 3); return new Color(k, k, k, 1);
        });
        internal static Texture2D WaterNormal() => Make("water normal", 256, 256, (u, v) =>
        {
            float e = 1f / 256, s = 3.2f;
            float h(float x, float y) => Mathf.Sin((x + y * .3f) * 6.283f * 3) * .25f + Mathf.Sin((x * .4f - y) * 6.283f * 5) * .15f + N(x, y, 8, 3);
            float dx = (h(u + e, v) - h(u - e, v)) * s, dy = (h(u, v + e) - h(u, v - e)) * s;
            var n = new Vector3(-dx, -dy, 1).normalized; return new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
        }, true);
        internal static Material Water
        {
            get
            {
                if (mats.TryGetValue("water", out var m) && m) return m;
                m = OfficeKit.Lit("Skydeck pool water", new Color(.08f, .52f, .58f, .5f), .97f, 0, null, null, null, WaterNormal(), .55f);
                m.SetTextureScale("_BaseColorMap", Vector2.one / 3.5f);
                m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1); m.SetFloat("_DoubleSidedEnable", 1);
                try { HDMaterial.ValidateMaterial(m); } catch { }
                return mats["water"] = m;
            }
        }
        internal static Material Glass
        {
            get
            {
                if (mats.TryGetValue("glass", out var m) && m) return m;
                m = OfficeKit.Lit("Skydeck balustrade glass", new Color(.55f, .62f, .6f, .14f), .97f, 0);
                m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1); m.SetFloat("_DoubleSidedEnable", 1);
                try { HDMaterial.ValidateMaterial(m); } catch { }
                return mats["glass"] = m;
            }
        }
        static Material Fabric(string name, Color c, float smooth = .12f)
        {
            if (mats.TryGetValue(name, out var m) && m) return m;
            var t = Make("weave " + name, 256, 256, (u, v) => { float w = (Mathf.Sin(u * 6.283f * 64) * Mathf.Sin(v * 6.283f * 64)) * .06f; return c * (.9f + w + N(u, v, 24, 2) * .12f); });
            m = OfficeKit.Lit("Skydeck " + name, Color.white, smooth, 0, t, new Vector2(.5f, .5f));
            m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_CullMode", 0); m.SetFloat("_CullModeForward", 0); try { HDMaterial.ValidateMaterial(m); } catch { }
            return mats[name] = m;
        }
        internal static Material Stone => Fabric("stone linen", new Color(.62f, .58f, .52f));
        internal static Material Ivory => Fabric("ivory canvas", new Color(.82f, .8f, .75f));
        internal static Material Charcoal => Fabric("charcoal velvet", new Color(.13f, .13f, .14f), .2f);
        internal static Material Mink => Fabric("mink velvet", new Color(.32f, .3f, .29f), .22f);
        internal static Material Towel => Fabric("navy towel", new Color(.04f, .05f, .1f), .05f);
        internal static Material WhiteLeather => OfficeKit.Lit("Skydeck white leather", new Color(.78f, .76f, .72f), .45f, 0);
        internal static Material Teak => OfficeKit.Lit("Skydeck teak", new Color(.33f, .2f, .11f), .35f, 0);
        internal static Material Gold => ArchKit.Gold;
        internal static Material GoldLine => OfficeKit.Glow("skydeck gold line", new Color(1f, .7f, .36f) * 2.4f);
        internal static Material SoftGold => OfficeKit.Glow("skydeck soft gold", new Color(1f, .74f, .44f) * 1.1f);
        internal static Material Turquoise => OfficeKit.Glow("skydeck turquoise", new Color(.2f, .95f, .9f) * 1.6f);
        internal static Material Violet => OfficeKit.Glow("skydeck violet", new Color(.55f, .25f, 1f) * 1.6f);
        internal static Material Cyan => OfficeKit.Glow("skydeck cyan", new Color(.25f, .75f, 1f) * 1.6f);
        internal static Material Candle => OfficeKit.Glow("skydeck candle", new Color(1f, .6f, .25f) * 1.8f);
    }
}

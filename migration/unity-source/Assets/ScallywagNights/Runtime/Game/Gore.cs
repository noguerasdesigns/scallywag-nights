// Blood. Every hit on a person sprays droplets out of the entry wound back toward the shooter and, for heavier
// rounds, out of the far side; droplets fly ballistically and leave splats where they land, a heavy hit marks the
// wall behind, and a body bleeds a pool that spreads under it. All of it is pooled and capped, and fades after a
// minute. Toggle in Options (GameState.Gore).
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Game
{
    public class Gore : MonoBehaviour
    {
        static Gore inst;
        static Material drop, splat, pool; static Texture2D[] splatTex; static Mesh quad;
        struct Drop { public Transform t; public Vector3 v; public float until; }
        readonly List<Drop> drops = new List<Drop>();
        readonly Queue<GameObject> marks = new Queue<GameObject>();
        struct Pool { public Transform t; public float start, max, born; public Actor body; }
        readonly List<Pool> pools = new List<Pool>();
        const int MaxDrops = 260, MaxMarks = 160, MaxPools = 24;
        static readonly int Mask = ~(1 << 2 | 1 << 4);

        static Gore I { get { if (!inst) { inst = new GameObject("Gore").AddComponent<Gore>(); Materials(); } return inst; } }

        // A bullet (or blade, or fist) went into a person at `point`, travelling along `dir`.
        public static void Hit(Vector3 point, Vector3 dir, float damage, bool fatal)
        {
            if (!GameState.Gore) return; var g = I; dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            int n = Mathf.Clamp(Mathf.RoundToInt(5 + damage * 0.35f + (fatal ? 8 : 0)), 4, 40);
            for (int i = 0; i < n; i++)   // back-spatter out of the entry wound
                g.Spray(point - dir * 0.04f, -dir * Random.Range(0.6f, 2.2f) + Random.insideUnitSphere * 1.6f + Vector3.up * Random.Range(0.2f, 1.4f), Random.Range(0.012f, 0.03f));
            if (damage >= 14)
            {
                int exit = Mathf.Clamp(Mathf.RoundToInt(damage * 0.4f), 3, 30);
                for (int i = 0; i < exit; i++)   // exit spray, faster and tighter
                    g.Spray(point + dir * 0.18f, dir * Random.Range(2.5f, 6.5f) + Random.insideUnitSphere * 1.2f + Vector3.up * Random.Range(0f, 1f), Random.Range(0.015f, 0.04f));
                // the wall or floor behind takes a splash
                if (Physics.Raycast(point + dir * 0.25f, dir, out var h, 2.8f, Mask, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<Actor>() == null)
                    g.Mark(h.point, h.normal, Mathf.Lerp(0.35f, 0.9f, Mathf.InverseLerp(14, 60, damage)) * Random.Range(0.8f, 1.2f), 0.95f);
            }
            if (fatal || damage >= 40) for (int i = 0; i < 6; i++) g.Spray(point, Random.insideUnitSphere * 1.5f + Vector3.down * 0.5f, Random.Range(0.03f, 0.06f));
        }

        // A body lying here bleeds out: a pool grows under the torso over several seconds.
        public static void Bleed(Actor body, float size = 1f)
        {
            if (!GameState.Gore || body == null) return; var g = I;
            if (g.pools.Count >= MaxPools) { var o = g.pools[0]; if (o.t) Destroy(o.t.gameObject); g.pools.RemoveAt(0); }
            var go = new GameObject("blood pool"); go.AddComponent<MeshFilter>().sharedMesh = quad; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = pool;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.transform.localScale = Vector3.one * 0.05f;
            g.pools.Add(new Pool { t = go.transform, start = Time.time + Random.Range(0.6f, 1.4f), max = Random.Range(1.1f, 1.7f) * size, born = Time.time, body = body });
            go.SetActive(false);
        }

        void Spray(Vector3 at, Vector3 v, float size)
        {
            if (drops.Count >= MaxDrops) { var d0 = drops[0]; if (d0.t) Destroy(d0.t.gameObject); drops.RemoveAt(0); }
            var wa = World.WorldAssets.Instance; var go = new GameObject("blood");
            go.AddComponent<MeshFilter>().sharedMesh = wa && wa.cube ? wa.cube : quad; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = drop; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.position = at; go.transform.localScale = new Vector3(size, size, size * 2.2f); go.transform.rotation = Quaternion.LookRotation(v);
            drops.Add(new Drop { t = go.transform, v = v, until = Time.time + 2.5f });
        }

        void Mark(Vector3 p, Vector3 n, float size, float alpha)
        {
            if (marks.Count >= MaxMarks) { var o = marks.Dequeue(); if (o) Destroy(o); }
            var go = new GameObject("blood splat"); go.AddComponent<MeshFilter>().sharedMesh = quad; var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.sharedMaterial = splat; var mpb = new MaterialPropertyBlock(); mpb.SetTexture("_BaseColorMap", splatTex[Random.Range(0, splatTex.Length)]); mpb.SetColor("_BaseColor", new Color(1, 1, 1, alpha)); mr.SetPropertyBlock(mpb);
            go.transform.position = p + n * (0.006f + marks.Count % 7 * 0.0012f);   // stagger to avoid z-fighting between splats
            go.transform.rotation = Quaternion.LookRotation(-n) * Quaternion.Euler(0, 0, Random.Range(0, 360f));
            go.transform.localScale = Vector3.one * size; marks.Enqueue(go); Destroy(go, 75);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i]; if (!d.t) { drops.RemoveAt(i); continue; }
                var step = d.v * dt; d.v += Physics.gravity * dt; d.v *= 1f - 0.4f * dt;
                if (Physics.Raycast(d.t.position, step.normalized, out var h, step.magnitude + 0.01f, Mask, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<Actor>() == null)
                {
                    if (Random.value < 0.55f) Mark(h.point, h.normal, Random.Range(0.06f, 0.22f) * (d.t.localScale.x / 0.025f), Random.Range(0.7f, 1f));
                    Destroy(d.t.gameObject); drops.RemoveAt(i); continue;
                }
                if (Time.time > d.until) { Destroy(d.t.gameObject); drops.RemoveAt(i); continue; }
                d.t.position += step; if (d.v.sqrMagnitude > 0.01f) d.t.rotation = Quaternion.LookRotation(d.v); drops[i] = d;
            }
            for (int i = pools.Count - 1; i >= 0; i--)
            {
                var p = pools[i]; if (!p.t) { pools.RemoveAt(i); continue; }
                if (Time.time - p.born > 80 || p.body == null) { Destroy(p.t.gameObject); pools.RemoveAt(i); continue; }
                if (Time.time < p.start) continue;
                // follow the torso while the body settles, on whatever ground is under it
                var rd = p.body.GetComponent<Ragdoll>(); var c = rd && rd.Torso ? rd.Torso.worldCenterOfMass : p.body.transform.position + Vector3.up * 0.3f;
                float k = Mathf.Clamp01((Time.time - p.start) / 9f); k = 1 - (1 - k) * (1 - k);
                if (k < 0.999f || !p.t.gameObject.activeSelf)
                {
                    if (Physics.Raycast(c + Vector3.up * 0.4f, Vector3.down, out var g, 3f, Mask, QueryTriggerInteraction.Ignore))
                    { p.t.gameObject.SetActive(true); p.t.position = g.point + g.normal * 0.004f; p.t.rotation = Quaternion.LookRotation(-g.normal) * Quaternion.Euler(0, 0, (p.born * 97) % 360); }
                    p.t.localScale = Vector3.one * Mathf.Max(0.05f, p.max * k);
                }
            }
        }

        static void Materials()
        {
            if (drop) return;
            var lit = Shader.Find("HDRP/Lit"); var wa = World.WorldAssets.Instance;
            drop = lit ? new Material(lit) : new Material(Shader.Find("Standard")); drop.SetColor("_BaseColor", new Color(0.32f, 0.01f, 0.012f)); drop.color = new Color(0.32f, 0.01f, 0.012f); drop.SetFloat("_Smoothness", 0.85f);
            quad = new Mesh { name = "gore quad" };
            quad.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };   // both faces quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; quad.RecalculateBounds(); quad.RecalculateTangents();
            // transparent decals: same base the graffiti uses (a transparent HDRP/Lit), with a procedural splat texture
            var basis = wa != null && wa.storeGlass ? wa.storeGlass : null;
            splat = basis ? new Material(basis) : new Material(lit); splat.SetColor("_BaseColor", Color.white); splat.SetFloat("_Smoothness", 0.75f); splat.SetFloat("_Metallic", 0);
            splatTex = new Texture2D[4]; for (int i = 0; i < splatTex.Length; i++) splatTex[i] = SplatTexture(1000 + i * 31, false);
            splat.SetTexture("_BaseColorMap", splatTex[0]);
            pool = new Material(splat); pool.SetTexture("_BaseColorMap", SplatTexture(7, true)); pool.SetFloat("_Smoothness", 0.92f);
        }

        // A splat: a dark wet blob with satellite droplets and streaks (or, for a pool, one smooth-edged puddle).
        static Texture2D SplatTexture(int seed, bool puddle)
        {
            const int S = 128; var rnd = new System.Random(seed); var a = new float[S * S];
            void Blob(float cx, float cy, float r, float strength)
            {
                int x0 = Mathf.Max(0, (int)(cx - r - 2)), x1 = Mathf.Min(S - 1, (int)(cx + r + 2)), y0 = Mathf.Max(0, (int)(cy - r - 2)), y1 = Mathf.Min(S - 1, (int)(cy + r + 2));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r; if (d < 1) a[y * S + x] = Mathf.Max(a[y * S + x], strength * Mathf.Clamp01((1 - d) * 4)); }
            }
            if (puddle)
            {
                for (int i = 0; i < 9; i++) { float ang = (float)rnd.NextDouble() * 6.28f, d = (float)rnd.NextDouble() * 18; Blob(64 + Mathf.Cos(ang) * d, 64 + Mathf.Sin(ang) * d, 26 + (float)rnd.NextDouble() * 16, 1); }
            }
            else
            {
                Blob(64, 64, 22 + (float)rnd.NextDouble() * 10, 1);
                for (int i = 0; i < 14; i++) { float ang = (float)rnd.NextDouble() * 6.28f, d = 20 + (float)rnd.NextDouble() * 34; Blob(64 + Mathf.Cos(ang) * d, 64 + Mathf.Sin(ang) * d, 2 + (float)rnd.NextDouble() * 7, 1); }
                for (int s = 0; s < 6; s++) { float ang = (float)rnd.NextDouble() * 6.28f; float len = 20 + (float)rnd.NextDouble() * 30; for (float d = 18; d < 18 + len; d += 1.5f) Blob(64 + Mathf.Cos(ang) * d, 64 + Mathf.Sin(ang) * d, Mathf.Lerp(5, 1.2f, (d - 18) / len), 1); }
            }
            var px = new Color[S * S];
            for (int i = 0; i < px.Length; i++)
            {
                float v = a[i]; float edge = Mathf.Clamp01(v * 1.4f);
                var col = Color.Lerp(new Color(0.42f, 0.02f, 0.02f), new Color(0.16f, 0.005f, 0.008f), v);   // darker where it is thick
                px[i] = new Color(col.r, col.g, col.b, edge * 0.96f);
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = puddle ? "blood pool" : "blood splat" };
            tex.SetPixels(px); tex.Apply(true); return tex;
        }
    }
}

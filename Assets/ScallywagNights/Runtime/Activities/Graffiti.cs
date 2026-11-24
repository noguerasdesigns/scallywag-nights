using System.Collections.Generic;
// Graffiti (§6 The Artist, §19): face a wall, hold E to spray the signature "VIBES". Every tag must be at least
// 15 m from the last ones; tags stay on the city (saved) and count toward 100. Tagging in sight of people adds
// police heat (vandalism).
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.World;

namespace ScallywagNights.Activities
{
    public class Graffiti : MonoBehaviour
    {
        public static Graffiti Instance { get; private set; }
        public static float TestHoldUntil;   // test hook: hold E until this time
        float spray; Material[] paints; readonly System.Collections.Generic.List<GameObject> shown = new System.Collections.Generic.List<GameObject>();
        int drawn; AudioSource hiss;
        void Awake() { Instance = this; }

        void Start()
        {
            Color[] cols = { new Color(1f, 0.2f, 0.85f), new Color(0f, 0.95f, 1f), new Color(1f, 0.85f, 0.1f), new Color(0.3f, 1f, 0.4f) };
            paints = new Material[cols.Length];
            for (int i = 0; i < cols.Length; i++)
            {
                var px = Tag(cols[i]);
                var wa = WorldAssets.Instance; var m = new Material(wa != null && wa.storeGlass ? wa.storeGlass : new Material(Shader.Find("HDRP/Lit")));
                m.SetTexture("_BaseColorMap", px); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.35f); m.SetFloat("_Metallic", 0);
                paints[i] = m;
            }
            hiss = gameObject.AddComponent<AudioSource>(); hiss.clip = Sfx.Shot(4f, 0.6f); hiss.loop = true; hiss.volume = 0.15f;
        }

        // The tag artwork: VIBES in bold letters with an outline and drips, on a transparent background.
        static Texture2D Tag(Color c)
        {
            const int W = 256, H = 96; var px = new Color[W * H];
            var fill = new Color[W * H]; PixelFont.Draw(fill, W, H, "VIBES", 18, 20, 7, c);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x; if (fill[i].a > 0) { px[i] = c; continue; }
                bool edge = false; for (int dy = -3; dy <= 3 && !edge; dy++) for (int dx = -3; dx <= 3; dx++) { int X = x + dx, Y = y + dy; if (X >= 0 && Y >= 0 && X < W && Y < H && fill[Y * W + X].a > 0) { edge = true; break; } }
                px[i] = edge ? new Color(0.02f, 0.02f, 0.02f, 1) : new Color(0, 0, 0, 0);
            }
            var r = new System.Random(c.GetHashCode());
            for (int k = 0; k < 14; k++) { int x = 25 + r.Next(206), len = 6 + r.Next(16), y0 = 20; for (int y = y0; y > y0 - len && y > 0; y--) px[y * W + x] = c; }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; t.SetPixels(px); t.Apply(); return t;
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return; var pc = gb.Player;
            Redraw(pc.transform.position);
            // Only The Artist carries the paint (his campaign, or free roam as him).
            bool artist = gb.CharacterId == "artist" || GameState.Campaign == "artist";
            if (!artist || pc.InputLocked || pc.Flying || Story.Dialogue.Active) { spray = 0; hiss.Stop(); if (GameState.Prompt.StartsWith("Hold E · Tag") || GameState.Prompt.StartsWith("Already tagged")) GameState.Prompt = ""; return; }
            var cam = Camera.main; if (cam == null) return;
            var origin = pc.transform.position + Vector3.up * 1.4f; var dir = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            if (!Physics.Raycast(origin, dir, out var hit, 2.6f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.normal.y) > 0.3f || hit.collider.GetComponentInParent<Actor>() != null) { if (GameState.Prompt.StartsWith("Hold E · Tag") || GameState.Prompt.StartsWith("Already tagged")) GameState.Prompt = ""; spray = 0; hiss.Stop(); return; }
            foreach (var t in GameState.Tags) if ((new Vector3(t.x, t.y, t.z) - hit.point).sqrMagnitude < 15 * 15) { GameState.Prompt = "Already tagged nearby"; return; }
            if (string.IsNullOrEmpty(GameState.Prompt) || GameState.Prompt.StartsWith("Hold E") || GameState.Prompt.StartsWith("Already")) GameState.Prompt = $"Hold E · Tag VIBES  ({GameState.Tags.Count}/100)";
            if (GameInput.Interact.IsPressed() || Time.time < TestHoldUntil)
            {
                spray += Time.deltaTime; if (!hiss.isPlaying) hiss.Play();
                // the can in a raised hand, paint mist hitting the wall, the letters coming up as it goes on
                var nozzle = PlayerActions.Spray(hit.point, hit.normal);
                Mist(nozzle, hit.point + Vector3.up * Random.Range(-.3f, .3f) + Vector3.Cross(hit.normal, Vector3.up) * Random.Range(-1.1f, 1.1f));
                Preview(hit.point, hit.normal, spray / 1.6f);
                if (spray >= 1.6f)
                {
                    spray = 0; hiss.Stop(); Preview(Vector3.zero, Vector3.up, 0);
                    GameState.Tags.Add(new TagData { x = hit.point.x, y = hit.point.y, z = hit.point.z, nx = hit.normal.x, ny = hit.normal.y, nz = hit.normal.z });
                    int n = GameState.Tags.Count; GameState.ShowBanner(n >= 100 ? "100 / 100 · VIBES ALL OVER NEW MIAMI" : $"VIBES  {n}/100", 2.5f); Sfx.Ui(1400);
                    // vandalism draws police heat if anyone is watching
                    foreach (var a in Actor.All) if (!a.isPlayer && !a.dead && (a.transform.position - hit.point).sqrMagnitude < 25 * 25) { Police.Heat = Mathf.Min(5.99f, Police.Heat + 0.55f); break; }
                }
            }
            else { spray = 0; hiss.Stop(); Preview(Vector3.zero, Vector3.up, 0); }
        }

        GameObject wip; MaterialPropertyBlock wipBlock; readonly List<(Transform t, Vector3 v, float until)> mist = new List<(Transform, Vector3, float)>();
        // The tag being painted: same artwork, fading in with the spraying (hidden when k <= 0).
        void Preview(Vector3 at, Vector3 n, float k)
        {
            if (k <= 0) { if (wip) wip.SetActive(false); return; }
            if (!wip) { wip = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(wip.GetComponent<Collider>()); wip.layer = 2; wip.name = "Tag in progress"; wipBlock = new MaterialPropertyBlock(); wip.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            wip.SetActive(true); var r = wip.GetComponent<Renderer>(); r.sharedMaterial = paints[GameState.Tags.Count % paints.Length];
            wipBlock.SetColor("_BaseColor", new Color(1, 1, 1, Mathf.Clamp01(k))); r.SetPropertyBlock(wipBlock);
            wip.transform.SetPositionAndRotation(at + n * 0.045f, Quaternion.LookRotation(-n) * Quaternion.Euler(0, 0, (GameState.Tags.Count * 37 % 15) - 7)); wip.transform.localScale = new Vector3(2.6f * Mathf.Lerp(.55f, 1f, k), 1f * Mathf.Lerp(.7f, 1f, k), 1);
        }
        void Mist(Vector3 from, Vector3 to)
        {
            if (mist.Count < 60)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); g.layer = 2; g.transform.position = from; g.transform.localScale = Vector3.one * .03f;
                var r = g.GetComponent<Renderer>(); r.sharedMaterial = paints[GameState.Tags.Count % paints.Length]; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mist.Add((g.transform, (to - from) / .18f, Time.time + .18f));
            }
            for (int i = mist.Count - 1; i >= 0; i--)
            {
                var m = mist[i]; if (!m.t || Time.time > m.until) { if (m.t) Destroy(m.t.gameObject); mist.RemoveAt(i); continue; }
                m.t.position += m.v * Time.deltaTime; m.t.localScale *= 1f + Time.deltaTime * 6f;
            }
        }

        // Tags within 150 m are drawn as decals on the walls.
        void Redraw(Vector3 p)
        {
            if (paints == null) return;
            if (drawn != GameState.Tags.Count || Time.frameCount % 60 == 0)
            {
                foreach (var g in shown) if (g) Destroy(g); shown.Clear();
                for (int i = 0; i < GameState.Tags.Count; i++)
                {
                    var t = GameState.Tags[i]; var at = new Vector3(t.x, t.y, t.z); if ((at - p).sqrMagnitude > 150 * 150) continue;
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "VIBES tag"; q.layer = 2;
                    var n = new Vector3(t.nx, t.ny, t.nz); q.transform.SetPositionAndRotation(at + n * 0.04f, Quaternion.LookRotation(-n) * Quaternion.Euler(0, 0, (i * 37 % 15) - 7));
                    q.transform.localScale = new Vector3(2.6f, 1f, 1); q.GetComponent<Renderer>().sharedMaterial = paints[i % paints.Length]; q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    shown.Add(q);
                }
                drawn = GameState.Tags.Count;
            }
        }
    }
}

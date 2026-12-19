// Neutral ground. Inside a safe haven no one can be hurt and no weapon fires: guns, blades, frags and rockets are
// all held, bots won't fight there, and blasts from outside stop at the line.
//   The Sovereign       a black-and-gold Art Deco hotel on Brickell, built over an existing tower's podium: bronze
//                       canopy on two columns, gilt lettering, warm uplights, a doorman at each side of the door.
//   Scallywag Towers    the whole tower site, the Skydeck included, at every height.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    public sealed class SafeHavens : MonoBehaviour
    {
        public sealed class Zone { public string name; public Vector2 centre; public float radius; public Bounds? box; }
        static readonly List<Zone> zones = new List<Zone>();
        public static IReadOnlyList<Zone> Zones => zones;

        // The hotel: the north face of the podium of tower w300463901 (Brickell), measured from the city's ground-floor walls.
        public const string HotelName = "THE SOVEREIGN";
        static readonly Vector2 HotelDoor = new Vector2(3026.1f, -201.65f), HotelAlong = new Vector2(-.971f, .237f), HotelOut = new Vector2(.237f, .971f);
        static readonly Vector2 HotelCentre = new Vector2(3021.1f, -225.4f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => zones.Clear();

        public static bool Contains(Vector3 p) => Find(p) != null;
        public static Zone Find(Vector3 p)
        {
            foreach (var z in zones)
            {
                if (z.box.HasValue) { var b = z.box.Value; if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z) return z; continue; }
                if ((new Vector2(p.x, p.z) - z.centre).sqrMagnitude < z.radius * z.radius) return z;
            }
            return null;
        }
        // A fight across the line: either end inside a haven.
        public static bool Blocks(Vector3 a, Vector3 b) => zones.Count > 0 && (Contains(a) || Contains(b));

        System.Collections.IEnumerator Start()
        {
            zones.Clear();
            zones.Add(new Zone { name = "The Sovereign", centre = HotelCentre, radius = 62 });
            BuildHotel();
            // Scallywag Towers: the estate (podium, forecourt, porte-cochere), both towers and the Skydeck, at every height
            zones.Add(new Zone { name = "Scallywag Towers", box = new Bounds(new Vector3(3122, 300, 548), new Vector3(156, 800, 84)) });
            yield break;
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player) return;
            var z = Find(gb.Player.transform.position);
            if (z != null) { if (string.IsNullOrEmpty(GameState.Prompt) || GameState.Prompt.StartsWith("SAFE HAVEN")) GameState.Prompt = $"SAFE HAVEN · {z.name} · weapons stay holstered here"; }
            else if (GameState.Prompt.StartsWith("SAFE HAVEN")) GameState.Prompt = "";
        }

        // ---------- The Sovereign ----------
        static Material Lit(Color c, float smooth, float metal)
        {
            var m = new Material(Shader.Find("HDRP/Lit")) { name = "Sovereign" }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); return m;
        }
        static Material Unlit(Color hdr)
        {
            var wa = WorldAssets.Instance; var m = wa && wa.neonCyan ? new Material(wa.neonCyan) : new Material(Shader.Find("HDRP/Unlit"));
            m.name = "Sovereign glow"; m.SetColor("_UnlitColor", hdr); return m;
        }
        Transform Part(PrimitiveType t, Material m, Vector3 at, Vector3 size, Quaternion rot, bool solid = false)
        {
            var g = GameObject.CreatePrimitive(t); if (!solid) Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(at, rot); g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m; return g.transform;
        }

        void BuildHotel()
        {
            var door = new Vector3(HotelDoor.x, 0, HotelDoor.y); var along = new Vector3(HotelAlong.x, 0, HotelAlong.y); var outv = new Vector3(HotelOut.x, 0, HotelOut.y);
            var face = Quaternion.LookRotation(outv);
            var bronze = Lit(new Color(.28f, .19f, .11f), .7f, .9f); var gold = Lit(new Color(.83f, .66f, .36f), .82f, 1f);
            var stone = Lit(new Color(.03f, .03f, .035f), .88f, 0f); var ivory = Lit(new Color(.86f, .83f, .76f), .6f, 0f);
            var champagne = Unlit(new Color(1f, .8f, .5f) * 1.1f);
            float ground = Physics.Raycast(door + outv * 4 + Vector3.up * 20, Vector3.down, out var hit, 40, ~(1 << 2), QueryTriggerInteraction.Ignore) ? hit.point.y : 0.15f;
            var baseAt = door + Vector3.up * ground;
            // black stone portal surround and steps
            Part(PrimitiveType.Cube, stone, baseAt + outv * .25f + Vector3.up * 3.4f, new Vector3(27.4f, 6.8f, .5f), face);   // clads the whole hotel frontage
            Part(PrimitiveType.Cube, gold, baseAt + outv * .52f + Vector3.up * 6.55f, new Vector3(27.6f, .18f, .08f), face);
            for (int s = 0; s < 3; s++) Part(PrimitiveType.Cube, ivory, baseAt + outv * (1.2f + s * .45f) + Vector3.up * (.08f - s * .06f), new Vector3(9f + s * .6f, .16f, .45f), face, true);
            // the doorway: smoked glass with a gold frame, warm light inside
            Part(PrimitiveType.Cube, Lit(new Color(.05f, .04f, .03f, 1), .95f, .2f), baseAt + outv * .55f + Vector3.up * 1.9f, new Vector3(4.2f, 3.8f, .06f), face);
            Part(PrimitiveType.Cube, Unlit(new Color(1f, .72f, .42f) * .45f), baseAt + outv * .52f + Vector3.up * 1.9f, new Vector3(4.0f, 3.6f, .04f), face);
            foreach (var x in new[] { -2.15f, 2.15f }) Part(PrimitiveType.Cube, gold, baseAt + along * x + outv * .6f + Vector3.up * 1.95f, new Vector3(.12f, 3.9f, .12f), face);
            Part(PrimitiveType.Cube, gold, baseAt + outv * .6f + Vector3.up * 3.9f, new Vector3(4.42f, .12f, .12f), face);
            // canopy: bronze slab on two fluted columns, gold fascia, a champagne light line underneath
            var canopyAt = baseAt + outv * 4.2f + Vector3.up * 4.5f;
            Part(PrimitiveType.Cube, bronze, canopyAt, new Vector3(10f, .35f, 7.6f), face);
            Part(PrimitiveType.Cube, gold, canopyAt + outv * 3.82f, new Vector3(10.1f, .45f, .06f), face);
            Part(PrimitiveType.Cube, champagne, canopyAt - Vector3.up * .19f, new Vector3(8.8f, .03f, 6.4f), face);
            foreach (var x in new[] { -4.4f, 4.4f })
            {
                var col = baseAt + along * x + outv * 7.6f;
                Part(PrimitiveType.Cylinder, stone, col + Vector3.up * 2.2f, new Vector3(.55f, 2.2f, .55f), Quaternion.identity, true);
                Part(PrimitiveType.Cylinder, gold, col + Vector3.up * .15f, new Vector3(.75f, .15f, .75f), Quaternion.identity);
                Part(PrimitiveType.Cylinder, gold, col + Vector3.up * 4.25f, new Vector3(.75f, .1f, .75f), Quaternion.identity);
                for (int f = 0; f < 6; f++) { var a = Quaternion.Euler(0, f * 60, 0) * Vector3.forward * .28f; Part(PrimitiveType.Cube, gold, col + a + Vector3.up * 2.2f, new Vector3(.035f, 3.9f, .035f), Quaternion.LookRotation(a)); }
                var lamp = new GameObject("Uplight"); lamp.transform.SetParent(transform, false); lamp.transform.position = col + outv * .6f + Vector3.up * .4f;
                var l = lamp.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 40; l.range = 30; l.intensity = 2200; l.color = new Color(1f, .78f, .5f);
                lamp.transform.rotation = Quaternion.LookRotation(Vector3.up * 3 - outv); lamp.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            }
            // gilt lettering above the canopy, and a crest
            var sign = Lettering.Build(HotelName, 1.05f, gold, Unlit(new Color(1f, .82f, .52f) * 2.2f));
            sign.SetParent(transform, false); sign.SetPositionAndRotation(baseAt + outv * .56f + Vector3.up * 5.55f, face);
            var crest = Part(PrimitiveType.Cube, gold, baseAt + outv * .54f + Vector3.up * 7.6f, new Vector3(1.1f, 1.1f, .08f), face * Quaternion.Euler(0, 0, 45));
            Part(PrimitiveType.Cube, stone, crest.position + outv * .03f, new Vector3(.75f, .75f, .08f), crest.rotation);
            // warm wash under the canopy
            var wash = new GameObject("Canopy light"); wash.transform.SetParent(transform, false); wash.transform.position = canopyAt - Vector3.up * .6f;
            var w = wash.AddComponent<Light>(); w.type = LightType.Point; w.range = 14; w.intensity = 1200; w.color = new Color(1f, .8f, .55f); wash.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            // doormen in black suits (the catalog's security staff, if any; otherwise any civilian)
            var cast = Characters.CharacterCatalog.Instance;
            if (cast)
            {
                string id = null; foreach (var c in cast.characters) if (c != null && c.prefab && (c.id.Contains("security") || c.id.Contains("guard") || c.id.Contains("bouncer"))) { id = c.id; break; }
                if (id == null) foreach (var c in cast.characters) if (c != null && c.prefab && c.faction == Factions.Civilian) { id = c.id; break; }
                if (id != null) foreach (var x in new[] { -2.9f, 2.9f })
                {
                    var at = baseAt + along * x + outv * 1.4f; var go = cast.Spawn(id, at, face, transform); if (go) go.name = "Sovereign doorman";
                }
            }
        }
    }

    // Gilt (or any) lettering from the built-in font, as a mesh: bevel-free but crisp, lit by a glow layer behind it.
    public static class Lettering
    {
        static Font font; static Texture2D atlas;
        public static Transform Build(string text, float height, Material face, Material glow)
        {
            if (!font)
            {   // a private font instance: nothing else draws with it, so its atlas is never reshuffled under the signs
                var have = new HashSet<string>(Font.GetOSInstalledFontNames());
                foreach (var n in new[] { "Helvetica Neue", "Arial", "Avenir Next" }) if (have.Contains(n)) { font = Font.CreateDynamicFontFromOSFont(n, 96); break; }
                if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var all = new System.Text.StringBuilder(); for (char c = ' '; c <= '~'; c++) all.Append(c); all.Append("·×°’—éñ");
                font.RequestCharactersInTexture(all.ToString(), 96, FontStyle.Bold);
            }
            font.RequestCharactersInTexture(text, 96, FontStyle.Bold);
            atlas = null;   // each sign keeps its own copy: the shared font texture may have been rebuilt since: take a fresh copy with these glyphs
            {   // the font texture is Alpha8; copy it into a colour texture HDRP can cut out with
                var src = font.material.mainTexture as Texture2D;
                var rt = RenderTexture.GetTemporary(src.width, src.height, 0); Graphics.Blit(src, rt);
                var prev = RenderTexture.active; RenderTexture.active = rt;
                atlas = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false); atlas.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                var px = atlas.GetPixels(); for (int i = 0; i < px.Length; i++) { float a = Mathf.Max(px[i].a, px[i].r); px[i] = new Color(1, 1, 1, a); }
                atlas.SetPixels(px); atlas.Apply(); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            }
            var pts = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>(); float cursor = 0, top = 0;
            foreach (var ch in text)
            {
                if (!font.GetCharacterInfo(ch, out var g, 96, FontStyle.Bold)) continue;
                int s = pts.Count;
                pts.Add(new Vector3(cursor + g.minX, g.minY)); pts.Add(new Vector3(cursor + g.minX, g.maxY)); pts.Add(new Vector3(cursor + g.maxX, g.maxY)); pts.Add(new Vector3(cursor + g.maxX, g.minY));
                uv.Add(g.uvBottomLeft); uv.Add(g.uvTopLeft); uv.Add(g.uvTopRight); uv.Add(g.uvBottomRight);
                idx.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 }); cursor += g.advance + 14; top = Mathf.Max(top, g.maxY);
            }
            float k = height / Mathf.Max(1, top), w = (cursor - 14) * k;
            for (int i = 0; i < pts.Count; i++) pts[i] = new Vector3(-(pts[i].x * k - w / 2), pts[i].y * k - height / 2, 0);   // facing -Z of the parent's look direction: mirrored so it reads from outside
            var mesh = new Mesh { name = "Lettering " + text }; mesh.SetVertices(pts); mesh.SetUVs(0, uv); mesh.SetTriangles(idx, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var root = new GameObject("Lettering · " + text).transform;
            Material Cut(Material m, float z)
            {
                var c = new Material(m); c.name = m.name + " lettering";
                if (c.HasProperty("_BaseColorMap")) c.SetTexture("_BaseColorMap", atlas); if (c.HasProperty("_UnlitColorMap")) c.SetTexture("_UnlitColorMap", atlas);
                // the glyph UVs address the atlas directly: drop any tiling or planar mapping the source material carries
                foreach (var tp in new[] { "_BaseColorMap", "_UnlitColorMap", "_MaskMap", "_NormalMap", "_EmissiveColorMap" }) if (c.HasProperty(tp)) { c.SetTextureScale(tp, Vector2.one); c.SetTextureOffset(tp, Vector2.zero); }
                if (c.HasProperty("_UVBase")) c.SetFloat("_UVBase", 0); c.DisableKeyword("_MAPPING_PLANAR"); c.DisableKeyword("_MAPPING_TRIPLANAR");
                if (c.HasProperty("_MaskMap")) c.SetTexture("_MaskMap", null); if (c.HasProperty("_NormalMap")) c.SetTexture("_NormalMap", null);
                c.SetFloat("_AlphaCutoffEnable", 1); c.SetFloat("_AlphaCutoff", .4f); c.EnableKeyword("_ALPHATEST_ON"); c.SetFloat("_DoubleSidedEnable", 1);
                try { UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(c); } catch { }
                return c;
            }
            void Layer(Material m, float z, float scale)
            {
                var g = new GameObject("Letters"); g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(0, 0, z); g.transform.localScale = new Vector3(scale, scale, 1);
                g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Cut(m, z); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (glow) Layer(glow, -.005f, 1.04f);
            Layer(face, .02f, 1f);
            root.gameObject.AddComponent<Settle>().Init(text, mesh);
            return root;
        }

        internal static string Dump(string path)
        {
            Build("SW", 1, new Material(Shader.Find("HDRP/Unlit")), null);
            var t = Copy(); System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            font.GetCharacterInfo('S', out var g, 96, FontStyle.Bold); var src = font.material.mainTexture;
            return $"font {font.name} tex {src.width}x{src.height} readable {src.isReadable} S uv BL {g.uvBottomLeft} TR {g.uvTopRight} flipped {g.uvBottomLeft.y > g.uvTopLeft.y} metalTop {SystemInfo.graphicsUVStartsAtTop}";
        }

        // Copies the font atlas into a colour texture HDRP can cut out with.
        static Texture2D Copy()
        {
            var src = font.material.mainTexture as Texture2D;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0); Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, true); t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            var px = t.GetPixels(); for (int i = 0; i < px.Length; i++) { float a = Mathf.Max(px[i].a, px[i].r); px[i] = new Color(1, 1, 1, a); }
            t.SetPixels(px); t.Apply(true); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        // Glyphs added to the font this frame reach its GPU texture only later, so a copy taken at once can hold stale
        // glyphs. Two frames on, each sign re-reads its glyph rectangles and takes a fresh copy; if the font texture is
        // rebuilt in between (other text at other sizes), it starts over.
        sealed class Settle : MonoBehaviour
        {
            string text; Mesh mesh; int wait = 2; int tries;
            internal void Init(string t, Mesh m) { text = t; mesh = m; Font.textureRebuilt += Rebuilt; }
            void Rebuilt(Font f) { if (f == font) wait = 2; }
            void OnDestroy() { Font.textureRebuilt -= Rebuilt; }
            void LateUpdate()
            {
                if (wait == 2) font.RequestCharactersInTexture(text, 96, FontStyle.Bold);
                if (--wait > 0) return;
                var uv = new List<Vector2>();
                foreach (var ch in text) { if (!font.GetCharacterInfo(ch, out var g, 96, FontStyle.Bold)) continue; uv.Add(g.uvBottomLeft); uv.Add(g.uvTopLeft); uv.Add(g.uvTopRight); uv.Add(g.uvBottomRight); }
                if (uv.Count == mesh.vertexCount) mesh.SetUVs(0, uv);
                var t = Copy();
                foreach (var r in GetComponentsInChildren<Renderer>())
                {
                    var m = r.sharedMaterial;
                    if (m.HasProperty("_BaseColorMap")) m.SetTexture("_BaseColorMap", t); if (m.HasProperty("_UnlitColorMap")) m.SetTexture("_UnlitColorMap", t);
                }
                if (wait <= 0 || ++tries > 4) { Font.textureRebuilt -= Rebuilt; enabled = false; }
            }
        }
    }
}

// Scallywag Tattoo Co.: Tower 1, floor 3. Thai Ky's shop, over the east wing of the podium.
// Plan (podium metres, floor at SF = 11.2 m, ceiling 16.2 m):
//   Gallery      x 15.6..19.85, z -11.45..-2.5: the floor-3 landing of the scenic elevator, cantilevered over the
//                grand lobby, in front of the shop's glass storefront, red neon signage and the logo in lightboxes and sliding glass doors.
//   Shop         x 20.2..31.65, z -22.65..22.65: dark brick and walnut, ebonised plank floor, black steel beams and
//                ducts, industrial pendants.
//     Reception and waiting lounge  z -11.6..-2: the counter under the Scallywag Tattoo Co. sign painted on the brick, Chesterfields on a red rug,
//                framed flash to browse.
//     The floor  z -2..15.6: twelve stations (six along the glass, six along the east wall), a flash counter
//                down the aisle, flash on the walls and a koi mural.
//     Scallywag Operations  z 16.6..22.65: Thai Ky's glass office at the back (desk, gold S, monitors, safe).
//     Members' room  z -22.65..-11.6: the VIP room for Scallywags, behind a glass door.
// The life of the place (artists, clients, Thai Ky, the player's own tattoo) is TattooShopLife.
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
        internal const float SF = FL + 10;                       // shop floor (floor 3)
        const float SX0 = 20.2f, SX1 = 31.65f, SZ0 = -22.65f, SZ1 = 22.65f, ZV = -11.6f, ZO = 16.6f, ZDoor = -6.5f;
        internal static readonly float[] StationZ = { -.5f, 2.5f, 5.5f, 8.5f, 11.5f, 14.5f };
        Transform shop;
        internal TattooShopLife ShopLife { get; private set; }
        public bool ShopReady { get; private set; }
        internal Vector3 ShopWorld(Vector3 local) => root ? root.TransformPoint(local) : Origin + local;
        internal Vector3 ShopSpawn => ShopWorld(new Vector3(18.4f, SF + .1f, -5.2f));
        internal const float ShopSpawnYaw = 90;
        /// <summary>True while (world) is inside the shop or on its gallery.</summary>
        public static bool InShop(Vector3 world)
        {
            var l = world - Origin; return l.y > SF - 1 && l.y < CEIL && l.x > 15.5f && l.x < SX1 && l.z > SZ0 && l.z < SZ1;
        }

        struct StationSpec { public Vector3 at; public float yaw; public bool vip; }
        readonly List<StationSpec> stationSpecs = new();

        void BuildTattooShop()
        {
            shop = new GameObject("Scallywag Tattoo Co.").transform; shop.SetParent(lobby, false);
            ShopShell(); ShopServices(); ShopGallery(); ShopFront(); ShopReception(); ShopFloor(); ShopOffice(); ShopMembersRoom(); ShopLights(); ShopLook();
            var keep = new HashSet<Transform>();
            foreach (var d in shop.GetComponentsInChildren<ShopDoor>()) keep.Add(d.transform);
            O.Combine(shop, t => { for (var x = t; x && x != shop; x = x.parent) if (keep.Contains(x) || x.name.StartsWith("Lettering")) return true; return false; });
            ShopLife = shop.gameObject.AddComponent<TattooShopLife>();
        }

        // ---------- materials ----------
        static Material brick, flashPaper, koiMural, neonRed, neonHalo;
        static Material Brick => brick ? brick : brick = O.Lit("Shop brick", Color.white, .18f, 0, BrickTex(), new Vector2(1.29f, .6f), null, BrickNormal(), .9f);
        static Material RedRug(float w, float d)
        {
            var m = O.Lit($"Shop rug {w:0.#}x{d:0.#}", Color.white, .05f, 0, RugTex(), new Vector2(w, d));
            m.SetTextureOffset("_BaseColorMap", new Vector2(.5f, .5f)); return m;   // box UVs are centred on the rug
        }
        static Material NeonRed => neonRed ? neonRed : neonRed = K.Glow("tattoo neon", new Color(1f, .06f, .05f) * 9f);
        static Material NeonHalo => neonHalo ? neonHalo : neonHalo = K.Glow("tattoo neon halo", new Color(1f, .1f, .06f) * 2.2f);
        internal static Material FlashCell(int cell)
        {   // one design from the flash atlas, on aged paper
            var key = "Flash " + cell; var m = O.Lit(key, Color.white, .25f, 0, FlashSheet());
            int col = cell % 4, row = cell / 4; m.SetTextureScale("_BaseColorMap", new Vector2(.25f, 1 / 3f)); m.SetTextureOffset("_BaseColorMap", new Vector2(col * .25f, 1 - (row + 1) / 3f));
            return m;
        }
        internal static readonly string[] FlashNames = { "Swallow & rose", "Black panther", "Koi in the waves", "Moon compass", "Blackwork tribal", "Miami script", "Hibiscus lady", "Chrome eye", "Clockwork heart", "Circuit band", "Palm sunset", "Shark in the waves" };

        static readonly Dictionary<string, Texture2D> shopTex = new();
        static Texture2D Make(string key, int w, int h, System.Func<float, float, Color> f, bool linear = false)
        {
            if (shopTex.TryGetValue(key, out var t) && t) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = key, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x / (float)w, y / (float)h);
            t.SetPixels(px); t.Apply(true, false); return shopTex[key] = t;
        }
        static float Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return (h & 0xffff) / 65535f; } }
        // running-bond brick, 6 courses x 6 bricks over 1.29 x .6 m, dark and sooty
        static void BrickAt(float u, float v, out int bx, out int by, out float edge)
        {
            float cy = v * 8; by = Mathf.FloorToInt(cy); float fy = cy - by;
            float cx = u * 6 + (by % 2) * .5f; bx = Mathf.FloorToInt(cx); float fx = cx - bx;
            float mx = Mathf.Min(fx, 1 - fx) * 215f / 1, my = Mathf.Min(fy, 1 - fy) * 75f;   // mm to the joint
            edge = Mathf.Min(mx, my);
        }
        static Texture2D BrickTex() => Make("shop brick", 1024, 512, (u, v) =>
        {
            BrickAt(u, v, out int bx, out int by, out float e);
            float n = Mathf.PerlinNoise(u * 40, v * 30) * .5f + Mathf.PerlinNoise(u * 160, v * 120) * .5f;
            if (e < 5) { float g = .09f + n * .05f; return new Color(g, g * .95f, g * .9f); }   // mortar
            float k = Hash(((bx % 6) + 6) % 6 + by * 7, by); var baseC = Color.Lerp(new Color(.24f, .085f, .05f), new Color(.13f, .055f, .04f), k);
            if (Hash(((bx % 6) + 6) % 6 + 3, by + 11) > .82f) baseC = new Color(.07f, .045f, .04f);                // fired dark headers
            float soot = Mathf.PerlinNoise(u * 3 + 7, v * 2 + 3); baseC *= .65f + n * .5f - soot * .25f;
            return new Color(baseC.r, baseC.g, baseC.b, 1);
        });
        static Texture2D BrickNormal() => Make("shop brick normal", 512, 256, (u, v) =>
        {
            BrickAt(u, v, out _, out _, out float e); float h(float uu, float vv) { BrickAt(uu, vv, out _, out _, out float ee); return Mathf.Clamp01(ee / 8f) + Mathf.PerlinNoise(uu * 200, vv * 150) * .15f; }
            float dx = h(u + 1f / 512, v) - h(u - 1f / 512, v), dy = h(u, v + 1f / 256) - h(u, v - 1f / 256);
            return new Color(.5f - dx * .6f, .5f - dy * .6f, 1, 1);
        }, true);
        static Texture2D RugTex() => Make("shop rug", 512, 512, (u, v) =>
        {   // a Persian-style red rug: field, border bands, a central medallion
            float bx = Mathf.Min(u, 1 - u), by = Mathf.Min(v, 1 - v), b = Mathf.Min(bx, by);
            var red = new Color(.36f, .03f, .03f); var navy = new Color(.03f, .03f, .07f); var gold = new Color(.55f, .38f, .16f);
            float n = Mathf.PerlinNoise(u * 90, v * 90) * .25f + .85f;
            Color c;
            if (b < .03f) c = navy; else if (b < .045f) c = gold; else if (b < .11f) c = (Mathf.Sin(u * 120) * Mathf.Sin(v * 120) > .2f) ? gold * .8f : navy; else if (b < .12f) c = gold;
            else
            {
                float dx = (u - .5f) * 1.6f, dy = v - .5f, d = Mathf.Abs(dx) + Mathf.Abs(dy);
                c = d < .16f ? navy : d < .18f ? gold : d < .26f && Mathf.Sin(Mathf.Atan2(dy, dx) * 8) > 0 ? red * 1.3f : red;
                if (Mathf.Sin(u * 60) * Mathf.Sin(v * 60) > .85f) c = gold * .6f;
            }
            return c * n;
        });

        // The flash atlas (Resources/Tattoos) composited onto aged cream paper, read back from the GPU (the import is not readable).
        static Texture2D flashSheet;
        internal static Texture2D FlashAtlas => Resources.Load<Texture2D>("Tattoos/original-flash-atlas");
        static Texture2D FlashSheet()
        {
            if (flashSheet) return flashSheet;
            var src = FlashAtlas; if (!src) return flashSheet = Make("flash fallback", 64, 64, (u, v) => new Color(.85f, .78f, .62f));
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, true) { name = "flash sheet", anisoLevel = 4 };
            t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels(); int w = src.width, h = src.height;
            for (int i = 0; i < px.Length; i++)
            {
                int x = i % w, y = i / w; float cu = (x % (w / 4)) / (float)(w / 4), cv = (y % (h / 3)) / (float)(h / 3);
                float edge = Mathf.Min(Mathf.Min(cu, 1 - cu), Mathf.Min(cv, 1 - cv));
                float n = Mathf.PerlinNoise(x * .02f, y * .02f) * .12f + Mathf.PerlinNoise(x * .2f, y * .2f) * .04f;
                var paper = new Color(.86f, .79f, .63f) * (.9f + n) * Mathf.Lerp(.72f, 1, Mathf.Clamp01(edge * 9));
                if (edge < .025f) paper = new Color(.5f, .07f, .05f);              // the red keyline of the sheet
                var c = px[i]; px[i] = Color.Lerp(paper, new Color(c.r, c.g, c.b), c.a); px[i].a = 1;
            }
            t.SetPixels(px); t.Apply(true); return flashSheet = t;
        }
        // The koi from the atlas as a painted mural: on a deep red ground with sun rays.
        static Material KoiMural()
        {
            if (koiMural) return koiMural;
            var src = FlashAtlas; Texture2D tex;
            if (src)
            {
                var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(src, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
                int cw = src.width / 4, ch = src.height / 3;
                tex = new Texture2D(cw, ch, TextureFormat.RGBA32, true) { name = "koi mural", anisoLevel = 4 };
                tex.ReadPixels(new Rect(2 * cw, src.height - ch, cw, ch), 0, 0); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                var px = tex.GetPixels();
                for (int i = 0; i < px.Length; i++)
                {
                    float u = (i % cw) / (float)cw - .5f, v = (i / cw) / (float)ch - .5f, a = Mathf.Atan2(v, u), r = Mathf.Sqrt(u * u + v * v);
                    var ground = Mathf.Sin(a * 14) > 0 ? new Color(.32f, .03f, .025f) : new Color(.22f, .02f, .02f);
                    ground *= Mathf.Lerp(1.1f, .35f, Mathf.Clamp01(r * 1.6f));
                    var c = px[i]; px[i] = Color.Lerp(ground, new Color(c.r, c.g, c.b), c.a); px[i].a = 1;
                }
                tex.SetPixels(px); tex.Apply(true);
            }
            else tex = Make("koi fallback", 64, 64, (u, v) => new Color(.3f, .03f, .02f));
            return koiMural = O.Lit("Koi mural", Color.white, .3f, 0, tex);
        }
        // The shop's sign and logo (the user's artwork, Resources/Tattoos/scallywag-tattoo-co): painted on the brick, and as lightboxes.
        internal static Texture2D LogoTex => Resources.Load<Texture2D>("Tattoos/scallywag-tattoo-co");
        static Material logoPainted, logoLit;
        static Material LogoPainted => logoPainted ? logoPainted : logoPainted = O.Lit("Scallywag Tattoo Co. sign", Color.white, .28f, 0, LogoTex);
        static Material LogoLightbox
        {
            get
            {
                if (logoLit) return logoLit;
                logoLit = new Material(Shader.Find("HDRP/Unlit")) { name = "Scallywag Tattoo Co. lightbox" };
                logoLit.SetColor("_UnlitColor", Color.white * 1.6f); if (LogoTex) logoLit.SetTexture("_UnlitColorMap", LogoTex);
                try { HDMaterial.ValidateMaterial(logoLit); } catch { }
                return logoLit;
            }
        }
        // ---------- helpers ----------
        Transform Bx(Transform p, string n, Vector3 c, Vector3 s, Material m, float bevel = .01f, bool solid = false, float yaw = 0) => K.Block(p, n, c, s, m, bevel, solid, yaw == 0 ? null : Quaternion.Euler(0, yaw, 0));
        static void Solid(Transform p, Vector3 at, Vector3 size, float yaw = 0)
        {
            O.Collider(p, at, size, yaw == 0 ? null : Quaternion.Euler(0, yaw, 0)); p.GetChild(p.childCount - 1).gameObject.layer = 2;
        }
        Transform Group(Transform p, string n, Vector3 at, float yaw) { var g = new GameObject(n).transform; g.SetParent(p, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0, yaw, 0); return g; }
        void Sign(Transform p, string text, float h, Vector3 at, float yaw, Material face, Material glow)
        {
            var s = Lettering.Build(text, h, face, glow); s.SetParent(p, false); s.localPosition = at; s.localRotation = Quaternion.Euler(0, yaw, 0);
        }
        void BrickWall(Transform p, string n, Vector3 c, Vector3 s) => Bx(p, n, c, s, Brick, 0, false);

        // ---------- shell ----------
        void ShopShell()
        {
            var S = shop; float h = CEIL - SF;
            // the floor: a structural slab over the studio, ebonised planks on it
            Bx(S, "Shop slab", new Vector3((SX0 + SX1) / 2, SF - .22f, 0), new Vector3(SX1 - SX0 + .2f, .4f, SZ1 - SZ0), K.BlackStone, .01f, true);
            Bx(S, "Shop floor", new Vector3((SX0 + SX1) / 2, SF - .01f, 0), new Vector3(SX1 - SX0, .02f, SZ1 - SZ0), O.Planks, 0, false);
            // brick on the three outer walls, a walnut dado to 1.1 m, black steel skirting
            BrickWall(S, "Brick E", new Vector3(SX1 - .05f, SF + h / 2, 0), new Vector3(.1f, h, SZ1 - SZ0));
            BrickWall(S, "Brick N", new Vector3((SX0 + SX1) / 2, SF + h / 2, SZ1 - .05f), new Vector3(SX1 - SX0, h, .1f));
            BrickWall(S, "Brick S", new Vector3((SX0 + SX1) / 2, SF + h / 2, SZ0 + .05f), new Vector3(SX1 - SX0, h, .1f));
            Bx(S, "Dado E", new Vector3(SX1 - .13f, SF + .55f, 0), new Vector3(.06f, 1.1f, SZ1 - SZ0 - .2f), K.Walnut);
            Bx(S, "Dado rail E", new Vector3(SX1 - .15f, SF + 1.12f, 0), new Vector3(.08f, .05f, SZ1 - SZ0 - .2f), K.WalnutPlain);
            foreach (var (z, sgn) in new[] { (SZ1, -1f), (SZ0, 1f) }) Bx(S, "Skirting", new Vector3((SX0 + SX1) / 2, SF + .06f, z + sgn * .12f), new Vector3(SX1 - SX0, .12f, .03f), O.Iron);
            // the ceiling: dark timber boards on black steel beams, with a run of spiral duct either side
            Bx(S, "Ceiling boards", new Vector3((SX0 + SX1) / 2, CEIL - .04f, 0), new Vector3(SX1 - SX0, .08f, SZ1 - SZ0), O.Ceiling, 0);
            for (float z = SZ0 + 1.5f; z < SZ1; z += 3) Bx(S, "Steel beam", new Vector3((SX0 + SX1) / 2, CEIL - .24f, z), new Vector3(SX1 - SX0, .34f, .18f), O.Iron, .005f);
            foreach (var x in new[] { 22.6f, 29.3f })
            {
                O.Put(S, "Duct", O.Tube("shop duct", new List<Vector3> { new(0, 0, SZ0 + .3f), new(0, 0, SZ1 - .3f) }, .26f, 16), O.DarkBronze, new Vector3(x, CEIL - .72f, 0));
                for (float z = SZ0 + 2; z < SZ1 - 1; z += 4) O.Put(S, "Duct band", O.Ring(.27f, .018f, 24, 6), O.Iron, new Vector3(x, CEIL - .72f, z), Quaternion.Euler(90, 0, 0));
            }
        }

        void ShopServices()
        {
            var S = Group(shop, "Services", Vector3.zero, 0);
            var red = O.Lit("Sprinkler red", new Color(.45f, .03f, .02f), .55f, 0);
            O.Put(S, "Sprinkler main", O.Tube("sprinkler main", new List<Vector3> { new(0, 0, SZ0 + .3f), new(0, 0, SZ1 - .3f) }, .045f, 10), red, new Vector3(25.9f, CEIL - .5f, 0));
            for (float z = SZ0 + 2.2f; z < SZ1 - 1; z += 3.6f)
                foreach (var x in new[] { 23.4f, 28.4f })
                {
                    O.Put(S, "Sprinkler branch", O.Tube("sprinkler branch", new List<Vector3> { new(0, 0, 0), new(x - 25.9f, 0, 0) }, .022f, 8), red, new Vector3(25.9f, CEIL - .5f, z));
                    K.Shape(S, "Sprinkler head", K.Lathe("sprinkler head", new[] { new Vector2(.012f, 0), new Vector2(.012f, -.06f), new Vector2(.035f, -.075f), new Vector2(0, -.08f) }, 10), new Vector3(x, CEIL - .5f, z), K.Bronze);
                }
            for (float z = SZ0 + 3.5f; z < SZ1 - 2; z += 6)
                foreach (var x in new[] { 22.6f, 29.3f })
                {
                    Bx(S, "Duct grille", new Vector3(x, CEIL - .99f, z), new Vector3(.42f, .02f, .62f), O.Iron, .005f);
                    for (int i = 0; i < 6; i++) Bx(S, "Grille slat", new Vector3(x, CEIL - 1.0f, z - .25f + i * .1f), new Vector3(.4f, .015f, .02f), O.Lacquer, 0);
                }
        }

        // ---------- the floor-3 landing over the lobby ----------
        void ShopGallery()
        {
            var G = Group(shop, "Floor 3 gallery", Vector3.zero, 0);
            float x0 = 15.6f, x1 = 19.85f, z0 = -11.45f, z1 = -2.5f;
            Bx(G, "Gallery slab", new Vector3((x0 + x1) / 2, SF - .22f, (z0 + z1) / 2), new Vector3(x1 - x0, .44f, z1 - z0), K.BlackStone, .02f, true);
            Bx(G, "Gallery floor", new Vector3((x0 + x1) / 2, SF - .005f, (z0 + z1) / 2), new Vector3(x1 - x0 - .1f, .01f, z1 - z0 - .05f), K.DecoFloor, 0);
            Bx(G, "Gallery fascia W", new Vector3(x0 + .02f, SF - .22f, (z0 + z1) / 2), new Vector3(.06f, .46f, z1 - z0), K.Gold, .01f);
            Bx(G, "Gallery fascia N", new Vector3((x0 + x1) / 2, SF - .22f, z1 + .02f), new Vector3(x1 - x0, .46f, .06f), K.Gold, .01f);
            Bx(G, "Gallery soffit", new Vector3((x0 + x1) / 2, SF - .455f, (z0 + z1) / 2), new Vector3(x1 - x0 - .1f, .02f, z1 - z0 - .05f), O.Ceiling, 0);   // matte: the marble underside mirrored the chandelier
            Bx(G, "Fascia light", new Vector3(x0 - .02f, SF - .47f, (z0 + z1) / 2), new Vector3(.04f, .03f, z1 - z0), K.Champagne, 0);
            Balustrade(G, new Vector3(x0 + .08f, SF, z0 + .15f), new Vector3(x0 + .08f, SF, z1 - .08f));
            Balustrade(G, new Vector3(x0 + .08f, SF, z1 - .08f), new Vector3(x1, SF, z1 - .08f));
            Balustrade(G, new Vector3(18.3f, SF, z0 + .06f), new Vector3(x1, SF, z0 + .06f));
            // bronze corbels on the wall carrying the cantilever, and downlights in the soffit
            for (float z = z0 + .8f; z < z1; z += 2.8f) Bx(G, "Corbel", new Vector3(19.4f, SF - .8f, z), new Vector3(.7f, .7f, .18f), K.Bronze, .03f);
            for (float z = z0 + 1.5f; z < z1; z += 3) K.Lamp(G, new Vector3(17.5f, SF - .5f, z), 600, 9, K.Warm, LightType.Spot, Vector3.down, 80);
            // potted palms either side of the doors
            foreach (var z in new[] { ZDoor - 2.1f, ZDoor + 2.1f })
            {
                K.Shape(G, "Planter", K.Lathe("shop planter", new[] { new Vector2(.28f, 0), new Vector2(.34f, .6f), new Vector2(.36f, .62f), new Vector2(0, .62f) }, 24), new Vector3(19.3f, SF, z), K.BlackStone, null, null, true);
                for (int i = 0; i < 7; i++)
                {
                    var q = Quaternion.Euler(-55 + (i % 2) * 12, i * 51, 0);
                    K.Block(G, "Frond", new Vector3(19.3f, SF + 1.25f, z) + q * new Vector3(0, 0, .45f), new Vector3(.16f, .02f, .9f), K.Hedge, .005f, false, q);
                }
                K.Block(G, "Stem", new Vector3(19.3f, SF + .9f, z), new Vector3(.06f, .7f, .06f), K.WalnutPlain, .01f, false);
            }
        }

        // ---------- the storefront on the lobby ----------
        void ShopFront()
        {
            var F = Group(shop, "Storefront", Vector3.zero, 0);
            float zG0 = -11.2f, zG1 = 10f, dz0 = ZDoor - 1.25f, dz1 = ZDoor + 1.25f, gh = SF + 3.8f;
            // black marble wall from the floor slab to the ceiling, opened up for the glass and the doors
            Wall(F, "Shop front", false, 20, -PZ, PZ, SF - .4f, CEIL, .3f, K.BlackStone, (zG0, dz0, SF, gh, true), (dz0, dz1, SF, SF + 3.1f, false), (dz1, zG1, SF, gh, true));
            // brick lining inside on the solid parts
            BrickWall(F, "Brick W", new Vector3(20.2f, (gh + CEIL) / 2, -.5f), new Vector3(.04f, CEIL - gh, PZ * 2 - 1));
            BrickWall(F, "Brick W", new Vector3(20.2f, (SF + gh) / 2, (zG1 + SZ1) / 2), new Vector3(.04f, gh - SF, SZ1 - zG1));
            BrickWall(F, "Brick W", new Vector3(20.2f, (SF + gh) / 2, (SZ0 + zG0) / 2), new Vector3(.04f, gh - SF, zG0 - SZ0));
            // the doors: frameless glass leaves on a bronze track, opening for anyone who walks up
            Bx(F, "Door track", new Vector3(19.9f, SF + 3.1f, ZDoor), new Vector3(.12f, .12f, 5.2f), K.Bronze, .02f);
            foreach (var s in new[] { -1, 1 })
            {
                var leaf = Bx(F, "Shop door", new Vector3(19.92f, SF + 1.52f, ZDoor + s * .6f), new Vector3(.04f, 3.04f, 1.2f), K.SmokedGlass, .005f, true);
                Bx(leaf, "Door pull", new Vector3(-.06f, 0, -s * .48f), new Vector3(.04f, .9f, .03f), K.Gold, .01f);
                var d = leaf.gameObject.AddComponent<ShopDoor>(); d.travel = s * 1.15f; d.axis = Vector3.forward;
            }
            Sign(F, "PUSH  ·  ENTER", .06f, new Vector3(19.86f, SF + 1.1f, ZDoor), -90, K.Gold, null);
            // the fascia: neon in red, the crest, a gold keyline
            Sign(F, "SCALLYWAG TATTOO CO.", .62f, new Vector3(19.78f, SF + 4.55f, -.6f), -90, NeonRed, NeonHalo);
            Bx(F, "Neon underline", new Vector3(19.8f, SF + 4.05f, -.6f), new Vector3(.03f, .04f, 10.2f), NeonRed, 0);
            foreach (var z in new[] { -6.3f, 5.1f }) Bx(F, "Neon star", new Vector3(19.8f, SF + 4.55f, z), new Vector3(.03f, .26f, .26f), NeonRed, 0, false, 45);
            Sign(F, "EST. 2099  ·  THAI KY  ·  FLOOR 3", .14f, new Vector3(19.78f, SF + 3.95f - .25f, -.6f), -90, K.Gold, null);
            foreach (var z in new[] { -8.5f, 7.3f })
            {   // the logo as a lightbox at each end of the fascia
                Bx(F, "Lightbox frame", new Vector3(19.86f, SF + 4.4f, z), new Vector3(.06f, 1.12f, 1.66f), O.Iron, .01f);
                Panel(F, "Logo lightbox", new Vector3(19.82f, SF + 4.4f, z), 1.56f, 1.04f, -90, LogoLightbox);
            }
            Bx(F, "Keyline", new Vector3(19.82f, gh + .03f, (zG0 + zG1) / 2), new Vector3(.04f, .04f, zG1 - zG0), K.Gold, 0);
            K.Lamp(F, new Vector3(18.2f, SF + 4.4f, -.6f), 900, 6, new Color(1f, .15f, .1f));   // the neon's red spill on the gallery
            // the vinyl on the glass: opening hours, walk-ins
            Sign(F, "WALK-INS WELCOME", .13f, new Vector3(19.96f, SF + 1.7f, 1.5f), -90, K.Gold, null);
            Sign(F, "OPEN 24 / 7  ·  NEW MIAMI", .09f, new Vector3(19.96f, SF + 1.45f, 1.5f), -90, K.Gold, null);
        }

        // ---------- reception and waiting lounge ----------
        void ShopReception()
        {
            var R = Group(shop, "Reception", Vector3.zero, 0);
            // the counter: walnut, a black marble top, a gilt plinth; the shop's book and a card reader on it
            float cx = 28.6f, cz = -7.4f, len = 3.6f;
            Bx(R, "Counter body", new Vector3(cx, SF + .53f, cz), new Vector3(.8f, 1.06f, len), K.Walnut, .02f);
            Bx(R, "Counter top", new Vector3(cx - .05f, SF + 1.09f, cz), new Vector3(.98f, .06f, len + .14f), K.BlackStone, .01f);
            Bx(R, "Counter plinth", new Vector3(cx - .41f, SF + .05f, cz), new Vector3(.02f, .1f, len), K.Gold, .005f);
            Solid(R, new Vector3(cx, SF + .55f, cz), new Vector3(.98f, 1.1f, len + .1f));
            Sign(R, "SCALLYWAG TATTOO CO.", .12f, new Vector3(cx - .42f, SF + .72f, cz), -90, K.Gold, null);
            Bx(R, "Appointment book", new Vector3(cx - .2f, SF + 1.135f, cz + .6f), new Vector3(.34f, .03f, .46f), O.Paper, .005f);
            Bx(R, "Book cover", new Vector3(cx - .2f, SF + 1.13f, cz + .6f), new Vector3(.36f, .025f, .48f), K.BlackLeather, .005f);
            Bx(R, "Card reader", new Vector3(cx - .3f, SF + 1.16f, cz - .9f), new Vector3(.08f, .06f, .14f), O.Iron, .005f);
            Bx(R, "Till screen", new Vector3(cx + .1f, SF + 1.32f, cz - .4f), new Vector3(.03f, .3f, .46f), O.Iron, .005f, false, 0);
            Panel(R, "Till glow", new Vector3(cx + .08f, SF + 1.32f, cz - .4f), .42f, .26f, -90, K.Glow("till", new Color(.9f, .2f, .15f) * .6f));
            VipOffice.TableLamp(R, new Vector3(cx + .1f, SF + 1.12f, cz + 1.5f), .9f);
            Bx(R, "Vitrine base", new Vector3(cx, SF + .42f, -10.45f), new Vector3(.8f, .84f, 1.1f), K.Walnut, .01f, true);
            Bx(R, "Vitrine glass", new Vector3(cx, SF + 1.05f, -10.45f), new Vector3(.78f, .42f, 1.08f), O.Clear, 0);
            Bx(R, "Vitrine top", new Vector3(cx, SF + 1.27f, -10.45f), new Vector3(.82f, .02f, 1.12f), K.Gold, .005f);
            Bx(R, "Vitrine light", new Vector3(cx, SF + 1.25f, -10.45f), new Vector3(.6f, .01f, .9f), K.Glow("vitrine", new Color(1f, .9f, .75f) * 2.5f), 0);
            var tins = new[] { new Color(.1f, .1f, .1f), new Color(.75f, .6f, .3f), new Color(.6f, .08f, .06f) };
            for (int i = 0; i < 9; i++) K.Shape(R, "Aftercare tin", K.Lathe("aftercare tin", new[] { new Vector2(.04f, 0), new Vector2(.04f, .035f), new Vector2(0, .035f) }, 16), new Vector3(cx - .22f + (i % 3) * .2f, SF + .86f, -10.8f + (i / 3) * .3f), O.Lit("Tin " + (i % 3), tins[i % 3], .7f, .8f));
            for (int i = 0; i < 6; i++) K.Shape(R, "Ring", K.Lathe("jewel ring", new[] { new Vector2(.012f, 0), new Vector2(.016f, .004f), new Vector2(.012f, .008f) }, 12), new Vector3(cx + .2f, SF + .86f, -10.85f + i * .14f), i % 2 == 0 ? K.Gold : O.Lit("Steel", new Color(.7f, .7f, .72f), .85f, 1));
            // the mural on the brick behind the counter, under a gallery light
            Panel(R, "Logo mural", new Vector3(SX1 - .11f, SF + 2.75f, -6.6f), 5.4f, 3.6f, -90, LogoPainted);
            for (int i = -1; i <= 1; i++) K.Lamp(R, new Vector3(SX1 - 1.6f, CEIL - .5f, -6.6f + i * 2.6f), 520, 7, K.Warm, LightType.Spot, new Vector3(1, -1.1f, 0), 60);
            // the lounge: a long Chesterfield against the members' room wall, two wingbacks, a red rug, flash to browse
            Bx(R, "Rug", new Vector3(24.3f, SF + .006f, -9.2f), new Vector3(4.6f, .012f, 4.1f), RedRug(4.6f, 4.1f), 0);
            VipOffice.Chesterfield(R, "Waiting Chesterfield", new Vector3(24.3f, SF, -10.95f), 0, O.BlackTuft, O.BlackHide, 3.0f, 3);
            VipOffice.Wingback(R, "Waiting wingback", new Vector3(23.1f, SF, -7.7f), 180, O.Cognac, O.CognacPlain);
            VipOffice.Wingback(R, "Waiting wingback", new Vector3(25.5f, SF, -7.7f), 180, O.Cognac, O.CognacPlain);
            VipOffice.CoffeeTable(R, new Vector3(24.3f, SF, -9.35f));
            for (int i = 0; i < 3; i++) Bx(R, "Flash binder", new Vector3(23.9f + i * .32f, SF + .47f, -9.35f + (i - 1) * .08f), new Vector3(.26f, .04f, .34f), i == 1 ? K.BlackLeather : K.Leather, .005f, false, i * 9 - 9);
            VipOffice.FloorLamp(R, new Vector3(21.2f, SF, -11.0f));
            for (int i = 0; i < 6; i++)
                VipOffice.ArtFrame(R, "Flash", new Vector3(22.25f + (i % 3) * 1.0f + (i / 3) * .0f, SF + 1.85f + (i / 3) * 1.0f, ZV + .1f), 0, .78f, .78f, FlashCell(i), .05f, O.Iron);
            for (int i = 0; i < 6; i++)
                VipOffice.ArtFrame(R, "Flash", new Vector3(25.75f + (i % 3) * 1.0f, SF + 1.85f + (i / 3) * 1.0f, ZV + .1f), 0, .78f, .78f, FlashCell(6 + i), .05f, O.Iron);
            // the partition to the members' room: brick, a glass door with gilt letters over it
            float dx0 = 29.7f, dx1 = 31.1f;
            BrickWall(R, "Partition", new Vector3((SX0 + dx0) / 2, SF + (CEIL - SF) / 2, ZV), new Vector3(dx0 - SX0, CEIL - SF, .24f));
            BrickWall(R, "Partition", new Vector3((dx1 + SX1) / 2, SF + (CEIL - SF) / 2, ZV), new Vector3(SX1 - dx1, CEIL - SF, .24f));
            BrickWall(R, "Partition head", new Vector3((dx0 + dx1) / 2, (SF + 2.6f + CEIL) / 2, ZV), new Vector3(dx1 - dx0, CEIL - SF - 2.6f, .24f));
            O.Collider(R, new Vector3((SX0 + dx0) / 2, SF + 2.5f, ZV), new Vector3(dx0 - SX0, 5, .24f));
            O.Collider(R, new Vector3((dx1 + SX1) / 2, SF + 2.5f, ZV), new Vector3(SX1 - dx1, 5, .24f));
            var vd = Bx(R, "Members door", new Vector3((dx0 + dx1) / 2, SF + 1.3f, ZV), new Vector3(1.4f, 2.6f, .04f), K.SmokedGlass, .005f, true);
            var md = vd.gameObject.AddComponent<ShopDoor>(); md.travel = -1.35f; md.axis = Vector3.right; md.membersOnly = true;
            Sign(R, "MEMBERS", .12f, new Vector3((dx0 + dx1) / 2, SF + 2.85f, ZV + .14f), 0, K.Gold, null);
        }

        // ---------- the floor: twelve stations, the flash counter, walls of flash ----------
        void ShopFloor()
        {
            var Fl = Group(shop, "Stations", Vector3.zero, 0);
            stationSpecs.Clear();
            foreach (var z in StationZ) stationSpecs.Add(new StationSpec { at = new Vector3(21.95f, SF, z), yaw = 90 });     // along the glass, heads to the lobby
            foreach (var z in StationZ) stationSpecs.Add(new StationSpec { at = new Vector3(29.9f, SF, z), yaw = -90 });     // along the brick
            for (int i = 0; i < stationSpecs.Count; i++) Station(Fl, i, stationSpecs[i].at, stationSpecs[i].yaw, i == 11 ? O.Cognac : O.BlackTuft);
            // low walnut screens between stations
            foreach (var (x, len) in new[] { (20.9f, 1.4f), (30.95f, 1.4f) })
                for (int i = 0; i <= StationZ.Length; i++)
                {
                    float z = StationZ[0] - 1.5f + i * 3;
                    Bx(Fl, "Station screen", new Vector3(x, SF + .7f, z), new Vector3(len, 1.4f, .06f), K.WalnutPlain, .01f);
                    Bx(Fl, "Screen cap", new Vector3(x, SF + 1.42f, z), new Vector3(len, .04f, .09f), O.Iron, .005f);
                    Solid(Fl, new Vector3(x, SF + .7f, z), new Vector3(len, 1.4f, .08f));
                }
            // the flash counter down the aisle: walnut, glass top over flash sheets, binders, a spot of colour
            float ax = 25.9f, az0 = 1.2f, az1 = 10.8f;
            Bx(Fl, "Flash counter", new Vector3(ax, SF + .45f, (az0 + az1) / 2), new Vector3(1.1f, .9f, az1 - az0), K.Walnut, .02f);
            for (float z = az0 + .7f; z < az1 - .4f; z += 1.05f)
            {
                var m = FlashCell(Mathf.Abs((int)(z * 7)) % 12);
                O.Put(Fl, "Flash under glass", O.Quad(.82f, .82f), m, new Vector3(ax, SF + .915f, z), Quaternion.Euler(-90, 0, 0), null, false, false);
            }
            Bx(Fl, "Counter glass", new Vector3(ax, SF + .93f, (az0 + az1) / 2), new Vector3(1.14f, .02f, az1 - az0 + .04f), O.Clear, 0);
            Solid(Fl, new Vector3(ax, SF + .47f, (az0 + az1) / 2), new Vector3(1.16f, .94f, az1 - az0 + .06f));
            VipOffice.Vase(Fl, new Vector3(ax, SF + .94f, az0 + .3f), 1, .8f);
            // flash on the brick above the east stations; the koi mural further on
            for (int i = 0; i < 4; i++)
                for (int r = 0; r < 2; r++)
                    for (int c = 0; c < 3; c++)
                    {
                        float z = StationZ[i] - .9f + c * .9f;
                        VipOffice.ArtFrame(Fl, "Flash", new Vector3(SX1 - .14f, SF + 1.95f + r * .92f, z), -90, .72f, .72f, FlashCell((i * 6 + r * 3 + c) % 12), .05f, r == 0 ? O.Iron : K.Gold);
                    }
            Panel(Fl, "Koi mural", new Vector3(SX1 - .11f, SF + 3.0f, 12.9f), 4.6f, 4.6f, -90, KoiMural());
            Bx(Fl, "Mural rail", new Vector3(SX1 - .14f, SF + .65f, 12.9f), new Vector3(.04f, .04f, 4.8f), K.Gold, 0);
            // over the glass, on the inside: flash in a long row
            for (int i = 0; i < 12; i++) VipOffice.ArtFrame(Fl, "Flash", new Vector3(20.26f, SF + 4.45f, -9.8f + i * 1.65f), 90, .62f, .62f, FlashCell(i), .04f, O.Iron);
        }

        // one station, chair-local: the client faces +z, head towards -z; the artist sits on the client's right (+x)
        void Station(Transform p, int index, Vector3 at, float yaw, Material leather)
        {
            var g = Group(p, "Station " + (index + 1), at, yaw);
            var hide = leather == O.Cognac ? O.CognacPlain : O.BlackHide;
            K.Block(g, "Chair base plate", new Vector3(0, .02f, 0), new Vector3(.62f, .04f, .82f), O.Iron, .01f, false);
            K.Block(g, "Chair column", new Vector3(0, .28f, .05f), new Vector3(.26f, .48f, .36f), K.DarkBronze, .03f, false);
            K.Block(g, "Chair seat", new Vector3(0, .58f, .15f), new Vector3(.62f, .13f, .62f), hide, .05f, false);
            float a = 35, s = Mathf.Sin(a * Mathf.Deg2Rad), c = Mathf.Cos(a * Mathf.Deg2Rad);
            K.Block(g, "Chair back", new Vector3(0, .6f + .42f * s, -.15f - .42f * c), new Vector3(.6f, .13f, .84f), hide, .05f, false, Quaternion.Euler(a, 0, 0));
            K.Block(g, "Head rest", new Vector3(0, .66f + .9f * s, -.15f - .9f * c), new Vector3(.32f, .1f, .24f), hide, .04f, false, Quaternion.Euler(a, 0, 0));
            K.Block(g, "Leg rest", new Vector3(0, .5f, .78f), new Vector3(.56f, .12f, .7f), hide, .05f, false, Quaternion.Euler(16, 0, 0));
            foreach (var sx in new[] { -1, 1 })
            {
                K.Block(g, "Arm board", new Vector3(sx * .43f, .74f, .1f), new Vector3(.15f, .05f, .66f), hide, .02f, false);
                K.Block(g, "Arm post", new Vector3(sx * .41f, .64f, .02f), new Vector3(.04f, .16f, .04f), K.Bronze, .005f, false);
            }
            Solid(g, new Vector3(0, .45f, .05f), new Vector3(.74f, .9f, 1.9f));
            var seat = Group(g, "Tattoo chair", Vector3.zero, 0).gameObject.AddComponent<Seat>();
            seat.pose = SeatPose.Recliner; seat.facing = 0; seat.positions = new[] { new Vector3(0, .64f, .08f) }; seat.entry = seat.exit = new Vector3(-.95f, 0, .2f);
            // the artist's stool
            K.Shape(g, "Artist stool", K.Lathe("shop artist stool", new[] { new Vector2(.26f, 0), new Vector2(.04f, .05f), new Vector2(.035f, .44f), new Vector2(.19f, .46f), new Vector2(.19f, .53f), new Vector2(0, .55f) }, 20), new Vector3(.95f, 0, .05f), O.BlackHide);
            // the cart: machine, inks, gloves
            K.Block(g, "Cart", new Vector3(1.0f, .42f, -.72f), new Vector3(.5f, .84f, .4f), O.Iron, .02f, false);
            K.Block(g, "Cart tray", new Vector3(1.0f, .855f, -.72f), new Vector3(.54f, .03f, .44f), K.Bronze, .005f, false);
            var inks = new[] { new Color(.02f, .02f, .02f), new Color(.6f, .04f, .03f), new Color(.05f, .2f, .45f), new Color(.9f, .7f, .1f), new Color(.05f, .35f, .15f) };
            for (int i = 0; i < 5; i++) K.Shape(g, "Ink cap", K.Lathe("ink cap", new[] { new Vector2(.015f, 0), new Vector2(.016f, .02f), new Vector2(0, .02f) }, 10), new Vector3(.86f + i * .05f, .87f, -.62f), O.Lit("Ink " + i, inks[i], .8f, 0));
            K.Block(g, "Machine", new Vector3(1.12f, .9f, -.8f), new Vector3(.05f, .04f, .14f), K.Gold, .01f, false);
            K.Block(g, "Glove box", new Vector3(.92f, .9f, -.82f), new Vector3(.22f, .07f, .12f), O.Lit("Glove box", new Color(.05f, .05f, .06f), .3f, 0), .005f, false);
            K.Block(g, "Sharps bin", new Vector3(1.18f, .97f, -.6f), new Vector3(.12f, .2f, .12f), O.Lit("Sharps red", new Color(.55f, .03f, .03f), .45f, 0), .01f, false);
            K.Block(g, "Sharps lid", new Vector3(1.18f, 1.08f, -.6f), new Vector3(.13f, .025f, .13f), O.Lit("Sharps lid", new Color(.85f, .82f, .7f), .4f, 0), .005f, false);
            K.Shape(g, "Spray bottle", K.Lathe("spray bottle", new[] { new Vector2(.035f, 0), new Vector2(.035f, .16f), new Vector2(.015f, .19f), new Vector2(.012f, .24f), new Vector2(0, .24f) }, 14), new Vector3(.82f, .87f, -.82f), O.Lit("Green soap", new Color(.15f, .45f, .25f), .9f, 0));
            O.Put(g, "Paper roll", O.Tube("paper roll", new List<Vector3> { new(-.12f, 0, 0), new(.12f, 0, 0) }, .055f, 14), O.Lit("Paper towel", new Color(.82f, .8f, .76f), .1f, 0), new Vector3(1.0f, .66f, -.5f), null, null, false);
            O.Put(g, "Cling film", O.Tube("cling film", new List<Vector3> { new(-.1f, 0, 0), new(.1f, 0, 0) }, .03f, 12), O.Clear, new Vector3(1.0f, .9f, -.9f), null, null, false);
            K.Block(g, "Barrier sheet", new Vector3(0, .655f, .15f), new Vector3(.5f, .006f, .56f), O.Lit("Barrier film", new Color(.6f, .65f, .7f), .85f, 0), 0, false);
            Solid(g, new Vector3(1.0f, .45f, -.72f), new Vector3(.54f, .9f, .44f));
            // an articulated lamp over the work
            K.Block(g, "Lamp pole", new Vector3(-.55f, .85f, -.55f), new Vector3(.04f, 1.7f, .04f), O.Iron, .005f, false);
            K.Block(g, "Lamp foot", new Vector3(-.55f, .02f, -.55f), new Vector3(.36f, .04f, .36f), O.Iron, .01f, false);
            K.Block(g, "Lamp arm", new Vector3(-.12f, 1.78f, -.25f), new Vector3(.03f, .03f, 1.0f), O.Iron, .005f, false, Quaternion.Euler(0, 55, 0));
            K.Shape(g, "Lamp head", K.Lathe("shop work lamp", new[] { new Vector2(.02f, .12f), new Vector2(.14f, 0), new Vector2(.14f, -.02f) }, 20), new Vector3(.3f, 1.74f, .04f), O.Iron);
            K.Block(g, "Lamp lens", new Vector3(.3f, 1.725f, .04f), new Vector3(.2f, .005f, .2f), K.Glow("work lamp", new Color(1f, .95f, .85f) * 4f), 0, false);
            K.Lamp(g, new Vector3(.3f, 1.68f, .04f), 150, 3.2f, new Color(1f, .93f, .82f), LightType.Spot, Vector3.down, 75);
            // a mirror on the screen behind the artist
            K.Block(g, "Mirror", new Vector3(1.35f, 1.35f, .2f), new Vector3(.03f, .9f, .6f), K.Mirror, .005f, false);
        }

        /// <summary>The stations in world space: chair floor point, the chair's facing, the artist's stool, where the needle works.</summary>
        internal IEnumerable<(Vector3 chair, Quaternion facing, Vector3 stool, Quaternion artistFacing, Vector3 work, Vector3 armRest, Vector3 aisle)> Stations()
        {
            foreach (var s in stationSpecs)
            {
                var q = root.rotation * Quaternion.Euler(0, s.yaw, 0); var o = ShopWorld(s.at);
                yield return (o + q * new Vector3(0, 0, .02f), q, o + q * new Vector3(.95f, 0, .05f), q * Quaternion.Euler(0, -90, 0),
                              o + q * new Vector3(.43f, .82f, .12f), o + q * new Vector3(.43f, .8f, .32f), o + q * new Vector3(-.2f, 0, 1.55f));
            }
        }

        // ---------- Scallywag Operations: Thai Ky's office at the back ----------
        void ShopOffice()
        {
            var Of = Group(shop, "Scallywag Operations", Vector3.zero, 0);
            float dx0 = 25.2f, dx1 = 26.8f, gh = SF + 3.2f;
            // the glass front: bronze frame, a sliding door, gold letters
            Wall(Of, "Office front", true, ZO, SX0, SX1, SF, CEIL, .12f, O.Iron, (SX0 + .3f, dx0, SF + .02f, gh, true), (dx0, dx1, SF, SF + 2.7f, false), (dx1, SX1 - .3f, SF + .02f, gh, true));
            var od = Bx(Of, "Office door", new Vector3((dx0 + dx1) / 2, SF + 1.35f, ZO - .1f), new Vector3(1.6f, 2.7f, .04f), K.SmokedGlass, .005f, true);
            var d = od.gameObject.AddComponent<ShopDoor>(); d.travel = 1.55f; d.axis = Vector3.right;
            Sign(Of, "SCALLYWAG OPERATIONS", .26f, new Vector3(23.0f, SF + 2.75f, ZO - .09f), 180, K.Gold, K.Glow("ops halo", new Color(1f, .8f, .5f) * 1.2f));
            Sign(Of, "PRIVATE", .09f, new Vector3((dx0 + dx1) / 2, SF + 2.25f, ZO - .13f), 180, K.Gold, null);
            // the back wall: black marble panel with a great gilt S, lit from below
            Bx(Of, "Marble panel", new Vector3(26, SF + 2.3f, SZ1 - .14f), new Vector3(4.4f, 4.0f, .06f), K.BlackStone, .01f);
            Sign(Of, "S", 1.9f, new Vector3(26, SF + 2.5f, SZ1 - .2f), 180, K.Gold, K.Glow("S halo", new Color(1f, .78f, .45f) * 1.6f));
            K.Lamp(Of, new Vector3(26, SF + .3f, SZ1 - .7f), 500, 4, K.Warm, LightType.Spot, new Vector3(0, 1, .25f), 70);
            // the desk: walnut and marble, Thai Ky's chair behind it, two wingbacks in front for meetings
            float dz = 20.0f;
            Bx(Of, "Desk", new Vector3(26, SF + .38f, dz), new Vector3(2.5f, .74f, .95f), K.Walnut, .02f);
            Bx(Of, "Desk top", new Vector3(26, SF + .77f, dz), new Vector3(2.7f, .05f, 1.08f), K.BlackStone, .01f);
            Bx(Of, "Desk band", new Vector3(26, SF + .7f, dz - .48f), new Vector3(2.5f, .03f, .02f), K.Gold, 0);
            Solid(Of, new Vector3(26, SF + .4f, dz), new Vector3(2.7f, .8f, 1.08f));
            Bx(Of, "Name plate", new Vector3(26, SF + .84f, dz - .42f), new Vector3(.62f, .1f, .03f), K.BlackStone, .005f, false, 0);
            Sign(Of, "THAI KY", .045f, new Vector3(26, SF + .855f, dz - .44f), 180, K.Gold, null);
            Sign(Of, "SHOP OPERATOR", .022f, new Vector3(26, SF + .815f, dz - .44f), 180, K.Gold, null);
            VipOffice.ExecChair(Of, "Thai Ky's chair", new Vector3(26, SF, dz + .95f), 180, O.BlackTuft, O.BlackHide, .9f, true);
            VipOffice.Wingback(Of, "Meeting chair", new Vector3(25.3f, SF, dz - 1.25f), 0, O.Cognac, O.CognacPlain);
            VipOffice.Wingback(Of, "Meeting chair", new Vector3(26.7f, SF, dz - 1.25f), 0, O.Cognac, O.CognacPlain);
            // on the desk: two screens (bookings, the street), a lamp, an ashtray, a glass
            foreach (var (x, text, col) in new[] { (25.45f, "BOOKINGS · 12 CHAIRS", new Color(.9f, .25f, .15f)), (26.55f, "STREET WIRE", new Color(.2f, .55f, .7f)) })
            {
                Bx(Of, "Monitor", new Vector3(x, SF + 1.08f, dz + .25f), new Vector3(.9f, .52f, .04f), O.Iron, .01f, false);
                Bx(Of, "Monitor stand", new Vector3(x, SF + .88f, dz + .3f), new Vector3(.06f, .2f, .06f), O.Iron, .005f, false);
                Panel(Of, "Screen", new Vector3(x, SF + 1.08f, dz + .227f), .84f, .46f, 180, K.Glow("ops screen " + x, col * .5f));
                Sign(Of, text, .035f, new Vector3(x, SF + 1.25f, dz + .222f), 180, K.Glow("ops text", new Color(1f, .95f, .9f) * .9f), null);
            }
            VipOffice.TableLamp(Of, new Vector3(24.95f, SF + .8f, dz + .2f), .9f);
            VipOffice.Ashtray(Of, new Vector3(27.1f, SF + .8f, dz - .1f));
            VipOffice.Tumbler(Of, new Vector3(26.9f, SF + .8f, dz - .25f), true);
            Bx(Of, "Tablet", new Vector3(26.15f, SF + .805f, dz - .2f), new Vector3(.24f, .012f, .32f), O.Iron, .005f);
            Bx(Of, "Rug", new Vector3(26, SF + .006f, dz - .5f), new Vector3(4.2f, .012f, 3.4f), RedRug(4.2f, 3.4f), 0);
            // bookcases either side, a Chesterfield, a safe, the shop's licences framed
            foreach (var x in new[] { 21.3f, 30.6f })
            {
                Bx(Of, "Bookcase", new Vector3(x, SF + 1.3f, SZ1 - .35f), new Vector3(1.8f, 2.6f, .45f), K.WalnutPlain, .01f);
                Solid(Of, new Vector3(x, SF + 1.3f, SZ1 - .35f), new Vector3(1.8f, 2.6f, .45f));
                for (int r = 0; r < 4; r++) VipOffice.Books(Of, new Vector3(x - .8f, SF + .25f + r * .6f, SZ1 - .58f), 8 + r, r * 3 + (int)x);
            }
            VipOffice.Chesterfield(Of, "Office Chesterfield", new Vector3(20.85f, SF, 19.6f), 90, O.Espresso, O.EspressoPlain, 2.4f, 2);
            Bx(Of, "Safe", new Vector3(31.0f, SF + .55f, 18.2f), new Vector3(.8f, 1.1f, .75f), K.DarkBronze, .04f, true);
            Bx(Of, "Safe dial", new Vector3(30.58f, SF + .75f, 18.2f), new Vector3(.03f, .14f, .14f), K.Gold, .01f);
            for (int i = 0; i < 3; i++) VipOffice.ArtFrame(Of, "Licence", new Vector3(SX1 - .14f, SF + 1.8f, 19.2f + i * .7f), -90, .42f, .56f, O.Paper, .03f, K.Gold);
            K.Lamp(Of, new Vector3(26, CEIL - .9f, 19.4f), 1300, 10, K.Warm);
            foreach (var x in new[] { 21.3f, 30.6f }) K.Lamp(Of, new Vector3(x, CEIL - .5f, SZ1 - 1.6f), 420, 6, K.Warm, LightType.Spot, new Vector3(0, -1.4f, 1), 60);
            K.Lamp(Of, new Vector3(30.2f, CEIL - .5f, 19.3f), 380, 6, K.Warm, LightType.Spot, new Vector3(1, -1.4f, 0), 70);
            K.Lamp(Of, new Vector3(21.8f, CEIL - .5f, 19.3f), 380, 6, K.Warm, LightType.Spot, new Vector3(-1, -1.4f, 0), 70);
            O.Put(Of, "Desk pendant", O.Tube("linear pendant", new List<Vector3> { new(-.9f, 0, 0), new(.9f, 0, 0) }, .035f, 12), K.Gold, new Vector3(26, SF + 2.35f, dz));
            Bx(Of, "Pendant glow", new Vector3(26, SF + 2.31f, dz), new Vector3(1.7f, .01f, .03f), K.Glow("desk pendant", new Color(1f, .8f, .55f) * 5f), 0);
            foreach (var x in new[] { -.7f, .7f }) Bx(Of, "Pendant rod", new Vector3(26 + x, (SF + 2.35f + CEIL) / 2, dz), new Vector3(.01f, CEIL - SF - 2.35f, .01f), K.Gold, 0);
            VipOffice.FloorLamp(Of, new Vector3(20.7f, SF, 21.4f));
            K.Lamp(Of, new Vector3(26, CEIL - .6f, dz), 420, 5, K.Warm, LightType.Spot, Vector3.down, 70);
        }

        // ---------- the members' room (Scallywags only) ----------
        void ShopMembersRoom()
        {
            var M = Group(shop, "Members' room", Vector3.zero, 0);
            Bx(M, "Rug", new Vector3(26, SF + .006f, -14.6f), new Vector3(4.2f, .012f, 3.2f), RedRug(4.2f, 3.2f), 0);
            // two private stations in cognac leather, mirrored about the room's axis
            Station(M, 12, new Vector3(23.4f, SF, -18.4f), 0, O.Cognac);
            Station(M, 13, new Vector3(28.6f, SF, -18.4f), 0, O.Cognac);
            stationSpecs.Add(new StationSpec { at = new Vector3(23.4f, SF, -18.4f), yaw = 0, vip = true });
            stationSpecs.Add(new StationSpec { at = new Vector3(28.6f, SF, -18.4f), yaw = 0, vip = true });
            // the crest on the south brick, a bar cart, a Chesterfield and a cigar table
            Bx(M, "Crest panel", new Vector3(26, SF + 2.6f, SZ0 + .14f), new Vector3(3.2f, 3.2f, .06f), K.BlackStone, .01f);
            Panel(M, "Crest", new Vector3(26, SF + 2.6f, SZ0 + .18f), 2.4f, 2.4f, 0, K.Crest);
            Sign(M, "SCALLYWAGS ONLY", .2f, new Vector3(26, SF + 4.55f, SZ0 + .18f), 0, K.Gold, K.Glow("members halo", new Color(1f, .8f, .5f) * 1.2f));
            VipOffice.Chesterfield(M, "Members' Chesterfield", new Vector3(26, SF, -13.0f), 180, O.BlackTuft, O.BlackHide, 2.6f, 3);
            VipOffice.CoffeeTable(M, new Vector3(26, SF, -14.5f));
            VipOffice.Ashtray(M, new Vector3(26.2f, SF + .46f, -14.5f));
            VipOffice.Decanter(M, new Vector3(25.7f, SF + .46f, -14.45f));
            VipOffice.Console(M, new Vector3(SX0 + .45f, SF, -15.5f), 90);
            for (int i = 0; i < 4; i++) VipOffice.ArtFrame(M, "Flash", new Vector3(SX1 - .14f, SF + 2.1f, -20.2f + i * 1.5f), -90, 1.0f, 1.0f, FlashCell((i * 5 + 2) % 12), .06f, K.Gold);
            for (int i = 0; i < 4; i++) VipOffice.ArtFrame(M, "Flash", new Vector3(SX0 + .26f, SF + 2.1f, -20.2f + i * 1.5f), 90, 1.0f, 1.0f, FlashCell((i * 7 + 1) % 12), .06f, K.Gold);
            Chandelier(M, new Vector3(26, CEIL - .1f, -17.2f), 1.9f, .55f, 2400);
        }

        // ---------- light ----------
        void ShopLights()
        {
            var L = Group(shop, "Shop lights", Vector3.zero, 0);
            // industrial pendants: black enamel domes on cords, warm bulbs; one over each station, a row over the aisle
            var dome = K.Lathe("shop pendant", new[] { new Vector2(.04f, .34f), new Vector2(.06f, .3f), new Vector2(.16f, .18f), new Vector2(.27f, .02f), new Vector2(.28f, 0) }, 28);
            var bulb = K.Glow("pendant bulb", new Color(1f, .74f, .42f) * 14f);
            void Pendant(Vector3 at, float lumen, float drop)
            {
                K.Block(L, "Cord", at + Vector3.up * (drop / 2 + .34f), new Vector3(.012f, drop, .012f), O.Iron, 0, false, null, false);
                K.Shape(L, "Pendant shade", dome, at, O.Lacquer);
                K.Block(L, "Bulb", at + Vector3.up * .06f, new Vector3(.09f, .11f, .09f), bulb, .04f, false, null, false);
                K.Lamp(L, at + Vector3.up * .02f, lumen, 7.5f, new Color(1f, .74f, .46f), LightType.Spot, Vector3.down, 105);
            }
            foreach (var s in stationSpecs) if (!s.vip) Pendant(s.at + Quaternion.Euler(0, s.yaw, 0) * new Vector3(.4f, 0, 0) + Vector3.up * 2.55f, 700, CEIL - SF - 2.55f - .34f);
            for (float z = -1f; z <= 14.01f; z += 3) Pendant(new Vector3(25.9f, SF + 2.75f, z), 500, CEIL - SF - 2.75f - .34f);
            foreach (var p in new[] { new Vector3(24.3f, SF + 2.9f, -9.2f), new Vector3(22.4f, SF + 2.9f, -5.2f), new Vector3(26.5f, SF + 2.9f, -5.2f) }) Pendant(p, 600, CEIL - p.y - .34f);
            // soft fill so the brick reads, a warm wash on the flash wall
            foreach (var z in new[] { -6f, 4, 13 }) K.Lamp(L, new Vector3(25.9f, CEIL - 1.1f, z), 1100, 13, K.Warm);
            for (float z = -1.5f; z < 15; z += 3) K.Lamp(L, new Vector3(SX1 - 1.4f, CEIL - .5f, z), 260, 6, K.Warm, LightType.Spot, new Vector3(1, -1.4f, 0), 70);
            K.Lamp(L, new Vector3(26, CEIL - 1.0f, -17.2f), 900, 11, K.Warm);
        }

        void ShopLook()
        {   // interior exposure, like the office: the shop has no daylight of its own
            var go = new GameObject("Shop look"); go.transform.SetParent(shop, false); go.transform.localPosition = new Vector3((SX0 + SX1) / 2 - 1.5f, (SF + CEIL) / 2, 0);
            var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(SX1 - SX0 + 4, CEIL - SF + .6f, SZ1 - SZ0);
            var v = go.AddComponent<Volume>(); v.isGlobal = false; v.priority = 55; v.blendDistance = .8f;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>(); prof.name = "Tattoo shop look";
            var ex = prof.Add<Exposure>(true); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(ShopEV);
            var ind = prof.Add<IndirectLightingController>(true); ind.indirectDiffuseLightingMultiplier.Override(.25f); ind.reflectionLightingMultiplier.Override(.8f);
            var wb = prof.Add<WhiteBalance>(true); wb.temperature.Override(10f);
            var bloom = prof.Add<Bloom>(true); bloom.intensity.Override(.3f); bloom.threshold.Override(1.1f); bloom.scatter.Override(.65f);
            v.sharedProfile = prof; shopProfile = prof;
        }
        VolumeProfile shopProfile;
        internal static float ShopEV = 3.2f;
        internal void SetShopEV(float ev) { ShopEV = ev; if (shopProfile && shopProfile.TryGet<Exposure>(out var ex)) ex.fixedExposure.Override(ev); }
    }

    // Sliding glass that opens for the player and for anyone walking in the shop.
    internal sealed class ShopDoor : MonoBehaviour
    {
        public float travel = 1.1f, reach = 2.4f; public Vector3 axis = Vector3.right; public bool membersOnly;
        internal static readonly List<Transform> Walkers = new();
        Vector3 closed; float open; bool init;
        void Update()
        {
            if (!init) { closed = transform.localPosition; init = true; }
            var gb = GameBootstrap.Instance; var c = transform.parent ? transform.parent.TransformPoint(closed) : closed;
            bool near = gb && gb.Player && (gb.Player.transform.position - c).sqrMagnitude < reach * reach && (!membersOnly || TattooShopLife.PlayerIsMember);
            if (!near) foreach (var w in Walkers) if (w && (w.position - c).sqrMagnitude < reach * reach) { near = true; break; }
            open = Mathf.MoveTowards(open, near ? 1 : 0, Time.deltaTime * (near ? 1.8f : .9f));
            transform.localPosition = closed + axis * travel * Mathf.SmoothStep(0, 1, open);
        }
    }
}

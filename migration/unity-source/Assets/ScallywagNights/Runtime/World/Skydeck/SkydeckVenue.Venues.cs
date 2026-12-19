// The Skydeck's venues: the curved cocktail bar under the canopy, the DJ stage and dance floor, the lounges and
// daybeds by the pool, the cabanas, and the Scallywag VIP terrace with its private bar and cigar lounge.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using V = ScallywagNights.World.VenueKit;
using K = ScallywagNights.World.OfficeKit;
using F = ScallywagNights.World.VipOffice;

namespace ScallywagNights.World
{
    internal sealed partial class SkydeckVenue
    {
        const float BarA = 19.5f, BarIn = 24.9f, BarOut = 25.55f, StoolR = 26.7f;
        internal readonly List<Vector3> bartenderSpots = new(), barStoolSpots = new();

        // ---------------------------------------------------------------- the cocktail bar
        void Bar()
        {
            var b = Group("Cocktail bar", Vector3.zero);
            // back bar on the pavilion wall: a warm-lit panel, glass shelves with gold edges, bottles, bronze fins
            var glow = K.Glow("bar backlight", new Color(1f, .6f, .3f) * .55f);
            Sh(b, "Back bar light", V.Band("back bar light", PavC, FacadeR, FacadeR + .02f, -BarA, BarA, .95f, 3.35f), glow, Vector3.zero, null, null, false, false);
            Sh(b, "Back bar base", V.Band("back bar base", PavC, FacadeR, FacadeR + .55f, -BarA, BarA, 0, .95f), K.Ebony, Vector3.zero, null, null, true);
            Sh(b, "Back bar top", V.Band("back bar top", PavC, FacadeR, FacadeR + .6f, -BarA, BarA, .95f, .99f), K.Marble, Vector3.zero);
            var rng = new System.Random(2099);
            foreach (float y in new[] { 1.4f, 1.95f, 2.5f, 3.05f })
            {
                Sh(b, "Glass shelf", V.Band("bar shelf " + y, PavC, FacadeR + .02f, FacadeR + .42f, -BarA, BarA, y - .02f, y, 72), K.Crystal, Vector3.zero, null, null, false, false);
                Sh(b, "Shelf gold edge", K.Tube("bar shelf edge " + y, Lift(V.Arc(PavC, FacadeR + .43f, -BarA, BarA, 72), 0), .008f, 6), V.GoldLine, new Vector3(0, y - .012f, 0), null, null, false, false);
                float step = 360f * .16f / (2 * Mathf.PI * (FacadeR + .22f));
                for (float a = -BarA + .6f; a < BarA - .4f; a += step * (.85f + (float)rng.NextDouble() * .5f))
                {
                    if (Mathf.Repeat(a + BarA, 6.5f) < .6f) continue;   // leave room for the fins
                    var at = OnArc(FacadeR + .22f, a, y);
                    if (y > 3f && rng.NextDouble() < .4) F.Tumbler(b, at, false); else F.Bottle(b, at, rng.Next(4), rng);
                }
            }
            for (float a = -BarA; a <= BarA + .01f; a += 6.5f) Bx(b, "Bronze fin", OnArc(FacadeR + .25f, a, 2.2f), new Vector3(.04f, 2.5f, .45f), K.Bronze, .01f, false, Yaw(90 - a));
            // the counter: dark marble front, gold under-light, marble top, brass foot rail
            Sh(b, "Bar counter", V.Band("bar counter", PavC, BarIn, BarOut, -BarA, BarA, .06f, 1.04f, 72), K.Marble, Vector3.zero, null, null, true);
            Sh(b, "Counter plinth", V.Band("bar plinth", PavC, BarIn + .06f, BarOut - .08f, -BarA, BarA, 0, .06f, 72), K.DarkBronze, Vector3.zero);
            Sh(b, "Counter top", V.Band("bar top", PavC, BarIn - .2f, BarOut + .28f, -BarA - .3f, BarA + .3f, 1.04f, 1.1f, 72), K.Marble, Vector3.zero, null, null, true);
            Sh(b, "Counter light", K.Tube("bar under light", Lift(V.Arc(PavC, BarOut + .02f, -BarA, BarA, 72), 0), .015f, 6), V.GoldLine, new Vector3(0, .08f, 0), null, null, false, false);
            Sh(b, "Counter top light", K.Tube("bar top light", Lift(V.Arc(PavC, BarOut + .27f, -BarA - .3f, BarA + .3f, 72), 0), .01f, 6), V.SoftGold, new Vector3(0, 1.03f, 0), null, null, false, false);
            Sh(b, "Foot rail", K.Tube("bar foot rail", Lift(V.Arc(PavC, BarOut + .26f, -BarA + .5f, BarA - .5f, 72), 0), .022f, 10), K.Brass, new Vector3(0, .24f, 0));
            Sh(b, "Work shelf", V.Band("bar work shelf", PavC, BarIn - .5f, BarIn, -BarA, BarA, .86f, .9f, 72), K.Marble, Vector3.zero);
            // on the counter: champagne, cocktails, candles
            for (float a = -BarA + 2; a < BarA - 1; a += 4.3f)
            {
                var at = OnArc(BarIn + .3f, a, 1.1f);
                switch (rng.Next(4))
                {
                    case 0: Champagne(b, at); break;
                    case 1: Cocktail(b, at); Cocktail(b, at + FacingCentre(at) * new Vector3(.14f, 0, .05f)); break;
                    case 2: F.Tumbler(b, at, true); break;
                    default: Candle(b, at); break;
                }
            }
            // glass pendants hanging from the canopy over the counter
            for (float a = -BarA + 1.5f; a <= BarA - 1.4f; a += 3.2f)
            {
                var at = OnArc(BarIn + .25f, a, 0);
                Sh(b, "Pendant cord", K.Tube("pendant cord", new List<Vector3> { new(0, CanopyY, 0), new(0, 2.75f, 0) }, .004f, 5), K.Iron, at, null, null, false, false);
                Sh(b, "Pendant glass", K.Turned("pendant glass", new[] { new Vector2(0, 0), new Vector2(.06f, 0), new Vector2(.06f, .38f), new Vector2(0, .38f) }, 18), K.Cream, at + Vector3.up * 2.37f, null, null, false, false);
                Sh(b, "Pendant cap", K.Turned("pendant cap", new[] { new Vector2(0, 0), new Vector2(.065f, 0), new Vector2(.03f, .05f), new Vector2(0, .05f) }, 16), K.Brass, at + Vector3.up * 2.75f);
            }
            // stools along the curve, facing the bar
            for (float a = -BarA + 1.8f; a <= BarA - 1.7f; a += 2.95f)
            {
                var at = OnArc(StoolR, a); barStoolSpots.Add(at);
                F.Stool(b, "Bar stool", at, FacingCentre(at).eulerAngles.y);
            }
            for (int i = -1; i <= 1; i++) bartenderSpots.Add(OnArc(23.8f, i * 11f));
            // the Skydeck name on a marble monolith at the north end of the bar
            var m = Group("Skydeck monolith", new Vector3(-6.3f, 0, 7.6f), 110, b);
            Bx(m, "Marble monolith", new Vector3(0, 2.1f, 0), new Vector3(1.5f, 4.2f, .5f), K.Marble, .02f, true);
            foreach (int s in new[] { -1, 1 }) Bx(m, "Gold edge", new Vector3(s * .76f, 2.1f, .26f), new Vector3(.02f, 4.2f, .02f), V.GoldLine, 0, false, null, 0, false);
            Sh(m, "Crest", K.Quad(.95f, .95f), ArchKit.Crest, new Vector3(0, 3.25f, .255f), Yaw(180), null, false, false);
            var title = Lettering.Build("SCALLYWAG", .2f, K.Brass, V.SoftGold); title.SetParent(m, false); title.localPosition = new Vector3(0, 2.45f, .26f); title.gameObject.AddComponent<VipOffice.Keep>();
            var sub = Lettering.Build("SKYDECK", .1f, K.Brass, null); sub.SetParent(m, false); sub.localPosition = new Vector3(0, 2.15f, .26f); sub.gameObject.AddComponent<VipOffice.Keep>();
        }
        static void Cocktail(Transform p, Vector3 at)
        {
            Sh(p, "Coupe", K.Turned("coupe", new[] { new Vector2(0, 0), new Vector2(.035f, 0), new Vector2(.004f, .01f), new Vector2(.004f, .09f), new Vector2(.05f, .12f), new Vector2(.052f, .13f), new Vector2(0, .1f) }, 18), K.Crystal, at);
            Sh(p, "Cocktail", K.Turned("coupe fill", new[] { new Vector2(0, .1f), new Vector2(.045f, .122f), new Vector2(0, .122f) }, 16), K.Brandy, at);
        }
        static void Candle(Transform p, Vector3 at)
        {
            Sh(p, "Hurricane", K.Turned("hurricane", new[] { new Vector2(0, 0), new Vector2(.05f, 0), new Vector2(.055f, .16f), new Vector2(0, .16f) }, 16), K.Crystal, at, null, null, false, false);
            Sh(p, "Candle", K.Turned("candle flame", new[] { new Vector2(0, 0), new Vector2(.02f, 0), new Vector2(.022f, .05f), new Vector2(0, .05f) }, 10), V.Candle, at, null, null, false, false);
        }

        // ---------------------------------------------------------------- DJ stage and dance floor
        Transform stageRing;
        void Stage()
        {
            var s = Group("DJ stage", Vector3.zero);
            var plat = V.RoundedRect(21, 15, 31, 21.2f, 2, 8);
            Sh(s, "Stage", V.Prism("stage", plat, null, 0, .9f), K.Lacquer, Vector3.zero, null, null, true);
            Sh(s, "Stage edge gold", K.Tube("stage edge", Lift(V.Offset(plat, .01f), 0), .018f, 6, true), V.GoldLine, new Vector3(0, .88f, 0), null, null, false, false);
            Sh(s, "Stage edge violet", K.Tube("stage edge low", Lift(V.Offset(plat, .01f), 0), .012f, 6, true), V.Violet, new Vector3(0, .05f, 0), null, null, false, false);
            for (int i = 0; i < 4; i++)
            {
                float y = .225f * (i + 1);
                Bx(s, "Stage step", new Vector3(20.75f - (3 - i) * .32f, y / 2, 16.7f), new Vector3(.34f, y, 2.4f), K.Lacquer, .005f, true);
                Bx(s, "Step light", new Vector3(20.6f - (3 - i) * .32f, y + .002f, 16.7f), new Vector3(.02f, .004f, 2.3f), V.GoldLine, 0, false, null, 0, false);
            }
            // the booth: a curved front with an LED waveform and the S crest, the decks and mixer on top
            var bc = new Vector2(26, 19.6f);
            var boothFace = K.Lit("DJ booth face", new Color(.02f, .02f, .025f), .8f, 0);
            Sh(s, "Booth front", V.Band("booth front", bc, 2.55f, 2.7f, 232, 308, .9f, 2.0f, 32), boothFace, Vector3.zero, null, null, true);
            booth = K.Screen("DJ booth LED", WaveTex(), 1.2f);
            Sh(s, "Booth LED", V.Band("booth led", bc, 2.71f, 2.72f, 236, 304, 1.05f, 1.85f, 32), booth, Vector3.zero, null, null, false, false).gameObject.AddComponent<VipOffice.Keep>();
            Sh(s, "Booth top", V.Band("booth top", bc, 1.9f, 2.78f, 228, 312, 2.0f, 2.06f, 32), K.Marble, Vector3.zero);
            var deck = K.Turned("turntable", new[] { new Vector2(0, 0), new Vector2(.17f, 0), new Vector2(.17f, .02f), new Vector2(0, .02f) }, 28);
            foreach (int sx in new[] { -1, 1 })
            {
                Bx(s, "Deck plinth", new Vector3(26 + sx * .65f, 2.09f, 17.25f), new Vector3(.5f, .05f, .4f), K.Iron, .01f);
                Sh(s, "Platter", deck, K.Iron, new Vector3(26 + sx * .65f, 2.115f, 17.25f));
                Sh(s, "Platter light", K.Ring(.165f, .004f, 32, 6), V.Cyan, new Vector3(26 + sx * .65f, 2.12f, 17.25f), null, null, false, false);
            }
            Bx(s, "Mixer", new Vector3(26, 2.1f, 17.25f), new Vector3(.38f, .07f, .36f), K.Iron, .01f);
            for (int i = 0; i < 6; i++) Bx(s, "Fader", new Vector3(25.88f + i * .045f, 2.14f, 17.2f), new Vector3(.012f, .012f, .05f), V.SoftGold, 0, false, null, 0, false);
            Bx(s, "Laptop", new Vector3(26, 2.11f, 17.65f), new Vector3(.34f, .015f, .24f), K.Iron, .005f, false, Quaternion.Euler(0, 0, 0));
            Bx(s, "Laptop screen", new Vector3(26, 2.23f, 17.78f), new Vector3(.34f, .22f, .01f), K.Iron, .005f, false, Quaternion.Euler(-15, 0, 0));
            djDecks = new[] { World(new Vector3(25.35f, 2.13f, 17.25f)), World(new Vector3(26f, 2.15f, 17.25f)), World(new Vector3(26.65f, 2.13f, 17.25f)) };
            // the LED wall behind the DJ, speaker line arrays, and a halo ring of moving lights overhead
            Bx(s, "LED wall frame", new Vector3(26, 3.2f, 20.85f), new Vector3(8.3f, 4.2f, .2f), K.Iron, .02f, true);
            ledWall = K.Screen("LED wall", SkylineTex(), 1.4f);
            var wall = Sh(s, "LED wall", K.Quad(8, 3.9f), ledWall, new Vector3(26, 3.2f, 20.74f), null, null, false, false); wall.gameObject.AddComponent<VipOffice.Keep>();
            foreach (int sx in new[] { -1, 1 })
            {
                Bx(s, "Sub", new Vector3(26 + sx * 4.4f, 1.35f, 19.6f), new Vector3(1.1f, .9f, .9f), K.Iron, .03f, true);
                for (int i = 0; i < 6; i++) Bx(s, "Line array", new Vector3(26 + sx * 4.4f, 2.05f + i * .36f, 19.6f), new Vector3(.9f, .3f, .7f), K.Iron, .03f, false, Quaternion.Euler(-i * 2.5f, 0, 0));
                Bx(s, "Grille", new Vector3(26 + sx * 4.4f, 2.95f, 19.24f), new Vector3(.8f, 2.1f, .02f), K.Lit("Speaker grille", new Color(.04f, .04f, .045f), .3f, 0), .005f);
            }
            stageRing = Group("Halo", new Vector3(26, 0, 18.2f), 0, moving);
            Sh(stageRing, "Halo truss", K.Ring(4.6f, .12f, 72, 10), K.Iron, new Vector3(0, 6.2f, 0));
            Sh(stageRing, "Halo light", K.Ring(4.6f, .03f, 72, 6), V.GoldLine, new Vector3(0, 6.06f, 0), null, null, false, false);
            Sh(stageRing, "Halo inner light", K.Ring(3.9f, .02f, 72, 6), V.Violet, new Vector3(0, 6.1f, 0), null, null, false, false);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                    Sh(s, "Halo post", K.Tube("halo post", new List<Vector3> { new(0, .9f, 0), new(0, 6.2f, 0) }, .07f, 10), K.Iron, new Vector3(26 + sx * 2.7f, 0, 18.2f + sz * 2.7f));
            Color[] tones = { new(.6f, .3f, 1f), new(.25f, .8f, 1f), new(1f, .75f, .45f), new(.3f, 1f, .85f) };
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45 * Mathf.Deg2Rad; var at = new Vector3(Mathf.Cos(a) * 4.3f, 5.95f, Mathf.Sin(a) * 4.3f);
                var head = Group("Moving head", at, 0, stageRing);
                Sh(head, "Yoke", K.Turned("mover", new[] { new Vector2(0, -.32f), new Vector2(.11f, -.32f), new Vector2(.13f, -.1f), new Vector2(.08f, 0), new Vector2(0, 0) }, 16), K.Iron, Vector3.zero);
                var l = K.Lamp(head, new Vector3(0, -.35f, 0), 900, 26, tones[i % tones.Length], LightType.Spot, Vector3.down, 14);
                movers.Add(head); stageLights.Add(l);
            }
            // the dance floor: dark glass over LED tiles, a slow restrained pulse
            var dance = V.RoundedRect(13, 7.8f, 33, 14.6f, 1.2f, 6);
            danceFloor = K.Lit("Dance floor glass", new Color(.03f, .03f, .04f), .95f, 0);
            danceFloor.SetTexture("_EmissiveColorMap", DanceTex()); danceFloor.EnableKeyword("_EMISSIVE_COLOR_MAP");
            UnityEngine.Rendering.HighDefinition.HDMaterial.SetUseEmissiveIntensity(danceFloor, true);
            UnityEngine.Rendering.HighDefinition.HDMaterial.SetEmissiveIntensity(danceFloor, 1.2f, UnityEngine.Rendering.HighDefinition.EmissiveIntensityUnit.Nits);
            danceFloor.SetTextureScale("_EmissiveColorMap", Vector2.one / 1.2f); danceFloor.SetTextureScale("_BaseColorMap", Vector2.one / 1.2f);
            try { UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(danceFloor); } catch { }
            Sh(s, "Dance floor", V.Prism("dance floor", dance, null, -.02f, .015f, true, false, true), danceFloor, Vector3.zero, null, null, false, true).gameObject.AddComponent<VipOffice.Keep>();
            Sh(s, "Dance floor edge", K.Tube("dance edge", Lift(V.Offset(dance, .01f), 0), .012f, 6, true), V.GoldLine, new Vector3(0, .01f, 0), null, null, false, false);
        }
        Material booth; internal Vector3[] djDecks;
        static Texture2D WaveTex()
        {
            int W = 512, H = 64; var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "booth wave" }; var px = new Color[W * H];
            for (int x = 0; x < W; x++) { float amp = (Mathf.PerlinNoise(x * .06f, 0) * .7f + Mathf.PerlinNoise(x * .3f, 3) * .3f) * (H * .45f); for (int y = 0; y < H; y++) { float d = Mathf.Abs(y - H / 2f); var c = d < amp ? Color.Lerp(new Color(.55f, .25f, 1f), new Color(.25f, .8f, 1f), d / Mathf.Max(1, amp)) * (d < amp - 1 ? .7f : 1.2f) : Color.black; if (x % 4 == 0) c *= .25f; px[y * W + x] = c; } }
            t.SetPixels(px); t.Apply(true); return t;
        }
        // The LED wall: a skyline of light at dusk, equaliser bars and the S, drawn once and scrolled.
        static Texture2D SkylineTex()
        {
            int W = 1024, H = 512; var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "LED skyline" }; var px = new Color[W * H]; var rng = new System.Random(7);
            var heights = new float[W]; float x0 = 0; while (x0 < W) { int w = 14 + rng.Next(40); float h = 80 + (float)rng.NextDouble() * 280; for (int x = (int)x0; x < Mathf.Min(W, x0 + w); x++) heights[x] = h; x0 += w + 2; }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float v = y / (float)H; var sky = Color.Lerp(new Color(.25f, .05f, .35f), new Color(.02f, .02f, .08f), v);
                var c = sky * .8f;
                if (y < heights[x]) { c = new Color(.03f, .02f, .06f); if ((x % 9 < 4) && (y % 14 < 6) && Mathf.PerlinNoise(x * .3f, y * .2f) > .45f) c = Color.Lerp(new Color(.4f, .3f, 1f), new Color(.2f, .9f, 1f), Mathf.PerlinNoise(x * .05f, 1)) * 1.2f; }
                float grid = (x % 8 == 0 || y % 8 == 0) ? .55f : 1f;
                px[y * W + x] = c * grid;
            }
            t.SetPixels(px); t.Apply(true); return t;
        }
        static Texture2D DanceTex()
        {
            int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "dance tiles" }; var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float fx = x / (float)N, fy = y / (float)N; bool edge = fx < .04f || fy < .04f; px[y * N + x] = edge ? new Color(.6f, .45f, 1f) * .5f : new Color(.15f, .12f, .3f) * (.4f + .6f * Mathf.Sin(fx * 3.14f) * Mathf.Sin(fy * 3.14f)); }
            t.SetPixels(px); t.Apply(true); return t;
        }

        // ---------------------------------------------------------------- lounges between the bar and the pool
        void Lounges()
        {
            var l = Group("Pool lounges", Vector3.zero);
            ArcSofa(l, "Sunken lounge south", new Vector2(4.2f, -8.4f), 2.15f, 110, 250, V.Mink);
            ArcSofa(l, "Sunken lounge north", new Vector2(4.2f, .9f), 2.15f, 110, 250, V.Charcoal);
            foreach (float z in new[] { -12.2f, -7.6f, -3.0f, 1.6f })
                Daybed(l, "Poolside daybed", new Vector3(9.6f, 0, z), 90, V.Ivory);
            Planter(l, new Vector3(4.6f, 0, -3.8f), 1.2f, 12, true);
            Planter(l, new Vector3(-1.0f, 0, -14.8f), 1.2f, 27, true);
            Planter(l, new Vector3(-.4f, 0, 5.8f), 1.1f, 31, false);
        }
        // A curved velvet sectional round a marble drum table; each place is a seat facing the table.
        void ArcSofa(Transform p, string name, Vector2 c, float r, float a0, float a1, Material fabric)
        {
            var g = Group(name, Vector3.zero, 0, p);
            Sh(g, "Sofa base", V.Band(name + " base", c, r, r + .95f, a0, a1, .06f, .36f, 40), fabric, Vector3.zero, null, null, true);
            Sh(g, "Sofa plinth", V.Band(name + " plinth", c, r + .05f, r + .9f, a0 + .5f, a1 - .5f, 0, .06f, 40), K.DarkBronze, Vector3.zero);
            Sh(g, "Sofa light", K.Tube(name + " light", Lift(V.Arc(c, r + .02f, a0 + 1, a1 - 1, 40), 0), .01f, 6), V.SoftGold, new Vector3(0, .03f, 0), null, null, false, false);
            Sh(g, "Seat cushion", V.Band(name + " seat", c, r + .02f, r + .72f, a0 + .3f, a1 - .3f, .36f, .5f, 40), fabric, Vector3.zero);
            Sh(g, "Back", V.Band(name + " back", c, r + .72f, r + .95f, a0, a1, .36f, .92f, 40), fabric, Vector3.zero, null, null, true);
            Sh(g, "Back roll", K.Tube(name + " roll", Lift(V.Arc(c, r + .84f, a0, a1, 40), 0), .11f, 12), fabric, new Vector3(0, .92f, 0));
            var rng = new System.Random(name.GetHashCode());
            for (float a = a0 + 12; a < a1 - 8; a += 22)
            {
                var at = new Vector3(c.x + Mathf.Cos(a * Mathf.Deg2Rad) * (r + .62f), .66f, c.y + Mathf.Sin(a * Mathf.Deg2Rad) * (r + .62f));
                var face = Quaternion.LookRotation(new Vector3(c.x, 0, c.y) - new Vector3(at.x, 0, at.z)) * Quaternion.Euler(-12, (float)rng.NextDouble() * 20 - 10, 0);
                Bx(g, "Pillow", at, new Vector3(.48f, .42f, .14f), rng.NextDouble() < .5 ? V.Charcoal : V.Stone, .07f, false, face, .03f);
            }
            for (float a = a0 + 15; a < a1 - 10; a += 26)
            {
                var at = new Vector3(c.x + Mathf.Cos(a * Mathf.Deg2Rad) * (r + .38f), 0, c.y + Mathf.Sin(a * Mathf.Deg2Rad) * (r + .38f));
                var s = Group("Sofa place", at, Quaternion.LookRotation(new Vector3(c.x - at.x, 0, c.y - at.z)).eulerAngles.y, g).gameObject.AddComponent<Seat>();
                s.pose = SeatPose.Sofa; s.facing = 0; s.positions = new[] { new Vector3(0, .5f, -.05f) }; s.entry = s.exit = new Vector3(0, 0, .75f);
            }
            // the drum table: marble top on a bronze drum, a candle, a cigar box and an ashtray
            var t = Group(name + " table", new Vector3(c.x, 0, c.y), 0, g);
            Sh(t, "Drum", K.Turned("drum table", new[] { new Vector2(0, 0), new Vector2(.55f, 0), new Vector2(.55f, .4f), new Vector2(0, .4f) }, 40), K.Bronze, Vector3.zero);
            Sh(t, "Drum top", K.Turned("drum top", new[] { new Vector2(0, .4f), new Vector2(.62f, .4f), new Vector2(.62f, .45f), new Vector2(0, .45f) }, 40), K.Marble, Vector3.zero);
            K.Collider(t, new Vector3(0, .22f, 0), new Vector3(1.1f, .45f, 1.1f));
            Candle(t, new Vector3(.15f, .45f, .1f)); F.Ashtray(t, new Vector3(-.2f, .45f, -.1f));
            Bx(t, "Cigar box", new Vector3(-.12f, .49f, .22f), new Vector3(.24f, .07f, .16f), K.Ebony, .01f);
            if (rng.NextDouble() < .7) Champagne(t, new Vector3(.3f, .45f, -.2f));
        }
        void Daybed(Transform p, string name, Vector3 at, float yaw, Material cushion)
        {
            var g = Group(name, at, yaw, p);   // sitter faces +z
            Bx(g, "Plinth", new Vector3(0, .16f, 0), new Vector3(1.55f, .32f, 2.1f), V.WhiteLeather, .04f);
            Bx(g, "Plinth light", new Vector3(0, .02f, 1.06f), new Vector3(1.45f, .02f, .01f), V.SoftGold, 0, false, null, 0, false);
            Bx(g, "Mattress", new Vector3(0, .42f, .1f), new Vector3(1.48f, .2f, 1.9f), cushion, .06f, false, null, .03f);
            var back = Group("Back", new Vector3(0, .5f, -.75f), 0, g); back.localRotation = Quaternion.Euler(-28, 0, 0);
            Bx(back, "Back cushion", new Vector3(0, .25f, -.05f), new Vector3(1.45f, .55f, .16f), cushion, .06f, false, null, .03f);
            foreach (int s in new[] { -1, 1 }) Bx(g, "Pillow", new Vector3(s * .38f, .72f, -.55f), new Vector3(.5f, .4f, .14f), V.Charcoal, .07f, false, Quaternion.Euler(-20, s * 8, 0), .03f);
            Sh(g, "Towel", K.Tube("towel roll", new List<Vector3> { new(-.25f, 0, 0), new(.25f, 0, 0) }, .06f, 12), V.Towel, new Vector3(0, .58f, .75f));
            K.Collider(g, new Vector3(0, .3f, 0), new Vector3(1.55f, .6f, 2.1f)); g.GetChild(g.childCount - 1).gameObject.layer = 2;
            var seat = Group("Daybed seat", Vector3.zero, 0, g).gameObject.AddComponent<Seat>(); seat.pose = SeatPose.Lounge; seat.facing = 0;
            seat.positions = new[] { new Vector3(-.36f, .55f, -.1f), new Vector3(.36f, .55f, -.1f) }; seat.entry = seat.exit = new Vector3(-1.2f, 0, 0);
            // a gold side table with a candle
            Sh(g, "Side table", K.Turned("gold side", new[] { new Vector2(0, 0), new Vector2(.18f, 0), new Vector2(.18f, .5f), new Vector2(0, .5f) }, 24), V.Gold, new Vector3(1.05f, 0, -.5f));
            Candle(g, new Vector3(1.05f, .5f, -.5f));
        }

        // ---------------------------------------------------------------- cabanas
        void Cabanas()
        {
            var c = Group("Cabanas", Vector3.zero);
            for (int i = 0; i < 3; i++) Cabana(c, new Vector3(1.6f + i * 4.6f, 0, 14.2f), i);
        }
        void Cabana(Transform p, Vector3 at, int i)
        {
            var g = Group("Cabana", at, 180, p);   // open towards the pool (south)
            Bx(g, "Platform", new Vector3(0, .06f, 0), new Vector3(3.9f, .12f, 3.5f), V.Teak, .02f, true);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                {
                    Sh(g, "Post", K.Turned("cabana post", new[] { new Vector2(0, 0), new Vector2(.05f, 0), new Vector2(.04f, 2.75f), new Vector2(0, 2.75f) }, 12), V.Gold, new Vector3(sx * 1.85f, .12f, sz * 1.65f));
                    K.Collider(g, new Vector3(sx * 1.85f, 1.5f, sz * 1.65f), new Vector3(.12f, 2.8f, .12f));
                }
            Bx(g, "Roof frame", new Vector3(0, 2.92f, 0), new Vector3(3.9f, .12f, 3.5f), V.Teak, .02f);
            Bx(g, "Canopy", new Vector3(0, 3.0f, 0), new Vector3(3.7f, .05f, 3.3f), V.Ivory, .02f, false, null, .06f);
            Bx(g, "Roof light", new Vector3(0, 2.855f, 0), new Vector3(3.6f, .01f, .02f), V.SoftGold, 0, false, null, 0, false);
            // curtains gathered at the back posts and drawn at the sides
            foreach (int sx in new[] { -1, 1 })
            {
                Sh(g, "Side curtain", K.Drape(3.1f, 2.7f, 5, .06f), V.Ivory, new Vector3(sx * 1.85f, .14f, 0), Yaw(90), null);
                Sh(g, "Tied curtain", K.Drape(.6f, 2.7f, 2, .09f), V.Ivory, new Vector3(sx * 1.5f, .14f, -1.65f), null);
            }
            Sh(g, "Back curtain", K.Drape(3.6f, 2.7f, 6, .05f), V.Ivory, new Vector3(0, .14f, -1.68f), null);
            Daybed(g, "Cabana daybed", new Vector3(0, .12f, -.15f), 0, V.Stone);
            OfficeKit.Lamp(g, new Vector3(0, 2.6f, 0), 220, 4, OfficeKit.Candle);
        }

        // ---------------------------------------------------------------- the Scallywag VIP terrace
        internal Transform vipGate;
        void Vip()
        {
            const float h = 1.0f; var v = Group("Scallywag VIP terrace", Vector3.zero);
            // its plan: the deck south-east of x 8 and z -15, inset from the deck edge
            var inner = V.Offset(outline, -.05f); int n = inner.Count, start = -1;
            bool In(Vector2 q) => q.x >= 8 && q.y <= -15;
            for (int i = 0; i < n; i++) if (In(inner[i]) && !In(inner[(i - 1 + n) % n])) { start = i; break; }
            var south = new List<Vector2>(); if (start >= 0) for (int k = 0; k < n; k++) { var q = inner[(start + k) % n]; if (In(q)) south.Add(q); else break; }
            var plan = new List<Vector2> { new(8, -15), new(8, south.Count > 0 ? south[0].y : -25.5f) };
            plan.AddRange(south); plan.Add(new Vector2(south.Count > 0 ? south[south.Count - 1].x : 39.9f, -15));
            Sh(v, "VIP terrace", V.Prism("vip terrace", plan, null, 0, h), V.Paving, Vector3.zero, null, null, true);
            Sh(v, "VIP edge light", K.Tube("vip edge", Lift(new List<Vector2> { new(8, -15.02f), new(39.8f, -15.02f) }, 0), .015f, 6), V.GoldLine, new Vector3(0, h - .06f, 0), null, null, false, false);
            // steps up from the pool deck, the gate at the top
            for (int i = 0; i < 5; i++) { float y = h / 5 * (i + 1); Bx(v, "VIP step", new Vector3(8 - (4 - i) * .42f - .21f, y / 2, -19), new Vector3(.42f, y, 3.0f), V.Paving, .004f, true); Bx(v, "Step light", new Vector3(8 - (4 - i) * .42f - .41f, y + .002f, -19), new Vector3(.02f, .004f, 2.9f), V.GoldLine, 0, false, null, 0, false); }
            V.Balustrade(v, "VIP glass", new List<Vector2> { new(8.06f, -20.55f), new(8.06f, plan[1].y + .1f) }, h, false);
            V.Balustrade(v, "VIP glass", new List<Vector2> { new(8.06f, -15.06f), new(8.06f, -17.45f) }, h, false);
            V.Balustrade(v, "VIP glass", new List<Vector2> { new(8.06f, -15.06f), new(39.8f, -15.06f) }, h, false);
            var shrunk = V.Offset(plan, -.1f); var outer = new List<Vector2>(); for (int i = 1; i < shrunk.Count - 1; i++) outer.Add(shrunk[i]);
            V.Balustrade(v, "VIP outer glass", outer, h, false);
            vipGate = Group("VIP gate", new Vector3(8.06f, h, -19), 0, moving);
            for (int s = -1; s <= 1; s += 2)
            {
                var hinge = Group(s < 0 ? "Gate leaf south" : "Gate leaf north", new Vector3(0, 0, s * 1.45f), 0, vipGate);
                Bx(hinge, "Gate glass", new Vector3(0, .55f, -s * .72f), new Vector3(.03f, 1.06f, 1.4f), V.Glass, 0, true, null, 0, false);
                Bx(hinge, "Gate rail", new Vector3(0, 1.1f, -s * .72f), new Vector3(.05f, .04f, 1.44f), K.Brass, .015f);
                var crest = Sh(hinge, "Gate crest", K.Quad(.32f, .32f), ArchKit.Crest, new Vector3(-.02f, .62f, -s * .72f), Yaw(90), null, false, false);
                var door = hinge.gameObject.AddComponent<SwingDoor>(); door.angle = -s * 92; door.manual = true; door.centre = World(new Vector3(8, h, -19)); door.reach = 2.6f;
                hinge.gameObject.AddComponent<Rigidbody>().isKinematic = true; gateLeaves.Add(door);
            }
            // the private bar at the west end, three stools
            var pb = Group("VIP bar", new Vector3(10.6f, h, -23.6f), 90, v);   // counter runs along z; guests sit east of it
            Bx(pb, "Counter", new Vector3(0, .53f, 0), new Vector3(3.0f, 1.06f, .6f), K.Marble, .02f, true);
            Bx(pb, "Counter top", new Vector3(0, 1.08f, .05f), new Vector3(3.2f, .05f, .8f), K.Marble, .015f);
            Bx(pb, "Counter light", new Vector3(0, .07f, .31f), new Vector3(2.9f, .015f, .01f), V.GoldLine, 0, false, null, 0, false);
            Bx(pb, "Back cabinet", new Vector3(0, .55f, -1.35f), new Vector3(3.0f, 1.1f, .45f), K.Ebony, .01f, true);
            var vrng = new System.Random(5);
            for (float x = -1.3f; x <= 1.3f; x += .2f) F.Bottle(pb, new Vector3(x, 1.1f, -1.35f), vrng.Next(4), vrng);
            for (int i = -1; i <= 1; i++) F.Stool(pb, "VIP stool", new Vector3(i * .95f, 0, .95f), 180);
            Decanter2(pb, new Vector3(.8f, 1.105f, 0)); F.Tumbler(pb, new Vector3(.5f, 1.105f, .1f), true); F.Tumbler(pb, new Vector3(-.4f, 1.105f, .05f), true);
            // two leather lounge pods facing the city
            ArcSofaLeather(v, "VIP pod west", new Vector2(18.5f, -21.0f), h, K.EspressoPlain, K.Espresso);
            ArcSofaLeather(v, "VIP pod east", new Vector2(26.0f, -21.0f), h, K.EspressoPlain, K.Espresso);
            // the cigar lounge at the east end: wingbacks round a fire table, a humidor cabinet, a pergola of bronze slats
            var cl = Group("VIP cigar lounge", new Vector3(33.0f, h, -19.8f), 0, v);
            Bx(cl, "Rug", new Vector3(0, .012f, 0), new Vector3(5.4f, .024f, 4.6f), K.Wool, .01f);
            Bx(cl, "Fire table", new Vector3(0, .2f, 0), new Vector3(1.6f, .4f, .9f), K.Marble, .02f, true);
            Bx(cl, "Fire", new Vector3(0, .405f, 0), new Vector3(1.1f, .02f, .12f), V.Candle, 0, false, null, 0, false);
            fireLight = K.Lamp(cl, new Vector3(0, .7f, 0), 420, 4.5f, new Color(1f, .55f, .25f));
            F.Wingback(cl, "VIP wingback", new Vector3(-1.75f, 0, -.9f), 62, K.Cognac, K.CognacPlain);
            F.Wingback(cl, "VIP wingback", new Vector3(-1.75f, 0, .9f), 118, K.Cognac, K.CognacPlain);
            F.Wingback(cl, "VIP wingback", new Vector3(1.75f, 0, -.9f), -62, K.Cognac, K.CognacPlain);
            F.Wingback(cl, "VIP wingback", new Vector3(1.75f, 0, .9f), -118, K.Cognac, K.CognacPlain);
            foreach (var at in new[] { new Vector3(-2.3f, 0, 0), new Vector3(2.3f, 0, 0) })
            {
                Sh(cl, "Side table", K.Turned("gold side", new[] { new Vector2(0, 0), new Vector2(.18f, 0), new Vector2(.18f, .5f), new Vector2(0, .5f) }, 24), V.Gold, at);
                F.Ashtray(cl, at + Vector3.up * .5f); F.Tumbler(cl, at + new Vector3(.08f, .5f, .1f), true);
            }
            Bx(cl, "Humidor cabinet", new Vector3(0, .8f, -2.55f), new Vector3(1.6f, 1.6f, .5f), K.Ebony, .02f, true);
            Bx(cl, "Humidor glass", new Vector3(0, .95f, -2.29f), new Vector3(1.4f, 1.1f, .02f), K.Smoked, 0, false, null, 0, false);
            for (int r = 0; r < 3; r++) for (int i = -2; i <= 2; i++) Bx(cl, "Cigar box", new Vector3(i * .26f, .52f + r * .36f, -2.45f), new Vector3(.22f, .08f, .3f), r % 2 == 0 ? K.Cedar : K.CognacPlain, .008f);
            Bx(cl, "Humidor light", new Vector3(0, 1.48f, -2.32f), new Vector3(1.3f, .01f, .02f), V.SoftGold, 0, false, null, 0, false);
            for (int i = -4; i <= 4; i++) Bx(cl, "Pergola slat", new Vector3(i * .62f, 3.1f, 0), new Vector3(.08f, .2f, 5.0f), K.DarkBronze, .01f);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) { Bx(cl, "Pergola post", new Vector3(sx * 2.6f, 1.55f, sz * 2.3f), new Vector3(.12f, 3.1f, .12f), K.DarkBronze, .02f, true); }
            Bx(cl, "Pergola beam", new Vector3(0, 3.24f, -2.3f), new Vector3(5.4f, .12f, .12f), K.DarkBronze, .01f);
            Bx(cl, "Pergola beam", new Vector3(0, 3.24f, 2.3f), new Vector3(5.4f, .12f, .12f), K.DarkBronze, .01f);
            K.Lamp(cl, new Vector3(0, 2.9f, 0), 520, 6, OfficeKit.Warm, LightType.Spot, Vector3.down, 100);
            Planter(v, new Vector3(14.2f, h, -24.6f), 1.2f, 5, true);
            Planter(v, new Vector3(30.2f, h, -16.2f), 1.1f, 9, true);
            Planter(v, new Vector3(22.3f, h, -24.4f), 1.0f, 17, false);
            vipSpots = new[] { World(new Vector3(18.5f, h, -21)), World(new Vector3(26, h, -21)) };
        }
        internal Vector3[] vipSpots; Light fireLight; readonly List<SwingDoor> gateLeaves = new();
        static void Decanter2(Transform p, Vector3 at) => F.Decanter(p, at);
        // A curved leather pod (a half-round banquette) facing north-east over the pool and the bay.
        void ArcSofaLeather(Transform p, string name, Vector2 c, float baseY, Material plain, Material tuft)
        {
            var g = Group(name, new Vector3(0, baseY, 0), 0, p);
            float r = 1.75f, a0 = 150, a1 = 330;   // the open side faces north-east
            Sh(g, "Pod base", V.Band(name + " base", c, r, r + .9f, a0, a1, .05f, .38f, 40), plain, Vector3.zero, null, null, true);
            Sh(g, "Pod plinth", V.Band(name + " plinth", c, r + .05f, r + .85f, a0 + .5f, a1 - .5f, 0, .05f, 40), K.DarkBronze, Vector3.zero);
            Sh(g, "Pod seat", V.Band(name + " seat", c, r + .02f, r + .7f, a0 + .3f, a1 - .3f, .38f, .5f, 40), plain, Vector3.zero);
            Sh(g, "Pod back", V.Band(name + " back", c, r + .68f, r + .9f, a0, a1, .38f, 1.0f, 40), tuft, Vector3.zero, null, null, true);
            Sh(g, "Pod roll", K.Tube(name + " roll", Lift(V.Arc(c, r + .79f, a0, a1, 40), 0), .11f, 12), plain, new Vector3(0, 1.0f, 0));
            Sh(g, "Pod light", K.Tube(name + " light", Lift(V.Arc(c, r + .02f, a0 + 1, a1 - 1, 40), 0), .01f, 6), V.SoftGold, new Vector3(0, .025f, 0), null, null, false, false);
            for (float a = a0 + 15; a < a1 - 10; a += 30)
            {
                var at = new Vector3(c.x + Mathf.Cos(a * Mathf.Deg2Rad) * (r + .38f), 0, c.y + Mathf.Sin(a * Mathf.Deg2Rad) * (r + .38f));
                var s = Group("Pod place", at, Quaternion.LookRotation(new Vector3(c.x - at.x, 0, c.y - at.z)).eulerAngles.y, g).gameObject.AddComponent<Seat>();
                s.pose = SeatPose.Sofa; s.facing = 0; s.positions = new[] { new Vector3(0, .5f, -.05f) }; s.entry = s.exit = new Vector3(0, 0, .75f);
            }
            var t = Group(name + " table", new Vector3(c.x, 0, c.y), 0, g);
            Sh(t, "Drum", K.Turned("drum table", new[] { new Vector2(0, 0), new Vector2(.55f, 0), new Vector2(.55f, .4f), new Vector2(0, .4f) }, 40), K.Bronze, Vector3.zero);
            Sh(t, "Drum top", K.Turned("drum top", new[] { new Vector2(0, .4f), new Vector2(.62f, .4f), new Vector2(.62f, .45f), new Vector2(0, .45f) }, 40), K.Marble, Vector3.zero);
            K.Collider(t, new Vector3(0, .22f, 0), new Vector3(1.1f, .45f, 1.1f));
            Champagne(t, new Vector3(.2f, .45f, .1f)); F.Ashtray(t, new Vector3(-.2f, .45f, -.1f)); Candle(t, new Vector3(-.15f, .45f, .25f));
        }

        // ---------------------------------------------------------------- gardens
        void Gardens()
        {
            var g = Group("Gardens", Vector3.zero);
            // palms in planters round the deck and along the pool's north side
            foreach (var at in new[] { new Vector3(-6.5f, 0, -19.5f), new Vector3(2.5f, 0, -21.5f), new Vector3(36.5f, 0, 16.0f), new Vector3(36.0f, 0, 9.0f), new Vector3(12.6f, 0, 18.8f), new Vector3(16.5f, 0, 19.6f) })
                Planter(g, at, 1.4f, at.x * 3 + at.z, true);
        }
    }
}

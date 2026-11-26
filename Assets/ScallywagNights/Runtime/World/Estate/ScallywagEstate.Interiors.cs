// Inside the podium. Plan (podium metres, +Z north to SE 4th Street, +X east; floor at 1.2 m):
//   Grand lobby  x -18..20, triple height to 16.2 m, wrapped round the HQ core (x -0.5..10.5, z -5.5..5.5): Deco
//                marble floor with the crest at its heart, ten fluted black marble columns with gilt capitals, coffered
//                walnut ceiling, four crystal chandeliers, walnut panelling with gilt reveals, a mezzanine gallery (west
//                and south) reached by twin grand stairs beside the core, reception and concierge desks, leather and
//                velvet seating on Deco rugs, paintings and bronzes, brass elevators with a holographic directory, and
//                the scenic glass elevator to the Skydeck (south-east corner).
//   Members' Room  x -32..-18: bar and back bar of whisky, humidor, fireplace with Chesterfields, velvet booths,
//                a grand piano. Quiet, low, warm.
//   ThaiKy's studio  x 20..32: brass-lettered smoked-glass front on the lobby; waiting room, the studio with two
//                stations, a consultation room, and behind a bookcase that slides away, the office where ThaiKy keeps
//                what he hears.
using UnityEngine;
using ScallywagNights.Game;
using K = ScallywagNights.World.ArchKit;

namespace ScallywagNights.World
{
    public sealed partial class ScallywagEstate
    {
        static Mesh quad;
        static Mesh Quad => quad ? quad : quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        // A flat picture facing `yaw` (0 = facing +Z), centred at c.
        Transform Panel(Transform p, string n, Vector3 c, float w, float h, float yaw, Material m) => K.Shape(p, n, Quad, c, m, Quaternion.Euler(0, yaw + 180, 0), new Vector3(w, h, 1));
        Transform FloorPanel(Transform p, string n, Vector3 c, float w, float d, float yaw, Material m) => K.Shape(p, n, Quad, c, m, Quaternion.Euler(90, yaw, 0), new Vector3(w, d, 1));
        Transform Rot(Transform p, string n, Vector3 c, Vector3 s, Material m, Quaternion r, float bevel = .02f, bool solid = false) => K.Block(p, n, c, s, m, bevel, solid, r);
        static Material pianoBlack;
        static Material PianoBlack { get { if (!pianoBlack) { pianoBlack = new Material(Shader.Find("HDRP/Lit")) { name = "Piano lacquer" }; pianoBlack.SetColor("_BaseColor", new Color(.01f, .01f, .012f)); pianoBlack.SetFloat("_Smoothness", .96f); pianoBlack.SetFloat("_Metallic", 0); } return pianoBlack; } }

        // ---------- furniture ----------
        // A tufted three-seat sofa facing +Z (rotated by yaw), length along X.
        void Sofa(Transform p, Vector3 at, float yaw, float length, Material m)
        {
            var s = new GameObject("Sofa").transform; s.SetParent(p, false); s.localPosition = at; s.localRotation = Quaternion.Euler(0, yaw, 0);
            K.Block(s, "Plinth", new Vector3(0, .09f, 0), new Vector3(length, .18f, .92f), K.WalnutPlain, .02f);
            K.Block(s, "Seat", new Vector3(0, .32f, .04f), new Vector3(length - .5f, .2f, .78f), m, .08f, false);
            K.Block(s, "Back", new Vector3(0, .62f, -.36f), new Vector3(length, .62f, .22f), m, .09f, false);
            foreach (var x in new[] { -1, 1 }) K.Block(s, "Arm", new Vector3(x * (length / 2 - .13f), .5f, 0), new Vector3(.26f, .5f, .92f), m, .1f, false);
            for (float x = -length / 2 + .5f; x < length / 2 - .4f; x += 1.1f) K.Block(s, "Cushion", new Vector3(x + .25f, .46f, .06f), new Vector3(1.02f, .12f, .72f), m, .05f, false);
        }
        void Armchair(Transform p, Vector3 at, float yaw, Material m)
        {
            var s = new GameObject("Armchair").transform; s.SetParent(p, false); s.localPosition = at; s.localRotation = Quaternion.Euler(0, yaw, 0);
            K.Block(s, "Base", new Vector3(0, .2f, 0), new Vector3(.86f, .4f, .82f), m, .08f);
            K.Block(s, "Back", new Vector3(0, .62f, -.33f), new Vector3(.86f, .68f, .18f), m, .08f, false);
            foreach (var x in new[] { -1, 1 }) K.Block(s, "Arm", new Vector3(x * .37f, .52f, 0), new Vector3(.14f, .28f, .8f), m, .06f, false);
            foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) K.Block(s, "Foot", new Vector3(x * .36f, .02f, z * .34f), new Vector3(.05f, .06f, .05f), K.Gold, .01f, false);
        }
        void Table(Transform p, Vector3 at, float w, float d, float h, Material top)
        {
            K.Block(p, "Table top", at + Vector3.up * (h - .03f), new Vector3(w, .05f, d), top, .015f);
            K.Block(p, "Table base", at + Vector3.up * (h / 2 - .03f), new Vector3(w * .5f, h - .06f, d * .4f), K.Bronze, .03f, false);
        }
        void Lamp(Transform p, Vector3 at, float lumen = 260)
        {
            K.Shape(p, "Lamp base", K.Lathe("table lamp", new[] { new Vector2(.12f, 0), new Vector2(.14f, .04f), new Vector2(.05f, .1f), new Vector2(.11f, .3f), new Vector2(.03f, .45f), new Vector2(.02f, .5f) }, 24), at, K.Gold);
            K.Shape(p, "Lamp shade", K.Lathe("lamp shade", new[] { new Vector2(.22f, .45f), new Vector2(.15f, .7f) }, 24), at, K.Glow("shade", new Color(1f, .82f, .6f) * .9f));
            K.Lamp(p, at + Vector3.up * .58f, lumen * .8f, 4, K.Warm);
        }
        void Painting(Transform p, Vector3 c, float w, float h, float yaw, int seed)
        {
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            K.Block(p, "Picture frame", c, new Vector3(w + .24f, h + .24f, .08f), K.Gold, .03f, false, Quaternion.Euler(0, yaw, 0));
            Panel(p, "Painting", c + fwd * .045f, w, h, yaw, K.Painting(seed));
            K.Lamp(p, c + fwd * .5f + Vector3.up * (h / 2 + .3f), 45, 3.5f, K.Warm, LightType.Spot, -fwd + Vector3.down * 1.2f, 60);
        }
        // Bronze posts, a glass panel and a walnut rail between a and b (local, at floor height y).
        void Balustrade(Transform p, Vector3 a, Vector3 b)
        {
            var d = b - a; float len = new Vector2(d.x, d.z).magnitude; var mid = (a + b) / 2; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90;
            var r = Quaternion.Euler(0, yaw, 0);
            K.Block(p, "Balustrade glass", mid + Vector3.up * .55f, new Vector3(len, .9f, .03f), K.SmokedGlass, 0, true, r);
            K.Block(p, "Handrail", mid + Vector3.up * 1.06f, new Vector3(len + .05f, .07f, .1f), K.WalnutPlain, .02f, false, r);
            K.Block(p, "Shoe", mid + Vector3.up * .06f, new Vector3(len, .12f, .08f), K.Bronze, .02f, false, r);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f));
            for (int i = 0; i <= n; i++) K.Block(p, "Post", Vector3.Lerp(a, b, i / (float)n) + Vector3.up * .53f, new Vector3(.05f, 1.06f, .05f), K.Bronze, .01f, false);
        }
        void Column(Transform p, Vector3 at, float height)
        {
            K.Shape(p, "Column base", K.Lathe("column base", new[] { new Vector2(1.05f, 0), new Vector2(1.05f, .25f), new Vector2(.9f, .32f), new Vector2(.82f, .5f), new Vector2(.72f, .62f), new Vector2(0, .62f) }, 48), at, K.Gold, null, null, true);
            K.Shape(p, "Fluted column", K.Column(.66f, height - 1.8f), at + Vector3.up * .62f, K.BlackStone);
            K.Shape(p, "Capital", K.Lathe("capital", new[] { new Vector2(.68f, 0), new Vector2(.72f, .25f), new Vector2(.95f, .7f), new Vector2(1.05f, .78f), new Vector2(0, .78f) }, 48), at + Vector3.up * (height - 1.18f), K.Gold);
            K.Block(p, "Abacus", at + Vector3.up * (height - .2f), new Vector3(2.2f, .4f, 2.2f), K.BlackStone, .05f, false);
            var c = p.Find("Fluted column"); var col = (c ? c : p).gameObject; var cap = new GameObject("Column collider"); cap.transform.SetParent(p, false); cap.transform.localPosition = at + Vector3.up * height / 2;
            cap.AddComponent<CapsuleCollider>().radius = .7f; cap.GetComponent<CapsuleCollider>().height = height;
        }
        void Chandelier(Transform p, Vector3 ceiling, float drop, float scale, float lumen)
        {
            var c = new GameObject("Chandelier").transform; c.SetParent(p, false); c.localPosition = ceiling; c.localScale = Vector3.one * scale;
            K.Shape(c, "Ceiling rose", K.Lathe("rose", new[] { new Vector2(.6f, 0), new Vector2(.55f, -.1f), new Vector2(.2f, -.2f), new Vector2(0, -.22f) }, 32), Vector3.zero, K.Gold);
            K.Shape(c, "Chain", K.Lathe("chain", new[] { new Vector2(.03f, 0), new Vector2(.03f, -1) }, 8), Vector3.zero, K.Gold, null, new Vector3(1, drop - 1.4f, 1));
            var body = Vector3.down * (drop - 1.4f);
            K.Shape(c, "Stem", K.Lathe("chandelier stem", new[] { new Vector2(.12f, 0), new Vector2(.2f, -.3f), new Vector2(.08f, -.6f), new Vector2(.16f, -1.0f), new Vector2(.05f, -1.4f), new Vector2(0, -1.5f) }, 24), body, K.Gold);
            (float r, float y, int drops)[] tiers = { (2.1f, -.9f, 30), (1.5f, -.55f, 22), (.9f, -.25f, 14) };
            foreach (var (r, y, drops) in tiers)
            {
                K.Shape(c, "Ring", K.Lathe("ring " + r, new[] { new Vector2(r, 0), new Vector2(r + .05f, .04f), new Vector2(r, .1f), new Vector2(r - .05f, .04f), new Vector2(r, 0) }, 64), body + Vector3.up * y, K.Gold);
                for (int i = 0; i < drops; i++)
                {
                    float a = i / (float)drops * Mathf.PI * 2; var at = body + new Vector3(Mathf.Cos(a) * r, y - .12f, Mathf.Sin(a) * r);
                    K.Block(c, "Crystal", at, new Vector3(.05f, .2f, .05f), K.Crystal, .02f, false, Quaternion.Euler(0, a * Mathf.Rad2Deg, 45)).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (i % 2 == 0) K.Block(c, "Crystal strand", at + Vector3.down * .25f, new Vector3(.03f, .26f, .03f), K.Crystal, .01f, false).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            K.Lamp(c, body + Vector3.down * .6f, lumen * .55f, 24 * scale, K.Warm);
        }
        void Stair(Transform p, float x0, float x1, float zBottom, float zTop, float yBottom, float yTop)
        {
            int steps = Mathf.RoundToInt((yTop - yBottom) / .176f); float rise = (yTop - yBottom) / steps, run = (zTop - zBottom) / steps; float w = x1 - x0, cx = (x0 + x1) / 2;
            for (int i = 0; i < steps; i++)
            {
                float y = yBottom + (i + 1) * rise, z = zBottom + (i + .5f) * run;
                K.Block(p, "Stair tread", new Vector3(cx, y - .025f, z), new Vector3(w, .05f, Mathf.Abs(run) + .03f), K.Ivory, .01f);
                K.Block(p, "Stair riser", new Vector3(cx, y - rise / 2 - .025f, z - run / 2), new Vector3(w - .02f, rise, .03f), K.BlackStone, 0, false);
            }
            // closed stringers and the soffit, walnut
            float len = Mathf.Sqrt((zTop - zBottom) * (zTop - zBottom) + (yTop - yBottom) * (yTop - yBottom)); float pitch = Mathf.Atan2(yTop - yBottom, Mathf.Abs(zTop - zBottom)) * Mathf.Rad2Deg * (zTop < zBottom ? 1 : -1);
            var mid = new Vector3(cx, (yBottom + yTop) / 2 - .2f, (zBottom + zTop) / 2);
            foreach (var x in new[] { x0 - .08f, x1 + .08f })
            {
                Rot(p, "Stringer", new Vector3(x, mid.y + .15f, mid.z), new Vector3(.16f, .7f, len), K.WalnutPlain, Quaternion.Euler(pitch, 0, 0), .03f);
                Rot(p, "Stair rail", new Vector3(x, mid.y + 1.25f, mid.z), new Vector3(.08f, .07f, len), K.Gold, Quaternion.Euler(pitch, 0, 0), .02f);
                for (int i = 0; i <= steps; i += 3) K.Block(p, "Baluster", new Vector3(x, yBottom + i * rise + .6f, zBottom + i * run), new Vector3(.04f, 1.2f, .04f), K.Bronze, .01f, false);
                // under the stair: a walnut-panelled triangle (as a stepped wall, solid)
            }
            for (int i = 0; i < steps; i += 2)
            {
                float y = yBottom + i * rise, z = zBottom + (i + 1) * run;
                K.Block(p, "Under-stair panelling", new Vector3(cx, (yBottom + y + rise * 2) / 2 - .1f, z), new Vector3(w, Mathf.Max(.1f, y + rise * 2 - yBottom - .2f), Mathf.Abs(run) * 2), K.Walnut, .01f, false);
            }
        }

        // ---------- the grand lobby ----------
        void BuildLobby()
        {
            var L = lobby;
            // the core: walnut to 7 m, ivory marble above, two brass-doored elevators and the directory on its north face
            B(L, "Core (back)", new Vector3(5, FL + 3.5f, -.8f), new Vector3(11, 7, 9.4f), K.Walnut, .04f);
            foreach (var (a, b) in new[] { (-.5f, 1.7f), (3.3f, 6.7f), (8.3f, 10.5f) }) B(L, "Core (front)", new Vector3((a + b) / 2, FL + 3.5f, 4.7f), new Vector3(b - a, 7, 1.6f), K.Walnut, .03f);
            B(L, "Core over doors", new Vector3(5, FL + 5.3f, 4.7f), new Vector3(11, 3.4f, 1.6f), K.Walnut, .03f);
            B(L, "Core (upper)", new Vector3(5, (FL + 7 + CEIL) / 2, 0), new Vector3(11, CEIL - FL - 7, 11), K.Ivory, .04f);
            B(L, "Core gilt band", new Vector3(5, FL + 7, 0), new Vector3(11.1f, .14f, 11.1f), K.Gold, .02f, false);
            foreach (var x in new[] { 2.5f, 7.5f })
            {
                Frame(L, x - .8f, x + .8f, FL, FL + 2.7f, 5.56f, .16f, .12f, K.Gold);
                B(L, "Elevator car", new Vector3(x, FL + 1.4f, 4.2f), new Vector3(1.5f, .02f, 1.4f), K.DecoFloor, 0, false);
                B(L, "Car mirror", new Vector3(x, FL + 1.5f, 3.92f), new Vector3(1.5f, 2.5f, .02f), K.Mirror, 0, false);
                B(L, "Car rail", new Vector3(x, FL + .95f, 4.0f), new Vector3(1.4f, .05f, .06f), K.Gold, .02f, false);
                K.Lamp(L, new Vector3(x, FL + 2.6f, 4.5f), 60, 3, K.Warm);
                foreach (var s in new[] { -1, 1 })
                {
                    var leaf = B(L, "Elevator door", new Vector3(x + s * .4f, FL + 1.35f, 5.5f), new Vector3(.8f, 2.7f, .05f), K.Gold, .01f);
                    leaf.gameObject.AddComponent<SlideDoor>().travel = s * .78f;
                }
                Panel(L, "Floor dial", new Vector3(x, FL + 3.15f, 5.57f), .6f, .3f, 0, K.Crest);
            }
            // the holographic directory between the elevators
            Panel(L, "Directory glass", new Vector3(5, FL + 1.6f, 5.58f), 1.1f, 1.6f, 0, K.Glow("holo panel", new Color(.12f, .35f, .45f) * .5f));
            float ly = FL + 2.2f;
            foreach (var line in new[] { "DIRECTORY", "MEMBERS ROOM  W", "THAIKY  E", "SKYDECK LIFT  SE", "EXECUTIVE  UPPER" })
            {
                var t = Lettering.Build(line, .07f, K.Holo, null); t.SetParent(L, false); t.localPosition = new Vector3(5, ly, 5.6f); ly -= .22f;
            }
            // walls between the lobby and the wings: walnut to 6 m, plaster above
            Wall(L, "Members' Room wall", false, -18, -PZ, PZ, FL, FL + 6, .4f, K.Walnut, (-1.6f, 1.6f, FL, FL + 3.4f, false));
            B(L, "Upper wall W", new Vector3(-18, (FL + 6 + CEIL) / 2, 0), new Vector3(.4f, CEIL - FL - 6, PZ * 2), K.Plaster, .02f);
            Wall(L, "Studio wall", false, 20, -PZ, PZ, FL, FL + 6, .4f, K.Walnut, (2, 10, FL, FL + 4.2f, false));
            B(L, "Upper wall E", new Vector3(20, (FL + 6 + CEIL) / 2, 0), new Vector3(.4f, CEIL - FL - 6, PZ * 2), K.Plaster, .02f);
            // inner lining of the outer walls (walnut to 6 m) and a gilt line at 6 m all round
            B(L, "Lining S", new Vector3(1, FL + 3, -PZ + .4f), new Vector3(38, 6, .1f), K.Walnut, .01f, false);
            B(L, "Gilt line N", new Vector3(1, FL + 6, PZ - .38f), new Vector3(38, .1f, .06f), K.Gold, .01f, false);
            B(L, "Gilt line S", new Vector3(1, FL + 6, -PZ + .36f), new Vector3(38, .1f, .06f), K.Gold, .01f, false);
            // the crest inlaid in the floor before the elevators
            FloorPanel(L, "Floor crest", new Vector3(5, FL + .006f, 12.5f), 6.5f, 6.5f, 0, K.Crest);
            FloorPanel(L, "Crest ring", new Vector3(5, FL + .004f, 12.5f), 7.3f, 7.3f, 0, K.Gold);
            // columns
            foreach (var (x, z) in new[] { (-13f, -18f), (-8f, -18f), (8f, -18f), (18f, -18f), (-13f, -6f), (-13f, 6f), (-13f, 18f), (-6.5f, 19.5f), (8.5f, 19.5f), (17.5f, 18f) })
                Column(L, new Vector3(x, FL, z), CEIL - FL);
            // the mezzanine gallery (west and south) with its balustrade, and the twin stairs beside the core
            float my = FL + 6;
            B(L, "Mezzanine W", new Vector3(-15.5f, my - .25f, 2.5f), new Vector3(5, .5f, 41), K.BlackStone, .05f);
            B(L, "Mezzanine S", new Vector3(1, my - .25f, -20.5f), new Vector3(38, .5f, 5), K.BlackStone, .05f);
            B(L, "Gallery floor W", new Vector3(-15.5f, my + .005f, 2.5f), new Vector3(4.9f, .01f, 40.9f), K.WalnutPlain, 0, false);
            B(L, "Gallery floor S", new Vector3(1, my + .005f, -20.5f), new Vector3(37.9f, .01f, 4.9f), K.WalnutPlain, 0, false);
            B(L, "Gallery edge W", new Vector3(-13.02f, my - .25f, 2.5f), new Vector3(.06f, .52f, 41), K.Gold, .01f, false);
            B(L, "Gallery edge S", new Vector3(1, my - .25f, -17.98f), new Vector3(38, .52f, .06f), K.Gold, .01f, false);
            Balustrade(L, new Vector3(-13.1f, my, 23 - .5f), new Vector3(-13.1f, my, -17.9f));
            foreach (var (a, b) in new[] { (-13.1f, -5.3f), (-1.7f, 11.7f), (15.3f, 20f) }) Balustrade(L, new Vector3(a, my, -17.9f), new Vector3(b, my, -17.9f));
            foreach (var (x0, x1) in new[] { (-5.2f, -1.8f), (11.8f, 15.2f) })
            {
                Stair(L, x0, x1, 4.2f, -12, FL, my);
                B(L, "Stair landing", new Vector3((x0 + x1) / 2, my - .25f, -15), new Vector3(x1 - x0 + .3f, .5f, 6), K.BlackStone, .04f);
                B(L, "Landing floor", new Vector3((x0 + x1) / 2, my + .005f, -15), new Vector3(x1 - x0 + .2f, .01f, 5.9f), K.WalnutPlain, 0, false);
                foreach (var x in new[] { x0 - .1f, x1 + .1f }) Balustrade(L, new Vector3(x, my, -12), new Vector3(x, my, -17.9f));
            }
            // a coffered ceiling: walnut beams on a 4 m grid, gilt fillets, plaster panels
            B(L, "Lobby ceiling", new Vector3(1, CEIL + .2f, 0), new Vector3(38, .4f, PZ * 2), K.Plaster, 0, false);
            for (float x = -16; x <= 18.01f; x += 4) { B(L, "Ceiling beam", new Vector3(x, CEIL - .3f, 0), new Vector3(.42f, .6f, PZ * 2), K.WalnutPlain, .04f, false); B(L, "Beam fillet", new Vector3(x, CEIL - .61f, 0), new Vector3(.14f, .03f, PZ * 2), K.Gold, .01f, false); }
            for (float z = -20; z <= 20.01f; z += 4) B(L, "Ceiling beam", new Vector3(1, CEIL - .3f, z), new Vector3(38, .6f, .42f), K.WalnutPlain, .04f, false);
            // chandeliers
            Chandelier(L, new Vector3(1, CEIL - .6f, 15), 5.5f, 1.25f, 9000);
            Chandelier(L, new Vector3(-7.5f, CEIL - .6f, 1), 5.5f, 1f, 7000);
            Chandelier(L, new Vector3(15, CEIL - .6f, 1), 5.5f, 1f, 7000);
            Chandelier(L, new Vector3(5, CEIL - .6f, -12.5f), 4.5f, .9f, 6000);
            // wall sconces along both partitions
            foreach (var z in new[] { -14f, -4, 6, 16 })
            {
                foreach (var (x, dir) in new[] { (-17.78f, 1f), (19.78f, -1f) })
                {
                    K.Block(L, "Sconce plate", new Vector3(x, FL + 4.4f, z), new Vector3(.04f, .6f, .3f), K.Gold, .01f, false);
                    K.Block(L, "Sconce glass", new Vector3(x + dir * .14f, FL + 4.55f, z), new Vector3(.16f, .32f, .2f), K.Crystal, .03f, false);
                    K.Lamp(L, new Vector3(x + dir * .4f, FL + 4.6f, z), 260, 7, K.Warm);
                }
            }
            // reception (west) and concierge (east): walnut fronts with gilt flutes, marble tops
            Desk(L, new Vector3(-8.75f, FL, 12), 6.5f); Desk(L, new Vector3(13, FL, 12), 4f);
            B(L, "Reception screen", new Vector3(-8.75f, FL + 1.6f, 9.4f), new Vector3(7, 3.2f, .25f), K.Walnut, .03f);
            Crest(L, new Vector3(-8.75f, FL + 2.2f, 9.55f), 1.4f, 0);
            var rs = Lettering.Build("RECEPTION", .2f, K.Gold, null); rs.SetParent(L, false); rs.localPosition = new Vector3(-8.75f, FL + 1.1f, 12.43f);
            var cs = Lettering.Build("CONCIERGE", .2f, K.Gold, null); cs.SetParent(L, false); cs.localPosition = new Vector3(13, FL + 1.1f, 12.43f);
            // seating: a Chesterfield and two velvet chairs on a rug (west), two chairs by the studio (east)
            FloorPanel(L, "Rug", new Vector3(-8.2f, FL + .01f, .7f), 6.5f, 5.5f, 0, K.Rug);
            Sofa(L, new Vector3(-10.4f, FL, .7f), 90, 4.6f, K.Leather);
            Armchair(L, new Vector3(-6.2f, FL, -.6f), -90, K.Velvet); Armchair(L, new Vector3(-6.2f, FL, 2f), -90, K.Velvet);
            Table(L, new Vector3(-8.2f, FL, .7f), 1.3f, .8f, .42f, K.BlackStone);
            Table(L, new Vector3(-10.4f, FL, 3.6f), .5f, .5f, .6f, K.Ivory); Lamp(L, new Vector3(-10.4f, FL + .6f, 3.6f));
            FloorPanel(L, "Rug", new Vector3(16.5f, FL + .01f, 3.5f), 3.6f, 4.2f, 0, K.Rug);
            Armchair(L, new Vector3(16.5f, FL, 1.9f), 0, K.NavyVelvet); Armchair(L, new Vector3(16.5f, FL, 5.1f), 180, K.NavyVelvet);
            // the centre table under the north chandelier, with an arrangement of white flowers
            K.Shape(L, "Centre table", K.Lathe("centre table", new[] { new Vector2(.5f, 0), new Vector2(.35f, .1f), new Vector2(.25f, .75f), new Vector2(1.5f, .82f), new Vector2(1.5f, .9f), new Vector2(0, .9f) }, 48), new Vector3(1, FL, 17), K.BlackStone, null, null, true);
            K.Shape(L, "Urn", K.Lathe("urn", new[] { new Vector2(.2f, 0), new Vector2(.32f, .3f), new Vector2(.22f, .65f), new Vector2(.3f, .8f), new Vector2(0, .8f) }, 32), new Vector3(1, FL + .9f, 17), K.Bronze);
            K.Shape(L, "Topiary", K.Lathe("topiary", new[] { new Vector2(.001f, -.55f), new Vector2(.4f, -.42f), new Vector2(.55f, 0), new Vector2(.4f, .42f), new Vector2(.001f, .55f) }, 24), new Vector3(1, FL + 2.2f, 17), K.Hedge);
            // paintings and bronzes
            Painting(L, new Vector3(-17.72f, FL + 3, -9), 3.2f, 2.3f, 90, 11); Painting(L, new Vector3(-17.72f, FL + 3, 12), 3.2f, 2.3f, 90, 12);
            Painting(L, new Vector3(19.72f, FL + 3, -4), 2.6f, 2f, -90, 13); Painting(L, new Vector3(19.72f, FL + 3, 16), 2.6f, 2f, -90, 14);
            Painting(L, new Vector3(-.56f, FL + 3.4f, -1), 3.6f, 2.6f, -90, 15); Painting(L, new Vector3(10.56f, FL + 3.4f, -1), 3.6f, 2.6f, 90, 16);
            foreach (var x in new[] { -3.5f, 13.5f })
            {
                B(L, "Plinth", new Vector3(x, FL + .55f, 6.4f), new Vector3(.9f, 1.1f, .9f), K.BlackStone, .05f);
                K.Shape(L, "Bronze", K.Lathe("bronze form", new[] { new Vector2(.15f, 0), new Vector2(.32f, .3f), new Vector2(.12f, .7f), new Vector2(.38f, 1.2f), new Vector2(.05f, 1.75f), new Vector2(0, 1.8f) }, 40), new Vector3(x, FL + 1.1f, 6.4f), K.Bronze);
                K.Lamp(L, new Vector3(x, FL + 4.2f, 7.4f), 140, 6, K.Warm, LightType.Spot, new Vector3(0, -1, -.3f), 30);
            }
            // the Members' Room and studio signs on the lobby side
            var ms = Lettering.Build("THE MEMBERS' ROOM", .26f, K.Gold, K.Glow("letter halo", new Color(1f, .8f, .5f) * 1.6f)); ms.SetParent(L, false); ms.localPosition = new Vector3(-17.75f, FL + 4.1f, 0); ms.localRotation = Quaternion.Euler(0, 90, 0);
            foreach (var s in new[] { -1, 1 })
            {
                var leaf = B(L, "Members' door", new Vector3(-18, FL + 1.6f, s * .8f), new Vector3(1.6f, 3.2f, .06f), K.SmokedGlass, .01f, true, 90);
                leaf.gameObject.AddComponent<SlideDoor>().travel = -s * 1.5f;
            }
            // warm fill so the hall reads as lit rather than as pools under the chandeliers
            foreach (var (x, z) in new[] { (-8f, -12f), (14f, -8f), (-8f, 18f), (14f, 18f) }) K.Lamp(L, new Vector3(x, CEIL - 1.2f, z), 1400, 20, K.Warm);
        }

        void Desk(Transform p, Vector3 at, float length)
        {
            K.Block(p, "Desk body", at + new Vector3(0, .54f, 0), new Vector3(length, 1.08f, .85f), K.Walnut, .04f);
            K.Block(p, "Desk top", at + new Vector3(0, 1.12f, .05f), new Vector3(length + .14f, .08f, 1f), K.BlackStone, .02f, false);
            K.Block(p, "Desk kick", at + new Vector3(0, .06f, .4f), new Vector3(length, .12f, .08f), K.Gold, .01f, false);
            for (float x = -length / 2 + .3f; x < length / 2; x += .3f) K.Block(p, "Desk flute", at + new Vector3(x, .6f, .44f), new Vector3(.03f, .9f, .02f), K.Gold, .005f, false);
            Lamp(p, at + new Vector3(length / 2 - .5f, 1.16f, -.1f), 200);
        }

        // ---------- the Members' Room ----------
        void BuildLounge()
        {
            var L = new GameObject("The Members' Room").transform; L.SetParent(lobby, false);
            float h = 5.3f, cx = -25;
            B(L, "Parquet", new Vector3(cx, FL + .006f, 0), new Vector3(13.6f, .01f, PZ * 2 - .8f), K.WalnutPlain, 0, false);
            B(L, "Lounge ceiling", new Vector3(cx, FL + h + .2f, 0), new Vector3(14, .4f, PZ * 2), K.Plaster, 0);
            for (float z = -20; z <= 20.01f; z += 4) B(L, "Beam", new Vector3(cx, FL + h - .15f, z), new Vector3(14, .3f, .3f), K.WalnutPlain, .03f, false);
            B(L, "Panelling W", new Vector3(-31.6f, FL + h / 2, 0), new Vector3(.1f, h, PZ * 2 - .8f), K.Walnut, .01f, false);
            B(L, "Panelling N", new Vector3(cx, FL + h / 2, PZ - .42f), new Vector3(13.6f, h, .1f), K.Walnut, .01f, false);
            B(L, "Panelling S", new Vector3(cx, FL + h / 2, -PZ + .42f), new Vector3(13.6f, h, .1f), K.Walnut, .01f, false);
            // the bar: walnut front, marble top, bronze foot rail; a back bar of whisky lit from behind
            B(L, "Bar", new Vector3(cx, FL + .55f, -19.4f), new Vector3(9.6f, 1.1f, .7f), K.Walnut, .04f);
            B(L, "Bar top", new Vector3(cx, FL + 1.14f, -19.35f), new Vector3(9.9f, .07f, .9f), K.BlackStone, .02f, false);
            B(L, "Foot rail", new Vector3(cx, FL + .22f, -18.9f), new Vector3(9.4f, .05f, .05f), K.Gold, .02f, false);
            B(L, "Back bar", new Vector3(cx, FL + 1.8f, -22.35f), new Vector3(9.6f, 3.6f, .5f), K.DarkBronze, .03f);
            B(L, "Back bar glow", new Vector3(cx, FL + 1.9f, -22.08f), new Vector3(9.2f, 2.4f, .02f), K.Glow("back bar", new Color(1f, .7f, .4f) * .5f), 0, false);
            var amber = K.Glow("whisky", new Color(.9f, .45f, .12f) * .9f);
            for (int shelf = 0; shelf < 4; shelf++)
            {
                float y = FL + 1.0f + shelf * .62f;
                B(L, "Shelf", new Vector3(cx, y, -21.95f), new Vector3(9.2f, .03f, .3f), K.SmokedGlass, 0, false);
                for (float x = cx - 4.4f; x < cx + 4.4f; x += .2f) K.Shape(L, "Bottle", K.Lathe("bottle", new[] { new Vector2(.04f, 0), new Vector2(.045f, .2f), new Vector2(.015f, .27f), new Vector2(.012f, .33f), new Vector2(0, .33f) }, 10), new Vector3(x + Mathf.PerlinNoise(x, shelf) * .05f, y + .02f, -21.95f), amber);
            }
            for (float x = cx - 4; x <= cx + 4.01f; x += 1.6f)
            {
                K.Shape(L, "Bar stool", K.Lathe("stool", new[] { new Vector2(.25f, 0), new Vector2(.25f, .03f), new Vector2(.03f, .06f), new Vector2(.03f, .7f), new Vector2(.22f, .72f), new Vector2(.22f, .8f), new Vector2(0, .82f) }, 24), new Vector3(x, FL, -18.5f), K.Gold);
                K.Shape(L, "Stool seat", K.Lathe("stool seat", new[] { new Vector2(.21f, .74f), new Vector2(.2f, .82f), new Vector2(0, .84f) }, 24), new Vector3(x, FL, -18.5f), K.Leather);
            }
            for (float x = cx - 4; x <= cx + 4.01f; x += 2) K.Lamp(L, new Vector3(x, FL + h - .3f, -19.4f), 110, 5, K.Warm, LightType.Spot, Vector3.down, 50);
            // the fireplace on the west wall, with four Chesterfields drawn up to it
            var fp = new Vector3(-31.3f, FL, 0);
            B(L, "Fireplace surround", fp + new Vector3(.2f, 1.3f, 0), new Vector3(.7f, 2.6f, 3.6f), K.BlackStone, .06f);
            B(L, "Mantel", fp + new Vector3(.45f, 2.65f, 0), new Vector3(.5f, .12f, 3.9f), K.Gold, .02f, false);
            B(L, "Firebox", fp + new Vector3(.56f, .7f, 0), new Vector3(.02f, 1.1f, 1.7f), K.DarkBronze, 0, false);
            B(L, "Embers", fp + new Vector3(.62f, .32f, 0), new Vector3(.3f, .12f, 1.2f), K.Ember, .04f, false);
            foreach (var z in new[] { -.3f, .25f }) K.Shape(L, "Log", K.Lathe("log", new[] { new Vector2(.08f, -.5f), new Vector2(.09f, 0), new Vector2(.08f, .5f) }, 10), fp + new Vector3(.66f, .45f, z), K.WalnutPlain, Quaternion.Euler(90, 0, 0));
            var fire = K.Lamp(L, fp + new Vector3(1.2f, .7f, 0), 250, 8, new Color(1f, .55f, .25f)); L.gameObject.AddComponent<Fireplace>().glow = fire;
            Painting(L, fp + new Vector3(.62f, 3.9f, 0), 2.4f, 1.6f, 90, 21);
            FloorPanel(L, "Rug", new Vector3(-28, FL + .012f, 0), 5, 6, 0, K.Rug);
            Armchair(L, new Vector3(-28.8f, FL, -1.9f), -60, K.Leather); Armchair(L, new Vector3(-28.8f, FL, 1.9f), -120, K.Leather);
            Armchair(L, new Vector3(-26.2f, FL, -1.4f), -80, K.Leather); Armchair(L, new Vector3(-26.2f, FL, 1.4f), -100, K.Leather);
            Table(L, new Vector3(-27.6f, FL, 0), .7f, .7f, .48f, K.BlackStone);
            // velvet booths along the lobby wall
            foreach (var z in new[] { 6.5f, 11.5f, 16.5f })
            {
                Sofa(L, new Vector3(-18.75f, FL, z), -90, 3.2f, K.Velvet);
                Table(L, new Vector3(-20.1f, FL, z), .8f, 1.6f, .74f, K.BlackStone);
                Armchair(L, new Vector3(-21.5f, FL, z - .7f), 90, K.Velvet); Armchair(L, new Vector3(-21.5f, FL, z + .7f), 90, K.Velvet);
                Lamp(L, new Vector3(-20.1f, FL + .74f, z + .5f), 160);
            }
            // the grand piano
            var pn = new GameObject("Grand piano").transform; pn.SetParent(L, false); pn.localPosition = new Vector3(-25.5f, FL, 13.5f); pn.localRotation = Quaternion.Euler(0, 200, 0);
            K.Block(pn, "Case", new Vector3(0, .82f, .3f), new Vector3(1.5f, .34f, 2.0f), PianoBlack, .12f);
            K.Block(pn, "Case tail", new Vector3(.25f, .82f, 1.35f), new Vector3(1.0f, .34f, .6f), PianoBlack, .2f, false);
            K.Block(pn, "Lid", new Vector3(-.2f, 1.45f, .45f), new Vector3(1.45f, .03f, 2.1f), PianoBlack, .01f, false, Quaternion.Euler(0, 0, 38));
            K.Block(pn, "Lid prop", new Vector3(.45f, 1.25f, .4f), new Vector3(.02f, .55f, .02f), K.Gold, .005f, false, Quaternion.Euler(0, 0, -15));
            K.Block(pn, "Keys", new Vector3(0, .86f, -.83f), new Vector3(1.4f, .04f, .26f), K.Ivory, .005f, false);
            for (float x = -.65f; x < .66f; x += .07f) if (Mathf.Repeat(x * 14.3f, 7) % 3.5f > 1) K.Block(pn, "Black key", new Vector3(x, .895f, -.76f), new Vector3(.03f, .03f, .14f), PianoBlack, .003f, false);
            K.Block(pn, "Fallboard", new Vector3(0, .98f, -.68f), new Vector3(1.45f, .22f, .04f), PianoBlack, .01f, false);
            foreach (var (x, z) in new[] { (-.6f, -.5f), (.6f, -.5f), (.3f, 1.5f) }) K.Shape(pn, "Leg", K.Lathe("piano leg", new[] { new Vector2(.06f, 0), new Vector2(.07f, .1f), new Vector2(.05f, .5f), new Vector2(.08f, .66f), new Vector2(0, .66f) }, 16), new Vector3(x, 0, z), PianoBlack);
            K.Block(pn, "Bench", new Vector3(0, .5f, -1.45f), new Vector3(.9f, .08f, .35f), K.BlackLeather, .03f);
            foreach (var x in new[] { -.4f, .4f }) K.Block(pn, "Bench leg", new Vector3(x, .23f, -1.45f), new Vector3(.05f, .46f, .3f), PianoBlack, .01f, false);
            // humidor and a whisky cabinet on the north wall
            Cabinet(L, new Vector3(-29.5f, FL, 22.2f), 2.6f, 2.2f, K.Glow("humidor", new Color(1f, .75f, .5f) * .35f), "HUMIDOR");
            Cabinet(L, new Vector3(-22.5f, FL, 22.2f), 2.6f, 2.4f, amber, "RESERVE");
            // light
            foreach (var z in new[] { -16f, -6, 4, 14 }) K.Lamp(L, new Vector3(cx, FL + h - .4f, z), 650, 11, K.Warm);   // low, warm fill: a members' room is lit like a library
            Chandelier(L, new Vector3(cx, FL + h - .1f, -8), 1.6f, .55f, 1800);
            Chandelier(L, new Vector3(cx, FL + h - .1f, 9), 1.6f, .55f, 1800);
        }
        void Cabinet(Transform p0, Vector3 at0, float w, float h, Material contents, string label, float yaw = 0)
        {
            var p = new GameObject("Cabinet " + label).transform; p.SetParent(p0, false); p.localPosition = at0; p.localRotation = Quaternion.Euler(0, yaw, 0); var at = Vector3.zero;
            K.Block(p, "Cabinet", at + new Vector3(0, h / 2, 0), new Vector3(w, h, .55f), K.WalnutPlain, .03f);
            K.Block(p, "Cabinet glass", at + new Vector3(0, h / 2 + .1f, -.28f), new Vector3(w - .2f, h - .4f, .02f), K.SmokedGlass, 0, false);
            for (int r = 0; r < 4; r++) for (float x = -w / 2 + .25f; x < w / 2 - .2f; x += .22f)
                K.Block(p, "Cabinet item", at + new Vector3(x, .45f + r * (h - .6f) / 4, -.12f), new Vector3(.16f, .1f, .25f), contents, .01f, false);
            var t = Lettering.Build(label, .07f, K.Gold, null); t.SetParent(p, false); t.localPosition = at + new Vector3(0, h - .12f, -.29f); t.localRotation = Quaternion.Euler(0, 180, 0);
        }

        // ---------- ThaiKy's studio ----------
        void BuildStudio()
        {
            var S = new GameObject("ThaiKy's studio").transform; S.SetParent(lobby, false);
            float h = 4.2f, cx = 26;
            B(S, "Studio floor", new Vector3(cx, FL + .006f, 0), new Vector3(11.6f, .01f, PZ * 2 - .8f), K.WalnutPlain, 0, false);
            B(S, "Studio ceiling", new Vector3(cx, FL + h + .2f, 0), new Vector3(12, .4f, PZ * 2), K.Plaster, 0);
            foreach (var z in new[] { -21f, -15, -9, -3, 3, 9, 15, 21 }) B(S, "Beam", new Vector3(cx, FL + h - .12f, z), new Vector3(12, .24f, .24f), K.WalnutPlain, .02f, false);
            B(S, "Panelling E", new Vector3(31.6f, FL + h / 2, 0), new Vector3(.1f, h, PZ * 2 - .8f), K.Walnut, .01f, false);
            // the shopfront on the lobby: smoked glass either side of sliding doors, brass lettering lit from behind
            foreach (var (a, b) in new[] { (2f, 5f), (7f, 10f) }) B(S, "Shopfront glass", new Vector3(20, FL + 2.1f, (a + b) / 2), new Vector3(.04f, 4.2f, b - a), K.SmokedGlass, 0);
            foreach (var z in new[] { 2f, 5f, 7f, 10f }) B(S, "Shopfront mullion", new Vector3(20, FL + 2.1f, z), new Vector3(.18f, 4.2f, .1f), K.Gold, .02f, false);
            foreach (var s in new[] { -1, 1 }) { var leaf = B(S, "Studio door", new Vector3(20, FL + 1.5f, 6 + s * .5f), new Vector3(1f, 3f, .05f), K.SmokedGlass, .01f, true, 90); leaf.gameObject.AddComponent<SlideDoor>().travel = -s * .95f; }
            B(S, "Door head", new Vector3(20, FL + 3.6f, 6), new Vector3(.2f, 1.2f, 2), K.WalnutPlain, .02f);
            var sign = Lettering.Build("THAIKY", .55f, K.Gold, K.Glow("letter halo", new Color(1f, .8f, .5f) * 2f)); sign.SetParent(S, false); sign.localPosition = new Vector3(19.75f, FL + 5.1f, 6); sign.localRotation = Quaternion.Euler(0, -90, 0);
            var sub = Lettering.Build("TATTOO  ·  BY APPOINTMENT", .12f, K.Gold, null); sub.SetParent(S, false); sub.localPosition = new Vector3(19.75f, FL + 4.6f, 6); sub.localRotation = Quaternion.Euler(0, -90, 0);
            // partitions: waiting room (z 2..10) / studio (z -10..2) / consultation (z 10..23) / office (z -23..-10)
            Wall(S, "Studio partition", true, 10, 20.2f, 31.6f, FL, FL + h, .2f, K.Walnut, (24, 25.6f, FL, FL + 2.5f, false));
            Wall(S, "Studio partition", true, 2, 20.2f, 31.6f, FL, FL + h, .2f, K.Walnut, (24.5f, 27.5f, FL, FL + 3, false));
            Wall(S, "Studio partition", true, -10, 20.2f, 31.6f, FL, FL + h, .2f, K.Walnut, (28.9f, 30.5f, FL, FL + 2.5f, false));
            // waiting room
            Sofa(S, new Vector3(30.6f, FL, 6), -90, 3, K.BlackLeather); Armchair(S, new Vector3(27.2f, FL, 8.6f), 160, K.BlackLeather);
            Table(S, new Vector3(28.6f, FL, 6), .7f, 1.2f, .4f, K.BlackStone); Lamp(S, new Vector3(30.8f, FL, 8.9f), 180);
            Painting(S, new Vector3(31.52f, FL + 2.2f, 3.6f), .9f, 1.2f, -90, 31); Painting(S, new Vector3(31.52f, FL + 2.2f, 8.4f), .9f, 1.2f, -90, 32);
            Desk(S, new Vector3(23.4f, FL, 8.4f), 2.2f);
            var ws = Lettering.Build("THAIKY", .2f, K.Gold, null); ws.SetParent(S, false); ws.localPosition = new Vector3(26, FL + 3.1f, 9.88f); ws.localRotation = Quaternion.Euler(0, 180, 0);
            // the studio: two stations, mirrors, a supply cabinet, framed flash
            foreach (var z in new[] { -2.5f, -7.2f })
            {
                var c = new GameObject("Tattoo station").transform; c.SetParent(S, false); c.localPosition = new Vector3(25.5f, FL, z);
                K.Block(c, "Chair base", new Vector3(0, .3f, 0), new Vector3(.5f, .6f, .6f), K.DarkBronze, .05f);
                K.Block(c, "Chair seat", new Vector3(0, .68f, .1f), new Vector3(.66f, .14f, .8f), K.BlackLeather, .06f, false);
                K.Block(c, "Chair back", new Vector3(0, .98f, -.55f), new Vector3(.64f, .14f, .8f), K.BlackLeather, .06f, false, Quaternion.Euler(-40, 0, 0));
                K.Block(c, "Leg rest", new Vector3(0, .58f, .75f), new Vector3(.6f, .12f, .6f), K.BlackLeather, .05f, false, Quaternion.Euler(18, 0, 0));
                K.Block(c, "Arm rest", new Vector3(.7f, .82f, 0), new Vector3(.18f, .08f, .62f), K.BlackLeather, .03f, false);
                K.Shape(c, "Artist stool", K.Lathe("artist stool", new[] { new Vector2(.28f, 0), new Vector2(.04f, .06f), new Vector2(.04f, .5f), new Vector2(.2f, .52f), new Vector2(.19f, .6f), new Vector2(0, .61f) }, 20), new Vector3(1.2f, 0, .2f), K.BlackLeather);
                K.Block(c, "Work cart", new Vector3(1.45f, .45f, -.7f), new Vector3(.55f, .9f, .45f), K.DarkBronze, .03f);
                for (int i = 0; i < 6; i++) K.Block(c, "Tool", new Vector3(1.3f + (i % 3) * .14f, .93f, -.78f + (i / 3) * .16f), new Vector3(.05f, .06f, .12f), i % 2 == 0 ? K.Gold : K.Ivory, .01f, false);
                K.Block(c, "Lamp arm", new Vector3(.9f, 1.4f, -.2f), new Vector3(.03f, 1.2f, .03f), K.Gold, .01f, false, Quaternion.Euler(0, 0, 25));
                K.Shape(c, "Lamp head", K.Lathe("lamp head", new[] { new Vector2(.02f, .1f), new Vector2(.12f, 0), new Vector2(.12f, -.03f) }, 20), new Vector3(.55f, 1.95f, -.15f), K.Gold);
                K.Lamp(c, new Vector3(.45f, 1.85f, -.1f), 120, 4, new Color(1f, .9f, .78f), LightType.Spot, Vector3.down, 70);
                K.Block(c, "Mirror frame", new Vector3(-.1f, 1.8f, -1.45f), new Vector3(1.1f, 1.5f, .05f), K.Gold, .02f, false);
                Panel(c, "Mirror", new Vector3(-.1f, 1.8f, -1.42f), 1f, 1.4f, 0, K.Mirror);
            }
            Cabinet(S, new Vector3(30.9f, FL, -5), 2.2f, 2.2f, K.Glow("ink", new Color(.4f, .15f, .3f) * .6f), "INKS", 90);
            for (int i = 0; i < 4; i++) Painting(S, new Vector3(20.25f, FL + 2.2f, -1.2f - i * 2.1f), .8f, 1.1f, 90, 40 + i);
            K.Lamp(S, new Vector3(26, FL + h - .5f, -5), 650, 9, K.Warm); K.Lamp(S, new Vector3(23, FL + h - .5f, -8), 350, 6, K.Warm);
            K.Lamp(S, new Vector3(26, FL + h - .5f, 6), 500, 8, K.Warm);
            // consultation room
            K.Shape(S, "Consultation table", K.Lathe("round table", new[] { new Vector2(.35f, 0), new Vector2(.08f, .05f), new Vector2(.06f, .7f), new Vector2(.6f, .72f), new Vector2(.6f, .76f), new Vector2(0, .76f) }, 40), new Vector3(26, FL, 16.5f), K.WalnutPlain, null, null, true);
            Armchair(S, new Vector3(24.8f, FL, 16.5f), 90, K.BlackLeather); Armchair(S, new Vector3(27.2f, FL, 16.5f), -90, K.BlackLeather);
            Lamp(S, new Vector3(26.3f, FL + .76f, 16.2f), 200);
            for (int i = 0; i < 3; i++) Painting(S, new Vector3(23 + i * 3, FL + 2.3f, 22.5f), 1.2f, 1.6f, 180, 50 + i);
            K.Lamp(S, new Vector3(26, FL + h - .5f, 16.5f), 380, 7, K.Warm);
            // the bookcase that is a door (studio side of the office wall), and the office behind it
            var bc = B(S, "Bookcase door", new Vector3(29.7f, FL + 1.25f, -9.86f), new Vector3(1.6f, 2.5f, .3f), K.WalnutPlain, .02f);
            for (int r = 0; r < 4; r++) for (float x = -.65f; x < .66f; x += .09f) K.Block(bc, "Book", new Vector3(x, -1.0f + r * .6f + .14f, .16f), new Vector3(.06f, .26f + Mathf.PerlinNoise(x * 7, r) * .08f, .2f), r % 2 == 0 ? K.Leather : K.NavyVelvet, .005f, false);
            bc.gameObject.AddComponent<SlideDoor>().travel = 1.6f;
            foreach (var x in new[] { 22.4f, 26.2f }) B(S, "Bookcase", new Vector3(x, FL + 1.25f, -9.75f), new Vector3(2.4f, 2.5f, .3f), K.WalnutPlain, .02f, false);
            var O = new GameObject("ThaiKy's office").transform; O.SetParent(S, false);
            Desk(O, new Vector3(26, FL, -17.5f), 2.6f);
            Armchair(O, new Vector3(26, FL, -18.8f), 0, K.BlackLeather);
            B(O, "Intel wall", new Vector3(26, FL + 2.1f, -22.5f), new Vector3(7, 2.6f, .06f), K.WalnutPlain, .01f, false);
            var rnd = new System.Random(3);
            for (int i = 0; i < 18; i++) Panel(O, "Pinned photo", new Vector3(22.9f + (i % 6) * 1.2f + (float)rnd.NextDouble() * .3f, FL + 1.3f + (i / 6) * .75f + (float)rnd.NextDouble() * .2f, -22.46f), .34f, .44f, 0, K.Painting(60 + i));
            for (int i = 0; i < 8; i++)
            {
                var a = new Vector3(23.1f + i * .8f, FL + 1.5f + (i % 3) * .6f, -22.44f); var b = new Vector3(23.1f + (i + 3) % 8 * .8f, FL + 1.4f + ((i + 1) % 3) * .7f, -22.44f);
                var d = b - a; K.Block(O, "Red string", (a + b) / 2, new Vector3(d.magnitude, .008f, .005f), K.Glow("string", new Color(.8f, .05f, .05f) * .8f), 0, false, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
            }
            foreach (var (x, line) in new[] { (23.3f, "OCHO KINGS"), (26f, "SCALLYWAG INTEL"), (28.7f, "STREET WIRE") })
            {
                K.Block(O, "Monitor", new Vector3(x, FL + 1.5f, -17.25f), new Vector3(.92f, .56f, .04f), K.DarkBronze, .01f, false);
                Panel(O, "Screen", new Vector3(x, FL + 1.5f, -17.28f), .86f, .5f, 180, K.Glow("monitor", new Color(.15f, .4f, .55f) * .7f));
                var t = Lettering.Build(line, .06f, K.Holo, null); t.SetParent(O, false); t.localPosition = new Vector3(x, FL + 1.55f, -17.29f); t.localRotation = Quaternion.Euler(0, 180, 0);
            }
            B(O, "Safe", new Vector3(31, FL + .6f, -21.8f), new Vector3(.9f, 1.2f, .8f), K.DarkBronze, .05f);
            K.Block(O, "Safe dial", new Vector3(31, FL + .8f, -21.38f), new Vector3(.16f, .16f, .04f), K.Gold, .06f, false);
            K.Lamp(O, new Vector3(26, FL + h - .5f, -16), 380, 7, new Color(1f, .7f, .45f));
            K.Lamp(O, new Vector3(26, FL + 3.6f, -21.4f), 90, 4, K.Warm, LightType.Spot, new Vector3(0, -.3f, -1), 70);
        }

        void StaffInteriors()
        {
            var S = lobby;
            // ThaiKy at his first station, a client in the chair, one waiting; the studio's apprentice in the office
            var tk = Spawn(S, "thaiky", new Vector3(26.7f, FL, -2.3f), -90, "ThaiKy");
            if (tk) tk.AddComponent<SafeIdle>();
            Spawn(S, Civilian(11), new Vector3(25.5f, FL, -2.4f), 0, "Client in the chair", .68f);
            Spawn(S, Civilian(12), new Vector3(30.4f, FL, 6.4f), -90, "Waiting client", .45f);
            // the Members' Room: a bartender, guests by the fire and in the booths, two Scallywags at the bar, a pianist
            Spawn(S, Civilian(13), new Vector3(-25, FL, -21.3f), 0, "Bartender");
            Spawn(S, Civilian(14), new Vector3(-28.8f, FL, -1.9f), -60, "Member by the fire", .44f);
            Spawn(S, Civilian(15), new Vector3(-26.2f, FL, 1.4f), -100, "Member by the fire", .44f);
            Spawn(S, Civilian(16), new Vector3(-19.1f, FL, 11.5f), -90, "Member in a booth", .44f);
            Spawn(S, Civilian(17), new Vector3(-21.5f, FL, 10.8f), 90, "Member in a booth", .44f);
            Spawn(S, Scallywag(2), new Vector3(-23.3f, FL, -17.7f), 160, "Scallywag at the bar");
            Spawn(S, Scallywag(3), new Vector3(-24.5f, FL, -17.6f), 200, "Scallywag at the bar");
            Spawn(S, Civilian(18), new Vector3(-25.0f, FL, 14.86f), 200, "Pianist", .5f);
        }
    }

    // Small idle life for someone standing at work: a slow turn of the head and body now and then.
    internal sealed class SafeIdle : MonoBehaviour
    {
        float baseYaw, next, target;
        void Start() { baseYaw = transform.eulerAngles.y; next = Time.time + 3; }
        void Update()
        {
            if (Time.time > next) { next = Time.time + Random.Range(3f, 7f); target = Random.Range(-35f, 35f); }
            var y = Mathf.LerpAngle(transform.eulerAngles.y, baseYaw + target, 1 - Mathf.Exp(-1.5f * Time.deltaTime));
            transform.rotation = Quaternion.Euler(0, y, 0);
        }
    }
}

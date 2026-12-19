// The office's furniture and fittings, each modelled from turned, rounded, swept and tufted parts (see OfficeKit).
// Convention: a piece's local +z is the way its occupant faces; its origin is on the floor.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    internal sealed partial class VipOffice
    {
        static Vector2 P(float r, float y) => new(r, y);
        static Transform G(string n, Vector3 at, float yaw, Transform p) { var g = new GameObject(n).transform; g.SetParent(p, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0, yaw, 0); return g; }
        internal static Mesh Ball(float r) => OfficeKit.Turned($"ball {r:0.####}", Arc(r, 10), 14);
        static Vector2[] Arc(float r, int n) { var p = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n * Mathf.PI; p[i] = new Vector2(Mathf.Sin(t) * r, -Mathf.Cos(t) * r); } return p; }

        // ------------------------------------------------------------------ seating
        internal static Transform Chesterfield(Transform p, string name, Vector3 at, float yaw, Material tuft, Material plain, float L = 2.5f, int slots = 3)
        {
            var g = G(name, at, yaw, p); const float D = .98f;
            var foot = OfficeKit.Turned("bun", new[] { P(0, 0), P(.04f, 0), P(.055f, .025f), P(.05f, .06f), P(.035f, .075f), P(0, .08f) }, 18);
            foreach (float x in new[] { -L / 2 + .12f, 0, L / 2 - .12f }) foreach (float z in new[] { -D / 2 + .12f, D / 2 - .12f }) S(g, "Bun foot", foot, OfficeKit.Ebony, new(x, 0, z));
            B(g, "Base", new(0, .24f, 0), new(L, .32f, D - .04f), plain, .06f);
            B(g, "Back", new(0, .6f, -D / 2 + .13f), new(L, .44f, .26f), tuft, .08f);
            S(g, "Back roll", OfficeKit.Tube($"roll x {L}", new List<Vector3> { new(-L / 2 + .1f, 0, 0), new(L / 2 - .1f, 0, 0) }, .1f, 18), plain, new(0, .82f, -D / 2 + .14f));
            for (int s = -1; s <= 1; s += 2)
            {
                B(g, "Arm", new(s * (L / 2 - .13f), .6f, .02f), new(.26f, .44f, D - .06f), tuft, .08f);
                S(g, "Arm roll", OfficeKit.Tube($"roll z {D}", new List<Vector3> { new(0, 0, -D / 2 + .14f), new(0, 0, D / 2 - .03f) }, .105f, 18), plain, new(s * (L / 2 - .12f), .82f, 0));
                S(g, "Arm scroll", OfficeKit.Turned("scroll face", new[] { P(0, 0), P(.1f, 0), P(.1f, .01f), P(0, .012f) }, 24), plain, new(s * (L / 2 - .12f), .82f, D / 2 - .028f), Quaternion.Euler(90, 0, 0));
                S(g, "Nailheads", OfficeKit.Tube("nail arm", new List<Vector3> { new(0, 0, 0), new(0, .36f, 0) }, .007f, 6), OfficeKit.Brass, new(s * (L / 2 - .13f), .4f, D / 2 - .03f));
            }
            float inner = L - .52f, cw = inner / slots;
            var positions = new Vector3[slots];
            for (int i = 0; i < slots; i++)
            {
                float x = -inner / 2 + cw * (i + .5f);
                B(g, "Seat cushion", new(x, .47f, .11f), new(cw - .012f, .16f, D - .3f), plain, .06f, false, .025f);
                positions[i] = new(x, .53f, .1f);
            }
            S(g, "Nailhead trim", OfficeKit.Tube($"nail {L}", new List<Vector3> { new(-L / 2 + .03f, 0, 0), new(L / 2 - .03f, 0, 0) }, .007f, 6), OfficeKit.Brass, new(0, .11f, D / 2 - .03f));
            Solid(g, new(0, .45f, -.05f), new(L, .9f, D));
            var seat = G("Sofa seats", Vector3.zero, 0, g).gameObject.AddComponent<Seat>(); seat.pose = SeatPose.Sofa; seat.facing = 0;
            seat.positions = positions; seat.entry = seat.exit = new(0, 0, D / 2 + .62f);
            return g;
        }

        internal static Transform Wingback(Transform p, string name, Vector3 at, float yaw, Material tuft, Material plain, bool wings = true)
        {
            var g = G(name, at, yaw, p);
            var leg = OfficeKit.Turned("chair leg", new[] { P(0, 0), P(.016f, 0), P(.024f, .13f), P(0, .13f) }, 14);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) S(g, "Leg", leg, OfficeKit.Ebony, new(sx * .33f, 0, sz * .32f));
            B(g, "Seat frame", new(0, .23f, 0), new(.84f, .2f, .8f), plain, .045f);
            B(g, "Seat cushion", new(0, .39f, .06f), new(.6f, .13f, .66f), plain, .05f, false, .022f);
            var back = G("Back", new(0, .33f, -.31f), 0, g); back.localRotation = Quaternion.Euler(-9, 0, 0);
            float bh = wings ? .92f : .78f;
            B(back, "Back", new(0, bh / 2, 0), new(.72f, bh, .19f), tuft, .075f, false, .03f);
            if (wings) for (int s = -1; s <= 1; s += 2)
                    B(back, "Wing", new(s * .37f, bh * .64f, .17f), new(.12f, bh * .55f, .38f), tuft, .05f, false, 0, Yaw(-s * 14));
            for (int s = -1; s <= 1; s += 2)
            {
                B(g, "Arm", new(s * .36f, .46f, .04f), new(.13f, .28f, .7f), tuft, .05f);
                S(g, "Arm roll", OfficeKit.Tube("chair roll", new List<Vector3> { new(0, 0, -.26f), new(0, 0, .38f) }, .072f, 16), plain, new(s * .38f, .6f, 0));
                S(g, "Arm scroll", OfficeKit.Turned("chair scroll", new[] { P(0, 0), P(.072f, 0), P(.072f, .008f), P(0, .01f) }, 20), plain, new(s * .38f, .6f, .385f), Quaternion.Euler(90, 0, 0));
            }
            Solid(g, new(0, .55f, -.02f), new(.9f, 1.1f, .86f));
            var seat = G("Chair seat", Vector3.zero, 0, g).gameObject.AddComponent<Seat>(); seat.pose = SeatPose.Chair; seat.facing = 0;
            seat.positions = new[] { new Vector3(0, .47f, .06f) }; seat.entry = seat.exit = new(0, 0, .92f);
            return g;
        }

        internal static Transform ExecChair(Transform p, string name, Vector3 at, float yaw, Material tuft, Material plain, float backH = .82f, bool entryBehind = true)
        {
            var g = G(name, at, yaw, p);
            var spoke = OfficeKit.Tube("spoke", new List<Vector3> { new(0, .1f, 0), new(.3f, .065f, 0) }, .018f, 8);
            var caster = OfficeKit.Turned("caster", new[] { P(0, 0), P(.022f, 0), P(.028f, .022f), P(.022f, .045f), P(0, .045f) }, 12);
            for (int i = 0; i < 5; i++) { var q = Yaw(i * 72 + 18); S(g, "Spoke", spoke, OfficeKit.Iron, Vector3.zero, q); S(g, "Caster", caster, OfficeKit.Iron, q * new Vector3(.3f, 0, 0)); }
            S(g, "Hub", OfficeKit.Turned("hub", new[] { P(0, .08f), P(.05f, .08f), P(.05f, .12f), P(.03f, .14f), P(0, .14f) }, 16), OfficeKit.Iron, Vector3.zero);
            S(g, "Gas column", OfficeKit.Turned("column", new[] { P(0, .13f), P(.026f, .13f), P(.026f, .41f), P(0, .41f) }, 14), OfficeKit.Bronze, Vector3.zero);
            B(g, "Mechanism", new(0, .42f, 0), new(.26f, .04f, .26f), OfficeKit.Iron, .01f);
            B(g, "Seat", new(0, .475f, .02f), new(.56f, .11f, .54f), plain, .045f, false, .022f);
            var back = G("Back", new(0, .54f, -.25f), 0, g); back.localRotation = Quaternion.Euler(-10, 0, 0);
            B(back, "Back", new(0, backH / 2 + .03f, 0), new(.54f, backH, .11f), tuft, .05f, false, .03f);
            if (backH > .7f) B(back, "Head cushion", new(0, backH + .02f, .05f), new(.44f, .14f, .07f), plain, .035f, false, .012f);
            S(g, "Back spine", OfficeKit.Tube("spine", new List<Vector3> { new(0, .43f, -.08f), new(0, .5f, -.24f), new(0, .62f, -.3f) }, .022f, 8), OfficeKit.Iron, Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = new List<Vector3> { new(s * .3f, .47f, -.16f), new(s * .31f, .66f, -.14f), new(s * .31f, .665f, .14f), new(s * .3f, .5f, .2f) };
                S(g, "Arm", OfficeKit.Tube("arm " + s, arm, .013f, 8), OfficeKit.Iron, Vector3.zero);
                B(g, "Arm pad", new(s * .31f, .68f, 0), new(.07f, .03f, .34f), plain, .012f);
            }
            Solid(g, new(0, .6f, -.04f), new(.62f, 1.2f, .62f));
            var seat = G("Chair seat", Vector3.zero, 0, g).gameObject.AddComponent<Seat>(); seat.pose = SeatPose.Chair; seat.facing = 0;
            seat.positions = new[] { new Vector3(0, .52f, .03f) }; seat.entry = seat.exit = entryBehind ? new Vector3(0, 0, -.86f) : new Vector3(0, 0, .82f);
            return g;
        }

        internal static Transform Ottoman(Transform p, string name, Vector3 at, float yaw, Material tuft, Vector3 size)
        {
            var g = G(name, at, yaw, p); float hx = size.x / 2 - .03f, hz = size.z / 2 - .03f;
            var leg = OfficeKit.Tube("ottoman leg", new List<Vector3> { new(0, 0, 0), new(0, .3f, 0) }, .011f, 8);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) S(g, "Leg", leg, OfficeKit.Iron, new(sx * hx, 0, sz * hz));
            var rect = new List<Vector3> { new(-hx, 0, -hz), new(-hx, 0, hz), new(hx, 0, hz), new(hx, 0, -hz) };
            S(g, "Stretcher", OfficeKit.Tube($"ott rect {hx:0.##} {hz:0.##}", rect, .009f, 8, true), OfficeKit.Iron, new(0, .07f, 0));
            S(g, "Frame", OfficeKit.Tube($"ott rect {hx:0.##} {hz:0.##}", rect, .009f, 8, true), OfficeKit.Iron, new(0, .3f, 0));
            B(g, "Cushion", new(0, .3f + size.y / 2, 0), size, tuft, .05f, false, .03f);
            Solid(g, new(0, .26f, 0), new(size.x, .52f, size.z));
            var seat = G("Ottoman seat", Vector3.zero, 0, g).gameObject.AddComponent<Seat>(); seat.pose = SeatPose.Bench; seat.facing = 0;
            seat.positions = new[] { new Vector3(0, .3f + size.y + .01f, 0) }; seat.entry = seat.exit = new(0, 0, size.z / 2 + .55f);
            return g;
        }

        internal static Transform Stool(Transform p, string name, Vector3 at, float yaw)
        {
            var g = G(name, at, yaw, p);
            S(g, "Base", OfficeKit.Turned("stool base", new[] { P(0, 0), P(.22f, 0), P(.22f, .014f), P(.07f, .04f), P(0, .045f) }, 28), OfficeKit.Iron, Vector3.zero);
            S(g, "Column", OfficeKit.Turned("stool column", new[] { P(0, .03f), P(.028f, .03f), P(.024f, .66f), P(0, .66f) }, 14), OfficeKit.Brass, Vector3.zero);
            S(g, "Foot ring", OfficeKit.Ring(.2f, .011f, 36, 8), OfficeKit.Brass, new(0, .3f, 0));
            for (int i = 0; i < 3; i++) S(g, "Ring spoke", OfficeKit.Tube("ring spoke", new List<Vector3> { new(.02f, 0, 0), new(.19f, 0, 0) }, .008f, 6), OfficeKit.Brass, new(0, .3f, 0), Yaw(i * 120 + 90));
            S(g, "Seat", OfficeKit.Turned("stool seat", new[] { P(0, .66f), P(.17f, .66f), P(.205f, .69f), P(.21f, .75f), P(.19f, .79f), P(.12f, .805f), P(0, .81f) }, 28), OfficeKit.BlackHide, Vector3.zero);
            var backArc = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float a = Mathf.Lerp(-55, 55, i / 10f) * Mathf.Deg2Rad; backArc.Add(new(Mathf.Sin(a) * .19f, 0, -Mathf.Cos(a) * .19f)); }
            S(g, "Back rail", OfficeKit.Tube("stool back", backArc, .012f, 8), OfficeKit.Brass, new(0, 1.0f, 0));
            foreach (int s in new[] { -1, 1 }) S(g, "Back post", OfficeKit.Tube("stool post", new List<Vector3> { new(0, 0, 0), new(0, .2f, -.01f) }, .01f, 6), OfficeKit.Brass, new(s * .1f, .8f, -.17f));
            B(g, "Back pad", new(0, 1.0f, -.2f), new(.3f, .09f, .035f), OfficeKit.BlackHide, .015f, false, 0, null);
            Solid(g, new(0, .5f, 0), new(.44f, 1.0f, .44f));
            var seat = G("Stool seat", Vector3.zero, 0, g).gameObject.AddComponent<Seat>(); seat.pose = SeatPose.Stool; seat.facing = 0;
            seat.positions = new[] { new Vector3(0, .8f, 0) }; seat.entry = seat.exit = new(0, 0, -.75f);
            return g;
        }

        // ------------------------------------------------------------------ tables and cabinets
        internal static void CoffeeTable(Transform p, Vector3 at)
        {
            var g = G("Coffee table", at, 0, p);
            B(g, "Marble top", new(0, .42f, 0), new(1.7f, .05f, .95f), OfficeKit.Marble, .014f);
            var rect = new List<Vector3> { new(-.78f, 0, -.41f), new(-.78f, 0, .41f), new(.78f, 0, .41f), new(.78f, 0, -.41f) };
            S(g, "Brass frame", OfficeKit.Tube("coffee rect", rect, .014f, 10, true), OfficeKit.Brass, new(0, .385f, 0));
            S(g, "Brass stretcher", OfficeKit.Tube("coffee rect", rect, .014f, 10, true), OfficeKit.Brass, new(0, .06f, 0));
            foreach (var c in rect) S(g, "Leg", OfficeKit.Tube("coffee leg", new List<Vector3> { new(0, 0, 0), new(0, .385f, 0) }, .014f, 10), OfficeKit.Brass, c);
            B(g, "Lower shelf", new(0, .08f, 0), new(1.5f, .025f, .76f), OfficeKit.Ebony, .006f);
            Solid(g, new(0, .22f, 0), new(1.7f, .44f, .95f));
            // a crystal decanter and two glasses on a tray, an ashtray with a resting cigar, books, a small bronze
            var tray = G("Tray", new(-.4f, .445f, .05f), 15, g);
            B(tray, "Tray", new(0, .008f, 0), new(.46f, .016f, .3f), OfficeKit.Bronze, .006f);
            Decanter(tray, new(-.1f, .016f, 0)); Tumbler(tray, new(.09f, .016f, -.07f), true); Tumbler(tray, new(.13f, .016f, .07f), false);
            Ashtray(g, new(.25f, .445f, -.18f)); Books(g, new(.45f, .445f, .2f), 3, 7);
            Sculpture(g, new(.62f, .445f, -.22f), .22f);
        }
        internal static void SideTable(Transform p, Vector3 at, bool lamp)
        {
            var g = G("Side table", at, 0, p);
            S(g, "Marble top", OfficeKit.Turned("side top", new[] { P(0, .54f), P(.27f, .54f), P(.28f, .55f), P(.28f, .565f), P(.27f, .575f), P(0, .575f) }, 36), OfficeKit.Marble, Vector3.zero);
            S(g, "Ring", OfficeKit.Ring(.25f, .009f, 36, 8), OfficeKit.Iron, new(0, .53f, 0));
            S(g, "Low ring", OfficeKit.Ring(.22f, .008f, 36, 8), OfficeKit.Iron, new(0, .1f, 0));
            for (int i = 0; i < 3; i++) S(g, "Leg", OfficeKit.Tube("side leg", new List<Vector3> { new(.25f, .53f, 0), new(.21f, 0, 0) }, .01f, 8), OfficeKit.Iron, Vector3.zero, Yaw(i * 120));
            Solid(g, new(0, .29f, 0), new(.56f, .58f, .56f));
            if (lamp) TableLamp(g, new(0, .575f, 0), .8f); else { Vase(g, new(.05f, .575f, 0), 1, .7f); Books(g, new(-.08f, .575f, .05f), 2, 3); }
        }
        internal static void Credenza(Transform p, Vector3 at, float L)
        {
            var g = G("Credenza", at, 0, p);
            B(g, "Plinth", new(0, .05f, -.02f), new(L - .1f, .1f, .44f), OfficeKit.Lacquer, .005f);
            B(g, "Body", new(0, .45f, 0), new(L, .7f, .5f), OfficeKit.Ebony, .012f, true);
            int doors = 4; float dw = (L - .06f) / doors;
            for (int i = 0; i < doors; i++)
            {
                float x = -L / 2 + .03f + dw * (i + .5f);
                B(g, "Door", new(x, .45f, .255f), new(dw - .015f, .6f, .02f), OfficeKit.Ebony, .006f);
                B(g, "Door inlay", new(x, .45f, .266f), new(dw - .14f, .48f, .004f), OfficeKit.Lacquer, .002f);
                S(g, "Pull", OfficeKit.Tube("cred pull", new List<Vector3> { new(0, -.09f, 0), new(0, -.09f, .03f), new(0, .09f, .03f), new(0, .09f, 0) }, .007f, 8), OfficeKit.Brass, new(x + (i % 2 == 0 ? dw / 2 - .06f : -dw / 2 + .06f), .5f, .27f));
            }
            B(g, "Marble top", new(0, .82f, .01f), new(L + .04f, .04f, .54f), OfficeKit.Marble, .01f);
            Books(g, new(-1.6f, .84f, .02f), 5, 11); Sculpture(g, new(1.55f, .84f, 0), .42f); Vase(g, new(-1.0f, .84f, .05f), 2, 1.3f);
            B(g, "Cigar box", new(.95f, .885f, .05f), new(.3f, .09f, .22f), OfficeKit.Ebony, .01f);
            B(g, "Cigar box lid inlay", new(.95f, .931f, .05f), new(.2f, .003f, .13f), OfficeKit.Brass, .001f);
        }
        internal static void Sideboard(Transform p, Vector3 at, float L)
        {
            var g = G("Sideboard", at, 0, p);
            var leg = OfficeKit.Turned("sideboard leg", new[] { P(0, 0), P(.018f, 0), P(.026f, .16f), P(0, .16f) }, 12);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) S(g, "Leg", leg, OfficeKit.Brass, new(sx * (L / 2 - .1f), 0, sz * .16f));
            B(g, "Body", new(0, .5f, 0), new(L, .68f, .48f), OfficeKit.Lacquer, .012f, true);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * L / 3;
                B(g, "Fluted door", new(x, .5f, .245f), new(L / 3 - .02f, .6f, .015f), OfficeKit.Ebony, .004f);
                for (int f = -6; f <= 6; f++) B(g, "Flute", new(x + f * (L / 3 - .1f) / 13f, .5f, .256f), new(.022f, .56f, .012f), OfficeKit.Ebony, .006f, false, 0, null, false);
                B(g, "Knob", new(x, .5f, .27f), new(.035f, .035f, .02f), OfficeKit.Brass, .015f);
            }
            B(g, "Marble top", new(0, .86f, 0), new(L + .03f, .04f, .51f), OfficeKit.Marble, .01f);
            Vase(g, new(-.95f, .88f, 0), 0, 1.6f); Vase(g, new(-.72f, .88f, .08f), 1, .9f); Sculpture(g, new(.85f, .88f, 0), .5f); Books(g, new(.1f, .88f, .02f), 4, 23);
        }
        internal static void Console(Transform p, Vector3 at, float yaw)
        {
            var g = G("Console", at, yaw, p);
            B(g, "Marble top", new(0, .84f, 0), new(1.5f, .04f, .36f), OfficeKit.Marble, .01f, true);
            var frame = new List<Vector3> { new(-.7f, 0, -.15f), new(-.7f, .82f, -.15f), new(.7f, .82f, -.15f), new(.7f, 0, -.15f) };
            S(g, "Frame back", OfficeKit.Tube("console frame", frame, .012f, 8), OfficeKit.Bronze, Vector3.zero);
            S(g, "Frame front", OfficeKit.Tube("console frame", frame, .012f, 8), OfficeKit.Bronze, new(0, 0, .3f));
            Vase(g, new(-.4f, .86f, 0), 2, 1.5f); Sculpture(g, new(.35f, .86f, 0), .38f);
        }

        // ------------------------------------------------------------------ objects
        internal static void Decanter(Transform p, Vector3 at)
        {
            var glass = OfficeKit.Turned("decanter", new[] { P(0, 0), P(.055f, 0), P(.06f, .01f), P(.062f, .12f), P(.04f, .17f), P(.02f, .19f), P(.02f, .23f), P(.026f, .235f), P(0, .24f) }, 24);
            S(p, "Decanter", glass, OfficeKit.Crystal, at);
            S(p, "Spirit", OfficeKit.Turned("decanter spirit", new[] { P(0, .008f), P(.05f, .008f), P(.055f, .1f), P(0, .1f) }, 20), OfficeKit.Whisky, at);
            S(p, "Stopper", Ball(.028f), OfficeKit.Crystal, at + new Vector3(0, .26f, 0));
        }
        internal static void Tumbler(Transform p, Vector3 at, bool poured)
        {
            S(p, "Tumbler", OfficeKit.Turned("tumbler", new[] { P(0, 0), P(.038f, 0), P(.04f, .09f), P(.036f, .09f), P(.034f, .012f), P(0, .012f) }, 20), OfficeKit.Crystal, at);
            if (poured) S(p, "Whisky", OfficeKit.Turned("tumbler pour", new[] { P(0, .012f), P(.034f, .012f), P(.035f, .04f), P(0, .04f) }, 16), OfficeKit.Whisky, at);
        }
        internal static void Ashtray(Transform p, Vector3 at)
        {
            S(p, "Ashtray", OfficeKit.Turned("ashtray", new[] { P(0, 0), P(.09f, 0), P(.1f, .03f), P(.085f, .035f), P(.07f, .015f), P(0, .015f) }, 28), OfficeKit.Crystal, at);
            var cigar = S(p, "Resting cigar", OfficeKit.Tube("cigar", new List<Vector3> { new(0, 0, -.07f), new(0, 0, .07f) }, .009f, 10), OfficeKit.Tobacco, at + new Vector3(.03f, .04f, 0), Yaw(70));
            S(cigar, "Band", OfficeKit.Tube("cigar band", new List<Vector3> { new(0, 0, -.006f), new(0, 0, .006f) }, .0095f, 10), OfficeKit.Brass, new(0, 0, -.04f));
            S(cigar, "Ash", OfficeKit.Tube("cigar ash", new List<Vector3> { new(0, 0, .07f), new(0, 0, .085f) }, .0088f, 10), OfficeKit.Glow("ash", new Color(.25f, .24f, .23f)), Vector3.zero);
        }
        internal static void Books(Transform p, Vector3 at, int count, int seed)
        {
            var rng = new System.Random(seed); float y = 0;
            for (int i = 0; i < count; i++)
            {
                float t = .025f + (float)rng.NextDouble() * .03f; var size = new Vector3(.2f + (float)rng.NextDouble() * .08f, t, .15f + (float)rng.NextDouble() * .06f);
                var cloth = new[] { OfficeKit.EspressoPlain, OfficeKit.BlackHide, OfficeKit.CognacPlain, OfficeKit.Lacquer }[rng.Next(4)];
                var turn = Yaw((float)rng.NextDouble() * 16 - 8);
                B(p, "Book", at + new Vector3(0, y + t / 2, 0), size, cloth, .004f, false, 0, turn);
                B(p, "Pages", at + new Vector3(0, y + t / 2, 0) + turn * new Vector3(0, 0, .006f), new Vector3(size.x - .012f, t - .006f, size.z), OfficeKit.Paper, .001f, false, 0, turn);
                y += t;
            }
        }
        internal static void Vase(Transform p, Vector3 at, int kind, float scale)
        {
            Vector2[] prof = kind switch
            {
                0 => new[] { P(0, 0), P(.05f, 0), P(.08f, .06f), P(.09f, .14f), P(.06f, .26f), P(.035f, .32f), P(.045f, .36f), P(0, .36f) },
                1 => new[] { P(0, 0), P(.07f, 0), P(.1f, .04f), P(.105f, .08f), P(.08f, .11f), P(0, .11f) },
                _ => new[] { P(0, 0), P(.04f, 0), P(.07f, .1f), P(.07f, .3f), P(.05f, .42f), P(.055f, .46f), P(0, .46f) },
            };
            var m = kind == 1 ? OfficeKit.Bronze : kind == 0 ? OfficeKit.Lit("Black glaze", new Color(.02f, .02f, .022f), .88f, 0) : OfficeKit.Lit("Bone glaze", new Color(.6f, .55f, .47f), .7f, 0);
            S(p, "Vase", OfficeKit.Turned("vase " + kind, prof, 28), m, at, null, Vector3.one * scale);
        }
        // An abstract bronze: a trefoil knot on a black marble plinth.
        internal static void Sculpture(Transform p, Vector3 at, float size)
        {
            var path = new List<Vector3>();
            for (int i = 0; i < 96; i++) { float t = i / 96f * Mathf.PI * 2; path.Add(new Vector3(Mathf.Sin(t) + 2 * Mathf.Sin(2 * t), Mathf.Cos(t) - 2 * Mathf.Cos(2 * t), -Mathf.Sin(3 * t)) * .1f); }
            B(p, "Plinth", at + new Vector3(0, size * .12f, 0), new Vector3(size * .45f, size * .24f, size * .45f), OfficeKit.Marble, .006f);
            S(p, "Bronze knot", OfficeKit.Tube("trefoil", path, .055f, 12, true), OfficeKit.Bronze, at + new Vector3(0, size * .24f + size * .36f, 0), Quaternion.Euler(0, 25, 0), Vector3.one * size * 1.2f);
        }
        internal static void TableLamp(Transform p, Vector3 at, float scale = 1)
        {
            var g = G("Table lamp", at, 0, p); g.localScale = Vector3.one * scale;
            S(g, "Base", OfficeKit.Turned("lamp base", new[] { P(0, 0), P(.075f, 0), P(.078f, .014f), P(.035f, .03f), P(.016f, .07f), P(.012f, .4f), P(.02f, .41f), P(0, .415f) }, 24), OfficeKit.Brass, Vector3.zero);
            S(g, "Shade", OfficeKit.Turned("drum shade", new[] { P(0, .36f), P(.18f, .36f), P(.15f, .6f), P(0, .6f) }, 32), OfficeKit.Shade, Vector3.zero, null, null, false);
            S(g, "Finial", Ball(.016f), OfficeKit.Brass, new(0, .62f, 0));
            OfficeKit.Lamp(g, new(0, .44f, 0), 240 * scale, 3.2f, OfficeKit.Candle);
        }
        internal static void FloorLamp(Transform p, Vector3 at)
        {
            var g = G("Floor lamp", at, 0, p);
            S(g, "Base", OfficeKit.Turned("floor lamp base", new[] { P(0, 0), P(.16f, 0), P(.16f, .02f), P(.03f, .04f), P(0, .04f) }, 28), OfficeKit.Iron, Vector3.zero);
            S(g, "Pole", OfficeKit.Tube("floor pole", new List<Vector3> { new(0, 0, 0), new(0, 1.42f, 0) }, .011f, 8), OfficeKit.Iron, Vector3.zero);
            S(g, "Shade", OfficeKit.Turned("floor shade", new[] { P(0, 1.3f), P(.22f, 1.3f), P(.18f, 1.6f), P(0, 1.6f) }, 32), OfficeKit.Shade, Vector3.zero, null, null, false);
            OfficeKit.Lamp(g, new(0, 1.4f, 0), 320, 4.5f, OfficeKit.Candle);
            Solid(g, new(0, .8f, 0), new(.3f, 1.6f, .3f));
        }
        internal static void Sconce(Transform p, Vector3 at, float yaw, bool light = false)
        {
            var g = G("Sconce", at, yaw, p);
            B(g, "Backplate", new(0, 0, .01f), new(.11f, .26f, .02f), OfficeKit.Brass, .008f);
            for (int s = -1; s <= 1; s += 2)
            {
                S(g, "Arm", OfficeKit.Tube("sconce arm " + s, new List<Vector3> { new(0, -.05f, .02f), new(s * .06f, -.07f, .1f), new(s * .12f, -.02f, .14f), new(s * .12f, .04f, .14f) }, .007f, 6), OfficeKit.Brass, Vector3.zero);
                S(g, "Shade", OfficeKit.Turned("sconce shade", new[] { P(0, 0), P(.065f, 0), P(.045f, .1f), P(0, .1f) }, 20), OfficeKit.Cream, new(s * .12f, .04f, .14f), null, null, false);
            }
            if (light) OfficeKit.Lamp(g, new(0, .05f, .25f), 160, 3.5f, OfficeKit.Candle);
        }
        internal static void PictureLight(Transform p, Vector3 at, float width)
        {
            var g = G("Picture light", at, 0, p);
            S(g, "Hood", OfficeKit.Tube($"pl hood {width}", new List<Vector3> { new(-width / 2, 0, 0), new(width / 2, 0, 0) }, .03f, 12), OfficeKit.Brass, Vector3.zero);
            B(g, "Glow", new(0, -.03f, 0), new(width - .06f, .006f, .03f), OfficeKit.Cream, 0, false, 0, null, false);
            S(g, "Arm", OfficeKit.Tube("pl arm", new List<Vector3> { new(0, 0, 0), new(0, .06f, -.06f), new(0, .06f, -.1f) }, .009f, 6), OfficeKit.Brass, Vector3.zero);
            OfficeKit.Lamp(g, new(0, -.06f, .06f), 520, 4.5f, OfficeKit.Warm, LightType.Spot, new Vector3(0, -1, -.5f), 80);
        }
        // A framed picture: canvas facing local +z, a moulded frame, a dark backing board.
        internal static Transform ArtFrame(Transform p, string name, Vector3 at, float yaw, float w, float h, Material canvas, float depth = .07f, Material frame = null)
        {
            var g = G(name, at, yaw, p);
            B(g, "Backing", new(0, 0, .012f), new(w, h, .024f), OfficeKit.Lacquer, .004f);
            S(g, "Canvas", OfficeKit.Quad(w, h), canvas, new(0, 0, .026f), Yaw(180), null, false);
            var path = new List<Vector3> { new(-w / 2, -h / 2, 0), new(-w / 2, h / 2, 0), new(w / 2, h / 2, 0), new(w / 2, -h / 2, 0) };
            var prof = new[] { P(0, depth * .5f), P(.012f, depth * .55f), P(.03f, depth), P(.06f, depth * .9f), P(.085f, depth * .55f), P(.09f, 0) };
            S(g, "Frame", OfficeKit.Sweep($"frame {w:0.##} {h:0.##} {depth:0.##}", path, prof, Vector3.forward, true), frame ?? OfficeKit.Brass, Vector3.zero);
            return g;
        }
        internal static void Chandelier(Transform p, Vector3 ceiling, float drop, float R, int arms, float lumen, bool shadows)
        {
            var g = G("Chandelier", ceiling, 0, p); float y0 = -drop;
            S(g, "Canopy", OfficeKit.Turned("canopy", new[] { P(0, -.09f), P(.1f, -.09f), P(.15f, -.03f), P(.15f, 0), P(0, 0) }, 24), OfficeKit.Iron, Vector3.zero);
            S(g, "Chain", OfficeKit.Tube($"chain {drop}", new List<Vector3> { new(0, -.09f, 0), new(0, y0 + .02f, 0) }, .012f, 8), OfficeKit.Iron, Vector3.zero);
            S(g, "Stem", OfficeKit.Turned($"stem {drop}", new[] { P(0, y0 - 1.05f), P(.03f, y0 - 1.05f), P(.07f, y0 - .98f), P(.035f, y0 - .9f), P(.03f, y0 - .62f), P(.055f, y0 - .57f), P(.028f, y0 - .5f), P(.024f, y0 - .12f), P(.045f, y0 - .06f), P(.02f, y0), P(0, y0) }, 20), OfficeKit.Iron, Vector3.zero);
            S(g, "Lower ring", OfficeKit.Ring(R * .92f, .013f, 48, 8), OfficeKit.Iron, new(0, y0 - .8f, 0));
            var cup = OfficeKit.Turned("candle cup", new[] { P(0, 0), P(.035f, 0), P(.045f, .03f), P(.03f, .04f), P(0, .04f) }, 14);
            var sleeve = OfficeKit.Turned("candle sleeve", new[] { P(0, 0), P(.014f, 0), P(.014f, .1f), P(0, .1f) }, 10);
            var shade = OfficeKit.Turned("chandelier shade", new[] { P(0, 0), P(.085f, 0), P(.055f, .14f), P(0, .14f) }, 20);
            var bead = Ball(.011f); var beadMat = OfficeKit.Lit("Black crystal", new Color(.02f, .02f, .022f), .97f, .2f);
            void Tier(int count, float radius, float y, float rise, string key, float phase)
            {
                var arm = new List<Vector3> { new(.03f, 0, 0), new(radius * .45f, -.06f, 0), new(radius * .85f, -.04f, 0), new(radius, .04f, 0), new(radius, rise, 0) };
                var armMesh = OfficeKit.Tube($"arm {key} {radius:0.##}", arm, .01f, 8, false);
                for (int i = 0; i < count; i++)
                {
                    var q = Yaw(i * 360f / count + phase); var tip = q * new Vector3(radius, 0, 0);
                    S(g, "Arm", armMesh, OfficeKit.Iron, new(0, y, 0), q);
                    S(g, "Candle cup", cup, OfficeKit.Iron, tip + new Vector3(0, y + rise, 0));
                    S(g, "Candle", sleeve, OfficeKit.Paper, tip + new Vector3(0, y + rise + .03f, 0));
                    S(g, "Shade", shade, OfficeKit.Cream, tip + new Vector3(0, y + rise + .1f, 0), null, null, false);
                }
            }
            Tier(arms, R, y0 - .8f, .14f, "low", 0); Tier(arms / 2, R * .55f, y0 - .42f, .12f, "high", 180f / arms);
            // swags of black crystal beads between the lower arms, and drops beneath
            for (int i = 0; i < arms; i++)
            {
                float a0 = i * 2 * Mathf.PI / arms, a1 = (i + 1) * 2 * Mathf.PI / arms;
                for (int k = 1; k < 10; k++)
                {
                    float t = k / 10f, a = Mathf.Lerp(a0, a1, t), sag = Mathf.Sin(t * Mathf.PI) * .16f;
                    S(g, "Bead", bead, beadMat, new(Mathf.Cos(a) * R * .93f, y0 - .8f - sag, Mathf.Sin(a) * R * .93f), null, null, false);
                }
                for (int k = 0; k < 5; k++) S(g, "Drop", bead, beadMat, new(Mathf.Cos(a0) * R * .6f, y0 - .9f - k * .028f, Mathf.Sin(a0) * R * .6f), null, null, false);
            }
            for (int k = 0; k < 6; k++) S(g, "Finial bead", bead, beadMat, new(0, y0 - 1.06f - k * .026f, 0), null, null, false);
            OfficeKit.Lamp(g, new(0, y0 - .6f, 0), lumen, 11, OfficeKit.Candle, LightType.Point, null, 70, shadows);
        }

        // A run of built-in bookcases against a wall (local z = 0 is the wall face, depth along +z). hiddenBay >= 0
        // makes that bay a door leaf that swings out on a hinge at its +x edge.
        Transform Bookcase(Transform p, string name, Vector3 at, float length, int bays, int seed, int hiddenBay = -1)
        {
            var g = G(name, at, 0, p); const float depth = .42f, height = 5.4f, baseH = .95f; float bw = length / bays;
            var rng = new System.Random(seed);
            for (int i = 0; i <= bays; i++) B(g, "Upright", new(-length / 2 + i * bw, height / 2, depth / 2 + .01f), new(.05f, height, depth + .02f), OfficeKit.Lacquer, .006f, true);
            B(g, "Top", new(0, height - .03f, depth / 2), new(length + .04f, .06f, depth + .04f), OfficeKit.Lacquer, .008f);
            var cornice = new List<Vector3> { new(length / 2 + .02f, 0, 0), new(-length / 2 - .02f, 0, 0) };
            S(g, "Cornice", OfficeKit.Sweep($"cornice {length:0.##}", cornice, new[] { P(0, .12f), P(.08f, .12f), P(.08f, .09f), P(.06f, .05f), P(.03f, .025f), P(.03f, 0), P(0, 0) }, Vector3.up, false), OfficeKit.Lacquer, new(0, height - .12f, depth + .02f));
            float[] levels = { baseH + .04f, 1.62f, 2.24f, 2.86f, 3.48f, 4.1f, 4.72f, height - .06f };
            var wash = OfficeKit.Glow("shelf wash", new Color(1f, .64f, .38f) * .9f); wash.SetTexture("_UnlitColorMap", WashTex());
            for (int i = 0; i < bays; i++)
            {
                float xc = -length / 2 + bw * (i + .5f);
                Transform bay = g;
                if (i == hiddenBay)
                {   // the hinge sits at the bay's front +x corner; contents are built here, then handed to the hinge
                    bay = G("Hidden bay build", Vector3.zero, 0, g);
                }
                B(bay, "Back panel", new(xc, (baseH + height) / 2, .015f), new(bw - .04f, height - baseH, .03f), OfficeKit.Lacquer, .002f, i == hiddenBay);
                B(bay, "Cabinet", new(xc, baseH / 2, depth / 2 + .03f), new(bw - .05f, baseH, depth + .06f), OfficeKit.Lacquer, .006f, true);
                for (int d = -1; d <= 1; d += 2)
                {
                    float dx = xc + d * bw / 4;
                    B(bay, "Cabinet door", new(dx, .5f, depth + .065f), new(bw / 2 - .05f, .74f, .02f), OfficeKit.Lacquer, .008f);
                    B(bay, "Door bead", new(dx, .5f, depth + .077f), new(bw / 2 - .2f, .56f, .006f), OfficeKit.Ebony, .003f);
                    B(bay, "Knob", new(xc + d * .04f, .62f, depth + .085f), new(.025f, .025f, .02f), OfficeKit.Brass, .012f);
                }
                B(bay, "Cabinet top", new(xc, baseH + .02f, depth / 2 + .05f), new(bw - .04f, .04f, depth + .1f), OfficeKit.Ebony, .008f);
                for (int k = 1; k < levels.Length - 1; k++)
                {
                    B(bay, "Shelf", new(xc, levels[k], depth / 2 + .01f), new(bw - .05f, .035f, depth - .02f), OfficeKit.Ebony, .004f);
                    B(bay, "Shelf light", new(xc, levels[k] - .021f, depth - .06f), new(bw - .14f, .006f, .014f), OfficeKit.Strip, 0, false, 0, null, false);
                }
                for (int k = 0; k < levels.Length - 1; k++)
                {
                    float y = levels[k] + (k == 0 ? .02f : .018f), room = levels[k + 1] - y - .04f;
                    S(bay, "Shelf wash", OfficeKit.Quad(bw - .06f, room + .02f), wash, new(xc, y + room / 2, .032f), Yaw(180), null, false);
                    Fill(bay, new(xc, y, 0), bw - .08f, room, depth, rng, $"{name} {i} {k}");
                }
                if (i == hiddenBay)
                {
                    var hinge = new GameObject("Hidden bookcase door").transform; hinge.SetParent(moving, false);
                    hinge.position = g.TransformPoint(new Vector3(xc + bw / 2 - .02f, 0, depth + .09f)); hinge.rotation = g.rotation;
                    bay.SetParent(hinge, true);
                    var door = hinge.gameObject.AddComponent<SwingDoor>(); door.angle = 78; door.manual = true; door.centre = g.TransformPoint(new Vector3(xc, 1, depth + .8f)); door.reach = 2.2f;
                    hinge.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                    hiddenDoor = door;
                }
            }
            if (bays > 0) OfficeKit.Lamp(g, new(0, 3.1f, depth + .9f), 420 + 60 * bays, 2.2f + bw * bays * .45f, OfficeKit.Warm);
            return g;
        }
        SwingDoor hiddenDoor;
        static Texture2D wash;
        static Texture2D WashTex()
        {
            if (wash) return wash; int w = 64, h = 64; wash = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float u = (x + .5f) / w, v = (y + .5f) / h; float top = Mathf.Pow(v, 3.2f), side = Mathf.Sin(u * Mathf.PI); float k = top * (.55f + .45f * side) * .55f + .012f;
                px[y * w + x] = new Color(k, k, k, 1);
            }
            wash.SetPixels(px); wash.Apply(true); return wash;
        }
        // One shelf compartment: books, books and an object, or objects alone.
        void Fill(Transform p, Vector3 at, float width, float room, float depth, System.Random rng, string key)
        {
            double r = rng.NextDouble();
            if (r < .5)
            {   // a full run of books
                var mesh = OfficeKit.BookRow(key, width, Mathf.Min(room - .03f, .36f), .24f, rng.Next(), out _);
                S(p, "Books", mesh, OfficeKit.Books, at + new Vector3(0, 0, .18f), Yaw(180));
            }
            else if (r < .82)
            {   // books with a gap, a bookend object beside them
                float run = width * (.45f + (float)rng.NextDouble() * .2f); float side = rng.NextDouble() < .5 ? -1 : 1;
                var mesh = OfficeKit.BookRow(key, run, Mathf.Min(room - .03f, .34f), .24f, rng.Next(), out _);
                S(p, "Books", mesh, OfficeKit.Books, at + new Vector3(side * (width - run) / 2, 0, .18f), Yaw(180));
                Ornament(p, at + new Vector3(-side * run / 2.2f, 0, .22f), room, rng);
            }
            else
            {   // display shelf: one or two ornaments, a lying stack of books
                Ornament(p, at + new Vector3(-width * .22f, 0, .22f), room, rng);
                if (rng.NextDouble() < .7) Books(p, at + new Vector3(width * .24f, 0, .22f), 2 + rng.Next(3), rng.Next());
            }
        }
        void Ornament(Transform p, Vector3 at, float room, System.Random rng)
        {
            int kind = rng.Next(6); float s = Mathf.Min(1, room / .5f);
            switch (kind)
            {
                case 0: Vase(p, at, rng.Next(3), .75f * s); break;
                case 1: Sculpture(p, at, .3f * s); break;
                case 2: Globe(p, at, .7f * s); break;
                case 3: B(p, "Box", at + new Vector3(0, .05f, 0), new Vector3(.24f, .1f, .16f), rng.NextDouble() < .5 ? OfficeKit.Ebony : OfficeKit.CognacPlain, .012f); B(p, "Box inlay", at + new Vector3(0, .101f, 0), new Vector3(.14f, .003f, .08f), OfficeKit.Brass, .001f); break;
                case 4: Photo(p, at, rng.Next(100)); break;
                default: Bottle(p, at, rng.Next(4), rng); break;
            }
        }
        internal static void Globe(Transform p, Vector3 at, float s)
        {
            S(p, "Globe stand", OfficeKit.Turned("globe stand", new[] { P(0, 0), P(.06f, 0), P(.06f, .015f), P(.015f, .04f), P(.012f, .1f), P(0, .1f) }, 18), OfficeKit.Bronze, at, null, Vector3.one * s);
            S(p, "Globe", Ball(.1f), OfficeKit.Lit("Antique globe", new Color(.32f, .24f, .14f), .5f, 0), at + new Vector3(0, .2f * s, 0), null, Vector3.one * s);
            S(p, "Meridian", OfficeKit.Ring(.11f, .004f, 32, 6), OfficeKit.Bronze, at + new Vector3(0, .2f * s, 0), Quaternion.Euler(90, 20, 0), Vector3.one * s);
        }
        void Photo(Transform p, Vector3 at, int seed)
        {
            var g = G("Photo", at + new Vector3(0, .11f, 0), 180 + (seed % 30) - 15, p); g.localRotation *= Quaternion.Euler(-8, 0, 0);
            B(g, "Frame", Vector3.zero, new(.17f, .22f, .015f), OfficeKit.Brass, .004f);
            S(g, "Print", OfficeKit.Quad(.13f, .18f), ArchKit.Painting(seed), new(0, 0, -.009f), null, null, false);
        }
        internal static void Bottle(Transform p, Vector3 at, int kind, System.Random rng)
        {
            float s = .9f + (float)rng.NextDouble() * .25f;
            switch (kind)
            {
                case 0:   // round whisky
                    S(p, "Bottle", OfficeKit.Turned("whisky bottle", new[] { P(0, 0), P(.04f, 0), P(.042f, .01f), P(.042f, .2f), P(.03f, .24f), P(.013f, .26f), P(.013f, .3f), P(.017f, .31f), P(.017f, .335f), P(0, .335f) }, 20), OfficeKit.BottleGlass, at, null, Vector3.one * s);
                    S(p, "Spirit", OfficeKit.Turned("whisky fill", new[] { P(0, .008f), P(.038f, .008f), P(.038f, .17f), P(0, .17f) }, 16), rng.NextDouble() < .5 ? OfficeKit.Whisky : OfficeKit.Brandy, at, null, Vector3.one * s);
                    S(p, "Label", OfficeKit.Turned("label", new[] { P(.0425f, .07f), P(.0425f, .14f) }, 20), OfficeKit.Paper, at, null, Vector3.one * s);
                    break;
                case 1:   // square decanter-style bottle
                    B(p, "Bottle", at + new Vector3(0, .1f * s, 0), new Vector3(.08f, .2f, .08f) * s, OfficeKit.BottleGlass, .012f, false, 0, null, false);
                    B(p, "Spirit", at + new Vector3(0, .08f * s, 0), new Vector3(.07f, .15f, .07f) * s, OfficeKit.Whisky, .01f, false, 0, null, false);
                    S(p, "Neck", OfficeKit.Turned("square neck", new[] { P(0, .2f), P(.014f, .2f), P(.014f, .26f), P(.02f, .262f), P(.02f, .29f), P(0, .29f) }, 12), OfficeKit.Bronze, at, null, Vector3.one * s);
                    B(p, "Label", at + new Vector3(0, .11f * s, -.041f * s), new Vector3(.06f, .07f, .002f) * s, OfficeKit.Lacquer, .001f);
                    break;
                case 2:   // tall green bottle
                    S(p, "Bottle", OfficeKit.Turned("green bottle", new[] { P(0, 0), P(.036f, 0), P(.037f, .21f), P(.02f, .26f), P(.012f, .3f), P(.012f, .34f), P(0, .34f) }, 18), OfficeKit.GreenGlass, at, null, Vector3.one * s);
                    S(p, "Foil", OfficeKit.Turned("foil", new[] { P(0, .3f), P(.0125f, .3f), P(.0125f, .345f), P(0, .345f) }, 12), OfficeKit.Brass, at, null, Vector3.one * s);
                    break;
                default:  // decanter
                    Decanter(p, at); break;
            }
        }
    }
}

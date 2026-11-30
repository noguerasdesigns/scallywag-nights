// The office's zones: the founders' lounge, the bar, the walk-in humidor, the executive desk, the conference table,
// and the lighting and atmosphere that hold them together.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    internal sealed partial class VipOffice
    {
        // Cigar and whisky lounge under the west chandelier: two espresso Chesterfields facing across a marble table,
        // a cognac wingback at each end, a side table and a floor lamp, and a pair of window ottomans.
        void Lounge()
        {
            var l = Group("Lounge", new(-7.5f, 0, 0));
            B(l, "Rug", new(0, .012f, 0), new(7.2f, .024f, 6.2f), OfficeKit.Wool, .01f);
            Chesterfield(l, "Chesterfield north", new(0, 0, 2.25f), 180, OfficeKit.Espresso, OfficeKit.EspressoPlain);
            Chesterfield(l, "Chesterfield south", new(0, 0, -2.25f), 0, OfficeKit.Espresso, OfficeKit.EspressoPlain);
            Wingback(l, "Wingback west", new(-3.0f, 0, 0), 90, OfficeKit.Cognac, OfficeKit.CognacPlain);
            Wingback(l, "Wingback east", new(3.0f, 0, 0), -90, OfficeKit.Cognac, OfficeKit.CognacPlain);
            CoffeeTable(l, Vector3.zero);
            SideTable(l, new(-3.0f, 0, 1.05f), true);
            SideTable(l, new(3.0f, 0, -1.05f), false);
            FloorLamp(l, new(-3.15f, 0, -1.2f));
            Chandelier(l, new(0, H, 0), 1.35f, .78f, 8, 2600, false);
            Ottoman(room, "Window ottoman", new(-9.9f, 0, 7.45f), 180, OfficeKit.Cognac, new(.72f, .2f, .58f));
            Ottoman(room, "Window ottoman", new(-8.7f, 0, 7.45f), 180, OfficeKit.Cognac, new(.72f, .2f, .58f));
        }

        // The bar along the entrance wall: a lit back bar of bottles and crystal against a smoked mirror, an ebony
        // counter faced in fluted bronze under black marble, four leather stools.
        void Bar()
        {
            var b = Group("Bar", new(-6.7f, 0, -9f));   // +z into the room; spans x -2.9 … 2.9
            B(b, "Back bar cabinet", new(0, .47f, .3f), new(5.8f, .94f, .56f), OfficeKit.Lacquer, .01f, true);
            for (int i = 0; i < 6; i++)
            {
                float x = -2.42f + i * .968f;
                B(b, "Cabinet door", new(x, .48f, .585f), new(.94f, .78f, .02f), OfficeKit.Ebony, .006f);
                S(b, "Pull", OfficeKit.Tube("bar pull", new List<Vector3> { new(-.1f, 0, 0), new(-.1f, 0, .025f), new(.1f, 0, .025f), new(.1f, 0, 0) }, .006f, 8), OfficeKit.Brass, new(x, .8f, .595f));
            }
            B(b, "Back bar top", new(0, .96f, .31f), new(5.84f, .04f, .6f), OfficeKit.Marble, .008f);
            var mirror = OfficeKit.Lit("Smoked mirror", new Color(.12f, .1f, .085f), .96f, 1);
            B(b, "Smoked mirror", new(0, 2.18f, .02f), new(5.6f, 2.36f, .02f), mirror, .002f);
            foreach (float x in new[] { -2.85f, -.95f, .95f, 2.85f })
            {
                B(b, "Bronze upright", new(x, 2.18f, .2f), new(.05f, 2.4f, .36f), OfficeKit.Bronze, .006f);
                B(b, "Upright LED", new(x + (x < 0 ? .03f : -.03f), 2.18f, .32f), new(.006f, 2.3f, .012f), OfficeKit.Strip, 0, false, 0, null, false);
            }
            var rng = new System.Random(77);
            foreach (float y in new[] { 1.42f, 2.02f, 2.62f })
            {
                B(b, "Glass shelf", new(0, y, .2f), new(5.7f, .02f, .34f), OfficeKit.Crystal, .004f, false, 0, null, false);
                B(b, "Shelf lip", new(0, y - .012f, .37f), new(5.7f, .02f, .012f), OfficeKit.Bronze, .003f);
                B(b, "Shelf light", new(0, y + .45f, .34f), new(5.6f, .006f, .012f), OfficeKit.Strip, 0, false, 0, null, false);
                for (float x = -2.7f; x < 2.75f; x += .17f + (float)rng.NextDouble() * .08f)
                {
                    if (Mathf.Abs(Mathf.Abs(x) - .95f) < .08f) continue;
                    if (y > 2.5f && rng.NextDouble() < .45) { Tumbler(b, new(x, y + .01f, .18f), false); continue; }
                    Bottle(b, new(x, y + .01f, .2f), rng.Next(4), rng);
                }
            }
            B(b, "Canopy", new(0, 3.42f, .3f), new(5.9f, .16f, .62f), OfficeKit.Ebony, .01f);
            B(b, "Canopy LED", new(0, 3.335f, .5f), new(5.6f, .006f, .012f), OfficeKit.Strip, 0, false, 0, null, false);
            for (int i = -2; i <= 2; i++) S(b, "Canopy downlight", OfficeKit.Turned("pin", new[] { P(0, 0), P(.045f, 0), P(.045f, .004f), P(0, .004f) }, 20), OfficeKit.Cream, new(i * 1.15f, 3.336f, .3f), Quaternion.Euler(180, 0, 0), null, false);
            // counter
            var c = Group("Counter", new(0, 0, 2.25f), 0, b);
            B(c, "Counter body", new(0, .54f, 0), new(5.0f, .98f, .62f), OfficeKit.Ebony, .01f, true);
            for (float x = -2.45f; x <= 2.46f; x += .1f) B(c, "Bronze flute", new(x, .55f, .322f), new(.04f, .84f, .03f), OfficeKit.Bronze, .014f, false, 0, null, false);
            B(c, "Counter top", new(0, 1.07f, .03f), new(5.3f, .05f, .82f), OfficeKit.Marble, .015f, true);
            B(c, "Counter plinth", new(0, .05f, 0), new(4.9f, .1f, .56f), OfficeKit.Lacquer, .005f);
            S(c, "Foot rail", OfficeKit.Tube("foot rail", new List<Vector3> { new(-2.4f, 0, 0), new(2.4f, 0, 0) }, .022f, 12), OfficeKit.Brass, new(0, .22f, .46f));
            foreach (float x in new[] { -2.2f, 0f, 2.2f }) S(c, "Rail bracket", OfficeKit.Tube("rail bracket", new List<Vector3> { new(0, 0, 0), new(0, 0, .14f) }, .012f, 8), OfficeKit.Brass, new(x, .22f, .32f));
            Decanter(c, new(-1.7f, 1.095f, -.1f)); Tumbler(c, new(-1.45f, 1.095f, .05f), true); Tumbler(c, new(-1.3f, 1.095f, -.12f), true);
            S(c, "Ice bucket", OfficeKit.Turned("ice bucket", new[] { P(0, 0), P(.08f, 0), P(.1f, .18f), P(.105f, .2f), P(0, .2f) }, 24), OfficeKit.Bronze, new(1.6f, 1.095f, -.1f));
            Ashtray(c, new(.6f, 1.095f, .05f));
            for (int i = 0; i < 4; i++) Stool(b, "Bar stool", new(-1.8f + i * 1.2f, 0, 3.05f), 180);
            for (int i = -1; i <= 1; i++)
            {
                var pend = Group("Bar pendant", new(i * 1.6f, 0, 2.3f), 0, b);
                S(pend, "Rod", OfficeKit.Tube("pendant rod", new List<Vector3> { new(0, H, 0), new(0, 2.75f, 0) }, .006f, 6), OfficeKit.Brass, Vector3.zero);
                S(pend, "Globe", Ball(.11f), OfficeKit.Cream, new(0, 2.62f, 0), null, null, false);
                S(pend, "Cap", OfficeKit.Turned("pendant cap", new[] { P(0, 2.69f), P(.05f, 2.69f), P(.03f, 2.76f), P(0, 2.76f) }, 16), OfficeKit.Brass, Vector3.zero);
            }
            OfficeKit.Lamp(b, new(0, 2.4f, 2.3f), 900, 6, OfficeKit.Candle);
            OfficeKit.Lamp(b, new(0, 3.1f, .9f), 700, 4.5f, OfficeKit.Warm, LightType.Spot, new Vector3(0, -.4f, -1), 100);
        }

        // A walk-in humidor in the south-west corner: smoked glass on bronze, lined in Spanish cedar, shelves of boxes.
        void Humidor()
        {
            var h = Group("Humidor", new(-11.5f, 0, -6.9f));   // local x -1.5 … 1.5 (west wall at -1.5), z -2.1 … 2.1
            const float top = 2.9f;
            B(h, "Glass north", new(0, top / 2, 2.1f), new(2.96f, top, .02f), OfficeKit.Smoked, 0, true, 0, null, false);
            B(h, "Glass east south", new(1.5f, top / 2, -1.15f), new(.02f, top, 1.9f), OfficeKit.Smoked, 0, true, 0, null, false);
            B(h, "Glass east north", new(1.5f, top / 2, 1.45f), new(.02f, top, 1.3f), OfficeKit.Smoked, 0, true, 0, null, false);
            B(h, "Glass over door", new(1.5f, 2.6f, .3f), new(.02f, .6f, 1.0f), OfficeKit.Smoked, 0, true, 0, null, false);
            foreach (var at in new[] { new Vector3(1.5f, top / 2, 2.1f), new Vector3(-1.48f, top / 2, 2.1f), new Vector3(1.5f, top / 2, -.2f), new Vector3(1.5f, top / 2, .8f) })
                B(h, "Bronze post", at, new(.06f, top, .06f), OfficeKit.DarkBronze, .008f, true);
            B(h, "Door head", new(1.5f, 2.3f, .3f), new(.06f, .06f, 1.0f), OfficeKit.DarkBronze, .008f);
            B(h, "Cornice", new(0, top + .05f, 0), new(3.08f, .1f, 4.28f), OfficeKit.Ebony, .012f);
            B(h, "Cedar ceiling", new(0, top - .01f, 0), new(2.96f, .02f, 4.16f), OfficeKit.Cedar, 0);
            B(h, "Cedar lining west", new(-1.485f, top / 2, 0), new(.03f, top, 4.16f), OfficeKit.Cedar, 0);
            B(h, "Cedar lining south", new(0, top / 2, -2.085f), new(2.96f, top, .03f), OfficeKit.Cedar, 0);
            B(h, "Cedar floor", new(0, .006f, 0), new(2.96f, .012f, 4.16f), OfficeKit.Cedar, 0);
            var rng = new System.Random(5);
            var cigar = OfficeKit.Tube("cigar", new List<Vector3> { new(0, 0, -.07f), new(0, 0, .07f) }, .009f, 10);
            Material[] woods = { OfficeKit.Cedar, OfficeKit.Ebony, OfficeKit.CognacPlain, OfficeKit.Lit("Lacquered red", new Color(.25f, .03f, .02f), .7f, 0) };
            void Shelves(Vector3 origin, Vector3 along, float length, Vector3 outward)
            {
                for (float y = .45f; y < 2.6f; y += .42f)
                {
                    var q = Quaternion.LookRotation(outward);
                    B(h, "Cedar shelf", origin + outward * .18f + Vector3.up * y, new Vector3(length, .025f, .36f), OfficeKit.Cedar, .004f, false, 0, q);
                    for (float s = -length / 2 + .2f; s < length / 2 - .15f; s += .3f)
                    {
                        var at = origin + along * s + outward * .18f + Vector3.up * (y + .0125f);
                        var box = woods[rng.Next(woods.Length)]; bool open = rng.NextDouble() < .35;
                        B(h, "Cigar box", at + Vector3.up * .035f, new Vector3(.26f, .07f, .18f), box, .006f, false, 0, q);
                        if (open)
                            for (int k = -3; k <= 3; k++) S(h, "Cigar", cigar, OfficeKit.Tobacco, at + Vector3.up * .074f + along * (k * .03f), q);
                        else B(h, "Lid band", at + Vector3.up * .071f, new Vector3(.1f, .002f, .182f), OfficeKit.Brass, .001f, false, 0, q);
                    }
                }
            }
            Shelves(new(-1.47f, 0, 0), Vector3.forward, 3.9f, Vector3.right);
            Shelves(new(0, 0, -2.07f), Vector3.right, 2.6f, Vector3.forward);
            B(h, "Display table", new(.1f, .45f, .55f), new(1.1f, .9f, .6f), OfficeKit.Cedar, .01f, true);
            for (int k = -4; k <= 4; k++) S(h, "Cigar", cigar, OfficeKit.Tobacco, new(.1f + k * .03f, .912f, .55f));
            S(h, "Hygrometer", OfficeKit.Turned("hygrometer", new[] { P(0, 0), P(.07f, 0), P(.07f, .015f), P(0, .02f) }, 24), OfficeKit.Brass, new(.9f, 1.7f, -2.065f), Quaternion.Euler(90, 0, 0));
            OfficeKit.Lamp(h, new(0, 2.6f, 0), 650, 4.5f, OfficeKit.Warm);
            // glass door, hinged on the north jamb, swinging out into the office
            var hinge = new GameObject("Humidor door").transform; hinge.SetParent(moving, false);
            hinge.position = h.TransformPoint(new Vector3(1.5f, 0, .77f)); hinge.rotation = h.rotation;
            B(hinge, "Glass door", new(0, 1.13f, -.47f), new(.02f, 2.24f, .92f), OfficeKit.Smoked, 0, true, 0, null, false);
            S(hinge, "Door pull", OfficeKit.Tube("humidor pull", new List<Vector3> { new(0, 0, 0), new(.05f, 0, 0), new(.05f, .9f, 0), new(0, .9f, 0) }, .012f, 8), OfficeKit.Bronze, new(.01f, .7f, -.85f));
            var door = hinge.gameObject.AddComponent<SwingDoor>(); door.angle = -95; door.centre = h.TransformPoint(new Vector3(1.5f, 1, .3f)); door.reach = 2.2f;
            hinge.gameObject.AddComponent<Rigidbody>().isKinematic = true;
        }

        // The executive desk before the marble wall: ebonised top, a lacquered pedestal, brass lamps, the chair
        // behind and two cognac chairs for visitors.
        void Desk()
        {
            var d = Group("Executive desk", new(9.2f, 0, 0), -90);   // +z faces west (visitors); the executive sits at -z
            B(d, "Rug", new(0, .012f, -.1f), new(5.2f, .024f, 4.6f), OfficeKit.Wool, .01f);
            B(d, "Desk top", new(0, .755f, 0), new(3.2f, .05f, 1.15f), OfficeKit.Ebony, .012f, true);
            B(d, "Bronze band", new(0, .722f, 0), new(3.14f, .016f, 1.09f), OfficeKit.Bronze, .004f);
            B(d, "Leather inlay", new(-.15f, .781f, -.12f), new(1.6f, .004f, .62f), OfficeKit.BlackHide, .002f);
            B(d, "Pedestal", new(1.18f, .36f, 0), new(.72f, .72f, 1.05f), OfficeKit.Lacquer, .01f, true);
            for (int k = 0; k < 3; k++)
            {
                float y = .14f + k * .215f;
                B(d, "Drawer", new(1.18f, y, -.535f), new(.64f, .19f, .02f), OfficeKit.Lacquer, .008f);
                S(d, "Drawer pull", OfficeKit.Tube("drawer pull", new List<Vector3> { new(-.09f, 0, 0), new(-.09f, 0, -.025f), new(.09f, 0, -.025f), new(.09f, 0, 0) }, .006f, 8), OfficeKit.Brass, new(1.18f, y + .03f, -.545f));
            }
            B(d, "Panel leg", new(-1.52f, .36f, 0), new(.09f, .72f, 1.05f), OfficeKit.Lacquer, .01f, true);
            B(d, "Modesty panel", new(-.17f, .42f, .44f), new(2.6f, .6f, .035f), OfficeKit.Lacquer, .008f, true);
            TableLamp(d, new(-1.3f, .78f, .28f)); TableLamp(d, new(1.3f, .78f, .28f));
            Books(d, new(-1.0f, .78f, .3f), 3, 31);
            B(d, "Humidor box", new(.95f, .83f, .3f), new(.32f, .1f, .24f), OfficeKit.Ebony, .012f);
            B(d, "Humidor inlay", new(.95f, .881f, .3f), new(.2f, .003f, .14f), OfficeKit.Brass, .001f);
            Tumbler(d, new(.55f, .78f, -.2f), true);
            Ashtray(d, new(.3f, .78f, .25f));
            B(d, "Pen tray", new(-.15f, .79f, .12f), new(.3f, .02f, .07f), OfficeKit.Bronze, .006f);
            S(d, "Pen", OfficeKit.Tube("pen", new List<Vector3> { new(-.07f, 0, 0), new(.07f, 0, 0) }, .005f, 8), OfficeKit.Lacquer, new(-.15f, .805f, .12f));
            B(d, "Leather folio", new(-.3f, .79f, -.1f), new(.42f, .02f, .3f), OfficeKit.EspressoPlain, .006f, false, 0, Yaw(8));
            // a discreet holographic pane rising from a slot in the desk, facing the executive
            B(d, "Pane slot", new(.75f, .783f, -.05f), new(.6f, .006f, .03f), OfficeKit.Bronze, .002f);
            var pane = S(d, "Holo pane", OfficeKit.Quad(.58f, .34f), OfficeKit.Screen("desk pane", OpsTex(), 1.1f), new(.75f, .97f, -.05f), Quaternion.Euler(-8, 0, 0), null, false);
            pane.gameObject.AddComponent<Keep>();
            B(d, "Pane glass", new(.75f, .97f, -.045f), new(.6f, .36f, .006f), OfficeKit.Smoked, .002f, false, 0, Quaternion.Euler(-8, 0, 0), false);
            ExecChair(d, "Executive chair", new(0, 0, -1.15f), 0, OfficeKit.Espresso, OfficeKit.EspressoPlain, .86f, true);
            Wingback(d, "Visitor chair", new(-.85f, 0, 1.95f), 180, OfficeKit.Cognac, OfficeKit.CognacPlain, false);
            Wingback(d, "Visitor chair", new(.85f, 0, 1.95f), 180, OfficeKit.Cognac, OfficeKit.CognacPlain, false);
        }

        // Private conference table under the second chandelier, with the holographic New Miami at its centre.
        void Conference()
        {
            var c = Group("Conference", new(-1.5f, 0, 5.45f));
            B(c, "Table top", new(0, .75f, 0), new(4.8f, .06f, 1.5f), OfficeKit.Marble, .02f, true);
            B(c, "Bronze apron", new(0, .712f, 0), new(4.5f, .02f, 1.2f), OfficeKit.Bronze, .004f);
            for (int s = -1; s <= 1; s += 2)
            {
                B(c, "Pedestal", new(s * 1.3f, .37f, 0), new(.5f, .7f, .72f), OfficeKit.Ebony, .02f, true);
                B(c, "Pedestal plinth", new(s * 1.3f, .03f, 0), new(.62f, .06f, .84f), OfficeKit.Bronze, .01f);
            }
            foreach (float x in new[] { -1.6f, 0f, 1.6f })
            {
                ExecChair(c, "Conference chair", new(x, 0, 1.2f), 180, OfficeKit.BlackTuft, OfficeKit.BlackHide, .62f, true);
                ExecChair(c, "Conference chair", new(x, 0, -1.2f), 0, OfficeKit.BlackTuft, OfficeKit.BlackHide, .62f, true);
            }
            ExecChair(c, "Conference chair", new(-2.85f, 0, 0), 90, OfficeKit.BlackTuft, OfficeKit.BlackHide, .62f, true);
            ExecChair(c, "Conference chair", new(2.85f, 0, 0), -90, OfficeKit.BlackTuft, OfficeKit.BlackHide, .62f, true);
            // projector: a bronze disc set into the marble, the city floats above it (built once the city plan has loaded)
            S(c, "Projector", OfficeKit.Turned("projector", new[] { P(0, 0), P(.3f, 0), P(.32f, .01f), P(.3f, .016f), P(0, .016f) }, 40), OfficeKit.DarkBronze, new(0, .78f, 0));
            S(c, "Projector lens", OfficeKit.Turned("lens", new[] { P(0, 0), P(.24f, 0), P(.24f, .002f), P(0, .002f) }, 40), OfficeKit.Holo, new(0, .796f, 0), null, null, false).gameObject.AddComponent<Keep>();
            holoAnchor = Group("Holo anchor", new(0, .8f, 0), 0, c); holoAnchor.gameObject.AddComponent<Keep>();
            Chandelier(c, new(0, H, 0), 1.6f, .62f, 6, 1700, false);
        }
        Transform holoAnchor;

        // Warm, layered light: cove washes, a soft fill, and accents; then local exposure and reflections.
        void Lighting()
        {
            var l = Group("Lighting", Vector3.zero);
            // cove washes along the four sides of the recessed ceiling
            float ix = W / 2 - 1.1f, iz = D / 2 - 1.1f;
            foreach (var (at, len, yaw) in new[] { (new Vector3(0, H - .35f, -iz - .15f), 2 * ix, 0f), (new Vector3(0, H - .35f, iz + .15f), 2 * ix, 0f), (new Vector3(-ix - .15f, H - .35f, 0), 2 * iz, 90f), (new Vector3(ix + .15f, H - .35f, 0), 2 * iz, 90f) })
            {
                var cove = OfficeKit.Lamp(l, at, 2600, 9, OfficeKit.Warm); cove.transform.localRotation = Yaw(yaw);
                cove.type = LightType.Tube; cove.areaSize = new Vector2(len, .02f);
                cove.lightUnit = LightUnit.Lumen; cove.intensity = 2600; cove.range = 9;
            }
            // general fill, high and soft, so the dark materials still read
            OfficeKit.Lamp(l, new(-4f, 4.6f, 0), 1400, 15, OfficeKit.Warm);
            OfficeKit.Lamp(l, new(5f, 4.6f, 0), 1400, 15, OfficeKit.Warm);
            // desk key light: a narrow spot from the soffit onto the desk
            OfficeKit.Lamp(l, new(11.2f, H - .52f, 0), 900, 9, OfficeKit.Warm, LightType.Spot, new Vector3(-.5f, -1, 0), 55, true);
            // entrance: two pin spots on the crest medallion and the doors
            OfficeKit.Lamp(l, new(0, H - .52f, -8.2f), 500, 8, OfficeKit.Warm, LightType.Spot, new Vector3(0, -1, .3f), 50);
        }

        void Atmosphere()
        {
            // a local volume: interior exposure (eased between day and night) and a tamed sky ambient
            var go = new GameObject("Office look"); go.transform.SetParent(room, false); go.transform.localPosition = new(0, H / 2, -2.5f);   // default layer: the camera's volume mask
            var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new(W + .6f, H + .8f, D + 11f);
            look = go.AddComponent<Volume>(); look.isGlobal = false; look.priority = 60; look.blendDistance = .6f;
            lookProfile = ScriptableObject.CreateInstance<VolumeProfile>(); lookProfile.name = "Executive office look";
            var ex = lookProfile.Add<Exposure>(true); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(7f);
            var ind = lookProfile.Add<IndirectLightingController>(true); ind.indirectDiffuseLightingMultiplier.Override(.2f); ind.reflectionLightingMultiplier.Override(1f);
            var wb = lookProfile.Add<WhiteBalance>(true); wb.temperature.Override(12f);
            var fog = lookProfile.Add<Fog>(true); fog.enableVolumetricFog.Override(false); fog.meanFreePath.Override(400f);
            var bloom = lookProfile.Add<Bloom>(true); bloom.intensity.Override(.22f); bloom.threshold.Override(1.1f); bloom.scatter.Override(.6f);
            look.sharedProfile = lookProfile;
            // a reflection probe for the marble, glass and bronze, rendered on demand
            var pg = new GameObject("Office reflections"); pg.transform.SetParent(room, false); pg.transform.localPosition = new(0, H / 2, 0);
            pg.AddComponent<ReflectionProbe>();
            probe = pg.AddComponent<HDAdditionalReflectionData>();
            probe.mode = ProbeSettings.Mode.Realtime; probe.realtimeMode = ProbeSettings.RealtimeMode.OnDemand;
            probe.influenceVolume.shape = InfluenceShape.Box; probe.influenceVolume.boxSize = new Vector3(W, H, D);
            probe.influenceVolume.boxBlendDistancePositive = Vector3.one * .4f; probe.influenceVolume.boxBlendDistanceNegative = Vector3.one * .4f;
            nextProbe = Time.time + 2;
        }

        // Scales every office light and glow together (for tuning against the exposure).
        readonly Dictionary<Light, float> baseLumen = new(); readonly Dictionary<Material, Color> baseGlow = new(); float appliedScale = 1;
        internal static float Brightness = 1;
        void ApplyBrightness()
        {
            if (Mathf.Approximately(appliedScale, Brightness)) return; appliedScale = Brightness;
            foreach (var l in GetComponentsInChildren<Light>(true)) { if (!baseLumen.ContainsKey(l)) baseLumen[l] = l.intensity; l.intensity = baseLumen[l] * Brightness; }
            foreach (var r in GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials)
                    if (m && m.HasProperty("_UnlitColor") && m.shader.name == "HDRP/Unlit") { if (!baseGlow.ContainsKey(m)) baseGlow[m] = m.GetColor("_UnlitColor"); m.SetColor("_UnlitColor", baseGlow[m] * Brightness); }
        }
        internal static float DayEV = 7.6f, NightEV = 4.8f, DayAmbient = .01f, NightAmbient = .35f, DayReflections = .3f;
        void UpdateLook()
        {
            ApplyBrightness();
            if (!lookProfile) return; float night = WorldTimeManager.NightWeight;
            if (lookProfile.TryGet<Exposure>(out var ex)) ex.fixedExposure.Override(Mathf.Lerp(DayEV, NightEV, night));
            if (lookProfile.TryGet<IndirectLightingController>(out var ind))
            {   // daylight through the glass would otherwise wash the dark interior blue: keep sky ambient and reflections low by day
                ind.indirectDiffuseLightingMultiplier.Override(Mathf.Lerp(DayAmbient, NightAmbient, night));
                ind.reflectionLightingMultiplier.Override(Mathf.Lerp(DayReflections, 1f, night));
            }
            if (lookProfile.TryGet<WhiteBalance>(out var wb)) wb.temperature.Override(Mathf.Lerp(28f, 8f, night));
            if (probe && Time.time > nextProbe)
            {
                var gb = GameBootstrap.Instance; bool inside = gb && gb.Player && SkydeckDestinations.InOffice(gb.Player.transform.position);
                probe.RequestRenderNextUpdate(); nextProbe = Time.time + (inside ? 45 : 600);
            }
        }
    }
}

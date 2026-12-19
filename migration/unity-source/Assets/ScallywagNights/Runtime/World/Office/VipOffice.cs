// The Scallywag Industries executive office, crowning the Skydeck: a dark, panelled private study in the manner of an
// old-world gentlemen's club re-imagined for 2099. Charcoal lacquered panelling with raised mouldings, ebonised oak
// floors, full-height lit bookcases, a coffered ceiling with warm coves, wrought-iron chandeliers, cognac and espresso
// tufted leather, a black-marble feature wall with a map of New Miami, a floor-to-ceiling skyline window framed in
// heavy drapes, a private bar and walk-in cedar humidor, a conference table with a holographic city, and a security
// command centre hidden behind a swinging bookcase. Entered from the private lift through oversized double doors.
//
// Room frame (metres, floor at y = 0): x across (-13 west … +13 east), z depth (-9 entrance wall … +9 window wall).
// The lift vestibule lies behind the entrance doors (z -13.3 … -9.3), the command centre behind the east bookcase.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    internal sealed partial class VipOffice : MonoBehaviour
    {
        internal const float W = 26, D = 18, H = 6f;
        internal static readonly Vector3 LiftLocal = new(0, .06f, -12.3f), ArrivalLocal = new(0, .1f, -10.9f);
        internal static VipOffice Instance { get; private set; }
        Transform room, moving;
        Volume look; VolumeProfile lookProfile; HDAdditionalReflectionData probe;
        float nextProbe;

        internal static Transform Build(Transform parent, Vector3 origin)
        {
            var room = new GameObject("Scallywag Executive Office").transform;
            room.SetParent(parent, true); room.position = origin; room.rotation = Quaternion.identity;
            var office = room.gameObject.AddComponent<VipOffice>(); Instance = office; office.room = room;
            office.moving = new GameObject("Moving parts").transform; office.moving.SetParent(room, false);
            office.Shell(); office.Ceiling(); office.Window(); office.Entrance(); office.Vestibule();
            office.FeatureWall(); office.WestWall(); office.Lounge(); office.Bar(); office.Humidor(); office.Desk(); office.Conference();
            office.CommandCentre(); office.Lighting(); office.Atmosphere();
            int batches = OfficeKit.Combine(room, t => t.IsChildOf(office.moving) || t.GetComponentInParent<Keep>() != null);
            Debug.Log($"[VipOffice] built: {batches} batches, {room.GetComponentsInChildren<Seat>().Length} seats, {room.GetComponentsInChildren<Light>().Length} lights");
            return room;
        }
        void OnDestroy() { if (Instance == this) Instance = null; if (lookProfile) Destroy(lookProfile); }

        // Parts that must stay separate renderers (screens, holograms, animated glow).
        internal sealed class Keep : MonoBehaviour { }

        // ------------------------------------------------------------------ helpers
        Transform Group(string name, Vector3 local, float yaw = 0, Transform parent = null)
        {
            var g = new GameObject(name).transform; g.SetParent(parent ? parent : room, false); g.localPosition = local; g.localRotation = Quaternion.Euler(0, yaw, 0); return g;
        }
        static Transform B(Transform p, string n, Vector3 at, Vector3 size, Material m, float r = .01f, bool collide = false, float puff = 0, Quaternion? rot = null, bool shadows = true)
            => OfficeKit.Box(p, n, at, size, m, r, collide, rot, puff, shadows);
        static Transform S(Transform p, string n, Mesh mesh, Material m, Vector3 at, Quaternion? rot = null, Vector3? scale = null, bool shadows = true)
            => OfficeKit.Put(p, n, mesh, m, at, rot, scale, false, shadows);
        // Furniture blocks people but not the camera (layer 2 is outside the camera's collision mask), so a seated
        // player's camera can sit behind a high-backed chair instead of being pushed into their head.
        static void Solid(Transform p, Vector3 at, Vector3 size) { OfficeKit.Collider(p, at, size); p.GetChild(p.childCount - 1).gameObject.layer = 2; }
        static Quaternion Yaw(float y) => Quaternion.Euler(0, y, 0);

        // ------------------------------------------------------------------ architecture
        void Shell()
        {
            var a = room;
            // floors: ebonised oak in the office, black marble in the vestibule, oak in the command centre
            B(a, "Floor", new(0, -.15f, 0), new(W, .3f, D), OfficeKit.Planks, 0, true);
            B(a, "Vestibule floor", new(0, -.15f, -11.3f), new(6.6f, .3f, 4.3f), OfficeKit.Marble, 0, true);
            B(a, "Command floor", new(8f, -.15f, -11.8f), new(9.7f, .3f, 5f), OfficeKit.Planks, 0, true);
            // entrance field: a black marble threshold inlay with brass banding and the crest medallion
            B(a, "Entrance marble", new(0, .004f, -7.3f), new(6.4f, .008f, 3.4f), OfficeKit.Marble, 0);
            foreach (var (at, size) in new[] { (new Vector3(0, .009f, -5.6f), new Vector3(6.4f, .004f, .03f)), (new Vector3(-3.2f, .009f, -7.3f), new Vector3(.03f, .004f, 3.4f)), (new Vector3(3.2f, .009f, -7.3f), new Vector3(.03f, .004f, 3.4f)) })
                B(a, "Brass banding", at, size, OfficeKit.Brass, 0);
            S(a, "Crest medallion", OfficeKit.Turned("medallion", new[] { new Vector2(0, 0), new Vector2(.82f, 0), new Vector2(.82f, .006f), new Vector2(0, .006f) }, 64), OfficeKit.Brass, new(0, .006f, -7.3f));
            S(a, "Crest", OfficeKit.Quad(1.5f, 1.5f), ArchKit.Crest, new(0, .0135f, -7.3f), Quaternion.Euler(90, 0, 0), null, false);
            B(a, "Door threshold", new(0, .005f, -9.15f), new(3.3f, .01f, .32f), OfficeKit.Marble, 0);

            // walls (the entrance wall opens for the double doors and the hidden command-centre door)
            B(a, "West wall", new(-W / 2 - .15f, H / 2, 0), new(.3f, H, D), OfficeKit.Panelling, 0, true);
            B(a, "East wall", new(W / 2 + .15f, H / 2, 0), new(.3f, H, D), OfficeKit.Panelling, 0, true);
            B(a, "Entrance wall west", new(-7.3f, H / 2, -9.15f), new(11.4f, H, .3f), OfficeKit.Panelling, 0, true);
            B(a, "Entrance wall centre", new(4.65f, H / 2, -9.15f), new(6.1f, H, .3f), OfficeKit.Panelling, 0, true);
            B(a, "Entrance wall east", new(10.95f, H / 2, -9.15f), new(4.1f, H, .3f), OfficeKit.Panelling, 0, true);
            B(a, "Door lintel", new(0, 5.2f, -9.15f), new(3.2f, 1.6f, .3f), OfficeKit.Panelling, 0, true);
            B(a, "Hidden door lintel", new(8.3f, 4.35f, -9.15f), new(1.2f, 3.3f, .3f), OfficeKit.Panelling, 0, true);

            // skirting and a picture rail on the panelled walls
            foreach (var (at, size) in new[] {
                (new Vector3(-W / 2 + .012f, .07f, 0), new Vector3(.024f, .14f, D)), (new Vector3(W / 2 - .012f, .07f, 0), new Vector3(.024f, .14f, D)),
                (new Vector3(-7.3f, .07f, -9 + .012f), new Vector3(11.4f, .14f, .024f)), (new Vector3(4.65f, .07f, -9 + .012f), new Vector3(6.1f, .14f, .024f)), (new Vector3(10.95f, .07f, -9 + .012f), new Vector3(4.1f, .14f, .024f)) })
                B(a, "Skirting", at, size, OfficeKit.Lacquer, .004f);

            // exterior: a dark bronze monolith (open on the window side), invisible from inside (single-sided)
            var shell = new GameObject("Exterior cladding").transform; shell.SetParent(a, false);
            var lo = new Vector3(-W / 2 - .35f, -.5f, -14.5f); var hi = new Vector3(W / 2 + .35f, H + .5f, D / 2 + .06f);
            shell.gameObject.AddComponent<MeshFilter>().sharedMesh = ShellMesh(lo, hi, true);
            shell.gameObject.AddComponent<MeshRenderer>().sharedMaterial = ArchKit.Curtain;   // the tower's own curtain wall: smoked glass, bronze mullions, lit rooms at night
            var caps = new GameObject("Exterior soffit and roof").transform; caps.SetParent(a, false);
            caps.gameObject.AddComponent<MeshFilter>().sharedMesh = ShellMesh(lo, hi, false);
            caps.gameObject.AddComponent<MeshRenderer>().sharedMaterial = OfficeKit.DarkBronze;
            // the underside, seen from the Skydeck: a grid of warm downlights in the bronze soffit
            var disc = OfficeKit.Turned("soffit light", new[] { new Vector2(0, 0), new Vector2(.09f, 0), new Vector2(.09f, .004f), new Vector2(0, .004f) }, 18);
            for (float x = -W / 2 + 1; x <= W / 2 - .9f; x += 2f) for (float z = -13.5f; z <= D / 2 - .5f; z += 2f)
                S(a, "Soffit light", disc, OfficeKit.Cream, new(x, lo.y - .006f, z), null, null, false);
            B(a, "Window fascia base", new(0, -.25f, D / 2 + .05f), new(W + .7f, .5f, .1f), OfficeKit.DarkBronze, .01f);
            B(a, "Window fascia head", new(0, H + .25f, D / 2 + .05f), new(W + .7f, .5f, .1f), OfficeKit.DarkBronze, .01f);
            B(a, "Fascia light line", new(0, H + .02f, D / 2 + .11f), new(W + .6f, .025f, .02f), OfficeKit.Cove, 0, false, 0, null, false);
        }

        // An open box (no +z face) whose faces point outward.
        static Mesh ShellMesh(Vector3 lo, Vector3 hi, bool sides)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            void Q(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 outward)
            {
                int s = v.Count; v.AddRange(new[] { p0, p1, p2, p3 });
                foreach (var p in new[] { p0, p1, p2, p3 }) uv.Add(Mathf.Abs(outward.y) > .5f ? new Vector2(p.x, p.z) : Mathf.Abs(outward.x) > .5f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                var n = Vector3.Cross(p1 - p0, p2 - p0);
                if (Vector3.Dot(n, outward) > 0) t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 }); else t.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            }
            if (!sides)
            {
                Q(new(lo.x, lo.y, lo.z), new(hi.x, lo.y, lo.z), new(hi.x, lo.y, hi.z), new(lo.x, lo.y, hi.z), Vector3.down);
                Q(new(lo.x, hi.y, lo.z), new(hi.x, hi.y, lo.z), new(hi.x, hi.y, hi.z), new(lo.x, hi.y, hi.z), Vector3.up);
            }
            else
            {
                Q(new(lo.x, lo.y, lo.z), new(lo.x, hi.y, lo.z), new(lo.x, hi.y, hi.z), new(lo.x, lo.y, hi.z), Vector3.left);
                Q(new(hi.x, lo.y, lo.z), new(hi.x, hi.y, lo.z), new(hi.x, hi.y, hi.z), new(hi.x, lo.y, hi.z), Vector3.right);
                if (!ScallywagEstate.NewTowers) Q(new(lo.x, lo.y, lo.z), new(hi.x, lo.y, lo.z), new(hi.x, hi.y, lo.z), new(lo.x, hi.y, lo.z), Vector3.back);   // on the skybridge the residents' corridor closes that side
            }
            var m = new Mesh { name = sides ? "Office shell sides" : "Office shell caps" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        // Coffered ceiling: a perimeter soffit with a warm cove washing the recessed field, ebonised beams in a grid.
        void Ceiling()
        {
            var c = Group("Ceiling", Vector3.zero);
            B(c, "Ceiling", new(0, H + .15f, 0), new(W, .3f, D), OfficeKit.Ceiling, 0, true);
            const float drop = .5f, deep = 1.1f; float y = H - drop / 2;
            B(c, "Soffit south", new(0, y, -D / 2 + deep / 2), new(W, drop, deep), OfficeKit.Ceiling, .01f);
            B(c, "Soffit north", new(0, y, D / 2 - deep / 2), new(W, drop, deep), OfficeKit.Ceiling, .01f);
            B(c, "Soffit west", new(-W / 2 + deep / 2, y, 0), new(deep, drop, D - 2 * deep), OfficeKit.Ceiling, .01f);
            B(c, "Soffit east", new(W / 2 - deep / 2, y, 0), new(deep, drop, D - 2 * deep), OfficeKit.Ceiling, .01f);
            float ix = W / 2 - deep, iz = D / 2 - deep;
            // the cove: an upstand lip on the soffit's inner edge hiding a warm LED line, bronze reveal beneath
            foreach (var (at, size) in new[] { (new Vector3(0, 0, -iz), new Vector3(2 * ix, 0, 0)), (new Vector3(0, 0, iz), new Vector3(2 * ix, 0, 0)), (new Vector3(-ix, 0, 0), new Vector3(0, 0, 2 * iz)), (new Vector3(ix, 0, 0), new Vector3(0, 0, 2 * iz)) })
            {
                bool alongX = size.x > 0; var len = alongX ? size.x : size.z;
                var lip = alongX ? new Vector3(len, .12f, .05f) : new Vector3(.05f, .12f, len);
                var off = alongX ? new Vector3(0, 0, -Mathf.Sign(at.z) * .025f) : new Vector3(-Mathf.Sign(at.x) * .025f, 0, 0);
                B(c, "Cove lip", at + off + new Vector3(0, H - drop + .06f, 0), lip, OfficeKit.Ceiling, .005f);
                var strip = alongX ? new Vector3(len - .1f, .015f, .02f) : new Vector3(.02f, .015f, len - .1f);
                var inset = alongX ? new Vector3(0, 0, Mathf.Sign(at.z) * .12f) : new Vector3(Mathf.Sign(at.x) * .12f, 0, 0);
                B(c, "Cove LED", at + inset + new Vector3(0, H - drop + .01f, 0), strip, OfficeKit.Cove, 0, false, 0, null, false);
                var rev = alongX ? new Vector3(len, .012f, .012f) : new Vector3(.012f, .012f, len);
                B(c, "Bronze reveal", at + off * 2 + new Vector3(0, H - drop - .006f, 0), rev, OfficeKit.Bronze, 0, false, 0, null, false);
            }
            // beams: four across, two along (coffer centres at x -7.5 / -1.5 / 4.5 / 10.5 and z -6 / 0 / 5.45)
            foreach (float x in new[] { -10.5f, -4.5f, 1.5f, 7.5f }) B(c, "Coffer beam", new(x, H - .19f, 0), new(.34f, .38f, 2 * iz), OfficeKit.Lacquer, .02f);
            foreach (float z in new[] { -3f, 3f }) B(c, "Coffer beam", new(0, H - .19f, z), new(2 * ix, .38f, .34f), OfficeKit.Lacquer, .02f);
            foreach (float x in new[] { -10.5f, -4.5f, 1.5f, 7.5f }) foreach (float z in new[] { -3f, 3f }) B(c, "Beam boss", new(x, H - .39f, z), new(.42f, .04f, .42f), OfficeKit.Bronze, .01f);
            // a fine bronze bead under every beam
            foreach (float x in new[] { -10.5f, -4.5f, 1.5f, 7.5f }) B(c, "Beam bead", new(x, H - .385f, 0), new(.03f, .012f, 2 * iz), OfficeKit.Bronze, 0, false, 0, null, false);
            foreach (float z in new[] { -3f, 3f }) B(c, "Beam bead", new(0, H - .385f, z), new(2 * ix, .012f, .03f), OfficeKit.Bronze, 0, false, 0, null, false);
            // recessed pin-hole downlights in the soffit
            var pin = OfficeKit.Turned("pin", new[] { new Vector2(0, 0), new Vector2(.045f, 0), new Vector2(.045f, .004f), new Vector2(0, .004f) }, 20);
            for (float x = -11.5f; x <= 11.6f; x += 2.3f) foreach (float z in new[] { -D / 2 + .55f, D / 2 - .55f })
                S(c, "Downlight", pin, OfficeKit.Cream, new(x, H - drop - .005f, z), Quaternion.Euler(180, 0, 0), null, false);
        }

        // Floor-to-ceiling glazing along the north wall, slim bronze mullions, black marble sill, heavy charcoal drapes.
        void Window()
        {
            var w = Group("Skyline window", Vector3.zero);
            int bays = 10; float bay = W / bays;
            for (int i = 0; i < bays; i++)
            {
                B(w, "Glass", new(-W / 2 + bay * (i + .5f), H / 2, D / 2 + .01f), new(bay - .06f, H, .024f), OfficeKit.TintInside, 0, true, 0, null, false);
                S(w, "One-way skin", OfficeKit.Quad(bay - .06f, H), OfficeKit.MirrorTint, new(-W / 2 + bay * (i + .5f), H / 2, D / 2 + .035f), Quaternion.Euler(0, 180, 0), null, false);   // faces out only
            }
            for (int i = 0; i <= bays; i++) B(w, "Mullion", new(-W / 2 + bay * i, H / 2, D / 2), new(.07f, H, .2f), OfficeKit.DarkBronze, .008f);
            B(w, "Sill", new(0, .05f, D / 2 - .14f), new(W, .1f, .3f), OfficeKit.Marble, .01f, true);
            // drapes hang from a track in the soffit, gathered at the ends and between the bays
            var track = new List<Vector3> { new(-W / 2 + .2f, 0, 0), new(W / 2 - .2f, 0, 0) };
            S(w, "Curtain track", OfficeKit.Tube("track", track, .016f, 8), OfficeKit.Bronze, new(0, H - .52f, D / 2 - .3f));
            foreach (var (x, width) in new[] { (-12.25f, 1.3f), (-6.6f, 1.1f), (-3.7f, 1.1f), (5.0f, 1.1f), (12.25f, 1.3f) })
            {
                var drape = S(w, "Drape", OfficeKit.Drape(width, H - .56f, 3, .07f), OfficeKit.Velvet, new(x, .02f, D / 2 - .32f));
                drape.GetComponent<MeshRenderer>().sharedMaterial = OfficeKit.Velvet;
            }
        }

        // Oversized double doors: ebonised leaves with raised panels and long bronze pulls, swinging into the room.
        void Entrance()
        {
            var e = Group("Entrance", new(0, 0, -9));
            // casing: a stepped ebony architrave round the opening, both faces
            var arch = new List<Vector3> { new(-1.6f, 0, 0), new(-1.6f, 4.4f, 0), new(1.6f, 4.4f, 0), new(1.6f, 0, 0) };
            var profile = new[] { new Vector2(0, 0), new Vector2(0, .05f), new Vector2(.06f, .05f), new Vector2(.08f, .035f), new Vector2(.16f, .035f), new Vector2(.18f, .02f), new Vector2(.2f, 0) };
            S(e, "Architrave", OfficeKit.Sweep("architrave in", arch, profile, Vector3.forward, false), OfficeKit.Ebony, new(0, 0, .005f));
            var archOut = new List<Vector3>(arch); archOut.Reverse();
            S(e, "Architrave", OfficeKit.Sweep("architrave out", archOut, profile, Vector3.back, false), OfficeKit.Ebony, new(0, 0, -.305f));
            B(e, "Jamb", new(-1.62f, 2.2f, -.15f), new(.04f, 4.4f, .3f), OfficeKit.Ebony, .005f);
            B(e, "Jamb", new(1.62f, 2.2f, -.15f), new(.04f, 4.4f, .3f), OfficeKit.Ebony, .005f);
            B(e, "Head jamb", new(0, 4.42f, -.15f), new(3.28f, .04f, .3f), OfficeKit.Ebony, .005f);
            // brass lettering over the doors, inside
            var sign = Lettering.Build("SCALLYWAG INDUSTRIES", .16f, OfficeKit.Brass, null);
            sign.SetParent(e, false); sign.localPosition = new(0, 4.86f, .02f); sign.localRotation = Quaternion.identity; sign.gameObject.AddComponent<Keep>();
            for (int side = -1; side <= 1; side += 2)
            {
                var hinge = new GameObject(side < 0 ? "Door leaf west" : "Door leaf east").transform; hinge.SetParent(moving, false);
                hinge.position = room.TransformPoint(new Vector3(side * 1.58f, 0, -9.15f)); hinge.rotation = room.rotation;
                var leaf = Group("Leaf", new(-side * .785f, 0, 0), 0, hinge);
                B(leaf, "Door slab", new(0, 2.19f, 0), new(1.55f, 4.36f, .08f), OfficeKit.Ebony, .008f, true);
                for (int face = -1; face <= 1; face += 2)
                {
                    foreach (var (y, h) in new[] { (.75f, 1.0f), (2.85f, 2.6f) })
                    {
                        B(leaf, "Raised panel", new(0, y, face * .045f), new(1.15f, h, .02f), OfficeKit.Ebony, .012f);
                        B(leaf, "Panel bead", new(0, y, face * .043f), new(1.2f, h + .05f, .012f), OfficeKit.Lacquer, .004f);
                    }
                    var pull = new List<Vector3> { new(0, 0, 0), new(0, 0, face * .06f), new(0, 1.3f, face * .06f), new(0, 1.3f, 0) };
                    S(leaf, "Bronze pull", OfficeKit.Tube("pull " + face, pull, .016f, 12, false), OfficeKit.Bronze, new(-side * .58f, .95f, face * .04f));
                }
                var door = hinge.gameObject.AddComponent<SwingDoor>(); door.angle = side < 0 ? -96 : 96; door.centre = room.TransformPoint(new Vector3(0, 1, -9.15f)); door.reach = 3.4f;
                hinge.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            }
        }

        // The lift lobby: black marble, a backlit crest over bronze lift doors, a console and sconces.
        void Vestibule()
        {
            var v = Group("Lift vestibule", Vector3.zero);
            B(v, "Vestibule west wall", new(-3.15f, 2.3f, -11.3f), new(.3f, 4.6f, 4.3f), OfficeKit.Marble, 0, true);
            B(v, "Vestibule east wall", new(3.15f, 2.3f, -11.8f), new(.3f, 4.6f, 5.3f), OfficeKit.Marble, 0, true);
            if (!ScallywagEstate.NewTowers) B(v, "Vestibule back wall", new(0, 2.3f, -13.45f), new(6.6f, 4.6f, .3f), OfficeKit.Marble, 0, true);
            else
            {   // on the skybridge the back wall opens on the residents' corridor: marble either side of glass doors in the bronze portal
                foreach (var s in new[] { -1, 1 }) B(v, "Vestibule back wall", new(s * 2.15f, 2.3f, -13.45f), new(2.3f, 4.6f, .3f), OfficeKit.Marble, 0, true);
                B(v, "Vestibule back wall head", new(0, 3.85f, -13.45f), new(2.0f, 1.5f, .3f), OfficeKit.Marble, 0, true);
            }
            B(v, "Vestibule ceiling", new(0, 4.75f, -11.3f), new(6.6f, .3f, 4.3f), OfficeKit.Ceiling, 0, true);
            B(v, "Vestibule cove", new(0, 4.58f, -11.3f), new(5.4f, .04f, 3.2f), OfficeKit.Lacquer, .01f);
            B(v, "Vestibule cove glow", new(0, 4.595f, -11.3f), new(5.2f, .01f, 3.0f), OfficeKit.Cove, 0, false, 0, null, false);
            // lift: bronze doors in a marble portal
            float z = -13.29f;
            if (!ScallywagEstate.NewTowers) B(v, "Lift portal", new(0, 1.55f, z + .02f), new(2.0f, 3.1f, .04f), OfficeKit.DarkBronze, .01f);
            else foreach (var (at, size) in new[] { (new Vector3(-1.0f, 1.55f, z), new Vector3(.08f, 3.1f, .32f)), (new Vector3(1.0f, 1.55f, z), new Vector3(.08f, 3.1f, .32f)), (new Vector3(0, 3.1f, z), new Vector3(2.08f, .08f, .32f)) })
                    B(v, "Door portal", at, size, OfficeKit.DarkBronze, .01f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (ScallywagEstate.NewTowers)
                {   // sliding smoked-glass doors to the corridor (they open for whoever walks up)
                    var leaf = B(v, "Corridor door", new(s * .45f, 1.4f, z - .1f), new(.88f, 2.7f, .03f), OfficeKit.Smoked, .006f, true);
                    leaf.gameObject.AddComponent<SlideDoor>().travel = s * .86f;
                    continue;
                }
                B(v, "Lift door", new(s * .45f, 1.4f, z + .05f), new(.88f, 2.7f, .03f), OfficeKit.Bronze, .006f);
                B(v, "Lift door seam", new(s * .005f, 1.4f, z + .066f), new(.004f, 2.7f, .004f), OfficeKit.Lacquer, 0);
            }
            B(v, "Lift indicator", new(0, 2.95f, z + .05f), new(.5f, .05f, .01f), OfficeKit.Cream, 0, false, 0, null, false);
            // the illuminated crest: bronze emblem on a halo of warm light, recessed in a marble niche
            B(v, "Crest niche", new(0, 3.75f, z + .01f), new(1.25f, 1.25f, .02f), OfficeKit.Lacquer, .01f);
            var halo = S(v, "Crest halo", OfficeKit.Quad(1.4f, 1.4f), OfficeKit.Glow("crest halo", new Color(1f, .62f, .3f) * 1.3f), new(0, 3.75f, z + .025f), Yaw(180), null, false);
            halo.GetComponent<MeshRenderer>().sharedMaterial.SetTexture("_UnlitColorMap", HaloTex());
            S(v, "Illuminated crest", OfficeKit.Quad(1.1f, 1.1f), ArchKit.Crest, new(0, 3.75f, z + .06f), Yaw(180), null, false);
            // console table with a sculpture and a pair of sconces
            Console(v, new(-2.55f, 0, -11.3f), 90);
            Sconce(v, new(-2.97f, 2.3f, -12.4f), 90); Sconce(v, new(-2.97f, 2.3f, -10.2f), 90);
            Sconce(v, new(2.97f, 2.3f, -12.4f), -90); Sconce(v, new(2.97f, 2.3f, -10.2f), -90);
            ArtFrame(v, "Vestibule painting", new(2.98f, 2.0f, -11.3f), -90, 1.5f, 1.1f, Dusk(7));
            OfficeKit.Lamp(v, new(0, 4.3f, -11.0f), 2200, 8, OfficeKit.Warm);
            OfficeKit.Lamp(v, new(0, 4.2f, -12.6f), 260, 3, OfficeKit.Warm, LightType.Spot, new Vector3(0, -.3f, -1), 50);
        }
        static Texture2D halo;
        static Texture2D HaloTex()
        {
            if (halo) return halo; int n = 128; halo = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            { float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1; float d = Mathf.Abs(u) + Mathf.Abs(v) * 1.12f; float k = Mathf.Clamp01(1 - Mathf.Abs(d - .72f) / .3f); k = k * k; px[y * n + x] = new Color(k, k, k, 1); }
            halo.SetPixels(px); halo.Apply(); return halo;
        }

        // East: black marble feature wall with the map of New Miami, a credenza beneath, lit bookcases either side.
        void FeatureWall()
        {
            var f = Group("Feature wall", new(W / 2, 0, 0), -90);   // local +z faces into the room (towards -x)
            B(f, "Marble cladding", new(0, 2.75f, .03f), new(5.0f, 5.5f, .06f), OfficeKit.Marble, .005f, true);
            foreach (var (at, size) in new[] { (new Vector3(-2.52f, 2.75f, .04f), new Vector3(.04f, 5.5f, .08f)), (new Vector3(2.52f, 2.75f, .04f), new Vector3(.04f, 5.5f, .08f)), (new Vector3(0, 5.5f, .04f), new Vector3(5.08f, .04f, .08f)) })
                B(f, "Bronze reveal", at, size, OfficeKit.Bronze, .004f);
            // behind the desk: a large framed portrait of Omar (Bully) beside his brother, the user's photograph (Resources/omar-portrait)
            var portrait = Resources.Load<Texture2D>("omar-portrait");
            if (portrait) ArtFrame(f, "Portrait of Omar", new(0, 2.72f, .07f), 0, 2.8f, 2.8f * 1117f / 886f, OfficeKit.Lit("Omar portrait", Color.white, .25f, 0, portrait), .1f);   // the photo is 886 x 1117 (the import may square the texture)
            else ArtFrame(f, "Map of New Miami", new(0, 2.55f, .07f), 0, 3.4f, 2.1f, MapArt(), .09f);
            // a bronze crest above the map, lit from behind
            var halo2 = S(f, "Crest halo", OfficeKit.Quad(.8f, .8f), OfficeKit.Glow("crest halo small", new Color(1f, .62f, .3f) * 1.1f), new(0, 5.05f, .075f), Yaw(180), null, false);
            halo2.GetComponent<MeshRenderer>().sharedMaterial.SetTexture("_UnlitColorMap", HaloTex());
            S(f, "Crest", OfficeKit.Quad(.5f, .5f), ArchKit.Crest, new(0, 5.05f, .09f), Yaw(180), null, false);
            Credenza(f, new(0, 0, .3f), 4.4f);
            Bookcase(f, "Bookcase south", new(-5.6f, 0, 0), 5.8f, 5, 101);
            Bookcase(f, "Bookcase north", new(5.6f, 0, 0), 5.8f, 5, 202);
            // picture light over the map
            PictureLight(f, new(0, portrait ? 4.58f : 3.75f, .16f), portrait ? 2.3f : 1.6f);
        }

        // West: a lit bookcase beside the window, panelling with a large painting over a sideboard.
        void WestWall()
        {
            var w = Group("West wall", new(-W / 2, 0, 0), 90);   // +z into the room (towards +x); local x runs towards -z
            Bookcase(w, "Bookcase west", new(-6.1f, 0, 0), 4.6f, 4, 303);
            ArtFrame(w, "Painting", new(.2f, 2.6f, .03f), 0, 2.6f, 1.75f, Dusk(3), .08f);
            PictureLight(w, new(.2f, 3.62f, .1f), 1.4f);
            Sideboard(w, new(.2f, 0, .28f), 2.8f);
            Sconce(w, new(-2.2f, 2.4f, .02f), 0); Sconce(w, new(2.6f, 2.4f, .02f), 0);
        }
    }

    // A hinged leaf that swings open when the player comes near (or on request), and closes behind them.
    internal sealed class SwingDoor : MonoBehaviour
    {
        public float angle = 95, reach = 3f; public Vector3 centre; public bool manual; internal bool wantOpen;
        float open; Quaternion closed; bool init;
        internal float Openness => open;
        void Update()
        {
            if (!init) { closed = transform.localRotation; init = true; }
            var gb = GameBootstrap.Instance; bool near = false;
            if (gb && gb.Player) near = (gb.Player.transform.position - centre).sqrMagnitude < reach * reach;
            if (!near && !manual) foreach (var a in Actor.All) if (a && !a.dead && (a.transform.position - centre).sqrMagnitude < 2.2f * 2.2f) { near = true; break; }
            bool target = manual ? wantOpen : near;
            open = Mathf.MoveTowards(open, target ? 1 : 0, Time.deltaTime * (target ? .85f : .6f));
            float k = open * open * (3 - 2 * open);
            transform.localRotation = closed * Quaternion.Euler(0, angle * k, 0);
        }
    }
}

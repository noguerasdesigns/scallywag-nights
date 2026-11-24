// Robert's moving truck: a white hover box truck with "ROBERT'S MOVING CO." on the box, rear roll door open. Bales loaded
// at the marina sit inside the box (you can see the load go down as each drop is made). It is the player's own vehicle
// while the delivery runs (F to get in), and missions can point at its tailgate ("truck" anchor).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.Story
{
    public class BoxTruck : MonoBehaviour
    {
        public static BoxTruck Instance { get; private set; }
        public const float Length = 7.6f, Width = 2.5f, Height = 3.3f;
        readonly List<GameObject> cargo = new List<GameObject>(); Transform hold;
        public int Bales => cargo.Count;
        public Vector3 Tailgate => transform.TransformPoint(new Vector3(0, 0, -Length / 2 - 1.1f));

        static Material M(Color c, float s, float m, Color emit = default)
        {
            var x = new Material(Shader.Find("HDRP/Lit")); x.SetColor("_BaseColor", c); x.SetFloat("_Smoothness", s); x.SetFloat("_Metallic", m);
            if (emit != default) { x.SetColor("_EmissiveColor", emit); x.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            try { HDMaterial.ValidateMaterial(x); } catch { } return x;
        }
        static Transform B(Transform p, Vector3 pos, Vector3 size, Material m, PrimitiveType t = PrimitiveType.Cube, Vector3 euler = default)
        { var g = GameObject.CreatePrimitive(t); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = size; g.transform.localRotation = Quaternion.Euler(euler); g.GetComponent<Renderer>().sharedMaterial = m; return g.transform; }

        public static BoxTruck Spawn(Vector3 at, float yaw)
        {
            if (Instance) Destroy(Instance.gameObject);
            var go = new GameObject("Robert's Box Truck"); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var t = go.transform;
            var wa = World.WorldAssets.Instance;
            var white = M(new Color(.9f, .9f, .88f), .55f, .1f); var cab = M(new Color(.12f, .14f, .17f), .7f, .5f); var glass = wa && wa.glassOpaque ? wa.glassOpaque : M(new Color(.02f, .03f, .04f), .95f, 0);
            var dark = M(new Color(.05f, .05f, .06f), .4f, .2f); var gold = M(new Color(.85f, .65f, .25f), .7f, .8f); var glow = M(new Color(.2f, .6f, 1f), .5f, 0, new Color(.2f, .6f, 1f) * 8f);
            var floor = M(new Color(.32f, .28f, .22f), .25f, 0);
            // box (rear 5.2 m), open at the back; cab up front
            float bz = -Length / 2 + 2.6f;
            B(t, new Vector3(0, 1.0f, bz), new Vector3(Width, .12f, 5.2f), floor);                                         // cargo floor
            B(t, new Vector3(-Width / 2 + .03f, 2.1f, bz), new Vector3(.06f, 2.3f, 5.2f), white); B(t, new Vector3(Width / 2 - .03f, 2.1f, bz), new Vector3(.06f, 2.3f, 5.2f), white);
            B(t, new Vector3(0, 3.25f, bz), new Vector3(Width, .1f, 5.2f), white); B(t, new Vector3(0, 2.1f, bz + 2.57f), new Vector3(Width, 2.3f, .06f), white);
            B(t, new Vector3(0, 3.05f, -Length / 2 + .02f), new Vector3(Width, .45f, .05f), white);                       // roll door, rolled up
            B(t, new Vector3(0, .9f, -Length / 2 - .25f), new Vector3(Width - .2f, .08f, .5f), dark);                    // step at the tailgate
            B(t, new Vector3(0, 1.55f, Length / 2 - 1.15f), new Vector3(Width - .05f, 1.5f, 2.3f), cab);                 // cab
            B(t, new Vector3(0, 2.0f, Length / 2 - .05f), new Vector3(Width - .25f, .7f, .05f), glass, PrimitiveType.Cube, new Vector3(-12, 0, 0)); // windscreen
            foreach (float s in new[] { -1f, 1f }) B(t, new Vector3(s * (Width / 2 - .01f), 1.95f, Length / 2 - 1.0f), new Vector3(.03f, .55f, 1.0f), glass);
            foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -Length / 2 + 1.0f, Length / 2 - 1.3f })
            { B(t, new Vector3(s * (Width / 2 - .1f), .5f, z), new Vector3(.75f, .22f, .75f), dark, PrimitiveType.Cylinder); B(t, new Vector3(s * (Width / 2 - .1f), .38f, z), new Vector3(.6f, .02f, .6f), glow, PrimitiveType.Cylinder); }   // hover pods
            B(t, new Vector3(0, .85f, 0), new Vector3(Width - .3f, .35f, Length - .4f), dark);                             // chassis
            // tail and head lights (tail-light material so the brakes light up)
            foreach (float s in new[] { -1f, 1f }) { var tl = B(t, new Vector3(s * (Width / 2 - .15f), 1.05f, -Length / 2 - .01f), new Vector3(.25f, .12f, .03f), wa && wa.taillight ? wa.taillight : dark); B(t, new Vector3(s * (Width / 2 - .3f), 1.25f, Length / 2 + .01f), new Vector3(.35f, .15f, .03f), wa && wa.headlight ? wa.headlight : white); }
            // the livery: name boards on both sides of the box
            foreach (float s in new[] { -1f, 1f }) Sign(t, new Vector3(s * (Width / 2 + .01f), 2.25f, bz), s);
            B(t, new Vector3(0, 3.31f, bz), new Vector3(Width + .02f, .04f, 5.22f), gold);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, Height / 2, 0); bc.size = new Vector3(Width, Height, Length);
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true;
            var bt = go.AddComponent<BoxTruck>(); bt.hold = new GameObject("Hold").transform; bt.hold.SetParent(t, false); bt.hold.localPosition = new Vector3(0, 1.06f, bz);
            Instance = bt; return bt;
        }

        static void Sign(Transform t, Vector3 at, float side)
        {
            const int W = 512, H = 128; var px = new Color[W * H]; for (int i = 0; i < px.Length; i++) px[i] = new Color(0, 0, 0, 0);
            World.PixelFont.Draw(px, W, H, "ROBERTS", 30, 64, 7, new Color(.05f, .07f, .12f));
            World.PixelFont.Draw(px, W, H, "MOVING CO", 30, 10, 6, new Color(.85f, .55f, .1f));
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; tex.SetPixels(px); tex.Apply();
            var wa = World.WorldAssets.Instance; var m = new Material(wa && wa.storeGlass ? wa.storeGlass : new Material(Shader.Find("HDRP/Lit")));
            m.SetTexture("_BaseColorMap", tex); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", .3f);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(q.GetComponent<Collider>()); q.transform.SetParent(t, false);
            q.transform.localPosition = at; q.transform.localRotation = Quaternion.Euler(0, side > 0 ? -90 : 90, 0); q.transform.localScale = new Vector3(4.4f, 1.1f, 1); q.GetComponent<Renderer>().sharedMaterial = m;
        }

        // Bales go into the box in rows from the front wall back.
        public void Load(int count)
        {
            for (int i = 0; i < count; i++)
            {
                int n = cargo.Count, layer = n / 8, k = n % 8;
                var b = MissionProps.Bale(n); b.transform.SetParent(hold, false); b.transform.localScale = Vector3.one * .9f;
                b.transform.localPosition = new Vector3((k % 2) * .9f - .45f, layer * .4f, 2.1f - (k / 2) * .58f); b.transform.localRotation = Quaternion.Euler(0, 90 + (n * 11 % 7) - 3, 0);
                cargo.Add(b);
            }
        }
        public void Unload(int count) { for (int i = 0; i < count && cargo.Count > 0; i++) { var b = cargo[cargo.Count - 1]; cargo.RemoveAt(cargo.Count - 1); Destroy(b); } }

        // A bundle of bales as carried by one person (five lashed together on a hand pallet).
        public static GameObject Bundle(int bales, out Vector3 size)
        {
            var root = new GameObject($"{bales} bales"); size = new Vector3(.95f, .62f, .6f);
            for (int i = 0; i < bales; i++)
            {
                var b = MissionProps.Bale(i * 3 + 1); b.transform.SetParent(root.transform, false); b.transform.localScale = Vector3.one * .5f;
                b.transform.localPosition = new Vector3((i % 2) * .48f - .24f + (i == 4 ? .24f : 0), (i / 2) * .22f, 0); b.transform.localRotation = Quaternion.Euler(0, (i * 17 % 9) - 4, 0);
            }
            return root;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}

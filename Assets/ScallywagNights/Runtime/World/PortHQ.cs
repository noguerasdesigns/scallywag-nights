// The Port of Miami as Police HQ (port of tools/port-hq.js): a headquarters tower, mech works with mechs in
// their assembly bays, precinct blocks, warehouses, container yards, watchtowers with sweeping searchlights
// and floodlight masts. Everything is placed on free port land, clear of the mapped roads and buildings,
// and every structure is solid. Signs are painted with the built-in pixel font.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.World
{
    public class PortHQ : MonoBehaviour
    {
        public static PortHQ Instance { get; private set; }
        public Vector3 HQ { get; private set; }
        public int Structures { get; private set; }
        readonly List<Transform> sweeps = new List<Transform>();
        WorldAssets a; WorldData w; float yaw;
        readonly List<(Vector3 p, float r)> taken = new List<(Vector3, float)>();

        void Awake() { Instance = this; }

        void Start()
        {
            a = WorldAssets.Instance; w = WorldData.Load(); if (a == null || a.cube == null) return;
            // Island frame: follow the longest port road.
            float best = 0; foreach (var r in w.portRoads) for (int i = 2; i < r.pts.Length; i += 2) { float dx = r.pts[i] - r.pts[i - 2], dz = r.pts[i + 1] - r.pts[i - 1], l = dx * dx + dz * dz; if (l > best) { best = l; yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg; } }
            // Road and building clearance.
            var segs = new List<(Vector2 a, Vector2 b, float w)>();
            foreach (var r in w.portRoads) for (int i = 2; i < r.pts.Length; i += 2) segs.Add((new Vector2(r.pts[i - 2], r.pts[i - 1]), new Vector2(r.pts[i], r.pts[i + 1]), Mathf.Max(7, r.width)));
            foreach (var r in w.roads) { if (r.pts.Length < 4 || w.Zone(r.pts[0], r.pts[1]) != 6) continue; for (int i = 2; i < r.pts.Length; i += 2) segs.Add((new Vector2(r.pts[i - 2], r.pts[i - 1]), new Vector2(r.pts[i], r.pts[i + 1]), Mathf.Max(7, r.width))); }
            var blds = new List<Vector2>(); foreach (var b in w.buildings) if (b.zone == 6) blds.Add(new Vector2(b.x, b.z));
            var centre = w.ZoneCentre(6); var t6 = System.Array.Find(w.territories, t => t.zone == 6); if (t6 == null) return;
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; for (int i = 0; i < t6.ring.Length; i += 2) { x0 = Mathf.Min(x0, t6.ring[i]); x1 = Mathf.Max(x1, t6.ring[i]); z0 = Mathf.Min(z0, t6.ring[i + 1]); z1 = Mathf.Max(z1, t6.ring[i + 1]); }
            bool Land(float x, float z) { if (w.portLand == null || w.portLand.Length == 0) return true; foreach (var l in w.portLand) if (WorldData.InRing(l.ring, x, z)) return true; return false; }
            bool Free(Vector3 p, float r)
            {
                if (!WorldData.InRing(t6.ring, p.x, p.z)) return false;
                for (int k = 0; k < 8; k++) { float an = k * Mathf.PI / 4; if (!Land(p.x + Mathf.Cos(an) * r, p.z + Mathf.Sin(an) * r)) return false; }
                var q = new Vector2(p.x, p.z);
                foreach (var s in segs) { var ab = s.b - s.a; float t = Mathf.Clamp01(Vector2.Dot(q - s.a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude)); if ((s.a + ab * t - q).magnitude < r + s.w / 2 + 2) return false; }
                foreach (var b in blds) if ((b - q).magnitude < r + 16) return false;
                foreach (var t in taken) if ((t.p - p).magnitude < r + t.r + 3) return false;
                return true;
            }
            var cands = new List<Vector3>(); for (float x = x0; x <= x1; x += 9) for (float z = z0; z <= z1; z += 9) cands.Add(new Vector3(x, 0.02f, z));
            cands.Sort((p, q) => (p - centre).sqrMagnitude.CompareTo((q - centre).sqrMagnitude));
            var rnd = new System.Random(6);
            int Place(int count, float radius, System.Action<Vector3, int> build, bool spread = false)
            {
                int n = 0; int step = spread ? Mathf.Max(1, cands.Count / (count * 6)) : 1;
                for (int i = spread ? rnd.Next(step) : 0; i < cands.Count && n < count; i += step) if (Free(cands[i], radius)) { taken.Add((cands[i], radius)); build(cands[i], n); n++; Structures++; }
                return n;
            }
            var rot = Quaternion.Euler(0, yaw, 0);
            Place(1, 26, (p, i) => { HQ = p; Headquarters(p, rot); });
            Place(7, 22, (p, i) => MechWorks(p, rot * Quaternion.Euler(0, i % 2 * 180, 0)), true);
            Place(10, 15, (p, i) => Block(p, rot, new Vector3(22, 11, 16), "POLICE", true), true);
            Place(34, 15, (p, i) => Block(p, rot * Quaternion.Euler(0, i % 2 * 90, 0), new Vector3(24, 8.5f, 15), "PD LOGISTICS", false), true);
            Place(28, 10, (p, i) => Containers(p, rot, rnd), true);
            Place(16, 4, (p, i) => Watchtower(p, i), true);
            Place(40, 2.5f, (p, i) => Flood(p), true);
            Debug.Log($"[port] police HQ built: {Structures} structures, yaw {yaw:F0}");
        }

        GameObject Box(Transform parent, Vector3 local, Vector3 size, Material m, bool solid = true)
        {
            var g = new GameObject("box"); g.transform.SetParent(parent, false); g.transform.localPosition = local; g.transform.localScale = size;
            g.AddComponent<MeshFilter>().sharedMesh = a.cube; g.AddComponent<MeshRenderer>().sharedMaterial = m; if (solid) g.AddComponent<BoxCollider>(); return g;
        }

        Transform Root(string name, Vector3 p, Quaternion r) { var g = new GameObject(name); g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(p, r); return g.transform; }

        void Sign(Transform parent, string text, Vector3 local, float height, float yawDeg = 0)
        {
            var tex = PixelFont.Texture(text, Color.white, new Color(0.02f, 0.06f, 0.2f));
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(parent, false); q.transform.localPosition = local; q.transform.localRotation = Quaternion.Euler(0, yawDeg, 0);
            q.transform.localScale = new Vector3(height * tex.width / tex.height, height, 1);
            var m = new Material(a.portBlue); m.SetTexture("_UnlitColorMap", tex); m.SetColor("_UnlitColor", new Color(0.55f, 0.75f, 1f) * 3.5f); q.GetComponent<Renderer>().sharedMaterial = m;
        }

        void Headquarters(Vector3 p, Quaternion r)
        {
            var t = Root("Police Headquarters", p, r);
            Box(t, new Vector3(0, 6, 0), new Vector3(46, 12, 40), a.portWall); Box(t, new Vector3(0, 40, 0), new Vector3(26, 56, 24), a.portWall); Box(t, new Vector3(0, 70, 0), new Vector3(18, 6, 16), a.portRoof);
            for (int k = 0; k < 5; k++) Box(t, new Vector3(0, 16 + k * 11, 0), new Vector3(26.3f, 0.5f, 24.3f), a.portBlue, false);
            Box(t, new Vector3(0, 12.2f, 0), new Vector3(46.3f, 0.4f, 40.3f), a.portBlue, false);
            Box(t, new Vector3(0, 82, 0), new Vector3(0.5f, 20, 0.5f), a.metalDark, false); Box(t, new Vector3(0, 92, 0), new Vector3(1, 1, 1), a.signalRed, false);
            Sign(t, "MIAMI POLICE", new Vector3(0, 62, -12.2f), 4.5f); Sign(t, "MIAMI POLICE", new Vector3(0, 62, 12.2f), 4.5f, 180);
            Sign(t, "POLICE HEADQUARTERS", new Vector3(0, 9, -20.2f), 2.2f); Sign(t, "POLICE HEADQUARTERS", new Vector3(0, 9, 20.2f), 2.2f, 180);
        }

        void MechWorks(Vector3 p, Quaternion r)
        {
            var t = Root("Mech Works", p, r);
            // An open-fronted assembly shed: back and side walls, roof, gantry, and a mech standing in the bay.
            Box(t, new Vector3(0, 7, 12), new Vector3(34, 14, 1), a.portWall); Box(t, new Vector3(-16.5f, 7, 0), new Vector3(1, 14, 25), a.portWall); Box(t, new Vector3(16.5f, 7, 0), new Vector3(1, 14, 25), a.portWall);
            Box(t, new Vector3(0, 14.3f, 0), new Vector3(34.6f, 0.6f, 25.6f), a.portRoof); Box(t, new Vector3(0, 11.5f, 0), new Vector3(32, 0.5f, 0.8f), a.metalDark, false); Box(t, new Vector3(0, 12.6f, -12.4f), new Vector3(34, 2.6f, 0.4f), a.portRoof, false);
            Box(t, new Vector3(0, 13.2f, -12.7f), new Vector3(34, 0.3f, 0.1f), a.portBlue, false);
            Sign(t, "MECH WORKS", new Vector3(0, 12.6f, -12.7f), 1.8f);
            if (a.policeMech)
            {
                var m = Instantiate(a.policeMech, t); m.name = "Mech (assembly bay)"; var b = new Bounds(); bool any = false; foreach (var rr in m.GetComponentsInChildren<Renderer>()) { if (!any) { b = rr.bounds; any = true; } else b.Encapsulate(rr.bounds); }
                m.transform.rotation = t.rotation * Quaternion.Euler(0, 180, 0); if (any) m.transform.position += new Vector3(t.position.x - b.center.x, t.position.y - b.min.y, t.position.z - b.center.z);
            }
            var lg = new GameObject("Bay Light"); lg.transform.SetParent(t, false); lg.transform.localPosition = new Vector3(0, 12, -2); lg.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var l = lg.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 110; l.range = 26; l.color = new Color(0.75f, 0.85f, 1f); l.intensity = 9000; l.lightUnit = LightUnit.Lumen; lg.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
        }

        void Block(Vector3 p, Quaternion r, Vector3 size, string sign, bool precinct)
        {
            var t = Root(precinct ? "Precinct" : "Police Warehouse", p, r);
            Box(t, new Vector3(0, size.y / 2, 0), size, a.portWall); Box(t, new Vector3(0, size.y + 0.2f, 0), new Vector3(size.x + 0.6f, 0.4f, size.z + 0.6f), a.portRoof, false);
            Box(t, new Vector3(0, size.y - 1.2f, 0), new Vector3(size.x + 0.15f, 0.35f, size.z + 0.15f), a.portBlue, false);
            Box(t, new Vector3(-size.x * 0.2f, 2.2f, -size.z / 2 - 0.05f), new Vector3(5, 4.4f, 0.12f), a.metalDark, false);
            Sign(t, sign, new Vector3(size.x * 0.15f, size.y - 3f, -size.z / 2 - 0.08f), precinct ? 1.6f : 1.2f);
            if (precinct) { Box(t, new Vector3(-0.6f, size.y + 0.9f, 0), new Vector3(1, 0.4f, 0.5f), a.signalRed, false); Box(t, new Vector3(0.6f, size.y + 0.9f, 0), new Vector3(1, 0.4f, 0.5f), a.portBlue, false); }
        }

        void Containers(Vector3 p, Quaternion r, System.Random rnd)
        {
            var t = Root("Container Yard", p, r); Material[] ms = { a.containerA, a.containerB, a.containerC, a.containerA };
            for (int row = 0; row < 3; row++) for (int col = 0; col < 2; col++)
            {
                int stack = 1 + rnd.Next(4);
                for (int k = 0; k < stack; k++) Box(t, new Vector3(col * 6.4f - 3.2f, 1.3f + k * 2.6f, row * 2.8f - 2.8f), new Vector3(6.1f, 2.59f, 2.44f), ms[rnd.Next(ms.Length)], k == 0 || k == stack - 1);
            }
        }

        void Watchtower(Vector3 p, int i)
        {
            var t = Root("Watchtower", p, Quaternion.identity);
            Box(t, new Vector3(0, 7, 0), new Vector3(0.9f, 14, 0.9f), a.metalDark); Box(t, new Vector3(0, 15, 0), new Vector3(3.4f, 2.4f, 3.4f), a.portWall); Box(t, new Vector3(0, 16.4f, 0), new Vector3(3.9f, 0.3f, 3.9f), a.portBlue, false);
            var head = new GameObject("Searchlight"); head.transform.SetParent(t, false); head.transform.localPosition = new Vector3(0, 17, 0); head.transform.localRotation = Quaternion.Euler(38, i * 67, 0);
            var l = head.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 22; l.innerSpotAngle = 12; l.range = 120; l.color = new Color(0.8f, 0.9f, 1f); l.lightUnit = LightUnit.Lumen; l.intensity = 60000; head.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            sweeps.Add(head.transform);
        }

        void Flood(Vector3 p)
        {
            var t = Root("Floodlight", p, Quaternion.identity);
            Box(t, new Vector3(0, 9, 0), new Vector3(0.3f, 18, 0.3f), a.metalDark); Box(t, new Vector3(0, 18.2f, 0), new Vector3(2.4f, 0.5f, 0.6f), a.lampHeadMat, false);
        }

        void Update()
        {
            var cam = Camera.main; if (cam == null) return;
            for (int i = 0; i < sweeps.Count; i++)
            {
                var s = sweeps[i]; bool near = (s.position - cam.transform.position).sqrMagnitude < 420 * 420;
                if (s.gameObject.activeSelf != near) s.gameObject.SetActive(near);
                if (near) s.localRotation = Quaternion.Euler(38 + Mathf.Sin(Time.time * 0.3f + i) * 8, i * 67 + Time.time * 14, 0);
            }
        }
    }
}

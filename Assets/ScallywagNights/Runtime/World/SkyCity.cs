using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.World
{
    internal sealed class SkyWalkable : MonoBehaviour { }

    // The first facade-integrated commercial/residential core. The original roof deck remains intact.
    internal sealed class SkyCity : MonoBehaviour
    {
        internal const string Site = "w813418718:0";
        internal const string PortId = Site + ":skyport";
        internal const float Bottom = 32f, Top = 72f;
        internal static Megacity.Tower Port { get; private set; }
        Megacity.Tower tower;
        readonly List<string> shops = new();
        bool registered;

        internal static bool Applies(Megacity.Tower value) => value.id == Site;
        internal static bool InOpening(Megacity.Tower value, Vector3 a, Vector3 b, float radius)
        {
            if (!Applies(value)) return false;
            var inv = Quaternion.Inverse(value.Rotation);
            a = inv * (a - value.At(value.baseY)); b = inv * (b - value.At(value.baseY));
            // Only the clear approach/parking corridor bypasses the old coarse tower envelope.
            return Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(b.x)) + radius < 6.7f &&
                Mathf.Min(a.y, b.y) - radius > Bottom + .05f && Mathf.Max(a.y, b.y) + radius < Bottom + 9.5f &&
                Mathf.Max(a.z, b.z) + radius < -4.8f;
        }

        internal static void Build(Megacity.Tower t, Transform parent, WorldAssets art,
            Megacity.Batches high, Megacity.Batches low, List<BoxCollider> collisions)
        {
            if (!Applies(t)) return;
            var root = new GameObject("Brickell facade skyport").transform;
            root.SetParent(parent, false); root.SetPositionAndRotation(t.At(t.baseY + Bottom), t.Rotation);
            var life = root.gameObject.AddComponent<SkyCity>(); life.tower = t;
            Port = new Megacity.Tower { id = PortId, cell = t.cell, x = t.x, z = t.z, baseY = t.baseY,
                top = t.baseY + Bottom - .1f, hw = t.hw, hd = t.hd, yaw = t.yaw, zone = t.zone, seed = t.seed, commerce = 2 };
            const float half = 17.5f;
            void Box(string name, Vector3 p, Vector3 size, Material material, bool solid = false)
            {
                var world = root.TransformPoint(p);
                high.Box(world, t.Rotation, size, material); low.Box(world, t.Rotation, size, material);
                if (!solid) return;
                var part = new GameObject("Tower · " + PortId + " · " + name).transform; part.SetParent(root, false); part.localPosition = p;
                var box = part.gameObject.AddComponent<BoxCollider>(); box.size = size; box.enabled = false; collisions.Add(box);
                bool support = name.StartsWith("floor") || name.Contains("mezzanine") && !name.Contains("balustrade") || name.Contains("lift corridor") || name.Contains("lift threshold") || name == "penthouse stair landing";
                if (support) part.gameObject.AddComponent<SkyWalkable>();
            }
            void Slab(float y, bool shaft)
            {
                // The lift shaft is a real hole, not a solid slab through the moving cabin.
                if (!shaft) { Box("floor", new Vector3(0, y - .18f, 0), new Vector3(35, .36f, 35), art.storeFloor, true); return; }
                Box("floor east of lift", new Vector3(1.35f, y - .18f, 0), new Vector3(32.3f, .36f, 35), art.storeFloor, true);
                Box("floor behind lift", new Vector3(-16.15f, y - .18f, -17.225f), new Vector3(2.7f, .36f, .55f), art.storeFloor, true);
                Box("floor north of lift", new Vector3(-16.15f, y - .18f, 1.725f), new Vector3(2.7f, .36f, 31.55f), art.storeFloor, true);
            }
            Slab(0, true); Slab(10, true); Slab(18, true); Slab(26, true); Slab(40, false);
            // Penthouse mezzanine leaves the south salon double height and a true stair opening.
            Box("penthouse mezzanine east", new Vector3(5.55f,31.82f,8.75f),new Vector3(23.9f,.36f,17.5f),art.storeFloor,true);
            Box("penthouse mezzanine west", new Vector3(-13.25f,31.82f,8.75f),new Vector3(8.5f,.36f,17.5f),art.storeFloor,true);
            Box("penthouse stair landing", new Vector3(-7.7f,31.82f,13.475f),new Vector3(2.6f,.36f,8.05f),art.storeFloor,true);
            Box("penthouse upper lift threshold",new Vector3(-16.15f,31.82f,-17.225f),new Vector3(2.7f,.36f,.55f),art.storeFloor,true);
            Box("penthouse upper lift corridor",new Vector3(-16.15f,31.82f,-7.025f),new Vector3(2.7f,.36f,14.05f),art.storeFloor,true);
            Box("penthouse gallery balustrade",new Vector3(5.55f,32.6f,0),new Vector3(23.9f,1.2f,.06f),art.storeGlass,true);
            Box("penthouse gallery balustrade",new Vector3(-13.25f,32.6f,0),new Vector3(8.5f,1.2f,.06f),art.storeGlass,true);
            Box("rear mezzanine", new Vector3(0, 4.82f, 10.25f), new Vector3(35, .36f, 14.5f), art.storeFloor, true);
            Box("mezzanine lift rear threshold", new Vector3(-16.15f, 4.82f, -17.225f), new Vector3(2.7f, .36f, .55f), art.storeFloor, true);
            Box("mezzanine lift corridor", new Vector3(-16.15f, 4.82f, -5.525f), new Vector3(2.7f, .36f, 17.05f), art.storeFloor, true);
            Box("mezzanine glass balustrade", new Vector3(-14.83f, 5.6f, -5.45f), new Vector3(.1f, 1.2f, 16.8f), art.storeGlass, true);
            Box("mezzanine front balustrade", new Vector3(1.35f, 5.6f, 3), new Vector3(32.3f, 1.2f, .1f), art.storeGlass, true);
            foreach (float y in new[] { 0f, 10f, 18f, 26f })
            {
                float height = y == 0 ? 10 : y == 26 ? 14 : 8;
                // Transparent outer walls look into the real city. The front vehicle aperture stays open.
                Box("rear panoramic glazing", new Vector3(0, y + height * .5f, half), new Vector3(35, height, .12f), art.storeGlass, true);
                foreach (int side in new[] { -1, 1 })
                {
                    Box("side panoramic glazing", new Vector3(side * half, y + height * .5f, 0), new Vector3(.12f, height, 35), art.storeGlass, true);
                    float width = y == 0 ? 10.5f : 17.5f;
                    float x = y == 0 ? 12.25f : 8.75f;
                    Box("front glazing", new Vector3(side * x, y + height * .5f, -half), new Vector3(width, height, .12f), art.storeGlass, true);
                }
                for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
                    Box("structural corner", new Vector3(x * 17.25f, y + height * .5f, z * 17.25f), new Vector3(.5f, height, .5f), art.metalDark, true);
                for (int side = -1; side <= 1; side += 2)
                    Box("facade light band", new Vector3(side * 17.52f, y + .2f, 0), new Vector3(.06f, .06f, 34), art.neonCyan);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Box("bay portal column", new Vector3(side * 6.9f, 4.9f, -17.3f), new Vector3(.35f, 9.8f, .6f), art.metalDark, true);
                Box("bay guidance", new Vector3(side * 6.65f, .06f, -11.1f), new Vector3(.12f, .03f, 12), art.neonCyan);
            }
            Box("bay portal header", new Vector3(0, 9.55f, -17.3f), new Vector3(14.1f, .7f, .6f), art.metalDark, true);
            // Pedestrians leave either side of the parked car into the shared shopping/lift lobby.
            VerticalLift.CreateStops(root, root.TransformPoint(new Vector3(-16.15f, 0, -15.5f)), new[] { 0f, 5f, 10f, 18f, 26f, 32f },
                t.Rotation * Quaternion.Euler(0, 180, 0), new[] { "Skyport and shopping", "Obsidian cocktail terrace", "Nocturne sky club", "Residential collection", "Crown House salon", "Crown House suites" }, false);
            root.gameObject.AddComponent<SkyCityNavigation>();
            SkyResidences.Build(root);
        }
        void Update()
        {
            if (registered || !Stores.Instance) return;
            registered = true;
            Register("Maison Aster", "boutique", new Vector3(-12.5f, 0, -4), Vector3.back, 8.5f, 12);
            Register("Vesper Atelier", "boutique", new Vector3(12.5f, 0, -4), Vector3.back, 8.5f, 12);
            Register("Aurelia House", "boutique", new Vector3(-11.4f, 0, 4.5f), Vector3.forward, 10.8f, 11.5f);
            Register("Mar y Cielo", "restaurant", new Vector3(0, 0, 4.5f), Vector3.forward, 10.8f, 11.5f);
            Register("Lumen Omakase", "restaurant", new Vector3(11.4f, 0, 4.5f), Vector3.forward, 10.8f, 11.5f);
            Register("Obsidian Room", "bar", new Vector3(0, 5, 4.5f), Vector3.forward, 14f, 11.5f);
            Register("Nocturne Above", "nightclub", new Vector3(0, 10, -16), Vector3.forward, 31f, 32);
        }
        void Register(string name, string category, Vector3 local, Vector3 inward, float width, float depth)
        {
            var point = transform.TransformPoint(local); var front = transform.TransformDirection(inward); var right = Vector3.Cross(Vector3.up, front);
            var id = "skycity/" + Site + "/" + shops.Count;
            var data = new StoreData { id = id, buildingId = Site, name = name, category = category, seed = tower.seed + shops.Count * 79,
                zone = 1, panoramaRear = category != "nightclub", panoramaSides = category == "nightclub", width = width, depth = depth, height = category == "nightclub" ? 7.5f : 4.1f, origin = new[] { point.x, point.z },
                inward = new[] { front.x, front.z }, u = new[] { right.x, right.z } };
            if (Stores.Instance.RegisterElevated(data, point.y)) shops.Add(id);
        }
        void OnDestroy()
        {
            if (Stores.Instance) foreach (var id in shops) Stores.Instance.RemoveElevated(id);
            if (Port != null && tower != null && Port.cell == tower.cell) Port = null;
        }
    }
}

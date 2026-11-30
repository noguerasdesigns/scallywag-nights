// Authored landmark platforms and bridges on the reserved Scallywag waterfront site.
using UnityEngine;

namespace ScallywagNights.World
{
    internal sealed class TwinTowers : MonoBehaviour
    {
        internal static TwinTowers Instance { get; private set; }
        readonly System.Collections.Generic.List<GameObject> roots = new();
        // The rebuilt Scallywag Towers replace this geometry. This component lives on the Landmarks object itself, so hide only what it built.
        internal void Hide() { foreach (var r in roots) if (r) r.SetActive(false); }
        internal Megacity.Tower PlaygroundGarage { get; private set; }
        WorldAssets art;

        internal void Build(Landmarks landmark, Megacity.Tower empire)
        {
            Instance = this;
            art = WorldAssets.Instance;
            if (!art || !art.cube) return;
            var deck = landmark.SkydeckCentre;
            float y = deck.y;
            var hall = new GameObject("Tower · scallywag-playground").transform;
            hall.SetParent(transform, false); roots.Add(hall.gameObject);
            hall.position = new Vector3(deck.x - 27.8f, y, deck.z - 18f);
            PlaygroundGarage = new Megacity.Tower
            {
                id = "scallywag-playground", zone = 1, landmark = true, x = hall.position.x, z = hall.position.z,
                top = y, hw = 9.5f, hd = 10.5f, yaw = 0f
            };
            var stone = art.metalDark;
            Part(hall, "Playground garage floor", new Vector3(0, -0.12f, 0), new Vector3(19f, 0.44f, 21f), stone);
            Part(hall, "Playground garage canopy", new Vector3(0, 6.7f, -3.3f), new Vector3(15f, 0.42f, 14.4f), stone);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(hall, "Hangar side", new Vector3(side * 7.25f, 3.4f, -3.3f),
                    new Vector3(0.5f, 6.6f, 14.4f), stone);
                Part(hall, "Hangar guide", new Vector3(side * 4.5f, 0.13f, -4.3f),
                    new Vector3(0.1f, 0.04f, 10f), art.neonPink, false);
            }
            Part(hall, "Hangar rear service column", new Vector3(4.85f, 3.4f, 3.7f),
                new Vector3(4.9f, 6.6f, 0.4f), stone);
            if (!SkydeckVenue.Instance)
            {   // the old walkway across the deck (the rebuilt Skydeck has its own landing and lobby)
                Part(hall, "Playground promenade", new Vector3(14.5f, -0.12f, 5f),
                    new Vector3(11f, 0.44f, 4.2f), stone);
                Part(hall, "Promenade railing", new Vector3(14.5f, 0.65f, 2.95f),
                    new Vector3(11f, 1.1f, 0.1f), art.storeTrim);
                Part(hall, "Promenade railing", new Vector3(14.5f, 0.65f, 7.05f),
                    new Vector3(11f, 1.1f, 0.1f), art.storeTrim);
            }

            float west = empire.x + 13f;
            float east = hall.position.x - 0.8f;
            float span = Mathf.Max(5f, east - west);
            float x = (west + east) * 0.5f;
            float bridgeZ = hall.position.z + 7.8f;
            Bridge(new Vector3(x, y, bridgeZ), span, "Skybridge · VIP promenade");
            Bridge(new Vector3(x, y - 14f, bridgeZ), span, "Skybridge · Executive concourse");
            var eastLanding = new Vector3(east + 1.6f, y - 14f, bridgeZ);
            Part(transform, "Playground lower lobby", eastLanding + Vector3.down * 0.15f,
                new Vector3(5.5f, 0.3f, 4.1f), stone);
            VerticalLift.Create(transform, eastLanding + Vector3.forward * 2.9f, 14f,
                Quaternion.identity, "Executive concourse", "Playground garage");
            var westLanding = new Vector3(west - 1.0f, y, bridgeZ);
            Part(transform, "Empire skybridge entry", westLanding + Vector3.down * 0.15f,
                new Vector3(4.2f, 0.3f, 4.1f), stone);
            float executiveY = empire.Deck.y;
            var call = new Vector3(west - 1f, y, bridgeZ + 1.8f);
            Part(transform, "Empire skybridge entry link", call + Vector3.down * 0.15f, new Vector3(3.8f, 0.3f, 3.5f), stone);
            Part(transform, "Empire level link", new Vector3((call.x + empire.x + 7.4f) * 0.5f,
                executiveY - 0.15f, bridgeZ + 1.8f), new Vector3(call.x - empire.x - 4.9f, 0.3f, 3.4f), stone);
            VerticalLift.Create(transform, call, executiveY - y, Quaternion.Euler(0, 90, 0),
                "Skybridge", "Executive services");
        }

        void Bridge(Vector3 center, float span, string label)
        {
            var root = new GameObject(label).transform;
            root.SetParent(transform, false); roots.Add(root.gameObject);
            root.position = center;
            Part(root, "Walkable bridge floor", Vector3.down * 0.14f, new Vector3(span, 0.28f, 3.6f), art.metalDark);
            Part(root, "Bridge canopy", Vector3.up * 3.33f, new Vector3(span, 0.25f, 3.6f), art.metalDark);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(root, "Glazed bridge side", new Vector3(0, 1.68f, side * 1.77f),
                    new Vector3(span, 3.05f, 0.13f), art.storeGlass);
                Part(root, "Bridge light", new Vector3(0, 0.07f, side * 1.55f),
                    new Vector3(span, 0.06f, 0.09f), art.neonCyan, false);
            }
        }

        GameObject Part(Transform parent, string name, Vector3 at, Vector3 size, Material material, bool solid = true)
        {
            var box = new GameObject(name);
            box.transform.SetParent(parent, false);
            box.transform.localPosition = at;
            box.transform.localScale = size;
            box.AddComponent<MeshFilter>().sharedMesh = art.cube;
            box.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (solid) box.AddComponent<BoxCollider>();
            return box;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}

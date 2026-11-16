using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.World
{
    internal sealed class SkyportTower : MonoBehaviour
    {
        internal const string Site = "w587693106:0";
        internal const string ApparelFlag = "skyport:vibes-amber";
        internal const string StorePrefix = "sky/skyport/";
        internal const float Roof = 411f, Crown = 420f, Deck = 210f;
        static readonly string[] Names = { "VIBES Apparel", "KAZE Tech", "THE VAULT", "SKY BAR" };
        static readonly string[] Categories = { "boutique", "electronics", "gun", "bar" };
        readonly List<string> shops = new();
        readonly List<Object> owned = new();
        Stores owner;
        static SkyportTower active;

        internal static bool OverLandingPad(Vector3 point)
        {
            if (!active || point.y < Deck || point.y > Deck + 24) return false;
            var local = active.transform.InverseTransformPoint(point);
            return Mathf.Abs(Mathf.Abs(local.x) - 10.5f) <= 6f && Mathf.Abs(local.z - 43.4f) <= 7f;
        }

        internal static bool TryLandingPad(int index, out Vector3 point)
        {
            point = default;
            if (!active || index < 0 || index > 1) return false;
            var center = active.transform.TransformPoint(new Vector3(index == 0 ? -10.5f : 10.5f, Deck, 43.4f));
            if (!Physics.Raycast(center + Vector3.up, Vector3.down, out var hit, 1.25f,
                    Player.PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) ||
                !hit.collider.transform.IsChildOf(active.transform) || hit.normal.y < .95f ||
                Mathf.Abs(hit.point.y - center.y) > .1f) return false;
            point = hit.point;
            return true;
        }

        void OnEnable() => active = this;

        internal static void Build(Megacity.Tower site, Transform parent, WorldAssets art,
            Megacity.Batches near, Megacity.Batches distant, List<BoxCollider> colliders, ref Bounds bounds)
        {
            SkyportTower tower = null;
            var positionAtSite = site.At(0);
            var bearing = Quaternion.Euler(0, 90, 0);
            if (colliders != null)
            {
                tower = new GameObject("Skyport Tower").AddComponent<SkyportTower>();
                tower.transform.SetParent(parent, false);
                tower.transform.SetPositionAndRotation(positionAtSite, bearing);
            }
            Vector3 AtSite(Vector3 local) => positionAtSite + bearing * local;
            void Part(Vector3 at, Vector3 size, Material material, bool solid = false, bool detail = false, float angle = 0, float yaw = 0)
            {
                var rotation = bearing * Quaternion.Euler(angle, yaw, 0);
                near?.Box(AtSite(at), rotation, size, material);
                if (!detail) distant.Box(AtSite(at), rotation, size, material);
                if (!solid || !tower) return;
                var fixture = new GameObject("Skyport structure").transform;
                fixture.SetParent(tower.transform, false);
                fixture.localPosition = at;
                fixture.localRotation = Quaternion.Euler(angle, yaw, 0);
                var collider = fixture.gameObject.AddComponent<BoxCollider>();
                collider.size = size;
                collider.enabled = false;
                colliders.Add(collider);
            }

            float bottom = site.top - .5f;
            Part(new(0, (bottom + 365) / 2, 0), new(36, 365 - bottom, 36), art.glassOpaque, true);
            Part(new(0, (365 + Roof) / 2, 0), new(29, Roof - 365, 29), art.towerGlass, true);
            Part(new(0, Roof, 0), new(30, .8f, 30), art.metalDark, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(new(side * 16, 277, 18.2f), new(3, 184, .75f), art.metalDark);
                Part(new(side * 17.6f, 278, 18.65f), new(.38f, 172, .14f), side < 0 ? art.neonCyan : art.neonPink);
                Part(new(side * 12, 389, 14.8f), new(2.9f, 43, .85f), art.metalDark);
                Part(new(side * 12, 415, 8), new(.55f, 10, .55f), art.neonPink);
                Part(new(side * 18.12f, 273, 0), new(.17f, 168, .46f), art.neonPink);
                Part(new(side * 13, Deck - 10, 26), new(3, 26, 3), art.metalDark, true, angle: -45);
                Part(new(side * 13, Deck - 10, 27.7f), new(.5f, 24, .4f), art.signalAmber, angle: -45);
            }

            // A continuous floor from the tower face out to the bay approach.
            Part(new(0, Deck - .45f, 35.5f), new(44, .9f, 36), art.metalDark, true);
            Part(new(0, Deck + 5.1f, 26), new(44, .65f, 13), art.metalDark, true);
            Part(new(0, Deck + 4.8f, 32.55f), new(44, .22f, .18f), art.neonCyan);
            Part(new(0, Deck + .5f, 53.4f), new(44, 1, .21f), art.metalDark, true);
            Part(new(0, Deck + 1.03f, 53.4f), new(44, .10f, .23f), art.neonPink);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(new(side * 21.9f, Deck + .54f, 37), new(.21f, 1.08f, 33), art.metalDark, true);
                Part(new(side * 21.9f, Deck + 1.1f, 37), new(.24f, .10f, 33), art.neonCyan);
                float padX = side * 10.5f;
                const float padZ = 43.4f;
                for (int i = 0; i < 20; i++)
                {
                    float angle = i * 18;
                    var offset = Quaternion.Euler(0, angle, 0) * Vector3.forward * 5.6f;
                    Part(new Vector3(padX, Deck + .025f, padZ) + offset, new(1.76f, .045f, .17f), art.signalAmber, yaw: angle);
                }
                for (int leg = -1; leg <= 1; leg += 2)
                    Part(new(padX + leg * .9f, Deck + .022f, padZ), new(.27f, .043f, 3.5f), art.headlight);
                Part(new(padX, Deck + .022f, padZ), new(1.8f, .043f, .26f), art.headlight);
            }
            for (int i = -5; i <= 5; i++)
                Part(new(i * 3.7f, Deck + 1.11f, 53.35f), new(.47f, .10f, .29f), art.signalAmber);
            for (int floor = 0; floor < 38; floor++)
            {
                float y = 222 + floor * 4.8f;
                float depth = y < 365 ? 18.06f : 14.56f;
                float rowWidth = y < 365 ? 25 : 21;
                for (int side = -1; side <= 1; side += 2)
                    Part(new(0, y, side * depth), new(rowWidth, .38f, .07f), art.signalAmber, detail: floor % 3 != 0);
            }
            if (!tower) return;
            tower.Billboard(art, "SKYPORT", "NIGHT MARKET", new(0, 284, 18.85f), 25, Color.cyan);
            tower.Billboard(art, "VIBES", "AFTER DARK", new(-18.15f, 255, 0), 25, new Color(1f, .18f, .76f), 90);
            bounds.Encapsulate(AtSite(new Vector3(-22, Crown + 2, 54)));
            bounds.Encapsulate(AtSite(new Vector3(22, bottom, 54)));
            bounds.Encapsulate(AtSite(new Vector3(22, Crown + 2, -19)));
        }

        void Billboard(WorldAssets art, string title, string subtitle, Vector3 position, float width, Color color, float yaw = 180)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Skyport holographic ad · " + title;
            var collider = quad.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            quad.transform.SetParent(transform, false);
            quad.transform.localPosition = position;
            quad.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            // Use the same sign materials and typography as the existing storefronts.
            var texture = PixelFont.CreateTexture(title + " / " + subtitle, color, new Color(.025f, .035f, .075f));
            var material = new Material(art.portBlue);
            material.SetTexture("_UnlitColorMap", texture);
            material.SetColor("_UnlitColor", Color.white * 2.2f);
            quad.transform.localScale = new Vector3(width, width * texture.height / texture.width, 1);
            quad.GetComponent<MeshRenderer>().sharedMaterial = material;
            owned.Add(texture);
            owned.Add(material);
        }

        void Update()
        {
            if (owner || !Stores.Instance) return;
            owner = Stores.Instance;
            var inward = -transform.forward;
            var right = -transform.right;
            for (int i = 0; i < Names.Length; i++)
            {
                var door = transform.TransformPoint(new Vector3((i - 1.5f) * 10.3f, Deck, 31.3f));
                var data = new StoreData
                {
                    id = StorePrefix + i, name = Names[i], category = Categories[i], buildingId = Site,
                    width = 10.1f, depth = 9f, height = 3.55f, origin = new[] { door.x, door.z },
                    inward = new[] { inward.x, inward.z }, u = new[] { right.x, right.z }, zone = 2, seed = 1870 + i
                };
                if (owner.RegisterElevated(data, Deck)) shops.Add(data.id);
            }
        }

        void OnDestroy()
        {
            if (active == this) active = null;
            if (owner) foreach (var shop in shops) owner.RemoveElevated(shop);
            foreach (var resource in owned) if (resource) Destroy(resource);
        }
    }
}

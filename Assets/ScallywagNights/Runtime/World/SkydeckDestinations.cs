using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.Story;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal sealed class SkydeckDestinations : MonoBehaviour
    {
        Transform office, chamber;
        Vector3 officeLobby, portalLobby;
        string ownPrompt;
        float nextTransfer;

        internal void Build(Landmarks landmark, Vector3 ship, WorldAssets assets)
        {
            officeLobby = landmark.TowerLocal(151, 110.1f, 18f);
            portalLobby = landmark.TowerLocal(170, 110.1f, 14f);
            office = BuildRoom("Scallywag Executive Office", landmark.TowerLocal(174, 119f, 2f), 21, 16, 5.8f, assets, true);
            chamber = BuildRoom("Black Slab · Arrival Chamber", ship + Vector3.up * 3f, 28, 22, 7f, assets, false);
            Terminal(transform, officeLobby, assets.storeTrim, assets, "Executive lift");
            Terminal(transform, portalLobby, assets.neonCyan, assets, "Mothership portal");
            Terminal(office, office.position + new Vector3(0, .06f, -6.3f), assets.storeTrim, assets, "Skydeck lift return");
            Terminal(chamber, chamber.position + new Vector3(0, .06f, -8.5f), assets.neonCyan, assets, "Skydeck return portal");
        }

        static void Box(Transform parent, string label, Vector3 at, Vector3 size, Material material, WorldAssets assets, bool solid = true)
        {
            var part = new GameObject(label);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localScale = size;
            part.AddComponent<MeshFilter>().sharedMesh = assets.cube;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (solid) part.AddComponent<BoxCollider>();
        }

        static void Terminal(Transform parent, Vector3 feet, Material accent, WorldAssets assets, string label)
        {
            var root = new GameObject(label).transform;
            root.SetParent(parent, true);
            root.position = feet;
            Box(root, "Threshold", new(0, .015f, 0), new(3.4f, .03f, 1.5f), assets.metalDark, assets, false);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(root, "Pylon", new(side * 1.5f, 1.45f, 0), new(.25f, 2.9f, .56f), assets.metalDark, assets);
                Box(root, "Illuminated frame", new(side * 1.35f, 1.52f, -.12f), new(.065f, 2.7f, .19f), accent, assets, false);
            }
            Box(root, "Header", new(0, 2.92f, 0), new(3.3f, .23f, .56f), assets.metalDark, assets, false);
            Box(root, "Header light", new(0, 2.78f, -.15f), new(2.65f, .08f, .15f), accent, assets, false);
        }

        Transform BuildRoom(string name, Vector3 origin, float width, float depth, float height, WorldAssets a, bool vip)
        {
            var room = new GameObject(name).transform;
            room.SetParent(transform, true);
            room.position = origin;
            var trim = vip ? a.storeTrim : a.neonCyan;
            var wall = vip ? a.storeWalls[3] : a.metalDark;
            void Part(string label, Vector3 at, Vector3 size, Material material, bool solid = true) =>
                Box(room, label, at, size, material, a, solid);
            Part("Floor", new(0, -.18f, 0), new(width, .36f, depth), a.storeFloor);
            Part("Ceiling", new(0, height, 0), new(width, .28f, depth), wall);
            Part("Entrance wall", new(0, height / 2f, -depth / 2f), new(width, height, .32f), wall);
            Part("Far wall", new(0, height / 2f, depth / 2f), new(width, height, .32f), vip ? a.storeGlass : wall);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Side wall", new(side * width / 2f, height / 2f, 0), new(.24f, height, depth),
                    vip ? a.storeGlass : wall);
                Part("Ceiling inlay", new(side * (width / 2f - .7f), height - .18f, 0),
                    new(.12f, .11f, depth - 1), trim, false);
                for (int bay = -2; bay <= 2; bay++)
                    Part("Window mullion", new(side * (width / 2f - .18f), height / 2f, bay * depth / 5f),
                        new(.18f, height, .16f), trim, false);
            }
            for (int bay = -1; bay <= 1; bay++)
            {
                var lamp = new GameObject("Ceiling light");
                lamp.transform.SetParent(room, false);
                lamp.transform.localPosition = new Vector3(bay * width * .28f, height - .6f, 0);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 14;
                light.color = vip ? new Color(1f, .77f, .47f) : new Color(.37f, .8f, 1f);
                light.lightUnit = LightUnit.Lumen;
                light.intensity = 1600;
                light.shadows = LightShadows.None;
                lamp.AddComponent<HDAdditionalLightData>();
            }
            if (vip)
            {
                Part("Executive desk", new(0, .42f, 4.2f), new(4.4f, .84f, 1.35f), wall);
                Part("Brass desk edge", new(0, .86f, 4.2f), new(4.65f, .08f, 1.5f), trim);
                Part("Conference table", new(-5.6f, .45f, -.8f), new(3.8f, .9f, 2.2f), wall);
                Part("Conference inlay", new(-5.6f, .92f, -.8f), new(4.05f, .08f, 2.4f), trim);
                for (int side = -1; side <= 1; side += 2)
                {
                    Part("Lounge sofa", new(6f, .32f, side * 2f), new(4f, .64f, 1.35f), wall);
                    Part("Upholstered back", new(6f, .81f, side * 2.56f), new(4f, .62f, .25f), a.storeWalls[9]);
                }
                Part("Lounge table", new(6f, .32f, 0), new(2.1f, .64f, 1f), trim);
            }
            else
            {
                Part("Arrival console", new(0, .65f, 5f), new(7f, 1.3f, 1.6f), wall);
                Part("Console display", new(0, 1.32f, 5f), new(6.6f, .06f, 1.35f), a.neonCyan, false);
                for (int side = -1; side <= 1; side += 2)
                    Part("Power bank", new(side * 9f, 1.6f, 5f), new(2.2f, 3.2f, 4f), wall);
            }
            return room;
        }

        internal static bool ExecutiveAccess(Actor actor)
        {
            if (!actor || actor.dead || actor.faction != Factions.Scallywags) return false;
            return Canon.Character(actor.characterId) is { faction: Factions.Scallywags,
                rank: "founder" or "overlord" or "director" or "leader" or "lieutenant" };
        }

        void Update()
        {
            if (ownPrompt != null && GameState.Prompt == ownPrompt) GameState.Prompt = "";
            ownPrompt = null;
            var game = GameBootstrap.Instance;
            if (!game || !game.Player || !office || !chamber || MainMenu.Open || Dialogue.Active || Cinematics.Playing) return;
            var player = game.Player;
            if (player.InputLocked || player.Frozen || player.Flying ||
                Cursor.lockState != CursorLockMode.Locked || Time.time < nextTransfer) return;

            var at = player.transform.position;
            var officeReturn = office.position + new Vector3(0, .06f, -6.3f);
            var chamberReturn = chamber.position + new Vector3(0, .06f, -8.5f);
            if (Near(at, officeLobby))
            {
                if (!ExecutiveAccess(player.GetComponent<Actor>()))
                {
                    ShowPrompt("Scallywag executives only");
                    return;
                }
                Offer(player, "Executive office", officeReturn + Vector3.forward * 3f, 0);
            }
            else if (Near(at, portalLobby)) Offer(player, "Enter the Black Slab mothership", chamberReturn + Vector3.forward * 3f, 0);
            else if (Near(at, officeReturn)) Offer(player, "Return to the Skydeck", officeLobby + Vector3.right * 2.5f, 90);
            else if (Near(at, chamberReturn)) Offer(player, "Return to the Skydeck", portalLobby + Vector3.left * 2.5f, 270);
        }

        static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 2.2f * 2.2f;
        void ShowPrompt(string text)
        {
            GameState.Prompt = ownPrompt = text;
        }

        void Offer(PlayerController player, string destination, Vector3 feet, float yaw)
        {
            ShowPrompt("E / Y · " + destination);
            if (ownPrompt == null || !GameInput.Interact.WasPressedThisFrame()) return;
            if (!TryLanding(feet, yaw, out var at))
            {
                GameState.ShowBanner("Transport destination blocked", 2f);
                return;
            }
            nextTransfer = Time.time + 1f;
            player.Teleport(at, yaw);
            Sfx.Ui(1040);
            GameState.ShowBanner(destination, 2.5f);
        }
        static bool TryLanding(Vector3 feet, float yaw, out Vector3 at)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            for (int attempt = 0; attempt < 5; attempt++)
            {
                float side = attempt == 0 ? 0 : (attempt % 2 == 0 ? -1 : 1) * ((attempt + 1) / 2) * .65f;
                var sample = feet + rotation * Vector3.right * side;
                if (!Physics.Raycast(sample + Vector3.up * .45f, Vector3.down, out var ground, .95f,
                        PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) || ground.normal.y < .75f) continue;
                at = ground.point + Vector3.up * .11f;
                if (!Physics.CheckCapsule(at + Vector3.up * .38f, at + Vector3.up * 1.48f, .32f,
                    PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) return true;
            }
            at = default;
            return false;
        }
    }
}

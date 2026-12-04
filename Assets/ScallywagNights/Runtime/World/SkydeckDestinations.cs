using ScallywagNights.Game;
using ScallywagNights.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal sealed class SkydeckDestinations : MonoBehaviour
    {
        Transform office, chamber;
        internal Transform ArrivalChamber => chamber;
        SkydeckOfficeGathering gathering;
        Vector3 officeLobby, portalLobby;
        string ownPrompt;
        float nextTransfer;
        internal void Build(Landmarks landmark, Vector3 ship, WorldAssets assets)
        {
            var venue = SkydeckVenue.Instance;
            officeLobby = venue ? venue.ExecLiftSpot + Vector3.up * .1f : landmark.TowerLocal(151, 110.1f, 18f);
            portalLobby = venue ? venue.PortalSpot + Vector3.up * .1f : landmark.TowerLocal(170, 110.1f, 14f);
            // the executive office crowns the Skydeck pavilion (on the old deck it floated clear of the canopy and palms)
            office = VipOffice.Build(transform, ScallywagEstate.NewTowers ? ScallywagEstate.VipBridgeOrigin : venue ? venue.OfficeOrigin : landmark.TowerLocal(174, 133f, 2f));   // the rebuilt towers: the office is the floor 50 skybridge
            Office = office;
            SeasonalDecorationManager.AttachToOffice(office);   // Christmas, Dec 1 – Jan 7 (Eastern time)
            gathering = office.gameObject.AddComponent<SkydeckOfficeGathering>();
            gathering.Build(assets);
            if (ship != Vector3.zero)
            {   // the Black Slab's arrival chamber, where abductees are taken (its laboratory is MothershipLaboratory)
                chamber = BuildRoom("Black Slab · Arrival Chamber", ship + Vector3.up * 3f, 28, 22, 7f, assets);
                chamber.gameObject.AddComponent<MothershipLaboratory>().Build(assets);
                Terminal(transform, portalLobby, assets.neonCyan, assets, "Mothership portal");
                Terminal(chamber, chamber.position + new Vector3(0, .06f, -8.5f), assets.neonCyan, assets, "Skydeck return portal");
            }
            if (!venue) Terminal(transform, officeLobby, assets.storeTrim, assets, "Executive lift");   // the venue has its own lift doors
        }

        internal static void Box(Transform parent, string label, Vector3 at, Vector3 size, Material material, WorldAssets assets, bool solid = true)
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

        // The Black Slab's arrival chamber (the executive office is VipOffice).
        Transform BuildRoom(string name, Vector3 origin, float width, float depth, float height, WorldAssets a)
        {
            var room = new GameObject(name).transform;
            room.SetParent(transform, true);
            room.position = origin;
            var trim = a.neonCyan; var wall = a.metalDark;
            void Part(string label, Vector3 at, Vector3 size, Material material, bool solid = true) =>
                Box(room, label, at, size, material, a, solid);
            Part("Floor", new(0, -.18f, 0), new(width, .36f, depth), a.storeFloor);
            Part("Ceiling", new(0, height, 0), new(width, .28f, depth), wall);
            Part("Entrance wall", new(0, height / 2f, -depth / 2f), new(width, height, .32f), wall);
            float shoulder = (width - 6f) / 2f;
            for (int side = -1; side <= 1; side += 2)
                Part("Gallery entry wall", new(side * (3f + shoulder / 2f), height / 2f, depth / 2f), new(shoulder, height, .32f), wall);
            Part("Gallery entry lintel", new(0, 5.5f, depth / 2f), new(6f, 3f, .32f), wall);
            for (int side = -1; side <= 1; side += 2)
            {
                if (side > 0) Part("Side wall", new(side * width / 2f, height / 2f, 0), new(.24f, height, depth), wall);
                else
                {
                    float section = (depth - 6f) / 2f;
                    for (int edge = -1; edge <= 1; edge += 2)
                        Part("Laboratory entrance wall", new(-width / 2f, height / 2f, edge * (3f + section / 2f)), new(.24f, height, section), wall);
                    Part("Laboratory entrance header", new(-width / 2f, 5.3f, 0), new(.24f, 3.4f, 6f), wall);
                }
                Part("Ceiling inlay", new(side * (width / 2f - .7f), height - .18f, 0), new(.12f, .11f, depth - 1), trim, false);
                for (int bay = -2; bay <= 2; bay++)
                    Part("Window mullion", new(side * (width / 2f - .18f), height / 2f, bay * depth / 5f), new(.18f, height, .16f), trim, false);
            }
            for (int bay = -1; bay <= 1; bay++)
            {
                var lamp = new GameObject("Ceiling light");
                lamp.transform.SetParent(room, false);
                lamp.transform.localPosition = new Vector3(bay * width * .28f, height - .6f, 0);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point; light.range = 14; light.color = new Color(.37f, .8f, 1f);
                light.lightUnit = LightUnit.Lumen; light.intensity = 1600; light.shadows = LightShadows.None;
                lamp.AddComponent<HDAdditionalLightData>();
            }
            Part("Arrival console", new(-5.5f, .65f, 5f), new(3.5f, 1.3f, 1.6f), wall);
            Part("Console display", new(-5.5f, 1.32f, 5f), new(3.2f, .06f, 1.35f), a.neonCyan, false);
            for (int side = -1; side <= 1; side += 2)
                Part("Power bank", new(side * 9f, 1.6f, 5f), new(2.2f, 3.2f, 4f), wall);
            return room;
        }

        /// <summary>The Scallywag executive (VIP) office in the tower, once built: Open Roam starts the player here.</summary>
        internal static Transform Office { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetOffice() { Office = null; }

        /// <summary>Where a player starts in the office: inside the doors, looking across to the lounge and the skyline.</summary>
        internal static bool OfficeSpawn(out Vector3 at, out float yaw)
        {
            at = default; yaw = 0; if (!Office) return false;
            at = Office.TransformPoint(new Vector3(2.2f, .1f, -5.2f)); yaw = Office.eulerAngles.y - 58f;
            return true;
        }

        /// <summary>True when p is inside the executive office (its lift vestibule and command centre included).</summary>
        internal static bool InOffice(Vector3 p)
        {
            if (!Office) return false; var at = Office.InverseTransformPoint(p);
            if (at.y < -.3f || at.y >= VipOffice.H + .3f) return false;
            if (Mathf.Abs(at.x) < VipOffice.W / 2 + .2f && at.z > -9.3f && at.z < VipOffice.D / 2 + .1f) return true;   // the office
            if (Mathf.Abs(at.x) < 3.1f && at.z > -13.4f && at.z <= -9.3f) return true;                                   // lift vestibule
            return at.x > 3.1f && at.x < 12.8f && at.z > -14.1f && at.z <= -9.3f;                                         // command centre
        }

        internal static bool ExecutiveAccess(Actor actor)
        {
            if (!actor || actor.dead || actor.faction != Factions.Scallywags) return false;
            return Story.Canon.Character(actor.characterId) is { faction: Factions.Scallywags,
                rank: "founder" or "overlord" or "director" or "leader" or "lieutenant" };
        }

        void Update()
        {
            if (ownPrompt != null && GameState.Prompt == ownPrompt) GameState.Prompt = "";
            ownPrompt = null;
            var game = GameBootstrap.Instance;
            if (!game || !game.Player || !office || Story.MainMenu.Open || Arena.ArenaMatch.Active) return;
            var player = game.Player;
            if (player.InputLocked || player.Frozen || player.Flying ||
                Cursor.lockState != CursorLockMode.Locked || Time.time < nextTransfer) return;

            var at = player.transform.position;
            var officeReturn = office.TransformPoint(VipOffice.LiftLocal);
            if (Near(at, officeLobby))
            {
                if (!ExecutiveAccess(player.GetComponent<Actor>()))
                {
                    ShowPrompt("Scallywag executives only");
                    return;
                }
                Offer(player, "Executive office", office.TransformPoint(VipOffice.ArrivalLocal), office.eulerAngles.y);
            }
            else if (chamber && Near(at, portalLobby)) Offer(player, "Enter the Black Slab mothership", chamber.position + new Vector3(0, .06f, -8.5f) + Vector3.forward * 3f, 0);
            else if (chamber && Near(at, chamber.position + new Vector3(0, .06f, -8.5f))) Offer(player, "Return to the Skydeck", portalLobby + Vector3.left * 2.5f, 270);
            else if (Near(at, officeReturn)) Offer(player, "Return to the Skydeck", officeLobby + Vector3.right * 2.5f, 90);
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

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
        SkydeckOfficeGathering gathering;
        static readonly Vector3 PreviousTrack = new(3.1f, 0, -4.35f), NextTrack = new(6.5f, 0, -4.35f);
        internal Transform ArrivalChamber => chamber;
        MirrorCity mirror;
        Vector3 officeLobby, portalLobby;
        string ownPrompt;
        float nextTransfer;
        readonly System.Collections.Generic.List<Material> officeMaterials = new();

        Material OfficeMaterial(Material source, string name, Color color, float metal, float smoothness)
        {
            var material = new Material(source) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", smoothness);
            officeMaterials.Add(material);
            return material;
        }

        void OnDestroy()
        {
            foreach (var material in officeMaterials) Destroy(material);
        }

        internal void Build(Landmarks landmark, Vector3 ship, WorldAssets assets)
        {
            officeLobby = landmark.TowerLocal(151, 110.1f, 18f);
            portalLobby = landmark.TowerLocal(170, 110.1f, 14f);
            office = BuildRoom("Scallywag Executive Office", landmark.TowerLocal(174, 119f, 2f), 21, 16, 5.8f, assets, true);
            gathering = office.gameObject.AddComponent<SkydeckOfficeGathering>();
            gathering.Build(assets);
            Box(office, "Previous track console", PreviousTrack + Vector3.up * .48f, new(.85f, .96f, .57f), assets.metalDark, assets);
            Box(office, "Previous track light", PreviousTrack + Vector3.up * .98f, new(.31f, .05f, .32f), assets.neonPink, assets, false);
            Box(office, "Next track console", NextTrack + Vector3.up * .48f, new(.85f, .96f, .57f), assets.metalDark, assets);
            Box(office, "Next track light", NextTrack + Vector3.up * .98f, new(.31f, .05f, .32f), assets.neonCyan, assets, false);
            chamber = BuildRoom("Black Slab · Arrival Chamber", ship + Vector3.up * 3f, 28, 22, 7f, assets, false);
            chamber.gameObject.AddComponent<MothershipLaboratory>().Build(assets);
            mirror = chamber.gameObject.AddComponent<MirrorCity>();
            mirror.Build(assets);
            Terminal(transform, officeLobby, assets.storeTrim, assets, "Executive lift");
            Terminal(transform, portalLobby, assets.neonCyan, assets, "Mothership portal");
            Terminal(office, office.position + new Vector3(0, .06f, -6.3f), assets.storeTrim, assets, "Skydeck lift return");
            Terminal(chamber, chamber.position + new Vector3(0, .06f, -8.5f), assets.neonCyan, assets, "Skydeck return portal");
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

        Transform BuildRoom(string name, Vector3 origin, float width, float depth, float height, WorldAssets a, bool vip)
        {
            var room = new GameObject(name).transform;
            room.SetParent(transform, true);
            room.position = origin;
            var trim = vip ? OfficeMaterial(a.concrete, "Brushed champagne brass", new(.55f, .38f, .21f), .76f, .54f) : a.neonCyan;
            var wall = vip ? OfficeMaterial(a.concrete, "Dark walnut", new(.16f, .077f, .038f), 0, .37f) : a.metalDark;
            Material glazing = vip ? OfficeMaterial(a.storeGlass, "Clear panoramic skyline glazing",
                new Color(.93f, .98f, 1f, .075f), 0, .92f) : a.storeGlass;
            void Part(string label, Vector3 at, Vector3 size, Material material, bool solid = true) =>
                Box(room, label, at, size, material, a, solid);
            Part("Floor", new(0, -.18f, 0), new(width, .36f, depth), a.storeFloor);
            Part("Ceiling", new(0, height, 0), new(width, .28f, depth), wall);
            Part("Entrance wall", new(0, height / 2f, -depth / 2f), new(width, height, .32f), wall);
            if (vip) Part("Far wall", new(0, height / 2f, depth / 2f), new(width, height, .12f), glazing);
            else
            {
                float shoulder = (width - 6f) / 2f;
                for (int side = -1; side <= 1; side += 2)
                    Part("Gallery entry wall", new(side * (3f + shoulder / 2f), height / 2f, depth / 2f),
                        new(shoulder, height, .32f), wall);
                Part("Gallery entry lintel", new(0, 5.5f, depth / 2f), new(6f, 3f, .32f), wall);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                if (vip || side > 0)
                    Part("Side wall", new(side * width / 2f, height / 2f, 0), new(.24f, height, depth),
                        vip ? glazing : wall);
                else
                {
                    float section = (depth - 6f) / 2f;
                    for (int edge = -1; edge <= 1; edge += 2)
                        Part("Laboratory entrance wall", new(-width / 2f, height / 2f, edge * (3f + section / 2f)),
                            new(.24f, height, section), wall);
                    Part("Laboratory entrance header", new(-width / 2f, 5.3f, 0),
                        new(.24f, 3.4f, 6f), wall);
                }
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
                light.intensity = vip ? 1140 : 1600;
                if (vip) Part("Recessed luminaire", new(bay * width * .28f, height - .165f, 0),
                    new(.44f, .045f, .44f), a.storePanel, false);
                light.shadows = LightShadows.None;
                lamp.AddComponent<HDAdditionalLightData>();
            }
            if (vip)
            {
                var upholstery = OfficeMaterial(a.concrete, "Cognac leather", new(.38f, .18f, .091f), 0, .32f);
                var rug = OfficeMaterial(a.concrete, "Midnight wool", new(.104f, .125f, .144f), 0, .09f);
                Part("Lounge rug", new(6f, .009f, 0), new(6.6f, .018f, 6.4f), rug, false);
                Part("Walnut wall panelling", new(0, 1.05f, -depth / 2f + .20f),
                    new(width - 1.2f, .14f, .10f), trim, false);
                for (int bay = -2; bay <= 2; bay++)
                    Part("Horizon window upright", new(bay * width / 5f, height * .5f, depth / 2f - .20f),
                        new(.12f, height, .15f), trim, false);
                Part("Executive desk", new(0, .42f, 4.2f), new(4.4f, .84f, 1.35f), wall);
                Part("Brass desk edge", new(0, .86f, 4.2f), new(4.65f, .08f, 1.5f), trim);
                Part("Conference table", new(-5.6f, .45f, -.8f), new(3.8f, .9f, 2.2f), wall);
                Part("Conference inlay", new(-5.6f, .92f, -.8f), new(4.05f, .08f, 2.4f), trim);
                for (int side = -1; side <= 1; side += 2)
                {
                    Part("Lounge sofa", new(6f, .32f, side * 2f), new(4f, .64f, 1.35f), wall);
                    for (int seat = -1; seat <= 1; seat++)
                        Part("Leather seat cushion", new(6f + seat * 1.22f, .675f, side * 1.94f),
                            new(1.16f, .105f, 1.08f), upholstery, false);
                    for (int end = -1; end <= 1; end += 2)
                        Part("Leather sofa arm", new(6f + end * 1.92f, .8f, side * 2f),
                            new(.28f, .35f, 1.20f), upholstery, false);
                    Part("Upholstered back", new(6f, .81f, side * 2.56f), new(4f, .62f, .25f), upholstery);
                    var anchor = new GameObject("Executive shared sofa seats").transform;
                    anchor.SetParent(room, false);
                    var seating = anchor.gameObject.AddComponent<Seat>();seating.pose=SeatPose.Sofa;
                    seating.facing=side>0?180:0;
                    seating.positions=new[]{new Vector3(4.78f,.7275f,side*1.55f),new Vector3(6,.7275f,side*1.55f),new Vector3(7.22f,.7275f,side*1.55f)};
                    seating.entry=seating.exit=new Vector3(6,0,side*.9f);
                }
                Part("Lounge table", new(6f, .32f, 0), new(2.1f, .64f, 1f), trim);
            }
            else
            {
                Part("Arrival console", new(-5.5f, .65f, 5f), new(3.5f, 1.3f, 1.6f), wall);
                Part("Console display", new(-5.5f, 1.32f, 5f), new(3.2f, .06f, 1.35f), a.neonCyan, false);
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
            else if (gathering && ExecutiveAccess(player.GetComponent<Actor>()))
            {
                if (Near(at, office.TransformPoint(PreviousTrack)) || Near(at, office.TransformPoint(NextTrack)))
                {
                    bool previous = (at - office.TransformPoint(PreviousTrack)).sqrMagnitude <
                        (at - office.TransformPoint(NextTrack)).sqrMagnitude;
                    if (gathering.TrackCount == 0) { ShowPrompt("Office music library is empty"); return; }
                    ShowPrompt("E / Y · " + (previous ? "Previous track" : "Next track") +
                        (string.IsNullOrEmpty(gathering.NowPlaying) ? "" : " · " + gathering.NowPlaying));
                    if (GameInput.Interact.WasPressedThisFrame()) gathering.ChangeTrack(previous ? -1 : 1);
                    return;
                }
                if (Near(at, chamberReturn)) Offer(player, "Return to the Skydeck", portalLobby + Vector3.left * 2.5f, 270);
            }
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
            if (Near(at, chamber.position + Vector3.back * 5.5f)) mirror.Prepare();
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

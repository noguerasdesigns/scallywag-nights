// Entry point of the Miami 2099 scene: streams the city, spawns the chosen character at the original spawn
// (or a saved position), builds the camera rig and the HUD. Everything else hangs off the systems it creates.
using UnityEngine;
using ScallywagNights.Characters;
using ScallywagNights.Player;
using ScallywagNights.World;
using ScallywagNights.Game;
using ScallywagNights.Story;
using ScallywagNights.Activities;

namespace ScallywagNights
{
    public class GameBootstrap : MonoBehaviour
    {
        public string defaultCharacter = "alien_worker";   // the Mothership alien is the default character for now (was "proph")
        public static GameBootstrap Instance { get; private set; }
        public PlayerController Player { get; private set; }
        public CityStreamer City { get; private set; }
        public string CharacterId { get; private set; }

        void Awake()
        {
            Instance = this;
            gameObject.AddComponent<WorldTimeManager>();
            Application.targetFrameRate = -1;
            Application.runInBackground = true;
            var world = WorldData.Load();
            City = new GameObject("City").AddComponent<CityStreamer>();
            CharacterId = PlayerPrefs.GetString("playAs", defaultCharacter);
            if (!PlayerPrefs.HasKey("bobDefaultApplied")) { PlayerPrefs.SetInt("bobDefaultApplied", 1); CharacterId = "bob_tripo"; PlayerPrefs.SetString("playAs", CharacterId); }   // Bob (the new rigged model) is the default for now
            if (!PlayerPrefs.HasKey("alienDefaultApplied")) { PlayerPrefs.SetInt("alienDefaultApplied", 1); CharacterId = "alien_worker"; PlayerPrefs.SetString("playAs", CharacterId); }   // switch existing installs to the alien once; picking another character afterwards sticks
            { var cc = Story.Canon.Character(CharacterId); if ((cc != null ? !cc.playable : CharacterCatalog.Instance?.Get(CharacterId)?.playable != true)) { CharacterId = defaultCharacter; PlayerPrefs.SetString("playAs", CharacterId); } }   // stale or unknown id → default
            Player = SpawnPlayer(CharacterId, world.StreetSpawn, 180f);
            City.focus = Player.transform;
            new GameObject("Surveyed coastal infrastructure").AddComponent<CoastalInfrastructure>();
            new GameObject("Miami Beach surface terrain").AddComponent<SurfaceBeach>();
            new GameObject("Greater Miami geography").AddComponent<MiamiRegions>();
            new GameObject("Miami Noir Grade").AddComponent<MiamiNoir>();
            new GameObject("Realistic Atmosphere").AddComponent<Realism>();
            gameObject.AddComponent<SecureSites.SecureSiteManager>();
            gameObject.AddComponent<SecureSites.UndergroundTransit>();
            new GameObject("Street Lights").AddComponent<StreetLights>();
            new GameObject("Landmarks").AddComponent<Landmarks>();
            new GameObject(BullyMonument.PlaceName).AddComponent<BullyMonument>();
            new GameObject("Biscayne Grand Marina").AddComponent<LuxuryMarina>();
            new GameObject("Street Props").AddComponent<StreetProps>();
            new GameObject("Traffic").AddComponent<Traffic.TrafficSystem>();
            new GameObject("Air Traffic").AddComponent<Traffic.AerialTraffic>();
            new GameObject("Hover Tours").AddComponent<Traffic.HoverTour>();
            if (System.Environment.GetEnvironmentVariable("SCALLYWAG_SEADWELLERS") != "off")
                gameObject.AddComponent<Underwater.SeaDwellerCityManager>();
            new GameObject("Sky Advertising").AddComponent<HologramNetwork>();
            new GameObject("Pedestrians").AddComponent<Traffic.Pedestrians>();
            new GameObject("Port HQ").AddComponent<PortHQ>();
            new GameObject("Stores").AddComponent<Stores>();
            new GameObject("Street Signs").AddComponent<StreetSigns>();
            new GameObject("NDBuilds Sign").AddComponent<NDBuildsSign>();
            new GameObject("Police").AddComponent<Police>();
            new GameObject("Faction Events").AddComponent<FactionEvents>();
            new GameObject("Uzer").AddComponent<Uzer>();
            new GameObject("Player Vehicle").AddComponent<PlayerVehicle>();
            new GameObject("Outbreaks").AddComponent<ScallywagNights.Outbreak.OutbreakManager>();
            gameObject.AddComponent<GameUI>();
            gameObject.AddComponent<Cinematics>(); gameObject.AddComponent<Dialogue>(); gameObject.AddComponent<Missions>(); gameObject.AddComponent<MainMenu>();
            gameObject.AddComponent<Fishing>(); gameObject.AddComponent<Graffiti>();
            if (PlayTest.Allowed) gameObject.AddComponent<PlayTest>();
            ApplyRenderScale();
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            if (Session.Started) StartCoroutine(Resume());
        }

        // After a menu choice or a load: wait for the city, then place the player and start their story.
        System.Collections.IEnumerator Resume()
        {
            while (City == null || !City.InitialAreaReady || Landmarks.Instance == null || Landmarks.Instance.Tower == null) yield return null;
            yield return null;
            if (Session.Pending != null) { var d = Session.Pending; Session.Pending = null; GameState.Apply(d); if (!string.IsNullOrEmpty(d.campaign)) Missions.Instance.StartCampaign(d.campaign, false); yield break; }
            var camp = Session.StartCampaign; Session.StartCampaign = null;
            if (Session.QuickStarted) { Session.QuickStarted = false; GameState.ShowBanner("Brickell · story starts are gold on the map (M) · P pause → Main menu · F9 play-test tools", 7); }
            if (string.IsNullOrEmpty(camp)) yield break;
            var c = StoryFile.Load().Campaign(camp);
            if (c != null && Anchors.Resolve(c.startAnchor, out var at, out var frame)) { City.focus = Player.transform; Player.Teleport(Anchors.Ground(at) + Vector3.up * 0.3f, frame.eulerAngles.y); for (int i = 0; i < 60 && !City.HasGroundNear(at); i++) yield return new WaitForSeconds(0.1f); }
            Missions.Instance.StartCampaign(camp, true);
        }

        // Dynamic resolution for slower GPUs (Settings ▸ Render scale).
        public static void ApplyRenderScale()
        {
            float s = PlayerPrefs.GetFloat("renderScale", 1f);
            UnityEngine.Rendering.DynamicResolutionHandler.SetDynamicResScaler(() => s * 100f, UnityEngine.Rendering.DynamicResScalePolicyType.ReturnsPercentage);
        }

        void OnPlayerDied(Actor by)
        {
            GameState.ShowBanner("WASTED", 4); Player.InputLocked = true; if (Player.animator) Player.animator.enabled = false; StartCoroutine(Respawn());
        }

        System.Collections.IEnumerator Respawn()
        {
            yield return new WaitForSeconds(4);
            var a = Player.GetComponent<Actor>(); a.Setup(CharacterId, a.faction, 100); a.isPlayer = true; Police.Clear(); GameState.Cash -= GameState.Cash / 10;
            if (Player.animator) Player.animator.enabled = true; Player.InputLocked = false; Player.Teleport(WorldData.Load().StreetSpawn + Vector3.up * 0.3f, 180);
            GameState.ShowBanner("Patched up · the clinic kept 10%");
        }

        public PlayerController SpawnPlayer(string id, Vector3 at, float yaw)
        {
            var root = new GameObject("Player") { tag = "Player", layer = 2 };   // "Ignore Raycast": the camera and aim rays pass through the player
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.32f; cc.center = new Vector3(0, 0.875f, 0); cc.stepOffset = 0.45f; cc.slopeLimit = 50; cc.skinWidth = 0.04f;
            float characterScale = CustomCharacters.Scale(CustomCharacters.Find(id));
            cc.height *= characterScale;
            cc.center *= characterScale;
            var pc = root.AddComponent<PlayerController>();
            var entry = CharacterCatalog.Instance ? CharacterCatalog.Instance.Get(id) : null;
            var actor = root.AddComponent<Actor>(); actor.Setup(id, entry != null ? entry.faction : Factions.Scallywags, 100); actor.isPlayer = true; if (Factions.Neutral(id)) actor.faction = Factions.Rogue;   // a mover, not a soldier: no gang treats him as a rival actor.onDied = OnPlayerDied;
            var pivot = new GameObject("Camera Target").transform; pivot.SetParent(root.transform, false); pivot.localPosition = new Vector3(0, 1.55f * characterScale, 0);
            pc.cameraTarget = pivot;
            var model = CharacterCatalog.Instance ? CharacterCatalog.Instance.Spawn(id, at, root.transform.rotation, root.transform) : null;
            Transform eyes = null;
            if (model)
            {
                foreach (var t in model.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
                pc.animator = model.GetComponentInChildren<Animator>(); if (pc.animator) pc.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var head = pc.animator && pc.animator.isHuman ? pc.animator.GetBoneTransform(HumanBodyBones.Head) : null;
                if (head) pc.animator.gameObject.AddComponent<PlayerCrouchPose>().Initialize(pc);
                if (head) { eyes = new GameObject("Eyes").transform; eyes.SetParent(head, false); eyes.localPosition = new Vector3(0, 0.09f, 0.11f); }
            }
            else
            {
                var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule); Destroy(capsule.GetComponent<Collider>());
                capsule.transform.SetParent(root.transform, false); capsule.transform.localPosition = new Vector3(0, 0.875f, 0); capsule.layer = 2;
            }
            PlayerCamera.Create(pc, eyes);
            root.AddComponent<PlayerWeapons>().Select(0);
            if (id == "alien_worker") root.AddComponent<PlayerCombatAnimator>();   // the default character's Mixamo combat, jump, flight and death clips
            return pc;
        }

        void Update()
        {
            // Slow health regeneration out of combat.
            if (Player) { var a = Player.GetComponent<Actor>(); if (a && !a.dead && Time.time - a.lastHitTime > 6) a.health = Mathf.Min(a.maxHealth, a.health + 4 * Time.deltaTime); }
        }
    }
}

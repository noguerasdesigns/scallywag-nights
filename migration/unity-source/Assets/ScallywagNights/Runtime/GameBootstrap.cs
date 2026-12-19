// Entry point of the Miami 2099 scene: streams Brickell and Downtown, spawns the chosen character, builds the camera
// rig and the HUD, and starts what the main menu chose: an arena match, the shooting range or Open Roam.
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
        public string defaultCharacter = PlayerCharacter;   // Proph is the character you play with
        public const string PlayerCharacter = "proph";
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
            // once: forget whichever character an earlier build (or the old character creator) left as the choice, so Proph is the default
            if (PlayerPrefs.GetInt("playAsProphDefault", 0) == 0) { PlayerPrefs.SetString("playAs", PlayerCharacter); PlayerPrefs.SetInt("playAsProphDefault", 1); PlayerPrefs.Save(); CharacterId = PlayerCharacter; }
            { var e = CharacterCatalog.Instance?.Get(CharacterId); if (CustomCharacters.Find(CharacterId) == null && (e == null || !e.playable || !Factions.Playable(e.faction))) { CharacterId = defaultCharacter; PlayerPrefs.SetString("playAs", CharacterId); } }   // only the playable sides; everyone else is a pedestrian
            Player = SpawnPlayer(CharacterId, world.StreetSpawn, 180f);
            City.focus = Player.transform;
            new GameObject("Miami Noir Grade").AddComponent<MiamiNoir>();
            new GameObject("Realistic Atmosphere").AddComponent<Realism>();
            new GameObject("Street Lights").AddComponent<StreetLights>();
            new GameObject("Landmarks").AddComponent<Landmarks>();
            new GameObject(BullyMonument.PlaceName).AddComponent<BullyMonument>();
            new GameObject("Biscayne Grand Marina").AddComponent<LuxuryMarina>();
            new GameObject("Street Props").AddComponent<StreetProps>();
            new GameObject("Traffic").AddComponent<Traffic.TrafficSystem>();
            new GameObject("Air Traffic").AddComponent<Traffic.AerialTraffic>();
            new GameObject("Hover Tours").AddComponent<Traffic.HoverTour>();
            new GameObject("Sky Advertising").AddComponent<HologramNetwork>();
            new GameObject("Pedestrians").AddComponent<Traffic.Pedestrians>();
            new GameObject("Stores").AddComponent<Stores>();
            new GameObject("Street Signs").AddComponent<StreetSigns>();
            new GameObject("NDBuilds Sign").AddComponent<NDBuildsSign>();
            new GameObject("Police").AddComponent<Police>();
            new GameObject("Safe Havens").AddComponent<SafeHavens>();
            new GameObject("Scallywag Towers").AddComponent<ScallywagEstate>();
            new GameObject("Uzer").AddComponent<Uzer>();
            new GameObject("Player Vehicle").AddComponent<PlayerVehicle>();
            gameObject.AddComponent<GameUI>();
            gameObject.AddComponent<CombatHud>();
            gameObject.AddComponent<MainMenu>();
            gameObject.AddComponent<Fishing>(); gameObject.AddComponent<Graffiti>();
            ApplyRenderScale();
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            if (Session.Started && Arena.ArenaSetup.Pending) new GameObject("Arena Match").AddComponent<Arena.ArenaMatch>();
            else if (Session.Started && Arena.ShootingRange.Pending) new GameObject("Shooting Range").AddComponent<Arena.ShootingRange>();
            else if (Session.Started && OpenRoam.Pending) new GameObject("Open Roam").AddComponent<OpenRoam>();
        }


        // Dynamic resolution for slower GPUs (Settings ▸ Render scale).
        public static void ApplyRenderScale()
        {
            float s = PlayerPrefs.GetFloat("renderScale", 1f);
            UnityEngine.Rendering.DynamicResolutionHandler.SetDynamicResScaler(() => s * 100f, UnityEngine.Rendering.DynamicResScalePolicyType.ReturnsPercentage);
        }

        void OnPlayerDied(Actor by)
        {
            if (Arena.ArenaMatch.Active) { Arena.ArenaMatch.Instance.PlayerDied(by); return; }   // the match runs its own respawns
            GameState.ShowBanner("WASTED", 4); Player.InputLocked = true; if (Player.animator) Player.animator.enabled = false; StartCoroutine(Respawn());
        }

        System.Collections.IEnumerator Respawn()
        {
            yield return new WaitForSeconds(4);
            var a = Player.GetComponent<Actor>(); a.Setup(CharacterId, a.faction, 100); a.isPlayer = true; Police.Clear(); GameState.Cash -= GameState.Cash / 10;
            if (Player.animator) Player.animator.enabled = true; Player.InputLocked = false;
            if (!(OpenRoam.Active && OpenRoam.SpawnAtWork())) Player.Teleport(WorldData.Load().StreetSpawn + Vector3.up * 0.3f, 180);   // Open Roam: back at the work site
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
            var actor = root.AddComponent<Actor>(); actor.Setup(id, entry != null ? entry.faction : Factions.Scallywags, 100); actor.isPlayer = true; if (Factions.Neutral(id)) actor.faction = Factions.Rogue;   // a mover, not a soldier: no gang treats him as a rival
            actor.onDied = OnPlayerDied;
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
            if (pc.animator && pc.animator.isHuman && entry != null && Factions.Playable(entry.faction)) root.AddComponent<PlayerCombatAnimator>();   // every playable character: the uploaded Mixamo combat, jump, flight and death clips
            return pc;
        }

        void Update()
        {
            // Slow health regeneration out of combat.
            if (Player) { var a = Player.GetComponent<Actor>(); if (a && !a.dead && Time.time - a.lastHitTime > 6) a.health = Mathf.Min(a.maxHealth, a.health + 4 * Time.deltaTime); }
        }
    }
}

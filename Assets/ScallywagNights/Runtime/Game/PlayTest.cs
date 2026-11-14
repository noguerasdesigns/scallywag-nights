// Development-only play-test tools (F9, editor or development builds). Entering test mode snapshots the game and turns
// saving and the city history off, so nothing here touches real progress; "Return to normal gameplay" puts the snapshot back.
using UnityEngine;
using ScallywagNights.Story;
using ScallywagNights.World;

namespace ScallywagNights.Game
{
    public class PlayTest : MonoBehaviour
    {
        public static PlayTest Instance { get; private set; }
        public static readonly string[] Leadership = { "bobby", "om_side", "bob_side" };   // the Scallywag leadership story: Bobby's campaign plus the Scallywag side jobs
        bool open; Vector2 scroll; SaveData snapshot; CursorLockMode lockWas;

        void Awake() { Instance = this; }
        public static bool Allowed => Application.isEditor || Debug.isDebugBuild;

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null || MainMenu.Open) return;
            if (kb.f9Key.wasPressedThisFrame) Toggle(!open);
        }

        void Toggle(bool on)
        {
            open = on; var pc = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null;
            if (on) { lockWas = Cursor.lockState; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; if (pc) pc.LookLocked = true; }
            else { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; if (pc) pc.LookLocked = false; }
        }

        public void Enter()
        {
            if (GameState.TestMode) return; snapshot = GameState.Snapshot(); GameState.TestMode = true;
            GameState.ShowBanner("PLAY-TEST MODE · saving off · F9 for tools", 4);
        }

        public void Exit()
        {
            if (!GameState.TestMode) return; if (Missions.Instance) Missions.Instance.Abandon();
            var d = snapshot; snapshot = null; GameState.TestMode = false;
            if (d != null) { GameState.Apply(d); if (!string.IsNullOrEmpty(d.campaign)) GameState.Campaign = d.campaign; }
            GameState.ShowBanner("Back to normal gameplay", 3);
        }

        public void GoToSpawn() { var gb = GameBootstrap.Instance; gb.Player.Teleport(WorldData.Load().StreetSpawn + Vector3.up * 0.3f, 180); }

        public void RestartLeadership()
        {
            Enter(); if (Missions.Instance) Missions.Instance.Abandon();
            var c = StoryFile.Load().Campaign("bobby");
            foreach (var id in Leadership) GameState.Completed.Remove(id); if (c != null) foreach (var id in c.missions) GameState.Completed.Remove(id);
            GameState.Flags.Remove("intro:bobby"); Missions.Instance.StartCampaign("bobby", true);
        }

        public void TestMission(string id) { Enter(); if (Missions.Instance) { Missions.Instance.Abandon(); var m = StoryFile.Load().Mission(id); if (m != null) GameState.Campaign = m.campaign; Missions.Instance.Begin(id); } }

        void OnGUI()
        {
            if (!open) return;
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k;
            var r = new Rect(W - 470, 60, 450, 780); GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.95f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
            var h = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold }; h.normal.textColor = new Color(1f, 0.83f, 0.2f);
            var b = new GUIStyle(GUI.skin.button) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
            GUILayout.BeginArea(new Rect(r.x + 14, r.y + 10, r.width - 28, r.height - 20));
            GUILayout.Label("PLAY-TEST  (F9 closes)", h);
            GUILayout.Label(GameState.TestMode ? "Test mode ON · saves and city history are not written" : "Normal gameplay · choosing a test below switches saving off", new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true });
            if (GUILayout.Button("Start at the Brickell street spawn", b, GUILayout.Height(30))) GoToSpawn();
            GUI.enabled = Missions.Instance && Missions.Instance.Current != null;
            if (GUILayout.Button("Reset the current mission", b, GUILayout.Height(30))) { Enter(); Missions.Instance.Retry(); }
            GUI.enabled = true;
            if (GUILayout.Button("Restart the Scallywag leadership campaign", b, GUILayout.Height(30))) { RestartLeadership(); Toggle(false); }
            GUI.enabled = GameState.TestMode; if (GUILayout.Button("Return to normal gameplay", b, GUILayout.Height(30))) { Exit(); Toggle(false); } GUI.enabled = true;
            // Outbreak dev controls (zombies): rituals, variants, event types, clear, difficulty.
            var om = ScallywagNights.Outbreak.OutbreakManager.Instance;
            if (om != null)
            {
                GUILayout.Space(6); GUILayout.Label($"Outbreak · {om.settings.difficulty} · {om.Population}/{om.Preset.maxActive} dead walking", h);
                GUILayout.BeginHorizontal();
                foreach (var c in om.cemeteries.Values) if (GUILayout.Button("Ritual: " + c.site.displayName.Split(' ')[0], b, GUILayout.Height(26))) { Enter(); om.Begin(ScallywagNights.Outbreak.OutbreakManager.Kind.GraveyardRising, c.site.id); }
                GUILayout.EndHorizontal(); GUILayout.BeginHorizontal();
                foreach (var v in om.settings.variants) if (GUILayout.Button(v.displayName, b, GUILayout.Height(26))) { Enter(); om.DevSpawn(v.id, 3); Toggle(false); }
                GUILayout.EndHorizontal(); GUILayout.BeginHorizontal();
                foreach (ScallywagNights.Outbreak.OutbreakManager.Kind ok in System.Enum.GetValues(typeof(ScallywagNights.Outbreak.OutbreakManager.Kind))) if (ok != ScallywagNights.Outbreak.OutbreakManager.Kind.Scripted && GUILayout.Button(ok.ToString().Replace("Resurrection", "Res.").Replace("Graveyard", "Grave."), b, GUILayout.Height(26))) { Enter(); om.Begin(ok, null); }
                GUILayout.EndHorizontal(); GUILayout.BeginHorizontal();
                if (GUILayout.Button("Clear all zombies", b, GUILayout.Height(26))) om.DevClear();
                if (GUILayout.Button("Difficulty ▸", b, GUILayout.Height(26))) om.SetDifficulty((ScallywagNights.Outbreak.OutbreakDifficulty)(((int)om.settings.difficulty + 1) % 4));
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(8); GUILayout.Label("Test a mission", h);
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var m in StoryFile.Load().missions ?? new Mission[0])
            {
                bool done = GameState.Completed.Contains(m.id);
                if (GUILayout.Button($"{m.id}  ·  {m.title}{(done ? "  ✓" : "")}", b, GUILayout.Height(28))) { TestMission(m.id); Toggle(false); }
            }
            GUILayout.EndScrollView(); GUILayout.EndArea();
        }
    }
}

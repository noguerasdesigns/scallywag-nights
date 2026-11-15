// Main menu (§21): title over a slow flight around Scallywag Tower; Continue, New Game (campaign select),
// Free Roam (any playable character), Load (three slots + autosave), Opening (replay), Quit. The opening
// cinematic plays once per launch before the menu. Choosing a campaign reloads the city as that character,
// plays their intro cinematic and starts their first mission.
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.Story
{
    public class MainMenu : MonoBehaviour
    {
        public static bool Open { get; private set; }
        const string OpeningScene = "brothers_who_saved_miami";   // chains into kings_of_brickell
        public static MainMenu Instance { get; private set; }
        enum Page { Main, Campaigns, FreeRoam, Load, Creator }
        CharacterCreator creator;
        internal void OpenCreator()
        {
            Show();
            creator ??= gameObject.AddComponent<CharacterCreator>();
            creator.Begin();
            page = Page.Creator;
        }

        Page page; Vector2 scroll; int pick; float orbit;
        GUIStyle title, big, body, small; Texture2D white;

        void Awake() { Instance = this; }

        void Start()
        {
            if (Session.Started) return;
            Show();
            if (Session.Opening) { Session.Opening = false; StartCoroutine(PlayOpening()); }
        }

        System.Collections.IEnumerator PlayOpening()
        {
            var gb = GameBootstrap.Instance; while (gb.City == null || !gb.City.InitialAreaReady) yield return null;
            yield return new WaitForSeconds(1.5f);
            Open = false; PlayerPrefs.SetInt("seenOpening", 1); PlayerPrefs.Save(); Cinematics.Instance.Play(OpeningScene, () => Show());
        }

        public void Show()
        {
            Open = true; page = Page.Main; var pc = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null; if (pc) { pc.InputLocked = true; pc.LookLocked = true; }
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void Update()
        {
            if (!Open) return;
            var cam = Camera.main; var lm = World.Landmarks.Instance; if (cam == null || lm == null || Cinematics.Playing) return;
            var brain = cam.GetComponent<CinemachineBrain>(); if (brain) brain.enabled = false;
            orbit += Time.unscaledDeltaTime * 0.035f; var c = lm.TowerLocal(156, 70, 0);
            var p = c + new Vector3(Mathf.Cos(orbit) * 260, 60, Mathf.Sin(orbit) * 260); cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(c - p)); cam.fieldOfView = 50;
            var gb = GameBootstrap.Instance; if (gb && gb.City) { if (gb.City.focus == gb.Player.transform || gb.City.focus == null) { var f = new GameObject("Menu Focus").transform; f.position = c; gb.City.focus = f; } }
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        public static void Launch(string character, string campaign)
        {
            if (Canon.GodTier(character)) { Debug.LogWarning($"[canon] {character} is God Tier and can't be played"); return; }
            var cc = Canon.Character(character); if (cc?.playable != true && (CustomCharacters.Find(character) == null || CharacterCatalog.Instance?.Get(character)?.playable != true)) { Debug.LogWarning($"[canon] no playable character '{character}'"); return; }   // Bully, Papo, Omar
            PlayerPrefs.SetString("playAs", character); PlayerPrefs.Save();
            Session.Started = true; Session.StartCampaign = campaign; Session.Pending = null; Open = false; Time.timeScale = 1;
            GameState.Campaign = campaign; GameState.Completed.Clear(); GameState.Flags.Clear(); GameState.Reputation.Clear(); GameState.Cash = 60;
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }

        public static void BackToMenu() { Session.Started = false; Session.StartCampaign = null; Time.timeScale = 1; UnityEngine.SceneManagement.SceneManager.LoadScene(0); }

        // Test hook: start a campaign without clicking.
        public static void TestLaunch(string campaign) { if (campaign.StartsWith("free:")) { Launch(campaign.Substring(5), null); return; } var c = StoryFile.Load().Campaign(campaign); if (c != null) Launch(c.lead, c.id); }   // "free:<character>" = free roam

        void OnGUI()
        {
            if (!Open || Cinematics.Playing) return;
            if (title == null)
            {
                white = Texture2D.whiteTexture;
                title = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold }; title.normal.textColor = new Color(1f, 0.83f, 0.2f);
                big = new GUIStyle(GUI.skin.button) { fontSize = 22, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(18, 10, 6, 6) };
                body = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true }; body.normal.textColor = Color.white;
                small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true }; small.normal.textColor = new Color(0.75f, 0.85f, 0.95f);
            }
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 900;
            if (page == Page.Creator)
            {
                creator.Draw(W, () => { creator.Close(); page = Page.Main; });
                return;
            }
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(0, 0, 560, H), white); GUI.color = Color.white;
            GUI.Label(new Rect(50, 60, 900, 80), "SCALLYWAG NIGHTS", title);
            GUI.Label(new Rect(54, 138, 600, 30), "NEW MIAMI · 2099", new GUIStyle(small) { fontSize = 20 });
            if (page == Page.Main) GUI.Label(new Rect(54, 650, 480, 60), "Free roam starts on the street in Brickell. Story starts show on the map in gold, walk into the ring and press E." + (Application.isEditor || Debug.isDebugBuild ? "\nF9 in game: play-test tools." : ""), small);
            var story = StoryFile.Load();
            if (page == Page.Main)
            {
                float y = 230; int latest = GameState.Latest();
                { var who = PlayerPrefs.GetString("playAs", "proph"); if (Canon.GodTier(who) || CharacterCatalog.Instance?.Get(who)?.playable != true) who = "proph"; var e = CharacterCatalog.Instance ? CharacterCatalog.Instance.Get(who) : null;
                  if (GUI.Button(new Rect(50, y - 62, 420, 50), $"Play  ·  {(e != null ? e.displayName : who)} in Brickell", big)) Launch(who, null); }
                GUI.enabled = latest >= 0; if (GUI.Button(new Rect(50, y, 420, 50), "Continue", big)) { GameState.Load(latest); } GUI.enabled = true; y += 62;
                if (GUI.Button(new Rect(50, y, 420, 50), "New Game · choose a story", big)) { page = Page.Campaigns; pick = 0; Sfx.Ui(); } y += 62;
                if (GUI.Button(new Rect(50, y, 420, 50), "Free Roam", big)) { page = Page.FreeRoam; Sfx.Ui(); } y += 62;
                if (GUI.Button(new Rect(50, y, 420, 50), "Character Creator", big)) OpenCreator();
                y += 62;
                if (GUI.Button(new Rect(50, y, 420, 50), "Load Game", big)) { page = Page.Load; Sfx.Ui(); } y += 62;
                if (GUI.Button(new Rect(50, y, 420, 50), "Watch the Opening", big)) { Open = false; PlayerPrefs.SetInt("seenOpening", 1); PlayerPrefs.Save(); Cinematics.Instance.Play(OpeningScene, () => Show()); } y += 62;
                if (GUI.Button(new Rect(50, y, 420, 50), "Quit", big)) { GameState.SaveSettings(); Application.Quit(); }
            }
            else if (page == Page.Campaigns && story.campaigns != null)
            {
                for (int i = 0; i < story.campaigns.Length; i++) { var c = story.campaigns[i]; GUI.color = i == pick ? new Color(1f, 0.85f, 0.3f) : Color.white; if (GUI.Button(new Rect(50, 190 + i * 48, 440, 42), c.title, big)) { pick = i; Sfx.Ui(); } }
                GUI.color = Color.white; var sel = story.campaigns[pick];
                var panel = new Rect(600, 210, Mathf.Min(760, W - 640), 470); GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(panel, white); GUI.color = Color.white;
                var e = CharacterCatalog.Instance ? CharacterCatalog.Instance.Get(sel.lead) : null;
                GUI.Label(new Rect(panel.x + 24, panel.y + 18, panel.width - 48, 40), $"<size=30><b>{sel.title}</b></size>", body);
                GUI.Label(new Rect(panel.x + 24, panel.y + 62, panel.width - 48, 30), $"<color=#ffd740>{sel.tagline}</color>", body);
                GUI.Label(new Rect(panel.x + 24, panel.y + 100, panel.width - 48, 260), sel.bio, body);
                GUI.Label(new Rect(panel.x + 24, panel.y + 370, panel.width - 48, 30), $"Playing as {(e != null ? e.displayName : sel.lead)}  ·  {sel.missions.Length} mission(s) written so far" + (sel.noDeath ? "  ·  NO-DEATH RUN" : ""), small);
                GUI.enabled = e != null && e.prefab != null;
                if (GUI.Button(new Rect(panel.x + 24, panel.yMax - 60, 260, 46), "Start this story", big)) Launch(sel.lead, sel.id);
                GUI.enabled = true;
                if (GUI.Button(new Rect(50, 190 + story.campaigns.Length * 48 + 14, 200, 42), "Back", big)) page = Page.Main;
            }
            else if (page == Page.FreeRoam)
            {
                var cat = CharacterCatalog.Instance; scroll = GUI.BeginScrollView(new Rect(50, 210, 470, 600), scroll, new Rect(0, 0, 440, ((cat ? cat.characters.Count : 0) + CustomCharacters.All.Count) * 44));
                int row = 0; if (cat) foreach (var c in cat.characters) { if (!c.playable || c.prefab == null || Canon.GodTier(c.id)) continue; GUI.color = Factions.Colour(c.faction); if (GUI.Button(new Rect(0, row * 44, 440, 40), $"{c.displayName}   ·   {Factions.Name(c.faction)}", big)) Launch(c.id, null); row++; }
                GUI.color = Color.white;
                foreach (var profile in CustomCharacters.All)
                {
                    var custom = profile == null || !cat ? null : cat.Get(profile.id);
                    if (custom == null) continue;
                    if (GUI.Button(new Rect(0, row * 44, 440, 40), custom.displayName, big)) Launch(custom.id, null);
                    row++;
                }
                GUI.EndScrollView();
                if (GUI.Button(new Rect(50, 830, 200, 44), "Back", big)) page = Page.Main;
            }
            else if (page == Page.Load)
            {
                for (int s = 0; s <= 3; s++)
                {
                    var d = GameState.Read(s); string label = d == null ? $"{(s == 0 ? "Autosave" : "Slot " + s)}  ·  empty" : $"{(s == 0 ? "Autosave" : "Slot " + s)}  ·  {d.character}  ·  {(d.campaign ?? "free roam")}  ·  ${d.cash}  ·  {d.savedAt}";
                    GUI.enabled = d != null; if (GUI.Button(new Rect(50, 220 + s * 60, 680, 50), label, big)) GameState.Load(s); GUI.enabled = true;
                }
                if (GUI.Button(new Rect(50, 480, 200, 44), "Back", big)) page = Page.Main;
            }
        }
    }
}

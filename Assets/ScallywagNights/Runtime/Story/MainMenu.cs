// Title menu and campaign, character and save selection.
using UnityEngine;
using UnityEngine.InputSystem;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.Story
{
    public class MainMenu : MonoBehaviour
    {
        public static bool Open { get; private set; }
        const string OpeningScene = "brothers_who_saved_miami";   // chains into kings_of_brickell
        public static MainMenu Instance { get; private set; }
        enum Page { Main, NewGame, Settings, Campaigns, FreeRoam, Load, Creator }
        readonly NeonMenu neon = new();
        CharacterCreator creator;
        bool opening;
        internal void OpenCreator()
        {
            Show();
            creator ??= gameObject.AddComponent<CharacterCreator>();
            creator.Begin();
            page = Page.Creator;
        }

        Page page; Vector2 scroll; int pick;
        GUIStyle title, big, body, small; Texture2D white;

        void Awake() { Instance = this; }

        void Start()
        {
            if (Session.Started) return;
            Show();
        }

        System.Collections.IEnumerator PlayOpening()
        {
            if (opening) yield break;
            opening = true;
            var gb = GameBootstrap.Instance; while (gb.City == null || !gb.City.InitialAreaReady) yield return null;
            yield return new WaitForSeconds(1.5f);
            Open = false; PlayerPrefs.SetInt("seenOpening", 1); PlayerPrefs.Save(); Cinematics.Instance.Play(OpeningScene, () => { opening = false; Show(); });
        }

        public void Show()
        {
            Open = true; page = Page.Main; var pc = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null; if (pc) { pc.InputLocked = true; pc.LookLocked = true; }
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void Update()
        {
            if (!Open || Cinematics.Playing) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (page == Page.Settings || page == Page.Load) page = Page.Main;
            else if (page == Page.NewGame) page = Page.Main;
            else if (page == Page.Campaigns || page == Page.FreeRoam) page = Page.NewGame;
        }

        public static void Launch(string character, string campaign)
        {
            if (Canon.GodTier(character)) { Debug.LogWarning($"[canon] {character} is God Tier and can't be played"); return; }
            var cc = Canon.Character(character); if ((cc != null ? !cc.playable : CharacterCatalog.Instance?.Get(character)?.playable != true)) { Debug.LogWarning($"[canon] no playable character '{character}'"); return; }   // Bully, Papo, Omar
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
                creator.Draw(() => { creator.Close(); page = Page.NewGame; });
                return;
            }
            if (page is Page.Main or Page.NewGame or Page.Settings)
            {
                neon.Draw();
                if (page == Page.Main)
                {
                    int latest = GameState.Latest();
                    if (neon.Button(0,"NEW GAME",primary:latest < 0)) { page = Page.NewGame; Sfx.Ui(); }
                    if (neon.Button(1,"CONTINUE",latest >= 0,primary:latest >= 0)) GameState.Load(latest);
                    if (neon.Button(2,"SETTINGS")) { page = Page.Settings; Sfx.Ui(); }
                    if (neon.Button(3,"QUIT",danger:true)) { GameState.SaveSettings(); Application.Quit(); }
                    if (NeonMenu.Link(new Rect(106,785,442,27),"LOAD A SAVE")) page = Page.Load;
                }
                else if (page == Page.NewGame)
                {
                    if (neon.Button(0,"STORY CAMPAIGNS",primary:true)) { page = Page.Campaigns; pick = 0; }
                    if (neon.Button(1,"FREE ROAM")) page = Page.FreeRoam;
                    if (neon.Button(2,"CHARACTER CREATOR")) OpenCreator();
                    if (neon.Button(3,"WATCH THE OPENING")) StartCoroutine(PlayOpening());
                    if (NeonMenu.Link(new Rect(106,785,442,27),"BACK")) page = Page.Main;
                }
                else
                {
                    NeonMenu.Title("SETTINGS");
                    NeonMenu.Settings();
                    if (NeonMenu.Link(new Rect(106,785,442,27),"BACK")) page = Page.Main;
                }
                return;
            }
            GUI.color = new Color(0, 0, 0, 0.75f); GUI.DrawTexture(new Rect(0, 0, 560, H), white); GUI.color = Color.white;
            GUI.Label(new Rect(50, 60, 900, 80), "SCALLYWAG NIGHTS", title);
            GUI.Label(new Rect(54, 138, 600, 30), "MIAMI 2099", new GUIStyle(small) { fontSize = 20 });
            var story = StoryFile.Load();
            if (page == Page.Campaigns && story.campaigns != null)
            {
                for (int i = 0; i < story.campaigns.Length; i++) { var c = story.campaigns[i]; GUI.color = i == pick ? new Color(1f, 0.85f, 0.3f) : Color.white; if (GUI.Button(new Rect(50, 190 + i * 48, 440, 42), c.title, big)) { pick = i; Sfx.Ui(); } }
                GUI.color = Color.white; var sel = story.campaigns[pick];
                var panel = new Rect(600, 210, Mathf.Min(760, W - 640), 470); GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(panel, white); GUI.color = Color.white;
                var e = CharacterCatalog.Instance ? CharacterCatalog.Instance.Get(sel.lead) : null;
                GUI.Label(new Rect(panel.x + 24, panel.y + 18, panel.width - 48, 40), $"<size=30><b>{sel.title}</b></size>", body);
                GUI.Label(new Rect(panel.x + 24, panel.y + 62, panel.width - 48, 30), $"<color=#ffd740>{sel.tagline}</color>", body);
                GUI.Label(new Rect(panel.x + 24, panel.y + 100, panel.width - 48, 260), sel.bio, body);
                var characterClass = CharacterClasses.Assign(sel.lead, e?.faction ?? Canon.Character(sel.lead)?.faction);
                GUI.Label(new Rect(panel.x + 24, panel.y + 341, panel.width - 48, 25),
                    CharacterClasses.Display(characterClass), small);
                GUI.Label(new Rect(panel.x + 24, panel.y + 370, panel.width - 48, 30), $"Playing as {(e != null ? e.displayName : sel.lead)}  ·  {sel.missions.Length} mission(s) written so far" + (sel.noDeath ? "  ·  NO-DEATH RUN" : ""), small);
                GUI.enabled = e != null && e.prefab != null;
                if (GUI.Button(new Rect(panel.x + 24, panel.yMax - 60, 260, 46), "Start this story", big)) Launch(sel.lead, sel.id);
                GUI.enabled = true;
                if (GUI.Button(new Rect(50, 190 + story.campaigns.Length * 48 + 14, 200, 42), "Back", big)) page = Page.NewGame;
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
                if (GUI.Button(new Rect(50, 830, 200, 44), "Back", big)) page = Page.NewGame;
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

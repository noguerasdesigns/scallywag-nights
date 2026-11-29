// Title menu and arena setup. Scallywag Nights is an arena shooter: pick Brickell or Downtown, 1v1, 2v2 or 4v4, then
// a side (a whole faction, or free agents) and the character you play, the opposition, and the bots' skill.
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using ScallywagNights.Arena;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.Story
{
    public class MainMenu : MonoBehaviour
    {
        public static bool Open { get; private set; }
        public static MainMenu Instance { get; private set; }
        enum Page { Main, Setup, Settings, Creator }
        readonly NeonMenu neon = new();
        CharacterCreator creator;
        Page page; Vector2 scroll, scrollAway;
        string opposition = "random";   // "random", a faction id, or "free"
        GUIStyle chip, head, body, small; static readonly Color Cyan = new(.02f, .92f, 1), Ink = new(.0014f, .0032f, .006f);

        internal void OpenCreator()
        {
            Show();
            creator ??= gameObject.AddComponent<CharacterCreator>();
            creator.Begin();
            page = Page.Creator;
        }

        void Awake() { Instance = this; }
        void Start() { if (Session.Started) { Open = false; return; } Show(); }   // Open is static: never carry it into a match

        public void Show()
        {
            Open = true; page = Page.Main; var pc = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null; if (pc) { pc.InputLocked = true; pc.LookLocked = true; }
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (string.IsNullOrEmpty(ArenaSetup.Home.character)) PickSide(ArenaSetup.Home.faction ?? Factions.Scallywags);
        }

        void Update()
        {
            if (!Open) return;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true && page != Page.Creator) page = Page.Main;
        }

        // Play as a specific character (the character creator's "Play"): free agents, straight to the arena setup.
        public static void Launch(string character, string unused)
        {
            ArenaSetup.Home = new TeamPick { faction = null, character = character };
            if (Instance) { Instance.Show(); Instance.page = Page.Setup; }
        }

        public static void StartMatch()
        {
            var home = ArenaSetup.Home; if (string.IsNullOrEmpty(home.character)) return;
            if (Instance && Instance.opposition != null)
            {
                var o = Instance.opposition;
                if (o == "free") ArenaSetup.Away = new TeamPick { faction = null };
                else if (o == "random")
                {
                    var choices = ArenaSetup.TeamFactions.Where(f => f != home.faction && ArenaSetup.Roster(f, false).Count > 0).ToArray();
                    ArenaSetup.Away = choices.Length > 0 ? new TeamPick { faction = choices[Random.Range(0, choices.Length)] } : new TeamPick();
                }
                else ArenaSetup.Away = new TeamPick { faction = o, character = ArenaSetup.Away.faction == o ? ArenaSetup.Away.character : null };
            }
            PlayerPrefs.SetString("playAs", home.character); PlayerPrefs.Save();
            ArenaSetup.Pending = true; OpenRoam.Pending = false; Session.Started = true; Session.Pending = null; Open = false; Time.timeScale = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }

        public static void BackToMenu() { Session.Started = false; ArenaSetup.Pending = false; OpenRoam.Pending = false; ShootingRange.Pending = false; Time.timeScale = 1; UnityEngine.SceneManagement.SceneManager.LoadScene(0); }

        static void PickSide(string faction)
        {
            var roster = faction == null ? ArenaSetup.AllPickable() : ArenaSetup.Roster(faction, true);
            var keep = ArenaSetup.Home.character != null && roster.Any(c => c.id == ArenaSetup.Home.character) ? ArenaSetup.Home.character : roster.FirstOrDefault()?.id;
            ArenaSetup.Home = new TeamPick { faction = faction, character = keep };
        }

        void OnGUI()
        {
            if (!Open) return;
            if (page == Page.Creator) { creator.Draw(() => { creator.Close(); page = Page.Main; }); return; }
            neon.Draw();
            if (page == Page.Main)
            {
                if (neon.Button(0, "PLAY ARENA", primary: true)) { page = Page.Setup; Sfx.Ui(); }
                if (neon.Button(1, "OPEN ROAM")) { Sfx.Ui(); OpenRoam.Launch(ArenaSetup.Home.character ?? PlayerPrefs.GetString("playAs", "coco")); }
                if (neon.Button(2, "SHOOTING RANGE")) { Sfx.Ui(); ShootingRange.Launch(ArenaSetup.Home.character ?? PlayerPrefs.GetString("playAs", "coco")); }
                if (neon.Button(3, "CHARACTER CREATOR")) OpenCreator();
                if (neon.Button(4, "SETTINGS")) { page = Page.Settings; Sfx.Ui(); }
                if (neon.Button(5, "QUIT", danger: true)) { GameState.SaveSettings(); Application.Quit(); }
                return;
            }
            if (page == Page.Settings)
            {
                NeonMenu.Title("SETTINGS"); NeonMenu.Settings();
                if (NeonMenu.Link(new Rect(106, 785, 442, 27), "BACK")) page = Page.Main;
                return;
            }
            Setup();
        }

        // ---------- arena setup (in the 1672 × 941 artwork space) ----------
        void Styles()
        {
            if (chip != null) return;
            chip = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip };
            head = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold }; head.normal.textColor = Cyan;
            body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, richText = true }; body.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true }; small.normal.textColor = new Color(.7f, .85f, .95f);
        }

        bool Chip(Rect r, string label, bool on, Color? accent = null, bool enabled = true)
        {
            var c = accent ?? Cyan; bool hover = enabled && r.Contains(Event.current.mousePosition);
            NeonMenu.Fill(r, on ? new Color(c.r * .35f, c.g * .35f, c.b * .35f, .95f) : hover ? new Color(.05f, .12f, .15f, .95f) : new Color(.01f, .03f, .05f, .9f));
            NeonMenu.Fill(new Rect(r.x, r.yMax - 2, r.width, 2), on ? c : new Color(c.r, c.g, c.b, hover ? .7f : .25f));
            chip.normal.textColor = !enabled ? new Color(.35f, .45f, .5f) : on || hover ? Color.white : new Color(.75f, .88f, .95f);
            GUI.Label(r, label, chip);
            bool was = GUI.enabled; GUI.enabled = was && enabled; bool pressed = GUI.Button(r, GUIContent.none, GUIStyle.none); GUI.enabled = was;
            if (pressed) Sfx.Ui(1100);
            return pressed;
        }

        void Row(float y, string label) => GUI.Label(new Rect(92, y, 200, 24), label, head);

        void Setup()
        {
            Styles();
            NeonMenu.Fill(new Rect(60, 70, 1552, 820), new Color(Ink.r, Ink.g, Ink.b, .93f));
            GUI.Label(new Rect(90, 84, 900, 40), "<size=30><b>ARENA</b></size>   <color=#7fe9ff>bots now · online play later</color>", body);
            float x = 240, y = 140;

            Row(y, "ARENA");
            for (int i = 0; i < ArenaSetup.Sites.Length; i++) if (Chip(new Rect(x + i * 170, y - 4, 160, 32), ArenaSetup.Sites[i].name.ToUpper(), ArenaSetup.Site == ArenaSetup.Sites[i])) ArenaSetup.Site = ArenaSetup.Sites[i];
            GUI.Label(new Rect(x + 350, y, 560, 24), ArenaSetup.Site.blurb, small);
            y += 46; Row(y, "MODE");
            if (Chip(new Rect(x, y - 4, 160, 32), "TERRITORY", ArenaSetup.Mode == ArenaMode.Territory)) ArenaSetup.Mode = ArenaMode.Territory;
            if (Chip(new Rect(x + 170, y - 4, 200, 32), "TEAM DEATHMATCH", ArenaSetup.Mode == ArenaMode.TeamDeathmatch)) ArenaSetup.Mode = ArenaMode.TeamDeathmatch;
            y += 46; Row(y, "FORMAT");
            var formats = new[] { ArenaFormat.OneVsOne, ArenaFormat.TwoVsTwo, ArenaFormat.FourVsFour }; var fl = new[] { "1 v 1", "2 v 2", "4 v 4" };
            for (int i = 0; i < 3; i++) if (Chip(new Rect(x + i * 120, y - 4, 110, 32), fl[i], ArenaSetup.Format == formats[i])) ArenaSetup.Format = formats[i];
            GUI.Label(new Rect(x + 380, y, 620, 24), ArenaSetup.Mode == ArenaMode.Territory
                ? $"{ArenaSetup.FlagCount} random flags · first to {ArenaSetup.HoldTarget / 60:0}:00 of control · more flags, faster clock"
                : $"Team deathmatch · first to {ArenaSetup.ScoreLimit} · {ArenaSetup.TimeLimit / 60:0} min", small);

            y += 46; Row(y, "YOUR SIDE");
            var sides = ArenaSetup.TeamFactions.Where(f => ArenaSetup.Roster(f, true).Count > 0).ToList();
            float cx = x; int col = 0;
            foreach (var f in sides)
            {
                if (Chip(new Rect(cx, y - 4, 132, 32), ArenaSetup.FactionName(f).ToUpper(), ArenaSetup.Home.faction == f, Factions.Colour(f))) PickSide(f);
                cx += 138; if (++col == 5) { col = 0; cx = x; y += 38; }
            }
            if (Chip(new Rect(cx, y - 4, 132, 32), "FREE AGENTS", ArenaSetup.Home.Mixed)) PickSide(null);
            GUI.Label(new Rect(92, y + 34, 900, 22), ArenaSetup.Home.Mixed ? "Free agents: you pick anyone; your bot teammates come from any side." : $"Your team is drawn from the {ArenaSetup.FactionName(ArenaSetup.Home.faction)}.", small);

            y += 64; Row(y, "YOU PLAY AS");
            var roster = ArenaSetup.Home.Mixed ? ArenaSetup.AllPickable() : ArenaSetup.Roster(ArenaSetup.Home.faction, true);
            var listRect = new Rect(x, y - 4, 690, 150);
            NeonMenu.Fill(listRect, new Color(.01f, .03f, .05f, .8f));
            int per = 4; float cw = 168, ch = 34;
            scroll = GUI.BeginScrollView(listRect, scroll, new Rect(0, 0, listRect.width - 20, Mathf.CeilToInt(roster.Count / (float)per) * (ch + 4) + 4));
            for (int i = 0; i < roster.Count; i++)
            {
                var c = roster[i]; var r = new Rect(4 + (i % per) * (cw + 2), 4 + (i / per) * (ch + 4), cw - 4, ch);
                string name = c.displayName + (ArenaSetup.GodTier(c.id) ? " ★" : "");
                if (Chip(r, name, ArenaSetup.Home.character == c.id, Factions.Colour(c.faction))) ArenaSetup.Home.character = c.id;
            }
            GUI.EndScrollView();

            y += 166; Row(y, "OPPONENTS");
            cx = x; col = 0;
            if (Chip(new Rect(cx, y - 4, 132, 32), "RANDOM GANG", opposition == "random")) opposition = "random"; cx += 138; col++;
            foreach (var f in ArenaSetup.TeamFactions.Where(f => ArenaSetup.Roster(f, false).Count > 0))
            {
                if (Chip(new Rect(cx, y - 4, 132, 32), ArenaSetup.FactionName(f).ToUpper(), opposition == f, Factions.Colour(f))) { opposition = f; ArenaSetup.Away = new TeamPick { faction = f }; }
                cx += 138; if (++col == 5) { col = 0; cx = x; y += 38; }
            }
            if (Chip(new Rect(cx, y - 4, 132, 32), "FREE AGENTS", opposition == "free")) opposition = "free";
            if (opposition != "random" && opposition != "free")
            {   // optionally name the opposing lead (in a 1v1, the one you face)
                y += 44; Row(y, ArenaSetup.Format == ArenaFormat.OneVsOne ? "YOU FACE" : "THEIR LEAD");
                var theirs = ArenaSetup.Roster(opposition, false);
                if (Chip(new Rect(x, y - 4, 120, 30), "ANY", ArenaSetup.Away.character == null)) ArenaSetup.Away.character = null;
                var r2 = new Rect(x + 128, y - 6, 560, 40);
                scrollAway = GUI.BeginScrollView(r2, scrollAway, new Rect(0, 0, theirs.Count * 146 + 4, 30), true, false);
                for (int i = 0; i < theirs.Count; i++) if (Chip(new Rect(i * 146, 0, 140, 28), theirs[i].displayName, ArenaSetup.Away.character == theirs[i].id, Factions.Colour(opposition))) ArenaSetup.Away.character = theirs[i].id;
                GUI.EndScrollView();
            }

            y += 50; Row(y, "BOTS");
            var skills = new[] { BotSkill.Easy, BotSkill.Normal, BotSkill.Hard };
            for (int i = 0; i < 3; i++) if (Chip(new Rect(x + i * 120, y - 4, 110, 32), skills[i].ToString().ToUpper(), ArenaSetup.Skill == skills[i])) ArenaSetup.Skill = skills[i];
            Row(y + 44, "RULESET");
            if (Chip(new Rect(x, y + 40, 140, 32), "STANDARD", !ArenaSetup.Unrestricted)) { ArenaSetup.Unrestricted = false; PickSide(ArenaSetup.Home.faction); }
            if (Chip(new Rect(x + 146, y + 40, 200, 32), "UNRESTRICTED ★", ArenaSetup.Unrestricted, new Color(1f, .8f, .2f))) ArenaSetup.Unrestricted = true;
            GUI.Label(new Rect(x + 360, y + 44, 520, 40), "Unrestricted lets the God Tier (★ Bully, Papo, Bob) fight. Like Bobby, they cannot be killed.", small);

            // summary + start
            var me = CharacterCatalog.Instance?.Get(ArenaSetup.Home.character);
            var sum = new Rect(1000, 140, 580, 300); NeonMenu.Fill(sum, new Color(.01f, .03f, .05f, .85f));
            string theirSide = opposition == "random" ? "a random gang" : opposition == "free" ? "free agents" : ArenaSetup.FactionName(opposition);
            GUI.Label(new Rect(sum.x + 20, sum.y + 16, sum.width - 40, 280),
                $"<size=26><b>{ArenaSetup.Site.name} · {ArenaSetup.ModeName} · {fl[System.Array.IndexOf(formats, ArenaSetup.Format)]}</b></size>\n\n" +
                $"You: <b>{(me != null ? me.displayName : "pick a character")}</b>" + (ArenaSetup.Home.Mixed ? " with free agents" : $" with the {ArenaSetup.FactionName(ArenaSetup.Home.faction)}") +
                $" as <b>{ArenaSetup.PlayerClass.name}</b>\nAgainst: <b>{theirSide}</b>\nBots: {ArenaSetup.Skill}   ·   {(ArenaSetup.Unrestricted ? "Unrestricted" : "Standard")} rules\n\n" +
                "<color=#9fdcf0>Tab scoreboard · M district map · H snitch · P pause.</color>", body);
            if (Chip(new Rect(1000, 470, 580, 64), "START MATCH", true, new Color(1f, .2f, .6f), me != null)) StartMatch();
            if (NeonMenu.Link(new Rect(1000, 560, 200, 27), "BACK")) page = Page.Main;

            // class: the loadout you spawn with
            GUI.Label(new Rect(1000, 610, 300, 24), "YOUR CLASS", head);
            for (int i = 0; i < ArenaSetup.Classes.Length; i++)
            {
                var c = ArenaSetup.Classes[i];
                if (Chip(new Rect(1000 + (i % 4) * 146, 642 + (i / 4) * 40, 140, 32), c.name.ToUpper(), ArenaSetup.PlayerClass == c)) ArenaSetup.PlayerClass = c;
            }
            GUI.Label(new Rect(1000, 730, 580, 44), ArenaSetup.PlayerClass.blurb, small);
            GUI.Label(new Rect(1000, 772, 580, 80), "Q gun ↔ blade · G or middle mouse throws a frag · 0 rocket launcher (if you carry one).\nWalk over a fallen fighter's gear to take their weapons, ammo and frags.", small);
        }
    }
}

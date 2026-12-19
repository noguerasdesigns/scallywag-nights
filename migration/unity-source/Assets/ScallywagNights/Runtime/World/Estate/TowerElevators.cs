// Scallywag Tower 1 elevators: a digital keypad at every landing (numeric entry 0-9, clear, confirm, a floor directory,
// current floor and access level), and floor streaming: only the floor the player rides to is built; the one left
// behind is unloaded. Floor 1 is the grand lobby, 2 its mezzanine, 3 Scallywag Tattoo Co., 4-49 the generated floors
// (ScallywagEstate.Floors.cs), 50 the VIP office.
// First pass: the ride is a short fade with a travel indicator and an arrival chime rather than a moving car.
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ScallywagNights.Game;
using ScallywagNights.Player;

namespace ScallywagNights.World
{
    internal sealed class TowerElevators : MonoBehaviour
    {
        internal static TowerElevators Instance;
        ScallywagEstate estate;
        int loadedFloor = -1, loadedTower = 0, tower = 1, rideTower = 1; Transform loaded;
        bool open, riding; string entry = ""; int dirSel = 1, rideTo, rideShown; float fade; string ownPrompt; Vector2 scroll;
        CursorLockMode prevLock; bool prevVisible;
        GUIStyle title, label, small, key, keyHot, line, lineSel; Texture2D panel, gold, dark, hot;

        void Awake() { Instance = this; estate = GetComponent<ScallywagEstate>(); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        internal static bool Allowed(int floor)
        {   // leadership floors need a Scallywag; everything else is open to residents
            if (floor < 46 || floor == 51) return true;
            var gb = GameBootstrap.Instance; var a = gb && gb.Player ? gb.Player.GetComponent<Actor>() : null;
            return a && a.faction == Factions.Scallywags;
        }

        int PlayerTower(Vector3 world) => estate && (world - estate.ShopWorld(Vector3.zero)).x > 30 ? 2 : 1;
        int PlayerFloor(Vector3 world)
        {
            if (!estate) return -1; var l = world - estate.ShopWorld(Vector3.zero);
            if (l.x > 30)
            {   // Tower 2
                for (int n = 1; n <= 49; n++) { float y = ScallywagEstate.FloorY(2, n); if (l.y > y - .5f && l.y < y + ScallywagEstate.FloorH - .5f) return n; }
                return l.y > 420 ? 50 : 1;
            }
            if (l.y < 5) return 1;
            if (ScallywagEstate.InShop(world)) return 3;
            if (l.y < 11) return 2;
            for (int n = 4; n <= 49; n++) { float y = ScallywagEstate.FloorY(n); if (l.y > y - .5f && l.y < y + ScallywagEstate.FloorH - .5f) return n; }
            return 50;
        }
        // where a landing's keypad is (podium-local): in front of the two elevator doors on floor 1 and on floors 4-49
        bool AtKeypad(Vector3 world, out int floor)
        {
            floor = PlayerFloor(world); var l = world - estate.ShopWorld(Vector3.zero); int t = PlayerTower(world);
            if (t == 2) { if (floor != 50 && (loadedTower != 2 || loadedFloor != floor)) return false; l.x -= ScallywagEstate.Tower2DX; }
            else { if (floor != 1 && (floor < 4 || floor > 50)) return false; if (floor >= 4 && floor <= 49 && (loadedFloor != floor || loadedTower != 1)) return false; }
            return l.x > 1.2f && l.x < 8.8f && l.z > 5.6f && l.z < 7.4f;
        }

        void Update()
        {
            if (ownPrompt != null && GameState.Prompt == ownPrompt) GameState.Prompt = ""; ownPrompt = null;
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player || !estate || !estate.ShopReady) return;
            var pc = gb.Player;
            // unload a generated floor the player has left by other means (Shift+J, the scenic lift, falling)
            if (loaded && !riding && (PlayerFloor(pc.transform.position) != loadedFloor || PlayerTower(pc.transform.position) != loadedTower)) Unload();
            if (open) { Keypad(pc); return; }
            if (riding || pc.InputLocked || pc.Frozen || !string.IsNullOrEmpty(GameState.Prompt) || SeatInteraction.IsSeated(pc)) return;
            if (AtKeypad(pc.transform.position, out int here))
            {
                ownPrompt = "E / Y · Elevator keypad"; GameState.Prompt = ownPrompt;
                if (GameInput.Interact.WasPressedThisFrame()) Open(pc, here);
            }
        }
        void Open(PlayerController pc, int here)
        {
            open = true; entry = ""; dirSel = here; tower = PlayerTower(pc.transform.position); pc.InputLocked = true; Sfx.Ui(800);
            prevLock = Cursor.lockState; prevVisible = Cursor.visible; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        void Close(PlayerController pc)
        {
            open = false; pc.InputLocked = false; Cursor.lockState = prevLock; Cursor.visible = prevVisible;
        }
        void Keypad(PlayerController pc)
        {
            var k = Keyboard.current; if (k == null) return;
            for (int d = 0; d <= 9; d++)
                if (k[Digits[d]].wasPressedThisFrame || k[Pad[d]].wasPressedThisFrame) Press(d.ToString());
            if (k.backspaceKey.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame) Press("CLR");
            if (k.upArrowKey.wasPressedThisFrame) { dirSel = Mathf.Max(1, dirSel - 1); entry = dirSel.ToString(); }
            if (k.downArrowKey.wasPressedThisFrame) { dirSel = Mathf.Min(Top, dirSel + 1); entry = dirSel.ToString(); }
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Press("GO");
            if (k.tabKey.wasPressedThisFrame) { tower = 3 - tower; entry = ""; Sfx.Ui(700); }
            if (k.escapeKey.wasPressedThisFrame) Close(pc);
        }
        static readonly Key[] Digits = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        static readonly Key[] Pad = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
        void Press(string b)
        {
            Sfx.Ui(b == "GO" ? 1100 : 900);
            if (b == "CLR") { entry = ""; return; }
            if (b == "GO")
            {
                if (!int.TryParse(entry, out int f) || f < 1 || f > Top) { entry = ""; return; }
                if (!Allowed(f)) { GameState.ShowBanner($"Floor {f} · Scallywag leadership only", 3); entry = ""; return; }
                var gb = GameBootstrap.Instance; Close(gb.Player); StartCoroutine(Ride(tower, f)); return;
            }
            if (entry.Length >= 2) entry = "";
            entry += b; if (int.TryParse(entry, out int sel) && sel >= 1 && sel <= Top) dirSel = sel;
        }

        // ---------------------------------------------------------------- the ride
        int Top => tower == 2 ? 51 : 50;   // Tower 2's 51 is the Skydeck
        string Name(int t, int f) => ScallywagEstate.TowerFloorName(t, f);
        IEnumerator Ride(int t, int to)
        {
            var gb = GameBootstrap.Instance; var pc = gb.Player; int from = PlayerFloor(pc.transform.position);
            if (to == from && t == PlayerTower(pc.transform.position)) yield break;
            riding = true; rideTo = to; rideShown = from; rideTower = t; pc.InputLocked = true;
            for (fade = 0; fade < 1; fade += Time.unscaledDeltaTime / .35f) yield return null; fade = 1;
            // build the destination while the doors are shut
            Transform next = null;
            if (to <= 49 && (t == 2 || to >= 4)) next = estate.BuildTowerFloor(t, to);
            float travel = Mathf.Clamp(.9f + Mathf.Abs(to - from) * .04f, 1f, 2.6f), t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < travel) { rideShown = Mathf.RoundToInt(Mathf.Lerp(from, to, (Time.unscaledTime - t0) / travel)); yield return null; }
            rideShown = to;
            Vector3 at; float yaw = 0;
            if (t == 2 && to == 51 && SkydeckVenue.Instance) { at = SkydeckVenue.Instance.SpawnSpot; yaw = SkydeckVenue.Instance.SpawnYaw; }
            else if (t == 2 && to <= 49) at = estate.FloorArrival(2, to);
            else if (to == 1) at = estate.ShopWorld(new Vector3(5, 1.25f, 7.4f));
            else if (to == 2) { at = estate.ShopWorld(new Vector3(-15.5f, 7.25f, 2.5f)); yaw = 90; }
            else if (to == 3) { at = estate.ShopSpawn; yaw = ScallywagEstate.ShopSpawnYaw; }
            else if (to == 50) at = estate.FloorArrival(t, 50);   // the sky lobby: walk across the bridge to the VIP office
            else at = estate.FloorArrival(to);
            if (PlayerVehicle.Driving) PlayerVehicle.Instance.ForceExit();
            pc.Teleport(at, yaw); pc.Yaw = yaw;
            if (loaded && loaded != next) Destroy(loaded.gameObject);
            loaded = next; loadedFloor = next ? to : -1; loadedTower = next ? t : 0;
            Sfx.Ui(1320); yield return new WaitForSecondsRealtime(.08f); Sfx.Ui(990);   // the arrival chime
            GameState.ShowBanner($"Tower {t} · Floor {to} · {Name(t, to)}", 3);
            for (; fade > 0; fade -= Time.unscaledDeltaTime / .45f) yield return null; fade = 0;
            pc.InputLocked = false; riding = false;
        }
        void Unload() { if (loaded) Destroy(loaded.gameObject); loaded = null; loadedFloor = -1; loadedTower = 0; }
        internal string Go(int floor, int t = 1) { if (riding || floor < 1 || floor > (t == 2 ? 51 : 50)) return "busy or bad floor"; StartCoroutine(Ride(t, floor)); return $"riding to tower {t} floor {floor}"; }
        internal string Report() => $"loaded {loadedFloor} riding {riding} open {open}";

        // ---------------------------------------------------------------- the keypad and travel display
        static Texture2D Tex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }
        void Styles()
        {
            if (title != null) return;
            panel = Tex(new Color(.02f, .018f, .016f, .94f)); gold = Tex(new Color(.78f, .6f, .32f)); dark = Tex(new Color(.07f, .06f, .05f)); hot = Tex(new Color(.42f, .3f, .14f));
            var g = new Color(.92f, .76f, .45f);
            title = new GUIStyle { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft }; title.normal.textColor = g;
            label = new GUIStyle { fontSize = 15, alignment = TextAnchor.MiddleLeft }; label.normal.textColor = new Color(.9f, .86f, .78f);
            small = new GUIStyle(label) { fontSize = 12 }; small.normal.textColor = new Color(.7f, .64f, .55f);
            key = new GUIStyle { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; key.normal.background = dark; key.normal.textColor = g; key.hover.background = hot; key.hover.textColor = Color.white;
            keyHot = new GUIStyle(key); keyHot.normal.background = hot;
            line = new GUIStyle(small) { fontSize = 13, padding = new RectOffset(8, 4, 2, 2) }; line.hover.background = hot; line.hover.textColor = Color.white;
            lineSel = new GUIStyle(line); lineSel.normal.background = hot; lineSel.normal.textColor = Color.white;
        }
        void OnGUI()
        {
            if (fade > 0)
            {
                GUI.color = new Color(0, 0, 0, fade); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
                if (riding) { Styles(); var big = new GUIStyle(title) { fontSize = 64, alignment = TextAnchor.MiddleCenter }; GUI.Label(new Rect(0, Screen.height / 2 - 60, Screen.width, 80), (rideTo > rideShown ? "▲ " : rideTo < rideShown ? "▼ " : "") + rideShown, big); var sub = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter }; GUI.Label(new Rect(0, Screen.height / 2 + 20, Screen.width, 30), $"SCALLYWAG TOWER {rideTower}  ·  " + Name(rideTower, rideTo).ToUpper(), sub); }
            }
            if (!open) return;
            Styles();
            float w = 720, h = 470, x0 = (Screen.width - w) / 2, y0 = (Screen.height - h) / 2;
            GUI.DrawTexture(new Rect(x0 - 2, y0 - 2, w + 4, h + 4), gold); GUI.DrawTexture(new Rect(x0, y0, w, h), panel);
            var gb = GameBootstrap.Instance; int here = gb ? PlayerFloor(gb.Player.transform.position) : 1, hereT = gb ? PlayerTower(gb.Player.transform.position) : 1;
            GUI.Label(new Rect(x0 + 20, y0 + 12, 400, 30), $"SCALLYWAG TOWER {tower} · ELEVATOR", title);
            GUI.Label(new Rect(x0 + 20, y0 + 44, 330, 22), $"Current  tower {hereT} · floor {here}  ·  {Name(hereT, here)}", small);
            if (GUI.Button(new Rect(x0 + w - 190, y0 + 14, 170, 28), tower == 1 ? "TAB · Tower 2 ▸" : "◂ Tower 1 · TAB", key)) { tower = 3 - tower; entry = ""; }
            // the display
            int.TryParse(entry, out int sel);
            GUI.DrawTexture(new Rect(x0 + 20, y0 + 74, 300, 64), dark);
            var disp = new GUIStyle(title) { fontSize = 40, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(x0 + 20, y0 + 74, 300, 64), entry.Length > 0 ? entry : "--", disp);
            string selName = sel >= 1 && sel <= Top ? Name(tower, sel) : $"Enter a floor 1 - {Top}";
            GUI.Label(new Rect(x0 + 20, y0 + 140, 300, 22), selName, small);
            if (sel >= 1 && sel <= Top) GUI.Label(new Rect(x0 + 20, y0 + 158, 300, 22), Allowed(sel) ? "ACCESS GRANTED" : "LEADERSHIP ONLY", small);
            // the keys
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLR", "0", "GO" };
            for (int i = 0; i < 12; i++)
            {
                var r = new Rect(x0 + 20 + (i % 3) * 102, y0 + 188 + (i / 3) * 62, 96, 56);
                if (GUI.Button(r, keys[i], keys[i] == "GO" ? keyHot : key)) Press(keys[i]);
            }
            // the directory
            GUI.Label(new Rect(x0 + 350, y0 + 74, 340, 22), "DIRECTORY", small);
            var view = new Rect(x0 + 350, y0 + 96, 350, h - 140);
            scroll = GUI.BeginScrollView(view, scroll, new Rect(0, 0, 330, Top * 22));
            for (int f = Top; f >= 1; f--)
            {
                var r = new Rect(0, (Top - f) * 22, 330, 22);
                string name = (f == here && hereT == tower ? "• " : "  ") + (f == 51 ? "SD" : f.ToString().PadLeft(2)) + "   " + Name(tower, f) + (Allowed(f) ? "" : "  (leadership)");
                if (GUI.Button(r, name, f == dirSel ? lineSel : line)) { dirSel = f; entry = f.ToString(); Sfx.Ui(900); }
            }
            GUI.EndScrollView();
            GUI.Label(new Rect(x0 + 350, y0 + h - 38, 360, 22), "digits · ↑↓ directory · Tab tower · Enter go · Esc close", small);
        }
    }
}

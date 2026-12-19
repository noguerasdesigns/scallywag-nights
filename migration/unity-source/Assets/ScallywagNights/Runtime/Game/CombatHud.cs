// The first-person combat HUD (arena matches and the shooting range). Minimal and angular: translucent dark
// panels with a cut corner and a thin neon edge, condensed type, the centre of the screen kept clear.
//   centre     dynamic crosshair (dot + four lines opening with the real spread; or dot only), hit markers coloured
//              by damage type (white kinetic, gold headshot, orange blast, red blade, cyan when armour soaks it),
//              a subtle elimination confirm; hidden while aiming down sights.
//   sights     the optic's HUD when aimed: the 4x scope picture, the digital optic's reticle and rangefinder,
//              the Scallywag implant's target box with distance and vitals.
//   around     directional damage arcs pointing at whoever hit you; name tags and health/armour bars over
//              fighters you can actually see (never through walls).
//   corners    health + armour and class ability (bottom left); weapon, optic, ammo, frags (bottom right).
// (The match's own score bar, timer, district map and kill feed are drawn by ArenaMatch.)
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Player;

namespace ScallywagNights.Game
{
    public sealed class CombatHud : MonoBehaviour
    {
        public static CombatHud Instance { get; private set; }
        public static bool Draws => Instance && Instance.enabled && (Arena.ArenaMatch.Active || Arena.ShootingRange.Active || ForcePreview);
        public static bool ForcePreview;   // the First Person Combat Editor's HUD preview
        public static readonly Color Neon = new Color(0f, .92f, 1f), Hot = new Color(1f, .27f, .35f), Gold = new Color(1f, .78f, .38f);

        static Font condensed, numbers;
        Texture2D white, tri, scopeMask, arc, ring;
        GUIStyle sTiny, sSmall, sMid, sBig, sNum, sNumSmall;
        float hitAt = -9, killAt = -9, gap; Color hitColor = Color.white; string killName = ""; bool killHead;
        readonly List<(float at, Vector3 from, Color c)> incoming = new();

        void Awake() { Instance = this; CombatSettings.Load(); }
        void OnEnable() { Actor.Damaged += OnDamaged; }
        void OnDisable() { Actor.Damaged -= OnDamaged; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        static Color KindColour(Actor.DamageEvent e) => e.kind switch
        {
            Actor.DamageKind.Headshot => Gold, Actor.DamageKind.Blast => new Color(1f, .58f, .2f), Actor.DamageKind.Blade => Hot,
            _ => e.armorAbsorbed > 0 ? new Color(.4f, .95f, 1f) : Color.white
        };

        readonly Dictionary<Actor, float> lastHit = new();
        void OnDamaged(Actor.DamageEvent e)
        {
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player) return; var me = gb.Player.GetComponent<Actor>();
            if (e.from == me && e.victim != me)
            {
                lastHit[e.victim] = Time.time;
                hitAt = Time.time; hitColor = KindColour(e);
                if (e.fatal) { killAt = Time.time; killHead = e.kind == Actor.DamageKind.Headshot; killName = Arena.ArenaMatch.Instance ? NameOf(e.victim) : e.victim.name; Sfx.Ui(killHead ? 1480 : 1200); }
                else Sfx.Ui(e.kind == Actor.DamageKind.Headshot ? 1650 : 2100);
            }
            else if (e.victim == me && e.from != null && e.from != me) incoming.Add((Time.time, e.from.transform.position, KindColour(e)));
        }
        static string NameOf(Actor a)
        {
            var m = Arena.ArenaMatch.Instance; if (m) foreach (var s in m.Slots) if (s.actor == a) return s.Name;
            return a.name;
        }

        // ---------- drawing kit ----------
        void Kit()
        {
            if (white) return;
            white = Texture2D.whiteTexture;
            tri = Shape(32, (x, y) => x + y < 1 ? 1 : 0);   // lower-left half: the cut corner
            ring = Shape(128, (x, y) => { float r = Mathf.Sqrt((x - .5f) * (x - .5f) + (y - .5f) * (y - .5f)) * 2; return Mathf.Clamp01(1 - Mathf.Abs(r - .9f) * 30); });
            arc = Shape(128, (x, y) => { float dx = x - .5f, dy = y - .5f, r = Mathf.Sqrt(dx * dx + dy * dy) * 2, ang = Mathf.Abs(Mathf.Atan2(dx, dy)); return r > .82f && r < .96f && ang < .45f ? (1 - ang / .45f) : 0; });
            scopeMask = Shape(512, (x, y) => { float r = Mathf.Sqrt((x - .5f) * (x - .5f) + (y - .5f) * (y - .5f)) * 2; return Mathf.Clamp01((r - .93f) * 40); });
            // only ask for fonts this machine has: a missing name logs a warning on every launch
            var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
            Font Os(int size, params string[] names) { foreach (var n in names) if (installed.Contains(n)) return Font.CreateDynamicFontFromOSFont(n, size); return null; }
            try { condensed = Os(16, "Avenir Next Condensed", "Helvetica Neue", "Arial Narrow", "Arial"); numbers = Os(32, "DIN Condensed", "DIN Alternate", "Avenir Next Condensed", "Arial Narrow", "Arial"); } catch { }
            GUIStyle S(Font f, int size, FontStyle st = FontStyle.Normal, TextAnchor an = TextAnchor.MiddleLeft) { var s = new GUIStyle(GUI.skin.label) { font = f, fontSize = size, fontStyle = st, alignment = an, clipping = TextClipping.Overflow }; s.normal.textColor = Color.white; return s; }
            sTiny = S(condensed, 11); sSmall = S(condensed, 14); sMid = S(condensed, 18, FontStyle.Bold); sBig = S(condensed, 24, FontStyle.Bold);
            sNum = S(numbers, 44, FontStyle.Normal, TextAnchor.LowerRight); sNumSmall = S(numbers, 22, FontStyle.Normal, TextAnchor.LowerLeft);
        }
        public static GUIStyle Style(int size, bool bold = false, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            Instance?.Kit(); var s = new GUIStyle(GUI.skin.label) { font = condensed, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = anchor, clipping = TextClipping.Overflow };
            s.normal.textColor = Color.white; return s;
        }
        static Texture2D Shape(int n, System.Func<float, float, float> a)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = new Color(1, 1, 1, a((x + .5f) / n, (y + .5f) / n)); t.SetPixels(px); t.Apply(); return t;
        }
        void Fill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, white); GUI.color = Color.white; }
        // A translucent panel with the top-right corner cut at 45° and a neon line along part of its top edge.
        public void Panel(Rect r, Color accent, float cut = 12)
        {
            Kit(); var bg = new Color(.02f, .03f, .05f, .62f);
            Fill(new Rect(r.x, r.y + cut, r.width, r.height - cut), bg); Fill(new Rect(r.x, r.y, r.width - cut, cut), bg);
            GUI.color = bg; GUI.DrawTexture(new Rect(r.xMax - cut, r.y, cut, cut), tri, ScaleMode.StretchToFill); GUI.color = Color.white;   // the cut corner's lower-left half
            Fill(new Rect(r.x, r.y, (r.width - cut) * .42f, 2), accent); Fill(new Rect(r.x, r.y, 2, r.height * .45f), accent * new Color(1, 1, 1, .7f));
            Fill(new Rect(r.xMax - 26, r.yMax - 2, 20, 1), accent * new Color(1, 1, 1, .5f));
        }
        void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            var d = b - a; float len = d.magnitude; if (len < .01f) return; var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a * Screen.height / 900f);
            Fill(new Rect(a.x, a.y - w / 2, len, w), c); GUI.matrix = m;
        }

        // ---------- the frame ----------
        void OnGUI()
        {
            if (!Draws) return;
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player) return;
            Kit();
            var pc = gb.Player; var me = pc.GetComponent<Actor>(); var wp = pc.GetComponent<PlayerWeapons>(); var cam = Camera.main;
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 900;
            bool blocked = Arena.ArenaMatch.Blocking || Cursor.lockState != CursorLockMode.Locked && !ForcePreview;
            if (!blocked && cam && me && !me.dead)
            {
                Tags(cam, me, W, H);
                Sights(cam, wp, me, W, H);
                Crosshair(pc, wp, cam, W, H);
                Incoming(cam, W, H);
            }
            if (me && wp) { Vitals(me, W, H); Weapon(wp, W, H); }
        }

        void Crosshair(PlayerController pc, PlayerWeapons wp, Camera cam, float W, float H)
        {
            var c = new Vector2(W / 2, H / 2); var tint = CombatSettings.CrosshairTint;
            bool fp = PlayerCamera.Instance && PlayerCamera.Instance.FirstPerson;
            float ads = fp && pc.Aiming ? FirstPersonWeapon.AimBlend : 0;
            float vis = Mathf.Clamp01(1 - ads * 2.4f);   // fades out as the sights come up
            if (wp && wp.Current > 0 && !wp.Def.melee && vis > 0 && CombatSettings.Crosshair != CombatSettings.CrosshairStyle.Off)
            {
                // gap = the real cone at this FOV, in GUI pixels
                float half = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad); float px = wp.SpreadNow / half * (H / 2);
                gap = Mathf.Lerp(gap, CombatSettings.CrosshairGap + px, 1 - Mathf.Exp(-18 * Time.deltaTime));
                float t = CombatSettings.CrosshairThickness, len = CombatSettings.CrosshairSize; var col = tint; col.a *= vis;
                var shadow = new Color(0, 0, 0, col.a * .55f);
                if (CombatSettings.Crosshair == CombatSettings.CrosshairStyle.Lines)
                    foreach (var d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                    {
                        var a = c + d * gap; var r = d.x != 0 ? new Rect(Mathf.Min(a.x, a.x + d.x * len), a.y - t / 2, len, t) : new Rect(a.x - t / 2, Mathf.Min(a.y, a.y + d.y * len), t, len);
                        Fill(new Rect(r.x - .8f, r.y - .8f, r.width + 1.6f, r.height + 1.6f), shadow); Fill(r, col);
                    }
                Fill(new Rect(c.x - t * .9f - .8f, c.y - t * .9f - .8f, t * 1.8f + 1.6f, t * 1.8f + 1.6f), shadow); Fill(new Rect(c.x - t * .9f, c.y - t * .9f, t * 1.8f, t * 1.8f), col);
            }
            else if (wp && (wp.Current == 0 || wp.Def.melee)) Fill(new Rect(c.x - 1.5f, c.y - 1.5f, 3, 3), new Color(1, 1, 1, .5f));
            // hit marker: four short diagonals; an elimination is bigger, held longer, and named underneath
            float hk = 1 - (Time.time - hitAt) / .22f, kk = 1 - (Time.time - killAt) / .65f;
            if (kk > 0 || hk > 0)
            {
                bool kill = kk > 0; float s = kill ? 11 : 7, g = kill ? 6 : 5, alpha = kill ? kk : hk; var col = kill ? (killHead ? Gold : Hot) : hitColor; col.a = Mathf.Clamp01(alpha * 1.4f);
                foreach (var d in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
                {
                    var n = d.normalized; Line(c + n * (g + 1), c + n * (g + s + 1), 3.2f, new Color(0, 0, 0, col.a * .5f)); Line(c + n * g, c + n * (g + s), kill ? 2.2f : 1.6f, col);
                }
            }
            if (Time.time - killAt < 1.6f)
            {
                float a2 = Mathf.Clamp01(1.6f - (Time.time - killAt)); GUI.color = new Color(1, 1, 1, a2 * .85f);
                GUI.Label(new Rect(c.x - 200, c.y + 34, 400, 20), (killHead ? "HEADSHOT · " : "ELIMINATED · ") + killName.ToUpper(), Style(13, true, TextAnchor.MiddleCenter)); GUI.color = Color.white;
            }
        }

        // Arcs round the centre pointing toward whoever hurt you (relative to where you look), fading over 1.6 s.
        void Incoming(Camera cam, float W, float H)
        {
            incoming.RemoveAll(x => Time.time - x.at > 1.6f);
            var c = new Vector2(W / 2, H / 2); var me = GameBootstrap.Instance.Player.transform.position;
            foreach (var (at, from, col) in incoming)
            {
                var d = from - me; float ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - cam.transform.eulerAngles.y;
                float a = 1 - (Time.time - at) / 1.6f; var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang, c * (Screen.height / 900f));
                GUI.color = new Color(col.r, col.g * .4f + .1f, col.b * .4f + .1f, a * .85f); GUI.DrawTexture(new Rect(c.x - 150, c.y - 150, 300, 300), arc); GUI.color = Color.white; GUI.matrix = m;
            }
        }

        // Name tags (and health/armour bars for enemies) over fighters in plain view.
        void Tags(Camera cam, Actor me, float W, float H)
        {
            if (!CombatSettings.NameTags) return;
            var m = Arena.ArenaMatch.Instance; float k = Screen.height / 900f;
            IEnumerable<(Actor a, string name, int team)> who()
            {
                if (m) foreach (var s in m.Slots) if (s.actor && s.actor != me && !s.actor.dead && s.respawnAt < 0) yield return (s.actor, s.Name, s.team);
                if (Arena.ShootingRange.Instance) foreach (var t in Arena.ShootingRange.Instance.Targets) if (t && !t.dead) yield return (t, "TARGET", 1);
            }
            int myTeam = m ? m.TeamOf(me) : 0; int drawn = 0;
            foreach (var (a, name, team) in who())
            {
                if (drawn > 14) break;
                var head = a.Chest + Vector3.up * .75f; var d = head - cam.transform.position; float dist = d.magnitude; if (dist > 90) continue;
                var sp = cam.WorldToScreenPoint(head); if (sp.z < 0) continue;
                // in view only: anything solid between the eye and the head hides the tag
                if (Physics.Linecast(cam.transform.position, head, out var hit, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Actor>() != a) continue;
                drawn++;
                var q = new Vector2(sp.x / k, H - sp.y / k); bool friend = team == myTeam;
                // enemies are tagged only while the crosshair is near them or just after you hit them: a quiet screen
                if (!friend && (q - new Vector2(W / 2, H / 2)).magnitude > 70 && !(lastHit.TryGetValue(a, out var ht) && Time.time - ht < 3)) continue;
                var col = friend ? Neon : Hot; float alpha = Mathf.Clamp01(1.3f - dist / 90);
                if (friend) { GUI.color = new Color(col.r, col.g, col.b, alpha); GUI.Label(new Rect(q.x - 80, q.y - 26, 160, 16), "▼ " + name, Style(12, true, TextAnchor.MiddleCenter)); GUI.color = Color.white; continue; }
                GUI.color = new Color(col.r, col.g, col.b, alpha); GUI.Label(new Rect(q.x - 80, q.y - 32, 160, 16), name.ToUpper(), Style(12, true, TextAnchor.MiddleCenter)); GUI.color = Color.white;
                if (CombatSettings.EnemyHealthBars)
                {
                    float w = 56; Fill(new Rect(q.x - w / 2 - 1, q.y - 15, w + 2, 6), new Color(0, 0, 0, .55f * alpha));
                    Fill(new Rect(q.x - w / 2, q.y - 14, w * Mathf.Clamp01(a.health / a.maxHealth), 3), new Color(Hot.r, Hot.g, Hot.b, alpha));
                    if (a.maxArmor > 0) Fill(new Rect(q.x - w / 2, q.y - 10.5f, w * Mathf.Clamp01(a.armor / a.maxArmor), 1.5f), new Color(.4f, .95f, 1f, alpha));
                }
            }
        }

        // The optic's own HUD at full aim.
        void Sights(Camera cam, PlayerWeapons wp, Actor me, float W, float H)
        {
            if (!(PlayerCamera.Instance && PlayerCamera.Instance.FirstPerson) || !wp || wp.Current == 0 || wp.Def.melee || !FirstPersonWeapon.Showing && !FirstPersonWeapon.ScopeView) return;
            float a = FirstPersonWeapon.AimBlend; if (a < .6f) return;
            var c = new Vector2(W / 2, H / 2); var ray = cam.ViewportPointToRay(new Vector3(.5f, .5f));
            bool got = Physics.Raycast(ray, out var hit, 600, PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
            var target = got ? hit.collider.GetComponentInParent<Actor>() : null; float range = got ? hit.distance : -1;
            switch (FirstPersonWeapon.ActiveOptic)
            {
                case OpticType.Magnified when FirstPersonWeapon.ScopeView:
                {   // the scope picture: black round the glass, fine crosshair with mil dots, a heavier post outside
                    float r = H * .47f; var rr = new Rect(c.x - r, c.y - r, r * 2, r * 2);
                    Fill(new Rect(0, 0, rr.x + 1, H), Color.black); Fill(new Rect(rr.xMax - 1, 0, W - rr.xMax + 1, H), Color.black);
                    Fill(new Rect(0, 0, W, rr.y + 1), Color.black); Fill(new Rect(0, rr.yMax - 1, W, H - rr.yMax + 1), Color.black);
                    GUI.color = Color.black; GUI.DrawTexture(rr, scopeMask); GUI.color = Color.white;
                    var ink = new Color(0, 0, 0, .9f);
                    Fill(new Rect(rr.x, c.y - .6f, r * 2, 1.2f), ink); Fill(new Rect(c.x - .6f, rr.y, 1.2f, r * 2), ink);
                    Fill(new Rect(rr.x, c.y - 2, r * .55f, 4), ink); Fill(new Rect(rr.xMax - r * .55f, c.y - 2, r * .55f, 4), ink); Fill(new Rect(c.x - 2, rr.yMax - r * .55f, 4, r * .55f), ink);
                    for (int i = 1; i <= 5; i++) foreach (var s in new[] { -1, 1 }) { Fill(new Rect(c.x + s * i * r * .08f - 1.5f, c.y - 1.5f, 3, 3), ink); Fill(new Rect(c.x - 1.5f, c.y + s * i * r * .08f - 1.5f, 3, 3), ink); }
                    Fill(new Rect(c.x - 1.6f, c.y - 1.6f, 3.2f, 3.2f), new Color(1f, .2f, .1f, .95f));
                    if (range > 0) { GUI.color = new Color(1, 1, 1, .7f); GUI.Label(new Rect(c.x + r * .55f, c.y + 8, 120, 18), $"{range:0} m", Style(13)); GUI.color = Color.white; }
                    break;
                }
                case OpticType.Digital:
                {   // a green digital reticle and rangefinder on the optic's screen
                    var g = new Color(.35f, 1f, .6f, Mathf.Clamp01((a - .6f) * 3) * .9f);
                    Line(c + new Vector2(-9, 7), c, 1.4f, g); Line(c + new Vector2(9, 7), c, 1.4f, g);
                    for (int i = -4; i <= 4; i++) if (i != 0) Fill(new Rect(c.x + i * 16 - .5f, c.y + 22, 1, i % 2 == 0 ? 6 : 3), g);
                    GUI.color = g; GUI.Label(new Rect(c.x + 26, c.y - 30, 150, 16), range > 0 ? $"RNG {range:000.0}" : "RNG ---.-", Style(11, true));
                    GUI.Label(new Rect(c.x - 176, c.y - 30, 150, 16), $"ZOOM {CombatSettings.FieldOfView / Mathf.Max(1, cam.fieldOfView):0.0}×", Style(11, true, TextAnchor.MiddleRight));
                    if (target) GUI.Label(new Rect(c.x - 120, c.y + 34, 240, 16), $"TGT {NameOf(target).ToUpper()}  {Mathf.RoundToInt(100 * target.health / target.maxHealth)}%", Style(11, true, TextAnchor.MiddleCenter));
                    GUI.color = Color.white; break;
                }
                case OpticType.Cybernetic:
                {   // Scallywag Industries implant: corner brackets on the target, a ranging bar, readouts in gold
                    var g = new Color(Gold.r, Gold.g, Gold.b, Mathf.Clamp01((a - .6f) * 3));
                    Fill(new Rect(c.x - 80, c.y - .5f, 64, 1), g); Fill(new Rect(c.x + 16, c.y - .5f, 64, 1), g);
                    Fill(new Rect(c.x - 5, c.y - 5, 10, 1), g); Fill(new Rect(c.x - 5, c.y + 4, 10, 1), g); Fill(new Rect(c.x - 5, c.y - 5, 1, 10), g); Fill(new Rect(c.x + 4, c.y - 5, 1, 10), g);
                    GUI.color = g; GUI.Label(new Rect(c.x - 150, c.y - 46, 100, 14), "POS", Style(10, true)); GUI.Label(new Rect(c.x - 150, c.y - 34, 100, 14), target ? "TGT" : "---", Style(10, true));
                    GUI.Label(new Rect(c.x + 90, c.y - 46, 80, 14), range > 0 ? $"{range:0.0}" : "--", Style(10, true)); GUI.color = Color.white;
                    if (target)
                    {
                        var b = ScreenBox(cam, target, Screen.height / 900f); var col = Hot; col.a = g.a;
                        foreach (var (x, y, sx, sy) in new[] { (b.x, b.y, 1, 1), (b.xMax, b.y, -1, 1), (b.x, b.yMax, 1, -1), (b.xMax, b.yMax, -1, -1) })
                        { Fill(new Rect(sx > 0 ? x : x - 14, y - (sy > 0 ? 0 : 1.5f), 14, 1.5f), col); Fill(new Rect(x - (sx > 0 ? 0 : 1.5f), sy > 0 ? y : y - 14, 1.5f, 14), col); }
                        GUI.color = col; GUI.Label(new Rect(b.x, b.y - 18, 260, 16), $"{NameOf(target).ToUpper()} · {Mathf.RoundToInt(100 * target.health / target.maxHealth)}%", Style(11, true)); GUI.color = Color.white;
                    }
                    // faint scan lines
                    for (float y = 0; y < H; y += 6) Fill(new Rect(0, y, W, 1), new Color(1f, .8f, .4f, .025f * g.a));
                    break;
                }
            }
        }
        static Rect ScreenBox(Camera cam, Actor a, float k)
        {
            var b = new Bounds(a.transform.position + Vector3.up * .9f, new Vector3(.7f, 1.85f, .7f)); var r = Rect.MinMaxRect(1e9f, 1e9f, -1e9f, -1e9f);
            for (int i = 0; i < 8; i++)
            {
                var p = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var s = cam.WorldToScreenPoint(p); if (s.z < 0) continue; var q = new Vector2(s.x / k, 900 - s.y / k);
                r.xMin = Mathf.Min(r.xMin, q.x); r.yMin = Mathf.Min(r.yMin, q.y); r.xMax = Mathf.Max(r.xMax, q.x); r.yMax = Mathf.Max(r.yMax, q.y);
            }
            return r;
        }

        // ---------- corners ----------
        void Vitals(Actor me, float W, float H)
        {
            var r = new Rect(24, H - 96, 330, 70); Panel(r, Neon);
            float hp = Mathf.Clamp01(me.health / Mathf.Max(1, me.maxHealth)); var hcol = hp > .35f ? new Color(.55f, 1f, .7f) : Hot;
            GUI.Label(new Rect(r.x + 14, r.y + 8, 60, 22), "HP", Style(12, true));
            GUI.Label(new Rect(r.x + 40, r.y + 4, 120, 28), Mathf.CeilToInt(me.health).ToString(), sNumSmall);
            // segmented health
            int segs = 20; float sw = (r.width - 150) / segs;
            for (int i = 0; i < segs; i++) Fill(new Rect(r.x + 120 + i * sw, r.y + 14, sw - 2, 10), (i + .5f) / segs <= hp ? hcol : new Color(1, 1, 1, .08f));
            GUI.Label(new Rect(r.x + 14, r.y + 34, 60, 18), "ARMOR", Style(10, true));
            float ar = me.maxArmor > 0 ? Mathf.Clamp01(me.armor / me.maxArmor) : 0;
            Fill(new Rect(r.x + 120, r.y + 39, r.width - 150, 4), new Color(1, 1, 1, .08f)); Fill(new Rect(r.x + 120, r.y + 39, (r.width - 150) * ar, 4), new Color(.4f, .95f, 1f));
            // class ability
            float left = me.NextClassAbility - Time.time; string ab = me.Class.ToString().ToUpper();
            GUI.color = left <= 0 ? Gold : new Color(1, 1, 1, .5f);
            GUI.Label(new Rect(r.x + 14, r.y + 50, 300, 16), left <= 0 ? $"◆ {ab} ABILITY · READY  [V]" : $"◇ {ab} ABILITY · {Mathf.CeilToInt(left)} s", Style(11, true)); GUI.color = Color.white;
        }

        void Weapon(PlayerWeapons wp, float W, float H)
        {
            var r = new Rect(W - 354, H - 112, 330, 86); Panel(r, Gold);
            var d = wp.Def;
            GUI.Label(new Rect(r.x + 14, r.y + 8, 220, 18), d.name.ToUpper(), Style(13, true));
            string sub = wp.Current == 0 ? "UNARMED" : d.melee ? "MELEE · Q to switch" : d.rocket ? "LAUNCHER" : (d.auto ? "AUTO" : "SEMI") + " · " + FirstPersonPreset.OpticName(FirstPersonPreset.For(wp.Current).optic).ToUpper();
            GUI.color = new Color(1, 1, 1, .55f); GUI.Label(new Rect(r.x + 14, r.y + 26, 260, 16), sub, Style(10)); GUI.color = Color.white;
            if (wp.Current > 0 && !d.melee)
            {
                bool low = wp.ammo[wp.Current] <= Mathf.Max(1, d.mag / 5);
                GUI.color = wp.Reloading ? new Color(1, 1, 1, .4f) : low ? Hot : Color.white;
                GUI.Label(new Rect(r.xMax - 210, r.y + 18, 120, 52), wp.ammo[wp.Current].ToString("00"), sNum); GUI.color = new Color(1, 1, 1, .55f);
                GUI.Label(new Rect(r.xMax - 86, r.y + 38, 80, 30), "/ " + wp.reserve[wp.Current].ToString("000"), sNumSmall); GUI.color = Color.white;
                if (wp.Reloading) GUI.Label(new Rect(r.x + 14, r.y + 46, 140, 16), "RELOADING", Style(11, true));
            }
            // frags
            for (int i = 0; i < Mathf.Max(3, wp.grenades); i++)
            {
                var q = new Rect(r.x + 14 + i * 16, r.yMax - 20, 10, 10); Fill(q, i < wp.grenades ? new Color(.55f, 1f, .7f) : new Color(1, 1, 1, .12f));
            }
            GUI.color = new Color(1, 1, 1, .45f); GUI.Label(new Rect(r.x + 14 + Mathf.Max(3, wp.grenades) * 16 + 4, r.yMax - 24, 60, 16), "G", Style(10, true)); GUI.color = Color.white;
        }
    }
}

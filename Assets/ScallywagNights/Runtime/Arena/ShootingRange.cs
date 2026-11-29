// The Brickell shooting range: Scallywag Industries' practice pier on the bay off Brickell, for trying weapons and
// their first-person presentation without a match.
//   Four lanes: steel silhouettes at 10, 25 and 50 m (they drop when killed and stand back up a second later),
//   and holographic targets that walk side to side at 18 and 35 m.
//   Every weapon, unlimited ammunition, nine frags; first person on arrival. O cycles the current weapon's optic
//   (iron, red dot, holographic, 4x, digital, cybernetic) and remembers it.
//   A stats panel: shots, hits, accuracy, headshots, kills, time to kill, damage per second, last hit distance,
//   spread, field of view, aim blend, frame rate.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ScallywagNights.Game;
using ScallywagNights.Player;
using K = ScallywagNights.World.ArchKit;

namespace ScallywagNights.Arena
{
    public sealed class ShootingRange : MonoBehaviour
    {
        public static bool Pending;
        public static ShootingRange Instance { get; private set; }
        public static bool Active => Instance != null;
        public static readonly Vector3 Origin = new Vector3(3190, 1.6f, -760);
        // lane two of the firing line, just behind the counter (range space x -2.5, z .3; downrange is world +X)
        static Vector3 Stand => Origin + Quaternion.Euler(0, 90, 0) * new Vector3(-2.5f, .3f, .3f);
        public readonly List<Actor> Targets = new();
        readonly List<(Actor a, Transform t, float lane, float z, float speed, float phase)> movers = new();
        readonly Dictionary<Actor, float> firstHit = new(), downUntil = new();
        Transform root; PlayerController pc; Actor me; PlayerWeapons wp;
        int shots, hits, heads, kills; float lastDist, ttkSum; int ttkN; readonly Queue<(float t, float dmg)> recent = new();
        float fps = 60; GUIStyle st;

        public static void Launch(string character)
        {
            PlayerPrefs.SetString("playAs", character); PlayerPrefs.Save();
            Pending = true; ArenaSetup.Pending = false; Game.OpenRoam.Pending = false; Session.Started = true; Session.Pending = null; Time.timeScale = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }

        void Awake() { Instance = this; Pending = false; }
        void OnDestroy() { if (Instance == this) Instance = null; Actor.Damaged -= OnDamaged; if (wp) wp.Fired -= OnFired; }

        System.Collections.IEnumerator Start()
        {
            var gb = GameBootstrap.Instance;
            while (gb == null || gb.Player == null) { yield return null; gb = GameBootstrap.Instance; }
            pc = gb.Player; me = pc.GetComponent<Actor>(); wp = pc.GetComponent<PlayerWeapons>();
            Build();
            pc.Teleport(Stand, 90);
            gb.City.focus = pc.transform;
            yield return null;
            if (PlayerCamera.Instance) PlayerCamera.Instance.SetFirstPerson(true);
            for (int i = 0; i < PlayerWeapons.Defs.Length; i++) { wp.owned[i] = true; wp.ammo[i] = PlayerWeapons.Defs[i].mag; }
            wp.grenades = 9; wp.Select(1);
            me.maxArmor = me.armor = 100;
            Actor.Damaged += OnDamaged; wp.Fired += OnFired;
            GameState.ShowBanner("BRICKELL RANGE · 1-9/0 weapons · O optic · RMB aim · R reload", 4);
        }

        void OnFired() { shots++; }
        void OnDamaged(Actor.DamageEvent e)
        {
            if (e.from != me || !Targets.Contains(e.victim)) return;
            hits++; if (e.kind == Actor.DamageKind.Headshot) heads++;
            lastDist = Vector3.Distance(pc.transform.position, e.victim.transform.position);
            recent.Enqueue((Time.time, e.amount + e.armorAbsorbed));
            if (!firstHit.ContainsKey(e.victim)) firstHit[e.victim] = Time.time;
            if (e.fatal)
            {
                kills++; ttkSum += Time.time - firstHit[e.victim]; ttkN++; firstHit.Remove(e.victim);
                downUntil[e.victim] = Time.time + 1.1f;
            }
        }

        // ---------- the pier ----------
        static Material concrete, steel, hologram, orange;
        static Material Mat(ref Material m, string n, Color c, float smooth, float metal) { if (!m) { m = new Material(Shader.Find("HDRP/Lit")) { name = n }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); } return m; }
        void Build()
        {
            root = new GameObject("Brickell Range").transform; root.position = Origin; root.rotation = Quaternion.Euler(0, 90, 0);   // downrange is east, out over the bay
            var con = Mat(ref concrete, "Range concrete", new Color(.42f, .42f, .44f), .25f, 0); var stl = Mat(ref steel, "Range steel", new Color(.75f, .76f, .78f), .55f, .8f);
            Mat(ref orange, "Target orange", new Color(1f, .45f, .1f), .3f, 0);
            K.Block(root, "Pier deck", new Vector3(0, -.25f, 25), new Vector3(26, .5f, 74), con, .05f);
            foreach (var x in new[] { -12f, 12 }) for (float z = -10; z <= 60; z += 10) K.Block(root, "Pier pile", new Vector3(x, -6, z), new Vector3(.8f, 11, .8f), con, .05f, false);
            // firing line: a counter, lane dividers, a canopy with lights
            K.Block(root, "Firing counter", new Vector3(0, .5f, 1.2f), new Vector3(20, 1, .7f), K.DarkBronze, .03f);
            K.Block(root, "Counter top", new Vector3(0, 1.02f, 1.2f), new Vector3(20.2f, .05f, .8f), K.BlackStone, .01f, false);
            for (int i = -2; i <= 2; i++) K.Block(root, "Lane divider", new Vector3(i * 5, 1.3f, .2f), new Vector3(.08f, 2.6f, 2.4f), K.SmokedGlass, .01f);
            K.Block(root, "Canopy", new Vector3(0, 3.4f, -1), new Vector3(24, .3f, 6), con, .05f, false);   // matte: a glossy soffit mirrors the sky
            for (int i = -2; i <= 2; i++) K.Lamp(root, new Vector3(i * 5, 3.1f, -1), 900, 10, Color.white, LightType.Spot, Vector3.down, 100);
            K.Block(root, "Back wall", new Vector3(0, 1.5f, -4.2f), new Vector3(24, 3, .3f), con, .03f);
            K.Block(root, "Side rail", new Vector3(-12.6f, .55f, 25), new Vector3(.08f, 1.1f, 72), stl, .02f);
            K.Block(root, "Side rail", new Vector3(12.6f, .55f, 25), new Vector3(.08f, 1.1f, 72), stl, .02f);
            // distance boards and berm
            foreach (var z in new[] { 10f, 25, 50 })
            {
                var sign = World.Lettering.Build($"{z:0} M", .6f, K.Gold, null); sign.SetParent(root, false); sign.localPosition = new Vector3(-11.4f, 2.6f, z); sign.localRotation = Quaternion.Euler(0, 180, 0);
                K.Block(root, "Lane line", new Vector3(0, .005f, z), new Vector3(24, .01f, .12f), K.Champagne, 0, false);
            }
            K.Block(root, "Berm", new Vector3(0, 2.5f, 60), new Vector3(26, 5, 3), con, .1f);
            var title = World.Lettering.Build("SCALLYWAG INDUSTRIES · BRICKELL RANGE", .55f, K.Gold, null); title.SetParent(root, false); title.localPosition = new Vector3(0, 4f, 58.3f); title.localRotation = Quaternion.Euler(0, 180, 0);
            foreach (var z in new[] { 15f, 35, 52 }) K.Lamp(root, new Vector3(0, 6, z), 6000, 30, Color.white, LightType.Spot, new Vector3(0, -1, .2f), 110);
            // targets
            float[] lanes = { -7.5f, -2.5f, 2.5f, 7.5f };
            foreach (var x in lanes) foreach (var z in new[] { 10f, 25, 50 }) Targets.Add(Plate(new Vector3(x, 0, z), false));
            foreach (var (z, speed) in new[] { (18f, 1.6f), (35f, 2.4f) })
                for (int i = 0; i < 2; i++)
                {
                    var a = Plate(new Vector3(0, 0, z), true); Targets.Add(a);
                    movers.Add((a, a.transform, 0, z, speed, i * Mathf.PI));
                }
        }

        // A steel silhouette (or a hologram of one): head, shoulders, torso on a stand. It is an Actor, so every
        // weapon hits it the way it hits a person, headshots included.
        Actor Plate(Vector3 at, bool holo)
        {
            var t = new GameObject(holo ? "Holographic target" : "Steel target").transform; t.SetParent(root, false); t.localPosition = at; t.localRotation = Quaternion.Euler(0, 180, 0);
            var body = new GameObject("Body").transform; body.SetParent(t, false);
            var m = holo ? Mat(ref hologram, "Hologram target", new Color(.2f, .9f, 1f), .2f, 0) : Mat(ref steel, "Range steel", new Color(.75f, .76f, .78f), .55f, .8f);
            if (holo) { hologram = K.Glow("range hologram", new Color(.25f, .85f, 1f) * 1.4f); m = hologram; }
            K.Block(body, "Torso", new Vector3(0, 1.15f, 0), new Vector3(.5f, .7f, .04f), m, .06f);
            K.Block(body, "Shoulders", new Vector3(0, 1.42f, 0), new Vector3(.62f, .14f, .04f), m, .05f);
            K.Shape(body, "Head", K.Lathe("target head", new[] { new Vector2(.001f, -.13f), new Vector2(.1f, -.1f), new Vector2(.12f, 0), new Vector2(.1f, .1f), new Vector2(.001f, .13f) }, 20), new Vector3(0, 1.66f, 0), m);
            var hc = body.gameObject.AddComponent<BoxCollider>(); hc.center = new Vector3(0, 1.66f, 0); hc.size = new Vector3(.24f, .26f, .1f);
            if (!holo)
            {
                K.Block(body, "Bullseye", new Vector3(0, 1.15f, -.025f), new Vector3(.16f, .16f, .01f), orange, .02f, false);
                K.Block(t, "Stand", new Vector3(0, .4f, 0), new Vector3(.08f, .8f, .08f), K.DarkBronze, .01f, false);
                K.Block(t, "Stand foot", new Vector3(0, .03f, 0), new Vector3(.6f, .06f, .4f), K.DarkBronze, .01f, false);
            }
            var a = t.gameObject.AddComponent<Actor>(); a.Setup("range-target", "range", 100);
            return a;
        }

        void Update()
        {
            if (!pc) return;
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(.001f, Time.unscaledDeltaTime), .05f);
            // unlimited ammunition, and nothing here can hurt you for long
            if (wp) { for (int i = 1; i < PlayerWeapons.Defs.Length; i++) wp.reserve[i] = Mathf.Max(wp.reserve[i], PlayerWeapons.Defs[i].mag * 9); wp.grenades = Mathf.Max(wp.grenades, 3); }
            if (me && me.dead) { me.Setup(me.characterId, me.faction, 100); me.isPlayer = true; pc.Teleport(Stand, 90); }
            // optic bench
            var kb = Keyboard.current;
            if (kb != null && kb.oKey.wasPressedThisFrame && wp && wp.Current > 0 && !wp.Def.melee) CycleOptic(wp.Current);
            // targets: knocked down when killed, back up a moment later; holograms walk their lanes
            foreach (var a in Targets)
            {
                if (!a) continue;
                var body = a.transform.Find("Body");
                if (a.dead)
                {
                    if (!downUntil.ContainsKey(a)) downUntil[a] = Time.time + 1.1f;
                    if (body) body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(-80, 0, 0), 1 - Mathf.Exp(-10 * Time.deltaTime));
                    if (Time.time > downUntil[a]) { a.Setup("range-target", "range", 100); downUntil.Remove(a); }
                }
                else if (body) body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.identity, 1 - Mathf.Exp(-12 * Time.deltaTime));
            }
            foreach (var (a, t, _, z, speed, phase) in movers) if (t && !a.dead) t.localPosition = new Vector3(Mathf.Sin(Time.time * speed * .4f + phase) * 9, 0, z);
            while (recent.Count > 0 && Time.time - recent.Peek().t > 3) recent.Dequeue();
        }

        public static void CycleOptic(int slot)
        {
            var p = FirstPersonPreset.For(slot); p.optic = (OpticType)(((int)p.optic + 1) % 6);
            PlayerPrefs.SetInt("fp.optic" + slot, (int)p.optic); GameState.ShowBanner(FirstPersonPreset.OpticName(p.optic).ToUpper(), 1.4f);
        }

        void OnGUI()
        {
            if (!pc || !wp) return;
            var hud = CombatHud.Instance; float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            var r = new Rect(24, 24, 300, 250); if (hud) hud.Panel(r, CombatHud.Neon);
            st ??= CombatHud.Style(13);
            float dps = 0; foreach (var x in recent) dps += x.dmg; dps /= 3;
            var cam = Camera.main; float spreadMoa = wp.SpreadNow > 0 ? Mathf.Atan(wp.SpreadNow) * Mathf.Rad2Deg * 60 : 0;
            string[] lines =
            {
                "BRICKELL RANGE",
                $"{wp.Def.name} · {(wp.Current > 0 && !wp.Def.melee ? FirstPersonPreset.OpticName(FirstPersonPreset.For(wp.Current).optic) : "-")}",
                $"Shots {shots}   Hits {hits}   Accuracy {(shots > 0 ? 100f * hits / shots : 0):0}%",
                $"Headshots {heads}   Kills {kills}   TTK {(ttkN > 0 ? ttkSum / ttkN : 0):0.00} s",
                $"DPS (3 s) {dps:0}   Last hit {lastDist:0.0} m",
                $"Spread {spreadMoa:0} MOA   FOV {(cam ? cam.fieldOfView : 0):0}°   Aim {FirstPersonWeapon.AimBlend:0.00}",
                $"{fps:0} fps",
                "1-9 / 0 weapons · O optic · RMB aim · Esc menu",
            };
            for (int i = 0; i < lines.Length; i++) { GUI.color = i == 0 ? CombatHud.Gold : i == lines.Length - 1 ? new Color(1, 1, 1, .5f) : Color.white; GUI.Label(new Rect(r.x + 14, r.y + 12 + i * 28, r.width - 20, 24), lines[i], i == 0 ? CombatHud.Style(15, true) : st); }
            GUI.color = Color.white;
        }

        public string Status => $"range · {wp?.Def.name} optic {(wp && wp.Current > 0 ? FirstPersonPreset.For(wp.Current).optic.ToString() : "-")} shots {shots} hits {hits} heads {heads} kills {kills} aim {FirstPersonWeapon.AimBlend:0.00} fov {(Camera.main ? Camera.main.fieldOfView : 0):0}";
    }
}

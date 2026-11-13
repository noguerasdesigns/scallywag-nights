// Mission framework (§18): runs a campaign's missions from story data in the live world. Each objective is a
// real task in the city: go somewhere, talk to someone, watch a cinematic, fight a crew, take out a mark,
// sedate a mark unseen, collect an item, get away, enter a business, catch fish, tag walls, wait.
// Objectives show in the HUD with distance, on the minimap, and as a light beam in the world. Failure (death,
// being spotted on a stealth job, losing the mark) offers a retry. Progress saves with the game.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Player;
using UnityEngine.InputSystem;
using ScallywagNights.Activities;
using ScallywagNights.Game;
using ScallywagNights.World;

namespace ScallywagNights.Story
{
    public class Missions : MonoBehaviour
    {
        public static Missions Instance { get; private set; }
        public Mission Current { get; private set; }
        public int Step { get; private set; }
        public string ObjectiveText { get; private set; } = "";
        public Vector3? Marker { get; private set; }
        public string Failed { get; private set; }
        public bool Journal { get; private set; }
        readonly List<MissionNPC> spawned = new List<MissionNPC>(), companions = new List<MissionNPC>();
        public static bool TestInteract;   // test hook: acts as one press of E
        static bool Interact() { if (TestInteract) { TestInteract = false; return true; } return GameInput.Interact.WasPressedThisFrame(); } readonly List<GameObject> props = new List<GameObject>();
        MissionNPC contact, mark; GameObject beam, pickup; int startCount; Vector3 escapeFrom; float waitUntil, objectiveStart;
        string barkName, barkText; float barkUntil; bool busy, detected; string myPrompt;

        void Awake() { Instance = this; }

        public void StartCampaign(string id, bool withIntro)
        {
            var c = StoryFile.Load().Campaign(id); if (c == null) return;
            GameState.Campaign = id;
            string first = null; foreach (var m in c.missions) if (!GameState.Completed.Contains(m)) { first = m; break; }
            if (withIntro && !string.IsNullOrEmpty(c.intro) && Cinematics.Instance) Cinematics.Instance.Play(c.intro, () => Begin(first));
            else Begin(first);
        }

        public void Retry() { if (Current != null) { var id = Current.id; Clear(); Begin(id); } }
        public MissionNPC Mark => mark;

        public void Begin(string missionId)
        {
            Clear(); Failed = null; detected = false;
            Current = string.IsNullOrEmpty(missionId) ? null : StoryFile.Load().Mission(missionId); Step = -1;
            if (Current == null) { ObjectiveText = GameState.Campaign != null ? "Campaign complete for now · free roam" : ""; return; }
            GameState.ShowBanner(Current.title.ToUpperInvariant(), 4); Sfx.Ui(1240);
            StartCoroutine(Advance());
        }

        IEnumerator Advance()
        {
            busy = true; yield return new WaitForSeconds(0.4f);
            Step++; Marker = null; SetBeam(null);
            if (Step >= Current.objectives.Length) { busy = false; Complete(); yield break; }
            var o = Current.objectives[Step]; ObjectiveText = o.text; objectiveStart = Time.time;
            Vector3 at = Vector3.zero; Quaternion frame = Quaternion.identity; bool hasAnchor = !string.IsNullOrEmpty(o.anchor) && Anchors.Resolve(o.anchor, out at, out frame);
            // Wait for the city around the objective to stream in before placing people there.
            if (hasAnchor && (o.type == "talk" || o.type == "kill" || o.type == "target" || o.type == "sedate" || o.type == "collect"))
            {
                Marker = at; SetBeam(at);
                while ((GameBootstrap.Instance.Player.transform.position - at).magnitude > 160) yield return new WaitForSeconds(0.5f);
                for (int i = 0; i < 40 && CityStreamer.Instance && !CityStreamer.Instance.HasGroundNear(at); i++) yield return new WaitForSeconds(0.25f);
            }
            busy = false;   // objective logic in Update stays off until the objective is fully set up
            switch (o.type)
            {
                case "goto": case "enter": Marker = at; SetBeam(at); break;
                case "cinematic": Marker = null; Cinematics.Instance.Play(o.cinematic, () => StartCoroutine(Advance())); break;
                case "talk":
                    contact = MissionNPC.Spawn(o.npc, at, Yaw(frame), MissionNPC.Role.Neutral, Factions.Civilian, o.npcName, transform); spawned.Add(contact);
                    if (contact && contact.actor) contact.actor.invincible = true;
                    Marker = at; break;
                case "kill":
                    startCount = o.count;
                    for (int i = 0; i < o.count; i++) { var p = at + Quaternion.Euler(0, i * 360f / o.count, 0) * Vector3.forward * Random.Range(4f, 9f); var n = MissionNPC.Spawn(o.chars[i % o.chars.Length], Anchors.Footway(p), Random.Range(0, 360), MissionNPC.Role.Hostile, o.faction, null, transform); if (n) spawned.Add(n); }
                    Marker = at; break;
                case "target": case "sedate":
                    mark = MissionNPC.Spawn(o.npc, at, Yaw(frame), MissionNPC.Role.Target, o.faction, o.npcName, transform); spawned.Add(mark);
                    for (int i = 0; i < o.guards; i++) { var p = at + Quaternion.Euler(0, 60 + i * 120, 0) * Vector3.forward * 6f; var g = MissionNPC.Spawn(o.chars[i % o.chars.Length], Anchors.Footway(p), Random.Range(0, 360), o.type == "target" ? MissionNPC.Role.Hostile : MissionNPC.Role.Guard, o.faction, null, transform); if (g) { g.onAlarm = OnAlarm; spawned.Add(g); } }
                    if (mark) mark.onAlarm = OnAlarm; Marker = at; break;
                case "collect":
                    pickup = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(pickup.GetComponent<Collider>()); pickup.name = o.label ?? "Package";
                    pickup.transform.position = Anchors.Ground(Anchors.Footway(at)) + Vector3.up * 0.4f; pickup.transform.localScale = new Vector3(0.6f, 0.4f, 0.45f);
                    var wa = WorldAssets.Instance; if (wa) pickup.GetComponent<Renderer>().sharedMaterial = wa.signalAmber; props.Add(pickup); Marker = pickup.transform.position; break;
                case "escape": escapeFrom = GameBootstrap.Instance.Player.transform.position; break;
                case "companions": foreach (var id in o.companions) { var n = MissionNPC.Spawn(id, GameBootstrap.Instance.Player.transform.position + Random.insideUnitSphere.normalized * 2 + Vector3.up, 0, MissionNPC.Role.Companion, Factions.Civilian, null, transform); if (n) companions.Add(n); } StartCoroutine(Advance()); break;
                case "recruit": if (contact) { contact.role = MissionNPC.Role.Companion; contact.actor.invincible = false; spawned.Remove(contact); companions.Add(contact); contact = null; } StartCoroutine(Advance()); break;
                case "fish": startCount = Fishing.Caught; { var pp = GameBootstrap.Instance.Player.transform.position; if (Fishing.NearestSpot(pp, 60, out var spot, out _)) Marker = spot; } break;
                case "tag": startCount = GameState.Tags.Count; break;
                case "wait": waitUntil = Time.time + o.seconds; break;
            }
            if (Marker.HasValue) SetBeam(Marker.Value);
        }

        static float Yaw(Quaternion f) => f.eulerAngles.y + 180;   // contacts face the street

        void OnAlarm(MissionNPC who)
        {
            var o = Current != null && Step >= 0 && Step < Current.objectives.Length ? Current.objectives[Step] : null;
            foreach (var n in spawned) if (n && (n.role == MissionNPC.Role.Guard || n.role == MissionNPC.Role.Target)) n.Alarm();
            if (o != null && o.undetected) { detected = true; Fail("You were spotted."); }
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return; var pc = gb.Player; var p = pc.transform.position; var me = pc.GetComponent<Actor>();
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame && !Dialogue.Active && !Cinematics.Playing) Journal = !Journal;
            if (Failed != null)
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) { var id = Current.id; Clear(); Begin(id); }
                return;
            }
            if (Current == null || busy || Step < 0 || Step >= Current.objectives.Length || Dialogue.Active || Cinematics.Playing) return;
            if (me != null && me.dead) { Fail("You died."); return; }
            var o = Current.objectives[Step]; float dist = Marker.HasValue ? Flat(Marker.Value - p) : 0;
            if (myPrompt != null && GameState.Prompt == myPrompt) GameState.Prompt = ""; myPrompt = null;   // clear only our own prompt; fishing etc. set theirs
            switch (o.type)
            {
                case "goto": if (dist < o.radius) Next(); break;
                case "enter": if (dist < 2.5f || Clubs.Containing(p) != null && o.anchor.Contains("Club")) Next(); break;
                case "talk":
                    if (contact == null) { Next(); break; }
                    if (Flat(contact.transform.position - p) < 2.8f)
                    {
                        GameState.Prompt = myPrompt = $"E · Talk to {contact.displayName}";
                        if (Interact()) { GameState.Prompt = ""; Dialogue.Instance.Play(o.conversation, contact.gameObject, flag => Next()); }
                    }
                    break;
                case "kill": { int alive = 0; foreach (var n in spawned) if (n && n.role == MissionNPC.Role.Hostile && !n.Dead) alive++; ObjectiveText = $"{o.text}  ({startCount - alive}/{startCount})"; if (alive == 0) Next(); break; }
                case "target":
                    if (mark == null || mark.Dead) Next();
                    else { Marker = mark.transform.position; if (Flat(mark.transform.position - p) < 30 && !mark.alerted) foreach (var n in spawned) if (n && n.role == MissionNPC.Role.Hostile) { } }
                    break;
                case "sedate":
                    if (mark == null) { Next(); break; }
                    Marker = mark.transform.position;
                    if (mark.sedated) { Next(); break; }
                    if (mark.Dead) { Fail("The mark is dead. The client wanted them alive."); break; }
                    var toMark = mark.transform.position - p; bool behind = Vector3.Dot(mark.transform.forward, toMark.normalized) > 0.35f;
                    if (Flat(toMark) < 1.8f && !mark.alerted)
                    {
                        GameState.Prompt = myPrompt = behind ? "E · Sedate (from behind)" : "Get behind them";
                        if (behind && Interact()) { mark.Sedate(); Sfx.Ui(300); GameState.ShowBanner("Sedated", 2); }
                    }
                    break;
                case "collect":
                    if (pickup == null) { Next(); break; }
                    pickup.transform.Rotate(0, 90 * Time.deltaTime, 0);
                    if (Flat(pickup.transform.position - p) < 2.2f) { GameState.Prompt = myPrompt = $"E · Take {o.label}"; if (Interact()) { Destroy(pickup); pickup = null; GameState.Prompt = ""; Sfx.Ui(1300); Next(); } }
                    break;
                case "escape": { float away = Flat(p - escapeFrom); ObjectiveText = $"{o.text}  ({Mathf.Min(away, o.radius):F0}/{o.radius:F0} m)"; if (away > o.radius && (!o.undetected || Police.Wanted == 0)) Next(); break; }
                case "fish": ObjectiveText = $"{o.text}  ({Fishing.Caught - startCount}/{o.count})"; if (Fishing.Caught - startCount >= o.count) Next(); break;
                case "tag": ObjectiveText = $"{o.text}  ({GameState.Tags.Count - startCount}/{o.count})"; if (GameState.Tags.Count - startCount >= o.count) Next(); break;
                case "wait": if (Time.time > waitUntil) Next(); break;
            }
            if (o.undetected && Police.Wanted > 0 && o.type != "escape") { Fail("The police got involved. Too loud."); }
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }

        void Next() { if (!busy) StartCoroutine(Advance()); }

        void Complete()
        {
            var m = Current; GameState.Completed.Add(m.id); GameState.Cash += m.rewardCash;
            if (m.rep != null) foreach (var r in m.rep) GameState.AddRep(r.faction, r.delta);
            GameState.ShowBanner($"MISSION COMPLETE · {m.title}  +${m.rewardCash}", 5); Sfx.Ui(1500);
            ObjectiveText = ""; Marker = null; SetBeam(null);
            StartCoroutine(Cleanup(8));
            System.Action next = () => { var c = StoryFile.Load().Campaign(m.campaign); string nid = m.next; if (string.IsNullOrEmpty(nid) && c != null) { int i = System.Array.IndexOf(c.missions, m.id); if (i >= 0 && i + 1 < c.missions.Length) nid = c.missions[i + 1]; } Current = null; GameState.Save(0, true); if (!string.IsNullOrEmpty(nid)) StartCoroutine(BeginLater(nid)); else ObjectiveText = "To be continued · free roam"; };
            if (!string.IsNullOrEmpty(m.onComplete) && Cinematics.Instance) Cinematics.Instance.Play(m.onComplete, next); else next();
        }

        IEnumerator BeginLater(string id) { yield return new WaitForSeconds(6); Begin(id); }
        IEnumerator Cleanup(float s) { var list = new List<MissionNPC>(spawned); list.AddRange(companions); spawned.Clear(); companions.Clear(); yield return new WaitForSeconds(s); foreach (var n in list) if (n) Destroy(n.gameObject); }

        void Fail(string why)
        {
            if (Failed != null) return; Failed = why; Marker = null; SetBeam(null); GameState.ShowBanner("MISSION FAILED", 4); Sfx.Ui(180);
        }

        void Clear()
        {
            StopAllCoroutines(); busy = false;
            foreach (var n in spawned) if (n) Destroy(n.gameObject); spawned.Clear();
            foreach (var n in companions) if (n) Destroy(n.gameObject); companions.Clear();
            foreach (var g in props) if (g) Destroy(g); props.Clear();
            contact = mark = null; pickup = null; SetBeam(null); Marker = null; Failed = null;
        }

        // The beam guides from afar; up close (and in conversations) it would wash out the people standing in it.
        void LateUpdate()
        {
            if (beam == null || !beam.activeSelf) return; var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return;
            var r = beam.GetComponent<Renderer>(); var d = beam.transform.position - gb.Player.transform.position; d.y = 0;
            r.enabled = !Dialogue.Active && !Cinematics.Playing && d.magnitude > 18;
        }

        void SetBeam(Vector3? at)
        {
            if (at == null) { if (beam) beam.SetActive(false); return; }
            if (beam == null)
            {
                beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(beam.GetComponent<Collider>()); beam.name = "Objective Beam"; beam.layer = 2;
                var wa = WorldAssets.Instance; if (wa) beam.GetComponent<Renderer>().sharedMaterial = wa.beam ? wa.beam : wa.signalAmber; beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                beam.transform.localScale = new Vector3(0.6f, 60, 0.6f);
            }
            beam.SetActive(true); beam.transform.position = at.Value + Vector3.up * 60;
        }

        public void ShowBark(string who, string text) { barkName = who; barkText = text; barkUntil = Time.time + 3.2f; }

        public void Abandon() { Clear(); Current = null; ObjectiveText = ""; }

        void OnGUI()
        {
            if (Cinematics.Playing || MainMenu.Open) return;
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 900;
            var title = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold }; title.normal.textColor = new Color(1f, 0.83f, 0.2f);
            var body = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true }; body.normal.textColor = Color.white;
            if (Current != null && !Dialogue.Active)
            {
                var gb = GameBootstrap.Instance; string dist = Marker.HasValue && gb && gb.Player ? $"  ·  {Flat(Marker.Value - gb.Player.transform.position):F0} m" : "";
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(20, 286, 420, 74), Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(new Rect(32, 290, 400, 22), Current.title.ToUpperInvariant(), title);
                GUI.Label(new Rect(32, 312, 400, 48), ObjectiveText + dist, body);
                // detection meters of guards who are looking
                float y = 366; foreach (var n in MissionNPC.All) if ((n.role == MissionNPC.Role.Guard || n.role == MissionNPC.Role.Target) && n.detection > 0.02f && !n.alerted && !n.Dead) { GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(new Rect(20, y, 200, 10), Texture2D.whiteTexture); GUI.color = Color.Lerp(Color.yellow, Color.red, n.detection); GUI.DrawTexture(new Rect(20, y, 200 * n.detection, 10), Texture2D.whiteTexture); GUI.color = Color.white; y += 14; }
            }
            else if (!string.IsNullOrEmpty(ObjectiveText)) GUI.Label(new Rect(32, 290, 420, 40), ObjectiveText, body);
            if (Failed != null)
            {
                var big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; big.normal.textColor = new Color(1f, 0.3f, 0.3f);
                GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(new Rect(W / 2 - 330, H / 2 - 70, 660, 130), Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(new Rect(W / 2 - 330, H / 2 - 64, 660, 44), "MISSION FAILED", big);
                GUI.Label(new Rect(W / 2 - 310, H / 2 - 18, 620, 30), Failed, new GUIStyle(body) { alignment = TextAnchor.MiddleCenter });
                GUI.Label(new Rect(W / 2 - 310, H / 2 + 18, 620, 30), "R  retry", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter });
            }
            if (Time.time < barkUntil && !Dialogue.Active) { var st = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, richText = true }; GUI.Label(new Rect(W / 2 - 400, H - 190, 800, 30), $"<color=#ffd740><b>{barkName}</b></color>  {barkText}", st); }
            if (Journal) DrawJournal(W, H);
        }

        void DrawJournal(float W, float H)
        {
            var r = new Rect(W / 2 - 360, 110, 720, 640); GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.95f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
            var h = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold }; h.normal.textColor = new Color(1f, 0.83f, 0.2f);
            var b = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, richText = true }; b.normal.textColor = Color.white;
            var story = StoryFile.Load(); var c = GameState.Campaign != null ? story.Campaign(GameState.Campaign) : null;
            GUI.Label(new Rect(r.x + 24, r.y + 14, 600, 34), "JOURNAL  ·  Tab to close", h);
            var sb = new System.Text.StringBuilder();
            if (c != null) { sb.Append($"<b>{c.title}</b>  ·  {c.tagline}\n\n"); foreach (var mid in c.missions) { var m = story.Mission(mid); if (m == null) continue; bool done = GameState.Completed.Contains(mid), now = Current != null && Current.id == mid; sb.Append(done ? "<color=#7cff9a>✓</color> " : now ? "<color=#ffd740>▶</color> " : "   "); sb.Append($"{m.title}" + (now ? $"\n      <i>{m.description}</i>" : "") + "\n"); } }
            else sb.Append("Free roam. Pick a campaign from the main menu (P ▸ Main menu).\n");
            sb.Append("\n<b>Reputation</b>\n");
            foreach (var f in new[] { Factions.Scallywags, Factions.OchoKings, Factions.Dogs, Factions.OTBoys, Factions.Dragons, Factions.Police, Factions.Outlanders }) sb.Append($"{Factions.Name(f)}: {GameState.Rep(f)}    ");
            sb.Append($"\n\n<b>Fish caught</b>: {Fishing.Caught} ({Fishing.Species} species)    <b>Vibes tags</b>: {GameState.Tags.Count}/100    <b>Cash</b>: ${GameState.Cash}");
            GUI.Label(new Rect(r.x + 24, r.y + 60, r.width - 48, r.height - 80), sb.ToString(), b);
        }
    }
}

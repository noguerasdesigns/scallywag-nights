// Mission framework (§18): runs a campaign's missions from story data in the live world. Each objective is a
// real task in the city: go somewhere, talk to someone, watch a cinematic, fight a crew, take out a mark,
// sedate a mark unseen, take a mark down silently, hack terminals, eavesdrop on a conversation, collect an item, get away,
// enter a business, catch fish, tag walls, wait. Side missions are offered by giver NPCs in the world; world events
// (cross-story cinematics) fire from the city history of every mission ever completed.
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
        public static float TestHoldUntil;  // test hook: hold E until this time (hacking)
        static bool Interact() { if (TestInteract) { TestInteract = false; return true; } return GameInput.Interact.WasPressedThisFrame(); } readonly List<GameObject> props = new List<GameObject>();
        ScallywagNights.Outbreak.OutbreakManager.Outbreak horde; MissionNPC protectee;
        MissionNPC contact, mark; GameObject beam, pickup; int startCount; Vector3 escapeFrom; float waitUntil, objectiveStart;
        string barkName, barkText; float barkUntil; bool busy, detected; string myPrompt, baseText;
        readonly List<GameObject> terminals = new List<GameObject>(); readonly List<float> hackProgress = new List<float>(); float eavesdrop; int heardLines; Vector3? tagArea; MissionNPC speakerA, speakerB;
        readonly Dictionary<string, Giver> givers = new Dictionary<string, Giver>(); float nextGiverCheck; string pendingEvent;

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
        public MissionNPC Contact => contact;
        public MissionNPC Speaker => speakerA; public MissionNPC Listener => speakerB;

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
            var o = Current.objectives[Step]; baseText = Where(o.text, o.anchor); ObjectiveText = baseText; objectiveStart = Time.time;
            Vector3 at = Vector3.zero; Quaternion frame = Quaternion.identity; bool hasAnchor = !string.IsNullOrEmpty(o.anchor) && Anchors.Resolve(o.anchor, out at, out frame);
            // Wait for the city around the objective to stream in before placing people there.
            if (hasAnchor && (o.type == "talk" || o.type == "kill" || o.type == "target" || o.type == "sedate" || o.type == "takedown" || o.type == "collect" || o.type == "hack" || o.type == "eavesdrop"))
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
                    // if the player is already standing on the spot (a story start), the contact steps in just in front of them
                    { var pl = GameBootstrap.Instance.Player; if (Flat(pl.transform.position - at) < 1.4f) at = Anchors.Ground(pl.transform.position + Quaternion.Euler(0, pl.Yaw, 0) * Vector3.forward * 1.7f); }
                    contact = MissionNPC.Spawn(o.npc, at, Yaw(frame), MissionNPC.Role.Neutral, Factions.Civilian, o.npcName, transform); spawned.Add(contact);
                    if (contact && contact.actor) contact.actor.invincible = true;
                    Marker = at; break;
                case "outbreak":   // a scripted horde rises at the anchor; optionally someone (npc) must survive it
                    { var om = ScallywagNights.Outbreak.OutbreakManager.Instance; horde = om ? om.StartScripted(at, o.count, o.label) : null; }
                    if (!string.IsNullOrEmpty(o.npc)) { Retire(o.npc); protectee = MissionNPC.Spawn(o.npc, Anchors.Footway(at), Yaw(frame), MissionNPC.Role.Neutral, o.faction, o.npcName, transform); if (protectee) { protectee.stationary = true; spawned.Add(protectee); } }
                    Marker = at; break;
                case "kill":
                    startCount = o.count;
                    for (int i = 0; i < o.count; i++) { var p = at + Quaternion.Euler(0, i * 360f / o.count, 0) * Vector3.forward * Random.Range(4f, 9f); var n = MissionNPC.Spawn(o.chars[i % o.chars.Length], Anchors.Footway(p), Random.Range(0, 360), MissionNPC.Role.Hostile, o.faction, null, transform); if (n) spawned.Add(n); }
                    Marker = at; break;
                case "hack":
                    terminals.Clear(); hackProgress.Clear(); startCount = o.count;
                    // nodes go on real footway near the anchor, spread out so each one is its own approach
                    var spots = Anchors.FootwaySpots(at, 70, o.count, o.count > 1 ? 12 : 0);
                    for (int i = 0; i < o.count; i++) { var tp = i < spots.Count ? spots[i] : Anchors.Footway(at); var t = MakeTerminal(Anchors.Ground(tp)); terminals.Add(t); hackProgress.Add(0); props.Add(t); }
                    for (int i = 0; i < o.guards; i++) { var gp = at + Quaternion.Euler(0, 40 + i * 360f / Mathf.Max(1, o.guards), 0) * Vector3.forward * 9f; var g = MissionNPC.Spawn(o.chars[i % o.chars.Length], Anchors.Footway(gp), Random.Range(0, 360), MissionNPC.Role.Guard, o.faction, null, transform); if (g) { g.onAlarm = OnAlarm; spawned.Add(g); } }
                    Marker = terminals.Count > 0 ? terminals[0].transform.position : at; break;
                case "eavesdrop":
                    eavesdrop = 0; heardLines = 0;
                    speakerA = MissionNPC.Spawn(o.npc, at, Yaw(frame), MissionNPC.Role.Guard, o.faction, o.npcName, transform);
                    speakerB = o.chars != null && o.chars.Length > 0 ? MissionNPC.Spawn(o.chars[0], at + frame * new Vector3(1.4f, 0, 1.2f), Yaw(frame) + 200, MissionNPC.Role.Guard, o.faction, o.label, transform) : null;
                    foreach (var sp in new[] { speakerA, speakerB }) if (sp) { sp.onAlarm = OnAlarm; sp.actor.invincible = true; sp.stationary = true; var an = sp.GetComponentInChildren<Animator>(); if (an) an.SetBool("Talk", true); spawned.Add(sp); }
                    if (speakerA && speakerB) { speakerA.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(speakerB.transform.position - speakerA.transform.position, Vector3.up)); speakerB.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(speakerA.transform.position - speakerB.transform.position, Vector3.up)); }
                    Marker = at; break;
                case "target": case "sedate": case "takedown":
                    Retire(o.npc);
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
                case "retrieve": startCount = Fishing.Packages; Fishing.PackageDue = true; { var pp = GameBootstrap.Instance.Player.transform.position; if (Fishing.NearestSpot(pp, 60, out var spot, out _)) Marker = spot; } break;
                case "fish": startCount = Fishing.Caught; { var pp = GameBootstrap.Instance.Player.transform.position; if (Fishing.NearestSpot(pp, 60, out var spot, out _)) Marker = spot; } break;
                case "tag": startCount = GameState.Tags.Count; tagArea = hasAnchor ? at : (Vector3?)null; if (hasAnchor) Marker = at; break;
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

        static bool CanTalkTo(PlayerController player, Transform contact)
        {
            if (!player || !contact || player.InputLocked || player.Frozen || player.Flying ||
                MainMenu.Open || PlayerVehicle.Driving || Cursor.lockState != CursorLockMode.Locked) return false;
            var delta = contact.position - player.transform.position;
            if (Mathf.Abs(delta.y) > 1.2f || Flat(delta) >= 2.8f) return false;
            var eye = player.cameraTarget ? player.cameraTarget.position : player.transform.position + Vector3.up * 1.5f;
            var line = contact.position + Vector3.up * 1.35f - eye;
            if (!Physics.Raycast(eye, line.normalized, out var hit, line.magnitude,
                PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore)) return true;
            return hit.transform == contact || hit.transform.IsChildOf(contact);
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
            if (myPrompt != null && Current == null && GameState.Prompt == myPrompt) { GameState.Prompt = ""; myPrompt = null; }
            UpdateGivers(p); UpdateJobs(p);
            if (Current == null || busy || Step < 0 || Step >= Current.objectives.Length || Dialogue.Active || Cinematics.Playing) return;
            if (me != null && me.dead) { NoDeathBroken(); Fail("You died."); return; }
            var o = Current.objectives[Step]; float dist = Marker.HasValue ? Flat(Marker.Value - p) : 0;
            if (myPrompt != null && GameState.Prompt == myPrompt) GameState.Prompt = ""; myPrompt = null;   // clear only our own prompt; fishing etc. set theirs
            switch (o.type)
            {
                case "goto": if (dist < o.radius) Next(); break;
                case "enter": if (dist < 2.5f || Clubs.Containing(p) != null && o.anchor.Contains("Club")) Next(); break;
                case "talk":
                    if (contact == null) { Next(); break; }
                    if (CanTalkTo(pc, contact.transform))
                    {
                        GameState.Prompt = myPrompt = $"E · Talk to {contact.displayName}";
                        if (Interact() || autoTalk) { autoTalk = false; GameState.Prompt = ""; Dialogue.Instance.Play(o.conversation, contact.gameObject, flag => Next()); }
                    }
                    break;
                case "outbreak":
                    {
                        if (protectee != null && protectee.Dead) { Fail($"{o.npcName ?? "They"} didn't make it."); break; }
                        if (horde == null) { Next(); break; }
                        ObjectiveText = $"{baseText}  ({Mathf.Min(horde.killed, o.count)}/{o.count})";
                        if (horde.Alive > 0 && horde.Alive <= 3) Marker = horde.NearestAlive(p);   // the stragglers: point at them
                        if (horde.Done || horde.killed >= o.count && horde.Alive == 0 && horde.virtualCount == 0) Next();
                        break;
                    }
                case "kill": { int alive = 0; foreach (var n in spawned) if (n && n.role == MissionNPC.Role.Hostile && !n.Dead) alive++; ObjectiveText = $"{baseText}  ({startCount - alive}/{startCount})"; if (alive == 0) Next(); break; }
                case "target":
                    if (mark == null || mark.Dead) { if (!string.IsNullOrEmpty(o.npc)) { GameState.SetFlag("eliminated:" + (o.label ?? o.npc)); } Next(); }
                    else { Marker = mark.transform.position; if (Flat(mark.transform.position - p) < 30 && !mark.alerted) foreach (var n in spawned) if (n && n.role == MissionNPC.Role.Hostile) { } }
                    break;
                case "sedate": case "takedown":
                    if (mark == null) { Next(); break; }
                    Marker = mark.transform.position;
                    if (mark.sedated) { Next(); break; }
                    if (mark.Dead) { if (o.type == "takedown" && mark.takenDown) { Next(); break; } Fail(o.type == "takedown" ? "Somebody else got to them first." : "The mark is dead. The client wanted them alive."); break; }
                    var toMark = mark.transform.position - p; bool behind = Vector3.Dot(mark.transform.forward, toMark.normalized) > 0.35f;
                    if (Flat(toMark) < 1.8f && !mark.alerted)
                    {
                        GameState.Prompt = myPrompt = behind ? (o.type == "takedown" ? "E · Silent takedown (from behind)" : "E · Sedate (from behind)") : "Get behind them";
                        if (behind && Interact()) { if (o.type == "takedown") { mark.Takedown(); GameState.ShowBanner("Clean.", 2); } else { mark.Sedate(); GameState.ShowBanner("Sedated", 2); } Sfx.Ui(300); }
                    }
                    break;
                case "collect":
                    if (pickup == null) { Next(); break; }
                    pickup.transform.Rotate(0, 90 * Time.deltaTime, 0);
                    if (Flat(pickup.transform.position - p) < 2.2f) { GameState.Prompt = myPrompt = $"E · Take {o.label}"; if (Interact()) { Destroy(pickup); pickup = null; GameState.Prompt = ""; Sfx.Ui(1300); Next(); } }
                    break;
                case "escape": { float away = Flat(p - escapeFrom); ObjectiveText = $"{baseText}  ({Mathf.Min(away, o.radius):F0}/{o.radius:F0} m)"; if (away > o.radius && (!o.undetected || Police.Wanted == 0)) Next(); break; }
                case "fish": ObjectiveText = $"{baseText}  ({Fishing.Caught - startCount}/{o.count})"; if (Fishing.Caught - startCount >= o.count) Next(); break;
                case "retrieve": ObjectiveText = Fishing.PackageDue ? baseText : baseText + "  ✓"; if (Fishing.Packages > startCount) Next(); break;
                case "tag":
                {
                    // with an anchor, only walls inside that area count (e.g. "three walls in Dogs territory")
                    int n = 0; for (int i = startCount; i < GameState.Tags.Count; i++) { var t = GameState.Tags[i]; if (!tagArea.HasValue || Flat(new Vector3(t.x, 0, t.z) - tagArea.Value) < o.radius) n++; }
                    ObjectiveText = $"{baseText}  ({n}/{o.count})"; if (n >= o.count) Next(); break;
                }
                case "wait": if (Time.time > waitUntil) Next(); break;
                case "hack":
                {
                    int done = 0, nearest = -1; float nd = 1e9f;
                    for (int i = 0; i < terminals.Count; i++) { if (hackProgress[i] >= 1) { done++; continue; } float d = Flat(terminals[i].transform.position - p); if (d < nd) { nd = d; nearest = i; } }
                    ObjectiveText = $"{baseText}  ({done}/{terminals.Count})";
                    if (done >= terminals.Count) { Next(); break; }
                    Marker = terminals[nearest].transform.position;
                    if (nd < 1.8f)
                    {
                        float need = o.seconds > 0 ? o.seconds : 4; bool holding = GameInput.Interact.IsPressed() || Time.time < TestHoldUntil;
                        hackProgress[nearest] = holding ? Mathf.Min(1, hackProgress[nearest] + Time.deltaTime / need) : Mathf.Max(0, hackProgress[nearest] - Time.deltaTime * 0.5f);
                        GameState.Prompt = myPrompt = hackProgress[nearest] >= 1 ? "Node open" : $"Hold E · Hack the node  {hackProgress[nearest] * 100:F0}%";
                        if (hackProgress[nearest] >= 1) { Sfx.Ui(1600); GameState.ShowBanner($"NODE {done + 1}/{terminals.Count} OPEN", 2); var r = terminals[nearest].GetComponentInChildren<Light>(); if (r) r.color = new Color(0.2f, 1f, 0.4f); }
                    }
                    break;
                }
                case "eavesdrop":
                {
                    if (speakerA == null || speakerA.Dead) { Fail("There's nobody left to listen to."); break; }
                    var conv = StoryFile.Load().Conversation(o.conversation); int total = conv != null ? conv.lines.Length : 1;
                    float need = o.seconds > 0 ? o.seconds : 18; float range = o.radius > 6 ? o.radius : 10;
                    bool inRange = Flat(speakerA.transform.position - p) < range;
                    if (inRange) eavesdrop += Time.deltaTime;
                    int shouldHear = Mathf.Min(total, Mathf.FloorToInt(eavesdrop / need * total + 0.001f) + (inRange ? 1 : 0));
                    if (conv != null && inRange && shouldHear > heardLines) { var L = conv.lines[Mathf.Min(heardLines, total - 1)]; ShowBark(L.speaker, L.text); heardLines = shouldHear; }
                    ObjectiveText = inRange ? $"{baseText}  ({Mathf.Min(100, eavesdrop / need * 100):F0}%)" : $"{baseText} , get within earshot ({range:F0} m), stay unseen";
                    if (eavesdrop >= need) { GameState.ShowBanner("Heard enough.", 2); Next(); }
                    break;
                }
            }
            if (o.undetected && Police.Wanted > 0 && o.type != "escape") { Fail("The police got involved. Too loud."); }
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }

        void Next()
        {
            if (busy) return;
            var o = Current != null && Step >= 0 && Step < Current.objectives.Length ? Current.objectives[Step] : null;
            Debug.Log($"[mission] {Current?.id} step {Step} ({o?.type}) done");
            // people from a finished listening step stop watching (they were only there to be overheard)
            if (o != null && o.type == "eavesdrop") foreach (var sp in new[] { speakerA, speakerB }) if (sp && !sp.alerted) { sp.role = MissionNPC.Role.Neutral; sp.onAlarm = null; }
            StartCoroutine(Advance());
        }

        void Complete()
        {
            var m = Current; GameState.Completed.Add(m.id); GameState.Record(m.id); GameState.Cash += m.rewardCash;
            if (m.rep != null) foreach (var r in m.rep) GameState.AddRep(r.faction, r.delta);
            GameState.ShowBanner($"MISSION COMPLETE · {m.title}  +${m.rewardCash}", 5); Sfx.Ui(1500);
            { var sb = new System.Text.StringBuilder(); if (m.rep != null) foreach (var r in m.rep) sb.Append($"{Factions.Name(r.faction)} {(r.delta >= 0 ? "+" : "")}{r.delta}   "); var c0 = StoryFile.Load().Campaign(m.campaign);
              int i0 = c0 != null ? System.Array.IndexOf(c0.missions, m.id) : -1; string nx = m.next ?? (c0 != null && i0 >= 0 && i0 + 1 < c0.missions.Length ? c0.missions[i0 + 1] : null); var nm = nx != null ? StoryFile.Load().Mission(nx) : null;
              doneTitle = m.title; doneReward = $"+${m.rewardCash}" + (sb.Length > 0 ? "    Reputation: " + sb : ""); doneNext = nm != null ? $"Next: {nm.title}" : (m.category == "side" ? "Back to your own story" : "That's all of this story written so far"); doneUntil = Time.time + 7; }
            ObjectiveText = ""; Marker = null; SetBeam(null);
            StartCoroutine(Cleanup(8));
            System.Action next = () =>
            {
                var c = StoryFile.Load().Campaign(m.campaign); string nid = m.next;
                if (string.IsNullOrEmpty(nid) && c != null) { int i = System.Array.IndexOf(c.missions, m.id); if (i >= 0 && i + 1 < c.missions.Length) nid = c.missions[i + 1]; }
                // a side job finished: pick the player's own campaign back up where it was
                if (string.IsNullOrEmpty(nid) && m.category == "side") nid = NextInCampaign();
                Current = null; GameState.Save(0, true);
                System.Action go = () => { if (!string.IsNullOrEmpty(nid)) StartCoroutine(BeginLater(nid)); else ObjectiveText = "To be continued · free roam"; };
                var ev = DueEvent(); if (ev != null) PlayEvent(ev, go); else go();
            };
            if (!string.IsNullOrEmpty(m.onComplete) && Cinematics.Instance) Cinematics.Instance.Play(m.onComplete, next); else next();
        }

        IEnumerator BeginLater(string id) { yield return new WaitForSeconds(6); Begin(id); }
        IEnumerator Cleanup(float s) { var list = new List<MissionNPC>(spawned); list.AddRange(companions); spawned.Clear(); companions.Clear(); yield return new WaitForSeconds(s); foreach (var n in list) if (n) Destroy(n.gameObject); }

        // An earlier step's copy of the same person (e.g. the man you overheard) steps out before the next scene with him.
        void Retire(string character)
        {
            if (string.IsNullOrEmpty(character)) return;
            foreach (var n in new List<MissionNPC>(spawned)) if (n && n != contact && n.role != MissionNPC.Role.Companion && n.actor.characterId == character) { spawned.Remove(n); if (n == speakerA) speakerA = null; if (n == speakerB) speakerB = null; Destroy(n.gameObject); }
        }

        // Directions use real cross streets so players learn the Miami grid: "Get to the drop, NW 3rd Ave & NW 8th St".
        public static string Where(string text, string anchor)
        {
            if (string.IsNullOrEmpty(anchor) || string.IsNullOrEmpty(text) || anchor == "player" || anchor.StartsWith("skydeck") || anchor == "yacht") return text;
            if (!Anchors.Resolve(anchor, out var at, out _)) return text; var x = StreetNames.CrossStreets(at); return x == null ? text : text + "  ·  " + x;
        }
        // Lines can say {at:<anchor>} and it becomes the cross streets of that place, e.g. "NW 3rd Ave and NW 8th St".
        public static string Expand(string text)
        {
            if (string.IsNullOrEmpty(text) || !text.Contains("{at:")) return text;
            return System.Text.RegularExpressions.Regex.Replace(text, @"\{at:([^}]+)\}", m => { if (!Anchors.Resolve(m.Groups[1].Value, out var p, out _)) return "there"; var x = StreetNames.CrossStreets(p); return x == null ? "there" : x.Replace(" & ", " and "); });
        }

        string NextInCampaign() { var c = GameState.Campaign != null ? StoryFile.Load().Campaign(GameState.Campaign) : null; if (c == null) return null; foreach (var id in c.missions) if (!GameState.Completed.Contains(id)) return id; return null; }

        static bool Met(string[] req) { if (req == null) return true; foreach (var r in req) if (!GameState.Done(r)) return false; return true; }

        // Cross-story events: once everything an event needs has happened somewhere in the city's history, it plays (once).
        StoryEvent DueEvent() { var evs = StoryFile.Load().events; if (evs == null) return null; foreach (var e in evs) if (!GameState.World.Contains("event:" + e.id) && Met(e.requires)) return e; return null; }
        void PlayEvent(StoryEvent e, System.Action then) { GameState.Record("event:" + e.id); GameState.SetFlag("event:" + e.id); if (!string.IsNullOrEmpty(e.banner)) GameState.ShowBanner(e.banner, 5); if (!string.IsNullOrEmpty(e.cinematic) && Cinematics.Instance) Cinematics.Instance.Play(e.cinematic, then); else then(); }
        public string EventStatus() { var sb = new System.Text.StringBuilder(); foreach (var e in StoryFile.Load().events ?? new StoryEvent[0]) sb.Append($"{e.id}: {(GameState.World.Contains("event:" + e.id) ? "played" : Met(e.requires) ? "due" : "waiting")}; "); return sb.ToString(); }

        // Red Notice: dying even once breaks the no-death run, and that is recorded for good.
        void NoDeathBroken()
        {
            var c = GameState.Campaign != null ? StoryFile.Load().Campaign(GameState.Campaign) : null; if (c == null || !c.noDeath) return;
            if (!GameState.Flag(c.id + ":died")) { GameState.SetFlag(c.id + ":died"); GameState.Record(c.id + ":died"); GameState.ShowBanner("NO-DEATH RUN FAILED · it stays on the record", 6); GameState.Save(0, true); }
        }

        GameObject MakeTerminal(Vector3 at)
        {
            var root = new GameObject("Hack Node"); root.transform.position = at;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube); post.transform.SetParent(root.transform, false); post.transform.localPosition = new Vector3(0, 0.6f, 0); post.transform.localScale = new Vector3(0.5f, 1.2f, 0.3f);
            var face = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(face.GetComponent<Collider>()); face.transform.SetParent(root.transform, false); face.transform.localPosition = new Vector3(0, 0.95f, -0.16f); face.transform.localScale = new Vector3(0.4f, 0.3f, 0.02f);
            var wa = WorldAssets.Instance; if (wa) { post.GetComponent<Renderer>().sharedMaterial = wa.metalDark; face.GetComponent<Renderer>().sharedMaterial = wa.hologram ? wa.hologram : wa.signalAmber; }
            var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0, 1.1f, -0.5f); l.type = LightType.Point; l.color = new Color(0.2f, 0.7f, 1f); l.range = 4; l.intensity = 120;
            return root;
        }

        // ---- side missions: givers stand in the world while you're between jobs ----
        void UpdateGivers(Vector3 p)
        {
            if (Time.time > nextGiverCheck)
            {
                nextGiverCheck = Time.time + 1.5f; var story = StoryFile.Load();
                foreach (var m in story.missions ?? new Mission[0])
                {
                    if (string.IsNullOrEmpty(m.giver)) continue;
                    bool want = Current == null && !GameState.Done(m.id) && Met(m.requires) && (string.IsNullOrEmpty(m.character) || m.character == GameBootstrap.Instance.CharacterId);
                    givers.TryGetValue(m.id, out var g);
                    if (want && g == null && Anchors.Resolve(m.giverAnchor, out var at, out var fr) && Flat(at - p) < 150 && (CityStreamer.Instance == null || CityStreamer.Instance.HasGroundNear(at)))
                    {
                        // a character who already lives there (Omar on the Skydeck) offers the job himself; otherwise one is placed
                        Transform resident = null; foreach (var a in Actor.All) if (a && a.characterId == m.giver && !a.GetComponent<MissionNPC>() && Flat(a.transform.position - at) < 60) { resident = a.transform; break; }
                        if (resident) { givers[m.id] = new Giver { t = resident, name = m.giverName }; }
                        else { var n = MissionNPC.Spawn(m.giver, at, Yaw(fr), MissionNPC.Role.Neutral, Factions.Civilian, m.giverName, transform); if (n) { n.actor.invincible = true; givers[m.id] = new Giver { t = n.transform, name = m.giverName, spawned = true }; } }
                    }
                    else if (g != null && (g.t == null || !want || Flat(g.t.position - p) > 220)) { if (g.spawned && g.t) Destroy(g.t.gameObject); givers.Remove(m.id); }
                }
            }
            if (Current != null || Dialogue.Active || Cinematics.Playing) return;
            foreach (var kv in givers)
            {
                var g = kv.Value; if (g == null || !CanTalkTo(GameBootstrap.Instance.Player, g.t)) continue;
                var m = StoryFile.Load().Mission(kv.Key);
                GameState.Prompt = myPrompt = $"E · {g.name}: \"{m.title}\"";
                if (Interact()) { GameState.Prompt = ""; var id = m.id; var who = g.t; if (!string.IsNullOrEmpty(m.giverConversation)) Dialogue.Instance.Play(m.giverConversation, who.gameObject, f => StartSide(id)); else StartSide(id); }
                break;
            }
        }
        void StartSide(string id) { foreach (var g in givers.Values) if (g.spawned && g.t) Destroy(g.t.gameObject); givers.Clear(); Begin(id); }
        public string GiverStatus() { var sb = new System.Text.StringBuilder(); foreach (var kv in givers) if (kv.Value.t) sb.Append($"{kv.Key}@{kv.Value.t.position}{(kv.Value.spawned ? "" : " (resident)")}; "); return sb.Length == 0 ? "none" : sb.ToString(); }
        public bool GoGiver() { foreach (var g in givers.Values) if (g.t) { var gb = GameBootstrap.Instance; gb.Player.Teleport(g.t.position + g.t.forward * 1.6f, g.t.eulerAngles.y + 180); return true; } return false; }
        class Giver { public Transform t; public string name; public bool spawned; }

        // ---- discoverable jobs: what the player can start right now, for the minimap, the full map and start points ----
        public class Job { public string id, title, who, lead, campaign; public Vector3 at; public bool story; }   // lead set = another character's story (starting it switches to them)
        public readonly List<Job> Jobs = new List<Job>();
        float nextJobs; bool autoTalk; string doneTitle, doneReward, doneNext; float doneUntil; GameObject ring;
        readonly Dictionary<string, Vector3> jobPos = new Dictionary<string, Vector3>();
        public static bool TestStartNearest;   // test hook: acts as E on the nearest story start point

        public Campaign PlayerCampaign()
        {
            var story = StoryFile.Load(); var who = GameBootstrap.Instance ? GameBootstrap.Instance.CharacterId : null;
            var c = GameState.Campaign != null ? story.Campaign(GameState.Campaign) : null; if (c != null && c.lead == who) return c;
            foreach (var x in story.campaigns ?? new Campaign[0]) if (x.lead == who) return x; return null;
        }
        string NextOf(Campaign c) { if (c == null) return null; foreach (var id in c.missions) if (!GameState.Completed.Contains(id)) { var m = StoryFile.Load().Mission(id); return m != null && Met(m.requires) ? id : null; } return null; }
        bool JobAt(string key, string anchor, out Vector3 at)
        {
            if (jobPos.TryGetValue(key, out at)) return true;
            if (!Anchors.Resolve(anchor, out at, out _)) return false; jobPos[key] = at; return true;
        }

        void UpdateJobs(Vector3 p)
        {
            if (Time.time >= nextJobs)
            {
                nextJobs = Time.time + 2f; Jobs.Clear();
                if (Current == null && Failed == null)
                {
                    var story = StoryFile.Load(); var who = GameBootstrap.Instance.CharacterId; var cast = Characters.CharacterCatalog.Instance;
                    foreach (var m in story.missions ?? new Mission[0])
                        if (!string.IsNullOrEmpty(m.giver) && !GameState.Done(m.id) && Met(m.requires) && (string.IsNullOrEmpty(m.character) || m.character == who) && JobAt(m.id, m.giverAnchor, out var at))
                            Jobs.Add(new Job { id = m.id, title = m.title, who = m.giverName, at = at });
                    var c = PlayerCampaign(); var nid = NextOf(c); var nm = nid != null ? story.Mission(nid) : null;
                    if (nm != null)
                    {
                        // where the story picks up: the first person you meet, or the campaign's opening spot
                        var o0 = nm.objectives != null && nm.objectives.Length > 0 ? nm.objectives[0] : null;
                        string anchor = o0 != null && !string.IsNullOrEmpty(o0.anchor) && o0.type != "tag" ? o0.anchor : c.startAnchor;
                        if (string.IsNullOrEmpty(anchor) || anchor == "player") anchor = c.startAnchor;
                        if (!string.IsNullOrEmpty(anchor) && anchor != "player" && JobAt(nm.id, anchor, out var at))
                            Jobs.Add(new Job { id = nm.id, title = nm.title, story = true, at = at, who = o0 != null && o0.type == "talk" ? (o0.npcName ?? cast?.Get(o0.npc)?.displayName ?? o0.npc) : c.title });
                    }
                    // Every other playable crew's story is out there too: its start shows on the map, and stepping into it offers
                    // to play as that character (the city's history decides which of their missions is next).
                    foreach (var oc in story.campaigns ?? new Campaign[0])
                    {
                        if (oc == c || oc.lead == who || oc.missions == null) continue; var ch = Canon.Character(oc.lead); if (ch == null || !ch.playable || ch.godTier) continue;
                        Mission om = null; foreach (var id in oc.missions) if (!GameState.Done(id)) { var mm = story.Mission(id); if (mm != null && Met(mm.requires)) om = mm; break; }
                        if (om == null) continue; string oa = string.IsNullOrEmpty(oc.startAnchor) || oc.startAnchor == "player" ? null : oc.startAnchor;
                        if (oa != null && JobAt("start:" + oc.id, oa, out var oat))
                        {
                            // two crews can share a spot (Proph and Joshua at the yacht): keep their rings apart
                            for (int k = 0; k < 6; k++) { bool clash = false; foreach (var j in Jobs) if (j.story && Flat(j.at - oat) < 3.5f) clash = true; if (!clash) break; oat += new Vector3(4, 0, 0); jobPos["start:" + oc.id] = oat; }
                            Jobs.Add(new Job { id = om.id, title = om.title, story = true, at = oat, lead = oc.lead, campaign = oc.id, who = Canon.NameOf(oc.lead) });
                        }
                    }
                }
            }
            // a gold ring on the ground marks a story start within sight; step in and press E
            Job near = null; float best = float.MaxValue; foreach (var j in Jobs) if (j.story) { float d = Flat(j.at - p); if (d < best) { best = d; near = j; } }
            if (near != null && TestStartNearest && Current == null && best >= 2.6f) { TestStartNearest = false; var gb = GameBootstrap.Instance; gb.Player.Teleport(Anchors.Ground(near.at) + Vector3.up * 0.3f, gb.Player.Yaw); return; }
            if (near != null && best > 70) near = null;
            if (near != null)
            {
                if (ring == null)
                {
                    ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(ring.GetComponent<Collider>()); ring.name = "Story Start"; ring.layer = 2;
                    var wa = WorldAssets.Instance; if (wa) ring.GetComponent<Renderer>().sharedMaterial = wa.signalAmber; ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    ring.transform.localScale = new Vector3(2.4f, 0.015f, 2.4f);
                }
                ring.SetActive(true); ring.transform.position = Anchors.Ground(near.at) + Vector3.up * 0.04f;
                if (Current == null && !Dialogue.Active && !Cinematics.Playing && best < 2.6f)
                {
                    GameState.Prompt = myPrompt = near.lead == null ? $"E · Start story: \"{near.title}\"" : $"E · Play as {near.who}: \"{near.title}\"";
                    if (Interact() || TestStartNearest) { TestStartNearest = false; GameState.Prompt = ""; if (near.lead == null) StartStory(near.id); else MainMenu.Launch(near.lead, near.campaign); }
                }
            }
            else if (ring) ring.SetActive(false);
        }

        // Start a story mission from its start point: the campaign's intro the first time, then the mission. If it opens with a
        // conversation right here, it begins straight away instead of asking for E twice.
        public void StartStory(string id)
        {
            var m = StoryFile.Load().Mission(id); if (m == null) return; var c = StoryFile.Load().Campaign(m.campaign);
            GameState.Campaign = m.campaign; if (ring) ring.SetActive(false); Jobs.Clear(); nextJobs = Time.time + 3;
            var o0 = m.objectives != null && m.objectives.Length > 0 ? m.objectives[0] : null; autoTalk = o0 != null && o0.type == "talk";
            bool intro = c != null && !string.IsNullOrEmpty(c.intro) && c.missions.Length > 0 && c.missions[0] == id && !GameState.Flag("intro:" + c.id) && Cinematics.Instance;
            bool talk = autoTalk; System.Action go = () => { Begin(id); autoTalk = talk; };   // Begin clears state, so the flag goes on after
            if (intro) { GameState.SetFlag("intro:" + c.id); Cinematics.Instance.Play(c.intro, go); } else go();
        }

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
            terminals.Clear(); hackProgress.Clear(); speakerA = speakerB = null;
            if (horde != null && ScallywagNights.Outbreak.OutbreakManager.Instance) ScallywagNights.Outbreak.OutbreakManager.Instance.EndScripted(horde); horde = null; protectee = null;
            Fishing.PackageDue = false; autoTalk = false; contact = mark = null; pickup = null; SetBeam(null); Marker = null; Failed = null;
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
            if (Time.time < doneUntil && !Dialogue.Active)
            {
                var st = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, richText = true }; var r = new Rect(W / 2 - 330, 150, 660, 96);
                GUI.color = new Color(0, 0, 0, 0.62f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(new Rect(r.x, r.y + 6, r.width, 30), $"<color=#ffd740><b>{doneTitle}</b></color>", new GUIStyle(st) { fontSize = 22 });
                GUI.Label(new Rect(r.x, r.y + 36, r.width, 26), doneReward, st); GUI.Label(new Rect(r.x, r.y + 62, r.width, 26), $"<color=#9fe8ff>{doneNext}</color>", st);
            }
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
            if (c != null && c.noDeath) sb.Append(GameState.Flag(c.id + ":died") ? "\n<color=#ff6b6b>No-death run: FAILED (recorded)</color>\n" : "\n<color=#7cff9a>No-death run: intact</color>\n");
            if (c != null && c.targets != null && c.targets.Length > 0) { sb.Append("<b>The list</b>  (Bully and Papo are never on it)\n"); foreach (var t in c.targets) sb.Append((GameState.Flag("eliminated:" + t) ? "<color=#7cff9a>✗</color> " : "   ") + Canon.NameOf(t) + "    "); sb.Append("\n"); }
            var sides = new System.Text.StringBuilder(); foreach (var m in story.missions ?? new Mission[0]) if (!string.IsNullOrEmpty(m.giver) && !GameState.Done(m.id) && Met(m.requires) && (string.IsNullOrEmpty(m.character) || m.character == GameBootstrap.Instance.CharacterId)) sides.Append($"   {m.title}, ask {m.giverName}\n");
            if (sides.Length > 0) sb.Append("\n<b>Side jobs around the city</b>\n").Append(sides);
            sb.Append("\n<b>Reputation</b>\n");
            foreach (var f in new[] { Factions.Scallywags, Factions.OchoKings, Factions.Dogs, Factions.OTBoys, Factions.Dragons, Factions.Police, Factions.Outlanders }) sb.Append($"{Factions.Name(f)}: {GameState.Rep(f)}    ");
            sb.Append($"\n\n<b>Fish caught</b>: {Fishing.Caught} ({Fishing.Species} species)    <b>Vibes tags</b>: {GameState.Tags.Count}/100    <b>Cash</b>: ${GameState.Cash}");
            GUI.Label(new Rect(r.x + 24, r.y + 60, r.width - 48, r.height - 80), sb.ToString(), b);
        }
    }
}

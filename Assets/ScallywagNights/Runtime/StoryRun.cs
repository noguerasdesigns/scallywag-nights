// Automated story runner: plays missions start to finish through the same test hooks a tester would use
// (teleport to the objective, press E, hold E, answer dialogue, skip cinematics) and audits every element each
// objective spawns: is the person there with a visible model, standing on ground, not inside a wall; is the pickup or
// node above ground and visible; did the horde rise. Results go to Bridge/storyrun.txt.
//   exec ScallywagNights.StoryRun.Start bb_01            one mission
//   exec ScallywagNights.StoryRun.Start all              every mission in story.json, in campaign order, then the side jobs
//   exec ScallywagNights.StoryRun.Status / Stop
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ScallywagNights.Story;
using ScallywagNights.Game;
using ScallywagNights.Player;

namespace ScallywagNights
{
    public class StoryRun : MonoBehaviour
    {
        static StoryRun inst; static readonly StringBuilder log = new StringBuilder(); static string state = "idle";
        public static readonly List<string> Results = new List<string>();
        readonly Queue<string> queue = new Queue<string>();

        public static string Start(string what)
        {
            if (GameBootstrap.Instance == null || Missions.Instance == null) return "not playing";
            if (inst) Destroy(inst.gameObject);
            Diagnostics.Overview(0, -1, 0, 0, 0);   // camera and city streaming follow the player again (a parked overview camera unloads collision elsewhere)
            log.Clear(); Results.Clear();
            inst = new GameObject("StoryRun").AddComponent<StoryRun>();
            var s = StoryFile.Load();
            if (what == "all") { foreach (var c in s.campaigns) foreach (var m in c.missions) inst.queue.Enqueue(m); foreach (var m in s.missions) if (m.category == "side") inst.queue.Enqueue(m.id); }
            else foreach (var id in what.Split(',')) inst.queue.Enqueue(id.Trim());
            inst.StartCoroutine(inst.RunAll()); return "running " + inst.queue.Count + " missions";
        }
        public static string Stop() { if (inst) Destroy(inst.gameObject); state = "stopped"; Flush(); return "stopped"; }
        public static string Status() => state + " | " + string.Join(" ; ", Results);
        public static string Log() => log.ToString();

        static void W(string line) { log.AppendLine($"[{Time.time:F0}] {line}"); Debug.Log("[storyrun] " + line); Flush(); }
        static void Flush() { try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "../Bridge/storyrun.txt"), log.ToString()); } catch { } }

        IEnumerator RunAll()
        {
            while (queue.Count > 0) { var id = queue.Dequeue(); yield return Run(id); yield return new WaitForSeconds(1); }
            state = "finished"; W("ALL DONE: " + string.Join(" ; ", Results));
        }

        static Missions M => Missions.Instance;
        static PlayerController P => GameBootstrap.Instance.Player;

        IEnumerator Run(string id)
        {
            var mission = StoryFile.Load().Mission(id); if (mission == null) { Results.Add(id + " MISSING"); W(id + ": not in story.json"); yield break; }
            while (Cinematics.Playing || Dialogue.Active) { Cinematics.Instance?.Skip(); Dialogue.Instance?.TestNext(1); yield return new WaitForSeconds(0.3f); }
            if (mission.campaign != "side") GameState.Campaign = mission.campaign;
            Police.Clear(); state = "running " + id; W($"=== {id} '{mission.title}' ({mission.objectives.Length} objectives)");
            M.Begin(id);
            int lastStep = -2, retries = 0; float stepStart = Time.time, lastAct = 0; int tagSkip = 0; bool audited = false; float fishSpotAt = -99;
            while (true)
            {
                yield return new WaitForSeconds(0.25f);
                if (Cinematics.Playing) { Cinematics.Instance.Skip(); continue; }
                if (Dialogue.Active) { Dialogue.Instance.TestNext(1); yield return new WaitForSeconds(0.2f); continue; }
                if (M.Current == null || M.Current.id != id)
                {
                    bool ok = GameState.Completed.Contains(id);
                    Results.Add(id + (ok ? " PASS" : " ENDED?")); W($"{id}: {(ok ? "COMPLETE" : "ended without completing")} after {Time.time - stepStart:F0}s on last step");
                    // let the end cinematic and any follow-on start play out, then take control back
                    for (float t = 0; t < 8; t += 0.3f) { if (Cinematics.Playing) Cinematics.Instance.Skip(); if (Dialogue.Active) Dialogue.Instance.TestNext(1); yield return new WaitForSeconds(0.3f); }
                    M.Abandon(); yield break;
                }
                if (M.Failed != null)
                {
                    W($"{id} step {M.Step}: FAILED '{M.Failed}'"); if (++retries > 2) { Results.Add($"{id} FAIL@{M.Step} {M.Failed}"); M.Abandon(); yield break; }
                    Police.Clear(); M.Retry(); lastStep = -2; yield return new WaitForSeconds(1); continue;
                }
                if (M.Step < 0 || M.Step >= M.Current.objectives.Length) continue;
                var o = M.Current.objectives[M.Step];
                if (M.Step != lastStep) { lastStep = M.Step; stepStart = Time.time; audited = false; tagSkip = 0; W($"{id} step {M.Step} {o.type} '{o.text}' anchor {o.anchor ?? "-"} marker {(M.Marker.HasValue ? M.Marker.Value.ToString("F0") : "-")}"); if (o.undetected) Police.Clear(); }
                if (Time.time - stepStart > 120 + (o.type == "retrieve" ? o.count * 25 : 0) + (o.type == "dock" ? 180 : 0)) { W($"{id} step {M.Step}: STALLED 120s · {Audit(o)} · objective '{M.ObjectiveText}' prompt '{GameState.Prompt}'"); Results.Add($"{id} STALL@{M.Step} {o.type}"); M.Abandon(); yield break; }
                if (M.Busy)   // waiting for the player to come within 160 m of the objective
                { if (M.Marker.HasValue && (P.transform.position - M.Marker.Value).magnitude > 120 && Time.time - lastAct > 2) { lastAct = Time.time; var off = P.transform.position - M.Marker.Value; off.y = 0; Go(Anchors.Footway(M.Marker.Value + off.normalized * 60), 0); } continue; }
                if (!audited && Time.time - stepStart > 1.5f) { audited = true; W($"   audit: {Audit(o)}"); }
                Cursor.lockState = CursorLockMode.Locked;
                if (Time.time - lastAct < 1f) continue; lastAct = Time.time;
                // out of the truck for anything that isn't a drive
                bool drive = o.type == "goto" && o.item == "drive";
                if (PlayerVehicle.Driving && !drive) { PlayerVehicle.TestToggle = true; continue; }
                if (drive)
                {
                    var tr = BoxTruck.Instance;
                    if (!PlayerVehicle.Driving) { if (tr) { Go(tr.transform.position + tr.transform.right * 2.4f, P.Yaw); PlayerVehicle.TestToggle = true; } }
                    else if (M.Marker.HasValue && PlayerVehicle.Instance) { var f = Anchors.Footway(M.Marker.Value); PlayerVehicle.Instance.TestPlace(Anchors.Ground(f + Vector3.up * 2), P.Yaw); }
                    continue;
                }
                switch (o.type)
                {
                    case "load": if (M.Marker.HasValue) { if (Flat(M.Marker.Value - P.transform.position) > 1.8f) Go(M.Marker.Value - (M.Marker.Value - P.transform.position).normalized * 1.2f, P.Yaw); else Missions.TestInteract = true; } break;
                    case "dock": break;
                    case "goto": case "enter":
                        if (o.anchor != null && o.anchor.TrimStart('~').StartsWith("skydeck") && World.Skydeck.Instance && M.Marker.HasValue && (M.Marker.Value - World.Skydeck.Instance.LobbyDoor).sqrMagnitude < 1)
                        { if (Flat(M.Marker.Value - P.transform.position) > 2) Go(M.Marker.Value, P.Yaw); else { World.Skydeck.TestRide = true; W("   pressed G at the lobby elevator"); } break; }
                        if (M.Marker.HasValue) Go(Time.time - stepStart > 4 ? M.Marker.Value : Anchors.Footway(M.Marker.Value), P.Yaw); break;
                    case "talk":
                    {
                        var c = M.Contact; if (!c) break;
                        if (Flat(c.transform.position - P.transform.position) > 2.2f) { var f = c.transform.forward; Go(c.transform.position + f * 1.5f, c.transform.eulerAngles.y + 180); }
                        else { P.Yaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(c.transform.position - P.transform.position, Vector3.up)).eulerAngles.y; Missions.TestInteract = true; }
                        if (Time.time - stepStart > 20 && Time.time - stepStart < 21.1f) W($"   talk stuck: prompt '{GameState.Prompt}' dist {Flat(c.transform.position - P.transform.position):F1} dy {c.transform.position.y - P.transform.position.y:F2} los {Los(c.transform)}");
                        break;
                    }
                    case "rob": Diagnostics.KillHostiles(); break;
                    case "kill": case "target":
                    {
                        Vector3? near = null; foreach (var n in M.Spawned) if (n && !n.Dead && (n.role == MissionNPC.Role.Hostile || n.role == MissionNPC.Role.Target)) { near = n.transform.position; break; }
                        if (near.HasValue && Flat(near.Value - P.transform.position) > 25) Go(Anchors.Footway(near.Value), P.Yaw);
                        else if (Time.time - stepStart > 3) Diagnostics.KillHostiles();
                        break;
                    }
                    case "outbreak":
                    {
                        var h = M.Horde; if (M.Marker.HasValue && Flat(M.Marker.Value - P.transform.position) > 30) Go(Anchors.Footway(M.Marker.Value), P.Yaw);
                        if (h != null && Time.time - stepStart > 3) { var om = ScallywagNights.Outbreak.OutbreakManager.Instance; if (om) om.DevKillAll(); }
                        if (h != null && ((int)(Time.time - stepStart)) % 10 == 0) W($"   horde alive {h.Alive} virtual {h.virtualCount} killed {h.killed} spawned {h.spawned} done {h.Done}");
                        break;
                    }
                    case "hack": if (M.Marker.HasValue) { if (Flat(M.Marker.Value - P.transform.position) > 1.2f) Go(M.Marker.Value + Vector3.back * 0.8f, 0); Missions.TestHoldUntil = Time.time + 1.3f; } break;
                    case "collect": if (M.Pickup) { if (Flat(M.Pickup.transform.position - P.transform.position) > 1.5f) Go(M.Pickup.transform.position + Vector3.back * 1f, 0); else Missions.TestInteract = true; } break;
                    case "escape":
                    {
                        var d = P.transform.position - M.EscapeFrom; d.y = 0; if (d.sqrMagnitude < 1) d = Vector3.forward; d.Normalize();
                        if (Flat(P.transform.position - M.EscapeFrom) < o.radius)
                        {   // walk out along whichever direction has footway beyond the radius (coasts and bays get in the way)
                            for (int k = 0; k < 12; k++) { var dd = Quaternion.Euler(0, k * 30, 0) * d; var f = Anchors.Footway(M.EscapeFrom + dd * (o.radius + 80)); if (Flat(f - M.EscapeFrom) > o.radius + 10) { Go(f, P.Yaw); break; } }
                        }
                        if (o.undetected && Police.Wanted > 0 && Time.time - stepStart > 10) { W($"   escape: wanted {Police.Wanted} won't drop; waiting"); }
                        break;
                    }
                    case "fish": case "retrieve":
                        if (Time.time - fishSpotAt > 30) { fishSpotAt = Time.time; W("   fish spot: " + Diagnostics.FishSpot()); }
                        Activities.Fishing.AutoStrike = true; if (Activities.Fishing.TestState == "Idle") Activities.Fishing.TestPress = true; break;
                    case "tag":
                    {
                        if (M.Marker.HasValue && Flat(M.Marker.Value - P.transform.position) > 150) Go(Anchors.Footway(M.Marker.Value), P.Yaw);
                        else if (Time.time - stepStart > 2 && ((int)(Time.time - stepStart)) % 7 == 0)
                        { var r = Diagnostics.WallSpot(90, tagSkip); tagSkip += 14; W($"   tag wall {r} · {Diagnostics.TagHold(5.5f)}"); }
                        break;
                    }
                    case "eavesdrop":
                        P.SetCrouching(true);
                        if (M.Marker.HasValue && Flat(M.Marker.Value - P.transform.position) > 1.5f) { var a = M.Speaker; Go(M.Marker.Value, a ? Quaternion.LookRotation(Vector3.ProjectOnPlane(a.transform.position - M.Marker.Value, Vector3.up)).eulerAngles.y : P.Yaw); }
                        break;
                    case "takedown": case "sedate":
                        P.SetCrouching(true); if (M.Mark && Flat(M.Mark.transform.position - P.transform.position) > 1.4f) Diagnostics.Behind(1.1f); else Missions.TestInteract = true; break;
                }
            }
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
        static void Go(Vector3 p, float yaw) { var g = Anchors.Ground(p); P.Teleport(g + Vector3.up * 0.15f, yaw); }
        static bool Los(Transform t)
        {
            var eye = P.transform.position + Vector3.up * 1.5f; var line = t.position + Vector3.up * 1.35f - eye;
            if (!Physics.Raycast(eye, line.normalized, out var h, line.magnitude, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore)) return true;
            return h.transform == t || h.transform.IsChildOf(t);
        }

        // Is this thing really there: visible, on the ground, not inside geometry.
        static string Where(Transform t, float height)
        {
            if (!t) return "GONE";
            var p = t.position; var sb = new StringBuilder();
            var rends = t.GetComponentsInChildren<Renderer>(); int vis = 0; foreach (var r in rends) if (r.enabled && r.gameObject.activeInHierarchy) vis++;
            if (vis == 0) sb.Append("NO-MODEL ");
            if (Physics.Raycast(p + Vector3.up * 1.0f, Vector3.down, out var g, 6, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore)) { float dy = p.y - g.point.y; if (Mathf.Abs(dy) > 0.6f) sb.Append($"OFF-GROUND({dy:F1}) "); }
            else sb.Append("NO-GROUND ");
            int inside = 0; foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.5f, p + Vector3.up * Mathf.Max(0.6f, height - 0.3f), 0.22f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(t) && !(c is CharacterController) && c.GetComponentInParent<Actor>() == null) inside++;
            if (inside > 0) sb.Append($"EMBEDDED({inside}) ");
            sb.Append(p.ToString("F0")); return sb.ToString();
        }

        static string Audit(Objective o)
        {
            var sb = new StringBuilder();
            foreach (var n in M.Spawned) if (n) sb.Append($"{n.displayName}[{n.actor.characterId},{n.role}{(n.Dead ? ",dead" : "")}] {Where(n.transform, 1.7f)}; ");
            if (M.Pickup) sb.Append("pickup " + Where(M.Pickup.transform, 0.3f) + "; ");
            for (int i = 0; i < M.Terminals.Count; i++) if (M.Terminals[i]) sb.Append($"node{i} {Where(M.Terminals[i].transform, 1.2f)}; ");
            if (M.Horde != null) sb.Append($"horde alive {M.Horde.Alive} virtual {M.Horde.virtualCount}; ");
            else if (o.type == "outbreak") sb.Append("NO HORDE; ");
            if (o.type == "fish" || o.type == "retrieve") sb.Append(Activities.Fishing.NearestSpot(P.transform.position, 60, out var fs, out _) ? "fish spot " + fs.ToString("F0") : "NO FISHING SPOT WITHIN 60m");
            if ((o.type == "talk" && !M.Contact) || ((o.type == "takedown" || o.type == "target") && !M.Mark) || (o.type == "eavesdrop" && !M.Speaker) || (o.type == "collect" && !M.Pickup) || (o.type == "hack" && M.Terminals.Count == 0))
                sb.Append($"MISSING {o.type} ELEMENT ");
            sb.Append($" player {P.transform.position:F0}"); return sb.ToString();
        }
    }
}

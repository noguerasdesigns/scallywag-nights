using System.Collections.Generic;
// Test hooks used by automated play-mode checks (called through the editor bridge's "exec" command).
using System.Linq;
using UnityEngine;
using ScallywagNights.World;

namespace ScallywagNights
{
    public static class Diagnostics
    {
        public static string Report()
        {
            var gb = GameBootstrap.Instance;
            if (gb == null) return "not playing";
            var p = gb.Player ? gb.Player.transform.position : Vector3.zero;
            var cam = Camera.main ? Camera.main.transform : null;
            var renderers = Object.FindObjectsByType<MeshRenderer>().Length;
            var anim = gb.Player ? gb.Player.animator : null;
            return $"fps {1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):F0} cells {gb.City.LoadedCells} ready {gb.City.InitialAreaReady} renderers {renderers} " +
                   $"player {p} grounded {(gb.Player ? gb.Player.GetComponent<CharacterController>().isGrounded : false)} district {WorldData.Load().ZoneName(p.x, p.z)} " +
                   $"cars {(Traffic.TrafficSystem.Instance ? Traffic.TrafficSystem.Instance.ActiveCars + "/" + Traffic.TrafficSystem.Instance.LaneTotal + " lanes, " + Traffic.TrafficSystem.Instance.SignalCount + " signals, overlaps " + Traffic.TrafficSystem.Instance.Overlaps : "-")} " +
                   $"cam {(cam ? cam.position.ToString() : "none")} fwd {(cam ? cam.forward.ToString() : "")} anim {(anim ? anim.isHuman + " " + anim.GetCurrentAnimatorStateInfo(0).fullPathHash : "none")}";
        }

        // Moves the player (and so the streaming focus) to a Unity-space point.
        public static string Teleport(float x, float z, float yaw)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing";
            gb.Player.Teleport(new Vector3(x, 1, z), yaw);
            return "ok";
        }

        public static string HavanaLook(int n, int shops)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing";
            if (!World.HavanaArchitecture.Spot(gb.Player.transform.position, n, shops != 0, out var at, out var yaw)) return "no facades";
            gb.Player.Teleport(at, yaw); return "ok " + at + " cells detailed " + World.HavanaArchitecture.CellsDetailed;
        }

        public static string Mirror(int enter)
        {
            var gb = GameBootstrap.Instance; var mc = Object.FindFirstObjectByType<World.MirrorCity>(); if (gb == null || mc == null) return "no mirror city";
            if (enter == 0) { mc.TestLeave(gb.Player); return "left -> " + gb.Player.transform.position; }
            if (!mc.Ready) { mc.Prepare(); return "preparing"; }
            mc.TestEnter(gb.Player); return "entering";
        }
        public static string MirrorWhere() { var gb = GameBootstrap.Instance; return gb ? gb.Player.transform.position + " prompt '" + Game.GameState.Prompt + "' mirror " + (World.MirrorCity.ActiveStreet != null) : "none"; }

        public static string Skydeck()
        {
            var gb = GameBootstrap.Instance; var lm = World.Landmarks.Instance; if (gb == null || lm == null) return "not ready";
            gb.Player.Teleport(lm.TowerLocal(146.5f, 110.6f, 4), 200); return "ok " + lm.SkydeckCentre + " residents " + (World.Skydeck.Instance ? World.Skydeck.Instance.Residents : 0);
        }

        public static string District(int zone)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var w = WorldData.Load(); var c = zone == 6 && World.PortHQ.Instance && World.PortHQ.Instance.HQ != Vector3.zero ? World.PortHQ.Instance.HQ + new Vector3(40, 0, 0) : w.ZoneCentre(zone);
            // Land on the nearest footway vertex so the player never starts inside a building.
            float best = 1e12f; Vector3 at = c; foreach (var p in w.paths) for (int i = 0; i < p.pts.Length; i += 2) { float d = (p.pts[i] - c.x) * (p.pts[i] - c.x) + (p.pts[i + 1] - c.z) * (p.pts[i + 1] - c.z); if (d < best) { best = d; at = new Vector3(p.pts[i], 0, p.pts[i + 1]); } }
            gb.Player.Teleport(at + Vector3.up, 0); return "ok " + at;
        }

        public static string Uzer(int place) => ScallywagNights.Game.Uzer.Instance ? ScallywagNights.Game.Uzer.Instance.Test(place) : "no uzer";
        public static string UzerState() => ScallywagNights.Game.Uzer.Instance ? ScallywagNights.Game.Uzer.Instance.State() : "no uzer";
        public static string GameInfo() { var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var a = gb.Player.GetComponent<ScallywagNights.Game.Actor>(); var wp = gb.Player.GetComponent<ScallywagNights.Game.PlayerWeapons>(); return $"hp {a.health:F0} cash {ScallywagNights.Game.GameState.Cash} wanted {ScallywagNights.Game.Police.Wanted} heat {ScallywagNights.Game.Police.Heat:F1} police units {ScallywagNights.Game.Police.Instance.UnitCount} weapon {wp.Def.name} peds {Object.FindAnyObjectByType<Traffic.Pedestrians>().Active} port {(World.PortHQ.Instance ? World.PortHQ.Instance.Structures : 0)} palms {Object.FindAnyObjectByType<World.StreetProps>().PalmCount} actors {ScallywagNights.Game.Actor.All.Count}"; }
        public static string Heat(float h) { ScallywagNights.Game.Police.Gunfire(Vector3.zero); ScallywagNights.Game.Police.Heat = h; return "ok"; }

        public static string God(int on) { ScallywagNights.Game.Actor.TestGodPlayer = on != 0; return "god " + (on != 0); }

        public static string Anim(float speed) { var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; gb.Player.TestSpeed = speed; return "ok"; }
        public static string Fly(int on) { var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; gb.Player.SetFlying(on != 0); return "ok"; }

        public static string AnimInfo() { var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var a = gb.Player.animator; if (a == null) return "no animator"; return $"go {a.gameObject.name} avatar {(a.avatar ? a.avatar.name + " valid " + a.avatar.isValid + " human " + a.avatar.isHuman : "none")} ctrl {(a.runtimeAnimatorController ? a.runtimeAnimatorController.name : "none")} enabled {a.enabled} animators {gb.Player.GetComponentsInChildren<Animator>().Length}"; }

        // Stands the player 4 m in front of store n, facing its door.
        public static string Store(int n)
        {
            var gb = GameBootstrap.Instance; var st = World.Stores.Instance; if (gb == null || st == null) return "not playing";
            if (!st.Front(n, out var pos, out var yaw)) return "no stores"; gb.Player.Teleport(pos, yaw); gb.Player.Pitch = 4; return $"ok {World.WorldData.Load().stores[n].name} ({World.WorldData.Load().stores[n].category}) at {pos}";
        }
        // stand inside store n at a point given in the store's own frame (x across, z from the shopfront), facing yaw (0 = towards the back)
        public static string StoreInside(int n, float x, float z, float yaw)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var d = World.WorldData.Load().stores[n];
            var fwd = new Vector3(d.inward[0], 0, d.inward[1]).normalized; var right = Vector3.Cross(Vector3.up, fwd);
            var p = new Vector3(d.origin[0], 0.3f, d.origin[1]) + right * x + fwd * z;
            gb.Player.Teleport(p, Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg + yaw); gb.Player.Pitch = 2; return "ok " + d.name + " zone " + d.zone + " " + d.width + "x" + d.depth;
        }
        public static string MatInfo(string part)
        {
            var p = World.BodegaInterior.Get(part); if (p == null) return "no part";
            var sb = new System.Text.StringBuilder();
            foreach (var m in p.mats) { sb.Append(m.name + " [" + m.shader.name + "] "); var sh = m.shader; for (int i = 0; i < sh.GetPropertyCount(); i++) { var n = sh.GetPropertyName(i); if (n.ToLower().Contains("emis")) sb.Append(n + "=" + (sh.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Color ? m.GetColor(n).ToString() : sh.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Float || sh.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Range ? m.GetFloat(n).ToString() : "tex") + " "); } sb.Append(" | "); }
            return sb.ToString();
        }
        public static string BodegaDebug(int lights, int fog)
        {
            int n = 0; foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name == "bodega light") { l.gameObject.SetActive(lights != 0); n++; }
            int v = 0; foreach (var vol in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
                if (vol.profile && vol.profile.TryGet<UnityEngine.Rendering.HighDefinition.Fog>(out var f)) { f.active = fog != 0; v++; }
            return $"lights {n} fog volumes {v}";
        }
        public static string BodegaLook(float ev, float gain)
        {
            World.BodegaInterior.SetEV(ev);
            
            World.BodegaInterior.LightGain = gain; return "ok";
        }
        // what stands inside store n: colliders/renderers not belonging to the store itself
        public static string StoreIntruders(int n)
        {
            var d = World.WorldData.Load().stores[n]; var fwd = new Vector3(d.inward[0], 0, d.inward[1]).normalized;
            var c = new Vector3(d.origin[0], 2f, d.origin[1]) + fwd * d.depth / 2;
            var rot = Quaternion.LookRotation(fwd); var half = new Vector3(d.width / 2 - .2f, 1.8f, d.depth / 2 - .2f);
            var sb = new System.Text.StringBuilder();
            foreach (var col in Physics.OverlapBox(c, half, rot, ~0, QueryTriggerInteraction.Ignore))
            {
                var t = col.transform; bool mine = false; for (var p = t; p; p = p.parent) if (p.name.StartsWith("Store · ")) { mine = true; break; }
                if (!mine) { string path = t.name; for (var p = t.parent; p && path.Length < 160; p = p.parent) path = p.name + "/" + path; sb.Append(path + " @" + col.bounds.center + " size " + col.bounds.size + " | "); }
            }
            return sb.Length == 0 ? "none" : sb.ToString();
        }
        public static string TallThings(int n)
        {
            var d = World.WorldData.Load().stores[n]; var fwd = new Vector3(d.inward[0], 0, d.inward[1]).normalized;
            var c = new Vector3(d.origin[0], 2f, d.origin[1]) + fwd * d.depth / 2; var b = new Bounds(c, new Vector3(d.width + d.depth, 4, d.width + d.depth));
            var sb = new System.Text.StringBuilder();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.bounds.Intersects(b) || r.bounds.size.y < 2.5f || r.bounds.size.x > 4 && r.bounds.size.z > 4) continue;
                string path = r.name; for (var p = r.transform.parent; p && path.Length < 120; p = p.parent) path = p.name + "/" + path;
                sb.Append(path + " " + r.bounds.center + " " + r.bounds.size + " | ");
            }
            return sb.ToString();
        }
        public static string Hide(string name, int on)
        {
            int n = 0; foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name == name || t.name.StartsWith(name)) { t.gameObject.SetActive(on != 0); n++; }
            return "toggled " + n;
        }
        public static string Pick(float u, float v)
        {
            var cam = Camera.main; var ray = cam.ViewportPointToRay(new Vector3(u, 1 - v, 0)); var hits = new List<(float, string)>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || !r.bounds.IntersectRay(ray, out float d) || d > 30) continue;
                var b = r.bounds; if (b.size.x > 400 || b.size.z > 400) continue;
                string path = r.name; for (var t = r.transform.parent; t && path.Length < 100; t = t.parent) path = t.name + "/" + path;
                hits.Add((d, $"{d:0.0}m {path} size {b.size}"));
            }
            hits.Sort((x, y) => x.Item1.CompareTo(y.Item1)); var sb = new System.Text.StringBuilder();
            for (int i = 0; i < hits.Count && i < 12; i++) sb.Append(hits[i].Item2 + " | ");
            return sb.ToString();
        }
        public static string BodegaStatus()
        {
            var parts = World.BodegaInterior.PartCount; var sb = new System.Text.StringBuilder("parts " + parts);
            foreach (var c in Object.FindObjectsByType<World.BodegaContents>(FindObjectsSortMode.None)) sb.Append($" | {c.transform.parent.name}: items {c.Items} build {c.BuildMs:0}ms gain {c.Gain:0.0} lights {c.LightCount} on {c.GetComponentsInChildren<Light>().Length}");
            return sb.ToString();
        }
        public static string StoreFind(string name) { var s = World.WorldData.Load().stores; for (int i = 0; i < s.Length; i++) if (s[i].name.ToLowerInvariant().Contains(name.ToLowerInvariant())) return i.ToString(); return "-1"; }
        public static string Walk(float metres) { var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var t = gb.Player.transform; gb.Player.InputLocked = true; gb.Player.AutoTarget = t.position + Quaternion.Euler(0, gb.Player.Yaw, 0) * Vector3.forward * metres; return "walking"; }
        public static string Release() { var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; gb.Player.AutoTarget = null; gb.Player.InputLocked = false; return "ok"; }
        public static string StoreInfo() { var st = World.Stores.Instance; var gb = GameBootstrap.Instance; return st == null ? "none" : $"built {st.Built} of {st.Total} prompt '{ScallywagNights.Game.GameState.Prompt}' banner '{ScallywagNights.Game.GameState.CurrentBanner}' player {gb.Player.transform.position} grounded {gb.Player.GetComponent<CharacterController>().isGrounded}"; }

        // Points the camera at the nearest moving car from 9 m away (to inspect cars).
        public static string CarView()
        {
            var ts = Traffic.TrafficSystem.Instance; var gb = GameBootstrap.Instance; if (ts == null || gb == null) return "not playing";
            Traffic.TrafficSystem.Car best = null; float bd = 1e9f; var p = gb.Player.transform.position;
            foreach (var c in ts.Cars()) { float d = (c.pos - p).sqrMagnitude; if (c.t && d < bd) { bd = d; best = c; } }
            if (best == null) return "no cars";
            Time.timeScale = 0;   // hold the car still for the screenshot; Diagnostics.Unfreeze resumes
            var side = new Vector3(best.fwd.z, 0, -best.fwd.x); var eye = best.pos + side * 7f + best.fwd * 4f + Vector3.up * 3.2f;
            var look = Quaternion.LookRotation(best.pos + Vector3.up * 1.6f - eye); var e = look.eulerAngles;
            return Overview(eye.x, eye.y, eye.z, e.y, e.x) + " car " + best.t.name + " at " + best.pos;
        }

        public static string Unfreeze() { Time.timeScale = 1; return "ok"; }

        public static string CarInfo()
        {
            var ts = Traffic.TrafficSystem.Instance; if (ts == null) return "no traffic"; var sb = new System.Text.StringBuilder(); int n = 0;
            foreach (var c in ts.Cars())
            {
                if (c.t == null || n++ > 0) continue;
                sb.Append($"{c.t.name} active {c.t.gameObject.activeInHierarchy} pos {c.t.position} scale {c.t.lossyScale} children {c.t.childCount}\n");
                foreach (var r in c.t.GetComponentsInChildren<Renderer>(true)) sb.Append($"  {r.name} en {r.enabled} act {r.gameObject.activeInHierarchy} b {r.bounds.center} size {r.bounds.size} mats {string.Join(",", System.Array.ConvertAll(r.sharedMaterials, m => m ? m.name + "/" + m.shader.name : "null"))}\n");
            }
            return sb.ToString();
        }

        public static string ClubLifeReport() { var sb = new System.Text.StringBuilder(); foreach (var c in World.ClubLife.All) sb.Append(c.Report()); return sb.Length > 0 ? sb.ToString() : "no club life"; }
        // shoots the nearest living actor of a faction in the head with a weak (10) shot: reports whether it died
        public static string HeadshotNearest(string faction)
        {
            var gb = GameBootstrap.Instance; var me = gb.Player.GetComponent<ScallywagNights.Game.Actor>(); ScallywagNights.Game.Actor best = null; float bd = 1e9f;
            foreach (var a in ScallywagNights.Game.Actor.All) { if (a == me || a.dead || (faction != "any" && a.faction != faction)) continue; float d = (a.transform.position - gb.Player.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = a; } }
            if (best == null) return "none";
            var an = best.GetComponentInChildren<Animator>(); var head = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            var p = head ? head.position + Vector3.up * .08f : best.transform.position + Vector3.up * 1.62f; float before = best.health; bool inv = best.invincible;
            best.Hit(10, me, p, (p - gb.Player.transform.position).normalized);
            var chest = best.Chest; bool chestHead = best.IsHeadshot(chest);
            return $"{best.characterId} ({best.faction}) {Mathf.Sqrt(bd):0}m invincible {inv} health {before:0} -> {best.health:0} dead {best.dead} | chest counts as head: {chestHead}";
        }
        public static string WeaponState() { var gb = GameBootstrap.Instance; var pc = gb.Player; var w = pc.GetComponent<ScallywagNights.Game.PlayerWeapons>(); var cam = ScallywagNights.Player.PlayerCamera.Instance; return $"inputLocked {pc.InputLocked} frozen {pc.Frozen} cursor {Cursor.lockState} driving {ScallywagNights.Game.PlayerVehicle.Driving} hides {ScallywagNights.Game.PlayerActions.HidesWeapon} override {(cam ? cam.Override : false)} ammo {w.ammo[w.Current]} reloading {w.Reloading} firing {w.Firing} | {w.GripDebug}"; }
        public static string Aim(float seconds) { ScallywagNights.Player.PlayerController.TestAimUntil = Time.time + seconds; ScallywagNights.Game.PlayerWeapons.TestFireUntil = Mathf.Max(ScallywagNights.Game.PlayerWeapons.TestFireUntil, 0); GameBootstrap.Instance.Player.Pitch = 0; return "aiming"; }
        public static string CombatAnim() { var c = GameBootstrap.Instance.Player.GetComponent<ScallywagNights.Game.PlayerCombatAnimator>(); return c ? c.Status : "no combat animator (not the default character)"; }
        public static string Arm(int slot, float fireSeconds) { var w = GameBootstrap.Instance.Player.GetComponent<ScallywagNights.Game.PlayerWeapons>(); Cursor.lockState = CursorLockMode.Locked; w.Select(slot); ScallywagNights.Game.PlayerWeapons.TestFireUntil = Time.time + fireSeconds; return "armed " + w.Def.name; }
        // Test hooks are statics; with fast Enter Play Mode they would survive into the next session and play the game on
        // their own (aiming, firing, driving, holding E). Every Play starts with all of them off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearAllTestHooks()
        {
            ScallywagNights.Game.PlayerWeapons.TestFireUntil = 0; ScallywagNights.Player.PlayerController.TestAimUntil = 0;
            ScallywagNights.Game.PlayerVehicle.TestToggle = false; ScallywagNights.Game.PlayerVehicle.TestInput = Vector2.zero; ScallywagNights.Game.PlayerVehicle.TestInputUntil = 0;
            ScallywagNights.Activities.Graffiti.TestHoldUntil = 0; Story.Missions.TestInteract = false; Story.Missions.TestHoldUntil = 0;
            World.Skydeck.TestRide = false; World.ClubLife.TestInteract = false; ScallywagNights.Activities.Fishing.TestPress = false;
        }
        public static string ClubTalk() { World.ClubLife.TestInteract = true; return "ok"; }
        public static string PlayerFaction(string f) { var a = GameBootstrap.Instance.Player.GetComponent<ScallywagNights.Game.Actor>(); var was = a.faction; a.faction = f; return was + " -> " + f; }
        public static string ClubEV(float ev) { World.BodegaInterior.SetClubEV(ev); return "club EV " + ev; }
        public static string ReduceFlashing(int on) { ScallywagNights.Game.GameState.ReduceFlashing = on == 1; return "reduce flashing " + (on == 1); }
        public static string ClubMusic() { foreach (var c in World.ClubVenue.All) if (c.data != null && c.data.id == "calle-ocho-7") { var m = c.MusicSource; return m == null ? "no source yet" : $"clip {(m.clip ? m.clip.name : "none")} playing {m.isPlaying} time {m.time:0.0} vol {m.volume:0.00} loop {m.loop} spatial {m.spatialBlend} min {m.minDistance:0.0} max {m.maxDistance}"; } return "club not built"; }
        public static string ClubInfo() { var sb = new System.Text.StringBuilder(); foreach (var c in World.ClubVenue.All) sb.Append($"{c.data.name} (zone {c.data.zone}) crowd {c.Crowd} bpm {c.bpm} playlist {c.HasPlaylist} inside {c.PlayerInside}; "); return sb.Length == 0 ? "no clubs built nearby" : sb.ToString(); }
        public static string DanceFloor() { var gb = GameBootstrap.Instance; ScallywagNights.World.ClubVenue best = null; float bd = 1e9f; foreach (var c in World.ClubVenue.All) { float d = (c.transform.position - gb.Player.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = c; } } if (best == null) return "none"; var p = best.DanceFloorCentre; var back = best.transform.forward; gb.Player.Teleport(p - back * 3.5f + Vector3.up * 0.2f, best.transform.eulerAngles.y); gb.Player.Pitch = 8; return "ok " + best.data.name; }

        public static string Launch(string campaign) { Story.MainMenu.TestLaunch(campaign); return "launching " + campaign; }
        public static string Menu() => $"menu {Story.MainMenu.Open} cinematic {(Story.Cinematics.Playing ? Story.Cinematics.Instance.Current + " | " + Story.Cinematics.Instance.Speaker + ": " + Story.Cinematics.Instance.Subtitle : "none")} dialogue {Story.Dialogue.Active}";
        public static string SkipCinematic() { if (Story.Cinematics.Instance) Story.Cinematics.Instance.Skip(); return "ok"; }
        public static string Mission() { var m = Story.Missions.Instance; if (m == null) return "none"; return $"campaign {ScallywagNights.Game.GameState.Campaign} mission {(m.Current != null ? m.Current.id + " step " + m.Step + " '" + m.ObjectiveText + "'" : "none")} marker {(m.Marker.HasValue ? m.Marker.Value.ToString() : "-")} failed {m.Failed ?? "no"} npcs {Story.MissionNPC.All.Count} completed {string.Join(",", ScallywagNights.Game.GameState.Completed)}"; }
        public static string FishSpot() { var gb = GameBootstrap.Instance; var boat = World.ProphYacht.Instance; if (boat && boat.OnBoard(gb.Player.transform.position)) { var st = boat.SternRail; float yw = Quaternion.LookRotation(-boat.transform.forward).eulerAngles.y; gb.Player.Teleport(st + Vector3.up * .1f, yw); gb.Player.Yaw = yw; return "ok stern " + st; } if (!Activities.Fishing.NearestSpot(gb.Player.transform.position, 60, out var p, out var yaw)) return "no spot"; gb.Player.Teleport(p + Vector3.up * 0.1f, yaw); gb.Player.Yaw = yaw; return "ok " + p + " yaw " + yaw; }
        // Stand 1.4 m from the nearest wall within `range` metres, facing it (for testing tags).
        public static string WallSpot(float range, float skipMetres)
        {
            var gb = GameBootstrap.Instance; var o = gb.Player.transform.position + Vector3.up * 1.4f;
            for (float r = skipMetres; r < range; r += 6) for (int a = 0; a < 360; a += 15)
            {
                var start = o + Quaternion.Euler(0, a, 0) * Vector3.forward * r;
                for (int b = 0; b < 360; b += 30)
                {
                    var dir = Quaternion.Euler(0, b, 0) * Vector3.forward;
                    if (Physics.Raycast(start, dir, out var h, 6, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.2f && h.collider.GetComponentInParent<ScallywagNights.Game.Actor>() == null)
                    {
                        var stand = h.point + h.normal * 1.4f; stand.y = gb.Player.transform.position.y;
                        if (!Physics.Raycast(stand + Vector3.up * 2, Vector3.down, out var g, 4)) continue;
                        float yaw = Mathf.Atan2(-h.normal.x, -h.normal.z) * Mathf.Rad2Deg; gb.Player.Teleport(g.point + Vector3.up * 0.1f, yaw); gb.Player.Yaw = yaw; gb.Player.Pitch = 5; return "ok " + h.point;
                    }
                }
            }
            return "no wall";
        }
        public static string SaveSlot(int slot) => ScallywagNights.Game.GameState.Save(slot) ? "saved " + ScallywagNights.Game.GameState.SlotPath(slot) : "save failed";
        public static string LoadSlot(int slot) => ScallywagNights.Game.GameState.Load(slot) ? "loading" : "no save";
        public static string SlotInfo(int slot) { var d = ScallywagNights.Game.GameState.Read(slot); return d == null ? "empty" : $"campaign {d.campaign} char {d.character} cash {d.cash} completed {string.Join(",", d.completed)} at {d.x:F0},{d.z:F0} tags {d.tags.Count} saved {d.savedAt}"; }
        public static string HackHold(float seconds) { Story.Missions.TestHoldUntil = Time.time + seconds; return "ok"; }
        public static string Givers() => Story.Missions.Instance.GiverStatus();
        public static string GoGiver() => Story.Missions.Instance.GoGiver() ? "ok" : "no giver";
        public static string Events() => Story.Missions.Instance.EventStatus() + " world: " + string.Join(",", ScallywagNights.Game.GameState.World);
        public static string ForgetWorld() { ScallywagNights.Game.GameState.ForgetWorld(); return "city history cleared"; }
        public static string FirstPerson(int on) { var pc = Object.FindAnyObjectByType<Player.PlayerCamera>(); if (pc == null) return "no camera"; pc.SetFirstPerson(on != 0); return "fp " + pc.FirstPerson; }
        public static string NearestGang(string faction) => ScallywagNights.Traffic.Pedestrians.Nearest(faction);
        public static string Damage() => $"saved {ScallywagNights.Game.GameState.Damage.Count} live {ScallywagNights.Game.BuildingDamage.Live}";
        // Hover-car tests: stand beside the nearest traffic car and get in; drive with a held input; read the car's state.
        public static string CarEnter() { var gb = GameBootstrap.Instance; var ts = ScallywagNights.Traffic.TrafficSystem.Instance; var c = ts ? ts.NearestCar(gb.Player.transform.position, 250) : null; if (c == null) return "no car near"; var side = Vector3.Cross(Vector3.up, c.fwd).normalized; gb.Player.Teleport(c.pos - side * 2.6f + Vector3.up * 0.3f, gb.Player.Yaw); ScallywagNights.Game.PlayerVehicle.TestToggle = true; return "entering " + (c.police ? "police cruiser" : "car") + " at " + c.pos; }
        public static string CarPlace(float x, float z, float yaw) { var v = ScallywagNights.Game.PlayerVehicle.Instance; if (!ScallywagNights.Game.PlayerVehicle.Driving) return "not driving"; v.TestPlace(new Vector3(x, 0, z), yaw); return "ok"; }
        public static string CarToggle() { ScallywagNights.Game.PlayerVehicle.TestToggle = true; return "ok"; }
        public static string DriveInput(float throttle, float steer, float seconds) { ScallywagNights.Game.PlayerVehicle.TestInput = new Vector2(steer, throttle); ScallywagNights.Game.PlayerVehicle.TestInputUntil = Time.time + seconds; return "ok"; }
        public static string Veh() { var v = ScallywagNights.Game.PlayerVehicle.Instance; return v ? v.Info() + " heat " + ScallywagNights.Game.Police.Heat.ToString("F2") : "none"; }
        // Outbreak tests
        static ScallywagNights.Outbreak.OutbreakManager OM => ScallywagNights.Outbreak.OutbreakManager.Instance;
        public static string Outbreak() => OM ? OM.Status() : "no outbreak manager";
        public static string OutbreakStart(string kind, string cemetery) { if (!OM) return "none"; var k = (ScallywagNights.Outbreak.OutbreakManager.Kind)System.Enum.Parse(typeof(ScallywagNights.Outbreak.OutbreakManager.Kind), kind); var o = OM.Begin(k, cemetery == "-" ? null : cemetery); return o == null ? "no free cemetery" : $"#{o.id} {o.Label}"; }
        public static string OutbreakSchedule() { ScallywagNights.Outbreak.OutbreakManager.TestForceSchedule = true; return "ok"; }
        public static string ZSpawn(string variant, int n) => OM ? OM.DevSpawn(variant, n) : "none";
        public static string ZSpawnHere(string variant, int n, float dist) => OM ? OM.DevSpawn(variant, n, dist, false) : "none";
        public static string GodStatus() { var sb = new System.Text.StringBuilder(); foreach (var a in ScallywagNights.Game.Actor.All) if (a.characterId == "bully" || a.characterId == "papo") sb.Append($"{a.characterId} hp {a.health:F0} dead {a.dead} lastHitBy {(a.lastAttacker ? a.lastAttacker.faction : "-")} {(Time.time - a.lastHitTime):F0}s ago; "); return sb.ToString(); }
        public static string ZKillAll() => OM ? OM.DevKillAll() : "none";
        public static string ZClear() => OM ? OM.DevClear() : "none";
        public static string ZDifficulty(int d) { OM.SetDifficulty((ScallywagNights.Outbreak.OutbreakDifficulty)d); return OM.settings.difficulty + " " + JsonUtility.ToJson(OM.Preset); }
        public static string ZList() { var sb = new System.Text.StringBuilder(); var p = GameBootstrap.Instance.Player.transform.position; foreach (var z in ScallywagNights.Outbreak.Zombie.Live) sb.Append($"{z.def.id} {z.state} {(z.transform.position - p).magnitude:F0}m y{z.transform.position.y:F1} hp{z.actor.health:F0}; "); return sb.Length == 0 ? "none live" : sb.ToString(); }
        public static string GoCemetery(string id) { var c = OM ? OM.Cemetery(id) : null; if (c == null) return "no cemetery"; var gb = GameBootstrap.Instance; var p = Story.Anchors.Footway(c.Centre + c.transform.forward * -(c.site.radius + 10)); gb.Player.Teleport(p + Vector3.up * 0.3f, 0); return "at " + p + " ground " + Story.Anchors.Ground(c.Centre); }
        public static string PhysInfo()
        {
            var gb = GameBootstrap.Instance; var p = gb.Player.transform.position; var sb = new System.Text.StringBuilder($"player layer {gb.Player.gameObject.layer} ");
            if (Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var h, 10, ~0, QueryTriggerInteraction.Ignore)) sb.Append($"ground '{h.collider.name}' layer {h.collider.gameObject.layer} type {h.collider.GetType().Name} trigger {h.collider.isTrigger} ignore(0,{h.collider.gameObject.layer})={Physics.GetIgnoreLayerCollision(0, h.collider.gameObject.layer)} ignore(player,ground)={Physics.GetIgnoreLayerCollision(gb.Player.gameObject.layer, h.collider.gameObject.layer)} ");
            foreach (var z in ScallywagNights.Outbreak.Zombie.Live) { var cc = z.GetComponent<CharacterController>(); sb.Append($"| zombie layer {z.gameObject.layer} cc {cc.enabled} grounded {cc.isGrounded} y {z.transform.position.y:F2} state {z.state} "); break; }
            return sb.ToString();
        }
        public static string Census() => ScallywagNights.Traffic.Pedestrians.Census() + " fights " + ScallywagNights.Traffic.Pedestrians.Fights + " fleeing " + ScallywagNights.Traffic.Pedestrians.Fleeing;
        public static string PoliceStatus() => ScallywagNights.Game.Police.Status();
        public static string EventStatus() => World.FactionEvents.Instance ? World.FactionEvents.Instance.Status() : "none";
        public static string ForceEvent(string kind) { World.FactionEvents.TestForce = kind; return "ok"; }
        public static string Reps() { var sb = new System.Text.StringBuilder(); foreach (var kv in ScallywagNights.Game.GameState.Reputation) sb.Append(kv.Key + "=" + kv.Value + " "); return sb.Length == 0 ? "all 0" : sb.ToString(); }
        public static string SetRep(string f, int v) { ScallywagNights.Game.GameState.Reputation[f] = v; return Reps(); }
        static float perfT0, perfFrames; static float perfWorst;
        public static string Perf() { long mem = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024); long res = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024 * 1024); return $"fps {1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):F0} dt {Time.smoothDeltaTime * 1000:F1}ms mem {mem}MB reserved {res}MB actors {ScallywagNights.Game.Actor.All.Count}"; }
        public static string Jobs() { var m = Story.Missions.Instance; if (m == null) return "none"; var sb = new System.Text.StringBuilder(); foreach (var j in m.Jobs) sb.Append($"{(j.story ? "STORY" : "side")} {j.id} '{j.title}' by {j.who} @ {j.at.x:F0},{j.at.z:F0}; "); return sb.Length == 0 ? "no jobs" : sb.ToString(); }
        public static string StartNearest() { Story.Missions.TestStartNearest = true; return "ok"; }
        public static string Where() { var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var p = gb.Player.transform.position; var cam = Camera.main; var w = World.WorldData.Load(); var hit = Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var h, 10, ~(1 << 2)) ? h.collider.name : "nothing"; return $"pos {p} zone {w.ZoneName(p.x, p.z)} ground '{hit}' yaw {gb.Player.Yaw:F0} cam {(cam ? cam.transform.position.ToString() : "-")} camDist {(cam ? (cam.transform.position - p).magnitude : -1):F1} locked {gb.Player.InputLocked} menu {Story.MainMenu.Open} cine {Story.Cinematics.Playing} test {ScallywagNights.Game.GameState.TestMode}"; }
        public static string PlayTestDo(string what) { var t = ScallywagNights.Game.PlayTest.Instance; if (t == null) return "no playtest"; if (what == "enter") t.Enter(); else if (what == "exit") t.Exit(); else if (what == "spawn") t.GoToSpawn(); else if (what == "leadership") t.RestartLeadership(); else t.TestMission(what); return "ok test=" + ScallywagNights.Game.GameState.TestMode + " completed=" + string.Join(",", ScallywagNights.Game.GameState.Completed); }
        public static string CamMode() { var pc = Object.FindAnyObjectByType<Player.PlayerCamera>(); return pc == null ? "no camera" : "fp " + pc.FirstPerson; }
        // God Tier check: shoot the nearest Bully/Papo for 10,000 and report whether they are still alive.
        public static string GodTier() { var sb = new System.Text.StringBuilder(); foreach (var a in ScallywagNights.Game.Actor.All) if (a.characterId == "bully" || a.characterId == "papo") { a.Damage(10000, GameBootstrap.Instance.Player.GetComponent<ScallywagNights.Game.Actor>()); sb.Append($"{a.characterId} hp {a.health:F0} dead {a.dead}; "); } return sb.Length == 0 ? "none nearby" : sb.ToString(); }
        public static string Hostility(string turf, int zone, string intruder) => ScallywagNights.Game.Factions.AttacksIntruder(turf, zone, intruder).ToString();
        public static string Cine(string id) { if (Story.StoryFile.Load().Cinematic(id) == null) return "no cinematic " + id; Story.Cinematics.Instance.Play(id, null); return "playing " + id; }
        public static string CineAt(string id, int shot, float holdAfter) { Story.Cinematics.TestStartShot = shot; var r = Cine(id); if (holdAfter > 0) Story.Cinematics.Instance.StartCoroutine(HoldLater(holdAfter)); return r + " from shot " + shot; }
        static System.Collections.IEnumerator HoldLater(float s) { yield return new WaitForSecondsRealtime(s); Story.Cinematics.TestHold = true; }
        public static string CineHold(int on) { Story.Cinematics.TestHold = on != 0; return "hold " + Story.Cinematics.TestHold; }
        public static string AnchorInfo(string a) { var w = WorldData.Load(); if (!Story.Anchors.Resolve(a, out var p, out _)) return "unresolved"; return $"{a} -> {p} zone {w.Zone(p.x, p.z)}"; }
        // Combat test: draw a gun and actually shoot mission hostiles through the normal weapon code, aiming the camera at each in turn.
        // Shooting test against whoever is on the street: aims at the nearest living, killable character (not mission NPCs only) and fires.
        static ScallywagNights.Game.Actor testTarget; static float testTargetHp0;
        // Crossing fix check for one city cell (works outside play mode): how much sidewalk sits on roads now, and how many zebra bars.
        public static string Crossings(string key)
        {
            try {
            var path = System.IO.Path.Combine(Application.streamingAssetsPath, "City", "cells", key + ".bin"); if (!System.IO.File.Exists(path)) return "no cell " + path;
            var layers = World.CityStreamer.Parse(System.IO.File.ReadAllBytes(path)); int flat = 0, bars = 0, kerb = 0;
            foreach (var l in layers) { if (l.kind == 3 && l.p.Length > 0 && Mathf.Abs(l.p[0].y - .046f) < .001f) flat += l.i.Length / 3; if (l.kind == 5 && l.p.Length > 0 && Mathf.Abs(l.p[0].y - .052f) < .001f) bars += l.i.Length / 12; if (l.kind == 4) kerb += l.i.Length / 3; }
            return $"cell {key}: crossing triangles lowered {flat}, zebra bars {bars}, sidewalk triangles left {kerb}";
            } catch (System.Exception e) { return e.ToString().Substring(0, Mathf.Min(900, e.ToString().Length)); }
        }
        public static string GripInfo() { var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var w = gb.Player.GetComponent<ScallywagNights.Game.PlayerWeapons>(); return w ? w.GripDebug : "no weapons"; }
        // A close look at the player from beside (side = +1 right, -1 left), rendered by a temporary camera into Bridge/<file>.
        public static string SideShot(string file, float side, float dist, float height)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var t = gb.Player.transform;
            var go = new GameObject("side shot camera"); var cam = go.AddComponent<Camera>(); go.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
            var chest = t.position + Vector3.up * 1.3f; go.transform.position = chest + t.right * side * dist + t.forward * dist * .55f + Vector3.up * (height - 1.3f); go.transform.LookAt(chest + t.forward * .25f);
            cam.fieldOfView = 40; cam.nearClipPlane = .05f; var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render(); cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
            var path = System.IO.Path.Combine(Application.dataPath, "../Bridge", file); System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null; Object.Destroy(rt); Object.Destroy(tex); Object.Destroy(go); return path;
        }
        // A test person standing `dist` m in front of the player, facing them (for shooting, ragdoll and blood checks).
        public static string Dummy(string character, float dist)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var f = Quaternion.Euler(0, gb.Player.Yaw, 0) * Vector3.forward;
            var p = Story.Anchors.Ground(gb.Player.transform.position + f * dist);
            var n = Story.MissionNPC.Spawn(character, p, gb.Player.Yaw + 180, Story.MissionNPC.Role.Neutral, ScallywagNights.Game.Factions.Civilian, "Dummy", null);
            if (n == null) return "spawn failed"; n.stationary = true; n.actor.invincible = false; testTarget = n.actor; testTargetHp0 = n.actor.health; return "dummy at " + p;
        }
        // Kill the test person: a rifle round to the chest (blast 0) or an explosion `blast` m/s strong 2 m in front of them.
        public static string KillDummy(float dmg, float blast)
        {
            var a = testTarget; if (a == null) return "no dummy"; var gb = GameBootstrap.Instance; var dir = (a.Chest - gb.Player.transform.position - Vector3.up * 1.4f).normalized;
            if (blast > 0) a.Hit(dmg, gb.Player.GetComponent<ScallywagNights.Game.Actor>(), a.transform.position - dir * 2f, dir, blast);
            else a.Hit(dmg, gb.Player.GetComponent<ScallywagNights.Game.Actor>(), a.Chest, dir);
            return $"hp {a.health:F0} dead {a.dead} ragdolled {a.ragdolled} live ragdolls {ScallywagNights.Game.Ragdoll.Live}";
        }
        // A camera that keeps framing the player from (right, up, back) metres in their own frame, for screenshots on moving things.
        public static string Chase(float right, float up, float back)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var brain = Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            var c = Camera.main.GetComponent<ChaseCam>();
            if (back == 0 && right == 0 && up == 0) { if (c) Object.Destroy(c); if (brain) brain.enabled = true; return "off"; }
            if (!c) c = Camera.main.gameObject.AddComponent<ChaseCam>(); if (brain) brain.enabled = false; c.offset = new Vector3(right, up, -back); return "on";
        }
        public class ChaseCam : MonoBehaviour
        {
            public Vector3 offset;
            void LateUpdate() { var gb = GameBootstrap.Instance; if (!gb || !gb.Player) return; var t = gb.Player.transform; var f = Quaternion.Euler(0, gb.Player.Yaw, 0); var target = t.position + Vector3.up * 1.2f; transform.position = target + f * offset; transform.rotation = Quaternion.LookRotation(target - transform.position); }
        }
        // Play as someone (sets the saved character and reloads the scene into free roam).
        public static string PlayAs(string id) { PlayerPrefs.SetString("playAs", id); PlayerPrefs.Save(); ScallywagNights.Game.Session.Started = true; ScallywagNights.Game.Session.StartCampaign = null; UnityEngine.SceneManagement.SceneManager.LoadScene(0); return "playing as " + id; }
        public static string Feet()
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var an = gb.Player.animator; var root = gb.Player.transform.position;
            Physics.Raycast(root + Vector3.up * .3f, Vector3.down, out var g, 3f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore);
            string B(HumanBodyBones b) { var t = an ? an.GetBoneTransform(b) : null; return t ? (t.position.y - g.point.y).ToString("F3") : "-"; }
            return $"root-ground {root.y - g.point.y:F3} lfoot {B(HumanBodyBones.LeftFoot)} rfoot {B(HumanBodyBones.RightFoot)} ltoe {B(HumanBodyBones.LeftToes)} rtoe {B(HumanBodyBones.RightToes)} offsets {ScallywagNights.Characters.FootGrounder.Report()}";
        }
        public static string ShootNearest(int weapon, float seconds)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var pp = gb.Player.transform.position; ScallywagNights.Game.Actor best = null; float bd = 60 * 60;
            foreach (var a in ScallywagNights.Game.Actor.All) if (a && !a.dead && !a.isPlayer && !a.invincible && a.characterId != "police-camera" && a.gameObject.activeInHierarchy) { float d = (a.transform.position - pp).sqrMagnitude; if (d < bd) { bd = d; best = a; } }
            if (best == null) return "nothing killable within 60 m";
            var w = gb.Player.GetComponent<ScallywagNights.Game.PlayerWeapons>(); w.Select(weapon); testTarget = best; testTargetHp0 = best.health; gb.StartCoroutine(AimAtActor(best, seconds));
            var cols = best.GetComponentsInChildren<Collider>(); string layers = ""; foreach (var c in cols) layers += c.gameObject.layer + (c.enabled ? "" : "(off)") + " ";
            return $"target {best.characterId} [{best.faction}] hp {best.health:F0} at {Mathf.Sqrt(bd):F1} m, colliders {cols.Length} on layers {layers}, cursor {Cursor.lockState}, weapon {w.Def.name}";
        }
        public static string TargetInfo() => testTarget ? $"{testTarget.characterId} hp {testTargetHp0:F0} -> {testTarget.health:F0} dead {testTarget.dead}; player hp {GameBootstrap.Instance.Player.GetComponent<ScallywagNights.Game.Actor>().health:F0}" : "no target";
        static System.Collections.IEnumerator AimAtActor(ScallywagNights.Game.Actor target, float seconds)
        {
            var gb = GameBootstrap.Instance; float end = Time.time + seconds;
            while (Time.time < end && target && !target.dead)
            {
                var cam = Camera.main.transform; var to = target.Chest - cam.position;
                gb.Player.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; gb.Player.Pitch = -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg;
                ScallywagNights.Game.PlayerWeapons.TestFireUntil = Time.time + 0.2f; yield return null;
            }
            ScallywagNights.Game.PlayerWeapons.TestFireUntil = 0;
        }
        public static string FireAt(int weapon, float seconds) { var gb = GameBootstrap.Instance; var w = gb.Player.GetComponent<ScallywagNights.Game.PlayerWeapons>(); if (w == null) return "no weapons"; w.Select(weapon); gb.StartCoroutine(AimLoop(seconds)); return "firing " + w.Def.name; }
        static System.Collections.IEnumerator AimLoop(float seconds)
        {
            var gb = GameBootstrap.Instance; float end = Time.time + seconds;
            while (Time.time < end)
            {
                Story.MissionNPC best = null; float bd = 1e9f; var pp = gb.Player.transform.position;
                foreach (var n in Story.MissionNPC.All) if (n && !n.Dead && (n.role == Story.MissionNPC.Role.Hostile || n.role == Story.MissionNPC.Role.Target)) { float d = (n.transform.position - pp).sqrMagnitude; if (d < bd) { bd = d; best = n; } }
                ScallywagNights.Game.Actor aimAt = best ? best.actor : null;
                if (aimAt == null) { float zd = 60 * 60; foreach (var z in ScallywagNights.Outbreak.Zombie.Live) if (z && !z.Dead && z.state != ScallywagNights.Outbreak.Zombie.State.Resurrect) { float d = (z.transform.position - pp).sqrMagnitude; if (d < zd) { zd = d; aimAt = z.actor; } } }
                if (aimAt == null) { ScallywagNights.Game.PlayerWeapons.TestFireUntil = Time.time + 0.2f; yield return null; continue; }   // nothing to aim at: fire where you face
                var cam = Camera.main.transform; var to = aimAt.Chest - cam.position;
                gb.Player.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; gb.Player.Pitch = -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg;
                ScallywagNights.Game.PlayerWeapons.TestFireUntil = Time.time + 0.2f; yield return null;
            }
            ScallywagNights.Game.PlayerWeapons.TestFireUntil = 0;
        }
        // Eavesdrop test: stand `metres` from the first speaker, on the side away from both speakers' faces, crouched.
        public static string Earshot(float metres) { var m = Story.Missions.Instance; var a = m.Speaker; if (a == null) return "no speakers"; var gb = GameBootstrap.Instance; var away = Vector3.Cross(Vector3.up, a.transform.forward); away.y = 0; away.Normalize();   /* beside them: outside both their eyelines */ var p = a.transform.position + away * metres; gb.Player.Teleport(Story.Anchors.Ground(p) + Vector3.up * 0.1f, Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg); gb.Player.SetCrouching(true); return "ok"; }
        public static string SkydeckMusic() => "now playing: " + (World.Skydeck.NowPlaying ?? "nothing");
        public static string Die() { ScallywagNights.Game.Actor.TestGodPlayer = false; var a = GameBootstrap.Instance.Player.GetComponent<ScallywagNights.Game.Actor>(); a.invincible = false; a.Damage(99999, null); return "dead " + a.dead; }
        public static string Flags() => "flags: " + string.Join(",", ScallywagNights.Game.GameState.Flags) + " | rep: " + string.Join(",", System.Linq.Enumerable.Select(ScallywagNights.Game.GameState.Reputation, kv => kv.Key + "=" + kv.Value));
        // Every material on anything that moves on the road (traffic, police, Uzer, helicopter) that renders transparent.
        public static string TransparentVehicles()
        {
            var seen = new System.Collections.Generic.Dictionary<string, int>(); int cars = 0;
            foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                var n = go.name.ToLowerInvariant(); if (!(n.Contains("car") || n.Contains("cab") || n.Contains("cruiser") || n.Contains("heli") || n.Contains("uzer") || n.Contains("bus") || n.Contains("truck") || n.Contains("vehicle"))) continue;
                if (go.parent && go.parent.name.ToLowerInvariant().Contains("car")) continue; cars++;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) foreach (var m in r.sharedMaterials) if (m && (m.renderQueue >= 2500 || m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"))) { var key = go.name + " / " + r.name + " / " + m.name + " q" + m.renderQueue; seen[key] = seen.TryGetValue(key, out var c) ? c + 1 : 1; }
            }
            var sb = new System.Text.StringBuilder($"vehicles {cars}; transparent: "); int k = 0; foreach (var kv in seen) { if (k++ > 25) break; sb.Append(kv.Key + " x" + kv.Value + "; "); } return sb.ToString();
        }
        public static string FindParts(string filter, int max) { var sb = new System.Text.StringBuilder(); int n = 0; filter = filter.ToLowerInvariant(); foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.ToLowerInvariant().Contains(filter)) { if (n++ >= max) break; var r = t.GetComponent<Renderer>(); sb.Append($"{t.name} parent={(t.parent ? t.parent.name : "-")} pos={t.position} {(r ? "bounds=" + r.bounds.center + "/" + r.bounds.size : "")}; "); } return n + ": " + sb; }
        // Ground profile along a line: where the city's land ends and water begins.
        public static string GroundLine(float x0, float z0, float x1, float z1, int steps) { var sb = new System.Text.StringBuilder(); for (int i = 0; i <= steps; i++) { float t = i / (float)steps; var p = new Vector3(Mathf.Lerp(x0, x1, t), 60, Mathf.Lerp(z0, z1, t)); bool hit = Physics.Raycast(p, Vector3.down, out var h, 120, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore); sb.Append($"{p.x:F0},{p.z:F0}:{(hit ? h.collider.name.Substring(0, Mathf.Min(10, h.collider.name.Length)) + "@" + h.point.y.ToString("F1") : "water")} "); } return sb.ToString(); }
        public static string NDView() { var p = World.NDBuildsSign.Position; if (p == Vector3.zero) return "no sign"; return Overview(p.x - 120, p.y + 10, p.z - 120, 45, 8) + " sign at " + p; }
        public static string Retry() { Story.Missions.Instance.Retry(); return "ok"; }
        public static string Crouch(int on) { GameBootstrap.Instance.Player.SetCrouching(on != 0); return "ok"; }
        public static string Behind(float metres) { var m = Story.Missions.Instance.Mark; if (m == null) return "no mark"; var gb = GameBootstrap.Instance; var p = m.transform.position - m.transform.forward * metres; gb.Player.Teleport(p + Vector3.up * 0.1f, m.transform.eulerAngles.y); gb.Player.Yaw = m.transform.eulerAngles.y; return "ok"; }
        public static string Stealth() { var gbx = GameBootstrap.Instance; var sb = new System.Text.StringBuilder($"me {gbx.CharacterId} crouch {gbx.Player.Crouching} stealth {Story.Canon.Stealth(gbx.CharacterId)} silent {Story.Canon.Silent(gbx.CharacterId)} | "); foreach (var n in Story.MissionNPC.All) sb.Append($"{n.displayName}:{n.role} det {n.detection:F2} alert {n.alerted} sedated {n.sedated}; "); return sb.ToString(); }
        public static string FishAuto(int on) { Activities.Fishing.AutoStrike = on != 0; return "ok"; }
        public static string FishPress() { Activities.Fishing.TestPress = true; return "ok"; }
        public static string FishState() => $"state {Activities.Fishing.TestState} prompt '{ScallywagNights.Game.GameState.Prompt}' caught {Activities.Fishing.Caught} species {Activities.Fishing.Species}";
        public static string TagHold(float seconds) { Activities.Graffiti.TestHoldUntil = Time.time + seconds; return "prompt '" + ScallywagNights.Game.GameState.Prompt + "' tags " + ScallywagNights.Game.GameState.Tags.Count; }
        public static string Prompt() => ScallywagNights.Game.GameState.Prompt;
        public static string Interact() { Story.Missions.TestInteract = true; return "ok"; }
        public static string Say(int choice) => Story.Dialogue.Instance ? Story.Dialogue.Instance.TestNext(choice) : "none";
        public static string GoMarker() { var m = Story.Missions.Instance; var gb = GameBootstrap.Instance; if (m == null || !m.Marker.HasValue) return "no marker"; var p = m.Marker.Value; var f = Story.Anchors.Footway(p); gb.Player.Teleport((new Vector2(f.x - p.x, f.z - p.z).magnitude < 6 ? f : p + Vector3.back * 1.2f) + Vector3.up * 0.5f, gb.Player.Yaw); return "ok " + p; }
        public static string NearContact() { var gb = GameBootstrap.Instance; var cur = Story.Missions.Instance ? Story.Missions.Instance.Contact : null; foreach (var n in cur ? new System.Collections.Generic.List<Story.MissionNPC> { cur } : Story.MissionNPC.All) if (n.role == Story.MissionNPC.Role.Neutral) { var p = n.transform.position + n.transform.forward * 1.6f; gb.Player.Teleport(p, n.transform.eulerAngles.y + 180); return "ok " + n.displayName; } return "no contact"; }
        public static string KillHostiles() { int k = 0; foreach (var n in new System.Collections.Generic.List<Story.MissionNPC>(Story.MissionNPC.All)) if ((n.role == Story.MissionNPC.Role.Hostile || n.role == Story.MissionNPC.Role.Target) && !n.Dead) { n.actor.Damage(9999, GameBootstrap.Instance.Player.GetComponent<ScallywagNights.Game.Actor>()); k++; } return "killed " + k; }

        public static string Look(float yaw, float pitch)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing";
            gb.Player.Yaw = yaw; gb.Player.Pitch = pitch; return "ok";
        }

        // Sets an overview camera that ignores the player, for screenshots from the air.
        public static string Overview(float x, float y, float z, float yaw, float pitch)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing";
            var brain = Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            if (brain) brain.enabled = y < 0 ? true : false;
            if (y >= 0) Camera.main.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0));
            gb.City.focus = y >= 0 ? null : gb.Player.transform;
            if (y >= 0) { var f = new GameObject("Overview Focus").transform; f.position = new Vector3(x, 0, z); gb.City.focus = f; }
            return "ok";
        }
    }
}

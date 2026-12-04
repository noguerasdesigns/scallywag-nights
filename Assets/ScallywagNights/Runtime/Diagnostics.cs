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
        public static string TeleportXYZ(float x, float y, float z, float yaw) { var gb = GameBootstrap.Instance; if (!gb) return "not playing"; gb.Player.Teleport(new Vector3(x, y, z), yaw); gb.Player.Yaw = yaw; return "ok"; }
        public static string Teleport(float x, float z, float yaw)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing";
            gb.Player.Teleport(new Vector3(x, 1, z), yaw);
            return "ok";
        }



        // Shift+J: into the VIP office, by the window
        public static string Ray(float x, float y, float z)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var h in Physics.RaycastAll(new Vector3(x, y, z), Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore))
            { var t = h.collider.transform; string path = t.name; for (var q = t.parent; q && path.Length < 120; q = q.parent) path = q.name + "/" + path; sb.Append($"{h.point.y:0.00} L{t.gameObject.layer} {path}; "); }
            var o = World.SkydeckDestinations.Office; sb.Append(o ? $" office {o.position} active {o.gameObject.activeInHierarchy}" : " no office");
            int n = 0, off = 0; if (o) foreach (var c in o.GetComponentsInChildren<Collider>(true)) { n++; if (!c.enabled || !c.gameObject.activeInHierarchy) off++; }
            return sb.Append($" colliders {n} off {off}").ToString();
        }
        // simulate one key tap (down and up queued for the next input update), e.g. Press O, Press O LeftShift
        public static string Press(string key, string mod)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) return "no keyboard";
            if (!System.Enum.TryParse<UnityEngine.InputSystem.Key>(key, true, out var k)) return "bad key";
            var down = string.IsNullOrEmpty(mod) || !System.Enum.TryParse<UnityEngine.InputSystem.Key>(mod, true, out var m) ? new UnityEngine.InputSystem.LowLevel.KeyboardState(k) : new UnityEngine.InputSystem.LowLevel.KeyboardState(k, m);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, down);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            return "pressed " + k;
        }
        // Seasonal decorations: -1 follows the calendar, 0 forces off, 1 forces Christmas on
        public static string Season(int force)
        {
            World.SeasonalDecorationManager.Force = force; var m = World.SeasonalDecorationManager.Office;
            if (!m) return "no office"; m.Check(); return m.Status();
        }
        public static string VipOffice()
        {
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player) return "not playing";
            if (!World.SkydeckDestinations.OfficeSpawn(out var at, out var yaw)) { ScallywagNights.Game.GameState.ShowBanner("VIP office not built yet"); return "no office"; }
            if (ScallywagNights.Game.PlayerVehicle.Driving) ScallywagNights.Game.PlayerVehicle.Instance.ForceExit();
            gb.Player.Teleport(at, yaw); gb.Player.Yaw = yaw; ScallywagNights.Game.GameState.ShowBanner("Scallywag VIP office", 2.5f); return "ok " + at;
        }
        public static string Skydeck()
        {
            var gb = GameBootstrap.Instance; var lm = World.Landmarks.Instance; if (gb == null || lm == null) return "not ready";
            var venue = World.SkydeckVenue.Instance;
            if (venue) gb.Player.Teleport(venue.ArrivalSpot, 90); else gb.Player.Teleport(lm.TowerLocal(146.5f, 110.6f, 4), 200); return "ok " + lm.SkydeckCentre + " residents " + (World.Skydeck.Instance ? World.Skydeck.Instance.Residents : 0);
        }


        public static string Uzer(int place) => ScallywagNights.Game.Uzer.Instance ? ScallywagNights.Game.Uzer.Instance.Test(place) : "no uzer";
        public static string UzerState() => ScallywagNights.Game.Uzer.Instance ? ScallywagNights.Game.Uzer.Instance.State() : "no uzer";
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
            ScallywagNights.Activities.Graffiti.TestHoldUntil = 0;
            World.Skydeck.TestRide = false; World.ClubLife.TestInteract = false; ScallywagNights.Activities.Fishing.TestPress = false;
        }
        public static string ClubTalk() { World.ClubLife.TestInteract = true; return "ok"; }
        public static string PlayerFaction(string f) { var a = GameBootstrap.Instance.Player.GetComponent<ScallywagNights.Game.Actor>(); var was = a.faction; a.faction = f; return was + " -> " + f; }
        public static string ClubEV(float ev) { World.BodegaInterior.SetClubEV(ev); return "club EV " + ev; }
        public static string ReduceFlashing(int on) { ScallywagNights.Game.GameState.ReduceFlashing = on == 1; return "reduce flashing " + (on == 1); }
        public static string ClubMusic() { foreach (var c in World.ClubVenue.All) if (c.data != null && c.data.id == "calle-ocho-7") { var m = c.MusicSource; return m == null ? "no source yet" : $"clip {(m.clip ? m.clip.name : "none")} playing {m.isPlaying} time {m.time:0.0} vol {m.volume:0.00} loop {m.loop} spatial {m.spatialBlend} min {m.minDistance:0.0} max {m.maxDistance}"; } return "club not built"; }
        public static string ClubInfo() { var sb = new System.Text.StringBuilder(); foreach (var c in World.ClubVenue.All) sb.Append($"{c.data.name} (zone {c.data.zone}) crowd {c.Crowd} bpm {c.bpm} playlist {c.HasPlaylist} inside {c.PlayerInside}; "); return sb.Length == 0 ? "no clubs built nearby" : sb.ToString(); }
        public static string DanceFloor() { var gb = GameBootstrap.Instance; ScallywagNights.World.ClubVenue best = null; float bd = 1e9f; foreach (var c in World.ClubVenue.All) { float d = (c.transform.position - gb.Player.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = c; } } if (best == null) return "none"; var p = best.DanceFloorCentre; var back = best.transform.forward; gb.Player.Teleport(p - back * 3.5f + Vector3.up * 0.2f, best.transform.eulerAngles.y); gb.Player.Pitch = 8; return "ok " + best.data.name; }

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
        public static string GodStatus() { var sb = new System.Text.StringBuilder(); foreach (var a in ScallywagNights.Game.Actor.All) if (a.characterId == "bully" || a.characterId == "papo") sb.Append($"{a.characterId} hp {a.health:F0} dead {a.dead} lastHitBy {(a.lastAttacker ? a.lastAttacker.faction : "-")} {(Time.time - a.lastHitTime):F0}s ago; "); return sb.ToString(); }
        public static string Census() => ScallywagNights.Traffic.Pedestrians.Census() + " fights " + ScallywagNights.Traffic.Pedestrians.Fights + " fleeing " + ScallywagNights.Traffic.Pedestrians.Fleeing;
        public static string PoliceStatus() => ScallywagNights.Game.Police.Status();
        public static string Reps() { var sb = new System.Text.StringBuilder(); foreach (var kv in ScallywagNights.Game.GameState.Reputation) sb.Append(kv.Key + "=" + kv.Value + " "); return sb.Length == 0 ? "all 0" : sb.ToString(); }
        public static string SetRep(string f, int v) { ScallywagNights.Game.GameState.Reputation[f] = v; return Reps(); }
        static float perfT0, perfFrames; static float perfWorst;
        public static string Perf() { long mem = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024); long res = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024 * 1024); return $"fps {1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):F0} dt {Time.smoothDeltaTime * 1000:F1}ms mem {mem}MB reserved {res}MB actors {ScallywagNights.Game.Actor.All.Count}"; }
        public static string CamMode() { var pc = Object.FindAnyObjectByType<Player.PlayerCamera>(); return pc == null ? "no camera" : "fp " + pc.FirstPerson; }
        // God Tier check: shoot the nearest Bully/Papo for 10,000 and report whether they are still alive.
        public static string GodTier() { var sb = new System.Text.StringBuilder(); foreach (var a in ScallywagNights.Game.Actor.All) if (a.characterId == "bully" || a.characterId == "papo") { a.Damage(10000, GameBootstrap.Instance.Player.GetComponent<ScallywagNights.Game.Actor>()); sb.Append($"{a.characterId} hp {a.health:F0} dead {a.dead}; "); } return sb.Length == 0 ? "none nearby" : sb.ToString(); }
        public static string Hostility(string turf, int zone, string intruder) => ScallywagNights.Game.Factions.AttacksIntruder(turf, zone, intruder).ToString();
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
        // Fire test: keep aiming at the nearest living non-player character for `seconds`.
        static System.Collections.IEnumerator AimLoop(float seconds)
        {
            var gb = GameBootstrap.Instance; float end = Time.time + seconds;
            while (Time.time < end)
            {
                ScallywagNights.Game.Actor aimAt = null; float bd = 1e9f; var pp = gb.Player.transform.position;
                foreach (var a in ScallywagNights.Game.Actor.All) if (a && !a.dead && !a.isPlayer) { float d = (a.transform.position - pp).sqrMagnitude; if (d < bd) { bd = d; aimAt = a; } }
                if (aimAt == null) { ScallywagNights.Game.PlayerWeapons.TestFireUntil = Time.time + 0.2f; yield return null; continue; }
                var cam = Camera.main.transform; var to = aimAt.Chest - cam.position;
                gb.Player.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; gb.Player.Pitch = -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg;
                ScallywagNights.Game.PlayerWeapons.TestFireUntil = Time.time + 0.2f; yield return null;
            }
            ScallywagNights.Game.PlayerWeapons.TestFireUntil = 0;
        }
        public static string GameInfo() { var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var a = gb.Player.GetComponent<ScallywagNights.Game.Actor>(); var wp = gb.Player.GetComponent<ScallywagNights.Game.PlayerWeapons>(); return $"hp {a.health:F0} cash {ScallywagNights.Game.GameState.Cash} wanted {ScallywagNights.Game.Police.Wanted} heat {ScallywagNights.Game.Police.Heat:F1} police units {ScallywagNights.Game.Police.Instance.UnitCount} weapon {wp.Def.name} peds {Object.FindAnyObjectByType<Traffic.Pedestrians>().Active} palms {Object.FindAnyObjectByType<World.StreetProps>().PalmCount} actors {ScallywagNights.Game.Actor.All.Count}"; }
        public static string District(int zone)
        {
            var gb = GameBootstrap.Instance; if (gb == null) return "not playing"; var w = WorldData.Load(); var c = w.ZoneCentre(zone);
            // Land on the nearest footway vertex so the player never starts inside a building.
            float best = 1e12f; Vector3 at = c; foreach (var p in w.paths) for (int i = 0; i < p.pts.Length; i += 2) { float d = (p.pts[i] - c.x) * (p.pts[i] - c.x) + (p.pts[i + 1] - c.z) * (p.pts[i + 1] - c.z); if (d < best) { best = d; at = new Vector3(p.pts[i], 0, p.pts[i + 1]); } }
            gb.Player.Teleport(at + Vector3.up, 0); return "ok " + at;
        }
        // Arena test hooks: start a match without the menu, and read its state.
        public static string ArenaStart(string site, int format, string home, string away, string character)
        {
            Arena.ArenaSetup.Site = System.Array.Find(Arena.ArenaSetup.Sites, s => s.id == site) ?? Arena.ArenaSetup.Sites[0];
            Arena.ArenaSetup.Format = (Arena.ArenaFormat)format;
            Arena.ArenaSetup.Home = new Arena.TeamPick { faction = home == "free" ? null : home, character = character };
            Arena.ArenaSetup.Away = new Arena.TeamPick { faction = away == "free" ? null : away };
            PlayerPrefs.SetString("playAs", character); Arena.ArenaSetup.Pending = true; Game.Session.Started = true; Time.timeScale = 1;
            UnityEngine.SceneManagement.SceneManager.LoadScene(0); return "loading arena";
        }
        public static string ArenaStatus() => Arena.ArenaMatch.Instance ? Arena.ArenaMatch.Instance.Status : "no match" + (Story.MainMenu.Open ? " (menu open)" : "");
        public static string ArenaSlots()
        {
            var m = Arena.ArenaMatch.Instance; if (!m) return "no match"; var sb = new System.Text.StringBuilder();
            foreach (var s in m.Slots)
                sb.Append($"[{s.team}] {s.Name} {s.kind} hp {(s.actor ? s.actor.health : -1):F0} dead {(s.actor && s.actor.dead)} rag {(s.actor && s.actor.ragdolled)} K{s.kills} D{s.deaths} respawnAt {s.respawnAt:F1} now {Time.time:F1} pos {(s.actor ? s.actor.transform.position.ToString("F0") : "-")} " +
                    (s.bot ? $"onMesh {s.bot.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh} w{s.bot.weapon}" : "") + " | ");
            return sb.ToString();
        }
        public static string ArenaKillMe() { var gb = GameBootstrap.Instance; var a = gb ? gb.Player.GetComponent<Game.Actor>() : null; if (!a) return "no player"; a.Damage(999, null); return ArenaSlots(); }
        public static string Snitch() { var gb = GameBootstrap.Instance; return gb ? Game.Police.Snitch(gb.Player.GetComponent<Game.Actor>()) : "no player"; }
        public static string PoliceUnits() => Game.Police.Status();
        public static string HealthOf(string id) { foreach (var a in Game.Actor.All) if (a && a.characterId == id) return $"{id} hp {a.health:F0}/{a.maxHealth:F0} invincible {a.invincible} dead {a.dead}"; return "none " + id; }
        public static string ArenaMode(string mode) { Arena.ArenaSetup.Mode = mode == "tdm" ? Arena.ArenaMode.TeamDeathmatch : Arena.ArenaMode.Territory; return Arena.ArenaSetup.ModeName; }
        public static string ArenaGoFlag(int i) => Arena.ArenaMatch.Instance ? Arena.ArenaMatch.Instance.TestGoFlag(i) : "no match";
        public static string ArenaControl(int team, float seconds) { if (Arena.ArenaMatch.Instance) Arena.ArenaMatch.Instance.TestControl(team, seconds); return ArenaStatus(); }
        public static string ArenaClass(string id) { var c = System.Array.Find(Arena.ArenaSetup.Classes, k => k.id == id); if (c != null) Arena.ArenaSetup.PlayerClass = c; return Arena.ArenaSetup.PlayerClass.name; }
        public static string Frag() { var gb = GameBootstrap.Instance; var w = gb ? gb.Player.GetComponent<Game.PlayerWeapons>() : null; return w ? w.TestThrow() : "no player"; }
        public static string Equip(int slot) { var gb = GameBootstrap.Instance; var w = gb ? gb.Player.GetComponent<Game.PlayerWeapons>() : null; return w ? w.TestEquip(slot) : "no player"; }
        public static string Loot() { var sb = new System.Text.StringBuilder($"{Arena.LootBag.All.Count} bags: "); foreach (var b in Arena.LootBag.All) if (b) sb.Append($"[{b.owner} @ {b.transform.position.x:0},{b.transform.position.z:0}: {b.Summary}] "); return sb.ToString(); }
        public static string GoLoot() { var gb = GameBootstrap.Instance; var b = Arena.LootBag.All.Count > 0 ? Arena.LootBag.All[0] : null; if (!b || !gb) return "no bag"; gb.Player.Teleport(b.transform.position + Vector3.up * .3f, 0); return "at " + b.owner + "'s gear"; }
        public static string Gear() { var gb = GameBootstrap.Instance; var w = gb ? gb.Player.GetComponent<Game.PlayerWeapons>() : null; if (!w) return "no player"; var sb = new System.Text.StringBuilder($"holding {w.Def.name}, frags {w.grenades}: "); for (int i = 1; i < Game.PlayerWeapons.Defs.Length; i++) if (w.owned[i]) sb.Append($"{Game.PlayerWeapons.Defs[i].name} {w.ammo[i]}/{w.reserve[i]}; "); return sb.ToString(); }
        // Test: a blast `ahead` m in front of the camera, then the game freezes `freezeAfter` s later so a screenshot catches it (Resume to go on).
        public static string Boom(float ahead, float freezeAfter)
        {
            var gb = GameBootstrap.Instance; var cam = Camera.main; if (!gb || !cam) return "no player";
            var f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized; var at = gb.Player.transform.position + f * ahead + Vector3.up * .3f;
            Game.Explosives.Explode(at, Game.Explosives.RocketRadius, 0, null);
            if (freezeAfter > 0) { Time.timeScale = 0; Game.ExplosionFx.Last.hold = freezeAfter; Game.ExplosionFx.Last.Pose(freezeAfter); } return "boom at " + at;
        }
        static System.Collections.IEnumerator FreezeLater(float s) { yield return new WaitForSecondsRealtime(s); Time.timeScale = 0; }
        public static string Resume() { Time.timeScale = 1; foreach (var fx in Object.FindObjectsByType<Game.ExplosionFx>(FindObjectsSortMode.None)) Object.Destroy(fx.gameObject); return "running"; }
        public static string TowerParts(float minHeight)
        {
            var lm = World.Landmarks.Instance; if (!lm || !lm.Tower) return "no tower"; var sb = new System.Text.StringBuilder();
            var all = lm.Tower.GetComponentsInChildren<Renderer>(); var tb = all[0].bounds; foreach (var r in all) tb.Encapsulate(r.bounds);
            sb.Append($"tower bounds {tb.min} {tb.max} parts {all.Length}\n");
            foreach (var r in all) if (r.bounds.size.y >= minHeight) sb.Append($"{r.name} mat {r.sharedMaterial?.name} {r.bounds.min.ToString("F0")}..{r.bounds.max.ToString("F0")}\n");
            return sb.ToString();
        }
        public static string Estate() => World.ScallywagEstate.Instance ? World.ScallywagEstate.Instance.Status : "no estate";
        public static string Abduct() { var m = World.MothershipAbductions.Instance; if (!m) return "no mothership"; m.SweepNow(); return $"sweeping · lifting {m.Lifting} delivered {m.Delivered}"; }
        public static string RoamStart(string character) { Game.OpenRoam.Launch(character); return "loading open roam"; }
        public static string Roam() { var gb = GameBootstrap.Instance; return Game.OpenRoam.Active ? $"roam · inside {Game.OpenRoam.Allows(gb.Player.transform.position)} prompt '{Game.GameState.Prompt}' cabs {string.Join(", ", Game.Uzer.Instance ? Game.Uzer.Instance.Places.ConvertAll(p => p.name) : new System.Collections.Generic.List<string>())} arena {Arena.ArenaMatch.Active}" : "not roaming"; }
        public static string RangeStart(string character) { Arena.ShootingRange.Launch(character); return "loading range"; }
        public static string Range() => Arena.ShootingRange.Instance ? Arena.ShootingRange.Instance.Status : "no range";
        public static string Optic(int slot, int type) { var p = Game.FirstPersonPreset.For(slot); p.optic = (Game.OpticType)type; PlayerPrefs.SetInt("fp.optic" + slot, type); return Game.FirstPersonPreset.OpticName(p.optic); }
        public static string AimFor(float seconds) { var gb = GameBootstrap.Instance; if (!gb) return "no player"; Player.PlayerController.TestAimUntil = Time.time + seconds; return "aiming"; }
        public static string Letters() => World.Lettering.Dump(System.IO.Path.Combine(Application.dataPath, "../Bridge/atlas.png"));
        public static string FlightPose() { var gb = GameBootstrap.Instance; var f = gb ? gb.Player.GetComponent<Player.FlightPose>() : null; return f ? $"flying {gb.Player.Flying} reach {f.Weight:0.00} pitch {f.Pitch:0}" : "no pose"; }
        public static string Stick(float x, float y, float seconds) { Player.PlayerController.TestMove = new Vector2(x, y); Player.PlayerController.TestMoveUntil = Time.time + seconds; return "stick"; }
        // Follows the player with a camera from the side (yaw offset in degrees, metres away): for poses in motion.
        public static string SideView(float offset, float metres) => SideViewUp(offset, metres, .15f);
        public static string SideViewUp(float offset, float metres, float height)
        {
            var gb = GameBootstrap.Instance; if (!gb) return "no player";
            foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
                if (v.profile && v.profile.TryGet<UnityEngine.Rendering.HighDefinition.DepthOfField>(out var dof)) dof.active = false;   // sharp close-ups
            var brain = Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>(); if (brain) brain.enabled = false;
            var f = Camera.main.GetComponent<SideCam>() ?? Camera.main.gameObject.AddComponent<SideCam>(); f.target = gb.Player.transform; f.offset = offset; f.metres = metres; f.height = height;
            return "following";
        }
        [DefaultExecutionOrder(20000)]
        sealed class SideCam : MonoBehaviour
        {
            internal Transform target; internal float offset, metres, height;
            void LateUpdate()
            {
                if (!target) return; var an = target.GetComponentInChildren<Animator>(); var hip = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null;
                var c = hip ? hip.position + target.forward * .3f : target.position + Vector3.up * 1.0f;   // level with the body
                var eye = c + Quaternion.Euler(0, target.eulerAngles.y + offset, 0) * Vector3.forward * metres + Vector3.up * height;
                transform.SetPositionAndRotation(eye, Quaternion.LookRotation(c - eye, Mathf.Abs(height) > metres * 2 ? target.forward : Vector3.up));
            }
        }
        public static string FlyHold(int on) { Player.FlightPose.TestHold = on != 0; return "hold " + (on != 0); }
        // Bone positions in the player's frame (x right, y up, z forward), metres from the feet: for pose checks.
        public static string Bones()
        {
            var gb = GameBootstrap.Instance; var a = gb ? gb.Player.animator : null; if (!a || !a.isHuman) return "no rig";
            var t = gb.Player.transform; var sb = new System.Text.StringBuilder($"anim local {a.transform.localEulerAngles} scale {a.transform.lossyScale} hipsFwd {t.InverseTransformDirection(a.GetBoneTransform(HumanBodyBones.Hips).forward)} bodyFwd {t.InverseTransformDirection(a.bodyRotation * Vector3.forward)} ");
            foreach (var b in new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.Chest })
            { var x = a.GetBoneTransform(b); if (x) { var l = t.InverseTransformPoint(x.position); sb.Append($"{b} ({l.x:0.00},{l.y:0.00},{l.z:0.00}) "); } }
            return sb.ToString();
        }
        public static string Rigs()
        {
            var gb = GameBootstrap.Instance; if (!gb) return "no player"; var sb = new System.Text.StringBuilder($"pc.animator {(gb.Player.animator ? gb.Player.animator.name : "none")} | ");
            foreach (var an in gb.Player.GetComponentsInChildren<Animator>(true)) sb.Append($"anim {an.name} human {an.isHuman} enabled {an.enabled} active {an.gameObject.activeInHierarchy} | ");
            foreach (var r in gb.Player.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sb.Append($"smr {r.name} root {(r.rootBone ? r.rootBone.name + "<" + r.rootBone.parent?.name : "-")} on {r.enabled && r.gameObject.activeInHierarchy} | ");
            return sb.ToString();
        }
        public static string FlightPoseOff(int on) { Player.FlightPose.TestOff = on != 0; return "pose off " + (on != 0); }
        // Captures the real game frame at the end of a frame (what the player sees, HUD included).
        public static string Capture(string file)
        {
            var gb = GameBootstrap.Instance; if (!gb) return "no game"; gb.StartCoroutine(CaptureAtEnd(file)); return "capturing";
        }
        static System.Collections.IEnumerator CaptureAtEnd(string file)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "../Bridge/" + file), t.EncodeToPNG()); Object.Destroy(t);
        }
        // Character lineup for facing checks: spawns catalogue characters (page of 8) in a row in front of the camera,
        // each turned to face it, and points the camera at them.
        static GameObject lineup;
        public static string Lineup(int page)
        {
            var gb = GameBootstrap.Instance; var cat = Characters.CharacterCatalog.Instance; if (!gb || !cat) return "no game";
            if (lineup) Object.Destroy(lineup); lineup = new GameObject("Lineup");
            var list = cat.characters.FindAll(c => c != null && c.prefab);
            var t = gb.Player.transform; var basePos = t.position + t.forward * 5.5f; var across = t.right; var ids = new System.Text.StringBuilder();
            int from = page * 8, n = Mathf.Min(8, list.Count - from);
            for (int i = 0; i < n; i++)
            {
                var e = list[from + i]; var pos = basePos + across * ((i - (n - 1) / 2f) * 1.05f);
                var go = cat.Spawn(e.id, pos, Quaternion.LookRotation(-t.forward), lineup.transform); ids.Append(i).Append(':').Append(e.id).Append(' ');
                if (go) foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
            }
            var brain = Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>(); if (brain) brain.enabled = false;
            var side = Camera.main.GetComponent<SideCam>(); if (side) Object.Destroy(side);
            var eye = t.position + Vector3.up * 1.2f + t.forward * .8f; Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(basePos + Vector3.up * .9f - eye));
            return $"{list.Count} characters; page {page}: {ids}";
        }
        // The lighting as it stands: lights, exposure, sky and every active volume's weight.
        public static string LightReport()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) sb.Append($"[{l.name} on {l.isActiveAndEnabled} {l.intensity:0} {l.lightUnit} useT {l.useColorTemperature} T {l.colorTemperature:0} col {l.color} dimmer {(l.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>() is var hd && hd ? hd.lightDimmer : -1)}] ");
            foreach (var vol in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
            {
                var prof = vol.HasInstantiatedProfile() ? vol.profile : vol.sharedProfile; if (!prof) continue;
                sb.Append($"<{vol.name}: ");
                foreach (var c in prof.components)
                {
                    if (!c.active) continue;
                    sb.Append(c.GetType().Name);
                    if (c is UnityEngine.Rendering.HighDefinition.Exposure ex) sb.Append($"({ex.mode.value} {ex.fixedExposure.value:0.0} c{ex.compensation.value:0.0} {(ex.mode.overrideState ? "ov" : "")})");
                    if (c is UnityEngine.Rendering.HighDefinition.GradientSky gs) sb.Append($"(top {gs.top.value} mid {gs.middle.value} exp {gs.exposure.value:0.0})");
                    if (c is UnityEngine.Rendering.HighDefinition.VisualEnvironment ve) sb.Append($"(sky {ve.skyType.value})");
                    if (c is UnityEngine.Rendering.HighDefinition.PhysicallyBasedSky) sb.Append("(pbsky)");
                    if (c is UnityEngine.Rendering.HighDefinition.HDRISky hs) sb.Append($"(hdri exp {hs.exposure.value:0.0})");
                    if (c is UnityEngine.Rendering.HighDefinition.ColorAdjustments ca) sb.Append($"(post {ca.postExposure.value:0.00}{(ca.postExposure.overrideState?"*":"")} con {ca.contrast.value:0}{(ca.contrast.overrideState?"*":"")} sat {ca.saturation.value:0}{(ca.saturation.overrideState?"*":"")} hue {ca.hueShift.value:0}{(ca.hueShift.overrideState?"*":"")} filter {ca.colorFilter.value}{(ca.colorFilter.overrideState?"*":"")})");
                    if (c is UnityEngine.Rendering.HighDefinition.Tonemapping tm) sb.Append($"({tm.mode.value})");
                    if (c is UnityEngine.Rendering.HighDefinition.WhiteBalance wb) sb.Append($"(t {wb.temperature.value} tint {wb.tint.value})");
                    if (c is UnityEngine.Rendering.HighDefinition.IndirectLightingController il) sb.Append($"(ind {il.indirectDiffuseLightingMultiplier.value:0.00} refl {il.reflectionLightingMultiplier.value:0.00})");
                    sb.Append(' ');
                }
                sb.Append("> ");
            }
            foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
                sb.Append($"vol {v.name} p{v.priority} w{v.weight:0.00} {(v.sharedProfile ? v.sharedProfile.name : "-")}; ");
            return sb.ToString();
        }
        // What the ground under (x, z) is drawn with.
        public static string GroundAt(float x, float z)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.bounds.Contains(new Vector3(x, r.bounds.center.y, z)) || r.bounds.size.y > 3 || r.bounds.max.y > 3 || r.bounds.max.y < -2) continue;
                var m = r.sharedMaterial; if (!m) continue;
                var t = m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : null;
                sb.Append($"[{r.name} y{r.bounds.max.y:0.0} mat {m.name} base {(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-")} tex {(t ? t.name : "-")} st {(m.HasProperty("_BaseColorMap") ? m.GetTextureScale("_BaseColorMap").ToString() : "")} uvb {(m.HasProperty("_UVBase") ? m.GetFloat("_UVBase") : -1)}] ");
            }
            return sb.ToString();
        }
        // Every renderer whose bounds overlap a world box (centre x,y,z; half extents hx,hy,hz): what a room would collide with.
        public static string Around(float x, float y, float z, float hx, float hy, float hz)
        {
            var box = new Bounds(new Vector3(x, y, z), new Vector3(hx, hy, hz) * 2); var sb = new System.Text.StringBuilder(); int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || !r.bounds.Intersects(box)) continue; if (++n > 60) continue;
                var b = r.bounds; sb.Append($"[{r.name}<{(r.transform.parent ? r.transform.parent.name : "-")} min {b.min.x:0},{b.min.y:0},{b.min.z:0} max {b.max.x:0},{b.max.y:0},{b.max.z:0}] ");
            }
            return n + " renderers: " + sb;
        }
        // A fixed camera (world position, yaw, pitch, vertical fov) until Look(0,0,0,0,0,0) hands it back to the player camera.
        public static string Look(float x, float y, float z, float yaw, float pitch, float fov)
        {
            var pc = Object.FindAnyObjectByType<Player.PlayerCamera>(); var cam = Camera.main; if (!cam) return "no camera";
            if (fov <= 0) { if (pc) pc.Override = false; return "camera returned"; }
            if (pc) pc.Override = true; var side = cam.GetComponent<SideCam>(); if (side) Object.Destroy(side);
            cam.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0)); cam.fieldOfView = fov; return "looking";
        }
        // Sits the player in the nearest free seat (as pressing E beside it would); SitNearest(0) stands up.
        public static string SitNearest(int on)
        {
            var gb = GameBootstrap.Instance; if (!gb) return "no game"; var pc = gb.Player;
            var inst = typeof(World.SeatInteraction).GetField("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null) as World.SeatInteraction;
            if (!inst) return "no seating";
            if (on == 0) return "stood " + inst.Leave(true);
            World.Seat best = null; int slot = -1; float bd = float.MaxValue;
            foreach (var seat in World.Seat.Active) for (int i = 0; i < seat.Capacity; i++)
            { if (seat.Occupant(i)) continue; float d = (seat.Position(i) - pc.transform.position).sqrMagnitude; if (d < bd) { bd = d; best = seat; slot = i; } }
            if (!best) return "no free seat";
            return $"sit {best.transform.parent.name} slot {slot} at {Mathf.Sqrt(bd):0.0} m: " + inst.Sit(pc, best, slot);
        }
        public static string CommandDoor(int open) { var o = World.VipOffice.Instance; if (!o) return "no office"; o.TestCommandDoor(open != 0); return "command door " + (open != 0); }
        public static string OfficeTeleport(float x, float z, float yaw) { var o = World.SkydeckDestinations.Office; var gb = GameBootstrap.Instance; if (!o || !gb) return "no office"; gb.Player.Teleport(o.TransformPoint(new Vector3(x, .1f, z)), o.eulerAngles.y + yaw); gb.Player.Yaw = o.eulerAngles.y + yaw; return "ok"; }
        // Teleports the player to a point in the Skydeck venue's frame (x east, z north, y up from the deck).
        // the tattoo shop (Tower 1, floor 3): podium-local x/z on the shop floor
        public static string ShopTeleport(float x, float z, float yaw) { var e = World.ScallywagEstate.Instance; var gb = GameBootstrap.Instance; if (!e || !gb) return "no estate"; var at = e.ShopWorld(new Vector3(x, World.ScallywagEstate.SF + .1f, z)); gb.Player.Teleport(at, yaw); gb.Player.Yaw = yaw; return "ok " + at; }
        public static string ShopWorld(float x, float y, float z) { var e = World.ScallywagEstate.Instance; return e ? e.ShopWorld(new Vector3(x, y, z)).ToString("F2") : "no estate"; }
        public static string Shop() { var l = World.TattooShopLife.Instance; var e = World.ScallywagEstate.Instance; return (e ? e.Status + " · " : "") + (l ? l.Report() : "no shop life"); }
        public static string ShopBook(int design) { var l = World.TattooShopLife.Instance; return l ? l.Book(design) : "no shop"; }
        public static string ShopStation(int i) { var l = World.TattooShopLife.Instance; return l ? l.Teleport(i) : "no shop"; }
        public static string ShopChair(int i) { var l = World.TattooShopLife.Instance; return l ? l.SitPlayer(i) : "no shop"; }
        public static string ShopEV(float ev) { var e = World.ScallywagEstate.Instance; if (!e) return "no estate"; e.SetShopEV(ev); return "ev " + ev; }
        public static string TowerGo(int floor) { var t = World.TowerElevators.Instance; return t ? t.Go(floor) : "no elevators"; }
        public static string Tower2Go(int floor) { var t = World.TowerElevators.Instance; return t ? t.Go(floor, 2) : "no elevators"; }
        public static string TowerReport() { var t = World.TowerElevators.Instance; return t ? t.Report() : "no elevators"; }
        public static string ShopInkReport() { var l = World.TattooShopLife.Instance; return l ? l.InkReport() : "no shop"; }
        public static string ShopInk(int design) { var gb = GameBootstrap.Instance; if (!gb) return "no"; PlayerPrefs.SetInt(World.TattooShopLife.InkKey(gb.CharacterId), design); var l = World.TattooShopLife.Instance; if (l) l.ApplyPlayerInk(); return "ink " + design; }
        public static string DeckTeleport(float x, float y, float z, float yaw) { var v = World.SkydeckVenue.Instance; var gb = GameBootstrap.Instance; if (!v || !gb) return "no venue"; gb.Player.Teleport(v.World(new Vector3(x, y, z)), yaw); gb.Player.Yaw = yaw; return "ok " + v.World(new Vector3(x, y, z)); }
        public static string DeckLook(float x, float y, float z, float yaw, float pitch, float fov) { var v = World.SkydeckVenue.Instance; if (!v) return "no venue"; var p = v.World(new Vector3(x, y, z)); return Look(p.x, p.y, p.z, yaw, pitch, fov); }
        // Live tuning of the executive office's exposure and sky ambient (day/night).
        public static string OfficeBrightness(float k) { World.VipOffice.Brightness = k; return "office brightness " + k; }
        public static string OfficeExposure(float dayEV, float nightEV, float dayAmbient, float nightAmbient)
        {
            World.VipOffice.DayEV = dayEV; World.VipOffice.NightEV = nightEV; World.VipOffice.DayAmbient = dayAmbient; World.VipOffice.NightAmbient = nightAmbient;
            return $"office EV day {dayEV} night {nightEV} ambient {dayAmbient}/{nightAmbient} night weight {World.WorldTimeManager.NightWeight:0.00}";
        }
        // Office-local camera: like Look, but in the executive office's frame.
        public static string OfficeLook(float x, float y, float z, float yaw, float pitch, float fov)
        {
            var o = World.SkydeckDestinations.Office; if (!o) return "no office"; var p = o.TransformPoint(new Vector3(x, y, z));
            return Look(p.x, p.y, p.z, o.eulerAngles.y + yaw, pitch, fov);
        }
        public static string Where() { var gb = GameBootstrap.Instance; if (!gb) return "no player"; var c = Camera.main; return $"player {gb.Player.transform.position} yaw {gb.Player.Yaw:0} cam {(c ? c.transform.position + " fwd " + c.transform.forward : "none")}"; }
        public static string HitPlayer(float amount, float yawFrom) { var gb = GameBootstrap.Instance; if (!gb) return "no"; var me = gb.Player.GetComponent<Game.Actor>(); var src = new GameObject("Test attacker").AddComponent<Game.Actor>(); src.transform.position = me.transform.position + Quaternion.Euler(0, yawFrom, 0) * Vector3.forward * 6; me.Damage(amount, src); Object.Destroy(src.gameObject, .1f); return $"hp {me.health:0} armor {me.armor:0}"; }
        public static string ArenaEnd() { if (Arena.ArenaMatch.Instance) Arena.ArenaMatch.Instance.TestEnd(); return ArenaStatus(); }
        public static string FireAt(int weapon, float seconds) { var gb = GameBootstrap.Instance; var w = gb.Player.GetComponent<ScallywagNights.Game.PlayerWeapons>(); if (w == null) return "no weapons"; w.Select(weapon); gb.StartCoroutine(AimLoop(seconds)); return "firing " + w.Def.name; }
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
        public static string Crouch(int on) { GameBootstrap.Instance.Player.SetCrouching(on != 0); return "ok"; }
        public static string FishAuto(int on) { Activities.Fishing.AutoStrike = on != 0; return "ok"; }
        public static string FishPress() { Activities.Fishing.TestPress = true; return "ok"; }
        public static string FishState() => $"state {Activities.Fishing.TestState} prompt '{ScallywagNights.Game.GameState.Prompt}' caught {Activities.Fishing.Caught} species {Activities.Fishing.Species}";
        public static string TagHold(float seconds) { Activities.Graffiti.TestHoldUntil = Time.time + seconds; return "prompt '" + ScallywagNights.Game.GameState.Prompt + "' tags " + ScallywagNights.Game.GameState.Tags.Count; }
        public static string Prompt() => ScallywagNights.Game.GameState.Prompt;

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

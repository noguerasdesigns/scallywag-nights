// Runs zombie outbreaks in free roam. Schedules events on a game-minute interval (difficulty preset), rolls the major-
// outbreak chance once per eligible event, caps the population, and tracks every outbreak through five stages:
//   1 Resurrection (a ritual is charging) · 2 Local outbreak (the dead are up) · 3 Faction alert (the district's crew
//   turns out, rivals smell weakness) · 4 Citywide emergency (police containment units and a mech) · 5 Contained/Collapse.
// Event types: Graveyard Rising, Midnight Sprint, Dead Zone, Cemetery Siege, Black Resurrection (+ scripted mission ones).
// Zombies far from the player are kept as numbers ("virtual") and only become bodies inside the simulation radius, out
// of sight or climbing out of their graves; bodies are pooled. Nothing here runs during a story mission unless the
// mission asks for it, and no outbreak changes an authored mission outcome.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.World;
using ScallywagNights.Story;

namespace ScallywagNights.Outbreak
{
    public class OutbreakManager : MonoBehaviour
    {
        public static OutbreakManager Instance { get; private set; }
        public OutbreakSettings settings;
        public enum Kind { GraveyardRising, MidnightSprint, DeadZone, CemeterySiege, BlackResurrection, Scripted }

        public class Outbreak
        {
            public int id; public Kind kind; public CemeteryZone cem; public Vector3 centre, pack; public Vector3? sprintTo; public int zone;
            public int virtualCount, spawned, killed, playerKills, stage = 1; public bool ritualPending, ended, alerted, emergency, scripted, collapsed;
            public float started, endsAt = -1, collapseSince = -1, nextDeadZoneSpawn; public string mix;
            public readonly List<Zombie> zombies = new List<Zombie>(); public readonly List<Brawler> responders = new List<Brawler>();
            public int Alive { get { int n = 0; foreach (var z in zombies) if (z && !z.Dead) n++; return n; } }
            public int Remaining => Alive + virtualCount + (ritualPending ? 1 : 0);
            public Vector3? NearestAlive(Vector3 p) { Vector3? best = null; float bd = float.MaxValue; foreach (var z in zombies) if (z && !z.Dead) { float d = (z.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; best = z.transform.position; } } return best; }
            public bool Done => ended || (!ritualPending && virtualCount == 0 && Alive == 0 && spawned > 0);
            public string Label => kind switch { Kind.GraveyardRising => "Graveyard Rising", Kind.MidnightSprint => "Midnight Sprint", Kind.DeadZone => "Dead Zone", Kind.CemeterySiege => "Cemetery Siege", Kind.BlackResurrection => "Black Resurrection", _ => "Outbreak" };
        }

        public readonly List<Outbreak> outbreaks = new List<Outbreak>();
        public readonly Dictionary<string, CemeteryZone> cemeteries = new Dictionary<string, CemeteryZone>();
        readonly Dictionary<string, Stack<Zombie>> pool = new Dictionary<string, Stack<Zombie>>();
        Transform bodies; float nextEvent; int nextId = 1; public int TotalKilled, TotalSpawned;
        public static bool TestForceSchedule;

        void Awake() { Instance = this; settings = OutbreakSettings.Load(); }

        void Start()
        {
            bodies = new GameObject("Zombies (pooled)").transform; bodies.SetParent(transform, false);
            foreach (var s in settings.cemeteries) cemeteries[s.id] = CemeteryZone.Build(s, transform);
            nextEvent = Time.time + settings.firstEventGameMinutes * settings.secondsPerGameMinute;
            Debug.Log($"[outbreak] {cemeteries.Count} cemeteries, difficulty {settings.difficulty}, {settings.variants.Length} variants");
        }

        public CemeteryZone Cemetery(string id) => id != null && cemeteries.TryGetValue(id, out var c) ? c : null;
        public OutbreakPreset Preset => settings.Preset;
        public int Population { get { int n = 0; foreach (var o in outbreaks) n += o.Alive + o.virtualCount; return n; } }
        public int Simulated => Zombie.Live.Count;

        // ------------------------------------------------------------------ helpers shared with the zombies
        public static Actor NearestPrey(Vector3 p, float range, Actor self)
        {
            Actor best = null; float bd = range * range;
            foreach (var a in Actor.All)
            {
                if (a == null || a == self || a.dead || a.faction == Factions.Undead || a.characterId == "resurrection-rig") continue;
                float d = (a.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; best = a; }
            }
            return best;
        }
        public static bool DeadNear(Vector3 p, float r) { foreach (var z in Zombie.Live) if (z && !z.Dead && (z.transform.position - p).sqrMagnitude < r * r) return true; return false; }
        public static bool PlayerNear(Vector3 p, float r) { var gb = GameBootstrap.Instance; return gb && gb.Player && (gb.Player.transform.position - p).sqrMagnitude < r * r; }
        public static bool InView(Vector3 p)
        {
            var cam = Camera.main; if (cam == null) return false; var v = cam.WorldToViewportPoint(p + Vector3.up);
            if (v.z < 0 || v.x < -0.1f || v.x > 1.1f || v.y < -0.1f || v.y > 1.1f) return false;
            return !Physics.Linecast(cam.transform.position, p + Vector3.up * 1.2f, Zombie.Mask, QueryTriggerInteraction.Ignore) || v.z < 25;
        }
        static Vector3 PlayerPos => GameBootstrap.Instance.Player.transform.position;

        // ------------------------------------------------------------------ scheduling
        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return;
            bool quiet = MainMenu.Open || Cinematics.Playing || (Missions.Instance && Missions.Instance.Current != null);
            if (settings.enabledInFreeRoam && (Time.time > nextEvent || TestForceSchedule) && !quiet)
            {
                TestForceSchedule = false; nextEvent = Time.time + Preset.intervalGameMinutes * settings.secondsPerGameMinute;
                if (Population < Preset.maxActive * 0.8f) StartScheduled();
            }
            for (int i = outbreaks.Count - 1; i >= 0; i--) Tick(outbreaks[i]);
        }

        // One roll per eligible event: major (Dead Zone / Cemetery Siege / Black Resurrection) or minor (Rising / Sprint).
        public Outbreak StartScheduled()
        {
            bool major = Random.value < Preset.majorChance;
            Kind k = major ? (Random.value < 0.15f ? Kind.BlackResurrection : Random.value < 0.5f ? Kind.CemeterySiege : Kind.DeadZone) : (Random.value < 0.55f ? Kind.GraveyardRising : Kind.MidnightSprint);
            return Begin(k, null);
        }

        CemeteryZone PickCemetery() { var list = new List<CemeteryZone>(cemeteries.Values); list.RemoveAll(c => c.RitualActive); if (list.Count == 0) return null; foreach (var c in list) if (c.site.primary && Random.value < 0.5f) return c; return list[Random.Range(0, list.Count)]; }

        public Outbreak Begin(Kind k, string cemId, int countOverride = -1)
        {
            var cem = Cemetery(cemId) ?? PickCemetery(); if (cem == null && k != Kind.DeadZone) return null;
            var o = new Outbreak { id = nextId++, kind = k, cem = cem, started = Time.time, centre = cem ? cem.Centre : PlayerPos };
            o.zone = WorldData.Load().Zone(o.centre.x, o.centre.z); outbreaks.Add(o);
            int n = countOverride > 0 ? countOverride : Preset.zombiesPerRitual;
            switch (k)
            {
                case Kind.GraveyardRising: Ritual(o, n); break;
                case Kind.MidnightSprint: Ritual(o, n); o.sprintTo = PlayerPos; o.mix = "runner,runner,runner,stalker"; break;
                case Kind.CemeterySiege: Ritual(o, n); Siege(o); break;
                case Kind.BlackResurrection:
                    o.mix = "runner,revenant,brute,stalker,shambler,crawler,revenant"; o.stage = 3; Ritual(o, n * 2);
                    foreach (var c in cemeteries.Values) if (c != cem && !c.RitualActive) { var o2 = new Outbreak { id = nextId++, kind = k, cem = c, started = Time.time, centre = c.Centre, mix = o.mix, stage = 3 }; o2.zone = WorldData.Load().Zone(c.Centre.x, c.Centre.z); outbreaks.Add(o2); Ritual(o2, n); }
                    GameState.ShowBanner("BLACK RESURRECTION · every cemetery in New Miami is waking up", 6); break;
                case Kind.DeadZone:
                    {
                        var pp = PlayerPos; o.zone = WorldData.Load().Zone(pp.x, pp.z); o.centre = pp; o.cem = null; o.endsAt = Time.time + 6 * 60 * settings.secondsPerGameMinute / 4f + 120;
                        o.virtualCount = Clamp(n * 2); o.ritualPending = false; o.stage = 2;
                        GameState.ShowBanner($"DEAD ZONE · {DistrictName(o.zone)} · stay off the open streets", 5); break;
                    }
            }
            Debug.Log($"[outbreak] #{o.id} {o.Label} at {(o.cem ? o.cem.site.displayName : DistrictName(o.zone))} · {n} · stage {o.stage}");
            return o;
        }

        int Clamp(int want) => Mathf.Max(0, Mathf.Min(want, Preset.maxActive - Population));

        void Ritual(Outbreak o, int n)
        {
            o.ritualPending = true;
            o.cem.BeginRitual(n, settings.ritualSeconds, o, ok =>
            {
                o.ritualPending = false;
                if (!ok) { if (o.spawned == 0) End(o, "contained"); return; }
                o.virtualCount += Clamp(n); o.spawned = Mathf.Max(o.spawned, 1); o.stage = Mathf.Max(o.stage, 2); o.pack = o.centre;
                if (PlayerNear(o.centre, 400)) GameState.ShowBanner($"{o.Label.ToUpperInvariant()} · the dead are rising at {o.cem.site.displayName} · {StreetNames.CrossStreets(o.centre)}", 5);
            });
            if (PlayerNear(o.centre, 250)) GameState.ShowBanner($"Outlanders are gathering at {o.cem.site.displayName}", 4);
        }

        // ------------------------------------------------------------------ per-outbreak simulation
        void Tick(Outbreak o)
        {
            if (o.ended) { Cleanup(o); return; }
            var pp = PlayerPos; float R = settings.simulationRadius;
            // a sprinting pack travels while virtual (5 m/s), heading for where the player was
            if (o.sprintTo.HasValue && o.virtualCount > 0 && !o.ritualPending) { o.pack = Vector3.MoveTowards(o.pack, o.sprintTo.Value, 5f * Time.deltaTime); if ((o.pack - o.sprintTo.Value).sqrMagnitude < 25) o.sprintTo = pp; }
            var src = o.sprintTo.HasValue ? o.pack : o.centre;
            // materialise bodies near the player (graves rise in place; packs and dead-zone walkers arrive from out of sight)
            if (o.virtualCount > 0 && Zombie.Live.Count < settings.maxSimulated)
            {
                bool deadZoneHere = o.kind == Kind.DeadZone && WorldData.Load().Zone(pp.x, pp.z) == o.zone;
                if (o.kind == Kind.DeadZone ? deadZoneHere && Time.time > o.nextDeadZoneSpawn : (src - pp).sqrMagnitude < R * R)
                {
                    int batch = Mathf.Min(o.virtualCount, o.kind == Kind.DeadZone ? 2 : 3, settings.maxSimulated - Zombie.Live.Count);
                    for (int i = 0; i < batch; i++) if (Materialise(o, src, i)) o.virtualCount--;
                    o.nextDeadZoneSpawn = Time.time + 6;
                }
            }
            // far bodies go back to being numbers (only when nobody can see them vanish)
            for (int i = o.zombies.Count - 1; i >= 0; i--) { var z = o.zombies[i]; if (z && !z.Dead && z.state != Zombie.State.Resurrect && (z.transform.position - pp).sqrMagnitude > (R + 50) * (R + 50) && !InView(z.transform.position)) { Recycle(z); o.virtualCount++; } }
            Escalate(o);
            if (o.kind == Kind.DeadZone && o.endsAt > 0 && Time.time > o.endsAt && o.Alive == 0) { o.virtualCount = 0; End(o, "lifted"); return; }
            if (o.Done && o.spawned > 0 && !o.ended) End(o, o.collapsed ? "collapse" : "contained");
        }

        bool Materialise(Outbreak o, Vector3 src, int i)
        {
            var def = PickVariant(o.mix); var pp = PlayerPos; Vector3 at; bool rise;
            if (o.cem != null && !o.sprintTo.HasValue && o.kind != Kind.DeadZone) { at = o.cem.GraveSpot(o.spawned + i); rise = true; }
            else
            {
                // out-of-sight street spot 60–120 m from the player, toward where the pack is coming from
                var dir = (src - pp); dir.y = 0; if (dir.sqrMagnitude < 1) dir = Random.insideUnitSphere; dir.y = 0; dir.Normalize();
                at = Vector3.zero; rise = false; bool ok = false;
                for (int k = 0; k < 8 && !ok; k++)
                {
                    var c = pp + Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * dir * Random.Range(60f, 120f);
                    at = Anchors.Footway(c); ok = (CityStreamer.Instance == null || CityStreamer.Instance.HasGroundNear(at)) && !InView(at) && (at - pp).sqrMagnitude > 50 * 50 && !Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.6f, 0.4f, Zombie.Mask, QueryTriggerInteraction.Ignore);
                }
                if (!ok) return false;
            }
            var z = Get(def); if (z == null) return false;
            z.Rise(Anchors.Ground(at), Random.Range(0, 360f), o, rise ? Random.Range(0f, 2.5f) : 0);
            if (!rise) z.Arrive();   // walked in from out of sight: no rising animation
            if (o.sprintTo.HasValue || o.kind == Kind.DeadZone) z.drift = pp;
            o.zombies.Add(z); o.spawned++; TotalSpawned++; return true;
        }

        ZombieDefinition PickVariant(string mix)
        {
            var vs = settings.variants;
            if (!string.IsNullOrEmpty(mix)) { var ids = mix.Split(','); var id = ids[Random.Range(0, ids.Length)].Trim(); foreach (var v in vs) if (v.id == id) return v; }
            float total = 0; foreach (var v in vs) total += v.weight; float r = Random.value * total;
            foreach (var v in vs) { r -= v.weight; if (r <= 0) return v; } return vs[0];
        }
        public ZombieDefinition Variant(string id) { foreach (var v in settings.variants) if (v.id == id) return v; return null; }

        Zombie Get(ZombieDefinition def)
        {
            if (pool.TryGetValue(def.id, out var st)) while (st.Count > 0) { var z = st.Pop(); if (z) { z.def = def; return z; } }
            var m = def.modelIds[Random.Range(0, def.modelIds.Length)]; return Zombie.Create(def, m, bodies);
        }
        public void Recycle(Zombie z)
        {
            if (z == null) return; if (z.owner != null) z.owner.zombies.Remove(z); z.owner = null; z.gameObject.SetActive(false);
            if (!pool.TryGetValue(z.def.id, out var st)) pool[z.def.id] = st = new Stack<Zombie>(); st.Push(z);
        }
        public void Killed(Zombie z)
        {
            TotalKilled++; var o = z.owner; if (o == null) return; o.killed++;
            if (z.PlayerKilled) { o.playerKills++; GameState.Cash += 2; }
        }

        // ------------------------------------------------------------------ escalation and responses
        void Escalate(Outbreak o)
        {
            int alive = o.Alive + o.virtualCount; var cap = Preset.maxActive;
            if (!o.ritualPending && o.spawned > 0) o.stage = Mathf.Max(o.stage, 2);
            if (o.stage < 3 && (alive >= Mathf.Max(6, cap * 0.2f) || o.killed >= 6 || o.kind == Kind.DeadZone && o.spawned >= 4)) o.stage = 3;
            if (o.stage < 4 && (alive >= cap * 0.5f || o.kind == Kind.BlackResurrection && o.spawned > 6)) o.stage = 4;
            if (o.stage >= 3 && !o.alerted) { o.alerted = true; FactionAlert(o); }
            if (o.stage >= 4 && !o.emergency) { o.emergency = true; Emergency(o); }
            // collapse: the dead outnumber the city's ability to respond for a minute and a half
            if (alive >= cap * 0.85f) { if (o.collapseSince < 0) o.collapseSince = Time.time; else if (Time.time - o.collapseSince > 90 && !o.collapsed) { o.collapsed = true; o.stage = 5; GameState.ShowBanner($"COLLAPSE · {DistrictName(o.zone)} has fallen to the dead", 6); } }
            else o.collapseSince = -1;
            // police drones notice large groups even when the player doesn't
            if (o.stage >= 2 && o.Alive > 0 && PlayerNear(o.centre, 250)) Police.Disturbance(o.centre);
        }

        static readonly Dictionary<int, (string faction, string leader, string[] crew, string line)> Defenders = new Dictionary<int, (string, string, string[], string)>
        {
            [1] = (Factions.Scallywags, null, new[] { "bodyguard", "bodyguard", "bodyguard" }, "Scallywag Industries security: hold the line, nothing gets near the towers."),
            [5] = (Factions.OchoKings, "thaiky", new[] { "ochoking1", "ochoking2", "ochoking3" }, "ThaiKy: Little Havana doesn't run. Barricade the block. Brickell's sending help."),
            [3] = (Factions.OTBoys, "bigbro", new[] { "otboy1", "otboy4", "otgirl3" }, "Big Bro: This is our street. Dead or alive, nobody takes it."),
            [4] = (Factions.Dragons, "ben", new[] { "dragon1", "dragon2", "dragon4" }, "Ben: Close the restaurant. Everyone else, with me."),
            [2] = (Factions.Dogs, null, new[] { "dog1", "dog2", "dog3", "dog4" }, "Dogs Commander: Checkpoint at the intersection. Fire discipline. Nothing walks past us."),
        };

        void FactionAlert(Outbreak o)
        {
            var pp = PlayerPos; int pz = WorldData.Load().Zone(pp.x, pp.z); int zone = PlayerNear(o.centre, settings.simulationRadius) ? o.zone : pz;
            bool has = Defenders.TryGetValue(zone, out var d);
            if (has && (PlayerNear(o.centre, 260) || o.kind == Kind.DeadZone))
            {
                if (Missions.Instance) Missions.Instance.ShowBark(Factions.Name(d.faction), d.line);
                var near = Centroid(o) ?? o.centre; var who = GameBootstrap.Instance.CharacterId;
                var ids = new List<string>(d.crew); if (d.leader != null && d.leader != who) ids.Add(d.leader);
                if (zone == 5) ids.Add("bodyguard");   // the Scallywags back their Ocho Kings allies
                for (int i = 0; i < ids.Count; i++) Respond(o, ids[i], ids[i] == "bodyguard" ? Factions.Scallywags : d.faction, near, i);
            }
            if (zone == 1 || o.zone == 1) GameState.ShowBanner("Bobby: I've got the outbreak on every camera in Brickell. Towers are locked down.", 5);
            if (GameBootstrap.Instance.CharacterId == "ninja" && o.cem != null && o.ritualPending) Missions.Instance?.ShowBark("Ben", $"The rig at {o.cem.site.displayName}. Get inside and break it before it fires.");
            // rivals exploit a weakened district (only if the free-roam event system is idle)
            var fe = FactionEvents.Instance; if (fe != null && Random.value < 0.5f && string.IsNullOrEmpty(FactionEvents.TestForce)) FactionEvents.TestForce = zone == 3 || zone == 5 ? "shipment" : "raid";
        }

        void Emergency(Outbreak o)
        {
            if (!PlayerNear(o.centre, 300) && o.kind != Kind.DeadZone) { GameState.ShowBanner("CITYWIDE EMERGENCY · police containment deployed", 4); return; }
            GameState.ShowBanner("CITYWIDE EMERGENCY · police drones tracking the outbreak · containment units inbound", 5);
            var near = Centroid(o) ?? o.centre;
            for (int i = 0; i < 4; i++) Respond(o, "cyborg", Factions.Police, near, i);
            var mech = Respond(o, "cyborg", Factions.Police, near, 5); if (mech) { mech.transform.localScale = Vector3.one * 1.7f; mech.actor.Setup("cyborg", Factions.Police, 600); mech.name = "Police Mech"; }
        }

        Brawler Respond(Outbreak o, string id, string faction, Vector3 near, int i)
        {
            var pp = PlayerPos; var from = near + Quaternion.Euler(0, i * 55 + Random.Range(0, 30), 0) * Vector3.forward * 38;
            var at = Anchors.Footway(from); if (InView(at) && (at - pp).sqrMagnitude < 30 * 30) at = Anchors.Footway(near + (near - pp).normalized * 45);
            var b = Brawler.Spawn(id, at, 0, faction, transform); if (b == null) return null;
            b.enemies.Add(Factions.Undead); if (o.kind == Kind.CemeterySiege || o.ritualPending) b.enemies.Add(Factions.Outlanders); b.walkTo = near; b.passive = false;
            o.responders.Add(b); return b;
        }

        void Siege(Outbreak o)
        {
            // the nearest crew (or the police) storms the site while the ritual charges
            var z = o.zone; string[] crew; string faction;
            if (Defenders.TryGetValue(z, out var d)) { crew = d.crew; faction = d.faction; } else { crew = new[] { "dog1", "dog2", "dog3", "dog4" }; faction = Factions.Dogs; }
            if (!PlayerNear(o.centre, 260)) return;
            for (int i = 0; i < crew.Length; i++) { var b = Respond(o, crew[i], faction, o.centre, i); if (b) b.enemies.Add(Factions.Outlanders); }
            GameState.ShowBanner($"CEMETERY SIEGE · {Factions.Name(faction)} are storming {o.cem.site.displayName}", 4);
        }

        static Vector3? Centroid(Outbreak o) { Vector3 s = Vector3.zero; int n = 0; foreach (var z in o.zombies) if (z && !z.Dead) { s += z.transform.position; n++; } return n == 0 ? (Vector3?)null : s / n; }

        void End(Outbreak o, string how)
        {
            if (o.ended) return; o.ended = true; o.stage = 5;
            if (o.cem) o.cem.Interrupt("ended");
            if (!o.scripted && how != "collapse" && PlayerNear(o.centre, 400) && o.playerKills > 0)
            {
                int pay = 20 * o.playerKills; GameState.Cash += pay; if (Defenders.TryGetValue(o.zone, out var d)) GameState.AddRep(d.faction, 2 + o.playerKills / 4);
                GameState.ShowBanner($"CONTAINED · {o.Label} · you put down {o.playerKills} · +${pay}", 5);
            }
            else if (!o.scripted && PlayerNear(o.centre, 400) && how == "contained") GameState.ShowBanner($"CONTAINED · {o.Label}", 4);
            Debug.Log($"[outbreak] #{o.id} {o.Label} ended ({how}) spawned {o.spawned} killed {o.killed} by player {o.playerKills}");
        }

        // Remove an ended outbreak's leftovers once nobody can see them disappear.
        void Cleanup(Outbreak o)
        {
            bool clear = true;
            foreach (var z in o.zombies.ToArray()) if (z) { if (!z.Dead && !InView(z.transform.position)) Recycle(z); else clear = false; }
            foreach (var b in o.responders.ToArray()) if (b) { if (!InView(b.transform.position) || b.Dead && Time.time - o.started > 60) { Destroy(b.gameObject); o.responders.Remove(b); } else clear = false; }
            if (clear || Time.time - o.started > 900) { foreach (var b in o.responders) if (b) Destroy(b.gameObject); outbreaks.Remove(o); }
        }

        static string DistrictName(int z) { var w = WorldData.Load(); return w.districts != null && z >= 0 && z < w.districts.Length ? w.districts[z] : "New Miami"; }

        // ------------------------------------------------------------------ missions and dev tools
        public Outbreak StartScripted(Vector3 at, int count, string mix)
        {
            var o = new Outbreak { id = nextId++, kind = Kind.Scripted, centre = at, scripted = true, mix = mix, started = Time.time, stage = 2 };
            o.zone = WorldData.Load().Zone(at.x, at.z); o.cem = null; outbreaks.Add(o);
            // mission hordes come up out of the ground around the spot (in view is fine: it's the set piece)
            for (int i = 0; i < count; i++)
            {
                if (Zombie.Live.Count >= settings.maxSimulated) { o.virtualCount += count - i; break; }
                var def = PickVariant(mix); var z = Get(def); if (z == null) continue;
                var p = Anchors.Footway(at + Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward * (8 + (i % 4) * 4));
                z.Rise(Anchors.Ground(p), Random.Range(0, 360f), o, i * 0.35f); o.zombies.Add(z); o.spawned++; TotalSpawned++;
            }
            o.spawned = Mathf.Max(o.spawned, 1); return o;
        }
        public void EndScripted(Outbreak o) { if (o != null && !o.ended) { o.virtualCount = 0; End(o, "mission"); } }   // leftovers go back to the pool once out of sight

        public string DevSpawn(string variant, int n) => DevSpawn(variant, n, 22, true);
        public string DevSpawn(string variant, int n, float dist, bool street)
        {
            var def = Variant(variant); if (def == null) return "no variant " + variant;
            var o = new Outbreak { id = nextId++, kind = Kind.Scripted, centre = PlayerPos, started = Time.time, stage = 2 }; outbreaks.Add(o);
            var pp = PlayerPos; var fwd = GameBootstrap.Instance.Player.transform.forward;
            for (int i = 0; i < n; i++) { var z = Get(def); if (z == null) break; var q = pp + Quaternion.Euler(0, -40 + i * 25, 0) * fwd * dist; var p = street ? Anchors.Footway(q) : q; var g = street ? Anchors.Ground(p) : (Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var gh, 6, Zombie.Mask, QueryTriggerInteraction.Ignore) ? gh.point : p); z.Rise(g, 180, o, i * 0.3f); o.zombies.Add(z); o.spawned++; TotalSpawned++; }
            return $"spawned {o.zombies.Count} {variant} {dist} m ahead (outbreak #{o.id})";
        }
        public string DevKillAll() { int n = 0; var p = GameBootstrap.Instance.Player.GetComponent<Actor>(); foreach (var z in Zombie.Live.ToArray()) if (z && !z.Dead && z.state != Zombie.State.Resurrect) { z.actor.Damage(9999, p); n++; } return $"killed {n} (credited to the player)"; }
        public string DevClear() { int n = 0; foreach (var o in outbreaks) { foreach (var z in o.zombies.ToArray()) if (z) { Recycle(z); n++; } foreach (var b in o.responders) if (b) Destroy(b.gameObject); if (o.cem) o.cem.Interrupt("cleared"); o.ended = true; o.virtualCount = 0; } outbreaks.Clear(); return $"cleared {n} zombies"; }
        public string Status()
        {
            var sb = new System.Text.StringBuilder($"difficulty {settings.difficulty} pop {Population}/{Preset.maxActive} simulated {Simulated}/{settings.maxSimulated} next {(nextEvent - Time.time):F0}s spawned {TotalSpawned} killed {TotalKilled} pooled {PoolCount} | ");
            foreach (var o in outbreaks) sb.Append($"#{o.id} {o.Label} {(o.cem ? o.cem.site.id : DistrictName(o.zone))} stage {o.stage} ritual {(o.cem && o.cem.RitualActive ? (o.cem.RitualProgress * 100).ToString("F0") + "%" : o.ritualPending ? "pending" : "-")} alive {o.Alive} virtual {o.virtualCount} killed {o.killed}({o.playerKills}) responders {o.responders.Count} ended {o.ended}; ");
            return sb.ToString();
        }
        int PoolCount { get { int n = 0; foreach (var st in pool.Values) n += st.Count; return n; } }
        public void SetDifficulty(OutbreakDifficulty d) { settings.difficulty = d; }
    }
}

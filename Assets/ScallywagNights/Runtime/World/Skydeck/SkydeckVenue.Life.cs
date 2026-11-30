// Light and life on the Skydeck: day/night lighting with warm architecture and restrained turquoise, violet and cyan
// accents, a stage rig that moves to the music, the deck's reflection probe and haze; and its people: bartenders, the
// DJ, dancers, guests at the bar and in the lounges, swimmers, the leadership in the VIP terrace, and guests who walk
// the venue on a navigation mesh baked over it at start.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Characters;
using ScallywagNights.Game;
using ScallywagNights.Player;
using V = ScallywagNights.World.VenueKit;
using K = ScallywagNights.World.OfficeKit;

namespace ScallywagNights.World
{
    internal sealed partial class SkydeckVenue
    {
        readonly List<Light> nightLights = new(); readonly List<(Light l, float lumen)> baseLumen = new();
        void Lighting()
        {
            var l = Group("Lights", Vector3.zero, 0, moving);
            Light L(Vector3 at, float lumen, float range, Color c, LightType type = LightType.Point, Vector3? aim = null, float angle = 70)
            { var x = K.Lamp(l, at, lumen, range, c, type, aim, angle); nightLights.Add(x); return x; }
            foreach (float a in new[] { -12f, 0f, 12f }) L(OnArc(26.2f, a, 3.7f), 650, 8, K.Warm);              // the bar, under the canopy
            foreach (float a in new[] { -36f, 36f }) L(OnArc(24f, a, 3.6f), 520, 8, K.Warm);                   // the lift lobbies
            foreach (float a in new[] { -24f, 0f, 24f }) L(OnArc(27f, a, TerraceY + 2.6f), 300, 7, K.Warm);    // the roof terrace
            foreach (var z in new[] { -9f, 1f }) L(new Vector3(4.2f, 2.8f, z), 260, 5, K.Candle);              // the lounges
            for (int i = 0; i < 2; i++) L(new Vector3(20 + i * 12f, .6f, -4f), 140, 14, new Color(.25f, .95f, .9f));   // a turquoise lift off the water
            L(new Vector3(26, 5.5f, 10.5f), 900, 14, new Color(1f, .82f, .62f), LightType.Spot, new Vector3(0, -1, -.3f), 110);   // dance floor wash
            L(new Vector3(26, 3.2f, 16.6f), 260, 5, new Color(.7f, .55f, 1f));                                // the booth
            L(new Vector3(-6.3f, 3.4f, 9.1f), 220, 4, K.Warm, LightType.Spot, new Vector3(.3f, -.6f, -1), 60);  // the monolith
            foreach (var at in new[] { new Vector3(18.5f, 3.2f, -21f), new Vector3(26f, 3.2f, -21f), new Vector3(10.6f, 3.0f, -23.6f) }) L(at, 300, 6, K.Warm);   // VIP
            foreach (var mover in stageLights) nightLights.Add(mover);
            if (fireLight) nightLights.Add(fireLight);
            foreach (var x in nightLights) baseLumen.Add((x, x.intensity));
        }

        void Atmosphere()
        {
            // reflections for the marble, the water and the glass, refreshed while someone is up here
            var pg = new GameObject("Skydeck reflections"); pg.transform.SetParent(moving, false); pg.transform.localPosition = new Vector3(10, 3, -1);
            pg.AddComponent<ReflectionProbe>();
            probe = pg.AddComponent<HDAdditionalReflectionData>();
            probe.mode = ProbeSettings.Mode.Realtime; probe.realtimeMode = ProbeSettings.RealtimeMode.OnDemand;
            probe.influenceVolume.shape = InfluenceShape.Box; probe.influenceVolume.boxSize = new Vector3(64, 14, 52);
            probe.influenceVolume.boxBlendDistancePositive = Vector3.one * 2; probe.influenceVolume.boxBlendDistanceNegative = Vector3.one * 2;
            nextProbe = Time.time + 3;
            // a little haze over the stage so the moving lights draw beams
            var fog = new GameObject("Stage haze"); fog.transform.SetParent(moving, false); fog.transform.localPosition = new Vector3(24, 3.5f, 13);
            var lvf = fog.AddComponent<LocalVolumetricFog>();
            lvf.parameters.size = new Vector3(22, 7, 16); lvf.parameters.meanFreePath = 45; lvf.parameters.albedo = new Color(.85f, .82f, .9f);
            lvf.parameters.positiveFade = Vector3.one * .25f; lvf.parameters.negativeFade = Vector3.one * .25f;
        }

        // ---------------------------------------------------------------- per frame
        float level, smoothLevel, nextLife; readonly float[] samples = new float[256];
        string ownPrompt;
        void Update()
        {
            float t = Time.time, night = WorldTimeManager.NightWeight;
            AnimateWater();
            // the music's loudness drives the rig
            var music = Skydeck.Instance ? Skydeck.Instance.Music : null;
            if (music && music.isPlaying) { music.GetOutputData(samples, 0); float s = 0; foreach (var x in samples) s += x * x; level = Mathf.Sqrt(s / samples.Length) * 4; }
            else level = .25f + .2f * Mathf.Max(0, Mathf.Sin(t * 8.3f));
            smoothLevel = Mathf.Lerp(smoothLevel, Mathf.Clamp01(level), 1 - Mathf.Exp(-12 * Time.deltaTime));
            for (int i = 0; i < movers.Count; i++)
            {
                var m = movers[i]; float ph = i * .8f;
                m.localRotation = Quaternion.Euler(Mathf.Sin(t * .55f + ph) * 32 + 8, t * 22 + i * 45, Mathf.Cos(t * .43f + ph) * 26);
            }
            if (stageRing) stageRing.localRotation = Quaternion.Euler(0, Mathf.Sin(t * .07f) * 20, 0);
            for (int i = 0; i < stageLights.Count; i++)
            {
                var l = stageLights[i]; var (_, b) = baseLumen.Find(x => x.l == l);
                l.intensity = b * night * (.35f + .9f * smoothLevel) * (Mathf.Repeat(t * .25f + i * .125f, 1) < .8f ? 1 : .2f);
            }
            foreach (var (l, b) in baseLumen) if (!stageLights.Contains(l)) { l.enabled = night > .05f; l.intensity = b * Mathf.Clamp01(night * 1.4f); }
            if (fireLight) fireLight.intensity *= .85f + .3f * Mathf.PerlinNoise(t * 3, 0);
            if (ledWall) { ledWall.SetTextureOffset("_UnlitColorMap", new Vector2(t * .015f, 0)); ledWall.SetColor("_UnlitColor", Color.white * (1.0f + .8f * smoothLevel)); }
            if (booth) { booth.SetTextureOffset("_UnlitColorMap", new Vector2(t * .2f, 0)); booth.SetColor("_UnlitColor", Color.white * (.7f + 1.2f * smoothLevel)); }
            if (danceFloor) HDMaterial.SetEmissiveColor(danceFloor, Color.HSVToRGB(Mathf.Repeat(.72f + Mathf.Sin(t * .05f) * .1f, 1), .55f, 1) * (.4f + 1.4f * smoothLevel) * night);
            if (probe && t > nextProbe)
            {
                var gb0 = GameBootstrap.Instance; bool here = gb0 && gb0.Player && OnDeck(gb0.Player.transform.position);
                probe.RequestRenderNextUpdate(); nextProbe = t + (here ? 60 : 900);
            }
            VipGate();
            if (t > nextLife) { nextLife = t + 1; if (!lifeStarted && Landmarks.Instance) StartCoroutine(Populate()); }
        }

        // Scallywag leadership only: the gate opens for executives; others are told.
        void VipGate()
        {
            if (ownPrompt != null && GameState.Prompt == ownPrompt) GameState.Prompt = "";
            ownPrompt = null;
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player || gateLeaves.Count == 0) return;
            var pc = gb.Player; var gate = World(new Vector3(8, 1, -19)); float d = (pc.transform.position - gate).sqrMagnitude;
            bool exec = SkydeckDestinations.ExecutiveAccess(pc.GetComponent<Actor>());
            bool open = d < 3.2f * 3.2f && exec;
            foreach (var leaf in gateLeaves) leaf.wantOpen = open;
            if (d < 2.6f * 2.6f && !exec && string.IsNullOrEmpty(GameState.Prompt)) { ownPrompt = "Scallywag VIP · leadership only"; GameState.Prompt = ownPrompt; }
        }

        // ---------------------------------------------------------------- people
        bool lifeStarted; readonly List<GameObject> people = new();
        internal int Residents => people.Count;
        IEnumerator Populate()
        {
            lifeStarted = true;
            var cast = CharacterCatalog.Instance; if (!cast) yield break;
            var rng = new System.Random(2099);
            string active = GameBootstrap.Instance ? GameBootstrap.Instance.CharacterId : null;
            var life = Group("People", Vector3.zero, 0, moving);
            string Civ() => CharacterCatalog.UpperCityCivilians[rng.Next(CharacterCatalog.UpperCityCivilians.Length)];
            GameObject Person(string id, Vector3 worldAt, float yaw, string faction = null)
            {
                if (id == active) return null;
                var go = cast.Spawn(id, worldAt, Quaternion.Euler(0, yaw, 0), life); if (!go) return null;
                var an = go.GetComponentInChildren<Animator>(); if (an) { an.SetBool("Grounded", true); an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; an.Update((float)rng.NextDouble() * 3); }
                var entry = cast.Get(id); var a = go.AddComponent<Actor>(); a.Setup(id, faction ?? (entry != null ? entry.faction : Factions.Civilian), 100); a.invincible = true;
                people.Add(go); return go;
            }
            GameObject Sit(Seat seat, int slot, string id, bool drink, float recline = 6)
            {
                if (!seat || slot >= seat.Capacity || seat.Occupant(slot)) return null;
                var cushion = seat.Position(slot); var floor = seat.transform.TransformPoint(new Vector3(seat.positions[slot].x, seat.entry.y, seat.positions[slot].z));
                var go = Person(id, floor, seat.Heading.eulerAngles.y); if (!go) return null;
                seat.TryClaim(go.transform, slot);
                var pose = go.AddComponent<HumanPoser>(); pose.seatHeight = cushion.y - floor.y; pose.recline = seat.pose is SeatPose.Lounge ? 24 : recline;
                if (seat.pose == SeatPose.Stool) { pose.kneeForward = .27f; pose.footHeight = Mathf.Max(0, pose.seatHeight - .5f); }
                if (seat.pose == SeatPose.Lounge) { pose.kneeForward = .76f; pose.footHeight = pose.seatHeight + .08f; }
                if (drink) { pose.glass = Glass(go.transform, rng.Next(3)); pose.drinkEvery = 9 + rng.Next(8); }
                return go;
            }
            Seat SeatAt(Vector3 worldNear) { Seat best = null; float bd = 2.5f; foreach (var s in root.GetComponentsInChildren<Seat>()) { float d = (s.transform.position - worldNear).magnitude; if (d < bd) { bd = d; best = s; } } return best; }
            // behind the bar
            string[] staff = { "blondie", Civ(), Civ() };
            for (int i = 0; i < bartenderSpots.Count; i++)
            {
                var at = World(bartenderSpots[i]); var go = Person(staff[i], at, Quaternion.LookRotation(new Vector3(at.x - World(new Vector3(PavC.x, 0, PavC.y)).x, 0, at.z - World(new Vector3(PavC.x, 0, PavC.y)).z)).eulerAngles.y);
                if (go) { var p = go.AddComponent<HumanPoser>(); p.wipe = true; p.wipeAt = at + go.transform.forward * .75f + Vector3.up * 1.12f; if (i == 0) go.name = "Blondie (Skydeck bar)"; }
                yield return null;
            }
            // the DJ at the decks
            { var go = Person("dj", World(new Vector3(26, .9f, 18.25f)), 180); if (go) { var p = go.AddComponent<HumanPoser>(); p.dj = true; p.decks = djDecks; p.nod = true; } }
            // guests at the bar
            for (int i = 0; i < barStoolSpots.Count; i++) if (i % 3 != 1) { Sit(SeatAt(World(barStoolSpots[i])), 0, i % 2 == 0 ? Civ() : "scallywag", true); if (i % 3 == 0) yield return null; }
            // the lounges, the daybeds, the cabanas, the terrace
            foreach (var s in root.GetComponentsInChildren<Seat>())
            {
                var n = s.transform.parent ? s.transform.parent.name : "";
                double roll = rng.NextDouble();
                if (n.StartsWith("Sunken lounge") && roll < .55) Sit(s, 0, roll < .2 ? "scallywag" : Civ(), true);
                else if ((n == "Poolside daybed" || n == "Cabana daybed") && roll < .45) Sit(s, rng.Next(2), Civ(), roll < .2);
                else if (n == "In-water lounger" && roll < .35) Sit(s, 0, Civ(), false);
                else if (n == "Terrace lounger" && roll < .3) Sit(s, 0, Civ(), false);
                else continue;
                yield return null;
            }
            // the leadership: Papo holds court in the VIP terrace with members; ThaiKy by his studio; a guard at the gate
            { var pods = new List<Seat>(); foreach (var s in root.GetComponentsInChildren<Seat>()) if (s.transform.parent && s.transform.parent.name.StartsWith("VIP pod")) pods.Add(s);
              string[] vip = { "papo", "scallywag", "scallywag", "twerker", "scallywag" };
              for (int i = 0; i < Mathf.Min(vip.Length, pods.Count); i++) { Sit(pods[i * 2 % pods.Count], 0, vip[i], true, 8); yield return null; } }
            { var cl = new List<Seat>(); foreach (var s in root.GetComponentsInChildren<Seat>()) if (s.transform.parent && s.transform.parent.name == "VIP wingback") cl.Add(s);
              for (int i = 0; i < cl.Count; i += 2) { var go = Sit(cl[i], 0, "scallywag", false, 4); if (go) { var hp = go.GetComponent<HumanPoser>(); hp.glass = CigarIn(go.transform); hp.drinkEvery = 14; } } }
            var guard = Person("bodyguard", World(new Vector3(5.2f, 0, -21.2f)), 60, Factions.Scallywags);
            // dancers on the floor
            string[] dancers = { "coco", "twerker", Civ(), Civ(), "twerker", Civ(), "scallywag", Civ(), Civ(), "twerker" };
            for (int i = 0; i < dancers.Length; i++)
            {
                var at = World(new Vector3(16 + (i % 5) * 3.4f + (float)rng.NextDouble(), .015f, 9.3f + (i / 5) * 2.6f + (float)rng.NextDouble()));
                var go = Person(dancers[i], at, 160 + (float)rng.NextDouble() * 50);
                var an = go ? go.GetComponentInChildren<Animator>() : null;
                if (an) { an.SetBool("Dance", true); an.SetFloat("DanceStyle", i % 3); an.speed = .9f + (float)rng.NextDouble() * .2f; }
                if (go && i == 0) go.name = "Coco (Skydeck)";
                yield return null;
            }
            // pairs talking at the pool's edge and by the monolith
            foreach (var at in new[] { new Vector3(10.6f, 0, 4.8f), new Vector3(-3.5f, 0, 9.5f), new Vector3(34, 0, 7.4f) })
            {
                var a = Person(Civ(), World(at), 90); var b = Person(rng.NextDouble() < .5 ? "scallywag" : Civ(), World(at + new Vector3(1.0f, 0, .3f)), 270);
                foreach (var g in new[] { a, b }) { var an = g ? g.GetComponentInChildren<Animator>() : null; if (an) an.SetBool("Talk", true); }
            }
            // swimmers
            for (int i = 0; i < 3; i++)
            {
                var go = Person(Civ(), World(new Vector3(22 + i * 5, WaterY - .2f, -4)), 0); if (!go) continue;
                var loop = go.AddComponent<SwimLoop>(); loop.centre = World(new Vector3(26, WaterY - .22f, -4)); loop.radius = new Vector2(8 - i * 1.5f, 5.5f - i); loop.speed = .1f + i * .02f; loop.phase = i * 2.1f;
                var model = go.GetComponentInChildren<Animator>(); if (model) SwimPose.Apply(model.gameObject);
                yield return null;
            }
            // and guests who walk the venue
            yield return BakeNavigation();
            if (nav.valid)
            {
                var stops = new[] { new Vector3(-1, 0, -6), new Vector3(8, 0, 5), new Vector3(20, 0, 6.8f), new Vector3(34, 0, 7), new Vector3(2, 0, -18), new Vector3(-4, 0, 12), new Vector3(10, 0, -13.6f), new Vector3(30, 0, 13), new Vector3(-12, 0, -12), TerraceY * Vector3.up + OnArc(26.5f, -10) };
                var worldStops = new List<Vector3>(); foreach (var s in stops) worldStops.Add(World(s));
                for (int i = 0; i < 6; i++)
                {
                    var start = worldStops[(i * 3) % worldStops.Count]; if (!NavMesh.SamplePosition(start, out var hit, 2, NavMesh.AllAreas)) continue;
                    var go = Person(i % 3 == 0 ? "scallywag" : Civ(), hit.position, rng.Next(360)); if (!go) continue;
                    var agent = go.AddComponent<NavMeshAgent>(); agent.radius = .3f; agent.height = 1.75f; agent.speed = 1.25f; agent.angularSpeed = 300; agent.acceleration = 6; agent.stoppingDistance = .4f; agent.autoBraking = true;
                    var w = go.AddComponent<DeckWalker>(); w.stops = worldStops; w.seed = i * 17 + 3;
                    yield return null;
                }
            }
            if (guard) guard.name = "Scallywag VIP door";
            Debug.Log($"[Skydeck] {people.Count} people");
        }
        GameObject Glass(Transform owner, int kind)
        {
            var g = new GameObject("Drink"); g.transform.SetParent(owner, false);
            if (kind == 0) VipOffice.Tumbler(g.transform, Vector3.zero, true);
            else if (kind == 1) Cocktail(g.transform, Vector3.zero);
            else { Sh(g.transform, "Flute", K.Turned("flute", new[] { new Vector2(0, 0), new Vector2(.03f, 0), new Vector2(.004f, .01f), new Vector2(.004f, .1f), new Vector2(.026f, .14f), new Vector2(.03f, .2f), new Vector2(0, .19f) }, 14), K.Crystal, Vector3.zero, null, null, false, false); }
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
        GameObject CigarIn(Transform owner)
        {
            var g = new GameObject("Lit cigar"); g.transform.SetParent(owner, false);
            K.Put(g.transform, "Tobacco", K.Tube("held cigar", new List<Vector3> { new(0, 0, -.015f), new(0, 0, .115f) }, .0095f, 10), K.Tobacco, new Vector3(0, .054f, 0), null, null, false, false);
            K.Put(g.transform, "Ember", K.Tube("held cigar ember", new List<Vector3> { new(0, 0, .115f), new(0, 0, .125f) }, .0092f, 10), K.Ember, new Vector3(0, .054f, 0), null, null, false, false);
            return g;
        }

        // A navigation mesh over the venue's floors (deck, terrace, stage, VIP), so guests can walk it.
        NavMeshDataInstance nav; NavMeshData navData;
        IEnumerator BakeNavigation()
        {
            if (NavMesh.GetSettingsCount() == 0) yield break;
            var sources = new List<NavMeshBuildSource>();
            foreach (var c in root.GetComponentsInChildren<Collider>())
            {
                if (!c || !c.enabled || c.isTrigger || c.GetComponentInParent<Actor>() || c.GetComponentInParent<SwingDoor>()) continue;
                if (c is BoxCollider box) sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = box.transform.localToWorldMatrix * Matrix4x4.Translate(box.center), size = box.size, area = 0 });
                else if (c is MeshCollider mc && mc.sharedMesh) sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, transform = mc.transform.localToWorldMatrix, sourceObject = mc.sharedMesh, area = 0 });
            }
            var settings = NavMesh.GetSettingsByIndex(0); settings.agentRadius = .3f; settings.agentHeight = 1.75f; settings.agentClimb = .25f; settings.agentSlope = 35;
            var bounds = new Bounds(World(new Vector3(10, 3, -2)), new Vector3(66, 14, 54));
            navData = new NavMeshData(settings.agentTypeID); nav = NavMesh.AddNavMeshData(navData);
            var op = NavMeshBuilder.UpdateNavMeshDataAsync(navData, settings, sources, bounds);
            while (!op.isDone) yield return null;
        }
        void OnDisable() { if (nav.valid) nav.Remove(); }
    }

    // A guest walking the deck between points of interest, pausing at each.
    internal sealed class DeckWalker : MonoBehaviour
    {
        internal List<Vector3> stops; internal int seed; NavMeshAgent agent; Animator an; float until; System.Random rng;
        static readonly int SpeedId = Animator.StringToHash("Speed"), TalkId = Animator.StringToHash("Talk");
        void Start() { agent = GetComponent<NavMeshAgent>(); an = GetComponentInChildren<Animator>(); rng = new System.Random(seed); until = Time.time + rng.Next(2, 8); }
        void Update()
        {
            if (!agent || !agent.isOnNavMesh) return;
            if (an) { an.SetFloat(SpeedId, agent.velocity.magnitude, .1f, Time.deltaTime); }
            bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + .05f;
            if (arrived && an) an.SetBool(TalkId, Time.time < until && rng.NextDouble() < .002 ? !an.GetBool(TalkId) : an.GetBool(TalkId));
            if (arrived && Time.time > until)
            {
                var goal = stops[rng.Next(stops.Count)];
                if (NavMesh.SamplePosition(goal + new Vector3((float)rng.NextDouble() * 2 - 1, 0, (float)rng.NextDouble() * 2 - 1), out var hit, 2, NavMesh.AllAreas)) agent.SetDestination(hit.position);
                until = Time.time + 6 + rng.Next(14);
                if (an) an.SetBool(TalkId, false);
            }
        }
    }

    // A swimmer doing slow lengths of an ellipse at the surface.
    internal sealed class SwimLoop : MonoBehaviour
    {
        internal Vector3 centre; internal Vector2 radius; internal float speed, phase;
        void Update()
        {
            float a = Time.time * speed + phase; var p = centre + new Vector3(Mathf.Cos(a) * radius.x, 0, Mathf.Sin(a) * radius.y);
            var tangent = new Vector3(-Mathf.Sin(a) * radius.x, 0, Mathf.Cos(a) * radius.y);
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(tangent) * Quaternion.Euler(78, 0, 0));   // lying level in the water, face down
        }
    }
}

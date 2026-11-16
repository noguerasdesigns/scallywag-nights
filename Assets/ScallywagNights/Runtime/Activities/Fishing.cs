// Fishing (§6 Proph, §19): face open water from the shore, a dock or the yacht and press E to cast. Wait for a
// bite, then press E inside the strike window to hook it. What bites depends on where (bay, river, the Port
// channel), the time and the species' rarity. Every species caught is recorded; the journal counts them.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.World;

namespace ScallywagNights.Activities
{
    public class Fishing : MonoBehaviour
    {
        public class Fish { public string name, water; public float rarity, minLb, maxLb; public int value; }
        // Miami species plus a few the flooded city of 2099 grew on its own.
        public static readonly Fish[] All = {
            new Fish { name = "Snook", water = "any", rarity = 1, minLb = 3, maxLb = 25, value = 30 }, new Fish { name = "Tarpon", water = "bay", rarity = 3, minLb = 40, maxLb = 150, value = 120 },
            new Fish { name = "Bonefish", water = "bay", rarity = 2, minLb = 3, maxLb = 12, value = 45 }, new Fish { name = "Permit", water = "bay", rarity = 3, minLb = 10, maxLb = 40, value = 90 },
            new Fish { name = "Mangrove Snapper", water = "any", rarity = 1, minLb = 1, maxLb = 8, value = 15 }, new Fish { name = "Mutton Snapper", water = "bay", rarity = 2, minLb = 4, maxLb = 20, value = 35 },
            new Fish { name = "Red Grouper", water = "bay", rarity = 2, minLb = 5, maxLb = 25, value = 40 }, new Fish { name = "Goliath Grouper", water = "port", rarity = 4, minLb = 150, maxLb = 600, value = 300 },
            new Fish { name = "Great Barracuda", water = "any", rarity = 2, minLb = 8, maxLb = 45, value = 40 }, new Fish { name = "Mahi-mahi", water = "port", rarity = 3, minLb = 10, maxLb = 50, value = 80 },
            new Fish { name = "Sailfish", water = "port", rarity = 4, minLb = 40, maxLb = 100, value = 220 }, new Fish { name = "Peacock Bass", water = "river", rarity = 2, minLb = 2, maxLb = 9, value = 35 },
            new Fish { name = "Spotted Seatrout", water = "bay", rarity = 1, minLb = 1, maxLb = 6, value = 12 }, new Fish { name = "Jack Crevalle", water = "any", rarity = 1, minLb = 5, maxLb = 30, value = 20 },
            new Fish { name = "Lionfish", water = "bay", rarity = 2, minLb = 1, maxLb = 3, value = 25 }, new Fish { name = "Blue Marlin", water = "port", rarity = 5, minLb = 200, maxLb = 900, value = 600 },
            new Fish { name = "Neon Eel", water = "river", rarity = 4, minLb = 3, maxLb = 14, value = 150 }, new Fish { name = "Chrome Gar", water = "river", rarity = 3, minLb = 6, maxLb = 30, value = 90 },
            new Fish { name = "Flooded-Street Catfish", water = "any", rarity = 1, minLb = 2, maxLb = 20, value = 10 }, new Fish { name = "Ghost Tarpon", water = "bay", rarity = 5, minLb = 80, maxLb = 200, value = 500 },
        };
        public static int Caught { get { int n = 0; foreach (var v in GameState.Fish.Values) n += v; return n; } }
        public static int Species => GameState.Fish.Count;

        public static bool TestPress, AutoStrike;
        // Proph's real job: when a cartel drop is in the water, the next strike brings up the package instead of a fish.
        public static bool PackageDue; public static int Packages;   // test hooks: one press of E / strike every bite   // test hook: one press of E
        public static string TestState => Instance ? Instance.state.ToString() : "none";
        public static Fishing Instance { get; private set; }
        void Awake() { Instance = this; }
        enum State { Idle, Waiting, Bite, Reeling }
        const float MaxCastDrop = 28f;
        State state; float timer; Vector3 bobberAt; GameObject bobber; LineRenderer line; Fish hooked; string water;

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return; var pc = gb.Player;
            if (pc.Flying || pc.Frozen || pc.transform.position.y > WorldData.Load().waterLevels.bay + MaxCastDrop || Story.Dialogue.Active || Story.Cinematics.Playing) { if (state != State.Idle) Stop(""); if (GameState.Prompt != null && GameState.Prompt.StartsWith("E · Cast")) GameState.Prompt = ""; return; }   // not from a car seat
            bool interact = GameInput.Interact.WasPressedThisFrame() || TestPress; TestPress = false;
            switch (state)
            {
                case State.Idle:
                    if (WaterAhead(pc.transform, out bobberAt, out water))
                    {
                        if (string.IsNullOrEmpty(GameState.Prompt) || GameState.Prompt.StartsWith("E · Cast")) GameState.Prompt = $"E · Cast a line ({water})";
                        if (interact && !pc.InputLocked) Cast(pc);
                    }
                    else if (GameState.Prompt.StartsWith("E · Cast")) GameState.Prompt = "";
                    break;
                case State.Waiting:
                    GameState.Prompt = "Waiting for a bite…   (E to reel in)"; timer -= Time.deltaTime; Bob(0.03f);
                    if (interact) { Stop("Reeled in. Nothing."); break; }
                    if (timer <= 0) { state = State.Bite; timer = 1.1f; Sfx.Ui(1500); GameState.ShowBanner("BITE!  Press E", 1.2f); }
                    break;
                case State.Bite:
                    GameState.Prompt = "BITE!  E to strike"; timer -= Time.deltaTime; Bob(0.18f);
                    if (interact || AutoStrike) { hooked = Roll(water); state = State.Reeling; timer = 1.2f + hooked.rarity * 0.6f; }
                    else if (timer <= 0) Stop("It got away.");
                    break;
                case State.Reeling:
                    GameState.Prompt = $"Reeling in…"; timer -= Time.deltaTime; bobberAt = Vector3.MoveTowards(bobberAt, pc.transform.position + pc.transform.forward * 1.2f, Time.deltaTime * 4); Bob(0.08f);
                    if (timer <= 0)
                    {
                        if (PackageDue) { PackageDue = false; Packages++; Stop("Sealed package on the line · stow it before anyone looks"); Sfx.Ui(900); break; }
                        float lb = Mathf.Round(Random.Range(hooked.minLb, hooked.maxLb) * 10) / 10f; bool first = !GameState.Fish.ContainsKey(hooked.name);
                        GameState.Fish[hooked.name] = (GameState.Fish.TryGetValue(hooked.name, out var n) ? n : 0) + 1; GameState.Cash += hooked.value;
                        Stop($"{hooked.name} · {lb} lb  +${hooked.value}" + (first ? "  · NEW SPECIES" : "")); Sfx.Ui(first ? 1700 : 1300);
                    }
                    break;
            }
            if (line && bobber) { line.SetPosition(0, pc.transform.position + Vector3.up * 1.4f + pc.transform.forward * 0.6f); line.SetPosition(1, bobber.transform.position); }
        }

        void Cast(PlayerController pc)
        {
            state = State.Waiting; timer = Random.Range(3f, 9f);
            bobber = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bobber.GetComponent<Collider>()); bobber.transform.localScale = Vector3.one * 0.18f;
            var wa = WorldAssets.Instance; if (wa) bobber.GetComponent<Renderer>().sharedMaterial = wa.signalRed;
            line = bobber.AddComponent<LineRenderer>(); line.positionCount = 2; line.startWidth = line.endWidth = 0.01f; if (wa) line.sharedMaterial = wa.storeTrim;
            Sfx.Ui(500);
        }

        void Bob(float amp) { if (bobber) bobber.transform.position = bobberAt + Vector3.up * Mathf.Sin(Time.time * (amp > 0.1f ? 18 : 3)) * amp; }

        void Stop(string msg)
        {
            state = State.Idle; if (bobber) Destroy(bobber); bobber = null; line = null; GameState.Prompt = ""; if (!string.IsNullOrEmpty(msg)) GameState.ShowBanner(msg, 3.5f);
        }

        Fish Roll(string where)
        {
            var pool = new List<Fish>(); float total = 0;
            bool night = true;   // New Miami is a night city; rare fish come out after dark
            foreach (var f in All) if (f.water == "any" || f.water == where) { pool.Add(f); total += Weight(f, night); }
            float r = Random.value * total; foreach (var f in pool) { r -= Weight(f, night); if (r <= 0) return f; }
            return pool[0];
        }
        static float Weight(Fish f, bool night) => Mathf.Pow(0.42f, f.rarity - 1) * (night && f.rarity >= 4 ? 1.6f : 1);

        // Open water 4-9 m in front of the player and at least a metre below them: no ground there (water has no collider).
        public static bool WaterAhead(Transform t, out Vector3 at, out string kind) => WaterAhead(t.position, t.forward, out at, out kind);

        // Open water 4-9 m ahead (nothing solid under it above the waterline) while the angler stands on something dry.
        public static bool WaterAhead(Vector3 pos, Vector3 fwd, out Vector3 at, out string kind)
        {
            at = Vector3.zero; kind = "bay"; var w = WorldData.Load(); float sea = w.waterLevels.bay;
            if (pos.y > sea + MaxCastDrop) return false;
            fwd.y = 0; fwd.Normalize();
            for (float d = 4; d <= 9; d += 2.5f)
            {
                var p = pos + fwd * d;
                if (Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var h, 30, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) && h.point.y > sea + 0.6f) return false;
            }
            var q = pos + fwd * 6;
            at = new Vector3(q.x, sea + 0.05f, q.z);
            int zone = w.Zone(q.x, q.z); kind = zone == 6 ? "port" : (Mathf.Abs(q.z - (-300)) < 400 && q.x < 2800) ? "river" : "bay";
            return pos.y > sea + 0.4f && (CityStreamer.Instance == null || CityStreamer.Instance.HasGroundNear(pos));
        }

        // The closest place within `radius` where someone can stand and cast; used for the mission marker.
        public static bool NearestSpot(Vector3 from, float radius, out Vector3 spot, out float yaw)
        {
            spot = from; yaw = 0; float sea = WorldData.Load().waterLevels.bay;
            for (float r = 0; r <= radius; r += 1.5f)
            {
                int n = r == 0 ? 1 : Mathf.Max(8, Mathf.RoundToInt(r * 2));
                for (int i = 0; i < n; i++)
                {
                    var p = from + Quaternion.Euler(0, i * 360f / n, 0) * Vector3.forward * r;
                    if (!Physics.Raycast(new Vector3(p.x, from.y + 6, p.z), Vector3.down, out var g, 20, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) || g.point.y < sea + 0.4f || g.normal.y < 0.7f) continue;
                    var stand = g.point + Vector3.up * 0.05f;
                    if (Physics.CheckCapsule(stand + Vector3.up * 0.5f, stand + Vector3.up * 1.6f, 0.3f, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore)) continue;
                    for (int a = 0; a < 360; a += 20)
                        if (WaterAhead(stand + Vector3.up * 0.9f, Quaternion.Euler(0, a, 0) * Vector3.forward, out _, out _)) { spot = stand; yaw = a; return true; }
                }
            }
            return false;
        }
    }
}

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
        enum State { Idle, Casting, Waiting, Bite, Reeling, Landing }
        const float MaxCastDrop = 28f;
        State state; float timer, t0; Vector3 bobberAt, castFrom, castTo; GameObject bobber; LineRenderer line; Fish hooked; string water;
        float crank, idleRod = -99, lineLen; GameObject drop; GameObject caughtFish; Vector3 landFrom;
        // The cartel drop: bales floating where the plane let them go. Casting at one snags it; reeling drags it to the boat.
        readonly List<GameObject> drops = new List<GameObject>(); GameObject snagged;
        public static bool DropAt(out Vector3 at) { at = Vector3.zero; if (!Instance) return false; foreach (var d in Instance.drops) if (d) { at = d.transform.position; return true; } return false; }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return; var pc = gb.Player;
            if (pc.Flying || pc.Frozen || pc.transform.position.y > WorldData.Load().waterLevels.bay + MaxCastDrop || Story.Dialogue.Active || Story.Cinematics.Playing) { if (state != State.Idle) Stop(""); if (GameState.Prompt != null && GameState.Prompt.StartsWith("E · Cast")) GameState.Prompt = ""; return; }
            PlayerActions.For(pc);
            if (PackageDue) KeepDrops(pc); else ClearDrops();
            FloatDrops();
            bool interact = GameInput.Interact.WasPressedThisFrame() || TestPress; TestPress = false;
            float pitch = 32, load = 0; var lineTo = bobber ? bobber.transform.position : pc.transform.position + pc.transform.forward * 10;
            switch (state)
            {
                case State.Idle:
                {
                    bool aimDrop = NearestDrop(pc, out var dropAt);
                    // aboard the yacht he fishes over the stern: open water astern, whichever way he happens to be standing
                    var boat = ProphYacht.Instance; bool aboard = boat && boat.OnBoard(pc.transform.position);
                    var castDir = aboard ? -boat.transform.forward : pc.transform.forward; castDir.y = 0; castDir.Normalize();
                    if (aimDrop || WaterAhead(pc.transform.position, castDir, out bobberAt, out water))
                    {
                        if (string.IsNullOrEmpty(GameState.Prompt) || GameState.Prompt.StartsWith("E · Cast")) GameState.Prompt = aimDrop ? "E · Cast at the package" : $"E · Cast a line ({water})";
                        idleRod = Time.time;   // rod out while standing at the water
                        if (interact && !pc.InputLocked) { if (!aimDrop) pc.Yaw = Quaternion.LookRotation(castDir).eulerAngles.y; Cast(pc, aimDrop ? (Vector3?)dropAt : null); }
                    }
                    else if (GameState.Prompt.StartsWith("E · Cast")) GameState.Prompt = "";
                    break;
                }
                case State.Casting:
                {
                    // back over the shoulder, a hard forward stroke, the line goes out from the tip as the rod comes down
                    float k = (Time.time - t0) / .75f;
                    pitch = k < .4f ? Mathf.Lerp(32, 112, Mathf.SmoothStep(0, 1, k / .4f)) : Mathf.Lerp(112, 12, Mathf.SmoothStep(0, 1, (k - .4f) / .25f));
                    if (k >= .55f)
                    {
                        if (!bobber) MakeBobber(); float f = Mathf.Clamp01((k - .55f) / .9f);   // flight
                        var p = Vector3.Lerp(castFrom, castTo, f) + Vector3.up * Mathf.Sin(f * Mathf.PI) * (2.5f + (castTo - castFrom).magnitude * .12f);
                        bobber.transform.position = p;
                        if (f >= 1) { bobberAt = castTo; lineLen = FlatTo(castTo); Splash(castTo, .5f); state = State.Waiting; timer = snagged ? Random.Range(1f, 2f) : Random.Range(3f, 9f); }
                    }
                    if (bobber) lineTo = bobber.transform.position;
                    break;
                }
                case State.Waiting:
                    GameState.Prompt = snagged ? "Line's over the package…   (E to reel in)" : "Waiting for a bite…   (E to reel in)"; timer -= Time.deltaTime; Tow(); Bob(0.03f);
                    pitch = 28 + Mathf.Sin(Time.time * .7f) * 2;
                    if (interact) { StartReel(null, true); break; }
                    if (timer <= 0) { state = State.Bite; timer = snagged ? 2.5f : 1.1f; Sfx.Ui(1500); GameState.ShowBanner(snagged ? "SNAGGED IT!  Press E" : "BITE!  Press E", 1.2f); }
                    break;
                case State.Bite:
                    GameState.Prompt = snagged ? "Hook's in the netting!  E to set it" : "BITE!  E to strike"; timer -= Time.deltaTime; Tow(); Bob(snagged ? 0.06f : 0.18f);
                    pitch = 26 + Mathf.Sin(Time.time * 20) * 3; load = .2f;
                    if (interact || AutoStrike) { pitch = 75; StartReel(snagged ? null : Roll(water), false); }
                    else if (timer <= 0) { if (snagged) snagged = null; Stop("It got away."); }
                    break;
                case State.Reeling:
                {
                    GameState.Prompt = "Reeling in…";
                    crank += Time.deltaTime * (hooked != null || snagged ? 540f : 900f);
                    // the fish fights: runs left and right, the rod bends hard; a bale just drags heavy and straight
                    // every turn of the crank takes in line; whatever is on the end comes with it (and the boat tows it too)
                    float speed = hooked != null ? 2.2f / (1 + hooked.rarity * .25f) : snagged ? 3.2f : 6f;
                    lineLen = Mathf.Max(0, lineLen - speed * Time.deltaTime);
                    var anchor = TipOnWater(); var off = bobberAt - anchor; off.y = 0;
                    var sideways = Vector3.Cross(Vector3.up, off.normalized) * (hooked != null ? Mathf.Sin(Time.time * 2.3f) * 1.6f : 0);
                    off += sideways * Time.deltaTime; if (off.magnitude > lineLen) off = off.normalized * lineLen;
                    bobberAt = anchor + off; bobberAt.y = WaterY(); var to = -off;
                    if (bobber) bobber.transform.position = bobberAt + Vector3.up * Mathf.Sin(Time.time * 9) * (hooked != null ? .06f : .02f);
                    if (snagged) { snagged.transform.position = bobberAt + (bobberAt - pc.transform.position).normalized * .9f; snagged.transform.rotation = Quaternion.LookRotation(to.sqrMagnitude > .01f ? -to : Vector3.forward); }
                    if (hooked != null && Random.value < Time.deltaTime * 3) Splash(bobberAt, .35f);
                    pitch = 62 + Mathf.Sin(Time.time * 3.1f) * (hooked != null ? 8 : 2); load = hooked != null ? .7f + Mathf.Sin(Time.time * 5) * .2f : snagged ? .85f : .15f;
                    if (lineLen < 2.6f) { state = State.Landing; t0 = Time.time; landFrom = bobber ? bobber.transform.position : bobberAt; if (hooked != null) { caughtFish = Story.MissionProps.Fish(Mathf.Lerp(.35f, 1.4f, (hooked.rarity - 1) / 4f), (int)hooked.rarity); } }
                    break;
                }
                case State.Landing:
                {
                    // lift it out of the water up to the tip, swing it aboard
                    float k = Mathf.Clamp01((Time.time - t0) / 1.1f); pitch = Mathf.Lerp(62, 85, k); load = (hooked != null || snagged) ? .5f * (1 - k) + .2f : 0;
                    var tip = PlayerActions.RodTip; var hang = tip + Vector3.down * Mathf.Lerp(Mathf.Max(.6f, tip.y - landFrom.y), .6f, k);
                    var deck = pc.transform.position + pc.transform.right * .9f + pc.transform.forward * .5f + Vector3.up * .15f;
                    var p = k < .6f ? Vector3.Lerp(landFrom, hang, k / .6f) : Vector3.Lerp(hang, deck, (k - .6f) / .4f);
                    if (bobber) bobber.transform.position = p + Vector3.up * .25f;
                    if (caughtFish) { caughtFish.transform.position = p + Vector3.up * .2f; caughtFish.transform.rotation = Quaternion.Euler(0, Time.time * 90, Mathf.Sin(Time.time * 25) * 25 * (1 - k)); }
                    if (snagged) { snagged.transform.position = p; }
                    if (k >= 1) Land(pc);
                    break;
                }
            }
            if (bobber && state != State.Casting && state != State.Idle)
            {   // he turns with the line: if the boat swings, he keeps facing where it runs out
                var d = bobber.transform.position - pc.transform.position; d.y = 0;
                if (d.sqrMagnitude > 1) pc.Yaw = Mathf.MoveTowardsAngle(pc.Yaw, Quaternion.LookRotation(d).eulerAngles.y, 90f * Time.deltaTime);
            }
            bool rodOut = state != State.Idle || Time.time - idleRod < .3f;
            if (rodOut) { var tip = PlayerActions.Rod(pitch, state == State.Reeling ? crank : 0, load, lineTo); DrawLine(tip, load); }
            else if (line) line.enabled = false;
        }

        float WaterY() => WorldData.Load().waterLevels.bay + 0.02f;
        Vector3 TipOnWater() { var t = PlayerActions.RodTip; if (t == Vector3.zero && GameBootstrap.Instance) t = GameBootstrap.Instance.Player.transform.position; t.y = WaterY(); return t; }
        float FlatTo(Vector3 p) { var d = p - TipOnWater(); d.y = 0; return d.magnitude; }
        // the line has a length: if the boat moves on, the float is towed along behind at that length
        void Tow() { var a = TipOnWater(); var off = bobberAt - a; off.y = 0; if (off.magnitude > lineLen && lineLen > 0) { bobberAt = a + off.normalized * lineLen; bobberAt.y = WaterY(); } }
        Vector3 ReelTarget(PlayerController pc) { var p = pc.transform.position + pc.transform.forward * 1.2f; p.y = WaterY(); return p; }

        void Cast(PlayerController pc, Vector3? at)
        {
            state = State.Casting; t0 = Time.time; snagged = null; hooked = null;
            if (at.HasValue)
            {
                var to = at.Value - pc.transform.position; to.y = 0; pc.Yaw = Quaternion.LookRotation(to).eulerAngles.y;
                foreach (var d in drops) if (d && (d.transform.position - at.Value).sqrMagnitude < 1) snagged = d;
                castTo = at.Value + Vector3.Cross(Vector3.up, to.normalized) * .5f; castTo.y = WaterY();
            }
            else { var fwd = pc.transform.forward; fwd.y = 0; fwd.Normalize(); float d = FarWater(pc.transform.position + Vector3.up * .9f, fwd); castTo = pc.transform.position + fwd * d; castTo.y = WaterY(); bobberAt = castTo; }
            castFrom = PlayerActions.RodTip != Vector3.zero ? PlayerActions.RodTip : pc.transform.position + Vector3.up * 2;
            Sfx.Ui(500);
        }

        // as far out as the water goes, up to a good cast (14-22 m)
        static float FarWater(Vector3 pos, Vector3 fwd)
        {
            float sea = WorldData.Load().waterLevels.bay; float best = 8;
            for (float d = 6; d <= 22; d += 2)
            {
                var p = pos + fwd * d;
                if (Physics.Raycast(p + Vector3.up * 4, Vector3.down, out var h, 30, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) && h.point.y > sea + .6f) { if (d > 8) break; continue; }
                best = d;
            }
            return best;
        }

        void StartReel(Fish fish, bool empty)
        {
            hooked = empty ? null : fish; state = State.Reeling; crank = 0;
            if (empty && !snagged) { hooked = null; }
        }

        void Land(PlayerController pc)
        {
            if (caughtFish) Destroy(caughtFish);
            if (snagged)
            {   // the bale comes aboard and is stowed by the angler's feet
                drops.Remove(snagged); var s = snagged; snagged = null; Stack(pc, s);
                Packages++; Stop($"Bale aboard · {stacked.Count} on the pallet"); Sfx.Ui(900); return;
            }
            if (hooked == null) { Stop("Reeled in. Nothing."); return; }
            float lb = Mathf.Round(Random.Range(hooked.minLb, hooked.maxLb) * 10) / 10f; bool first = !GameState.Fish.ContainsKey(hooked.name);
            GameState.Fish[hooked.name] = (GameState.Fish.TryGetValue(hooked.name, out var n) ? n : 0) + 1; GameState.Cash += hooked.value;
            Stop($"{hooked.name} · {lb} lb  +${hooked.value}" + (first ? "  · NEW SPECIES" : "")); Sfx.Ui(first ? 1700 : 1300);
        }

        void MakeBobber()
        {
            bobber = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(bobber.GetComponent<Collider>()); bobber.transform.localScale = Vector3.one * 0.07f;
            var wa = WorldAssets.Instance; if (wa) bobber.GetComponent<Renderer>().sharedMaterial = wa.signalRed;
        }

        void DrawLine(Vector3 tip, float tension)
        {
            if (!line) { var g = new GameObject("Fishing Line"); line = g.AddComponent<LineRenderer>(); line.positionCount = 24; line.startWidth = .006f; line.endWidth = .004f; var wa = WorldAssets.Instance; if (wa) line.sharedMaterial = wa.storeTrim; line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            line.enabled = bobber != null;
            if (!bobber) return;
            var end = bobber.transform.position; float len = (end - tip).magnitude; float sag = (1 - Mathf.Clamp01(tension)) * Mathf.Min(3f, len * .12f);
            for (int i = 0; i < 24; i++) { float u = i / 23f; line.SetPosition(i, Vector3.Lerp(tip, end, u) + Vector3.down * sag * 4 * u * (1 - u)); }
        }

        void Splash(Vector3 at, float size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); g.transform.position = at; g.transform.localScale = new Vector3(size, .05f, size);
            var wa = WorldAssets.Instance; if (wa && wa.storeGlass) g.GetComponent<Renderer>().sharedMaterial = wa.storeGlass; Destroy(g, .35f);
        }

        void Bob(float amp) { if (bobber) bobber.transform.position = bobberAt + Vector3.up * Mathf.Sin(Time.time * (amp > 0.1f ? 18 : 3)) * amp; }

        void Stop(string msg)
        {
            state = State.Idle; if (bobber) Destroy(bobber); bobber = null; if (line) line.enabled = false; if (caughtFish) Destroy(caughtFish); snagged = null;
            GameState.Prompt = ""; if (!string.IsNullOrEmpty(msg)) GameState.ShowBanner(msg, 3.5f); idleRod = Time.time;
        }

        // ---- the deck stack: bales go onto a pallet by the stern, two across, three deep, layer on layer
        readonly List<GameObject> stacked = new List<GameObject>(); GameObject pallet;
        void Stack(PlayerController pc, GameObject bale)
        {
            var boat = ProphYacht.Instance; bool aboard = boat && boat.OnBoard(pc.transform.position);
            var origin = aboard ? boat.Local(3.4f, 0, -38.5f) : pc.transform.position + pc.transform.right * 1.6f; float yaw = aboard ? boat.transform.eulerAngles.y : pc.Yaw;
            if (!pallet) { pallet = Story.MissionProps.Pallet(); pallet.transform.SetPositionAndRotation(Story.Anchors.Ground(origin + Vector3.up * 1.5f), Quaternion.Euler(0, yaw, 0)); if (aboard) pallet.transform.SetParent(boat.transform, true); }
            int n = stacked.Count, layer = n / 6, k = n % 6;
            var pos = pallet.transform.TransformPoint(new Vector3((k % 2) * .66f - .33f, .14f + layer * .44f, (k / 2) * .46f - .46f));
            bale.transform.SetPositionAndRotation(pos, pallet.transform.rotation * Quaternion.Euler(0, 90 + (n * 13 % 7) - 3, 0)); bale.transform.localScale = Vector3.one;
            bale.transform.SetParent(pallet.transform, true); stacked.Add(bale);
        }
        public static void ClearStack() { if (!Instance) return; foreach (var b in Instance.stacked) if (b) Destroy(b); Instance.stacked.Clear(); if (Instance.pallet) Destroy(Instance.pallet); }

        // ---- the drop
        void KeepDrops(PlayerController pc)
        {
            if (drops.Count >= 4) return;
            var y = ProphYacht.Instance; if (y && y.OnBoard(pc.transform.position) && !y.Stationary) return;   // wait until the boat has come to a stop over the drop
            var pos = pc.transform.position; float sea = WorldData.Load().waterLevels.bay; var fwd = pc.transform.forward; fwd.y = 0; fwd.Normalize();
            // two bales in open water 16-24 m out, preferring the way the angler is already facing
            for (int pass = 0; pass < 3 && drops.Count < 4; pass++)
                for (int a = 0; a <= 180 && drops.Count < 4; a += 20)
                    foreach (float sgn in new[] { 1f, -1f })
                    {
                        if (drops.Count >= 4) break;
                        var dir = Quaternion.Euler(0, a * sgn + drops.Count * 23, 0) * fwd; float dist = 11 + (drops.Count * 4 + Random.Range(0, 5)) + pass * 5;
                        var p = pos + dir * dist; bool wet = !Physics.Raycast(new Vector3(p.x, sea + 12, p.z), Vector3.down, out var h, 14, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) || h.point.y < sea + .3f;
                        if (!wet || (y && y.OnBoard(new Vector3(p.x, y.transform.position.y + 2, p.z)))) continue;
                        bool clash = false; foreach (var d in drops) if (d && (d.transform.position - p).sqrMagnitude < 12) clash = true; if (clash) continue;
                        var g = Story.MissionProps.FloatingPackage(); g.transform.position = new Vector3(p.x, sea, p.z); g.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0); drops.Add(g);
                    }
        }
        void FloatDrops() { float sea = WorldData.Load().waterLevels.bay; foreach (var d in drops) if (d && d != snagged) { var p = d.transform.position; p.y = sea - .14f + Mathf.Sin(Time.time * 1.3f + p.x) * .06f; d.transform.position = p; d.transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f + p.z) * 4, d.transform.eulerAngles.y + Time.deltaTime * 3, Mathf.Sin(Time.time * .9f) * 5); } }
        void ClearDrops() { foreach (var d in drops) if (d && d != snagged) Destroy(d); drops.RemoveAll(d => !d || d != snagged); }
        bool NearestDrop(PlayerController pc, out Vector3 at)
        {
            at = Vector3.zero; float best = 40 * 40; bool found = false; var f = pc.transform.forward; f.y = 0;
            foreach (var d in drops) { if (!d) continue; var to = d.transform.position - pc.transform.position; to.y = 0; if (to.sqrMagnitude < best && Vector3.Dot(to.normalized, f.normalized) > 0) { best = to.sqrMagnitude; at = d.transform.position; found = true; } }
            return found;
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
            // the first open water within 16 m (past a deck rail or a quay edge), with at least 4 m of it
            float first = -1;
            for (float d = 2; d <= 16; d += 1f)
            {
                var p = pos + fwd * d;
                bool solid = Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var h, 30, ~(1 << 2 | 1 << 4), QueryTriggerInteraction.Ignore) && h.point.y > sea + 0.6f;
                if (!solid && first < 0) first = d; else if (solid && first >= 0 && d - first < 4) first = -1;
                if (first >= 0 && d - first >= 4) break;
            }
            if (first < 0) return false;
            var q = pos + fwd * (first + 2);
            at = new Vector3(q.x, sea + 0.05f, q.z);
            int zone = w.Zone(q.x, q.z); kind = zone == 6 ? "port" : (Mathf.Abs(q.z - (-300)) < 400 && q.x < 2800) ? "river" : "bay";
            return pos.y > sea + 0.4f && (CityStreamer.Instance == null || CityStreamer.Instance.HasGroundNear(pos) || (ProphYacht.Instance && ProphYacht.Instance.OnBoard(pos)));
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

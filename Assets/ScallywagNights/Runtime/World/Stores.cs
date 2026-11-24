// Walk-in businesses (port of the original WALKIN_STORES + BUSINESS_CATALOG): all 388 stores from the game's
// data, each at its real building and street front. The converter leaves an opening in the building's ground
// floor; this fills it with a glass shopfront, an automatic sliding door that opens as people approach, a lit
// sign with the business name, and a furnished interior laid out from the original catalog (30 business types,
// several layouts each). Stores near the player are built; far ones are removed. Inside: a clerk, lights, and
// G at the counter to buy what the store sells.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    public class Stores : MonoBehaviour
    {
        public static Stores Instance { get; private set; }
        public float buildRadius = 95, keepRadius = 130;
        class Live { public float clerkYaw = 180; public List<Mesh> owned; public StoreData d; public GameObject root; public Transform doorL, doorR; public float open; public Vector3 counter, clerk; public Light[] lights; public bool inside; public Material signMaterial; public Texture2D signTexture; public Shopper shopper; public float nextShopper; }
        sealed class Shopper
        {
            public GameObject model;
            public Animator animator;
            public Vector3[] route;
            public int target = 1;
            public bool leaving;
            public float browseUntil, blockedFor, speed;
        }

        const int MaxShoppers = 12;
        const float ShopperRadius = .32f;
        static readonly int SpeedId = Animator.StringToHash("Speed");
        readonly System.Random shopperRandom = new();
        public int ShopperCount { get; private set; }
        readonly Dictionary<string, (StoreData store, float elevation)> elevated = new();
        readonly Dictionary<string, Live> live = new Dictionary<string, Live>();
        MirrorCity realm;
        WorldData w; WorldAssets a; float nextScan; Live current;
        public int Built => live.Count;
        public int Total => w != null && w.stores != null ? w.stores.Length : 0;

        static readonly Dictionary<string, Color> SignColour = new Dictionary<string, Color> {
            ["nightclub"] = new Color(1f, 0.17f, 0.84f), ["bar"] = new Color(1f, 0.55f, 0.1f), ["restaurant"] = new Color(1f, 0.85f, 0.4f), ["cafeteria"] = new Color(1f, 0.8f, 0.3f), ["fastfood"] = new Color(1f, 0.3f, 0.2f),
            ["bank"] = new Color(0.4f, 0.8f, 1f), ["clinic"] = new Color(0.3f, 1f, 0.6f), ["pharmacy"] = new Color(0.3f, 1f, 0.5f), ["cyberclinic"] = new Color(0f, 0.94f, 1f), ["gun"] = new Color(1f, 0.25f, 0.25f),
            ["tattoo"] = new Color(0.8f, 0.3f, 1f), ["barber"] = new Color(0.3f, 0.6f, 1f), ["robotics"] = new Color(0f, 1f, 0.9f), ["vr"] = new Color(0.6f, 0.4f, 1f), ["electronics"] = new Color(0.3f, 0.9f, 1f) };

        void Awake() { Instance = this; BodegaInterior.Reset(); }
        void Start() { w = WorldData.Load(); a = WorldAssets.Instance; Clubs.EnsureEveryDistrict(w); Debug.Log($"[stores] {Total} walk-in businesses, {(w.storeCatalog != null ? w.storeCatalog.Length : 0)} business types"); }

        public StoreData Nearest(Vector3 p, out float dist)
        {
            StoreData best = null; dist = 1e9f; if (w?.stores == null) return null;
            foreach (var s in w.stores) { float d = (new Vector3(s.origin[0], 0, s.origin[1]) - p).magnitude; if (d < dist) { dist = d; best = s; } }
            return best;
        }

        internal int SkyNavigationRevision { get; private set; }
        internal IEnumerable<Collider> SkyColliders(string building)
        {
            foreach(var room in live.Values)
                if(room.d.buildingId==building && room.d.id.StartsWith("skycity/",System.StringComparison.Ordinal))
                    foreach(var collider in room.root.GetComponentsInChildren<Collider>())yield return collider;
        }
        internal Seat[] SkySeats(string building,int choice)
        {
            string id="skycity/"+building+"/"+(choice%3+3);
            return live.TryGetValue(id,out var room)?room.root.GetComponentsInChildren<Seat>():System.Array.Empty<Seat>();
        }
        internal bool TrySkyVisit(string building,int choice,out Vector3 point,out int floor)
        {
            string id="skycity/"+building+"/"+(choice%3+3);
            if(live.TryGetValue(id,out var room))
            {point=room.root.transform.TransformPoint(new Vector3(room.d.doorOffset,.04f,3.2f));floor=choice%3==2?1:0;return true;}
            point=default;floor=0;return false;
        }

        internal bool RegisterElevated(StoreData d, float elevation) => elevated.TryAdd(d.id, (d, elevation));

        internal void RemoveElevated(string id)
        {
            elevated.Remove(id);
            if (live.TryGetValue(id, out var room)) Unload(room);
        }

        void Unload(Live room)
        {
            if (current == room) current = null;
            RemoveShopper(room);
            live.Remove(room.d.id);
            if(room.d.id.StartsWith("skycity/",System.StringComparison.Ordinal))SkyNavigationRevision++;
            Destroy(room.root);
            if (room.signMaterial) Destroy(room.signMaterial);
            if (room.signTexture) Destroy(room.signTexture);
            if (room.owned != null) foreach (var m in room.owned) if (m) Destroy(m);
        }

        void OnDestroy()
        {
            foreach (var room in live.Values)
            {
                if (room.signMaterial) Destroy(room.signMaterial);
                if (room.signTexture) Destroy(room.signTexture);
            }
        }

        void Update()
        {
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null || w?.stores == null || a == null || a.cube == null) return;
            var p = gb.Player.transform.position;
            var activeRealm = MirrorCity.ActiveStreet;
            if (realm != activeRealm)
            {
                foreach (var room in new List<Live>(live.Values)) Unload(room);
                current = null;
                realm = activeRealm;
                nextScan = 0;
            }
            var source = realm ? realm.SourcePosition(p) : p;
            bool GroundReady(Vector3 at) => realm ? realm.GroundReady(at) : CityStreamer.Instance == null || CityStreamer.Instance.HasGroundNear(at);
            bool scan = Time.time > nextScan;
            if (scan)
            {
                nextScan = Time.time + 0.5f; int budget = 3;
                foreach (var s in w.stores)
                {
                    float dx = s.origin[0] - source.x, dz = s.origin[1] - source.z, d2 = dx * dx + dz * dz;
                    bool has = live.TryGetValue(s.id, out var l);
                    var at = new Vector3(s.origin[0],0,s.origin[1]);
                    if (!has && d2 < buildRadius * buildRadius && budget-- > 0 &&
                        GroundReady(realm ? realm.StreetPosition(at) : at)) live[s.id] = Build(s);
                    else if (has && d2 > keepRadius * keepRadius) Unload(l);
                }
                int deckBudget = 2;
                foreach (var (store, elevation) in elevated.Values)
                {
                    var at = new Vector3(store.origin[0], elevation, store.origin[1]);
                    if (realm) at = realm.StreetPosition(at);
                    float distance = (p - at).sqrMagnitude;
                    if (live.TryGetValue(store.id, out var room))
                    {
                        if (distance > keepRadius * keepRadius) Unload(room);
                    }
                    else if (distance < 60f * 60f && deckBudget > 0 && GroundReady(at))
                    {
                        live[store.id] = Build(store, elevation);
                        deckBudget--;
                    }
                }
            }
            // Doors open for anyone close; lights only for stores near the player.
            var people = Traffic.Pedestrians.Walkers();
            Live inside = null;
            int shopperBudget = 2;
            foreach (var l in live.Values)
            {
                var t = l.root.transform;
                float distance = (t.position - p).sqrMagnitude;
                if (scan && shopperBudget > 0 && ShopperCount < MaxShoppers && l.shopper == null &&
                    distance < 65f * 65f && l.d.category != "nightclub" && Time.time >= l.nextShopper)
                {
                    shopperBudget--;
                    l.nextShopper = Time.time + Random.Range(3f, 8f);
                    TryCreateShopper(l, people);
                }
                bool near = l.shopper != null && AtDoor(t, l.shopper.model.transform.position,l.d.doorOffset);
                if (!near) foreach (var q in people) { if (AtDoor(t, q,l.d.doorOffset)) { near = true; break; } }
                if (!near && l.d.id.StartsWith("skycity/",System.StringComparison.Ordinal)) foreach(var q in SkyResidences.Walkers()) { if(AtDoor(t,q,l.d.doorOffset)){near=true;break;} }
                if (!near && l.d.category == "nightclub") foreach (var q in ClubLife.Walkers()) { if (AtDoor(t, q,l.d.doorOffset)) { near = true; break; } }
                l.open = Mathf.MoveTowards(l.open, near ? 1 : 0, Time.deltaTime * 2.2f);
                float slide = Mathf.SmoothStep(0, 1, l.open) * 1.0f;
                if (l.doorL) { l.doorL.localPosition = new Vector3(l.d.doorOffset -0.5f - slide, l.doorL.localPosition.y, l.doorL.localPosition.z); l.doorR.localPosition = new Vector3(l.d.doorOffset +0.5f + slide, l.doorR.localPosition.y, l.doorR.localPosition.z); }
                if (l.shopper != null) UpdateShopper(l, people, distance);
                var pl = t.InverseTransformPoint(p); bool inL = pl.z > 0.3f && pl.z < l.d.depth && Mathf.Abs(pl.x) < l.d.width / 2 && pl.y >= -0.5f && pl.y < 3;
                if (inL) inside = l;
                bool lit = (t.position - p).sqrMagnitude < 45 * 45;
                if (l.lights != null) foreach (var li in l.lights) if (li && li.enabled != lit) li.enabled = lit;
            }
            if (inside != current) { current = inside; if (inside != null) { GameState.ShowBanner(PixelFont.Plain(inside.d.name), 2.5f); Sfx.Ui(1180); } }
            // Shopping at the counter.
            if (current != null && (current.root.transform.TransformPoint(current.counter) - p).sqrMagnitude < 2.8f * 2.8f)
            {
                if (current.d.id == "sky/scallywag-empire/1" && gb.CharacterId == "bobbybeyond" &&
                    HologramNetwork.Instance)
                {
                    GameState.Prompt = "E / Y · Override skyline campaigns";
                    if (!gb.Player.InputLocked && Player.GameInput.Interact.WasPressedThisFrame() &&
                        HologramNetwork.Instance.Hijack(1, Factions.Scallywags, 30f))
                    {
                        GameState.ShowBanner("BOBBY'S NETWORK · Empire screens under Scallywag control", 4f);
                        Sfx.Ui(1180);
                    }
                    return;
                }
                bool skyport = current.d.id.StartsWith(SkyportTower.StorePrefix, System.StringComparison.Ordinal);
                string category = current.d.category;
                if (skyport && category == "boutique") category = "vibes";
                if (skyport && category == "electronics") category = "cyberclinic";
                var (label, price) = Offer(category);
                GameState.Prompt = label == null ? $"{Label(current.d.category)} · just browsing" : $"G · {label} · ${price}";
                if (label != null && (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame ||
                    elevated.ContainsKey(current.d.id) && !gb.Player.InputLocked && Player.GameInput.Interact.WasPressedThisFrame()))
                    Buy(category, label, price, gb);
            }
            else if (GameState.Prompt.Contains("browsing") || GameState.Prompt.Contains(" · $") ||
                GameState.Prompt == "E / Y · Override skyline campaigns") GameState.Prompt = "";
        }

        static bool AtDoor(Transform store, Vector3 point,float doorOffset=0)
        {
            var local = store.InverseTransformPoint(point);
            return Mathf.Abs(local.x-doorOffset) < 2.6f && local.z > -3.2f && local.z < 2.4f && Mathf.Abs(local.y) < 3f;
        }

        static bool ShopperFloor(ref Vector3 feet)
        {
            if (!Physics.Raycast(feet + Vector3.up * .35f, Vector3.down, out var hit, .65f,
                    Player.PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < .8f) return false;
            feet.y = hit.point.y;
            return true;
        }

        static bool ShopperClear(Vector3 from, Vector3 to)
        {
            var lower = from + Vector3.up * (ShopperRadius + .12f);
            var upper = from + Vector3.up * 1.40f;
            var delta = to - from;
            int mask = Player.PlayerCamera.WorldMask;
            return !Physics.CheckCapsule(lower, upper, ShopperRadius, mask, QueryTriggerInteraction.Ignore) &&
                (delta.sqrMagnitude < .00001f || !Physics.CapsuleCast(lower, upper, ShopperRadius,
                    delta.normalized, delta.magnitude, mask, QueryTriggerInteraction.Ignore));
        }

        void TryCreateShopper(Live room, List<Vector3> people)
        {
            var store = room.root.transform;
            var outside = store.TransformPoint(new Vector3(room.d.doorOffset, .04f, -1.7f));
            var inside = store.TransformPoint(new Vector3(room.d.doorOffset, .04f, .85f));
            if ((outside.y < 12f && StreetLights.InTravelLane(outside)) ||
                !ShopperFloor(ref outside) || !ShopperFloor(ref inside) || !ShopperClear(outside, outside)) return;

            foreach (var person in people)
                if ((person - outside).sqrMagnitude < 2.25f) return;

            var browse = store.TransformPoint(new Vector3(room.d.doorOffset, .04f, 3.2f));
            if (!ShopperFloor(ref browse) || !ShopperClear(inside, browse)) return;

            var catalog = CharacterCatalog.Instance;
            var id = catalog?.PickCivilianStaff(shopperRandom, room.d.id.StartsWith("skycity/", System.StringComparison.Ordinal));
            if (id == null) return;
            var model = catalog.Spawn(id, outside, store.rotation, store);
            if (!model) return;
            var animator = model.GetComponentInChildren<Animator>();
            if (!animator || !animator.runtimeAnimatorController)
            {
                Destroy(model);
                return;
            }
            model.name = "Shopper · " + model.name;
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            room.shopper = new Shopper { model = model, animator = animator, route = new[] { outside, inside, browse } };
            ShopperCount++;
        }

        void UpdateShopper(Live room, List<Vector3> people, float distance)
        {
            var visitor = room.shopper;
            if (distance > 82f * 82f)
            {
                RemoveShopper(room);
                return;
            }

            var model = visitor.model.transform;
            var feet = model.position;
            var goal = visitor.route[visitor.target];
            var arrival = goal - feet;
            if (arrival.x * arrival.x + arrival.z * arrival.z < .0025f && Mathf.Abs(arrival.y) < .5f)
            {
                if (visitor.target == 2 && !visitor.leaving)
                {
                    visitor.animator.SetFloat(SpeedId, 0);
                    visitor.speed = 0;
                    var counter = room.root.transform.TransformPoint(room.counter) - feet;
                    counter.y = 0f;
                    if (counter.sqrMagnitude > .01f)
                        model.rotation = Quaternion.RotateTowards(model.rotation, Quaternion.LookRotation(counter), 240f * Time.deltaTime);
                    if (visitor.browseUntil == 0f) visitor.browseUntil = Time.time + Random.Range(6f, 14f);
                    if (Time.time < visitor.browseUntil) return;
                    visitor.leaving = true;
                }
                if (visitor.target == 0)
                {
                    RemoveShopper(room);
                    return;
                }
                visitor.target += visitor.leaving ? -1 : 1;
                goal = visitor.route[visitor.target];
            }

            float dt = Time.deltaTime;
            var facing = goal - feet;
            facing.y = 0;
            var desired = facing.sqrMagnitude > .000001f ? Quaternion.LookRotation(facing) : model.rotation;
            model.rotation = Quaternion.RotateTowards(model.rotation, desired, 330f * dt);
            float speed = Mathf.MoveTowards(visitor.speed, 1.35f, 4f * dt);
            var next = Vector3.MoveTowards(feet, goal, speed * dt);
            bool blocked = Quaternion.Angle(model.rotation, desired) > 40f;
            foreach (var person in people)
            {
                var offset = person - next;
                if (Mathf.Abs(offset.y) < 1.6f && offset.x * offset.x + offset.z * offset.z < .72f * .72f)
                {
                    blocked = true;
                    break;
                }
            }
            if (blocked || !ShopperFloor(ref next) || !ShopperClear(feet, next))
            {
                visitor.speed = 0;
                visitor.animator.SetFloat(SpeedId, 0);
                visitor.blockedFor += dt;
                if (visitor.blockedFor > 18f && distance > 16f * 16f) RemoveShopper(room);
                return;
            }
            visitor.speed = speed;
            visitor.blockedFor = 0;
            model.position = next;
            visitor.animator.SetFloat(SpeedId, speed, .12f, dt);
        }

        void RemoveShopper(Live room)
        {
            if (room.shopper == null) return;
            Destroy(room.shopper.model);
            room.shopper = null;
            room.nextShopper = Time.time + Random.Range(12f, 35f);
            ShopperCount--;
        }

        string Label(string cat) { if (w.storeCatalog != null) foreach (var c in w.storeCatalog) if (c.id == cat) return c.label; return cat; }

        static (string, int) Offer(string cat) => cat switch
        {
            "vibes" => ("Buy the VIBES amber colorway", 20),
            "gun" or "pawn" => ("Buy ammo for every gun", 40),
            "pharmacy" or "clinic" => ("Patch up (full health)", 25),
            "cyberclinic" => ("Cyber-repair (full health)", 45),
            "cafeteria" or "bakery" or "fastfood" or "restaurant" => ("Eat (+40 health)", 8),
            "bar" or "nightclub" or "liquor" => ("Drink (+15 health)", 6),
            "cigar" => ("Buy a box of cigars", 12),
            "convenience" => ("Snacks (+20 health)", 4),
            "bank" => ("Withdraw $100", 0),
            _ => (null, 0)
        };

        void Buy(string cat, string label, int price, GameBootstrap gb)
        {
            if (GameState.Cash < price) { GameState.ShowBanner($"You need ${price}"); Sfx.Ui(220); return; }
            GameState.Cash -= price; var actor = gb.Player.GetComponent<Actor>(); var wp = gb.Player.GetComponent<PlayerWeapons>();
            switch (cat)
            {
                case "vibes":
                    GameState.SetFlag(SkyportTower.ApparelFlag);
                    CustomCharacters.ApplyTint(gb.Player.gameObject, 4);
                    break;
                case "gun": case "pawn": if (wp) for (int i = 1; i < wp.reserve.Length; i++) wp.reserve[i] = PlayerWeapons.Defs[i].mag * 6; break;
                case "pharmacy": case "clinic": case "cyberclinic": if (actor) actor.health = actor.maxHealth; break;
                case "cafeteria": case "bakery": case "fastfood": case "restaurant": if (actor) actor.health = Mathf.Min(actor.maxHealth, actor.health + 40); break;
                case "bar": case "nightclub": case "liquor": if (actor) actor.health = Mathf.Min(actor.maxHealth, actor.health + 15); break;
                case "convenience": if (actor) actor.health = Mathf.Min(actor.maxHealth, actor.health + 20); break;
                case "bank": GameState.Cash += 100; break;
            }
            GameState.ShowBanner(label, 2); Sfx.Ui(1320);
        }

        // ---------------- construction ----------------
        Live Build(StoreData d, float elevation = 0.07f)
        {
            var root = new GameObject("Store · " + d.name); root.transform.SetParent(transform, false);
            var fwd = new Vector3(d.inward[0], 0, d.inward[1]).normalized;
            var at = new Vector3(d.origin[0],elevation,d.origin[1]);
            if (realm)
            {
                at = realm.StreetPosition(at);
                fwd = MirrorCity.ReflectDirection(fwd);
            }
            root.transform.SetPositionAndRotation(at,Quaternion.LookRotation(fwd));
            var l = new Live { d = d, root = root };
            bool brickellFrontage = d.zone == 1 && elevation < 2f;
            bool skyCity = d.id.StartsWith("skycity/", System.StringComparison.Ordinal);
            float W = d.width, D = Mathf.Max(6, d.depth), H = Mathf.Clamp(d.height, 3.1f, skyCity ? 7.5f : 4.1f), top = skyCity ? H + .4f : 4.2f;
            var rnd = new System.Random(d.seed + 7);
            var wall = a.storeWalls[rnd.Next(a.storeWalls.Length)];
            Transform R = root.transform;
            // shell
            var floorSurface=Box(R, new Vector3(0, 0.01f, D / 2), new Vector3(W, 0.06f, D), a.storeFloor, true);
            if(skyCity){floorSurface.AddComponent<SkyWalkable>();SkyNavigationRevision++;}
            Box(R, new Vector3(0, H + 0.05f, D / 2), new Vector3(W, 0.1f, D), d.category == "nightclub" ? a.storeWalls[9] : a.storeCeiling, false);
            Box(R, new Vector3(-W / 2 + 0.06f, H / 2, D / 2), new Vector3(0.12f, H, D), d.panoramaSides || d.id == SkyportTower.StorePrefix + "3" ? a.storeGlass : wall, true);
            Box(R, new Vector3(W / 2 - 0.06f, H / 2, D / 2), new Vector3(0.12f, H, D), d.panoramaSides ? a.storeGlass : wall, true);
            Box(R, new Vector3(0, H / 2, D - 0.06f), new Vector3(W, H, 0.12f), d.panoramaRear ? a.storeGlass : wall, true);
            bool bodega = (d.category == "convenience" || BodegaInterior.Fits(d.category)) && BodegaInterior.Ready;   // fitted out from the modelled kit
            // ceiling light panels
            if (d.category != "nightclub" && !bodega) for (float z = 2.2f; z < D - 1; z += 3.2f) for (float x = -W / 2 + 2.2f; x < W / 2 - 1.2f; x += 3.6f) Box(R, new Vector3(x, H - 0.02f, z), new Vector3(1.2f, 0.04f, 0.6f), a.storePanel, false);
            // fascia and sign above the shopfront, up to the building's ground-floor line
            Box(R, new Vector3(0, (H + top) / 2, -0.05f), new Vector3(W, top - H + 0.02f, 0.3f), a.storeTrim, true);
            var col = SignColour.TryGetValue(d.category, out var sc) ? sc : Color.HSVToRGB((d.seed % 360) / 360f, 0.55f, 1);
            if (d.id == SkyportTower.StorePrefix + "0") col = new Color(1f, .18f, .76f);
            if (d.id == SkyportTower.StorePrefix + "2") col = new Color(1f, .75f, .27f);
            if (d.id == SkyportTower.StorePrefix + "3") col = new Color(1f, .28f, .67f);
            if (d.category == "nightclub") col = ClubVenue.SignColour(d.zone);   // clubs wear their district's territory colour
            if(skyCity || BusinessSignage.PilotEligible(d))BusinessSignage.Build(R,d,W,H,top);
            else
            {
                var tex = PixelFont.CreateTexture(d.name, col, new Color(0.02f, 0.02f, 0.025f));
                float sh = Mathf.Min(top - H - 0.1f, 0.75f), sw = Mathf.Min(W * 0.86f, sh * tex.width / tex.height); sh = sw * tex.height / tex.width;
                var sign = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(sign.GetComponent<Collider>()); sign.name = "Sign";
                sign.transform.SetParent(R, false); sign.transform.localPosition = new Vector3(0, (H + top) / 2, -0.21f); sign.transform.localRotation = Quaternion.identity; sign.transform.localScale = new Vector3(sw, sh, 1);
                var sm = new Material(a.portBlue); sm.SetTexture("_UnlitColorMap", tex); sm.SetColor("_UnlitColor", Color.white * 2.6f); sign.GetComponent<Renderer>().sharedMaterial = sm; sign.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                l.signMaterial = sm; l.signTexture = tex;
            }
            // shopfront: glass either side of a 2 m sliding door, slim frames
            float dh = Mathf.Min(2.4f, H - 0.2f);
            Glass(R, -W / 2, d.doorOffset-1.0f, H); Glass(R, d.doorOffset+1.0f, W / 2, H);
            Box(R, new Vector3(d.doorOffset, (dh + H) / 2, 0), new Vector3(2.0f, H - dh, 0.08f), a.storeGlass, false);
            Box(R, new Vector3(d.doorOffset, dh + 0.03f, 0), new Vector3(2.1f, 0.07f, 0.12f), a.storeTrim, false);
            foreach (float x in new[] { -W / 2 + 0.04f, d.doorOffset-1.03f, d.doorOffset+1.03f, W / 2 - 0.04f }) Box(R, new Vector3(x, H / 2, 0), new Vector3(0.07f, H, 0.12f), a.storeTrim, true);
            Box(R, new Vector3(0, 0.05f, 0), new Vector3(W, 0.1f, 0.14f), a.storeTrim, false);
            l.doorL = Door(R, d.doorOffset-0.5f, dh,true); l.doorR = Door(R, d.doorOffset+0.5f, dh,false);
            if(skyCity){l.doorL.gameObject.AddComponent<SkyDynamicDoor>();l.doorR.gameObject.AddComponent<SkyDynamicDoor>();}
            if (brickellFrontage && W >= 3.6f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float left=side<0?-W/2:d.doorOffset+1.07f;
                    float right=side<0?d.doorOffset-1.07f:W/2;
                    float displayWidth=right-left;if(displayWidth<.1f)continue;
                    float x=(left+right)/2;
                    Box(R, new Vector3(x, .19f, -.043f), new Vector3(displayWidth, .23f, .075f), a.metalDark, false);
                    Box(R, new Vector3(x, .32f, -.048f), new Vector3(displayWidth, .055f, .10f), a.storeTrim, false);
                    Box(R, new Vector3(x, dh + .17f, -.048f), new Vector3(displayWidth, .07f, .12f), a.storeTrim, false);
                }
            }
            if (d.category == "nightclub")
            {
                // A full venue instead of a shop: its own lighting, crowd and music. Rope line and door security outside.
                var venue = ClubVenue.Build(R, d, W, D, H, a, rnd);
                if (venue.CounterLocal.HasValue) l.counter = venue.CounterLocal.Value;
                if (!BodegaInterior.IsOchoNights(d)) foreach (float x in new[] { -2.4f, -4.2f, 2.4f, 4.2f }) if (Mathf.Abs(x) < W / 2) Box(R, new Vector3(x, 0.5f, -1.4f), new Vector3(0.1f, 1.0f, 0.1f), a.storeTrim, true);
                if (!BodegaInterior.IsOchoNights(d)) { Box(R, new Vector3(-3.3f, 0.85f, -1.4f), new Vector3(1.8f, 0.05f, 0.05f), a.signalRed, false); Box(R, new Vector3(3.3f, 0.85f, -1.4f), new Vector3(1.8f, 0.05f, 0.05f), a.signalRed, false); }
                var cc = CharacterCatalog.Instance;
                var security = cc?.PickCivilianStaff(rnd);
                if (security != null)
                {
                    var guard = cc.Spawn(security, R.TransformPoint(new Vector3(1.6f, 0, -1f)), R.rotation * Quaternion.Euler(0, 180, 0), R);
                    if (guard) guard.name = "Door Security";
                }
                return l;
            }
            // interior fit-out: bodegas from the modelled kit, everything else from the original business catalog
            if (bodega)
            {
                var fit = d.category == "convenience" ? BodegaInterior.Build(R, d, W, D, H, d.zone) : BodegaInterior.BuildShop(R, d, W, D, H, d.zone);
                l.counter = fit.counter; l.clerk = fit.clerk; l.clerkYaw = fit.clerkYaw; l.owned = fit.owned;
                l.lights = fit.lights.ToArray();
            }
            else Furnish(R, d, W, D, H, rnd, l);
            // lights
            var lights = new List<Light>();
            if (bodega) lights.AddRange(l.lights);
            var warm = d.category == "bar" || d.category == "restaurant" || d.category == "cigar" || d.category == "cafeteria" || d.category == "bakery";
            var club = d.category == "nightclub";
            for (int k = 0; k < (bodega ? 0 : 2); k++)
            {
                var lg = new GameObject("Store Light"); lg.transform.SetParent(R, false); lg.transform.localPosition = new Vector3((k == 0 ? -1 : 1) * W * 0.22f, H - 0.3f, D * (k == 0 ? 0.3f : 0.65f));
                var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = Mathf.Max(W, D) * 0.8f; li.lightUnit = LightUnit.Lumen; li.intensity = club ? 450 : 650; li.shadows = LightShadows.None;
                li.color = club ? (k == 0 ? new Color(1f, 0.2f, 0.8f) : new Color(0.2f, 0.6f, 1f)) : warm ? new Color(1f, 0.78f, 0.55f) : new Color(1f, 0.95f, 0.88f);
                if (brickellFrontage)
                {
                    li.range = Mathf.Clamp(li.range, 4.5f, 11f);
                    if (k == 0)
                    {
                        // Aim the display light toward the glass and merchandise. Leave softer fill at the rear.
                        li.type = LightType.Spot;
                        li.spotAngle = 105f;
                        li.innerSpotAngle = 58f;
                        lg.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -1f, -.47f));
                        li.intensity = 325f;
                    }
                    else li.intensity = 400f;
                }
                lg.AddComponent<HDAdditionalLightData>(); lights.Add(li);
            }
            l.lights = lights.ToArray();
            // a clerk behind the counter
            var cast = CharacterCatalog.Instance;
            if (cast != null)
            {
                var clerk = cast.PickCivilianStaff(rnd, d.id.StartsWith("skycity/", System.StringComparison.Ordinal));
                var go = clerk == null ? null : cast.Spawn(clerk, R.TransformPoint(l.clerk), R.rotation * Quaternion.Euler(0, l.clerkYaw, 0), R);
                if (go) { foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.shadowCastingMode = ShadowCastingMode.Off; var an = go.GetComponentInChildren<Animator>(); if (an) an.SetBool("Talk", rnd.Next(2) == 0); }
                if (go && elevation > 40f) go.name = d.id.StartsWith("sky/scallywag-empire/")
                    ? "Executive attendant" : "Sky Commerce attendant";
            }
            return l;
        }

        GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material m, bool solid)
        {
            var g = new GameObject("part"); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = size;
            g.AddComponent<MeshFilter>().sharedMesh = a.cube; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            if (solid) g.AddComponent<BoxCollider>(); return g;
        }

        void Glass(Transform R, float x0, float x1, float H)
        {
            if (x1 - x0 < 0.1f) return;
            Box(R, new Vector3((x0 + x1) / 2, H / 2, 0), new Vector3(x1 - x0, H, 0.04f), a.storeGlass, true).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (float x = x0 + 2.4f; x < x1 - 0.5f; x += 2.4f) Box(R, new Vector3(x, H / 2, 0), new Vector3(0.05f, H, 0.08f), a.storeTrim, false);   // mullions
        }

        Transform Door(Transform R, float x, float h,bool left)
        {
            var g = new GameObject("Door"); g.transform.SetParent(R, false); g.transform.localPosition = new Vector3(x, h / 2, 0.05f);
            var pane = Box(g.transform, Vector3.zero, new Vector3(1.0f, h, 0.04f), a.storeGlass, true); pane.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Box(g.transform, new Vector3(left ? 0.47f : -0.47f, 0, 0), new Vector3(0.05f, h, 0.07f), a.storeTrim, false);
            Box(g.transform, new Vector3(0, 0.1f * 0, 0.03f), new Vector3(0.04f, 0.5f, 0.03f), a.storeTrim, false);
            var rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true;
            return g.transform;
        }

        // Fixtures by kind: (height, depth, has goods on top/shelves, material index)
        static (float h, float d, int shelves, bool counter) Shape(string f)
        {
            f = f.ToLowerInvariant();
            if (f.Contains("counter") || f.Contains("register") || f.Contains("desk") || f.Contains("bar") || f.Contains("teller") || f.Contains("reception") || f.Contains("checkout")) return (1.05f, 0.7f, 0, true);
            if (f.Contains("case") || f.Contains("vitrine") || f.Contains("display table") || f.Contains("table")) return (0.95f, 0.8f, 1, false);
            if (f.Contains("rack") || f.Contains("shelf") || f.Contains("shelving") || f.Contains("wall") || f.Contains("cooler") || f.Contains("fridge") || f.Contains("cabinet") || f.Contains("locker") || f.Contains("humidor") || f.Contains("bookcase")) return (2.1f, 0.5f, 4, false);
            if (f.Contains("stool") || f.Contains("chair") || f.Contains("seat") || f.Contains("bench") || f.Contains("sofa") || f.Contains("booth")) return (0.5f, 0.6f, 0, false);
            if (f.Contains("ring")) return (1.0f, 4.0f, 0, false);
            if (f.Contains("bed") || f.Contains("table") || f.Contains("pod")) return (0.75f, 1.9f, 0, false);
            if (f.Contains("machine") || f.Contains("washer") || f.Contains("dryer") || f.Contains("range") || f.Contains("oven") || f.Contains("console") || f.Contains("booth") || f.Contains("station") || f.Contains("lift")) return (1.25f, 0.8f, 0, false);
            if (f.Contains("dj")) return (1.1f, 1.2f, 0, true);
            if (f.Contains("dance") || f.Contains("floor") || f.Contains("mat")) return (0.03f, 3.5f, 0, false);
            return (1.0f, 0.8f, 1, false);
        }

        void Furnish(Transform R, StoreData d, float W, float D, float H, System.Random rnd, Live l)
        {
            StoreCategory cat = null; if (w.storeCatalog != null) foreach (var c in w.storeCatalog) if (c.id == d.category) { cat = c; break; }
            l.counter = new Vector3(0, 0, D * 0.6f); l.clerk = new Vector3(0, 0, D * 0.75f);
            if (cat == null || cat.layouts == null || cat.layouts.Length == 0) return;
            var lay = cat.layouts[Mathf.Abs(d.layoutVariation) % cat.layouts.Length];
            var body = a.storeWalls[(rnd.Next(a.storeWalls.Length) + 3) % a.storeWalls.Length];
            bool counterSet = false;
            foreach (var s in lay.slots)
            {
                var (h, dep, shelves, isCounter) = Shape(s.fixture);
                float width = Mathf.Clamp(s.width, 1, W - 1.6f), x = s.side == 0 ? 0 : s.side * (W / 2 - 0.15f - dep / 2), z = Mathf.Clamp(s.depth, 0.15f, 0.95f) * D;
                bool alongSide = s.side != 0 && shelves > 0;              // wall shelving runs along the side wall
                var size = alongSide ? new Vector3(dep, h, width) : new Vector3(width, h, dep);
                if (s.side != 0 && !alongSide) x = s.side * (W / 2 - 0.4f - width / 2);
                if (h <= 0.05f) { Box(R, new Vector3(x, 0.05f, z), new Vector3(Mathf.Min(W - 1.5f, 4), 0.02f, 3.5f), a.floorDance ? a.floorDance : body, false); continue; }
                Box(R, new Vector3(x, h / 2, z), size, isCounter ? a.storeTrim : body, true);
                if (isCounter) { Box(R, new Vector3(x, h + 0.02f, z), new Vector3(size.x + 0.06f, 0.04f, size.z + 0.06f), a.storeCeiling, false); if (!counterSet) { l.counter = new Vector3(x, 0, z - dep / 2 - 0.6f); l.clerk = new Vector3(x, 0, z + dep / 2 + 0.55f); counterSet = true; } }
                // goods on the shelves / display tops
                for (int k = 0; k < shelves; k++)
                {
                    float y = shelves == 1 ? h + 0.12f : 0.35f + k * (h - 0.4f) / shelves;
                    if (shelves > 1) Box(R, new Vector3(x, y - 0.05f, z), new Vector3(size.x * 0.98f, 0.03f, size.z * 0.98f), a.storeTrim, false);
                    float span = alongSide ? size.z : size.x;
                    for (float t = -span / 2 + 0.2f; t < span / 2 - 0.15f; t += 0.28f)
                    {
                        if (rnd.NextDouble() < 0.15) continue;
                        float gh = 0.12f + (float)rnd.NextDouble() * 0.18f;
                        var gp = alongSide ? new Vector3(x, y + gh / 2, z + t) : new Vector3(x + t, y + gh / 2, z);
                        Box(R, gp, new Vector3(0.2f, gh, 0.18f), a.storeGoods[rnd.Next(a.storeGoods.Length)], false);
                    }
                }
            }
            if (lay.rearPartition) { float z = D * 0.86f; Box(R, new Vector3(-W / 4 - 0.6f, H / 2, z), new Vector3(W / 2 - 1.2f, H, 0.1f), body, true); Box(R, new Vector3(W / 4 + 0.6f, H / 2, z), new Vector3(W / 2 - 1.2f, H, 0.1f), body, true); }
        }

        // Test hook: the n-th store's front door position and facing.
        public bool Front(int n, out Vector3 pos, out float yaw)
        {
            pos = Vector3.zero; yaw = 0; if (w?.stores == null || w.stores.Length == 0) return false; var d = w.stores[((n % w.stores.Length) + w.stores.Length) % w.stores.Length];
            var fwd = new Vector3(d.inward[0], 0, d.inward[1]).normalized; pos = new Vector3(d.origin[0], 0.3f, d.origin[1]) - fwd * 4f; yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg; return true;
        }
    }
}

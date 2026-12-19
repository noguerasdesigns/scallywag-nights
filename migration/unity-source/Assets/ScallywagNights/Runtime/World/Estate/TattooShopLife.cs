// Scallywag Tattoo Co. at work (floor 3 of Tower 1; the rooms are ScallywagEstate.TattooShop.cs).
//   Artists sit at their stations and ink the client in the chair (two-bone IK to the client's forearm).
//   Clients come in off the street through the grand lobby, ride the scenic elevator to floor 3, check in at the
//   counter, wait in the lounge until a chair is free, are tattooed, pay, and ride back down and leave.
//   Thai Ky runs the place: he tattoos at his own chair, walks the floor checking on his artists, greets people at
//   the counter, reviews the books at his desk, and takes private meetings in Scallywag Operations. When the player
//   books a design at the counter and takes the walk-in chair by the window, he does it himself.
//   The player's tattoo is drawn on the left forearm with a decal and remembered per character (PlayerPrefs).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Characters;
using ScallywagNights.Game;
using ScallywagNights.Player;

namespace ScallywagNights.World
{
    internal sealed class TattooShopLife : MonoBehaviour
    {
        internal static TattooShopLife Instance;
        internal static bool PlayerIsMember
        {
            get { var gb = GameBootstrap.Instance; var a = gb && gb.Player ? gb.Player.GetComponent<Actor>() : null; return a && a.faction == Factions.Scallywags; }
        }
        const int WalkIn = 0, ThaiKysChair = 11;
        static readonly int SpeedId = Animator.StringToHash("Speed"), TalkId = Animator.StringToHash("Talk");

        sealed class Station
        {
            public int index; public Vector3 chair, stool, work, rest, aisle; public Quaternion facing, artistFacing; public Seat seat;
            public Person artist, client; public bool vip, claimed;
        }
        sealed class Person
        {
            public GameObject go; public NavMeshAgent agent; public Animator an; public HumanPoser poser; public Inker ink; public string role;
            public bool walking;
        }

        ScallywagEstate estate; VerticalLift lift;
        readonly List<Station> stations = new();
        readonly List<(Seat seat, int slot)> waitSeats = new();
        readonly List<Person> people = new(), patrons = new();
        Person thaiKy, receptionist, guest;
        NavMeshDataInstance nav; NavMeshData navData;
        System.Random rng = new System.Random(2099);
        internal string State = "starting", TkState = "-";
        internal int Served, Arrived;
        Vector3 counterFront, counterBack, greetSpot, deskChair, deskWork, lobbyDoor, shopDoorOut, shopDoorIn;
        Quaternion deskFacing;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; if (nav.valid) nav.Remove(); foreach (var p in people) if (p.go) ShopDoor.Walkers.Remove(p.go.transform); }

        IEnumerator Start()
        {
            estate = GetComponentInParent<ScallywagEstate>();
            for (int i = 0; i < 600 && estate && !estate.ShopReady; i++) yield return null;
            if (!estate) yield break;
            lift = estate.ShopLift;
            foreach (var s in estate.Stations())
                stations.Add(new Station { index = stations.Count, chair = s.chair, facing = s.facing, stool = s.stool, artistFacing = s.artistFacing, work = s.work, rest = s.armRest, aisle = s.aisle, vip = stations.Count >= 12 });
            int k = 0; foreach (var seat in GetComponentsInChildren<Seat>()) if (seat.name == "Tattoo chair" && k < stations.Count) stations[k++].seat = seat;
            var reception = transform.Find("Reception");
            if (reception) foreach (var seat in reception.GetComponentsInChildren<Seat>()) for (int i = 0; i < seat.Capacity; i++) waitSeats.Add((seat, i));
            counterFront = W(27.75f, -7.6f); counterBack = W(29.55f, -7.4f); greetSpot = W(27.4f, -5.2f);
            deskChair = W(26f, 20.95f); deskWork = W(26f, 20.05f, .8f); deskFacing = Quaternion.Euler(0, 180, 0);
            lobbyDoor = estate.ShopWorld(new Vector3(1f, 1.2f, 20.2f)); shopDoorOut = W(18.6f, -6.5f); shopDoorIn = W(21.4f, -6.5f);
            State = "baking navigation"; yield return Bake();
            State = "staffing"; Staff(); yield return null;
            Regulars(); yield return null;
            ApplyPlayerInk();
            State = nav.valid ? "open" : "open (no navigation)";
            StartCoroutine(ThaiKyDay());
            StartCoroutine(Footfall());
            Debug.Log($"[tattoo] {State}: {stations.Count} stations, {people.Count} people, lift {(lift ? "yes" : "no")}");
        }
        Vector3 W(float x, float z, float y = 0) => estate.ShopWorld(new Vector3(x, ScallywagEstate.SF + y, z));

        // ---------------------------------------------------------------- navigation
        IEnumerator Bake()
        {
            if (NavMesh.GetSettingsCount() == 0) yield break;
            var root = estate.transform.Find("Scallywag Towers estate"); if (!root) root = estate.transform;
            var bounds = new Bounds(estate.ShopWorld(new Vector3(7, 8.5f, 0)), new Vector3(52, 18, 47));
            var sources = new List<NavMeshBuildSource>();
            foreach (var c in root.GetComponentsInChildren<Collider>())
            {
                if (!c || !c.enabled || c.isTrigger || !bounds.Intersects(c.bounds)) continue;
                if (c.GetComponentInParent<Animator>() || c.GetComponentInParent<Actor>() || c.GetComponentInParent<VerticalLift>() || c.GetComponent<ShopDoor>() || c.GetComponent<SlideDoor>()) continue;
                if (c is BoxCollider b) sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = b.transform.localToWorldMatrix * Matrix4x4.Translate(b.center), size = b.size });
                else if (c is MeshCollider mc && mc.sharedMesh) sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, transform = mc.transform.localToWorldMatrix, sourceObject = mc.sharedMesh });
                else if (c is CapsuleCollider cc) sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Capsule, transform = cc.transform.localToWorldMatrix * Matrix4x4.Translate(cc.center), size = new Vector3(cc.radius * 2, cc.height, cc.radius * 2) });
            }
            if (lift)
            {   // the cabin's floor at floor 3 (the platform itself moves and is left out)
                var h = Quaternion.Euler(0, 180, 0);
                sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = Matrix4x4.TRS(lift.CabinAt(ScallywagEstate.SF - 1.2f) + Vector3.down * .05f, h, Vector3.one), size = new Vector3(2.3f, .1f, 2.8f) });
            }
            var settings = NavMesh.GetSettingsByIndex(0); settings.agentRadius = .28f; settings.agentHeight = 1.75f; settings.agentClimb = .2f; settings.agentSlope = 30;
            navData = new NavMeshData(settings.agentTypeID); nav = NavMesh.AddNavMeshData(navData);
            var op = NavMeshBuilder.UpdateNavMeshDataAsync(navData, settings, sources, bounds);
            while (!op.isDone) yield return null;
        }

        // ---------------------------------------------------------------- people
        Person Spawn(string id, Vector3 at, Quaternion facing, string role, bool walker)
        {
            var cast = CharacterCatalog.Instance; if (!cast) return null;
            if (cast.Get(id) == null || !cast.Get(id).prefab) id = CharacterCatalog.StreetCivilians[0];
            var go = cast.Spawn(id, at, facing, transform); if (!go) return null;
            go.name = role;
            var p = new Person { go = go, role = role, an = go.GetComponentInChildren<Animator>() };
            if (p.an) { p.an.SetBool("Grounded", true); p.an.SetFloat(SpeedId, 0); p.an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; p.an.Update((float)rng.NextDouble() * 3); }
            p.poser = go.AddComponent<HumanPoser>(); p.poser.seatHeight = -1;
            p.ink = go.AddComponent<Inker>();
            if (walker && nav.valid)
            {
                p.agent = go.AddComponent<NavMeshAgent>(); p.agent.radius = .28f; p.agent.height = 1.75f; p.agent.speed = 1.3f; p.agent.angularSpeed = 320; p.agent.acceleration = 6;
                p.agent.stoppingDistance = .12f; p.agent.autoBraking = true; p.agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                if (NavMesh.SamplePosition(at, out var hit, 1.5f, NavMesh.AllAreas)) p.agent.Warp(hit.position); else p.agent.enabled = false;
                ShopDoor.Walkers.Add(go.transform);
            }
            people.Add(p); return p;
        }
        void Remove(Person p)
        {
            if (p == null) return; people.Remove(p); patrons.Remove(p);
            if (p.go) { ShopDoor.Walkers.Remove(p.go.transform); if (lift && p.agent) lift.CancelJourney(p.agent); Destroy(p.go); }
        }
        // Sit at a floor point (the root goes there; the poser drops the hips onto the seat).
        void Sit(Person p, Vector3 floor, Quaternion facing, float seatHeight, float recline = 0, float knee = .42f, float foot = 0)
        {
            if (p == null || !p.go) return;
            if (p.agent && p.agent.enabled) { p.agent.ResetPath(); p.agent.enabled = false; }
            p.walking = false; p.go.transform.SetPositionAndRotation(floor, facing);
            p.poser.seatHeight = seatHeight; p.poser.recline = recline; p.poser.kneeForward = knee; p.poser.footHeight = foot;
            if (p.an) p.an.SetFloat(SpeedId, 0);
        }
        void Stand(Person p, Vector3 at)
        {
            if (p == null || !p.go) return;
            p.poser.seatHeight = -1; p.poser.recline = 0; p.ink.mode = Inker.Mode.Off;
            if (p.agent) { p.agent.enabled = true; if (NavMesh.SamplePosition(at, out var hit, 1.5f, NavMesh.AllAreas)) p.agent.Warp(hit.position); }
            else p.go.transform.position = at;
        }
        // Walk to a point; gives up after `timeout` seconds (and snaps there if nobody is looking).
        IEnumerator Walk(Person p, Vector3 to, float timeout = 45)
        {
            if (p == null || !p.go) yield break;
            if (!p.agent) { p.go.transform.position = to; yield break; }
            if (!p.agent.enabled) Stand(p, p.go.transform.position);
            if (!p.agent.isOnNavMesh) { p.go.transform.position = to; yield break; }
            if (!NavMesh.SamplePosition(to, out var hit, 1.5f, NavMesh.AllAreas)) yield break;
            p.agent.SetDestination(hit.position); p.walking = true; float t0 = Time.time;
            while (p.go && p.agent.enabled && (p.agent.pathPending || p.agent.remainingDistance > p.agent.stoppingDistance + .08f))
            {
                if (Time.time - t0 > timeout) { if (!Seen(p.go.transform.position)) p.agent.Warp(hit.position); break; }
                yield return null;
            }
            p.walking = false;
        }
        static bool Seen(Vector3 at)
        {
            var cam = Camera.main; if (!cam) return false;
            var v = cam.WorldToViewportPoint(at + Vector3.up); return v.z > 0 && v.z < 40 && v.x > -.1f && v.x < 1.1f && v.y > -.1f && v.y < 1.1f;
        }
        static Vector3 PlayerAt { get { var gb = GameBootstrap.Instance; return gb && gb.Player ? gb.Player.transform.position : Vector3.one * 1e6f; } }
        void Face(Person p, Vector3 at) { if (p != null && p.go) { var d = at - p.go.transform.position; d.y = 0; if (d.sqrMagnitude > .01f) p.go.transform.rotation = Quaternion.LookRotation(d); } }
        void Talk(Person p, bool on) { if (p != null && p.an) p.an.SetBool(TalkId, on); }

        // the scenic elevator between the lobby (stop 0) and floor 3 (stop 1)
        IEnumerator Ride(Person p, int from, int to)
        {
            if (!lift || p.agent == null) { yield return Walk(p, from == 0 ? shopDoorOut : lobbyDoor); yield break; }
            var dest = lift.WaitingAt(to);
            for (int attempt = 0; attempt < 6; attempt++)
            {
                yield return Walk(p, lift.WaitingAt(from), 60);
                float t0 = Time.time;
                while (p.go && !lift.TryJourney(p.agent, from, to))
                {
                    // the player is using the lift or standing at it: wait; if this takes too long and nobody is looking, step out of the shaft
                    if (Time.time - t0 > 30 && !Seen(p.go.transform.position) && !Seen(dest)) { p.agent.Warp(dest); yield break; }
                    yield return new WaitForSeconds(.5f);
                }
                while (p.go && lift.IsUsing(p.agent)) yield return null;
                if (!p.go) yield break;
                if ((p.go.transform.position - dest).sqrMagnitude < 4) yield break;
            }
            if (p.go && p.agent.enabled) p.agent.Warp(dest);
        }

        void Staff()
        {
            // artists at stations 1..10 and the two in the members' room; women and men; station 0 is the walk-in chair, 11 is Thai Ky's
            string[] ids = { "artist", "civ_ch26", "civ_ch17", "civ_ch37", "civ_ch38", "civ_npc2", "civ_ch42", "civ_ch41", "civ_npc3", "civ_ch13", "civ_ch23", "civ_npc4" };
            int a = 0;
            foreach (var s in stations)
            {
                if (s.index == WalkIn || s.index == ThaiKysChair) continue;
                var p = Spawn(ids[a % ids.Length], s.stool, s.artistFacing, "Tattoo artist " + (a + 1), false); a++;
                if (p == null) continue; s.artist = p;
                Sit(p, s.stool, s.artistFacing, .48f, -16, .36f);
            }
            receptionist = Spawn("civ_ch27", counterBack, Quaternion.Euler(0, -90, 0), "Shop receptionist", false);
            if (receptionist != null) receptionist.go.AddComponent<SafeIdle>();
            thaiKy = Spawn("thaiky", W(27.2f, 13f), Quaternion.Euler(0, 90, 0), "ThaiKy", true);
            // a Scallywag waiting in Operations for his meeting with Thai Ky
            guest = Spawn("bobbybeyond", W(25.3f, 18.75f), Quaternion.identity, "Scallywag in a meeting", false);
            if (guest != null) Sit(guest, W(25.3f, 18.8f), Quaternion.identity, .42f, 6);
        }

        // the chairs already busy when the shop opens, and two in the lounge
        void Regulars()
        {
            string[] vipIds = { "joshua", "bob" };
            foreach (var s in stations)
            {
                if (s.index == WalkIn) continue;
                if (s.index != ThaiKysChair && s.index != 12 && s.index != 13 && rng.NextDouble() < .25) continue;
                string id = s.vip ? vipIds[s.index - 12] : s.index == ThaiKysChair ? "coco" : Client();
                var p = Spawn(id, s.chair, s.facing, s.vip ? "Scallywag being tattooed" : "Client in the chair", true);
                if (p == null) continue;
                SeatClient(p, s); s.claimed = true;
                if (s.vip || s.index == ThaiKysChair) continue;   // these stay for the evening
                patrons.Add(p); StartCoroutine(Session(p, s, 60 + (float)rng.NextDouble() * 180));
            }
            for (int i = 0; i < 2 && i < waitSeats.Count; i++)
            {
                var p = Spawn(Client(), waitSeats[i].seat.Position(waitSeats[i].slot), waitSeats[i].seat.Heading, "Waiting client", true);
                if (p == null) continue; patrons.Add(p); StartCoroutine(Visit(p, true));
            }
        }
        string Client()
        {
            var pool = CharacterCatalog.StreetCivilians; return pool[rng.Next(pool.Length)];
        }
        // put a client in a station's chair and set the artist to work
        void SeatClient(Person p, Station s)
        {
            Sit(p, s.chair + s.facing * new Vector3(0, 0, .1f), s.facing, .6f, 30, .55f, .45f);
            p.ink.mode = Inker.Mode.Rest; p.ink.target = s.rest; p.ink.along = s.facing * Vector3.forward;
            s.client = p;
            if (s.artist != null) { s.artist.ink.mode = Inker.Mode.Work; s.artist.ink.target = s.work; s.artist.ink.along = s.facing * Vector3.forward; }
        }
        void Unseat(Station s)
        {
            if (s.artist != null) s.artist.ink.mode = Inker.Mode.Off;
            if (s.client != null) { Stand(s.client, s.aisle); s.client = null; }
            s.claimed = false;
        }

        // ---------------------------------------------------------------- clients
        IEnumerator Footfall()
        {
            yield return new WaitForSeconds(8);
            while (true)
            {
                yield return new WaitForSeconds(14 + (float)rng.NextDouble() * 18);
                // only while someone could notice: within the estate's reach, and not over a full house
                if ((PlayerAt - transform.position).sqrMagnitude > 160 * 160 || patrons.Count >= 13 || !nav.valid) continue;
                var p = Spawn(Client(), lobbyDoor, Quaternion.Euler(0, 180, 0), "Client", true);
                if (p == null || p.agent == null || !p.agent.enabled) { Remove(p); continue; }
                patrons.Add(p); Arrived++; StartCoroutine(Visit(p, false));
            }
        }
        IEnumerator Visit(Person p, bool alreadyWaiting)
        {
            if (!alreadyWaiting)
            {
                yield return Ride(p, 0, 1);
                yield return Walk(p, shopDoorOut); yield return Walk(p, shopDoorIn);
                yield return Walk(p, counterFront); Face(p, counterBack); Face(receptionist, p.go ? p.go.transform.position : counterFront);
                Talk(p, true); Talk(receptionist, true); greetWanted = p;
                yield return new WaitForSeconds(5); Talk(p, false); Talk(receptionist, false);
            }
            // a chair now, or the lounge until one frees up
            Station s = FreeStation();
            int seatSlot = -1;
            if (s == null)
            {
                seatSlot = FreeWaitSeat();
                if (seatSlot >= 0)
                {
                    var (seat, slot) = waitSeats[seatSlot];
                    if (!alreadyWaiting) yield return Walk(p, seat.EntryFor(slot));
                    var c = seat.Position(slot); var floor = c - Vector3.up * (c.y - estate.ShopWorld(new Vector3(0, ScallywagEstate.SF, 0)).y);
                    Sit(p, floor, seat.Heading, c.y - floor.y - .08f, 8);
                    waitingIn[seatSlot] = p;
                }
                while ((s = FreeStation()) == null) yield return new WaitForSeconds(2);
                if (seatSlot >= 0) { waitingIn.Remove(seatSlot); var (seat, slot) = waitSeats[seatSlot]; Stand(p, seat.ExitFor(slot)); }
            }
            s.claimed = true;
            yield return Walk(p, s.aisle);
            if (!p.go) { s.claimed = false; yield break; }
            SeatClient(p, s);
            yield return Session(p, s, 150 + (float)rng.NextDouble() * 120);
        }
        readonly Dictionary<int, Person> waitingIn = new();
        Station FreeStation()
        {
            Station best = null;
            foreach (var s in stations) if (!s.vip && s.index != WalkIn && s.index != ThaiKysChair && !s.claimed && s.artist != null && (best == null || rng.NextDouble() < .5)) best = s;
            return best;
        }
        int FreeWaitSeat()
        {
            for (int i = 0; i < waitSeats.Count; i++) if (!waitingIn.ContainsKey(i) && !waitSeats[i].seat.Occupant(waitSeats[i].slot)) return i;
            return -1;
        }
        // the work itself, then pay and go
        IEnumerator Session(Person p, Station s, float seconds)
        {
            float t0 = Time.time;
            while (Time.time - t0 < seconds && p.go) yield return null;
            Unseat(s); Served++;
            if (!p.go) yield break;
            yield return Walk(p, counterFront); Face(p, counterBack); Talk(p, true); Talk(receptionist, true);
            yield return new WaitForSeconds(3); Talk(p, false); Talk(receptionist, false);
            yield return Walk(p, shopDoorIn); yield return Walk(p, shopDoorOut);
            yield return Ride(p, 1, 0);
            yield return Walk(p, lobbyDoor, 60);
            Remove(p);
        }

        // ---------------------------------------------------------------- Thai Ky
        Person greetWanted; bool playerWaiting; float playerAwaySince = -100; bool playerInside;
        IEnumerator ThaiKyDay()
        {
            if (thaiKy == null) yield break;
            int round = 0;
            while (true)
            {
                if (playerWaiting) { yield return PlayerSession(); continue; }
                switch (round++ % 4)
                {
                    case 0: case 2: yield return TkTattoo(60 + (float)rng.NextDouble() * 40); break;
                    case 1: yield return TkSupervise(); yield return TkReview(30); break;
                    case 3: yield return TkSupervise(); yield return TkMeeting(40); break;
                }
            }
        }
        bool Interrupt => playerWaiting;
        IEnumerator Hold(float seconds) { float t0 = Time.time; while (Time.time - t0 < seconds && !Interrupt) yield return null; }
        IEnumerator TkTattoo(float seconds)
        {
            var s = stations[ThaiKysChair]; TkState = "tattooing";
            yield return Walk(thaiKy, s.stool + s.artistFacing * Vector3.back * .6f);
            Sit(thaiKy, s.stool, s.artistFacing, .48f, -16, .36f);
            if (s.client != null) { thaiKy.ink.mode = Inker.Mode.Work; thaiKy.ink.target = s.work; thaiKy.ink.along = s.facing * Vector3.forward; }
            yield return Hold(seconds);
            Stand(thaiKy, s.stool + s.artistFacing * Vector3.back * .7f);
        }
        IEnumerator TkSupervise()
        {
            TkState = "supervising";
            var order = new List<Station>(); foreach (var s in stations) if (!s.vip && s.artist != null) order.Add(s);
            for (int i = 0; i < 4 && order.Count > 0 && !Interrupt; i++)
            {
                if (greetWanted != null) { yield return TkGreet(); continue; }
                var s = order[rng.Next(order.Count)];
                yield return Walk(thaiKy, s.aisle + (s.stool - s.chair).normalized * .5f);
                Face(thaiKy, s.work); Talk(thaiKy, true); Talk(s.artist, rng.NextDouble() < .6);
                yield return Hold(5 + (float)rng.NextDouble() * 4);
                Talk(thaiKy, false); Talk(s.artist, false);
            }
            if (greetWanted != null) yield return TkGreet();
        }
        IEnumerator TkGreet()
        {
            var who = greetWanted; greetWanted = null; if (who == null || !who.go) yield break;
            TkState = "greeting";
            yield return Walk(thaiKy, greetSpot, 20); Face(thaiKy, who.go.transform.position); Talk(thaiKy, true);
            yield return Hold(4); Talk(thaiKy, false);
        }
        IEnumerator TkReview(float seconds)
        {
            TkState = "reviewing the books";
            yield return Walk(thaiKy, W(26.9f, 21.3f));
            Sit(thaiKy, deskChair, deskFacing, .5f, 4, .4f);
            thaiKy.ink.mode = Inker.Mode.Type; thaiKy.ink.target = deskWork;
            yield return Hold(seconds);
            Stand(thaiKy, W(26.9f, 21.4f));
        }
        IEnumerator TkMeeting(float seconds)
        {
            TkState = "in a meeting";
            yield return Walk(thaiKy, W(26.9f, 21.3f));
            Sit(thaiKy, deskChair, deskFacing, .5f, 10, .42f);
            Talk(thaiKy, true); Talk(guest, true);
            yield return Hold(seconds);
            Talk(thaiKy, false); Talk(guest, false);
            Stand(thaiKy, W(26.9f, 21.4f));
        }

        // ---------------------------------------------------------------- the player
        int booked = -1; bool picking; int pick; string ownPrompt; float sessionStart = -1; const float SessionLength = 18;
        internal static string InkKey(string character) => "sn.tattoo." + character;
        internal static int PlayerInk { get { var gb = GameBootstrap.Instance; return gb ? PlayerPrefs.GetInt(InkKey(gb.CharacterId), -1) : -1; } }

        IEnumerator PlayerSession()
        {
            var s = stations[WalkIn]; TkState = "tattooing the player";
            yield return Walk(thaiKy, s.stool + s.artistFacing * Vector3.back * .6f, 25);
            if (!PlayerInChair(s)) { playerWaiting = false; yield break; }
            Sit(thaiKy, s.stool, s.artistFacing, .48f, -16, .36f);
            thaiKy.ink.mode = Inker.Mode.Work; thaiKy.ink.target = PlayerForearm(s); thaiKy.ink.along = s.facing * Vector3.forward;
            sessionStart = Time.time;
            while (PlayerInChair(s) && Time.time - sessionStart < SessionLength)
            {
                thaiKy.ink.target = PlayerForearm(s);
                GameState.ShowBanner($"Thai Ky is tattooing: {ScallywagEstate.FlashNames[booked]} · {Mathf.RoundToInt((Time.time - sessionStart) / SessionLength * 100)}%", .3f);
                yield return null;
            }
            bool done = Time.time - sessionStart >= SessionLength; sessionStart = -1;
            if (done)
            {
                var gb = GameBootstrap.Instance; PlayerPrefs.SetInt(InkKey(gb.CharacterId), booked); PlayerPrefs.Save();
                GameState.ShowBanner($"Fresh ink: {ScallywagEstate.FlashNames[booked]} · left forearm", 5);
                booked = -1; ApplyPlayerInk();
            }
            else GameState.ShowBanner("Thai Ky: \"Sit still next time. We'll finish it when you're ready.\"", 4);
            playerWaiting = false;
            Stand(thaiKy, s.stool + s.artistFacing * Vector3.back * .7f);
        }
        static bool PlayerInChair(Station s) { var gb = GameBootstrap.Instance; return gb && gb.Player && s.seat && s.seat.Occupant(0) == gb.Player.transform; }
        static Vector3 PlayerForearm(Station s)
        {
            var gb = GameBootstrap.Instance; var an = gb && gb.Player ? gb.Player.animator : null;
            var a = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightLowerArm) : null; var b = an && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightHand) : null;
            return a && b ? Vector3.Lerp(a.position, b.position, .5f) + Vector3.up * .04f : s.work;
        }

        void Update()
        {
            foreach (var p in people) if (p.walking && p.an && p.agent && p.agent.enabled) p.an.SetFloat(SpeedId, p.agent.velocity.magnitude, .1f, Time.deltaTime);
            if (ownPrompt != null && GameState.Prompt == ownPrompt) GameState.Prompt = ""; ownPrompt = null;
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player || stations.Count == 0) return;
            var pc = gb.Player; var at = pc.transform.position;
            if (picking) { Picker(pc); return; }
            // greeting the player on the way in
            bool inside = ScallywagEstate.InShop(at) && (at - shopDoorIn).sqrMagnitude < 40 && (at - estate.ShopWorld(new Vector3(20.2f, 0, 0))).x > 0;
            if (inside && !playerInside && Time.time - playerAwaySince > 45)
                GameState.ShowBanner(TkState == "tattooing" ? "Thai Ky (from his chair): \"Be right with you. Have a look at the flash.\"" : "Thai Ky: \"Welcome to Scallywag Tattoo Co. Pick your flash at the counter.\"", 4);
            if (inside != playerInside) { if (!inside) playerAwaySince = Time.time; playerInside = inside; if (inside && TkState == "supervising" && greetWanted == null) greetWanted = new Person { go = pc.gameObject }; }
            if (!ScallywagEstate.InShop(at)) return;
            // the walk-in chair: book first, then Thai Ky comes over
            var w = stations[WalkIn];
            if (PlayerInChair(w) && !playerWaiting)
            {
                if (booked >= 0) { playerWaiting = true; GameState.ShowBanner("Thai Ky: \"Good choice. Give me a second.\"", 3); }
                else if (Time.frameCount % 240 == 0) GameState.ShowBanner("Thai Ky: \"Pick a design at the counter first.\"", 3);
            }
            if (pc.InputLocked || pc.Frozen || !string.IsNullOrEmpty(GameState.Prompt) || SeatInteraction.IsSeated(pc)) return;
            if ((at - counterFront).sqrMagnitude < 1.6f * 1.6f)
            {
                Prompt(booked >= 0 ? $"E / Y · Change your design ({ScallywagEstate.FlashNames[booked]})" : "E / Y · Browse the flash · get tattooed");
                if (GameInput.Interact.WasPressedThisFrame()) { picking = true; pick = Mathf.Max(0, booked); pc.InputLocked = true; Sfx.Ui(700); }
                return;
            }
            if (thaiKy != null && thaiKy.go && (at - thaiKy.go.transform.position).sqrMagnitude < 2.2f * 2.2f)
            {
                Prompt("E / Y · Talk to Thai Ky");
                if (GameInput.Interact.WasPressedThisFrame()) GameState.ShowBanner("Thai Ky: \"" + Line() + "\"", 4.5f);
            }
        }
        void Prompt(string text) { ownPrompt = text; GameState.Prompt = text; }
        string Line()
        {
            int ink = PlayerInk;
            if (booked >= 0) return $"{ScallywagEstate.FlashNames[booked]}. Take the chair by the window and I'll do it myself.";
            if (TkState == "in a meeting") return "Give me a minute with my guest. Family business.";
            if (TkState == "reviewing the books") return "Twelve chairs, every one booked tonight. That's how you run a shop.";
            if (ink >= 0) return $"How's the {ScallywagEstate.FlashNames[ink].ToLower()} healing? Keep it out of the sun.";
            string[] lines = { "Every Scallywag in this city wears my work.", "Flash is on the walls. Pick one at the counter.", "No drama in my shop. Ink only." };
            return lines[(int)(Time.time / 5) % lines.Length];
        }
        void Picker(PlayerController pc)
        {
            var k = Keyboard.current; var g = Gamepad.current;
            bool left = k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) || g != null && g.dpad.left.wasPressedThisFrame;
            bool right = k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) || g != null && g.dpad.right.wasPressedThisFrame;
            bool up = k != null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) || g != null && g.dpad.up.wasPressedThisFrame;
            bool down = k != null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) || g != null && g.dpad.down.wasPressedThisFrame;
            bool ok = k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) || g != null && g.buttonSouth.wasPressedThisFrame;
            bool back = k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) || g != null && g.buttonEast.wasPressedThisFrame;
            if (left) pick = (pick + 11) % 12; if (right) pick = (pick + 1) % 12; if (up) pick = (pick + 8) % 12; if (down) pick = (pick + 4) % 12;
            if (ok) { Book(pick); picking = false; pc.InputLocked = false; }
            else if (back) { picking = false; pc.InputLocked = false; }
        }
        internal string Book(int design)
        {
            design = Mathf.Clamp(design, 0, 11);
            bool member = PlayerIsMember, first = PlayerInk < 0; const int price = 150;
            if (!member && !first && GameState.Cash < price) { GameState.ShowBanner($"Thai Ky: \"{ScallywagEstate.FlashNames[design]} is ${price}. Come back with the money.\"", 4); return "no cash"; }
            if (!member && !first) GameState.Cash -= price;
            booked = design; Sfx.Ui(900);
            GameState.ShowBanner($"Booked: {ScallywagEstate.FlashNames[design]}{(member ? " · on the house for Scallywags" : first ? " · first one's on the house" : $" · ${price}")} · take the chair by the window", 5);
            return "booked " + ScallywagEstate.FlashNames[design];
        }
        void OnGUI()
        {
            if (!picking) return;
            var atlas = ScallywagEstate.FlashAtlas; float s = Mathf.Min(Screen.width / 5.2f, Screen.height / 4.2f), x0 = (Screen.width - s * 4) / 2, y0 = (Screen.height - s * 3) / 2 + 20;
            GUI.color = new Color(0, 0, 0, .85f); GUI.DrawTexture(new Rect(x0 - 24, y0 - 70, s * 4 + 48, s * 3 + 110), Texture2D.whiteTexture); GUI.color = Color.white;
            var title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; title.normal.textColor = new Color(1f, .3f, .25f);
            var logo = ScallywagEstate.LogoTex;
            if (logo) GUI.DrawTexture(new Rect(x0 + s * 2 - 45, y0 - 66, 90, 60), logo, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(x0, y0 - 64, s * 2 - 55, 40), "SCALLYWAG TATTOO CO.", title);
            GUI.Label(new Rect(x0 + s * 2 + 55, y0 - 64, s * 2 - 55, 40), "FLASH", title);
            for (int i = 0; i < 12; i++)
            {
                int c = i % 4, r = i / 4; var rect = new Rect(x0 + c * s + 6, y0 + r * s + 6, s - 12, s - 12);
                if (i == pick) { GUI.color = new Color(1f, .25f, .2f); GUI.DrawTexture(new Rect(rect.x - 4, rect.y - 4, rect.width + 8, rect.height + 8), Texture2D.whiteTexture); GUI.color = Color.white; }
                GUI.color = new Color(.12f, .1f, .09f); GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = Color.white;
                if (atlas) GUI.DrawTextureWithTexCoords(rect, atlas, new Rect(c * .25f, 1 - (r + 1) / 3f, .25f, 1 / 3f));
            }
            var foot = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter }; foot.normal.textColor = Color.white;
            GUI.Label(new Rect(x0, y0 + s * 3 + 4, s * 4, 30), $"{ScallywagEstate.FlashNames[pick]}   ·   arrows to choose · Enter to book · Esc to leave", foot);
        }

        // the player's tattoo: a decal on the outside of the left forearm, following the bone
        internal void ApplyPlayerInk()
        {
            var gb = GameBootstrap.Instance; if (!gb || !gb.Player) return;
            var ink = gb.Player.GetComponent<ForearmInk>() ?? gb.Player.gameObject.AddComponent<ForearmInk>();
            ink.Set(PlayerInk);
        }

        internal string InkReport()
        {
            var gb = GameBootstrap.Instance; var fi = gb && gb.Player ? gb.Player.GetComponent<ForearmInk>() : null; return fi ? fi.Report() : "no ink component";
        }
        internal string Report()
        {
            int busy = 0; foreach (var s in stations) if (s.client != null) busy++;
            int waiting = waitingIn.Count;
            return $"{State} · {stations.Count} stations, {busy} in chairs, {waiting} waiting, {patrons.Count} clients, {people.Count} people · arrived {Arrived} served {Served} · Thai Ky {TkState}{(thaiKy != null && thaiKy.go ? " at " + (thaiKy.go.transform.position - estate.ShopWorld(Vector3.zero)).ToString("F1") : "")} · booked {booked} ink {PlayerInk} · nav {nav.valid}";
        }
        internal string Teleport(int station)
        {   // for testing: the player to a station's aisle point
            var gb = GameBootstrap.Instance; if (!gb || station < 0 || station >= stations.Count) return "no";
            gb.Player.Teleport(stations[station].aisle + Vector3.up * .1f, Quaternion.LookRotation(stations[station].chair - stations[station].aisle).eulerAngles.y); return "ok";
        }
        internal string SitPlayer(int station)
        {   // for testing: put the player straight into a station's chair
            var gb = GameBootstrap.Instance; if (!gb || station < 0 || station >= stations.Count || !stations[station].seat) return "no";
            gb.Player.Teleport(stations[station].seat.Entry + Vector3.up * .1f, 0); return "at the chair: use SitNearest";
        }
    }

    // Arm work after the animation and the seated pose: an artist's needle hand and stretching hand on the client's forearm,
    // a client's arm laid along the armrest, hands at a keyboard.
    [DefaultExecutionOrder(150)]
    internal sealed class Inker : MonoBehaviour
    {
        internal enum Mode { Off, Work, Rest, Type }
        internal Mode mode; internal Vector3 target, along = Vector3.forward;
        Animator an; Transform rU, rL, rH, lU, lL, lH; float seed;
        void Start()
        {
            an = GetComponentInChildren<Animator>(); if (!an || !an.isHuman) { enabled = false; return; }
            rU = an.GetBoneTransform(HumanBodyBones.RightUpperArm); rL = an.GetBoneTransform(HumanBodyBones.RightLowerArm); rH = an.GetBoneTransform(HumanBodyBones.RightHand);
            lU = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); lL = an.GetBoneTransform(HumanBodyBones.LeftLowerArm); lH = an.GetBoneTransform(HumanBodyBones.LeftHand);
            seed = Random.value * 50;
        }
        void LateUpdate()
        {
            if (mode == Mode.Off || !rH) return;
            float t = Time.time + seed; var right = transform.right; var fwd = transform.forward; var up = Vector3.up;
            switch (mode)
            {
                case Mode.Work:
                {
                    // short strokes along the line, the machine's buzz, and every so often a dip back to the ink caps
                    float stroke = Mathf.Sin(t * .9f) * .035f, dip = Mathf.Clamp01(Mathf.Sin(t * .37f) * 6 - 5.4f);
                    var tip = target + along * stroke + new Vector3(Mathf.Sin(t * 41) * .002f, Mathf.Abs(Mathf.Sin(t * 53)) * .004f, Mathf.Cos(t * 37) * .002f);
                    var wrist = tip + up * .07f - fwd * .07f + (up * .16f + right * .18f) * dip;
                    Solve(rU, rL, rH, wrist, right * .6f - up);
                    Solve(lU, lL, lH, target - along * .1f + up * .06f - fwd * .05f, -right * .6f - up);
                    break;
                }
                case Mode.Rest:
                    Solve(rU, rL, rH, target, right * .4f - up * .3f - fwd * .4f);
                    break;
                case Mode.Type:
                {
                    float a = Mathf.Sin(t * 7) * .01f, b = Mathf.Sin(t * 6.3f + 1) * .01f;
                    Solve(rU, rL, rH, target + right * .16f + up * (.04f + Mathf.Abs(a)), right * .6f - up);
                    Solve(lU, lL, lH, target - right * .16f + up * (.04f + Mathf.Abs(b)), -right * .6f - up);
                    break;
                }
            }
        }
        static void Solve(Transform root, Transform mid, Transform end, Vector3 target, Vector3 hint)
        {
            if (!root || !mid || !end) return;
            float a = Vector3.Distance(root.position, mid.position), b = Vector3.Distance(mid.position, end.position);
            var toT = target - root.position; float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(a - b) + 1e-4f, a + b - 1e-4f);
            if (toT.sqrMagnitude < 1e-6f) return; var axis = toT.normalized;
            var bend = Vector3.ProjectOnPlane(hint, axis); if (bend.sqrMagnitude < 1e-4f) return; bend.Normalize();
            float along = (a * a + d * d - b * b) / (2 * d), lift = Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            var knee = root.position + axis * along + bend * lift;
            root.rotation = Quaternion.FromToRotation(mid.position - root.position, knee - root.position) * root.rotation;
            mid.rotation = Quaternion.FromToRotation(end.position - mid.position, root.position + axis * d - mid.position) * mid.rotation;
        }
    }

    // The player's tattoo: an HDRP decal on the outside of the left forearm, re-placed each frame from the bones.
    [DefaultExecutionOrder(160)]
    internal sealed class ForearmInk : MonoBehaviour
    {
        DecalProjector projector; Transform elbow, wrist; Animator an; int design = -1; static Material decal;
        internal void Set(int index)
        {
            design = index;
            if (index < 0) { if (projector) projector.gameObject.SetActive(false); return; }
            an = GetComponentInChildren<Animator>(); if (!an || !an.isHuman) return;
            elbow = an.GetBoneTransform(HumanBodyBones.LeftLowerArm); wrist = an.GetBoneTransform(HumanBodyBones.LeftHand); if (!elbow || !wrist) return;
            if (!decal)
            {
                var sh = Shader.Find("HDRP/Decal"); var atlas = ScallywagEstate.FlashAtlas; if (!sh || !atlas) return;
                decal = new Material(sh) { name = "Player tattoo" }; decal.SetTexture("_BaseColorMap", atlas); decal.SetColor("_BaseColor", new Color(.85f, .85f, .85f, 1));
                decal.SetFloat("_AffectAlbedo", 1); decal.SetFloat("_AffectNormal", 0); decal.SetFloat("_DecalBlend", 1);
                try { HDMaterial.ValidateMaterial(decal); } catch { }
            }
            if (!projector)
            {
                var g = new GameObject("Tattoo decal"); g.transform.SetParent(transform, false);
                projector = g.AddComponent<DecalProjector>(); projector.material = decal; projector.drawDistance = 40; projector.fadeFactor = 1;
            }
            projector.gameObject.SetActive(true);
            int c = index % 4, r = index / 4;
            projector.uvScale = new Vector2(.25f, 1 / 3f); projector.uvBias = new Vector2(c * .25f, 1 - (r + 1) / 3f);
        }
        internal string Report() => projector ? $"design {design} active {projector.isActiveAndEnabled} mat {(projector.material ? projector.material.shader.name : "none")} at {projector.transform.position:F2} size {projector.size:F2} pivot {projector.pivot:F2} elbow {(elbow ? elbow.position.ToString("F2") : "-")}" : $"design {design} no projector (decal {(decal ? "ok" : "missing")})";
        void LateUpdate()
        {
            if (design < 0 || !projector || !elbow || !wrist) return;
            var axis = wrist.position - elbow.position; float len = axis.magnitude; if (len < .05f) return; axis /= len;
            // the outside of the forearm: away from the body's centre line
            var hips = an.GetBoneTransform(HumanBodyBones.Hips); var mid = Vector3.Lerp(elbow.position, wrist.position, .45f);
            var outward = Vector3.ProjectOnPlane(mid - (hips ? hips.position + Vector3.up * .3f : transform.position + Vector3.up), axis);
            if (outward.sqrMagnitude < 1e-4f) outward = -transform.right; outward.Normalize();
            float size = Mathf.Clamp(len * .55f, .09f, .16f);
            projector.size = new Vector3(size, size, .14f); projector.pivot = new Vector3(0, 0, .07f);   // the box runs from just off the skin to the bone
            projector.transform.SetPositionAndRotation(mid + outward * .07f, Quaternion.LookRotation(-outward, axis));
        }
    }
}

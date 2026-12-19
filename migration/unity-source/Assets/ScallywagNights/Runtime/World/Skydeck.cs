// The Scallywag Skydeck, fully equipped (layout from the original TOWER data): lighting for the bar, pool,
// lounge and dance floor; the crew at their spots (Bully holding court, ThaiKy, Scallywag members talking in
// pairs, dancers on the floor); the neon helicopter on the helipad; an elevator between the lobby door and
// the deck (G); and music: the club mixes shuffled (see LoadMusic).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    public class Skydeck : MonoBehaviour
    {
        public static Skydeck Instance { get; private set; }
        Landmarks lm; SkydeckData d; readonly List<Light> disco = new List<Light>(); AudioSource music;
        int residents;
        public int Residents { get => SkydeckVenue.Instance ? SkydeckVenue.Instance.Residents : residents; private set => residents = value; }
        Vector3 lobby, lift;
        public Vector3 LobbyDoor => lobby; public static bool TestRide;   // test hook: one press of G at the elevator   // street-level elevator door (missions point here when the target is up on the deck)

        void Awake() { Instance = this; }

        public void Build(Landmarks landmarks)
        {
            lm = landmarks; d = WorldData.Load().skydeck; if (d == null || d.spots == null) return;
            float Y = d.deck;
            Vector3 P(float x, float z, float up = 0) => lm.TowerLocal(x, Y + up, z);
            var venue = SkydeckVenue.Instance;
            if (venue)
            {   // the rebuilt Skydeck brings its own lights and people; the helicopter, the lift and the music stay here
                Helicopter();
                lobby = lm.TowerLocal(d.lobbyDoor[0] - 2.2f, 0.3f, d.lobbyDoor[1]); lift = venue.LiftSpot + Vector3.up * .4f;
                StartCoroutine(LoadMusic(venue.MusicSpot));
                return;
            }
            // ---- lighting ----
            Lamp(P(d.bar[0] + 1.5f, d.bar[1], 3.2f), new Color(1f, 0.84f, 0.67f), 12, 1050);
            Lamp(P(d.bar[0] + 1.5f, d.bar[1] - 5, 3.0f), new Color(1f, 0.62f, 0.74f), 10, 280); Lamp(P(d.bar[0] + 1.5f, d.bar[1] + 5, 3.0f), new Color(0.50f, 0.81f, 1f), 10, 330);
            float px = (d.pool[0] + d.pool[1]) / 2;
            var art = WorldAssets.Instance;
            for (int i = -1; i <= 1; i++)
            {
                var position = P(px + i * 5f, d.pool[3] + .18f, .045f);
                Lamp(position + Vector3.up * .40f, new Color(.52f, .88f, 1f), 6f, 210);
                if (art && art.cube)
                {
                    var strip = new GameObject("Recessed pool light");
                    strip.transform.SetParent(transform, false);
                    strip.transform.position = position;
                    strip.transform.localScale = new Vector3(.88f, .06f, .085f);
                    strip.AddComponent<MeshFilter>().sharedMesh = art.cube;
                    var renderer = strip.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = art.neonCyan;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            var barKey = Lamp(P(d.bar[0] + 4.6f, d.bar[1] + 1f, 4.8f),
                new Color(1f, .88f, .75f), 12, 1300, true);
            barKey.shadows = LightShadows.Soft;
            for (int i = 0; i + 2 < d.lounge.Length; i += 6) Lamp(P(d.lounge[i], d.lounge[i + 1], 2.6f), new Color(1f, 0.87f, 0.72f), 5.2f, 125);
            float dx = (d.dance[0] + d.dance[1]) / 2, dz = (d.dance[2] + d.dance[3]) / 2;
            for (int i = 0; i < 4; i++) { var l = Lamp(P(dx + (i % 2 == 0 ? -4 : 4), dz + (i < 2 ? -2 : 2), 4.2f), Color.magenta, 11, 850, true); disco.Add(l); }
            Lamp(P(d.helipad[0], d.helipad[2], 3.5f), new Color(1f, 0.48f, 0.36f), 13, 650);
            // ---- the crew ----
            var cast = CharacterCatalog.Instance; var rnd = new System.Random(110);
            var centre = P(d.centre[0], d.centre[1]);
            void Person(string id, Vector3 at, Vector3 lookAt, bool talk)
            {
                if (cast == null) return; var dir = lookAt - at; dir.y = 0;
                var go = cast.Spawn(id, at, Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir : Vector3.forward), transform); if (go == null) return;
                var an = go.GetComponentInChildren<Animator>(); if (an) { an.SetBool("Talk", talk); an.SetBool("Grounded", true); an.Update(Random.value * 3); }
                var col = go.AddComponent<CapsuleCollider>(); col.height = 1.8f; col.radius = 0.3f; col.center = new Vector3(0, 0.9f, 0);
                var entry = cast.Get(id); var a = go.AddComponent<Actor>(); a.Setup(id, entry != null ? entry.faction : Factions.Scallywags, 100); a.invincible = true;   // the Skydeck is protected ground
                Residents++;
            }
            Person("bully", P(d.bar[0] + 3.2f, d.bar[1] + 2.2f), centre, false);
            Person("papo", P(d.bar[0] + 4.6f, d.bar[1] + 2.8f), P(d.bar[0] + 3.2f, d.bar[1] + 2.2f), true);   // Bully and Papo hold court together
            Person("thaiky", P(d.tattooDoor[0] + 2.2f, d.tattooDoor[1]), centre, false);
            // Company by the pool (Bully, born Omar, holds court at the bar with Papo).
            { var om = P(d.pool[1] + 2.4f, (d.pool[2] + d.pool[3]) / 2);
              Person("twerker", om + new Vector3(1.1f, 0, 0.9f), om, true); Person("twerker", om + new Vector3(-1.0f, 0, 1.1f), om + new Vector3(1.1f, 0, 0.9f), true); }
            // Pairs of Scallywags in conversation at the original deck spots.
            var used = new HashSet<int>(); int placed = 0, nSpots = d.spots.Length / 2;
            for (int k = 0; k < 400 && placed < 8; k++)
            {
                int i = rnd.Next(nSpots); if (used.Contains(i)) continue; float sx = d.spots[i * 2], sz = d.spots[i * 2 + 1];
                if (sx > d.pool[0] - 1 && sx < d.pool[1] + 1 && sz > d.pool[2] - 1 && sz < d.pool[3] + 1) continue;        // not in the pool
                if (sx > d.dance[0] - 1 && sx < d.dance[1] + 1 && sz > d.dance[2] - 1 && sz < d.dance[3] + 1) continue;    // dancers go there
                used.Add(i); var a = P(sx, sz); var b = a + Quaternion.Euler(0, rnd.Next(360), 0) * Vector3.forward * 1.1f;
                Person("scallywag", a, b, true); Person(placed % 2 == 0 ? "scallywag" : "twerker", b, a, placed % 3 != 0); placed++;
            }
            for (int i = 0; i < 3; i++) Person(i == 1 ? "twerker" : "scallywag", P(dx - 3 + i * 3, dz + (i % 2) * 1.5f), P(dx, dz - 6), true);
            Helicopter();
            lobby = lm.TowerLocal(d.lobbyDoor[0] - 2.2f, 0.3f, d.lobbyDoor[1]); lift = P(d.elevator[0] + 1.5f, d.elevator[1], 0.4f);
            StartCoroutine(LoadMusic(P(dx, dz, 3)));
        }

        // ---- helicopter on the pad ----
        void Helicopter()
        {
            var wa = WorldAssets.Instance;
            if (wa && wa.helicopter)
            {
                var h = Instantiate(wa.helicopter, transform); h.name = "Scallywag Helicopter"; var b = Bounds(h);
                float len = Mathf.Max(b.size.x, b.size.z); if (len > 0.01f && (len < 6 || len > 20)) { h.transform.localScale *= 12f / len; b = Bounds(h); }
                var pad = lm.TowerLocal(d.helipad[0], d.helipad[1], d.helipad[2]);
                h.transform.position += new Vector3(pad.x - b.center.x, pad.y - b.min.y, pad.z - b.center.z);
                var bc = h.AddComponent<BoxCollider>(); bc.center = h.transform.InverseTransformPoint(Bounds(h).center); var sz = Bounds(h).size; var ls = h.transform.lossyScale; bc.size = new Vector3(sz.x / ls.x, sz.y / ls.y, sz.z / ls.z);
            }
        }

        static Bounds Bounds(GameObject g) { var b = new Bounds(g.transform.position, Vector3.zero); bool any = false; foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } return b; }

        Light Lamp(Vector3 at, Color c, float range, float lumen, bool spotDown = false)
        {
            var go = new GameObject("Deck Light"); go.transform.SetParent(transform, false); go.transform.position = at;
            var l = go.AddComponent<Light>(); l.type = spotDown ? LightType.Spot : LightType.Point; if (spotDown) { l.spotAngle = 70; go.transform.rotation = Quaternion.Euler(90, 0, 0); }
            l.color = c; l.range = range; l.lightUnit = UnityEngine.Rendering.LightUnit.Lumen; l.intensity = lumen; l.shadows = LightShadows.None; go.AddComponent<HDAdditionalLightData>(); return l;
        }

        // Skydeck music: every club mix (StreamingAssets/Music/Clubs/*/), plus anything in Music/Skydeck/ and the old
        // Music/skydeck.mp3, shuffled and played back to back. Each track streams from disk when its turn comes.
        internal static List<string> PlaylistFiles()
        {
            var root=Path.Combine(Application.streamingAssetsPath,"Music");var files=new List<string>();
            var legacy=Path.Combine(root,"skydeck.mp3");if(File.Exists(legacy))files.Add(legacy);
            foreach(var sub in new[]{"Skydeck","Clubs"})
            {var dir=Path.Combine(root,sub);if(Directory.Exists(dir))files.AddRange(Directory.GetFiles(dir,"*.mp3",SearchOption.AllDirectories));}
            return files;
        }
        IEnumerator LoadMusic(Vector3 at)
        {
            var files = PlaylistFiles();
            if (files.Count == 0) yield break;
            var go = new GameObject("Skydeck Music"); go.transform.SetParent(transform, false); go.transform.position = at;
            music = go.AddComponent<AudioSource>(); music.spatialBlend = 1; music.rolloffMode = AudioRolloffMode.Linear; music.minDistance = 8; music.maxDistance = 70; music.dopplerLevel = 0;
            var order = new List<string>(); int last = -1;
            while (this)
            {
                if (order.Count == 0) { order.AddRange(files); for (int i = order.Count - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (order[i], order[k]) = (order[k], order[i]); } if (order.Count > 1 && files.IndexOf(order[0]) == last) order.Reverse(); }
                var f = order[0]; order.RemoveAt(0); last = files.IndexOf(f); NowPlaying = Path.GetFileNameWithoutExtension(f);
                using (var req = UnityWebRequestMultimedia.GetAudioClip("file://" + f, AudioType.MPEG))
                {
                    ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = true; yield return req.SendWebRequest();
                    if (req.result != UnityWebRequest.Result.Success) { yield return new WaitForSeconds(1); continue; }
                    var old = music.clip; music.clip = DownloadHandlerAudioClip.GetContent(req); music.loop = false; music.volume = (SkydeckDestinations.InOffice(GameBootstrap.Instance && GameBootstrap.Instance.Player ? GameBootstrap.Instance.Player.transform.position : Vector3.zero) ? 0 : 0.8f) * GameState.Volume; music.Play();
                    if (old) Destroy(old);
                }
                while (this && music && (music.isPlaying || AudioListener.pause)) { music.volume = (SkydeckDestinations.InOffice(GameBootstrap.Instance && GameBootstrap.Instance.Player ? GameBootstrap.Instance.Player.transform.position : Vector3.zero) ? 0 : 0.8f) * GameState.Volume; yield return new WaitForSeconds(0.5f); }
            }
        }
        public static string NowPlaying { get; private set; }
        internal AudioSource Music => music;

        public bool OnDeck(Vector3 p) => SkydeckVenue.Instance ? SkydeckVenue.Instance.OnDeck(p) : lm != null && d != null && Mathf.Abs(p.y - lm.SkydeckCentre.y) < 6 && (p - lm.SkydeckCentre).sqrMagnitude < 45 * 45;

        void Update()
        {
            if (d == null) return; float t = Time.time;
            for (int i = 0; i < disco.Count; i++) disco[i].color = Color.HSVToRGB(Mathf.Repeat(t * 0.22f + i * 0.25f, 1), 0.9f, 1);
            var gb = GameBootstrap.Instance; if (gb == null || gb.Player == null) return; var pc = gb.Player; var p = pc.transform.position;
            bool atLobby = (p - lobby).sqrMagnitude < 4.5f * 4.5f, atLift = (p - lift).sqrMagnitude < 3.5f * 3.5f;
            var want = pc.InputLocked ? null : atLobby ? "G · Elevator to the Skydeck" : atLift ? "G · Elevator to the lobby" : null;
            if (want != null) GameState.Prompt = want; else if (GameState.Prompt.StartsWith("G · Elevator")) GameState.Prompt = "";   // only clear our own prompt
            if ((atLobby || atLift) && !pc.InputLocked && (TestRide || Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame))
            {
                TestRide = false; pc.Teleport(atLobby ? lift : lobby, pc.Yaw); Sfx.Ui(1040); GameState.ShowBanner(atLobby ? "SKYDECK" : "Scallywag Tower lobby", 2.5f);
            }
        }
    }
}

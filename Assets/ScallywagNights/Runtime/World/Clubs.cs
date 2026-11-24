// Nightclubs (§17): every nightclub business becomes a full venue, dance floor with beat-synced light tiles,
// DJ booth on a riser with speaker stacks, a bar with bartender and bottles, lounge seating, moving lights,
// security at the door, a dancing crowd, and music. Each district has its own look (territory colours):
// Brickell gold, Downtown purple, Overtown green, Edgewater red, Little Havana orange. The Port never has one.
// Music: every .mp3 in StreamingAssets/Music/Clubs/<club-id>/ plays as that club's playlist, in name order;
// a club without files plays a generated house loop at its own tempo and key.
// The DJ (Sofia Moretti) plays at Club Space; other clubs have resident DJs.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Characters;

namespace ScallywagNights.World
{
    public class ClubVenue : MonoBehaviour
    {
        public StoreData data; public float bpm = 124; public string slug;
        public static readonly List<ClubVenue> All = new List<ClubVenue>();
        public Vector3 DanceFloorCentre => transform.TransformPoint(floorCentre);
        public Bounds DanceFloorLocal => new Bounds(floorCentre, floorSize);
        public bool PlayerInside { get; private set; }
        public int Crowd { get; private set; }
        public bool HasPlaylist { get; private set; }
        public AudioSource MusicSource => music;   // read-only access for music-reactive lighting
        public Vector3? CounterLocal { get; internal set; }
        internal void SetCrowd(int n) => Crowd = n;

        Vector3 floorCentre, floorSize; Color[] palette; readonly List<Light> movers = new List<Light>(); readonly List<Renderer> tiles = new List<Renderer>();
        Material[] tileMats; AudioSource music; float W, D, H; readonly List<AudioClip> playlist = new List<AudioClip>(); int track;

        static readonly Color[][] Palettes = {
            new[] { new Color(1f, 0.2f, 0.85f), new Color(0f, 0.9f, 1f), new Color(1f, 0.9f, 0.2f) },                    // 0 Miami
            new[] { new Color(1f, 0.78f, 0.25f), new Color(1f, 0.95f, 0.8f), new Color(0.75f, 0.85f, 0.2f) },              // 1 Brickell: Scallywag gold / olive
            new[] { new Color(0.6f, 0.15f, 1f), new Color(1f, 0.2f, 0.85f), new Color(0.3f, 0.4f, 1f) },                  // 2 Downtown: Dogs purple
            new[] { new Color(0.15f, 1f, 0.3f), new Color(0.8f, 1f, 0.2f), new Color(0.1f, 0.6f, 0.3f) },                 // 3 Overtown: OT green
            new[] { new Color(1f, 0.12f, 0.12f), new Color(1f, 0.55f, 0.2f), new Color(1f, 0.85f, 0.6f) },                // 4 Edgewater: Dragons red
            new[] { new Color(1f, 0.55f, 0.1f), new Color(0f, 0.85f, 0.75f), new Color(1f, 0.3f, 0.4f) },                 // 5 Little Havana: Ocho orange
        };
        static readonly int Dance = Animator.StringToHash("Dance"), DanceStyle = Animator.StringToHash("DanceStyle"), Talk = Animator.StringToHash("Talk");

        public static Color SignColour(int zone) => Palettes[Mathf.Clamp(zone, 0, 5)][0];

        public static ClubVenue Build(Transform R, StoreData d, float W, float D, float H, WorldAssets a, System.Random rnd)
        {
            var v = R.gameObject.AddComponent<ClubVenue>(); v.data = d; v.W = W; v.D = D; v.H = H;
            v.marine = d.id.StartsWith("skycity/", System.StringComparison.Ordinal);
            v.slug = d.id; v.palette = Palettes[Mathf.Clamp(d.zone, 0, 5)]; v.bpm = 118 + (d.seed % 11);
            v.Construct(a, rnd); All.Add(v); return v;
        }

        // A separate marine venue reuses the show and original house loop, with its own playlist directory.
        internal static ClubVenue BuildMarine(Transform root, StoreData data, ClubLayout layout)
        {
            var v=root.gameObject.AddComponent<ClubVenue>();v.data=data;v.W=layout.W;v.D=layout.D;v.H=layout.H;
            v.slug="scallywag-afterdark";v.palette=Palettes[1];v.bpm=122;
            v.floorCentre=layout.floorCentre;v.floorSize=layout.floorSize;v.CounterLocal=layout.counter;
            v.marine=true;All.Add(v);v.StartCoroutine(v.Music());return v;
        }
        bool marine;
        void OnDestroy() { All.Remove(this); }

        GameObject Box(Vector3 pos, Vector3 size, Material m, bool solid, Transform parent = null)
        {
            var a = WorldAssets.Instance; var g = new GameObject("club"); g.transform.SetParent(parent ? parent : transform, false); g.transform.localPosition = pos; g.transform.localScale = size;
            g.AddComponent<MeshFilter>().sharedMesh = a.cube; g.AddComponent<MeshRenderer>().sharedMaterial = m; if (solid) g.AddComponent<BoxCollider>(); return g;
        }

        Material Neon(Color c, float k) { var m = new Material(WorldAssets.Instance.neonPink); m.SetColor("_UnlitColor", c * k); return m; }

        void Construct(WorldAssets a, System.Random rnd)
        {
            // Ocho Nights (Little Havana): the fully fitted showcase club; its music below is loaded and played exactly as for every club
            if (BodegaInterior.IsOchoNights(data) && BodegaInterior.Ready)
            {
                var res = new BodegaInterior.Result();
                var layout = BodegaInterior.BuildOchoNights(transform, data, W, D, H, res);
                floorCentre = layout.floorCentre; floorSize = layout.floorSize;
                gameObject.AddComponent<ClubLife>().Setup(this, layout, res);
                StartCoroutine(Music());
                return;
            }
            bool mirror = (data.seed & 1) == 1; float sx = mirror ? -1 : 1;   // bar on the left or the right
            var dark = a.storeWalls[9]; var trim = a.storeTrim;
            // dark shell finish over the store walls, neon strips along the top and floor of every wall
            Box(new Vector3(0, 0.045f, D / 2), new Vector3(W - 0.3f, 0.02f, D - 0.3f), a.floorDance, false);
            var n0 = Neon(palette[0], 6f); var n1 = Neon(palette[1], 6f);
            foreach (var (p, s) in new[] { (new Vector3(-W / 2 + 0.14f, H - 0.15f, D / 2), new Vector3(0.04f, 0.05f, D - 0.4f)), (new Vector3(W / 2 - 0.14f, H - 0.15f, D / 2), new Vector3(0.04f, 0.05f, D - 0.4f)), (new Vector3(0, H - 0.15f, D - 0.14f), new Vector3(W - 0.4f, 0.05f, 0.04f)) })
            { Box(p, s, n0, false); Box(new Vector3(p.x, 0.12f, p.z), s, n1, false); }
            // dance floor: light tiles in three groups that change with the beat
            floorSize = new Vector3(Mathf.Min(W * 0.55f, 8f), 0.4f, Mathf.Min(D * 0.38f, 7f)); floorCentre = new Vector3(0, 0, D * 0.52f);
            tileMats = new[] { Neon(palette[0], 2f), Neon(palette[1], 2f), Neon(palette[2], 2f) };
            int nx = Mathf.Max(3, Mathf.RoundToInt(floorSize.x / 1.2f)), nz = Mathf.Max(3, Mathf.RoundToInt(floorSize.z / 1.2f)); float tx = floorSize.x / nx, tz = floorSize.z / nz;
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
            {
                var t = Box(new Vector3(-floorSize.x / 2 + (i + 0.5f) * tx, 0.06f, floorCentre.z - floorSize.z / 2 + (k + 0.5f) * tz), new Vector3(tx - 0.06f, 0.03f, tz - 0.06f), tileMats[(i + k * 2) % 3], false);
                var r = t.GetComponent<Renderer>(); r.shadowCastingMode = ShadowCastingMode.Off; tiles.Add(r);
            }
            Box(new Vector3(0, 0.035f, floorCentre.z), new Vector3(floorSize.x + 0.3f, 0.03f, floorSize.z + 0.3f), trim, false);
            // DJ riser at the back with booth, decks and speaker stacks
            float bz = D - 1.6f;
            Box(new Vector3(0, 0.25f, bz), new Vector3(Mathf.Min(5, W * 0.4f), 0.5f, 2.4f), trim, true);
            Box(new Vector3(0, 0.95f, bz - 0.6f), new Vector3(2.4f, 0.9f, 0.7f), dark, true);
            Box(new Vector3(0, 0.95f, bz - 0.96f), new Vector3(2.3f, 0.75f, 0.02f), Neon(palette[1], 5f), false);
            Box(new Vector3(-0.5f, 1.42f, bz - 0.6f), new Vector3(0.45f, 0.05f, 0.35f), a.metalDark, false); Box(new Vector3(0.5f, 1.42f, bz - 0.6f), new Vector3(0.45f, 0.05f, 0.35f), a.metalDark, false);
            foreach (float x in new[] { -1, 1 }) { Box(new Vector3(x * (Mathf.Min(5, W * 0.4f) / 2 + 0.6f), 1.2f, bz), new Vector3(0.9f, 2.4f, 0.8f), dark, true); for (int k = 0; k < 3; k++) Box(new Vector3(x * (Mathf.Min(5, W * 0.4f) / 2 + 0.6f), 0.5f + k * 0.75f, bz - 0.41f), new Vector3(0.6f, 0.6f, 0.02f), a.metalDark, false); }
            // bar along one side wall: counter, top, back shelf with lit bottles
            float barX = sx * (W / 2 - 1.1f), barZ0 = 1.8f, barLen = Mathf.Min(D * 0.55f, 9f);
            Box(new Vector3(barX, 0.55f, barZ0 + barLen / 2), new Vector3(0.7f, 1.1f, barLen), dark, true);
            Box(new Vector3(barX, 1.12f, barZ0 + barLen / 2), new Vector3(0.85f, 0.05f, barLen + 0.1f), a.storeCeiling, false);
            Box(new Vector3(barX - sx * 0.36f, 0.25f, barZ0 + barLen / 2), new Vector3(0.02f, 0.06f, barLen), n0, false);
            float shelfX = sx * (W / 2 - 0.2f);
            for (int k = 0; k < 3; k++)
            {
                Box(new Vector3(shelfX, 1.3f + k * 0.45f, barZ0 + barLen / 2), new Vector3(0.3f, 0.03f, barLen), trim, false);
                for (float z = barZ0 + 0.2f; z < barZ0 + barLen - 0.1f; z += 0.22f) if (rnd.NextDouble() < 0.8) Box(new Vector3(shelfX, 1.45f + k * 0.45f, z), new Vector3(0.08f, 0.26f, 0.08f), a.storeGoods[rnd.Next(a.storeGoods.Length)], false);
            }
            Box(new Vector3(shelfX - sx * 0.05f, 1.75f, barZ0 + barLen / 2), new Vector3(0.02f, 1.6f, barLen), Neon(palette[2], 0.35f), false);
            // lounge: sofas and low tables on the other side
            float lx = -sx * (W / 2 - 0.8f);
            for (float z = 2.2f; z < D * 0.75f; z += 2.6f) { Box(new Vector3(lx, 0.25f, z), new Vector3(0.9f, 0.5f, 2.0f), a.storeWalls[rnd.Next(a.storeWalls.Length)], true); Box(new Vector3(lx + sx * 1.2f, 0.22f, z), new Vector3(0.7f, 0.44f, 0.9f), trim, true); }
            // moving heads
            var heads = new[] { new Vector3(-floorSize.x / 2, H - 0.3f, floorCentre.z - floorSize.z / 2), new Vector3(floorSize.x / 2, H - 0.3f, floorCentre.z - floorSize.z / 2), new Vector3(-floorSize.x / 2, H - 0.3f, floorCentre.z + floorSize.z / 2), new Vector3(floorSize.x / 2, H - 0.3f, floorCentre.z + floorSize.z / 2) };
            foreach (var hp in heads)
            {
                Box(hp + Vector3.up * 0.15f, new Vector3(0.3f, 0.3f, 0.3f), a.metalDark, false);
                var g = new GameObject("Moving Head"); g.transform.SetParent(transform, false); g.transform.localPosition = hp;
                var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 28; l.innerSpotAngle = 10; l.range = 14; l.lightUnit = LightUnit.Lumen; l.intensity = 2200; l.shadows = LightShadows.None;
                g.AddComponent<HDAdditionalLightData>(); movers.Add(l);
            }
            var wash = new GameObject("Bar Light"); wash.transform.SetParent(transform, false); wash.transform.localPosition = new Vector3(barX, H - 0.4f, barZ0 + barLen / 2);
            var wl = wash.AddComponent<Light>(); wl.type = LightType.Point; wl.range = 6; wl.lightUnit = LightUnit.Lumen; wl.intensity = 500; wl.color = new Color(1f, 0.75f, 0.5f); wash.AddComponent<HDAdditionalLightData>(); movers.Add(wl);
            // the people
            Populate(rnd, barX, barZ0, barLen, bz, sx);
            StartCoroutine(Music());
        }

        void Populate(System.Random rnd, float barX, float barZ0, float barLen, float bz, float sx)
        {
            var cast = CharacterCatalog.Instance; if (cast == null) return;
            string[] local = data.zone switch { 1 => new[] { "scallywag", "twerker" }, 2 => new[] { "dog1", "dog2", "dog3", "dog4", "twerker" }, 3 => new[] { "otboy1", "otboy4", "otgirl2", "otgirl3" }, 4 => new[] { "dragon1", "dragon2", "dragon3", "dragon4", "twerker" }, 5 => new[] { "ochoking1", "ochoking2", "ochoking3", "ochoking4", "twerker" }, _ => new[] { "outlander1", "outlander2", "twerker", "scallywag" } };
            GameObject Person(string id, Vector3 local, float yaw)
            {
                if (id == null) return null;
                var go = cast.Spawn(id, transform.TransformPoint(local), transform.rotation * Quaternion.Euler(0, yaw, 0), transform); if (go == null) return null;
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.shadowCastingMode = ShadowCastingMode.Off;
                var col = go.AddComponent<CapsuleCollider>(); col.height = 1.8f; col.radius = 0.28f; col.center = new Vector3(0, 0.9f, 0);
                return go;
            }
            // the DJ: the real DJ at Club Space, resident DJs elsewhere
            bool flagship = data.name != null && data.name.ToUpperInvariant().Contains("CLUB SPACE");
            var dj = Person(flagship && cast.Get("dj") != null && cast.Get("dj").prefab ? "dj" : cast.PickCivilianStaff(rnd), new Vector3(0, 0.5f, bz + 0.1f), 180);
            if (dj) { dj.name = flagship ? "The DJ (Sofia Moretti)" : "Resident DJ"; Animate(dj, true, 1.6f, rnd); }
            // bartender, security, regulars at the bar
            var bt = Person(cast.PickCivilianStaff(rnd), new Vector3(sx * (data.width / 2 - 0.55f), 0, barZ0 + barLen * 0.5f), sx > 0 ? -90 : 90); if (bt) { bt.name = "Bartender"; Animate(bt, false, 0, rnd, true); }
            var sec = Person(cast.PickCivilianStaff(rnd), new Vector3(-sx * 1.6f, 0, 1.3f), 0); if (sec) sec.name = "Security";
            for (int i = 0; i < 3; i++) { var g = Person(local[rnd.Next(local.Length)], new Vector3(barX - sx * 0.85f, 0, barZ0 + 0.8f + i * barLen / 3.2f), sx > 0 ? 90 : -90); if (g) { g.name = "Regular"; Animate(g, false, 0, rnd, true); } }
            // the crowd on the floor
            int n = Mathf.Clamp(Mathf.RoundToInt(floorSize.x * floorSize.z / 3.2f), 8, 16);
            for (int i = 0; i < n; i++)
            {
                var p = floorCentre + new Vector3((float)(rnd.NextDouble() - 0.5) * floorSize.x * 0.9f, 0.08f, (float)(rnd.NextDouble() - 0.5) * floorSize.z * 0.9f);
                var g = Person(local[rnd.Next(local.Length)], p, 180 + (float)(rnd.NextDouble() - 0.5) * 140); if (g == null) continue;
                g.name = "Dancer"; Animate(g, true, (float)rnd.NextDouble() * 2, rnd); Crowd++;
            }
        }

        static void Animate(GameObject g, bool dance, float style, System.Random rnd, bool talk = false)
        {
            var an = g.GetComponentInChildren<Animator>(); if (an == null) return;
            an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            an.SetBool(Dance, dance); an.SetFloat(DanceStyle, style); an.SetBool(Talk, talk); an.SetBool("Grounded", true);
            an.speed = 0.92f + (float)rnd.NextDouble() * 0.16f; an.Update((float)rnd.NextDouble() * 2);
        }

        // ---------------- music ----------------
        IEnumerator MarineMusic()
        {
            var files=Skydeck.PlaylistFiles();HasPlaylist=files.Count>0;
            var go=new GameObject(data.name + " · shared approved MP3 library");go.transform.SetParent(transform,false);go.transform.localPosition=new Vector3(0,2,D/2);
            music=go.AddComponent<AudioSource>();music.spatialBlend=1;music.rolloffMode=AudioRolloffMode.Linear;music.minDistance=6;music.maxDistance=32;music.dopplerLevel=0;
            var order=new List<string>();string last=null;
            while(this&&files.Count>0)
            {
                if(order.Count==0){order.AddRange(files);for(int i=order.Count-1;i>0;i--){int j=Random.Range(0,i+1);(order[i],order[j])=(order[j],order[i]);}if(order.Count>1&&order[0]==last)order.Reverse();}
                var file=order[0];order.RemoveAt(0);last=file;
                using(var req=UnityWebRequestMultimedia.GetAudioClip(new System.Uri(file).AbsoluteUri,AudioType.MPEG))
                {
                    ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio=true;yield return req.SendWebRequest();
                    if(req.result!=UnityWebRequest.Result.Success){yield return new WaitForSeconds(1);continue;}
                    var old=music.clip;music.clip=DownloadHandlerAudioClip.GetContent(req);music.loop=false;music.Play();if(old)Destroy(old);
                }
                while(this&&music&&(music.isPlaying||AudioListener.pause))yield return new WaitForSeconds(.25f);
            }
        }
        IEnumerator Music()
        {
            if(marine){yield return MarineMusic();yield break;}
            var dir = Path.Combine(Application.streamingAssetsPath, "Music", "Clubs", slug);
            if (Directory.Exists(dir))
            {
                var files = Directory.GetFiles(dir, "*.mp3"); System.Array.Sort(files);
                foreach (var f in files)
                {
                    using var req = UnityWebRequestMultimedia.GetAudioClip("file://" + f, AudioType.MPEG);
                    ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = true;   // stream hour-long mixes from disk instead of decoding hundreds of MB into memory
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success) playlist.Add(DownloadHandlerAudioClip.GetContent(req));
                }
            }
            HasPlaylist = playlist.Count > 0;
            var go = new GameObject("Club Sound"); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0, 2, D - 2);
            music = go.AddComponent<AudioSource>(); music.spatialBlend = 0.8f; music.rolloffMode = AudioRolloffMode.Linear; music.minDistance = Mathf.Max(W, D) * 0.7f; music.maxDistance = 45; music.dopplerLevel = 0;
            music.volume = 0.85f * Game.GameState.Volume;
            if (HasPlaylist) { music.clip = playlist[0]; music.loop = playlist.Count == 1; }
            else { music.clip = HouseLoop(bpm, 45 + (data.seed % 7), data.seed); music.loop = true; }
            music.Play();
        }

        // An original four-on-the-floor loop, 8 bars: kick, clap, hats, bass and a chord stab.
        static AudioClip HouseLoop(float bpm, int rootMidi, int seed)
        {
            const int rate = 44100; float beat = 60f / bpm; int n = (int)(rate * beat * 32); var d = new float[n]; var r = new System.Random(seed);
            float Hz(int midi) => 440f * Mathf.Pow(2, (midi - 69) / 12f);
            int[] prog = { 0, 0, -4, -4, 3, 3, -2, -2 }; bool minor = (seed & 2) == 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, b = t / beat, inBeat = (b - Mathf.Floor(b)) * beat; int bi = (int)b, bar = bi / 4;
                float kick = Mathf.Sin(2 * Mathf.PI * (45 * inBeat + 900 * (1 - Mathf.Exp(-inBeat * 30)) / 30)) * Mathf.Exp(-inBeat * 9) * 0.9f;
                float clap = (bi % 4 == 1 || bi % 4 == 3) ? (float)(r.NextDouble() * 2 - 1) * Mathf.Exp(-inBeat * 28) * 0.28f : 0;
                float off = b - Mathf.Floor(b) - 0.5f; float hat = off >= 0 ? (float)(r.NextDouble() * 2 - 1) * Mathf.Exp(-off * beat * 70) * 0.13f : 0;
                int root = rootMidi + prog[bar % 8];
                float bassEnv = off >= 0 ? Mathf.Exp(-off * beat * 6) : 0; float bass = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * Hz(root) * t)) * 0.12f * bassEnv;
                float stab = 0; float bb = b - bar * 4;
                if (bb >= 1.5f && bb < 2.0f) { float e = Mathf.Exp(-(bb - 1.5f) * beat * 8) * 0.07f; foreach (int iv in new[] { 12, minor ? 15 : 16, 19 }) stab += Mathf.Sin(2 * Mathf.PI * Hz(root + iv) * t) * e; }
                d[i] = Mathf.Clamp(kick + clap + hat + bass + stab, -1, 1) * 0.8f;
            }
            var c = AudioClip.Create("ClubLoop", n, 1, rate, false); c.SetData(d, 0); return c;
        }

        // ---------------- show ----------------
        void Update()
        {
            var cam = Camera.main; if (cam == null) return;
            var gb = GameBootstrap.Instance; var p = gb && gb.Player ? gb.Player.transform.position : cam.transform.position;
            var lp = transform.InverseTransformPoint(p); PlayerInside = lp.z > 0.3f && lp.z < D && Mathf.Abs(lp.x) < W / 2 && lp.y < 4 && (!marine || lp.y > -.4f);
            bool near = (transform.position - p).sqrMagnitude < 60 * 60;
            float t = music && music.isPlaying ? music.time : Time.time, beat = t * bpm / 60f, ph = beat - Mathf.Floor(beat);
            float pulse = Mathf.Exp(-ph * 5);
            for (int i = 0; i < movers.Count; i++)
            {
                var l = movers[i]; if (l.enabled != near) l.enabled = near; if (!near) continue;
                if (l.type != LightType.Spot) continue;
                var c = palette[(i + (int)(beat / 4)) % palette.Length]; l.color = c; l.intensity = 900 + 2600 * pulse;
                float yaw = Mathf.Sin(t * 0.7f + i * 1.7f) * 35, pitch = 65 + Mathf.Sin(t * 1.1f + i) * 18;
                l.transform.localRotation = Quaternion.LookRotation(floorCentre - l.transform.localPosition) * Quaternion.Euler(Mathf.Sin(t * 0.9f + i) * 14, yaw * 0.6f, 0);
            }
            if (near && tileMats != null)
            {
                int step = (int)beat;
                for (int k = 0; k < 3; k++) tileMats[k].SetColor("_UnlitColor", palette[(k + step) % 3] * (0.4f + 2.6f * (k == step % 3 ? pulse : 0.15f)));
            }
            if (music) { music.volume = 0.85f * Game.GameState.Volume * (marine ? Mathf.Clamp01(1-Mathf.Abs(lp.y-1.5f)/4) : 1); if (HasPlaylist && !music.isPlaying && playlist.Count > 1) { track = (track + 1) % playlist.Count; music.clip = playlist[track]; music.Play(); } }
            if (PlayerInside && music != null && !Clubs.CurrentlyAnnounced(this)) Game.GameState.ShowBanner(PixelFont.Plain(data.name) + (HasPlaylist ? "" : "  ·  house music"), 3);
        }

        public bool OnDanceFloor(Vector3 world) { var lp = transform.InverseTransformPoint(world); return Mathf.Abs(lp.x - floorCentre.x) < floorSize.x / 2 && Mathf.Abs(lp.z - floorCentre.z) < floorSize.z / 2 && lp.y < 2; }
    }

    public static class Clubs
    {
        static ClubVenue announced;
        public static bool CurrentlyAnnounced(ClubVenue v) { if (announced == v) return true; announced = v; return false; }
        public static ClubVenue Containing(Vector3 p) { foreach (var c in ClubVenue.All) if (c && c.PlayerInside) return c; return null; }

        // Brickell and Overtown have no nightclub in the source data; promote one business in each.
        public static void EnsureEveryDistrict(WorldData w)
        {
            if (w?.stores == null) return;
            for (int zone = 1; zone <= 5; zone++)
            {
                bool has = false; foreach (var s in w.stores) if (s.zone == zone && s.category == "nightclub") { has = true; break; }
                if (has) continue;
                StoreData pick = null; float best = 0;
                foreach (var s in w.stores) { if (s.zone != zone || s.id.StartsWith("replica-",System.StringComparison.Ordinal)) continue; float score = s.width * s.depth * (s.category == "bar" ? 3 : s.category == "restaurant" ? 2 : 1); if (score > best) { best = score; pick = s; } }
                if (pick == null) continue;
                if (zone == 1) pick.name = "Scallywag Social Club";
                pick.category = "nightclub";
                Debug.Log($"[clubs] {pick.name} is the {w.districts[zone]} nightclub");
            }
        }
    }
}

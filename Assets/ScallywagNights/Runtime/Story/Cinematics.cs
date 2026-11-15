// Cinematic player (§8): plays a cinematic from story data on the real city with the real character models.
// Each shot moves the camera from one framing to another relative to an anchor or an actor (establishing,
// tracking, close-up, over-the-shoulder are all framings), with timed subtitles, fades and letterbox bars.
// Actors listed by the cinematic are spawned for it (talking, dancing or standing), and removed after.
// Space, Enter or Esc skips. Control returns to the player when it ends.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using ScallywagNights.Characters;
using ScallywagNights.Player;

namespace ScallywagNights.Story
{
    public class Cinematics : MonoBehaviour
    {
        readonly List<GameObject> hidden = new List<GameObject>();
        public static int TestStartShot; public static bool TestHold;   // test hooks (Diagnostics.CineAt / CineHold)
        public static Cinematics Instance { get; private set; }
        public static bool Playing => Instance != null && Instance.playing;
        public string Current { get; private set; }
        public string Speaker { get; private set; }
        public string Subtitle { get; private set; }
        public string Title { get; private set; }
        public float Fade { get; private set; }
        public float Letterbox { get; private set; }
        bool playing, skip; readonly Dictionary<string, GameObject> actors = new Dictionary<string, GameObject>();
        AudioSource voice; int voiceTake;
        public event Action<string> Finished;

        void Awake() { Instance = this; }

        public void Skip() { skip = true; }

        public bool Play(string id, Action done = null)
        {
            var c = StoryFile.Load().Cinematic(id);
            if (c == null || playing) { done?.Invoke(); return false; }
            StartCoroutine(Run(c, done)); return true;
        }

        IEnumerator Run(Cinematic c, Action done)
        {
            playing = true; skip = false; Current = c.id;
            var gb = GameBootstrap.Instance; var pc = gb ? gb.Player : null; var cam = Camera.main;
            bool wasInputLocked = pc && pc.InputLocked, wasLookLocked = pc && pc.LookLocked;
            var priorFocus = gb && gb.City ? gb.City.focus : null;
            if (pc) { pc.InputLocked = true; pc.LookLocked = true; }
            var brain = cam ? cam.GetComponent<CinemachineBrain>() : null; bool brainWasEnabled = brain && brain.enabled;
            if (brain) brain.enabled = false;
            float savedFov = cam ? cam.fieldOfView : 60;
            Transform shotFocus = null;
            if (gb && gb.City)
            {
                shotFocus = new GameObject("Cinematic Focus").transform;
                shotFocus.position = cam ? cam.transform.position : transform.position;
                gb.City.focus = shotFocus;
            }
            if (voice == null) { voice = gameObject.AddComponent<AudioSource>(); voice.spatialBlend = 0; }
            // actors
            if (c.actors != null) foreach (var a in c.actors)
            {
                if (a.character == "$player") { if (pc) actors[a.key ?? "player"] = pc.gameObject; continue; }
                var at = Anchors.At(a.anchor, a.offset); Anchors.Resolve(a.anchor, out _, out var frame);
                // the same person already standing nearby (Skydeck residents, mission NPCs) steps out of frame for the scene
                foreach (var other in new List<ScallywagNights.Game.Actor>(ScallywagNights.Game.Actor.All)) if (other && other.characterId == a.character && other.gameObject.activeSelf && (pc == null || other.gameObject != pc.gameObject) && (other.transform.position - at).sqrMagnitude < 90 * 90) { other.gameObject.SetActive(false); hidden.Add(other.gameObject); }
                var go = CharacterCatalog.Instance ? CharacterCatalog.Instance.Spawn(a.character, at, frame * Quaternion.Euler(0, a.yaw, 0), transform) : null;
                if (go == null) continue;
                go.transform.position = Anchors.Ground(at);
                var an = go.GetComponentInChildren<Animator>();
                if (an) { an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.SetBool("Grounded", true); an.SetBool("Talk", a.anim == "talk"); an.SetBool("Dance", a.anim == "dance"); an.SetFloat("DanceStyle", UnityEngine.Random.Range(0, 3)); }
                if (a.hologram) Hologram(go);
                actors[a.key ?? a.character] = go;
                // blocking: walk to a mark (offset in the anchor's frame) starting `moveAt` seconds into the scene
                if (a.moveTo != null && a.moveTo.Length >= 3) StartCoroutine(Walk(go, an, Anchors.Ground(Anchors.At(a.anchor, a.moveTo)), a.moveAt, a.moveSpeed));
            }
            for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime) { Letterbox = t / 0.4f; yield return null; }
            int first = Mathf.Clamp(TestStartShot, 0, Mathf.Max(0, c.shots.Length - 1)); TestStartShot = 0;
            for (int si = first; si < c.shots.Length && !skip; si++)
            {
                var s = c.shots[si]; Title = s.title;
                Vector3 basePos; Quaternion frame;
                if (!string.IsNullOrEmpty(s.lookAt) && actors.TryGetValue(s.lookAt, out var focus) && string.IsNullOrEmpty(s.anchor)) { basePos = focus.transform.position; frame = focus.transform.rotation; }
                else if (!Anchors.Resolve(s.anchor, out basePos, out frame)) continue;
                Vector3 V(float[] a, Vector3 d) => a != null && a.Length >= 3 ? new Vector3(a[0], a[1], a[2]) : d;
                Vector3 from = basePos + frame * V(s.from, new Vector3(0, 3, -8)), to = basePos + frame * V(s.to, V(s.from, new Vector3(0, 3, -8)));
                if (cam) cam.fieldOfView = s.fov > 0 ? s.fov : 50;
                StopVoice();
                SetTalking(null);
                int shown = -1; float t0 = Time.unscaledTime;
                while (!skip)
                {
                    if (TestHold) { t0 += Time.unscaledDeltaTime; }   // test hook: freeze the current moment of the shot
                    float t = Time.unscaledTime - t0; if (t >= s.duration) break;
                    float k = Mathf.SmoothStep(0, 1, t / Mathf.Max(0.01f, s.duration));
                    var p = Vector3.Lerp(from, to, k);
                    Vector3 look = basePos + frame * V(s.look, new Vector3(0, 1.6f, 0));
                    if (!string.IsNullOrEmpty(s.lookAt) && actors.TryGetValue(s.lookAt, out var la) && la)
                        look = string.IsNullOrEmpty(s.anchor) ? la.transform.TransformPoint(V(s.look, new Vector3(0, 1.6f, 0))) : la.transform.position + Vector3.up * 1.6f;
                    if (shotFocus) shotFocus.position = p;
                    if (cam && (look - p).sqrMagnitude > .0001f) cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(look - p));
                    Fade = s.fadeIn && t < 0.8f ? 1 - t / 0.8f : s.fadeOut && t > s.duration - 0.8f ? (t - (s.duration - 0.8f)) / 0.8f : 0;
                    // subtitles
                    Speaker = null; Subtitle = null;
                    if (s.lines != null) for (int li = 0; li < s.lines.Length; li++)
                    {
                        var L = s.lines[li];
                        if (t >= L.at && t < L.at + L.dur)
                        {
                            Speaker = L.speaker; Subtitle = Missions.Expand(L.text);
                            if (shown != li) { shown = li; PlayVoice($"{c.id}_{si}_{li}"); SetTalking(L.speaker); }
                        }
                    }
                    if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) skip = true;
                    if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) break;   // space: next shot
                    yield return null;
                }
            }
            StopVoice();
            SetTalking(null);
            Speaker = Subtitle = Title = null;
            for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime) { Letterbox = 1 - t / 0.4f; Fade = 0; yield return null; }
            Letterbox = 0; Fade = 0;
            foreach (var a in actors.Values) if (a && (pc == null || a != pc.gameObject)) Destroy(a); actors.Clear();
            foreach (var h in hidden) if (h) h.SetActive(true); hidden.Clear();
            if (cam) cam.fieldOfView = savedFov;
            if (brain) brain.enabled = brainWasEnabled;
            if (gb && gb.City && gb.City.focus == shotFocus) gb.City.focus = priorFocus ? priorFocus : pc ? pc.transform : null;
            if (shotFocus) Destroy(shotFocus.gameObject);
            if (pc) { pc.InputLocked = wasInputLocked; pc.LookLocked = wasLookLocked; }
            playing = false; var id = Current; Current = null;
            Finished?.Invoke(id);
            if (!skip && !string.IsNullOrEmpty(c.next) && StoryFile.Load().Cinematic(c.next) != null) Play(c.next, done);   // chained scenes (skipping skips the chain)
            else done?.Invoke();
        }

        IEnumerator Walk(GameObject go, Animator an, Vector3 target, float delay, float speed)
        {
            for (float t = 0; t < delay; t += Time.unscaledDeltaTime) yield return null;
            while (go != null)
            {
                var d = target - go.transform.position; d.y = 0; if (d.magnitude < 0.15f) break;
                go.transform.rotation = Quaternion.Slerp(go.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-6 * Time.unscaledDeltaTime));
                go.transform.position += d.normalized * Mathf.Min(d.magnitude, speed * Time.unscaledDeltaTime);
                if (an) an.SetFloat("Speed", speed); yield return null;
            }
            if (an) an.SetFloat("Speed", 0);
        }

        void SetTalking(string speaker)
        {
            foreach (var kv in actors) { var an = kv.Value ? kv.Value.GetComponentInChildren<Animator>() : null; if (an && !an.GetBool("Dance")) an.SetBool("Talk", speaker != null && kv.Value.name.StartsWith(speaker.Split(' ')[0], StringComparison.OrdinalIgnoreCase)); }
        }

        void PlayVoice(string key)
        {
            StopVoice();
            var f = Path.Combine(Application.streamingAssetsPath, "Voice", key + ".mp3"); if (File.Exists(f)) StartCoroutine(LoadVoice(f, voiceTake));
        }

        void StopVoice()
        {
            voiceTake++;
            if (!voice) return;
            voice.Stop();
            if (voice.clip) Destroy(voice.clip);
            voice.clip = null;
        }

        void OnDestroy() => StopVoice();

        IEnumerator LoadVoice(string f, int take)
        {
            using var req = UnityWebRequestMultimedia.GetAudioClip("file://" + f, AudioType.MPEG); yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success && take == voiceTake && playing) { voice.clip = DownloadHandlerAudioClip.GetContent(req); voice.volume = Game.GameState.Volume; voice.Play(); }
        }

        // The AI Police Commissioner and other projections: see-through glowing blue.
        public static void Hologram(GameObject go)
        {
            var wa = World.WorldAssets.Instance; if (wa == null || wa.hologram == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = wa.hologram; r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }

        void OnGUI()
        {
            if (!playing && Letterbox <= 0) return;
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 900;
            var tex = Texture2D.whiteTexture; float bar = 105 * Letterbox;
            GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, W, bar), tex); GUI.DrawTexture(new Rect(0, H - bar, W, bar), tex);
            if (Fade > 0) { GUI.color = new Color(0, 0, 0, Fade); GUI.DrawTexture(new Rect(0, 0, W, H), tex); }
            GUI.color = Color.white;
            if (!string.IsNullOrEmpty(Title)) { var ts = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft }; ts.normal.textColor = new Color(1f, 0.85f, 0.25f); GUI.Label(new Rect(70, H - bar - 80, W - 140, 50), Title, ts); }
            if (!string.IsNullOrEmpty(Subtitle))
            {
                var st = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true }; st.normal.textColor = Color.white;
                string text = string.IsNullOrEmpty(Speaker) ? Subtitle : $"<color=#ffd740><b>{Speaker}</b></color>   {Subtitle}";
                GUI.Label(new Rect(120, H - bar + 8, W - 240, bar - 16), text, st);
            }
            var hint = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleRight }; hint.normal.textColor = new Color(1, 1, 1, 0.5f);
            GUI.Label(new Rect(W - 420, 10, 400, 24), "Space  next shot   ·   Enter / Esc  skip", hint);
        }
    }
}

// Conversations (§9): speaker names, subtitles, player choices that change reputation and story flags,
// conversation camera framing (over the shoulder of whoever is listening), talking animation on the speaker,
// and optional voice files. Advance with E, Space or click; pick choices with 1-4.
using System;
using System.Collections;
using System.IO;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using ScallywagNights.Game;

namespace ScallywagNights.Story
{
    public class Dialogue : MonoBehaviour
    {
        public static Dialogue Instance { get; private set; }
        public static bool Active => Instance != null && Instance.line != null;
        Conversation conv; Line line; GameObject other; Action<string> done; float shown; AudioSource voice; string lastFlag;
        Camera cam; CinemachineBrain brain;

        void Awake() { Instance = this; }

        // `npc` is who the player is talking to (for framing); `onDone` gets the last flag set by a choice.
        public bool Play(string id, GameObject npc, Action<string> onDone)
        {
            var c = StoryFile.Load().Conversation(id); if (c == null || c.lines == null || c.lines.Length == 0) { onDone?.Invoke(null); return false; }
            conv = c; other = npc; done = onDone; lastFlag = null; Show(c.lines[0]);
            var pc = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null; if (pc) { pc.InputLocked = true; pc.LookLocked = true; }
            cam = Camera.main; brain = cam ? cam.GetComponent<CinemachineBrain>() : null; if (brain) brain.enabled = false;
            if (voice == null) { voice = gameObject.AddComponent<AudioSource>(); voice.spatialBlend = 0; }
            if (npc && pc) { var to = pc.transform.position - npc.transform.position; to.y = 0; if (to.sqrMagnitude > 0.01f) npc.transform.rotation = Quaternion.LookRotation(to); var back = -to; pc.transform.rotation = Quaternion.LookRotation(back); }
            return true;
        }

        void Show(Line l)
        {
            line = l; shown = Time.unscaledTime;
            var f = Path.Combine(Application.streamingAssetsPath, "Voice", $"{conv.id}_{l.id}.mp3"); if (File.Exists(f)) StartCoroutine(Voice(f));
            bool playerSpeaks = IsPlayer(l.speaker);
            var pa = GameBootstrap.Instance && GameBootstrap.Instance.Player ? GameBootstrap.Instance.Player.animator : null;
            var na = other ? other.GetComponentInChildren<Animator>() : null;
            if (pa) pa.SetBool("Talk", playerSpeaks); if (na) na.SetBool("Talk", !playerSpeaks);
        }

        static bool IsPlayer(string speaker)
        {
            var gb = GameBootstrap.Instance; if (gb == null || speaker == null) return false;
            var e = Characters.CharacterCatalog.Instance ? Characters.CharacterCatalog.Instance.Get(gb.CharacterId) : null;
            return e != null && string.Equals(e.displayName, speaker, StringComparison.OrdinalIgnoreCase);
        }

        IEnumerator Voice(string f)
        {
            using var req = UnityWebRequestMultimedia.GetAudioClip("file://" + f, AudioType.MPEG); yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success && line != null) { voice.clip = DownloadHandlerAudioClip.GetContent(req); voice.volume = GameState.Volume; voice.Play(); }
        }

        void Next(string id)
        {
            if (string.IsNullOrEmpty(id) || id == "end") { End(); return; }
            var n = Array.Find(conv.lines, x => x.id == id); if (n == null) { End(); return; } Show(n);
        }

        void Advance()
        {
            if (!string.IsNullOrEmpty(line.next)) { Next(line.next); return; }
            int i = Array.IndexOf(conv.lines, line); if (i >= 0 && i + 1 < conv.lines.Length) Show(conv.lines[i + 1]); else End();
        }

        void Pick(Choice c)
        {
            if (c.rep != null) foreach (var r in c.rep) GameState.AddRep(r.faction, r.delta);
            if (!string.IsNullOrEmpty(c.flag)) { GameState.SetFlag(c.flag); lastFlag = c.flag; }
            Sfx.Ui(900); if (string.IsNullOrEmpty(c.next)) Advance(); else Next(c.next);
        }

        void End()
        {
            line = null; voice?.Stop();
            var pc = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null; if (pc) { pc.InputLocked = false; pc.LookLocked = false; if (pc.animator) pc.animator.SetBool("Talk", false); }
            var na = other ? other.GetComponentInChildren<Animator>() : null; if (na) na.SetBool("Talk", false);
            if (brain) brain.enabled = true;
            var d = done; done = null; d?.Invoke(lastFlag);
        }

        // Test hook: advance (choice < 0) or pick a choice (1-based).
        public string TestNext(int choice) { if (line == null) return "no dialogue"; var was = $"{line.speaker}: {Missions.Expand(line.text)}"; if (choice > 0 && line.choices != null && choice <= line.choices.Length) Pick(line.choices[choice - 1]); else if (line.choices == null || line.choices.Length == 0) Advance(); return was; }

        void Update()
        {
            if (line == null) return;
            var kb = Keyboard.current; bool hasChoices = line.choices != null && line.choices.Length > 0;
            if (hasChoices)
            {
                if (kb != null) for (int i = 0; i < line.choices.Length && i < 4; i++) if (kb[Key.Digit1 + i].wasPressedThisFrame || kb[Key.Numpad1 + i].wasPressedThisFrame) { Pick(line.choices[i]); return; }
            }
            else if (Time.unscaledTime - shown > 0.25f && kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))) Advance();
        }

        // Over-the-shoulder framing on whoever is speaking.
        void LateUpdate()
        {
            if (line == null || cam == null || other == null) return; var pc = GameBootstrap.Instance.Player; if (pc == null) return;
            bool playerSpeaks = IsPlayer(line.speaker);
            Transform speaker = playerSpeaks ? pc.transform : other.transform, listener = playerSpeaks ? other.transform : pc.transform;
            var axis = speaker.position - listener.position; axis.y = 0; var dir = axis.sqrMagnitude > 0.01f ? axis.normalized : Vector3.forward; var right = Vector3.Cross(Vector3.up, dir);
            var eye = listener.position - dir * 1.1f + right * 0.55f + Vector3.up * 1.7f;
            var target = speaker.position + Vector3.up * 1.6f;
            cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position, eye, 1 - Mathf.Exp(-6 * Time.unscaledDeltaTime)), Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(target - eye), 1 - Mathf.Exp(-6 * Time.unscaledDeltaTime)));
        }

        void OnGUI()
        {
            if (line == null) return;
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 900;
            var box = new Rect(W / 2 - 520, H - 230, 1040, 200);
            GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.88f); GUI.DrawTexture(box, Texture2D.whiteTexture); GUI.color = new Color(1f, 0.83f, 0.2f); GUI.DrawTexture(new Rect(box.x, box.y, box.width, 3), Texture2D.whiteTexture); GUI.color = Color.white;
            var name = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold }; name.normal.textColor = new Color(1f, 0.83f, 0.2f);
            var body = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true }; body.normal.textColor = Color.white;
            GUI.Label(new Rect(box.x + 24, box.y + 14, 600, 28), line.speaker, name);
            GUI.Label(new Rect(box.x + 24, box.y + 46, box.width - 48, 80), Missions.Expand(line.text), body);
            if (line.choices != null && line.choices.Length > 0)
            {
                var cs = new GUIStyle(GUI.skin.label) { fontSize = 18 }; cs.normal.textColor = new Color(0.6f, 0.95f, 1f);
                for (int i = 0; i < line.choices.Length; i++) GUI.Label(new Rect(box.x + 40, box.y + 112 + i * 26, box.width - 80, 26), $"{i + 1}.  {line.choices[i].text}", cs);
            }
            else { var hint = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleRight }; hint.normal.textColor = new Color(1, 1, 1, 0.55f); GUI.Label(new Rect(box.xMax - 300, box.yMax - 34, 280, 24), "E / Space  continue", hint); }
        }
    }
}

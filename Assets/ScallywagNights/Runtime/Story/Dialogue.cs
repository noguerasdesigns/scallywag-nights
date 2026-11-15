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
using ScallywagNights.Player;

namespace ScallywagNights.Story
{
    public class Dialogue : MonoBehaviour
    {
        public static Dialogue Instance { get; private set; }
        public static bool Active => Instance != null && Instance.line != null;
        Conversation conv; Line line; GameObject other; Action<string> done; float shown; AudioSource voice; string lastFlag;
        Camera cam; CinemachineBrain brain;
        bool useEyeView, wasInputLocked, wasLookLocked, brainWasEnabled;
        int voiceTake, selectedChoice;
        Vector2 glance;

        void Awake() { Instance = this; }

        // `npc` is who the player is talking to (for framing); `onDone` gets the last flag set by a choice.
        public bool Play(string id, GameObject npc, Action<string> onDone)
        {
            if (Active || Cinematics.Playing) return false;
            var c = StoryFile.Load().Conversation(id); if (c == null || c.lines == null || c.lines.Length == 0) { onDone?.Invoke(null); return false; }
            useEyeView = Player.PlayerCamera.Instance && Player.PlayerCamera.Instance.FirstPerson;
            glance = Vector2.zero;
            conv = c; other = npc; done = onDone; lastFlag = null;
            var pc = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null;
            wasInputLocked = pc && pc.InputLocked; wasLookLocked = pc && pc.LookLocked;
            if (pc) { pc.InputLocked = true; pc.LookLocked = true; }
            cam = Camera.main; brain = cam ? cam.GetComponent<CinemachineBrain>() : null; brainWasEnabled = brain && brain.enabled;
            if (brain) brain.enabled = false;
            if (voice == null) { voice = gameObject.AddComponent<AudioSource>(); voice.spatialBlend = 0; }
            if (npc && pc) { var to = pc.transform.position - npc.transform.position; to.y = 0; if (to.sqrMagnitude > 0.01f) npc.transform.rotation = Quaternion.LookRotation(to); if (to.sqrMagnitude > 0.01f) pc.transform.rotation = Quaternion.LookRotation(-to); }
            Show(c.lines[0]);
            return true;
        }

        void Show(Line l)
        {
            StopVoice();
            selectedChoice = 0;
            line = l; shown = Time.unscaledTime;
            var f = Path.Combine(Application.streamingAssetsPath, "Voice", $"{conv.id}_{l.id}.mp3"); if (File.Exists(f)) StartCoroutine(Voice(f, voiceTake));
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

        void StopVoice()
        {
            voiceTake++;
            if (!voice) return;
            voice.Stop();
            if (voice.clip) Destroy(voice.clip);
            voice.clip = null;
        }

        void OnDestroy() => StopVoice();

        IEnumerator Voice(string f, int take)
        {
            using var req = UnityWebRequestMultimedia.GetAudioClip("file://" + f, AudioType.MPEG); yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success && line != null && take == voiceTake) { voice.clip = DownloadHandlerAudioClip.GetContent(req); voice.volume = GameState.Volume; voice.Play(); }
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
            line = null; StopVoice();
            var pc = GameBootstrap.Instance ? GameBootstrap.Instance.Player : null; if (pc) { pc.InputLocked = wasInputLocked; pc.LookLocked = wasLookLocked; if (pc.animator) pc.animator.SetBool("Talk", false); }
            var na = other ? other.GetComponentInChildren<Animator>() : null; if (na) na.SetBool("Talk", false);
            if (pc && pc.TryGetComponent<PlayerWeapons>(out var weapons)) weapons.SuppressDialogueFire();
            if (useEyeView && pc && cam)
            {
                var f = cam.transform.forward;
                pc.Yaw = Mathf.Repeat(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 360);
                pc.Pitch = -Mathf.Asin(Mathf.Clamp(f.y, -1, 1)) * Mathf.Rad2Deg;
            }
            if (brain) brain.enabled = brainWasEnabled;
            var d = done; done = null; d?.Invoke(lastFlag);
        }

        // Test hook: advance (choice < 0) or pick a choice (1-based).
        public string TestNext(int choice) { if (line == null) return "no dialogue"; var was = $"{line.speaker}: {Missions.Expand(line.text)}"; if (choice > 0 && line.choices != null && choice <= line.choices.Length) Pick(line.choices[choice - 1]); else if (line.choices == null || line.choices.Length == 0) Advance(); return was; }

        void Update()
        {
            if (line == null) return;
            if (useEyeView && GameInput.Look != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var delta = GameInput.ReadLookDelta(Time.unscaledDeltaTime) * GameState.Sensitivity;
                glance.x = Mathf.Clamp(glance.x + delta.x, -38, 38);
                glance.y = Mathf.Clamp(glance.y + (GameState.InvertY ? delta.y : -delta.y), -24, 24);
            }
            if (Time.unscaledTime - shown <= .25f) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool confirm = GameInput.Interact != null && GameInput.Interact.WasPressedThisFrame();
            if (line.choices != null && line.choices.Length > 0)
            {
                int count = line.choices.Length;
                if (kb != null)
                    for (int i = 0; i < Mathf.Min(count, 4); i++)
                        if (kb[Key.Digit1 + i].wasPressedThisFrame || kb[Key.Numpad1 + i].wasPressedThisFrame) { Pick(line.choices[i]); return; }
                if ((kb != null && kb.downArrowKey.wasPressedThisFrame) || (pad != null && pad.dpad.down.wasPressedThisFrame))
                    selectedChoice = (selectedChoice + 1) % count;
                if ((kb != null && kb.upArrowKey.wasPressedThisFrame) || (pad != null && pad.dpad.up.wasPressedThisFrame))
                    selectedChoice = (selectedChoice + count - 1) % count;
                if (confirm || (kb != null && kb.enterKey.wasPressedThisFrame)) Pick(line.choices[selectedChoice]);
            }
            else if (confirm || (kb != null && kb.spaceKey.wasPressedThisFrame) ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)) Advance();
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
            // Stay at the player's eyes for first-person conversations, including player replies.
            if (useEyeView && pc.cameraTarget)
            {
                eye = pc.cameraTarget.position;
                target = other.transform.position + Vector3.up * 1.6f;
            }
            else
            {
                var pivot = listener.position + Vector3.up * 1.55f;
                var offset = eye - pivot;
                if (Physics.SphereCast(pivot, .13f, offset.normalized, out var hit, offset.magnitude,
                    Player.PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore))
                    eye = pivot + offset.normalized * Mathf.Max(0, hit.distance - .03f);
            }
            if ((target - eye).sqrMagnitude < .001f) return;
            var facing = Quaternion.LookRotation(target - eye);
            if (useEyeView) facing *= Quaternion.Euler(glance.y, glance.x, 0);
            cam.transform.SetPositionAndRotation(eye, Quaternion.Slerp(cam.transform.rotation, facing, 1 - Mathf.Exp(-(useEyeView ? 18 : 6) * Time.unscaledDeltaTime)));
        }

        void OnGUI()
        {
            if (line == null) return;
            float k = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); float W = Screen.width / k, H = 900;
            int count = line.choices?.Length ?? 0;
            float width = Mathf.Min(960, W - 32);
            float height = 146 + count * 28;
            var box = new Rect((W - width) / 2, H - height - 28, width, height);
            GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.88f); GUI.DrawTexture(box, Texture2D.whiteTexture); GUI.color = new Color(1f, 0.83f, 0.2f); GUI.DrawTexture(new Rect(box.x, box.y, box.width, 3), Texture2D.whiteTexture); GUI.color = Color.white;
            var name = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold }; name.normal.textColor = new Color(1f, 0.83f, 0.2f);
            var body = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true }; body.normal.textColor = Color.white;
            GUI.Label(new Rect(box.x + 24, box.y + 14, 600, 28), line.speaker, name);
            GUI.Label(new Rect(box.x + 24, box.y + 46, box.width - 48, 80), Missions.Expand(line.text), body);
            if (line.choices != null && line.choices.Length > 0)
            {
                var cs = new GUIStyle(GUI.skin.label) { fontSize = 18 }; cs.normal.textColor = new Color(0.6f, 0.95f, 1f);
                for (int i = 0; i < count; i++)
                {
                    var row = new Rect(box.x + 24, box.y + 103 + i * 28, box.width - 48, 26);
                    if (i == selectedChoice)
                    {
                        GUI.color = new Color(.20f, .32f, .38f, .9f);
                        GUI.DrawTexture(row, Texture2D.whiteTexture);
                        GUI.color = Color.white;
                    }
                    GUI.Label(row, $"  {i + 1}.  {line.choices[i].text}", cs);
                }
            }
            { var hint = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleRight }; hint.normal.textColor = new Color(1, 1, 1, 0.55f); GUI.Label(new Rect(box.xMax - 300, box.yMax - 34, 280, 24), count > 0 ? "↑↓ / D-pad  Select   ·   Interact  Confirm" : "Interact / Space  Continue", hint); }
        }
    }
}

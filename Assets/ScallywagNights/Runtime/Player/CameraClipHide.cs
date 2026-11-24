// When the third-person camera ends up inside somebody (a crowd, a bouncer at the rope line, a companion standing
// behind you), their mesh fills the screen from the inside: giant faces, letters off a T-shirt. Anyone whose body the
// camera is inside, or nearly inside, simply isn't drawn until the camera is clear of them again.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;

namespace ScallywagNights.Player
{
    [DefaultExecutionOrder(10000)]
    public class CameraClipHide : MonoBehaviour
    {
        readonly Dictionary<Actor, Renderer[]> cache = new Dictionary<Actor, Renderer[]>();
        readonly HashSet<Actor> hidden = new HashSet<Actor>();
        readonly List<Actor> scratch = new List<Actor>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install() { var go = new GameObject("CameraClipHide"); DontDestroyOnLoad(go); go.AddComponent<CameraClipHide>(); }

        void LateUpdate()
        {
            var cam = Camera.main; if (!cam) return; var c = cam.transform.position;
            scratch.Clear();
            foreach (var a in Actor.All)
            {
                if (!a || a.isPlayer) continue;
                var p = a.transform.position; float dx = p.x - c.x, dz = p.z - c.z;
                if (dx * dx + dz * dz > 9f) continue;
                // the body as a vertical capsule: feet to head, ~0.55 m around (a bit more for the big ones)
                float s = Mathf.Max(0.6f, a.transform.lossyScale.y);
                float horiz = Mathf.Sqrt(dx * dx + dz * dz), y = c.y - p.y;
                if (horiz < 0.62f * s && y > -0.3f && y < 2.1f * s) scratch.Add(a);
            }
            foreach (var a in scratch) if (!hidden.Contains(a)) { Set(a, true); hidden.Add(a); }
            if (hidden.Count > scratch.Count)
            {
                var gone = new List<Actor>(); foreach (var a in hidden) if (!scratch.Contains(a)) gone.Add(a);
                foreach (var a in gone) { if (a) Set(a, false); hidden.Remove(a); }
            }
        }

        void Set(Actor a, bool off)
        {
            if (!cache.TryGetValue(a, out var rs) || rs == null || rs.Length == 0 || rs[0] == null) cache[a] = rs = a.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rs) if (r) r.forceRenderingOff = off;
        }
    }
}

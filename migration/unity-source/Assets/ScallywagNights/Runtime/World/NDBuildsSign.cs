// A lit "NDBuilds" crown sign on the tallest skyscraper in New Miami (ties go to Brickell, then to the tower nearest
// the Scallywag Tower, so it reads from the Skydeck). Four faces, readable from every side of the city.
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.World
{
    public class NDBuildsSign : MonoBehaviour
    {
        public const string Text = "NDBuilds";
        public static Vector3 Position { get; private set; }

        void Start()
        {
            var w = WorldData.Load(); var wa = WorldAssets.Instance; if (w?.buildings == null || wa == null || wa.portBlue == null) return;
            var near = Landmarks.Instance && Landmarks.Instance.Tower ? Landmarks.Instance.Tower.position : w.SpawnPoint;
            BuildingInfo best = null;
            foreach (var b in w.buildings)
            {
                if (best == null || b.h > best.h + 0.01f) { best = b; continue; }
                if (Mathf.Abs(b.h - best.h) > 0.01f) continue;
                bool bBrickell = b.zone == 1, bestBrickell = best.zone == 1;
                if (bBrickell != bestBrickell) { if (bBrickell) best = b; continue; }
                if ((new Vector3(b.x, 0, b.z) - near).sqrMagnitude < (new Vector3(best.x, 0, best.z) - near).sqrMagnitude) best = b;
            }
            if (best == null) return;
            Position = new Vector3(best.x, best.h, best.z);
            transform.position = new Vector3(best.x, best.h + 0.5f, best.z);

            var tex = PixelFont.Texture(Text, new Color(0.25f, 0.95f, 1f), new Color(0.02f, 0.02f, 0.05f), 8, 2, true);
            var mat = new Material(wa.portBlue) { name = "NDBuilds Sign" }; mat.SetTexture("_UnlitColorMap", tex); mat.SetColor("_UnlitColor", Color.white * 3.2f);
            float half = 15f, height = 8f, width = height * tex.width / tex.height; width = Mathf.Min(width, half * 2 - 0.6f); height = width * tex.height / tex.width;
            for (int i = 0; i < 4; i++)
            {
                var face = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(face.GetComponent<Collider>()); face.name = "NDBuilds " + i;
                face.transform.SetParent(transform, false);
                var dir = Quaternion.Euler(0, i * 90, 0) * Vector3.forward;
                face.transform.localPosition = dir * half + Vector3.up * (height / 2 + 1.2f);
                face.transform.localRotation = Quaternion.LookRotation(-dir);   // quads face -forward: text reads from outside
                face.transform.localScale = new Vector3(width, height, 1);
                var r = face.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
            }
            // a dark steel frame the letters hang on
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(frame.GetComponent<Collider>()); frame.name = "NDBuilds Frame";
            frame.transform.SetParent(transform, false); frame.transform.localPosition = Vector3.up * 0.6f; frame.transform.localScale = new Vector3(half * 2 - 0.4f, 1.2f, half * 2 - 0.4f);
            if (wa.metalDark) frame.GetComponent<Renderer>().sharedMaterial = wa.metalDark;
            var glow = new GameObject("NDBuilds Glow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up * 4;
            glow.type = LightType.Point; glow.color = new Color(0.25f, 0.95f, 1f); glow.range = 40; glow.intensity = 3000;
            Debug.Log($"[ndbuilds] sign on building {best.id} ({best.h} m, zone {best.zone}) at {Position}");
        }
    }
}

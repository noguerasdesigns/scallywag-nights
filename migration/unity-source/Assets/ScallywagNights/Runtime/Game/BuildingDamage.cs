// Impact damage on buildings. Shots that hit a wall leave a mark. Overtown never repairs itself (canon), so marks there are
// permanent and travel with the save; everywhere else the city patches its walls within ten minutes.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.World;

namespace ScallywagNights.Game
{
    public static class BuildingDamage
    {
        public const int OvertownZone = 3, MaxPersistent = 400; public const float RepairSeconds = 600f;
        static Material mat; static Transform root;

        static Material Mat()
        {
            if (mat != null) return mat; var wa = WorldAssets.Instance; if (wa == null || wa.metalDark == null) return null;
            mat = new Material(wa.metalDark) { name = "Impact" }; mat.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.02f)); mat.SetFloat("_Smoothness", 0.1f); mat.SetFloat("_Metallic", 0f); return mat;
        }

        // Called for a bullet hit that didn't land on a person.
        public static void Mark(RaycastHit hit)
        {
            if (Mathf.Abs(hit.normal.y) > 0.6f || hit.collider == null) return;   // walls only: not ground, roofs or ceilings
            if (hit.collider.GetComponentInParent<Rigidbody>() || hit.collider.GetComponentInParent<Traffic.TrafficSystem>()) return;   // nothing that drives away
            bool overtown = WorldData.Load().Zone(hit.point.x, hit.point.z) == OvertownZone;
            var go = Spawn(hit.point, hit.normal, Random.Range(0.12f, 0.22f)); if (go == null) return;
            if (overtown) { var d = GameState.Damage; d.Add(new TagData { x = hit.point.x, y = hit.point.y, z = hit.point.z, nx = hit.normal.x, ny = hit.normal.y, nz = hit.normal.z }); if (d.Count > MaxPersistent) d.RemoveAt(0); }
            else Object.Destroy(go, RepairSeconds);
        }

        static GameObject Spawn(Vector3 p, Vector3 n, float size)
        {
            var m = Mat(); if (m == null) return null;
            if (root == null) root = new GameObject("Building Damage").transform;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(q.GetComponent<Collider>()); q.name = "Impact"; q.transform.SetParent(root, false);
            q.transform.SetPositionAndRotation(p + n * 0.012f, Quaternion.LookRotation(-n) * Quaternion.Euler(0, 0, Random.Range(0, 360f))); q.transform.localScale = Vector3.one * size;
            var r = q.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return q;
        }

        // After a load: put Overtown's damage back exactly where it was.
        public static void Restore()
        {
            if (root != null) Object.Destroy(root.gameObject); root = null;
            foreach (var t in GameState.Damage) Spawn(new Vector3(t.x, t.y, t.z), new Vector3(t.nx, t.ny, t.nz), 0.17f);
        }
        public static int Live => root == null ? 0 : root.childCount;
    }
}

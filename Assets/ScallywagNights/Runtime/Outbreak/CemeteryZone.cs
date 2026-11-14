// A resurrection site: low walls, rows of headstones, a mausoleum, and the Outlanders' resurrection rig (a coil pylon
// on scavenged med-tech crates). Built from code so the same component makes any site configured in OutbreakSettings
// (it is the reusable "cemetery prefab"). A ritual brings Outlanders to the rig; the rig charges with light, sound and
// sparks; when it fires, the graves open. Kill the ritualists or wreck the rig and the ritual fails.
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.World;
using ScallywagNights.Story;

namespace ScallywagNights.Outbreak
{
    public class CemeteryZone : MonoBehaviour
    {
        public CemeterySite site; public Vector3 Centre => transform.position;
        public readonly List<Vector3> graves = new List<Vector3>();
        public Actor rig; public bool RitualActive => ritual != null;
        Light glow; ParticleSystem sparks; AudioSource hum; Transform coil;

        public class Ritual { public float started, length; public readonly List<Brawler> ritualists = new List<Brawler>(); public int count; public System.Action<bool> done; public OutbreakManager.Outbreak outbreak; }
        Ritual ritual;

        public static CemeteryZone Build(CemeterySite s, Transform parent)
        {
            var go = new GameObject("Cemetery · " + s.displayName); go.transform.SetParent(parent, false);
            var p = Anchors.Ground(new Vector3(s.position.x, 0, s.position.y)); go.transform.position = p;
            var z = go.AddComponent<CemeteryZone>(); z.site = s; z.Dress(); return z;
        }

        Transform Box(string n, Vector3 local, Vector3 size, Material m, bool collide = true, Transform parent = null, PrimitiveType shape = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(shape); g.name = n; if (!collide) Destroy(g.GetComponent<Collider>()); g.transform.SetParent(parent ? parent : transform, false);
            g.transform.localPosition = local; g.transform.localScale = size; var r = g.GetComponent<Renderer>(); if (m) r.sharedMaterial = m; return g.transform;
        }
        static Material Lit(Material src, Color c, float smooth) { var m = new Material(src); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", smooth); return m; }

        void Dress()
        {
            var wa = WorldAssets.Instance; var baseM = wa ? (wa.concrete ? wa.concrete : wa.metalDark) : null; float R = site.radius;
            var stone = baseM ? Lit(baseM, new Color(0.42f, 0.42f, 0.4f), 0.2f) : null; var dark = baseM ? Lit(baseM, new Color(0.18f, 0.18f, 0.19f), 0.3f) : null;
            var earth = baseM ? Lit(baseM, new Color(0.16f, 0.13f, 0.1f), 0.05f) : null;
            // ground pad and a low perimeter wall with a gap at the front gate
            Box("Ground", new Vector3(0, 0.02f, 0), new Vector3(R * 2, 0.04f, R * 2), earth, false);
            foreach (var (pos, size) in new[] { (new Vector3(0, 0.5f, R), new Vector3(R * 2, 1f, 0.35f)), (new Vector3(-R, 0.5f, 0), new Vector3(0.35f, 1f, R * 2)), (new Vector3(R, 0.5f, 0), new Vector3(0.35f, 1f, R * 2)),
                                             (new Vector3(-R * 0.6f, 0.5f, -R), new Vector3(R * 0.8f, 1f, 0.35f)), (new Vector3(R * 0.6f, 0.5f, -R), new Vector3(R * 0.8f, 1f, 0.35f)) })
                Box("Wall", pos, size, stone);
            // headstones in rows (graves the dead climb out of sit just in front of each)
            var rnd = new System.Random(site.id.GetHashCode());
            for (float gz = -R + 3.5f; gz < R - 4f; gz += 3.2f)
                for (float gx = -R + 3f; gx < R - 2.5f; gx += 2.4f)
                {
                    if (Mathf.Abs(gx) < 3.2f && gz < 2f) continue;   // keep the path to the rig clear
                    float h = 0.7f + (float)rnd.NextDouble() * 0.5f; var t = Box("Headstone", new Vector3(gx, h / 2, gz), new Vector3(0.75f, h, 0.18f), rnd.NextDouble() < 0.5 ? stone : dark, false);
                    t.localRotation = Quaternion.Euler((float)rnd.NextDouble() * 8 - 4, (float)rnd.NextDouble() * 10 - 5, (float)rnd.NextDouble() * 10 - 5);
                    Box("Plot", new Vector3(gx, 0.05f, gz - 1.1f), new Vector3(0.9f, 0.06f, 1.8f), earth, false);
                    graves.Add(transform.TransformPoint(new Vector3(gx, 0, gz - 1.1f)));
                }
            // mausoleum at the back (the Drowned Crypt's is its vault entrance)
            var mz = Box("Mausoleum", new Vector3(0, 2.2f, R - 3.2f), new Vector3(6f, 4.4f, 4.2f), stone);
            Box("Mausoleum Roof", new Vector3(0, 4.7f, R - 3.2f), new Vector3(6.8f, 0.6f, 5f), dark);
            Box("Mausoleum Door", new Vector3(0, 1.4f, R - 5.32f), new Vector3(1.8f, 2.8f, 0.05f), dark, false);
            // the resurrection rig: crates of stolen med-tech under a coil pylon
            var rigRoot = new GameObject("Resurrection Rig").transform; rigRoot.SetParent(transform, false); rigRoot.localPosition = new Vector3(0, 0, 1.5f);
            Box("Crate", new Vector3(-0.9f, 0.4f, 0), new Vector3(1.2f, 0.8f, 0.9f), dark, true, rigRoot); Box("Crate", new Vector3(0.9f, 0.35f, 0.2f), new Vector3(1.0f, 0.7f, 0.8f), dark, true, rigRoot);
            Box("Pylon", new Vector3(0, 1.6f, 0), new Vector3(0.35f, 3.2f, 0.35f), dark, true, rigRoot);
            coil = Box("Coil", new Vector3(0, 3.3f, 0), new Vector3(1.1f, 0.5f, 1.1f), wa ? wa.hologram : null, false, rigRoot, PrimitiveType.Sphere);
            rig = rigRoot.gameObject.AddComponent<Actor>(); rig.Setup("resurrection-rig", Factions.Outlanders, 160);
            rig.onDied = from => { if (ritual != null) Interrupt(from != null && from.isPlayer ? "The rig is wrecked" : "The rig went down"); Sparks(40); };
            var lg = new GameObject("Rig Light"); lg.transform.SetParent(rigRoot, false); lg.transform.localPosition = new Vector3(0, 3.6f, 0);
            glow = lg.AddComponent<Light>(); glow.type = LightType.Point; glow.color = new Color(0.4f, 1f, 0.55f); glow.range = 18; glow.lightUnit = UnityEngine.Rendering.LightUnit.Lumen; glow.intensity = 0; glow.shadows = LightShadows.None; lg.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            sparks = MakeSparks(rigRoot, wa ? wa.hologram : null);
            hum = rigRoot.gameObject.AddComponent<AudioSource>(); hum.spatialBlend = 1; hum.maxDistance = 60; hum.rolloffMode = AudioRolloffMode.Linear; hum.loop = true; hum.clip = Sfx.Tone(55f, 2f);
        }

        static ParticleSystem MakeSparks(Transform parent, Material mat)
        {
            var go = new GameObject("Rig Sparks"); go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3(0, 3.3f, 0);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.duration = 1; main.loop = true; main.startLifetime = 0.6f; main.startSpeed = 4f; main.startSize = 0.08f; main.maxParticles = 200; main.startColor = new Color(0.5f, 1f, 0.6f); main.gravityModifier = 0.6f;
            var em = ps.emission; em.rateOverTime = 0; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>(); if (mat) r.sharedMaterial = mat; return ps;
        }
        public void Sparks(int n) { if (sparks) sparks.Emit(n); }

        // Outlanders walk in from the edge of the grounds and stand round the rig while it charges.
        public Ritual BeginRitual(int count, float seconds, OutbreakManager.Outbreak o, System.Action<bool> done)
        {
            if (ritual != null) return ritual;
            if (rig.dead) rig.Setup("resurrection-rig", Factions.Outlanders, 160);
            ritual = new Ritual { started = Time.time, length = seconds, count = count, done = done, outbreak = o };
            if (OutbreakManager.PlayerNear(Centre, 200))
            {
                string[] ids = { "outlander1", "outlander2", "outlander3", "outlander4" };
                for (int i = 0; i < 4; i++)
                {
                    var from = transform.TransformPoint(Quaternion.Euler(0, i * 90 + 45, 0) * Vector3.forward * (site.radius + 6));
                    var b = Brawler.Spawn(ids[i], Anchors.Footway(from), i * 90, Factions.Outlanders, transform); if (b == null) continue;
                    b.walkTo = transform.TransformPoint(new Vector3(0, 0, 1.5f) + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 2.6f);
                    b.enemies.Add(Factions.Undead); b.passive = false; ritual.ritualists.Add(b);
                }
            }
            if (hum) hum.Play();
            return ritual;
        }

        public void Interrupt(string why)
        {
            if (ritual == null) return; var r = ritual; ritual = null; if (hum) hum.Stop(); if (glow) glow.intensity = 0;
            foreach (var b in r.ritualists) if (b && !b.Dead) b.walkTo = transform.position + Random.insideUnitSphere.normalized * 60;   // they scatter
            GameState.ShowBanner($"RITUAL STOPPED · {site.displayName} · {why}", 4); r.done?.Invoke(false);
        }

        void Update()
        {
            if (coil) coil.Rotate(0, (ritual != null ? 220 : 15) * Time.deltaTime, 0);
            if (ritual == null) return;
            float t = Mathf.Clamp01((Time.time - ritual.started) / ritual.length);
            if (glow) glow.intensity = Mathf.Lerp(200, 4500, t) * (0.75f + 0.25f * Mathf.Sin(Time.time * 18));
            if (hum) hum.pitch = 0.6f + t * 1.4f;
            if (Random.value < t * 0.5f) Sparks(2);
            // the ritual needs its people: if they're there and all dead, it fails
            if (ritual.ritualists.Count > 0) { bool any = false; foreach (var b in ritual.ritualists) if (b && !b.Dead) any = true; if (!any) { Interrupt("The ritualists are dead"); return; } }
            if (t >= 1) { var r = ritual; ritual = null; if (hum) hum.Stop(); if (glow) glow.intensity = 600; Sparks(120); r.done?.Invoke(true); foreach (var b in r.ritualists) if (b && !b.Dead) b.passive = false; }
        }

        // A free grave not right under the player's nose, for the next body to climb out of.
        public Vector3 GraveSpot(int i) => graves.Count == 0 ? Centre + Random.insideUnitSphere.normalized * 4 : graves[(i * 7 + Random.Range(0, graves.Count)) % graves.Count];
        public float RitualProgress => ritual == null ? 0 : Mathf.Clamp01((Time.time - ritual.started) / ritual.length);
    }
}

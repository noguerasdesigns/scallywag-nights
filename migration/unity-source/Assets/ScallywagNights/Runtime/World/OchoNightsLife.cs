// Ocho Nights, alive: the show (moving heads, LED floor and wall, neon, strobes, washes) follows the club's music by
// reading the playing AudioSource's spectrum (read only: playback, track order, clips and volume are never touched),
// and the people: a crowd that dances, drinks at the bar, talks in groups, sits in the lounge and VIP, uses the
// restrooms, queues outside and goes home; bartenders who serve, a DJ at the decks, security on the door and the VIP
// rope, a host, a coat-check attendant and a cleaner. Procedural posing (sitting, holding and drinking, DJ hands on the
// decks, head nods) layers on the game's existing animations without changing the shared animator controller.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    // A door leaf hinged at its origin that swings open for anyone close (the player, the club's people).
    internal sealed class AutoDoor : MonoBehaviour
    {
        public float swing = 95; float open; Quaternion closed; bool init;
        internal static readonly List<Vector3> Visitors = new();   // world positions of people walking this frame (filled by ClubLife)
        void Update()
        {
            if (!init) { closed = transform.localRotation; init = true; }
            var centre = transform.TransformPoint(new Vector3(-.43f, 1, 0));
            bool near = false;
            var gb = GameBootstrap.Instance; if (gb && gb.Player && (gb.Player.transform.position - centre).sqrMagnitude < 1.7f * 1.7f) near = true;
            if (!near) foreach (var v in Visitors) if ((v - centre).sqrMagnitude < 1.5f * 1.5f) { near = true; break; }
            if (!near) foreach (var v in SkyResidences.Walkers()) if ((v - centre).sqrMagnitude < 1.5f * 1.5f) { near = true; break; }
            open = Mathf.MoveTowards(open, near ? 1 : 0, Time.deltaTime * (near ? 2.4f : 1.2f));
            transform.localRotation = closed * Quaternion.Euler(0, swing * Mathf.SmoothStep(0, 1, open), 0);
        }
    }

    // Layered posing on top of whatever the animator plays: sit, hold a drink and sip it, DJ hands on the decks, nod.
    internal sealed class HumanPoser : MonoBehaviour
    {
        public float seatHeight = -1, kneeForward = .42f, footHeight = 0, recline = 0;   // seatHeight < 0: standing
        public bool dj, nod, wipe; public Vector3[] decks; public Vector3 wipeAt;
        public GameObject glass; public float drinkEvery = 10; float nextDrink, drinkT = -1;
        Animator an; SkinnedMeshRenderer skin; Transform hips, spine, chest, head, rUpper, rLower, rHand, rFinger, lUpper, lLower, lHand, lThigh, lShin, lFoot, rThigh, rShin, rFoot;
        Seat reserved; Transform reservationOwner; int reservedSlot;
        readonly List<(Transform t, Quaternion q)> saved = new(); Vector3 hipsSaved; bool posed;

        void Start()
        {
            an = GetComponentInChildren<Animator>(); if (!an || !an.isHuman) { enabled = false; return; }
            skin = GetComponentInChildren<SkinnedMeshRenderer>();
            Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
            hips = B(HumanBodyBones.Hips); spine = B(HumanBodyBones.Spine); chest = B(HumanBodyBones.Chest) ?? spine; head = B(HumanBodyBones.Head);
            rUpper = B(HumanBodyBones.RightUpperArm); rLower = B(HumanBodyBones.RightLowerArm); rHand = B(HumanBodyBones.RightHand); rFinger = B(HumanBodyBones.RightMiddleProximal);
            lUpper = B(HumanBodyBones.LeftUpperArm); lLower = B(HumanBodyBones.LeftLowerArm); lHand = B(HumanBodyBones.LeftHand);
            lThigh = B(HumanBodyBones.LeftUpperLeg); lShin = B(HumanBodyBones.LeftLowerLeg); lFoot = B(HumanBodyBones.LeftFoot);
            rThigh = B(HumanBodyBones.RightUpperLeg); rShin = B(HumanBodyBones.RightLowerLeg); rFoot = B(HumanBodyBones.RightFoot);
            nextDrink = Time.time + Random.Range(2f, drinkEvery);
        }
        void Update()
        {
            Restore();
            if (GetComponent<ScallywagNights.Player.PlayerController>()) return;
            if (seatHeight < 0) { if (reserved) reserved.Release(reservationOwner ? reservationOwner : transform); reserved = null; return; }
            if (reserved && (reserved.Position(reservedSlot) - (transform.position + Vector3.up * seatHeight)).sqrMagnitude > 1.2f) { reserved.Release(reservationOwner ? reservationOwner : transform); reserved = null; }
            if (reserved) return;
            float distance = .65f * .65f; Seat closest = null; int slot = -1;
            foreach (var seat in Seat.Active) for (int i = 0; i < seat.Capacity; i++)
            {
                float d = (seat.Position(i) - (transform.position + Vector3.up * seatHeight)).sqrMagnitude;
                if (d >= distance) continue;
                var occupant = seat.Occupant(i);
                if (occupant && (occupant == transform || transform.IsChildOf(occupant))) { reserved = seat; reservationOwner = occupant; reservedSlot = i; return; }
                if (occupant) continue;
                closest = seat; slot = i; distance = d;
            }
            if (closest && closest.TryClaim(transform, slot)) { reserved = closest; reservationOwner = transform; reservedSlot = slot; }
        }
        void OnDisable() { Restore(); if (reserved) reserved.Release(reservationOwner ? reservationOwner : transform); reserved = null; }
        void Restore()
        {
            if (!posed) return;
            foreach (var (t, q) in saved) if (t) t.localRotation = q;
            if (hips) hips.localPosition = hipsSaved; saved.Clear(); posed = false;
        }
        void Save(Transform t) { if (t) saved.Add((t, t.localRotation)); }

        void LateUpdate()
        {
            if (!an || !hips || !an.enabled) return;
            if (skin && !skin.isVisible) { PlaceGlass(0); return; }
            saved.Clear(); hipsSaved = hips.localPosition; posed = true;
            foreach (var t in new[] { hips, spine, chest, head, rUpper, rLower, rHand, lUpper, lLower, lHand, lThigh, lShin, lFoot, rThigh, rShin, rFoot }) Save(t);
            var root = transform; var fwd = root.forward; var right = root.right; var up = Vector3.up; float s = Mathf.Max(.5f, root.lossyScale.y);

            if (seatHeight >= 0)
            {   // sitting: pelvis down onto the seat, knees forward, feet on the floor (or the stool's footrest)
                var hp = hips.position; float baseY = root.position.y;
                hips.position = new Vector3(hp.x, baseY + seatHeight + .1f * s, hp.z) - fwd * .06f;
                foreach (var (thigh, shin, foot, side) in new[] { (lThigh, lShin, lFoot, -1f), (rThigh, rShin, rFoot, 1f) })
                {
                    if (!thigh || !shin || !foot) continue;
                    var ankle = new Vector3(thigh.position.x, baseY + footHeight + .08f * s, thigh.position.z) + fwd * kneeForward * s + right * side * .03f;
                    var footRot = Quaternion.LookRotation(fwd, up) * Quaternion.Inverse(Quaternion.LookRotation(root.forward, up)) * foot.rotation;
                    Solve(thigh, shin, foot, ankle, fwd + up * .2f);
                    foot.rotation = footRot;
                }
                if (spine) spine.rotation = Quaternion.AngleAxis(-6 - recline, right) * spine.rotation;
            }
            float beat = ClubShow.Pulse;
            if (nod && head) head.rotation = Quaternion.AngleAxis(9 * beat, right) * head.rotation;
            if (dj && decks != null && decks.Length >= 2 && lHand && rHand)
            {
                if (chest) chest.rotation = Quaternion.AngleAxis(5 * beat, right) * chest.rotation;
                if (head) head.rotation = Quaternion.AngleAxis(12 * beat + 6, right) * head.rotation;
                float t = Time.time;
                var lt = decks[0] + new Vector3(Mathf.Sin(t * 2.1f) * .04f, .02f + .03f * Mathf.Max(0, Mathf.Sin(t * 1.3f)), Mathf.Cos(t * 1.7f) * .03f);
                bool handUp = ClubShow.Drop && Mathf.Sin(t * .9f) > .4f;
                var rt = handUp ? head.position + up * .35f + fwd * .15f + right * .2f : decks[decks.Length > 2 ? 1 : 1] + new Vector3(Mathf.Sin(t * 3.3f) * .05f, .015f, 0);
                Solve(lUpper, lLower, lHand, lt, -right - up * .6f);
                Solve(rUpper, rLower, rHand, rt, right - up * .6f);
            }
            else if (wipe && rHand)
            {
                float t = Time.time * 5; var target = wipeAt + new Vector3(Mathf.Cos(t) * .12f, .02f, Mathf.Sin(t) * .1f);
                Solve(rUpper, rLower, rHand, target, right - up);
            }
            float w = 0;
            if (glass && rHand)
            {   // hold the drink at chest height; now and then bring it up and sip
                if (drinkT < 0 && Time.time > nextDrink) drinkT = 0;
                if (drinkT >= 0) { drinkT += Time.deltaTime; w = drinkT < .5f ? drinkT / .5f : drinkT < 1.7f ? 1 : 1 - (drinkT - 1.7f) / .5f; if (drinkT > 2.2f) { drinkT = -1; w = 0; nextDrink = Time.time + Random.Range(drinkEvery * .6f, drinkEvery * 1.4f); } }
                var holdAt = (chest ? chest.position : hips.position + up * .35f * s) + fwd * .28f * s + right * .16f * s - up * .12f * s;
                var mouth = (head ? head.position : holdAt + up * .4f) + fwd * .1f * s - up * .06f * s;
                Solve(rUpper, rLower, rHand, Vector3.Lerp(holdAt, mouth, Mathf.SmoothStep(0, 1, w)), right - up * .4f);
            }
            PlaceGlass(w);
        }

        void PlaceGlass(float w)
        {
            if (!glass || !rHand) return;
            var palm = rFinger ? Vector3.Lerp(rHand.position, rFinger.position, .55f) : rHand.position;
            var fwd = transform.forward;
            glass.transform.SetPositionAndRotation(palm - Vector3.up * .055f, Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(-35 * w, 0, 0));
        }

        // two-bone IK: rotates root and mid so that end reaches target, bending towards hint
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

    // Hooks for missions: the DJ is a nightlife contact (the drug-trade storyline can subscribe here).
    public static class ClubContacts
    {
        public static event System.Action<string, string, int> DjTalked;   // club id, DJ name, conversation count
        internal static void Talked(string club, string dj, int n) => DjTalked?.Invoke(club, dj, n);
    }

    // The show: reads the music, drives the lights.
    internal sealed class ClubShow : MonoBehaviour
    {
        internal static float Pulse, Energy; internal static bool Drop;   // shared with the posers (DJ, nodding heads)
        ClubVenue venue; ClubLayout L;
        readonly float[] spec = new float[512];
        float bassAvg = .02f, bassMax = .05f, fastE, slowE = -1, lastBeat, beatPhase, beatLen = .5f; int beats; float dropUntil, nextDrop;
        Material wallMat; readonly List<Material> tileMats = new(); readonly List<(Material m, Color c)> neonMats = new(); readonly List<Material> beamMats = new();
        readonly List<Material> strobeMats = new();
        float[] pan, tilt; readonly System.Random rnd = new(7); Vector3[] ballyTargets;
        static readonly Color[] Palette = { new Color(1f, .5f, .08f), new Color(0f, .85f, .75f), new Color(1f, .15f, .6f), new Color(1f, .82f, .55f), new Color(.55f, .2f, 1f) };
        float flickerUntil; int flickerSign = -1;

        internal void Setup(ClubVenue v, ClubLayout layout)
        {
            venue = v; L = layout;
            var ledTex = Resources.Load<Texture2D>("Bodega/led_wall");
            wallMat = Unlit("club LED wall", ledTex);
            foreach (var r in L.ledWall) Swap(r, "led_wall", wallMat);
            foreach (var r in L.floorTiles) { var m = Unlit("club floor tile", null); tileMats.Add(m); Swap(r, "led_face", m); }
            foreach (var (_, face) in L.strobes) if (face) { var m = Unlit("club strobe", null); strobeMats.Add(m); Swap(face, "led_face", m); }
            foreach (var r in L.neon)
            {
                var ms = r.materials;   // per-renderer copies: the kit's shared materials stay as they are
                foreach (var m in ms) if (m.HasProperty("emissiveFactor")) neonMats.Add((m, m.GetColor("emissiveFactor")));
            }
            foreach (var mv in L.movers) if (mv.beam) beamMats.Add(mv.beam.sharedMaterial);
            pan = new float[L.movers.Count]; tilt = new float[L.movers.Count]; ballyTargets = new Vector3[L.movers.Count];
        }
        static Material Unlit(string name, Texture2D tex)
        {
            var m = new Material(Shader.Find("HDRP/Unlit")) { name = name };
            if (tex) m.SetTexture("_UnlitColorMap", tex);
            m.SetColor("_UnlitColor", Color.black); HDMaterial.ValidateMaterial(m); return m;
        }
        static void Swap(Renderer r, string match, Material m)
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.StartsWith(match)) ms[i] = m;
            r.sharedMaterials = ms;
        }
        static float Exposure => 1.2f * Mathf.Pow(2, BodegaInterior.ClubEV);   // unlit colours are scene-referred: lift them to the club's exposure

        void Analyse(float dt)
        {
            var src = venue ? venue.MusicSource : null;
            float bass = 0, mid = 0, high = 0;
            if (src && src.isPlaying && src.clip)
            {
                src.GetSpectrumData(spec, 0, FFTWindow.BlackmanHarris);   // reading only
                for (int i = 1; i < 7; i++) bass += spec[i];
                for (int i = 7; i < 60; i++) mid += spec[i];
                for (int i = 60; i < 260; i++) high += spec[i];
            }
            float t = Time.time;
            if (bass + mid < 1e-5f)
            {   // silent (volume down, still loading): keep time from the club's tempo
                float bl = 60f / Mathf.Max(60, venue ? venue.bpm : 124);
                if (t - lastBeat >= bl) { lastBeat = t; beats++; }
                beatLen = bl; Energy = Mathf.Lerp(Energy, .5f, dt);
            }
            else
            {
                bassMax = Mathf.Max(bassMax * (1 - dt * .15f), bass); bassAvg = Mathf.Lerp(bassAvg, bass, dt * 2.2f);
                float n = bass / Mathf.Max(1e-5f, bassMax);
                if (n > .62f && bass > bassAvg * 1.25f && t - lastBeat > .27f)
                {
                    float gap = t - lastBeat; if (gap < 1.2f) beatLen = Mathf.Lerp(beatLen, gap, .25f);
                    lastBeat = t; beats++;
                }
                else if (t - lastBeat > beatLen * 1.6f && t - lastBeat < 3) { lastBeat += beatLen; beats++; }   // keep the groove through breakdowns
                float e = (bass * 2 + mid + high * 3);
                if (slowE < 0) { slowE = fastE = e; }
                fastE = Mathf.Lerp(fastE, e, dt * 1.5f); slowE = Mathf.Lerp(slowE, e, dt * .06f);
                Energy = Mathf.Clamp01(Mathf.Lerp(Energy, .5f * fastE / Mathf.Max(1e-5f, slowE), dt * 3));
                // a drop: the music gets markedly fuller than it has been for the last half minute; strobes get a few seconds, then rest
                if (fastE > slowE * 1.45f && t > nextDrop) { dropUntil = t + 4; nextDrop = t + 25; }
            }
            beatPhase = Mathf.Clamp01((t - lastBeat) / Mathf.Max(.2f, beatLen));
            float p = Mathf.Exp(-beatPhase * 5f);
            Pulse = GameState.ReduceFlashing ? Mathf.Lerp(Pulse, .35f + .3f * p, dt * 4) : p;
            Drop = t < dropUntil;
        }

        void Update()
        {
            var cam = Camera.main; if (!cam || L == null) return;
            var gb = GameBootstrap.Instance; var eye = gb && gb.Player ? gb.Player.transform.position : cam.transform.position;
            bool near = (transform.position - eye).sqrMagnitude < 45 * 45;
            foreach (var mv in L.movers) if (mv.light && mv.light.enabled != near) mv.light.enabled = near;
            foreach (var l in L.washes) if (l && l.enabled != near) l.enabled = near;
            foreach (var l in L.house) if (l && l.enabled != near) l.enabled = near;
            if (L.ledGlow) L.ledGlow.enabled = near;
            var local = transform.InverseTransformPoint(eye);
            foreach (var l in L.restroomLights) if (l) l.enabled = near && (transform.TransformPoint(l.transform.localPosition) - eye).sqrMagnitude < 9 * 9;
            if (!near) return;
            float dt = Time.deltaTime, t = Time.time; Analyse(dt);
            bool calm = GameState.ReduceFlashing; float ex = Exposure;
            int scene = (beats / 32) % 4, step = beats; var pal = Palette;
            Color C(int k) => pal[((k % pal.Length) + pal.Length) % pal.Length];

            // ---- moving heads
            for (int i = 0; i < L.movers.Count; i++)
            {
                var (yoke, head, light, beam) = L.movers[i]; if (!head) continue;
                Vector3 aim; var fc = L.floorCentre;
                switch (scene)
                {
                    case 0: aim = fc + new Vector3(Mathf.Sin(t * .7f + i * 1.1f) * 2.6f, 0, Mathf.Cos(t * .45f + i * 1.7f) * 1.8f); break;
                    case 1: { float a = t * 1.1f + i * Mathf.PI / 3; aim = fc + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.4f; break; }
                    case 2: aim = fc + new Vector3((i % 3 - 1) * 2.4f + Mathf.Sin(t * .3f) * .6f, 0, (i < 3 ? -1 : 1) * (1.2f + Mathf.Sin(t * .5f + i) * .8f)); aim.y = 1.4f; break;
                    default:
                        if (beatPhase < .05f || ballyTargets[i] == Vector3.zero) ballyTargets[i] = fc + new Vector3((float)(rnd.NextDouble() - .5) * 5, 0, (float)(rnd.NextDouble() - .5) * 4);
                        aim = ballyTargets[i]; break;
                }
                var rig = yoke.parent; var d = rig.InverseTransformDirection(transform.TransformPoint(aim) - head.position);
                float wantPan = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, wantTilt = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                float rate = scene == 3 ? 9 : 3.5f;
                pan[i] = Mathf.LerpAngle(pan[i], wantPan, dt * rate); tilt[i] = Mathf.LerpAngle(tilt[i], wantTilt, dt * rate);
                yoke.localRotation = Quaternion.Euler(0, pan[i], 0); head.localRotation = Quaternion.Euler(tilt[i], 0, 0);
                var col = scene == 2 ? C(step / 4 + (i % 2)) : C(step / 8 + i);
                float chase = scene == 2 ? (((step + i) % 3 == 0) ? 1 : .25f) : 1;
                float k = (calm ? .75f + .2f * Pulse : .45f + .9f * Pulse) * chase;
                if (light) { light.color = col; light.intensity = 2600 * k; }
                if (i < beamMats.Count && beamMats[i]) beamMats[i].SetColor("_UnlitColor", col * (.011f * k) * ex);
            }
            // ---- LED floor
            int nx = Mathf.RoundToInt(L.floorSize.x), nz = Mathf.RoundToInt(L.floorSize.z);
            for (int i = 0; i < tileMats.Count; i++)
            {
                int ix = i / nz, iz = i % nz; float b; Color col;
                switch (scene)
                {
                    case 0: { float dd = new Vector2(ix - (nx - 1) / 2f, iz - (nz - 1) / 2f).magnitude, ring = beatPhase * 3.2f; b = Mathf.Exp(-Mathf.Abs(dd - ring) * 2.2f); col = C(step / 2 + (int)dd); break; }
                    case 1: b = ((ix + iz + step) % 2 == 0) ? Pulse : .12f; col = C(step / 4 + ((ix + iz) % 2)); break;
                    case 2: { int band = 4 + ix * 18; float e = 0; for (int q = band; q < band + 18; q++) e += spec[q]; b = Mathf.Clamp01(e * 9 / Mathf.Max(.01f, bassMax)) * (iz <= (int)(Energy * nz) ? 1 : .2f); col = C(ix); break; }
                    default: { int idx = (step % (nx * nz)); b = (ix * nz + iz) == idx ? 1 : ((ix * nz + iz + 1) % (nx * nz) == idx ? .5f : .1f); col = C(step / 6 + iz); break; }
                }
                if (calm) b = .25f + .5f * Mathf.Clamp01(b);
                var cur = tileMats[i].GetColor("_UnlitColor"); var want = col * (.01f + .06f * b) * ex;
                tileMats[i].SetColor("_UnlitColor", calm ? Color.Lerp(cur, want, dt * 3) : want);
            }
            // ---- LED wall behind the DJ: scrolling colour waves, tinted by the moment
            if (wallMat)
            {
                var off = wallMat.GetTextureOffset("_UnlitColorMap"); off.x += dt * (.04f + .25f * Energy); off.y = Mathf.Sin(t * .2f) * .1f;
                wallMat.SetTextureOffset("_UnlitColorMap", off);
                var tint = Color.Lerp(Color.white, C(step / 8), .55f);
                wallMat.SetColor("_UnlitColor", tint * (.025f + .035f * Pulse) * ex);
                if (L.ledGlow) { L.ledGlow.color = C(step / 8); L.ledGlow.intensity = 900 + 1500 * Pulse; }
            }
            // ---- strobes: only on the big moments, never with Reduce flashing
            bool fire = !calm && Drop && beatPhase < .06f && (step % 2 == 0);
            for (int i = 0; i < L.strobes.Count; i++)
            {
                var (sl, _) = L.strobes[i]; if (sl) sl.intensity = fire ? 3500 : 0;
                if (i < strobeMats.Count) strobeMats[i].SetColor("_UnlitColor", Color.white * (fire ? 1.5f : .002f) * ex);
            }
            // ---- wall washes: slow colour drift
            for (int i = 0; i < L.washes.Count; i++) { var l = L.washes[i]; if (!l) continue; l.color = Color.Lerp(C(i + step / 16), C(i + 1 + step / 16), .5f + .5f * Mathf.Sin(t * .2f + i)); l.intensity = 1100 + (calm ? 0 : 500 * Pulse); }
            // ---- neon: steady glow; now and then one sign buzzes (not with Reduce flashing)
            if (!calm && t > flickerUntil && rnd.NextDouble() < dt * .08) { flickerSign = rnd.Next(Mathf.Max(1, neonMats.Count)); flickerUntil = t + .45f; }
            for (int i = 0; i < neonMats.Count; i++)
            {
                var (m, c) = neonMats[i]; float k = (!calm && i == flickerSign && t < flickerUntil) ? (Mathf.PerlinNoise(t * 40, i) > .45f ? 1 : .15f) : 1;
                m.SetColor("emissiveFactor", c * k);
            }
            if (L.mirrorBall) L.mirrorBall.localRotation = Quaternion.Euler(0, t * 24, 0);
        }
    }

    // The people of Ocho Nights.
    internal sealed class ClubLife : MonoBehaviour
    {
        internal static readonly List<ClubLife> All = new();
        internal static IEnumerable<Vector3> Walkers() { foreach (var c in All) foreach (var a in c.agents) if (a.slot && a.act == Act.Walk) yield return a.slot.position; }

        enum Act { Spawning, Walk, Dance, BarSit, BarStand, Group, Seat, Restroom, Leave, Queue, Check }
        sealed class Agent
        {
            public Transform slot; public GameObject model; public Animator an; public HumanPoser poser; public Act act, next; public float until, waitT, speed = 1.25f, style;
            public List<Vector3> path = new(); public int pi; public ClubSeat seat; public int spot = -1; public List<Spot> spotList; public bool vip; public string id; public float talkSwap;
            public Vector3 restAt; public bool entering;
        }
        ClubVenue venue; ClubLayout L; BodegaInterior.Result res;
        readonly List<Agent> agents = new(); readonly List<Agent> queue = new();
        Agent dj, cleaner, coat, host, security, vipGuard; readonly List<Agent> bartenders = new();
        readonly Queue<Agent> toServe = new();
        System.Random rnd; float nextQueueStep, nextLeave, nextCrowdSchedule; int target; bool wasInside; int djTalks;
        static readonly int SpeedId = Animator.StringToHash("Speed"), DanceId = Animator.StringToHash("Dance"), StyleId = Animator.StringToHash("DanceStyle"), TalkId = Animator.StringToHash("Talk"), GroundedId = Animator.StringToHash("Grounded");
        string[] locals = { "ochoking1", "ochoking2", "ochoking3", "ochoking4", "twerker" };
        Transform people; Material holoMat;
        bool UpperCity => venue.data.id.StartsWith("skycity/", System.StringComparison.Ordinal);
        string DjName => UpperCity ? "DJ Nocturne" : "DJ Kandela";
        internal static bool TestInteract;   // the editor bridge's stand-in for pressing E
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetTestHooks() { TestInteract = false; }

        internal void Setup(ClubVenue v, ClubLayout layout, BodegaInterior.Result r)
        {
            venue = v; L = layout; res = r; rnd = new System.Random(v.data.seed * 13 + 5); All.Add(this);
            if (v.data.id.StartsWith("skycity/", System.StringComparison.Ordinal)) locals = CharacterCatalog.UpperCityCivilians;
            // The club's existing navigation anchors define exact furniture poses. Reuse
            // them as shared seats instead of leaving an independent occupancy table.
            foreach (var configured in GetComponentsInChildren<Seat>()) Destroy(configured);
            foreach (var spot in L.seats)
            {
                var anchor = new GameObject("Shared club seat").transform; anchor.SetParent(transform, false);
                anchor.localPosition = spot.p; anchor.localRotation = Quaternion.LookRotation(spot.facing);
                spot.shared = anchor.gameObject.AddComponent<Seat>();
                spot.shared.pose = spot.stool ? SeatPose.Stool : SeatPose.Sofa;
                spot.shared.positions = new[] { Vector3.up * spot.height };
            }
            people = new GameObject("People").transform; people.SetParent(transform, false);
            gameObject.AddComponent<ClubShow>().Setup(v, layout);
            v.CounterLocal = layout.counter;
            target = CrowdTarget();
            StartCoroutine(Populate());
        }
        void OnDestroy()
        {
            All.Remove(this);
            if (res != null) foreach (var m in res.owned) if (m) Destroy(m);
            if (holoMat) Destroy(holoMat);
        }

        // How full the club is: busier late at night and at weekends, quieter when the Ocho Kings are at odds with the player
        int CrowdTarget()
        {
            var now = WorldTimeManager.MiamiNow; int h = now.Hour;
            float hour = h >= 22 || h < 3 ? 1f : h >= 19 ? .75f : h < 6 ? .6f : .5f;
            float weekend = now.DayOfWeek is System.DayOfWeek.Friday or System.DayOfWeek.Saturday ? 1.15f : 1f;
            float popularity = 1.0f, faction = !UpperCity && GameState.Rep(Factions.OchoKings) < -30 ? .8f : 1f, events = GameState.Flag(UpperCity ? "skycity-nightlife-event" : "ocho-nights-event") ? 1.2f : 1f;
            return Mathf.Clamp(Mathf.RoundToInt(30 * hour * weekend * popularity * faction * events), 12, 34);
        }

        Vector3 W(Vector3 local) => transform.TransformPoint(local);
        Quaternion Face(Vector3 dirLocal) => transform.rotation * Quaternion.LookRotation(dirLocal.sqrMagnitude > 1e-6f ? dirLocal : Vector3.forward, Vector3.up);

        Agent Person(string id, Vector3 local, Vector3 facing, bool collider = true)
        {
            var cast = CharacterCatalog.Instance; if (cast == null || id == null) return null;
            var slot = new GameObject("Person").transform; slot.SetParent(people, false); slot.localPosition = local; slot.localRotation = Quaternion.LookRotation(facing.sqrMagnitude > 1e-6f ? facing : Vector3.forward);
            var go = cast.Spawn(id, slot.position, slot.rotation, slot); if (!go) { Destroy(slot.gameObject); return null; }
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.shadowCastingMode = ShadowCastingMode.Off;
            if (collider) { var c = slot.gameObject.AddComponent<CapsuleCollider>(); c.height = 1.75f; c.radius = .26f; c.center = new Vector3(0, .9f, 0); }
            var an = go.GetComponentInChildren<Animator>();
            if (an) { an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; an.speed = .9f + (float)rnd.NextDouble() * .2f; an.SetBool(GroundedId, true); }
            var a = new Agent { slot = slot, model = go, an = an, id = id, act = Act.Spawning, until = Time.time + .7f, style = (float)rnd.NextDouble() * 2 };
            a.poser = go.AddComponent<HumanPoser>();
            agents.Add(a); return a;
        }
        string Guest() => UpperCity ? locals[rnd.Next(locals.Length)] : rnd.NextDouble() < .35 ? locals[rnd.Next(locals.Length)] : rnd.NextDouble() < .08 ? "scallywag" : CharacterCatalog.StreetCivilians[rnd.Next(CharacterCatalog.StreetCivilians.Length)];

        GameObject Glass(string part)
        {
            var p = BodegaInterior.Get(part); if (p == null) return null;
            var g = new GameObject("drink"); g.transform.SetParent(people, true);
            g.AddComponent<MeshFilter>().sharedMesh = p.mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = p.mats; mr.shadowCastingMode = ShadowCastingMode.Off; return g;
        }
        static readonly string[] Drinks = { "glass_highball", "glass_rocks", "glass_martini", "beer_bottle", "glass_flute" };
        void GiveDrink(Agent a) { if (a.poser.glass) return; a.poser.glass = Glass(Drinks[rnd.Next(Drinks.Length)]); a.poser.drinkEvery = 8 + (float)rnd.NextDouble() * 8; }
        void TakeDrink(Agent a) { if (a.poser.glass) Destroy(a.poser.glass); a.poser.glass = null; }

        System.Collections.IEnumerator Populate()
        {
            yield return null; yield return null;
            var staff = UpperCity ? CharacterCatalog.UpperCityCivilians : CharacterCatalog.StreetCivilians;
            // staff first: they make the place work
            dj = Person("civ_ch33", L.djSpot, L.djFacing); if (dj != null) { dj.slot.name = DjName; dj.next = Act.Check; dj.poser.dj = true; dj.poser.decks = System.Array.ConvertAll(L.decks ?? new Vector3[0], W); }
            yield return null;
            foreach (var p in new[] { L.bartenderA, Vector3.Lerp(L.bartenderA, L.bartenderB, .6f) })
            { var b = Person(staff[(bartenders.Count * 7 + 3) % staff.Length], p, Vector3.left); if (b != null) { b.slot.name = "Bartender"; b.next = Act.Check; bartenders.Add(b); } yield return null; }
            security = Person(locals[1], L.security, L.securityFacing); if (security != null) { security.slot.name = UpperCity ? "Private security" : "Security (Ocho Kings)"; security.next = Act.Check; }
            vipGuard = Person(locals[2], L.vipGuard, L.vipGuardFacing); if (vipGuard != null) { vipGuard.slot.name = UpperCity ? "VIP private security" : "VIP security (Ocho Kings)"; vipGuard.next = Act.Check; }
            host = Person(staff[5], L.host, L.hostFacing); if (host != null) { host.slot.name = "Host"; host.next = Act.Check; }
            coat = Person(staff[11 % staff.Length], L.coatAttendant, L.coatFacing); if (coat != null) { coat.slot.name = "Coat check"; coat.next = Act.Check; }
            yield return null;
            cleaner = Person(staff[16 % staff.Length], L.cleanStops.Count > 0 ? L.cleanStops[0] : L.bartenderB, Vector3.forward); if (cleaner != null) { cleaner.slot.name = "Cleaner"; cleaner.next = Act.Check; }
            // the hologram dancer on her pedestal
            {
                var h = Person("twerker", L.holo, Vector3.back, false);
                if (h != null)
                {
                    h.slot.name = "Hologram dancer"; h.next = Act.Check; holoMat = HoloMaterial();
                    foreach (var smr in h.model.GetComponentsInChildren<SkinnedMeshRenderer>()) { var ms = smr.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = holoMat; smr.sharedMaterials = ms; }
                    if (h.an) { h.an.SetBool(DanceId, true); h.an.SetFloat(StyleId, 2f); }
                    h.poser.enabled = false; agents.Remove(h);
                    var hl = new GameObject("holo light"); hl.transform.SetParent(h.slot, false); hl.transform.localPosition = Vector3.up * .3f;
                    var l = hl.AddComponent<Light>(); l.type = LightType.Point; l.range = 2.5f; l.lightUnit = LightUnit.Lumen; l.intensity = 250; l.color = new Color(.2f, .9f, 1f); hl.AddComponent<HDAdditionalLightData>().volumetricDimmer = 0;
                }
            }
            // VIP: Ocho Kings and their guests, seated
            foreach (var s in L.seats) if (s.vip && rnd.NextDouble() < .85)
            {
                var a = Person(rnd.NextDouble() < .7 ? locals[rnd.Next(locals.Length)] : "scallywag", s.p, s.facing); if (a == null) continue;
                if (s.shared && !s.shared.TryClaim(a.slot, 0)) { Destroy(a.slot.gameObject); agents.Remove(a); continue; }
                a.vip = true; a.seat = s; s.taken = true; a.next = Act.Seat; a.until = Time.time + .7f; GiveDrink(a); yield return null;
            }
            // the room already busy when you walk in
            int n = 0;
            while (n < target)
            {
                var a = Person(Guest(), Vector3.zero, Vector3.forward); if (a == null) { yield return null; continue; }
                if (!PlaceInActivity(a, Choose(a, true))) { Destroy(a.slot.gameObject); agents.Remove(a); break; }
                n++; if (n % 2 == 0) yield return null;
            }
            // the line outside
            for (int k = 0; k < 5; k++) { var q = Person(Guest(), L.queue[k], Vector3.left); if (q != null) { q.act = Act.Spawning; q.next = Act.Queue; queue.Add(q); } yield return null; }
            nextQueueStep = Time.time + 12; nextLeave = Time.time + 25;
            venue.SetCrowd(agents.Count);
        }

        Material HoloMaterial()
        {
            var tex = new Texture2D(2, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = "holo scanlines" };
            for (int j = 0; j < 64; j++) { float v = (j % 4 < 2 ? 1f : .35f); for (int i = 0; i < 2; i++) tex.SetPixel(i, j, new Color(v, v, v, v)); }
            tex.Apply();
            var m = new Material(BodegaInterior.BeamMaterial()) { name = "hologram" };
            m.SetTexture("_UnlitColorMap", tex); m.SetTextureScale("_UnlitColorMap", new Vector2(1, 30));
            m.SetColor("_UnlitColor", new Color(.2f, .9f, 1f) * .06f * 1.2f * Mathf.Pow(2, BodegaInterior.ClubEV)); return m;
        }

        // ---------------------------------------------------------------- activities
        Act Choose(Agent a, bool initial)
        {
            if (a.vip) return rnd.NextDouble() < .6 ? Act.Seat : rnd.NextDouble() < .5 ? Act.Dance : Act.BarStand;
            double r = rnd.NextDouble();
            if (!initial && agents.Count > target + 2 && r < .25) return Act.Leave;
            if (r < .46) return Act.Dance;
            if (r < .64) return Act.BarSit;
            if (r < .7) return Act.BarStand;
            if (r < .84) return Act.Group;
            if (r < .93) return Act.Seat;
            return initial ? Act.Dance : Act.Restroom;
        }
        // picks a free place for the activity; false if none
        bool Reserve(Agent a, Act act, out Vector3 at, out Vector3 facing, out int node)
        {
            at = facing = Vector3.zero; node = 0;
            switch (act)
            {
                case Act.Dance: case Act.BarStand: case Act.Group:
                {
                    var list = act == Act.Dance ? L.danceSpots : act == Act.Group ? L.groupSpots : L.barSpots;
                    var free = new List<int>(); for (int i = 0; i < list.Count; i++) if (!list[i].taken) free.Add(i);
                    if (free.Count == 0) return false;
                    int k = free[rnd.Next(free.Count)]; var s = list[k]; s.taken = true; list[k] = s;
                    a.spot = k; a.spotList = list; at = s.p; node = s.node;
                    facing = act == Act.Dance ? DanceFacing(s.p) : s.facing; return true;
                }
                case Act.BarSit: case Act.Seat:
                {
                    var free = new List<ClubSeat>(); foreach (var s in L.seats) if (!s.taken && (!s.shared || !s.shared.Occupant(0)) && s.vip == a.vip && s.stool == (act == Act.BarSit)) free.Add(s);
                    if (free.Count == 0) return false;
                    var seat = free[rnd.Next(free.Count)]; if (seat.shared && !seat.shared.TryClaim(a.slot, 0)) return false; seat.taken = true; a.seat = seat; at = seat.p; facing = seat.facing; node = seat.node; return true;
                }
                case Act.Restroom:
                {
                    bool A = rnd.Next(2) == 0; node = A ? L.nRestroomAIn : L.nRestroomBIn; at = L.nodes[node] + new Vector3((float)(rnd.NextDouble() - .5) * .4f, 0, (float)rnd.NextDouble() * .4f); facing = Vector3.forward; return true;
                }
                case Act.Leave: node = L.nEntranceOut; at = L.street; facing = Vector3.left; return true;
            }
            return false;
        }
        Vector3 DanceFacing(Vector3 p)
        {   // most face the DJ; some turn to their neighbours
            var toDj = L.djSpot - p; toDj.y = 0;
            if (rnd.NextDouble() < .35) { float a = (float)rnd.NextDouble() * 360; return Quaternion.Euler(0, a, 0) * Vector3.forward; }
            return Quaternion.Euler(0, (float)(rnd.NextDouble() - .5) * 50, 0) * toDj.normalized;
        }
        void Release(Agent a)
        {
            if (a.seat != null) { if (a.seat.shared) a.seat.shared.Release(a.slot); a.seat.taken = false; a.seat = null; }
            if (a.spotList != null && a.spot >= 0) { var s = a.spotList[a.spot]; s.taken = false; a.spotList[a.spot] = s; }
            a.spotList = null; a.spot = -1;
            a.poser.seatHeight = -1; a.poser.wipe = false;
        }
        bool PlaceInActivity(Agent a, Act act)
        {
            if (!Reserve(a, act, out var at, out var facing, out _)) { if (act == Act.Dance) return false; return PlaceInActivity(a, Act.Dance); }
            a.slot.localPosition = at; a.slot.localRotation = Quaternion.LookRotation(facing); a.act = Act.Spawning; a.next = act; a.until = Time.time + .7f; return true;
        }
        void Begin(Agent a, Act act)
        {
            a.act = act; float now = Time.time;
            if (a.an) { a.an.SetFloat(SpeedId, 0); a.an.SetBool(DanceId, act == Act.Dance); a.an.SetBool(TalkId, act == Act.Group || act == Act.Seat || act == Act.BarSit); a.an.SetFloat(StyleId, a.style); }
            a.poser.nod = act == Act.BarSit || act == Act.BarStand || act == Act.Group || act == Act.Queue;
            switch (act)
            {
                case Act.Dance: a.until = now + Rand(40, 120); if (rnd.NextDouble() < .25) GiveDrink(a); else TakeDrink(a); break;
                case Act.BarSit: a.until = now + Rand(35, 90); a.poser.seatHeight = .8f; a.poser.kneeForward = .3f; a.poser.footHeight = .3f; toServe.Enqueue(a); break;
                case Act.BarStand: a.until = now + Rand(20, 45); toServe.Enqueue(a); break;
                case Act.Group: a.until = now + Rand(40, 100); GiveDrink(a); break;
                case Act.Seat: a.until = now + (a.vip ? Rand(90, 240) : Rand(50, 140)); a.poser.seatHeight = a.seat != null ? a.seat.height : .45f; a.poser.kneeForward = .45f; a.poser.footHeight = 0; if (rnd.NextDouble() < .7) GiveDrink(a); break;
                case Act.Restroom: a.until = now + Rand(12, 25); TakeDrink(a); break;
                case Act.Queue: a.until = float.MaxValue; break;
                case Act.Check: a.until = float.MaxValue; break;
            }
            a.talkSwap = now + Rand(4, 10);
        }
        float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        // a route along the aisles from where the agent is to the place it is going
        List<Vector3> Route(Vector3 from, int toNode, Vector3 to, bool vipFrom)
        {
            int start = 0; float bd = 1e9f;
            if (vipFrom) start = L.nVipIn;
            else for (int i = 0; i < L.nodes.Count; i++)
            {
                if (i == L.nVipIn) continue;
                float d = (L.nodes[i] - from).sqrMagnitude; if (d < bd) { bd = d; start = i; }
            }
            var prev = new int[L.nodes.Count]; for (int i = 0; i < prev.Length; i++) prev[i] = -2;
            var q = new Queue<int>(); q.Enqueue(start); prev[start] = -1;
            while (q.Count > 0) { int n = q.Dequeue(); if (n == toNode) break; foreach (var (a, b) in L.edges) { int m = a == n ? b : b == n ? a : -1; if (m >= 0 && prev[m] == -2) { prev[m] = n; q.Enqueue(m); } } }
            var path = new List<Vector3>();
            if (prev[toNode] != -2) { for (int n = toNode; n >= 0; n = prev[n]) path.Insert(0, L.nodes[n]); }
            path.Add(to); return path;
        }
        void Go(Agent a, Act act)
        {
            Release(a);
            if (!Reserve(a, act, out var at, out var facing, out var node)) { act = Act.Dance; if (!Reserve(a, act, out at, out facing, out node)) { a.until = Time.time + 5; return; } }
            bool vipFrom = L.vipArea.Contains(new Vector3(a.slot.localPosition.x, 1, a.slot.localPosition.z));
            a.path = Route(a.slot.localPosition, node, at, vipFrom); a.pi = 0; a.next = act; a.restAt = facing;
            a.act = Act.Walk; a.waitT = 0;
            if (a.an) { a.an.SetBool(DanceId, false); a.an.SetBool(TalkId, false); }
            a.poser.seatHeight = -1; a.poser.nod = false;
        }

        void Update()
        {
            if (L == null) return;
            float now = Time.time, dt = Time.deltaTime;
            if (Time.unscaledTime >= nextCrowdSchedule)
            {
                nextCrowdSchedule = Time.unscaledTime + 60f;
                target = CrowdTarget();
            }
            AutoDoor.Visitors.Clear();
            var gb = GameBootstrap.Instance; var player = gb && gb.Player ? gb.Player.transform.position : Vector3.zero;
            bool near = (transform.position - player).sqrMagnitude < 70 * 70;
            for (int i = agents.Count - 1; i >= 0; i--)
            {
                var a = agents[i]; if (!a.slot) { agents.RemoveAt(i); continue; }
                if (a.act == Act.Walk) { AutoDoor.Visitors.Add(a.slot.position); if (near) Walk(a, dt); continue; }
                if (a.act == Act.Spawning) { if (now >= a.until) Begin(a, a.next); continue; }
                if (a.an && now > a.talkSwap && a.act != Act.Dance && a.act != Act.Check) { a.an.SetBool(TalkId, !a.an.GetBool(TalkId)); a.talkSwap = now + Rand(4, 12); }
                if (a.act == Act.Dance && a.an && now > a.talkSwap) { a.style = Mathf.Clamp(a.style + Rand(-.6f, .6f), 0, 2); a.an.SetFloat(StyleId, a.style); a.talkSwap = now + Rand(12, 30); }
                if (a.act == Act.Queue || a.act == Act.Check) continue;
                if (now >= a.until && near)
                {
                    if (a.act == Act.Restroom) { Go(a, Choose(a, false)); continue; }
                    if (a.act == Act.Leave) { Remove(a); continue; }
                    if (a.vip && a.act != Act.Seat) { Go(a, Act.Seat); continue; }
                    Go(a, Choose(a, false));
                }
            }
            if (!near) return;
            Staff(now, dt, player);
            Queue(now);
            Interactions(gb, player);
            venue.SetCrowd(agents.Count);
        }

        void Walk(Agent a, float dt)
        {
            if (a.pi >= a.path.Count) { Arrive(a); return; }
            var p = a.slot.localPosition; var goal = a.path[a.pi]; goal.y = a.pi == a.path.Count - 1 ? goal.y : BodegaInteriorFloor;
            var to = goal - p; to.y = 0;
            if (to.magnitude < .12f) { a.pi++; if (a.pi >= a.path.Count) Arrive(a); return; }
            var dir = to.normalized;
            // wait for people in the way (the player included); step round them after a moment
            bool blocked = false; var wp = a.slot.position;
            foreach (var o in agents) { if (o == a || !o.slot) continue; var off = o.slot.position - wp; off.y = 0; if (off.sqrMagnitude < .45f && Vector3.Dot(off, transform.TransformDirection(dir)) > .1f) { blocked = true; break; } }
            var gb = GameBootstrap.Instance; if (!blocked && gb && gb.Player) { var off = gb.Player.transform.position - wp; off.y = 0; if (off.sqrMagnitude < .55f && Vector3.Dot(off, transform.TransformDirection(dir)) > .1f) blocked = true; }
            if (blocked) { a.waitT += dt; if (a.an) a.an.SetFloat(SpeedId, Mathf.MoveTowards(a.an.GetFloat(SpeedId), 0, dt * 6)); if (a.waitT < 1.8f) return; dir = (Quaternion.Euler(0, 60, 0) * dir); }
            else a.waitT = 0;
            float sp = a.speed; p += dir * sp * dt; p.y = Mathf.MoveTowards(p.y, goal.y, dt * .5f);
            a.slot.localPosition = p;
            a.slot.localRotation = Quaternion.RotateTowards(a.slot.localRotation, Quaternion.LookRotation(dir), 300 * dt);
            if (a.an) a.an.SetFloat(SpeedId, Mathf.MoveTowards(a.an.GetFloat(SpeedId), sp, dt * 5));
        }
        const float BodegaInteriorFloor = .041f;
        void Arrive(Agent a)
        {
            if (a.next == Act.Leave) { Remove(a); return; }
            var p = a.path.Count > 0 ? a.path[a.path.Count - 1] : a.slot.localPosition; a.slot.localPosition = p;
            if (a.restAt.sqrMagnitude > 0) a.slot.localRotation = Quaternion.LookRotation(a.restAt);
            if (a.entering) { a.entering = false; }
            Begin(a, a.next);
        }
        void Remove(Agent a) { Release(a); TakeDrink(a); agents.Remove(a); if (a.slot) Destroy(a.slot.gameObject); }

        // ---------------------------------------------------------------- staff
        float barNext; Agent serving; Vector3 barTarget; float cleanNext; int cleanIdx;
        void Staff(float now, float dt, Vector3 player)
        {
            // bartenders: the first free one walks to whoever is waiting, takes the order, hands over a drink
            for (int b = 0; b < bartenders.Count; b++)
            {
                var bt = bartenders[b]; if (bt == null || !bt.slot) continue;
                var p = bt.slot.localPosition;
                if (b == 0 && serving == null && toServe.Count > 0) { serving = toServe.Dequeue(); if (!agents.Contains(serving) || serving.slot == null) serving = null; else barTarget = new Vector3(L.bartenderA.x, p.y, Mathf.Clamp(serving.slot.localPosition.z, L.bartenderA.z, L.bartenderB.z)); barNext = 0; }
                Vector3 goal = b == 0 ? (serving != null ? barTarget : L.bartenderA + (L.bartenderB - L.bartenderA) * (.25f + .2f * Mathf.Sin(now * .1f))) : L.bartenderA + (L.bartenderB - L.bartenderA) * (.65f + .3f * Mathf.Sin(now * .13f + 1));
                var to = goal - p; to.y = 0;
                if (to.magnitude > .08f)
                {
                    p += to.normalized * Mathf.Min(to.magnitude, 1.1f * dt); bt.slot.localPosition = p;
                    bt.slot.localRotation = Quaternion.RotateTowards(bt.slot.localRotation, Quaternion.LookRotation(to.normalized), 360 * dt);
                    if (bt.an) { bt.an.SetFloat(SpeedId, 1.1f); bt.an.SetBool(TalkId, false); }
                }
                else
                {
                    if (bt.an) bt.an.SetFloat(SpeedId, 0);
                    bt.slot.localRotation = Quaternion.RotateTowards(bt.slot.localRotation, Quaternion.LookRotation(Vector3.left), 360 * dt);
                    if (b == 0 && serving != null)
                    {
                        if (barNext == 0) { barNext = now + 3.5f; if (bt.an) bt.an.SetBool(TalkId, true); if (serving.an) serving.an.SetBool(TalkId, true); }
                        else if (now > barNext) { if (serving.slot) GiveDrink(serving); serving = null; if (bt.an) bt.an.SetBool(TalkId, false); }
                    }
                }
            }
            // the cleaner works the tables and the bar ends, then takes the glasses to the back
            if (cleaner != null && cleaner.slot && L.cleanStops.Count > 0)
            {
                var stops = L.cleanStops; var p = cleaner.slot.localPosition;
                var goal = cleanIdx < stops.Count ? stops[cleanIdx] : L.nodes[L.nStaffIn];
                var to = goal - p; to.y = 0;
                if (to.magnitude > .1f && now > cleanNext)
                {
                    p += to.normalized * Mathf.Min(to.magnitude, 1.0f * dt); cleaner.slot.localPosition = p; cleaner.poser.wipe = false;
                    cleaner.slot.localRotation = Quaternion.RotateTowards(cleaner.slot.localRotation, Quaternion.LookRotation(to.normalized), 300 * dt);
                    if (cleaner.an) cleaner.an.SetFloat(SpeedId, 1.0f); AutoDoor.Visitors.Add(cleaner.slot.position);
                }
                else if (cleanNext == 0 || now > cleanNext + 6)
                {
                    if (cleaner.an) cleaner.an.SetFloat(SpeedId, 0);
                    cleanNext = now + 6; cleaner.poser.wipe = cleanIdx < stops.Count;
                    if (cleaner.poser.wipe) cleaner.poser.wipeAt = cleaner.slot.position + cleaner.slot.forward * .45f + Vector3.up * 1.0f;
                }
                else if (now > cleanNext) { cleanIdx = (cleanIdx + 1) % (stops.Count + 1); cleanNext = 0; cleaner.poser.wipe = false; }
            }
            // security turns to whoever is at the detector; the VIP guard watches the player when close
            if (security != null && security.slot)
            {
                Agent at = null; foreach (var a in agents) if (a.act == Act.Walk && a.slot && (a.slot.localPosition - L.detector).sqrMagnitude < 1.0f) { at = a; break; }
                var look = at != null ? at.slot.localPosition - security.slot.localPosition : L.securityFacing; look.y = 0;
                security.slot.localRotation = Quaternion.RotateTowards(security.slot.localRotation, Quaternion.LookRotation(look.sqrMagnitude > .01f ? look : L.securityFacing), 200 * dt);
                if (security.an) security.an.SetBool(TalkId, at != null);
            }
            if (vipGuard != null && vipGuard.slot)
            {
                var lp = transform.InverseTransformPoint(player); var look = lp - vipGuard.slot.localPosition; look.y = 0;
                var want = look.magnitude < 4 ? look : L.vipGuardFacing;
                vipGuard.slot.localRotation = Quaternion.RotateTowards(vipGuard.slot.localRotation, Quaternion.LookRotation(want), 120 * dt);
            }
            if (host != null && host.an && now > host.talkSwap) { host.an.SetBool(TalkId, !host.an.GetBool(TalkId)); host.talkSwap = now + Rand(3, 8); }
            if (coat != null && coat.an && now > coat.talkSwap) { coat.an.SetBool(TalkId, !coat.an.GetBool(TalkId)); coat.talkSwap = now + Rand(5, 14); }
        }

        // the line: every half minute the first in line is checked and comes in; someone inside heads home now and then
        void Queue(float now)
        {
            if (queue.Count > 0 && now > nextQueueStep)
            {
                nextQueueStep = now + Rand(18, 32);
                var a = queue[0]; queue.RemoveAt(0);
                if (a.slot)
                {
                    var act = Choose(a, true);
                    if (Reserve(a, act, out var at, out var facing, out var node))
                    {
                        var path = new List<Vector3> { L.nodes[L.nEntranceOut], L.nodes[L.nDoor], L.nodes[L.nDetector], L.nodes[L.nInside] };
                        path.AddRange(Route(L.nodes[L.nInside], node, at, false)); a.path = path; a.pi = 0; a.next = act; a.restAt = facing; a.act = Act.Walk; a.entering = true;
                        if (a.an) a.an.SetBool(TalkId, false); a.poser.nod = false;
                    }
                    else Remove(a);
                }
                for (int k = 0; k < queue.Count; k++) if (queue[k].slot) queue[k].slot.localPosition = L.queue[k];
                var n = Person(Guest(), L.queue[Mathf.Min(queue.Count, L.queue.Length - 1)], Vector3.left); if (n != null) { n.act = Act.Spawning; n.next = Act.Queue; queue.Add(n); }
            }
            if (now > nextLeave)
            {
                nextLeave = now + Rand(25, 45);
                if (agents.Count > target)
                    foreach (var a in agents) if (!a.vip && a.act == Act.Dance) { Go(a, Act.Leave); break; }
            }
        }

        // ---------------------------------------------------------------- the player
        string ourPrompt; bool vipWelcomed;
        void Interactions(GameBootstrap gb, Vector3 player)
        {
            if (!gb || !gb.Player) return;
            var lp = transform.InverseTransformPoint(player); bool inside = venue.PlayerInside;
            var actor = gb.Player.GetComponent<Actor>(); string faction = actor ? actor.faction : Factions.Civilian;
            bool friend = UpperCity ? SkydeckDestinations.ExecutiveAccess(actor) || GameState.Flag("skycity-vip-pass") : Factions.Allied(Factions.OchoKings, faction) || GameState.Rep(Factions.OchoKings) >= 25;
            bool rival = !UpperCity && Factions.Rivals(Factions.OchoKings, faction);
            if (L.vipGate) L.vipGate.enabled = !friend;
            if (inside && !wasInside && rival) GameState.ShowBanner("OCHO NIGHTS · Ocho Kings security has eyes on you", 4);
            wasInside = inside;
            string prompt = null;
            var flat = new Vector3(lp.x, 0, lp.z);
            if (inside && (flat - new Vector3(L.djTalk.x, 0, L.djTalk.z)).magnitude < 2.2f)
            {
                prompt = rival ? $"{DjName} won't talk to you" : $"E / Y · Talk to {DjName}";
                if (!rival && (TestInteract || !gb.Player.InputLocked && Player.GameInput.Interact.WasPressedThisFrame()))
                {
                    string[] lines = UpperCity ? new[] {
                        $"{DjName}: Welcome to Nocturne Above. Enjoy the skyline.",
                        $"{DjName}: Our hosts can help with the private lounge.",
                        $"{DjName}: Stay for the next set."
                    } : new[] {
                        $"{DjName}: Welcome to Ocho Nights, papi. Salsa Fridays, perreo till five on Saturdays.",
                        $"{DjName}: The Kings keep this place safe. You need something special for the night, you come to me, not the street.",
                        $"{DjName}: Ask me again when the floor is full. I hear everything from up here.",
                    };
                    TestInteract = false; GameState.ShowBanner(lines[djTalks % lines.Length], 5); djTalks++; GameState.SetFlag(UpperCity ? "met-dj-nocturne" : "met-dj-kandela");
                    ClubContacts.Talked(venue.data.id, DjName, djTalks);
                }
            }
            else if (inside && L.vipGate && (flat - new Vector3(L.vipGate.transform.localPosition.x, 0, L.vipGate.transform.localPosition.z)).magnitude < 1.6f)
            {
                if (friend) { if (!vipWelcomed) { GameState.ShowBanner(UpperCity ? "VIP · Welcome to the private lounge" : "VIP · The Ocho Kings welcome you", 3); vipWelcomed = true; } }
                else prompt = UpperCity ? "VIP · Executive access or invitation required" : "VIP · Ocho Kings and their allies only";
            }
            if (prompt != null) { GameState.Prompt = prompt; ourPrompt = prompt; }
            else if (ourPrompt != null && GameState.Prompt == ourPrompt) { GameState.Prompt = ""; ourPrompt = null; }
        }

        internal string Report()
        {
            var counts = new Dictionary<Act, int>(); foreach (var a in agents) counts[a.act] = counts.TryGetValue(a.act, out var c) ? c + 1 : 1;
            var sb = new System.Text.StringBuilder($"agents {agents.Count} target {target} queue {queue.Count} serving {toServe.Count} |");
            foreach (var kv in counts) sb.Append($" {kv.Key}:{kv.Value}");
            sb.Append($" | pulse {ClubShow.Pulse:0.00} energy {ClubShow.Energy:0.00} drop {ClubShow.Drop}");
            return sb.ToString();
        }
    }
}

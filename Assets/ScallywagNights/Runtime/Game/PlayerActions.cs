// Procedural body language for mission actions, layered over the animator every frame (after weapons):
//   * Pickup   – crouch, bend, reach, close the hand, stand; small things go to the pocket, crates are carried in
//                both hands until they are handed over.
//   * Carry    – a box held in front with both hands (no weapon out), handed to a contact who then holds it.
//   * Hack     – step up to the cabinet, both hands in the panel, fingers working.
//   * Spray    – right arm up at the wall, a spray can in the hand, nozzle on the paint.
//   * Rod      – a real rod: butt at the belly, right hand above the reel, left hand on the butt or turning the crank;
//                the blank bends toward the line under load and the tip is where the line starts.
//   * Grab     – from behind: forearm round the neck (takedown) or a syringe to the neck (sedate), the target's hands
//                pulling at the arm, then they go down.
// The pose is solved on the humanoid skeleton with the same two-bone IK the weapon grips use, blended in and out.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Player;

namespace ScallywagNights.Game
{
    [DefaultExecutionOrder(150)]
    public class PlayerActions : MonoBehaviour
    {
        public static PlayerActions Instance { get; private set; }
        public static bool Busy => Instance && Instance.busy;
        public static bool Carrying => Instance && Instance.carried;
        public static bool HidesWeapon => Instance && (Instance.busy || Instance.carried || Instance.holdActive || Instance.rodShown);
        public static PlayerActions For(PlayerController pc) { if (!pc) return null; var a = pc.GetComponent<PlayerActions>(); return a ? a : pc.gameObject.AddComponent<PlayerActions>(); }

        PlayerController pc; Animator an; WeaponGrip.Hand rh, lh; Transform spine, head, neck;
        bool busy, carried, holdActive, rodShown; int holdFrame = -9, rodFrame = -9; float w;   // pose weight
        // pose targets for this frame
        Vector3? rT, lT; Vector3 rFwd, rPalm, lFwd, lPalm; bool rO, lO; float rCurl, lCurl, bend; Vector3? look;
        GameObject item; Vector3 itemSize; Story.MissionProps.Carry itemCarry;
        // hold (hack / spray)
        enum Hold { None, Hack, Spray } Hold hold; Transform holdPanel; Vector3 holdPoint, holdNormal; GameObject can;
        // rod
        Transform rodRoot; Transform[] rodSegs; Transform reel, crankArm; float rodPitch, rodCrank, rodLoad; Vector3 rodLineTo; Vector3 rodTip;

        void Awake() { Instance = this; pc = GetComponent<PlayerController>(); }
        bool Ready()
        {
            if (an && rh != null && lh != null) return true;
            an = pc ? pc.animator : null; if (!an || !an.isHuman) return false;
            rh = WeaponGrip.Hand.Of(an, true); lh = WeaponGrip.Hand.Of(an, false);
            spine = an.GetBoneTransform(HumanBodyBones.Spine); head = an.GetBoneTransform(HumanBodyBones.Head); neck = an.GetBoneTransform(HumanBodyBones.Neck);
            return rh != null && lh != null;
        }
        // the body's real facing (the pose is built on the skeleton as it stands, not on where the camera looks)
        Vector3 Fwd { get { var f = pc.transform.forward; f.y = 0; return f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward; } }
        Vector3 Right => Vector3.Cross(Vector3.up, Fwd);
        Vector3 Root => pc.transform.position;
        void Clear() { rT = lT = null; rO = lO = false; rCurl = lCurl = 0; bend = 0; look = null; }

        // ------------------------------------------------------------------ pickup / carry / hand over
        public void Pickup(GameObject it, Story.MissionProps.Carry carry, Vector3 size, System.Action done) { if (busy) { done?.Invoke(); return; } StartCoroutine(PickupRoutine(it, carry, size, done)); }
        IEnumerator PickupRoutine(GameObject it, Story.MissionProps.Carry carry, Vector3 size, System.Action done)
        {
            busy = true; pc.InputLocked = true; DropCarried();
            var start = it.transform.position; var startRot = it.transform.rotation; float t = 0, dur = carry == Story.MissionProps.Carry.TwoHands ? 1.6f : 1.25f;
            var to = start - Root; to.y = 0; if (to.sqrMagnitude > .01f) pc.Yaw = Quaternion.LookRotation(to).eulerAngles.y;
            // step to arm's length
            var stand = start - Fwd * (.45f + size.z * .5f); stand.y = Root.y; var from = Root;
            pc.SetCrouching(true);
            while (t < dur)
            {
                t += Time.deltaTime; float k = t / dur; Clear();
                if (k < .25f) { var cc = pc.GetComponent<CharacterController>(); var p = Vector3.Lerp(from, stand, k / .25f); if (cc) cc.Move(new Vector3(p.x - Root.x, 0, p.z - Root.z)); }
                bend = Mathf.Sin(Mathf.Clamp01(k / .55f) * Mathf.PI * .5f) * 38f * (1f - Mathf.Clamp01((k - .55f) / .35f));
                if (k > .5f && pc.Crouching) pc.SetCrouching(false);
                bool lifted = k > .42f;
                if (lifted)
                {   // in the hands: from the ground up to the chest, then to the pocket or the carry spot
                    float u = Mathf.SmoothStep(0, 1, (k - .42f) / .5f);
                    var dest = carry == Story.MissionProps.Carry.TwoHands ? CarrySpot(size) : Root + Right * .22f + Vector3.up * .95f + Fwd * .05f;
                    it.transform.position = Vector3.Lerp(start, dest, u);
                    it.transform.rotation = Quaternion.Slerp(startRot, Quaternion.Euler(0, pc.Yaw, 0), u);
                    if (carry == Story.MissionProps.Carry.Pocket && k > .8f) it.transform.localScale = Vector3.one * Mathf.Lerp(1, .05f, (k - .8f) / .2f);
                }
                Grips(it.transform, size, carry, k < .42f ? Mathf.Clamp01((k - .2f) / .22f) : 1f);
                look = it.transform.position;
                yield return null;
            }
            pc.SetCrouching(false);
            if (carry == Story.MissionProps.Carry.TwoHands) { item = it; itemSize = size; itemCarry = carry; carried = true; }
            else Destroy(it);
            busy = false; pc.InputLocked = false; done?.Invoke();
        }
        Vector3 CarrySpot(Vector3 size) => Root + Vector3.up * (1.0f - size.y * .5f) + Fwd * (.22f + size.z * .5f);
        void Grips(Transform it, Vector3 size, Story.MissionProps.Carry carry, float curl)
        {
            var c = it.position + Vector3.up * size.y * .5f;
            if (carry == Story.MissionProps.Carry.TwoHands)
            {
                var side = it.right; float hw = size.x * .5f + .015f;
                rT = c + side * hw - Vector3.up * .02f; lT = c - side * hw - Vector3.up * .02f;
                rO = lO = true; rFwd = lFwd = (Fwd + Vector3.down * .2f).normalized; rPalm = -side; lPalm = side; rCurl = lCurl = curl * .55f;
            }
            else { rT = c + Vector3.up * (size.y * .5f + .04f); rO = true; rFwd = Fwd; rPalm = Vector3.down; rCurl = curl * .9f; }
        }
        // Give the carried thing to someone: it passes from the player's hands to theirs; they keep holding it.
        public void HandOver(Transform toWhom, System.Action done)
        {
            if (!carried || !item || busy || !toWhom) { done?.Invoke(); return; }
            StartCoroutine(HandOverRoutine(toWhom, done));
        }
        IEnumerator HandOverRoutine(Transform npc, System.Action done)
        {
            busy = true; var it = item; carried = false; item = null; float t = 0; var start = it.transform.position; var startRot = it.transform.rotation;
            var npcAnim = npc.GetComponentInChildren<Animator>(); var holder = npc.gameObject.AddComponent<HoldItem>(); holder.Setup(npcAnim, it.transform, itemSize);
            holder.weight = 0;
            while (t < .9f)
            {
                t += Time.deltaTime; float k = Mathf.SmoothStep(0, 1, t / .9f); Clear();
                var dest = holder.Spot(); it.transform.position = Vector3.Lerp(start, dest, k); it.transform.rotation = Quaternion.Slerp(startRot, Quaternion.LookRotation(-npc.forward), k);
                holder.weight = Mathf.Clamp01((k - .3f) / .4f);
                if (k < .7f) Grips(it.transform, itemSize, Story.MissionProps.Carry.TwoHands, 1f - k);
                yield return null;
            }
            holder.weight = 1; busy = false; done?.Invoke();
        }
        public static GameObject TakeCarried() { var a = Instance; if (!a || !a.carried) return null; var it = a.item; a.item = null; a.carried = false; return it; }
        public static void DropCarried() { var a = Instance; if (a && a.item) Destroy(a.item); if (a) { a.item = null; a.carried = false; } }

        // ------------------------------------------------------------------ hold poses (call every frame while holding)
        public static void Hack(Transform panel) { var a = Instance; if (!a || a.busy || !panel) return; a.hold = Hold.Hack; a.holdPanel = panel; a.holdFrame = Time.frameCount; }
        public static Vector3 Spray(Vector3 point, Vector3 normal) { var a = Instance; if (!a || a.busy) return point; a.hold = Hold.Spray; a.holdPoint = point; a.holdNormal = normal; a.holdFrame = Time.frameCount; return a.can ? a.can.transform.position + a.can.transform.up * .11f : point + normal * .3f; }

        // The rod: pitch (degrees above horizontal, >90 = back over the shoulder), crank turns, load 0..1 bends it toward lineTo.
        public static Vector3 Rod(float pitch, float crank, float load, Vector3 lineTo) { var a = Instance; if (!a) return Vector3.zero; a.rodFrame = Time.frameCount; a.rodPitch = pitch; a.rodCrank = crank; a.rodLoad = load; a.rodLineTo = lineTo; return a.rodTip; }
        public static Vector3 RodTip => Instance ? Instance.rodTip : Vector3.zero;

        // ------------------------------------------------------------------ takedown / sedate from behind
        public void Grab(Transform target, bool syringe, System.Action done) { if (busy) { done?.Invoke(); return; } StartCoroutine(GrabRoutine(target, syringe, done)); }
        IEnumerator GrabRoutine(Transform target, bool syringe, System.Action done)
        {
            busy = true; pc.InputLocked = true; DropCarried(); var ta = target.GetComponentInChildren<Animator>();
            Transform tNeck = ta && ta.isHuman ? (ta.GetBoneTransform(HumanBodyBones.Neck) ?? ta.GetBoneTransform(HumanBodyBones.Head)) : null;
            Transform tSpine = ta && ta.isHuman ? ta.GetBoneTransform(HumanBodyBones.Spine) : null, tHead = ta && ta.isHuman ? ta.GetBoneTransform(HumanBodyBones.Head) : null;
            var tr = ta && ta.isHuman ? WeaponGrip.Hand.Of(ta, true) : null; var tl = ta && ta.isHuman ? WeaponGrip.Hand.Of(ta, false) : null;
            GameObject syr = null; if (syringe) syr = MakeSyringe();
            var cc = pc.GetComponent<CharacterController>(); var from = Root; float t = 0, dur = syringe ? 2.0f : 2.3f;
            while (t < dur && target)
            {
                t += Time.deltaTime; float k = t / dur; Clear();
                var behind = target.position - target.forward * .42f; behind.y = Root.y;
                if (k < .18f && cc) { var p = Vector3.Lerp(from, behind, k / .18f); cc.Move(new Vector3(p.x - Root.x, 0, p.z - Root.z)); }
                pc.Yaw = Mathf.LerpAngle(pc.Yaw, target.eulerAngles.y, Time.deltaTime * 12f);
                var n = tNeck ? tNeck.position : target.position + Vector3.up * 1.5f;
                if (syringe)
                {
                    rT = n + target.right * .1f - target.forward * .02f; rO = true; rFwd = target.forward; rPalm = -target.right; rCurl = .8f;
                    lT = (tl != null ? tl.upper.position : n + target.right * -.2f - Vector3.up * .15f) - target.forward * .03f; lO = true; lFwd = target.forward; lPalm = target.right; lCurl = .7f;
                    if (syr && rh != null) { syr.transform.position = rh.hand.position + target.forward * .06f; syr.transform.rotation = Quaternion.LookRotation(-target.right); }
                }
                else
                {   // forearm across the throat, other hand behind the head locking it
                    rT = n + target.forward * .07f - target.right * .14f; rO = true; rFwd = -target.right; rPalm = -target.forward; rCurl = .9f;
                    lT = n - target.forward * .1f + Vector3.up * .06f + target.right * .05f; lO = true; lFwd = Vector3.up; lPalm = target.forward; lCurl = .5f;
                }
                bend = 12f * Mathf.Clamp01(k * 3) + (k > .7f ? (k - .7f) * 60f : 0);   // lean in, then go down with them
                if (k > .7f && !pc.Crouching) pc.SetCrouching(true);
                // the target struggles: grabbing at the arm, head and spine wrenching, then going slack
                float fight = Mathf.Clamp01(k * 4) * (1f - Mathf.Clamp01((k - .55f) / .35f));
                if (tSpine) tSpine.rotation = Quaternion.AngleAxis(Mathf.Sin(Time.time * 17f) * 9f * fight, target.forward) * Quaternion.AngleAxis(-10f * fight - 25f * Mathf.Clamp01((k - .55f) / .4f), target.right) * tSpine.rotation;
                if (tHead) tHead.rotation = Quaternion.AngleAxis(Mathf.Sin(Time.time * 23f + 1) * 14f * fight, target.up) * Quaternion.AngleAxis(-18f * Mathf.Clamp01(k * 3), target.right) * tHead.rotation;
                if (tr != null && rh != null) { WeaponGrip.TwoBone(tr.upper, tr.lower, tr.hand, Vector3.Lerp(tr.hand.position, rh.lower.position + Random.insideUnitSphere * .02f, fight), tr.upper.position + target.right * .3f - target.up * .3f); }
                if (tl != null && rh != null) { WeaponGrip.TwoBone(tl.upper, tl.lower, tl.hand, Vector3.Lerp(tl.hand.position, rh.hand.position + Random.insideUnitSphere * .02f, fight), tl.upper.position - target.right * .3f - target.up * .3f); }
                look = n;
                yield return null;
            }
            if (syr) Destroy(syr);
            busy = false; pc.InputLocked = false; done?.Invoke();
            yield return new WaitForSeconds(.6f); pc.SetCrouching(false);
        }

        // ------------------------------------------------------------------ props
        static Material M(Color c, float s, float m) { var sh = Shader.Find("HDRP/Lit"); var x = new Material(sh); x.SetColor("_BaseColor", c); x.SetFloat("_Smoothness", s); x.SetFloat("_Metallic", m); return x; }
        static Transform Part(PrimitiveType p, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        { var g = GameObject.CreatePrimitive(p); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(euler); g.transform.localScale = scale; var r = g.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; return g.transform; }
        GameObject MakeSyringe()
        {
            var g = new GameObject("Syringe"); var clear = M(new Color(.8f, .9f, .95f), .95f, 0); var steel = M(new Color(.85f, .85f, .88f), .9f, 1);
            Part(PrimitiveType.Cylinder, g.transform, Vector3.zero, new Vector3(.016f, .045f, .016f), clear, new Vector3(90, 0, 0));
            Part(PrimitiveType.Cylinder, g.transform, new Vector3(0, 0, .06f), new Vector3(.002f, .02f, .002f), steel, new Vector3(90, 0, 0));
            Part(PrimitiveType.Cube, g.transform, new Vector3(0, 0, -.05f), new Vector3(.03f, .004f, .004f), steel);
            return g;
        }
        void MakeCan()
        {
            if (can) return; can = new GameObject("Spray Can"); var body = M(new Color(.9f, .2f, .75f), .7f, .6f); var cap = M(new Color(.1f, .1f, .1f), .6f, 0);
            Part(PrimitiveType.Cylinder, can.transform, Vector3.zero, new Vector3(.066f, .095f, .066f), body);
            Part(PrimitiveType.Sphere, can.transform, new Vector3(0, .1f, 0), new Vector3(.062f, .03f, .062f), body);
            Part(PrimitiveType.Cylinder, can.transform, new Vector3(0, .12f, 0), new Vector3(.018f, .01f, .018f), cap);
        }
        void MakeRod()
        {
            if (rodRoot) return; rodRoot = new GameObject("Fishing Rod").transform;
            var cork = M(new Color(.62f, .48f, .32f), .2f, 0); var blank = M(new Color(.05f, .06f, .08f), .85f, .3f); var metal = M(new Color(.7f, .7f, .72f), .85f, 1); var gold = M(new Color(.85f, .65f, .25f), .8f, 1);
            rodSegs = new Transform[8];
            for (int i = 0; i < rodSegs.Length; i++)
            {
                var s = new GameObject("seg" + i).transform; s.SetParent(rodRoot, false);
                float d = i == 0 ? .032f : Mathf.Lerp(.016f, .004f, (i - 1) / 6f);
                Part(PrimitiveType.Cylinder, s, new Vector3(0, 0, .5f), new Vector3(d, .5f, d), i == 0 ? cork : blank, new Vector3(90, 0, 0)).name = "body";
                if (i >= 1) Part(PrimitiveType.Sphere, s, new Vector3(0, -d * 1.6f - .006f, .95f), new Vector3(.012f, .012f, .004f), metal).name = "guide";
                rodSegs[i] = s;
            }
            reel = new GameObject("Reel").transform; reel.SetParent(rodRoot, false);
            Part(PrimitiveType.Cylinder, reel, Vector3.zero, new Vector3(.075f, .02f, .075f), gold, new Vector3(0, 0, 90));
            Part(PrimitiveType.Cylinder, reel, new Vector3(-.03f, 0, 0), new Vector3(.06f, .012f, .06f), metal, new Vector3(0, 0, 90));
            crankArm = new GameObject("Crank").transform; crankArm.SetParent(reel, false); crankArm.localPosition = new Vector3(.03f, 0, 0);
            Part(PrimitiveType.Cube, crankArm, new Vector3(0, .03f, 0), new Vector3(.006f, .06f, .01f), metal);
            Part(PrimitiveType.Cylinder, crankArm, new Vector3(.012f, .06f, 0), new Vector3(.014f, .012f, .014f), M(new Color(.05f, .05f, .05f), .5f, 0), new Vector3(0, 0, 90)).name = "knob";
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            holdActive = hold != Hold.None && Time.frameCount - holdFrame < 3; if (!holdActive) hold = Hold.None;
            rodShown = Time.frameCount - rodFrame < 3;
            if (can) can.SetActive(hold == Hold.Spray);
            if (rodRoot) rodRoot.gameObject.SetActive(rodShown);
            if (PlayerVehicle.Driving && item) item.SetActive(false); else if (item) item.SetActive(true);
        }

        void LateUpdate()
        {
            if (!pc || !Ready()) return;
            bool want = busy || carried || holdActive || rodShown;
            pc.FaceLook = busy || holdActive || rodShown;   // turn to face the work
            w = Mathf.MoveTowards(w, want ? 1 : 0, Time.deltaTime * 5f);
            if (!busy)
            {
                Clear();
                if (carried && item) { item.transform.position = CarrySpot(itemSize); item.transform.rotation = Quaternion.Euler(0, pc.Yaw, 0); Grips(item.transform, itemSize, itemCarry, 1); }
                else if (hold == Hold.Hack && holdPanel) HackPose();
                else if (hold == Hold.Spray) SprayPose();
                else if (rodShown) RodPose();
            }
            if (w <= .001f) return;
            Apply();
        }

        void HackPose()
        {
            var p = holdPanel; var face = p.forward;    // out of the cabinet toward whoever works on it
            var stand = p.position + face * .5f; stand.y = Root.y;
            var cc = pc.GetComponent<CharacterController>(); var d = stand - Root; d.y = 0; if (cc && d.magnitude > .03f) cc.Move(d * Mathf.Min(1, Time.deltaTime * 4));
            pc.Yaw = Mathf.LerpAngle(pc.Yaw, Quaternion.LookRotation(-face).eulerAngles.y, Time.deltaTime * 8);
            float tap = Time.time * 9f;
            rT = p.position + p.right * -.08f + Vector3.up * (-.06f + Mathf.Sin(tap) * .01f) + face * .03f;
            lT = p.position + p.right * .1f + Vector3.up * (-.02f + Mathf.Sin(tap * .7f + 1) * .012f) + face * .03f;
            rO = lO = true; rFwd = lFwd = (Vector3.up * .6f - face).normalized; rPalm = lPalm = -face;
            rCurl = .25f + .2f * Mathf.Abs(Mathf.Sin(tap)); lCurl = .3f + .2f * Mathf.Abs(Mathf.Sin(tap * .7f));
            bend = 8; look = p.position;
        }

        void SprayPose()
        {
            MakeCan(); var n = holdNormal; var pt = holdPoint;
            float h = Mathf.Clamp(pt.y - Root.y, 1.0f, 1.95f); var at = new Vector3(pt.x, Root.y + h, pt.z) + n * .32f;
            rT = at + Vector3.down * .04f; rO = true; rFwd = -n; rPalm = Right * -1f; rCurl = .85f;
            pc.Yaw = Mathf.LerpAngle(pc.Yaw, Quaternion.LookRotation(-new Vector3(n.x, 0, n.z)).eulerAngles.y, Time.deltaTime * 8);
            look = pt;
        }

        void RodPose()
        {
            MakeRod();
            var butt = Root + Vector3.up * 1.0f + Fwd * .2f + Right * .1f;
            float pitch = rodPitch * Mathf.Deg2Rad; var dir = (Fwd * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch)).normalized;
            var side = Vector3.Cross(Vector3.up, dir).sqrMagnitude > .01f ? Vector3.Cross(Vector3.up, dir).normalized : Right;
            var up = Vector3.Cross(dir, side);
            // the blank: 8 sections, the tip ones bend toward the line under load
            var pull = rodLineTo - butt; var pullDir = pull.sqrMagnitude > .01f ? pull.normalized : dir;
            Vector3 p = butt - dir * .05f; var d = dir; float[] len = { .42f, .32f, .3f, .3f, .28f, .26f, .24f, .22f };
            for (int i = 0; i < rodSegs.Length; i++)
            {
                if (i > 0) d = Vector3.Slerp(d, pullDir, rodLoad * .09f * i).normalized;
                rodSegs[i].position = p; rodSegs[i].rotation = Quaternion.LookRotation(d, up); rodSegs[i].localScale = new Vector3(1, 1, len[i]);
                p += d * len[i];
            }
            rodTip = p;
            var reelAt = butt + dir * .3f - up * .05f; reel.position = reelAt; reel.rotation = Quaternion.LookRotation(dir, up);
            crankArm.localRotation = Quaternion.Euler(rodCrank, 0, 0);
            var knob = crankArm.Find("knob");
            rT = butt + dir * .38f + up * .02f; rO = true; rFwd = dir; rPalm = -up; rCurl = .9f;
            lT = rodCrank != 0 && knob ? knob.position : butt - dir * .02f; lO = true; lFwd = rodCrank != 0 ? -side : dir; lPalm = rodCrank != 0 ? side : up; lCurl = .85f;
            look = rodLineTo;
        }

        // Solve and blend the pose onto the skeleton.
        readonly List<(Transform t, Quaternion r)> saved = new List<(Transform, Quaternion)>();
        void Save(Transform t) { if (t) saved.Add((t, t.rotation)); }
        void Apply()
        {
            saved.Clear();
            Save(spine); Save(head); foreach (var h in new[] { rh, lh }) { Save(h.upper); Save(h.lower); Save(h.hand); foreach (var f in h.fingers) foreach (var b in f) Save(b); }
            if (spine && Mathf.Abs(bend) > .01f) spine.rotation = Quaternion.AngleAxis(bend, Right) * spine.rotation;
            Arm(rh, rT, rO, rFwd, rPalm, rCurl, 1); Arm(lh, lT, lO, lFwd, lPalm, lCurl, -1);
            if (head && look.HasValue)
            {
                var to = look.Value - head.position; var flatF = Fwd; var want = Quaternion.FromToRotation(flatF, to.normalized);
                float ang = Quaternion.Angle(Quaternion.identity, want); if (ang > 55) want = Quaternion.Slerp(Quaternion.identity, want, 55 / ang);
                head.rotation = Quaternion.Slerp(Quaternion.identity, want, .7f) * head.rotation;
            }
            if (w < .999f) foreach (var (t, r) in saved) t.rotation = Quaternion.Slerp(r, t.rotation, w);
            // props that live in the hands follow after the blend
            if (can && hold == Hold.Spray && rh != null) { can.transform.position = rh.hand.position + (-holdNormal) * .07f + Vector3.up * .01f; can.transform.rotation = Quaternion.LookRotation(Vector3.up, holdNormal) * Quaternion.Euler(-90, 0, 0); }
        }

        void Arm(WeaponGrip.Hand h, Vector3? target, bool orient, Vector3 fwd, Vector3 palm, float curl, float side)
        {
            if (h == null || !target.HasValue) return;
            var pole = h.upper.position + Right * side * .35f + Vector3.down * .45f - Fwd * .25f;
            WeaponGrip.TwoBone(h.upper, h.lower, h.hand, target.Value, pole);
            if (orient && Measure(h, out var mf, out var mp) && fwd.sqrMagnitude > .01f && palm.sqrMagnitude > .01f)
            {
                var wantP = Vector3.ProjectOnPlane(palm, fwd); if (wantP.sqrMagnitude > 1e-4f)
                    h.hand.rotation = Quaternion.LookRotation(fwd.normalized, wantP.normalized) * Quaternion.Inverse(Quaternion.LookRotation(mf, mp)) * h.hand.rotation;
            }
            if (curl > 0 && Measure(h, out var f2, out var p2))
            {
                var axis = Vector3.Cross(f2, p2).normalized;
                for (int i = 0; i < h.fingers.Length; i++) { bool thumb = i == h.fingers.Length - 1; float a = curl * (thumb ? 25f : 70f); foreach (var b in h.fingers[i]) if (b) b.rotation = Quaternion.AngleAxis(a, axis) * b.rotation; }
            }
        }
        static bool Measure(WeaponGrip.Hand h, out Vector3 fwd, out Vector3 palm)
        {
            fwd = palm = Vector3.zero; if (!h.middle || !h.index || !h.little) return false;
            fwd = (h.middle.position - h.hand.position).normalized; var s = (h.little.position - h.index.position).normalized;
            palm = Vector3.Cross(fwd, s) * (h.right ? -1 : 1); palm = Vector3.ProjectOnPlane(palm, fwd).normalized;
            return fwd.sqrMagnitude > .5f && palm.sqrMagnitude > .5f;
        }

        void OnDestroy() { if (rodRoot) Destroy(rodRoot.gameObject); if (can) Destroy(can); if (item) Destroy(item); }
    }

    // Someone other than the player holding a handed-over item in both hands, in front of them, for as long as they live.
    public class HoldItem : MonoBehaviour
    {
        Animator an; Transform it; Vector3 size; WeaponGrip.Hand rh, lh; public float weight = 1;
        public void Setup(Animator a, Transform item, Vector3 s) { an = a; it = item; size = s; if (an && an.isHuman) { rh = WeaponGrip.Hand.Of(an, true); lh = WeaponGrip.Hand.Of(an, false); } }
        public Vector3 Spot() => transform.position + Vector3.up * (1.0f - size.y * .5f) + transform.forward * (.2f + size.z * .5f);
        void LateUpdate()
        {
            if (!it) { Destroy(this); return; }
            var a = GetComponent<Actor>(); if (a && a.dead) { it.SetParent(null); Destroy(this); return; }
            if (weight >= 1) { it.position = Spot(); it.rotation = Quaternion.LookRotation(-transform.forward); }
            if (rh == null || lh == null || weight <= 0) return;
            var c = it.position + Vector3.up * size.y * .5f; var s = it.right; float hw = size.x * .5f + .015f;
            Solve(rh, c - s * hw, transform.right); Solve(lh, c + s * hw, -transform.right);
        }
        void Solve(WeaponGrip.Hand h, Vector3 t, Vector3 side)
        {
            var r0 = h.upper.rotation; var r1 = h.lower.rotation; var r2 = h.hand.rotation;
            WeaponGrip.TwoBone(h.upper, h.lower, h.hand, t, h.upper.position + side * .35f + Vector3.down * .45f - transform.forward * .2f);
            if (weight < 1) { h.upper.rotation = Quaternion.Slerp(r0, h.upper.rotation, weight); h.lower.rotation = Quaternion.Slerp(r1, h.lower.rotation, weight); h.hand.rotation = Quaternion.Slerp(r2, h.hand.rotation, weight); }
        }
    }
}

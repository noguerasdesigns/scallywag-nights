// Life for the new rigged characters:
//   MothershipCrew – aliens and hazmat technicians walking a laboratory, stopping at the capsules to work on them, now
//                    and then talking to each other.
//   SwimPose       – a humanoid swimming: body horizontal and face down, a flutter kick from the hips, arms reaching
//                    forward in slow strokes. Layered over the animator's idle so hands and fingers stay natural.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Characters
{
    public class MothershipCrew : MonoBehaviour
    {
        Animator an; Vector3[] stations; Transform room; Vector2 half; Vector3 goal; float waitUntil, speed = 1.15f; bool working; static readonly int SpeedId = Animator.StringToHash("Speed"), TalkId = Animator.StringToHash("Talk");
        public static MothershipCrew Spawn(string id, Transform room, Vector2 size, Vector3[] stationsLocal, int seed)
        {
            var cat = CharacterCatalog.Instance; if (cat == null) return null;
            var rnd = new System.Random(seed); var start = room.TransformPoint(new Vector3((float)(rnd.NextDouble() - .5) * (size.x - 3), 0, (float)(rnd.NextDouble() - .5) * (size.y - 3)));
            var root = new GameObject(id == "alien_worker" ? "Alien crew" : "Hazmat technician").transform; root.SetParent(room, true); root.position = start;
            var m = cat.Spawn(id, start, Quaternion.Euler(0, rnd.Next(360), 0), root); if (m == null) { Destroy(root.gameObject); return null; }
            var c = root.gameObject.AddComponent<MothershipCrew>(); c.an = m.GetComponentInChildren<Animator>(); c.room = room; c.half = size * .5f - Vector2.one * 1.4f;
            c.stations = new Vector3[stationsLocal.Length]; for (int i = 0; i < stationsLocal.Length; i++) c.stations[i] = stationsLocal[i];
            c.speed = id == "alien_worker" ? 1.0f : 1.25f; c.waitUntil = Time.time + rnd.Next(1, 5); c.goal = start;
            if (c.an) { c.an.SetBool("Grounded", true); c.an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; }
            return c;
        }
        void Update()
        {
            if (!room) return; var model = transform.childCount > 0 ? transform.GetChild(0) : transform; var p = transform.position;
            var to = goal - p; to.y = 0;
            if (to.magnitude > .35f && Time.time > waitUntil)
            {
                var step = to.normalized * speed * Time.deltaTime; transform.position += step;
                model.rotation = Quaternion.RotateTowards(model.rotation, Quaternion.LookRotation(to), 220 * Time.deltaTime);
                if (an) { an.SetFloat(SpeedId, speed, .15f, Time.deltaTime); an.SetBool(TalkId, false); }
                working = false; return;
            }
            if (an) an.SetFloat(SpeedId, 0, .1f, Time.deltaTime);
            if (!working) { working = true; waitUntil = Time.time + Random.Range(4f, 11f); FaceWork(model); if (an) an.SetBool(TalkId, Random.value < .45f); }
            if (Time.time > waitUntil)
            {   // next job: a capsule (most of the time) or somewhere else in the room
                if (stations.Length > 0 && Random.value < .7f) { var s = stations[Random.Range(0, stations.Length)]; goal = room.TransformPoint(s + new Vector3(Random.Range(-.6f, .6f), 0, Random.Range(-1.4f, -1.0f) * Mathf.Sign(s.z == 0 ? 1 : s.z))); }
                else goal = room.TransformPoint(new Vector3(Random.Range(-half.x, half.x), 0, Random.Range(-half.y, half.y)));
                goal.y = p.y; working = false;
            }
        }
        void FaceWork(Transform model)
        {
            Vector3 best = Vector3.zero; float bd = float.MaxValue;
            foreach (var s in stations) { var w = room.TransformPoint(s); float d = (w - transform.position).sqrMagnitude; if (d < bd) { bd = d; best = w; } }
            foreach (var other in FindObjectsByType<MothershipCrew>(FindObjectsSortMode.None)) if (other != this && (other.transform.position - transform.position).sqrMagnitude < 9 && Random.value < .5f) { best = other.transform.position; break; }
            var d2 = best - transform.position; d2.y = 0; if (d2.sqrMagnitude > .01f) model.rotation = Quaternion.LookRotation(d2);
        }
    }

    public class SwimPose : MonoBehaviour
    {
        Animator an; Transform hips, lUp, rUp, lLow, rLow, lArm, rArm, lFore, rFore, spine, head; float phase;
        public static void Apply(GameObject model) { if (model) model.AddComponent<SwimPose>(); }
        void Start()
        {
            an = GetComponentInChildren<Animator>(); if (an == null || !an.isHuman) { enabled = false; return; }
            Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
            hips = B(HumanBodyBones.Hips); lUp = B(HumanBodyBones.LeftUpperLeg); rUp = B(HumanBodyBones.RightUpperLeg); lLow = B(HumanBodyBones.LeftLowerLeg); rLow = B(HumanBodyBones.RightLowerLeg);
            lArm = B(HumanBodyBones.LeftUpperArm); rArm = B(HumanBodyBones.RightUpperArm); lFore = B(HumanBodyBones.LeftLowerArm); rFore = B(HumanBodyBones.RightLowerArm);
            spine = B(HumanBodyBones.Spine); head = B(HumanBodyBones.Head); phase = Random.value * 6.28f;
            an.SetFloat("Speed", 0); an.speed = .6f;
        }
        void LateUpdate()
        {
            if (!hips) return; float t = Time.time * 3.2f + phase;
            var root = transform.parent ? transform.parent : transform; var fwd = root.forward; var right = root.right; var down = -root.up;
            // (the model itself is laid horizontal, face down, by whoever spawned it; a slow roll keeps it alive)
            hips.rotation = Quaternion.AngleAxis(Mathf.Sin(t * .5f) * 4f, fwd) * hips.rotation;
            // flutter kick: legs alternate from the hip, knees soft
            Kick(lUp, lLow, Mathf.Sin(t) * 22f, right); Kick(rUp, rLow, Mathf.Sin(t + Mathf.PI) * 22f, right);
            // arms forward past the head, sweeping back in slow strokes
            Reach(lArm, lFore, Mathf.Sin(t * .5f) * 35f - 10f, right, fwd); Reach(rArm, rFore, Mathf.Sin(t * .5f + Mathf.PI) * 35f - 10f, right, fwd);
            if (head) head.rotation = Quaternion.AngleAxis(-25f, right) * head.rotation;   // looking ahead, not at the sea floor
        }
        void Kick(Transform up, Transform low, float deg, Vector3 axis) { if (up) up.rotation = Quaternion.AngleAxis(deg, axis) * up.rotation; if (low) low.rotation = Quaternion.AngleAxis(Mathf.Max(0, -deg) * .8f + 8f, axis) * low.rotation; }
        void Reach(Transform arm, Transform fore, float sweep, Vector3 axis, Vector3 fwd)
        {
            if (!arm || !fore) return; var cur = (fore.position - arm.position).normalized; var want = Quaternion.AngleAxis(sweep, axis) * fwd;
            arm.rotation = Quaternion.FromToRotation(cur, want) * arm.rotation;
        }
    }
}

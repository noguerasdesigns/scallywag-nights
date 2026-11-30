using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Characters;
using ScallywagNights.Game;

namespace ScallywagNights.World
{
    internal sealed class SkydeckOfficeGathering : MonoBehaviour
    {
        // The founders' private lounge: no music (removed on request); the Skydeck's deck music is hushed in here too.
        Material tobacco;

        internal void Build(WorldAssets assets)
        {
            var catalog = CharacterCatalog.Instance;
            string active = GameBootstrap.Instance.CharacterId;
            if (catalog)
            {
                var sofas = System.Array.FindAll(GetComponentsInChildren<Seat>(), s => s.Capacity >= 3);   // the lounge Chesterfields
                // the founders and their inner circle, three to a sofa: Bully (Omar), Bob, Proph | Bobby, Robert
                string[] guests = { "bully", "bob", "proph", "bobbybeyond", "joshua" };
                for (int i = 0; i < guests.Length && i / 3 < sofas.Length; i++)
                {
                    string id = guests[i];
                    if (active == id) continue;
                    var seat = sofas[i / 3];
                    int slot = i % 3;
                    if (slot >= seat.Capacity) continue;
                    Vector3 cushion = seat.Position(slot);
                    var floor = new Vector3(cushion.x, transform.position.y, cushion.z);
                    var model = catalog.Spawn(id, floor, seat.Heading, transform);
                    if (!model) continue;
                    model.name = "Executive lounge · " + id;
                    if (model.GetComponentInChildren<Animator>() is { } animator)
                    {
                        animator.SetBool("Grounded", true);
                        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                    }
                    seat.TryClaim(model.transform, slot);
                    var pose = model.AddComponent<HumanPoser>();
                    pose.seatHeight = cushion.y - floor.y;
                    pose.recline = 8;
                    pose.drinkEvery = 12 + i * 3;
                    pose.glass = Cigar(model.transform, assets);
                }
                // Blondie tends the office bar (between the back bar and the counter, facing the room), polishing glasses
                if (active != "blondie")
                {
                    var at = transform.TransformPoint(new Vector3(-6.7f, 0, -7.8f));
                    var blondie = catalog.Spawn("blondie", at, transform.rotation, transform);
                    if (blondie)
                    {
                        blondie.name = "Blondie (VIP office bar)";
                        if (blondie.GetComponentInChildren<Animator>() is { } an) { an.SetBool("Grounded", true); an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; }
                        var pose = blondie.AddComponent<HumanPoser>(); pose.wipe = true; pose.wipeAt = at + transform.forward * .7f + Vector3.up * 1.1f;
                    }
                }
                // Coco stays on the Skydeck
            }

        }

        GameObject Cigar(Transform owner, WorldAssets assets)
        {
            var cigar = new GameObject("Lit cigar");
            cigar.transform.SetParent(owner, false);
            var body = OfficeKit.Put(cigar.transform, "Tobacco", OfficeKit.Tube("held cigar", new List<Vector3> { new(0, 0, -.015f), new(0, 0, .115f) }, .0095f, 10), OfficeKit.Tobacco, new(0, .054f, 0), null, null, false, false);
            OfficeKit.Put(cigar.transform, "Band", OfficeKit.Tube("held cigar band", new List<Vector3> { new(0, 0, -.006f), new(0, 0, .006f) }, .01f, 10), OfficeKit.Brass, new(0, .054f, .005f), null, null, false, false);
            OfficeKit.Put(cigar.transform, "Ember", OfficeKit.Tube("held cigar ember", new List<Vector3> { new(0, 0, .115f), new(0, 0, .125f) }, .0092f, 10), OfficeKit.Ember, new(0, .054f, 0), null, null, false, false);
            var smoke = new GameObject("Cigar smoke");
            smoke.transform.SetParent(cigar.transform, false);
            smoke.transform.localPosition = new Vector3(0, .054f, .128f);
            var puffs = smoke.AddComponent<ParticleSystem>();
            var main = puffs.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.02f, .05f);
            main.startSize = new ParticleSystem.MinMaxCurve(.014f, .045f);
            main.gravityModifier = -.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 18;
            var emission = puffs.emission;
            emission.rateOverTime = 7;
            var shape = puffs.shape;
            shape.enabled = false;
            puffs.GetComponent<ParticleSystemRenderer>().sharedMaterial = assets.storeGlass;
            return cigar;
        }

        void OnDestroy()
        {
            if (tobacco) Destroy(tobacco);
        }
    }
}

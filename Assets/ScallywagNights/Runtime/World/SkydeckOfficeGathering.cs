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
                var sofas = GetComponentsInChildren<Seat>();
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
                Dance(catalog, "blondie", new(4.0f, .04f, 5.2f), 150, 0);
                Dance(catalog, "coco", new(7.0f, .04f, 5.25f), 195, 1);
            }

        }

        void Dance(CharacterCatalog catalog, string id, Vector3 local, float yaw, float style)
        {
            var model = catalog.Spawn(id, transform.TransformPoint(local), transform.rotation * Quaternion.Euler(0, yaw, 0), transform);
            if (!model) return;
            model.name = "Executive lounge dancer · " + id;
            if (model.GetComponentInChildren<Animator>() is not { } animator) return;
            animator.SetBool("Grounded", true);
            animator.SetBool("Dance", true);
            animator.SetFloat("DanceStyle", style);
            animator.speed = .92f + style * .10f;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }

        GameObject Cigar(Transform owner, WorldAssets assets)
        {
            if (!tobacco)
            {
                tobacco = new Material(assets.concrete) { name = "Dark tobacco wrapper" };
                tobacco.SetColor("_BaseColor", new Color(.24f, .087f, .037f));
            }
            var cigar = new GameObject("Lit cigar");
            cigar.transform.SetParent(owner, false);
            SkydeckDestinations.Box(cigar.transform, "Tobacco", new(0, .054f, .050f), new(.018f, .018f, .13f), tobacco, assets, false);
            SkydeckDestinations.Box(cigar.transform, "Ember", new(0, .054f, .12f), new(.019f, .019f, .01f), assets.storeTrim, assets, false);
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

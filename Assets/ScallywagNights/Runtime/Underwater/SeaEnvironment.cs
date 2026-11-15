using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Game;
using ScallywagNights.World;

namespace ScallywagNights.Underwater
{
    internal sealed class SeaEnvironment : MonoBehaviour
    {
        VolumeProfile profile;
        Fog fog;
        ParticleSystem sediment;
        Transform viewer;
        SeaSettlement site;
        AudioSource ambient;
        AudioClip loop;
        float nextUpdate;

        internal void Setup(SeaSettlement settlement,Transform eye)
        {
            site=settlement;
            viewer=eye;
            if(System.Environment.GetEnvironmentVariable("SCALLYWAG_UNDERWATER_FX")=="off") return;
            var volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=100;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile=profile;
            fog=profile.Add<Fog>();
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(false);
            fog.colorMode.Override(FogColorMode.ConstantColor);
            fog.color.Override(Color.Lerp(new Color(.013f,.065f,.091f),site.Glow*.10f,.23f));
            fog.maxFogDistance.Override(650);
            fog.baseHeight.Override(site.Floor.y-250);
            fog.maximumHeight.Override(site.Floor.y+180);
            var visual=profile.Add<VisualEnvironment>();
            visual.skyType.Override(0);
            var dust=new GameObject("Suspended marine sediment");
            dust.transform.SetParent(transform,false);
            dust.transform.position=site.Arrival;
            sediment=dust.AddComponent<ParticleSystem>();
            sediment.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=sediment.main;
            main.maxParticles=140;
            main.startSize=new ParticleSystem.MinMaxCurve(.035f,.106f);
            main.startLifetime=new ParticleSystem.MinMaxCurve(5,10);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.08f,.38f);
            main.startColor=new Color(.36f,.74f,.8f,.50f);
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=sediment.emission;
            emission.rateOverTime=12;
            var shape=sediment.shape;
            shape.shapeType=ParticleSystemShapeType.Sphere;
            shape.radius=12;
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=WorldAssets.Instance.hologram;
            sediment.Play();

            ambient=gameObject.AddComponent<AudioSource>();
            ambient.spatialBlend=0;
            ambient.loop=true;
            const int rate=16000, duration=12;
            var samples=new float[rate*duration];
            var rng=new System.Random(901);
            float filtered=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                filtered+=(float)(rng.NextDouble()-.5-filtered)*.014f;
                float envelope=Mathf.Pow(Mathf.Sin(Mathf.PI*t/duration),2);
                float call=Mathf.Sin(2*Mathf.PI*(51*t+9*Mathf.Sin(t*.29f)))*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.52f)),8);
                samples[i]=(filtered*.39f+Mathf.Sin(t*2*Mathf.PI*32)*.035f+call*.12f)*envelope;
            }
            loop=AudioClip.Create("Abyssal currents and distant calls",samples.Length,1,rate,false);
            loop.SetData(samples,0);
            ambient.clip=loop;
            ambient.volume=.24f*GameState.Volume;
            ambient.Play();
        }

        void LateUpdate()
        {
            if(!viewer || !sediment || Time.unscaledTime<nextUpdate) return;
            nextUpdate=Time.unscaledTime+.18f;
            sediment.transform.position=viewer.position+Vector3.up*2;
            float depth=-viewer.position.y;
            fog.meanFreePath.Override(Mathf.Lerp(155,69,Mathf.InverseLerp(80,1100,depth)));
            ambient.volume=.24f*GameState.Volume;
        }

        void OnDestroy()
        {
            if(profile)
            {
                foreach(var component in profile.components) Destroy(component);
                Destroy(profile);
            }
            if(loop) Destroy(loop);
        }
    }
}

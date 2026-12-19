using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Game;
using ScallywagNights.Traffic;

namespace ScallywagNights.World
{
    internal sealed class MothershipAbductions : MonoBehaviour
    {
        const float StrikeSeconds = .65f, LiftSeconds = 13f;
        struct Captive { internal Actor actor; internal Action retire; }
        readonly Captive[] captives = new Captive[2];
        Transform chamber, column, core;
        MothershipLaboratory laboratory;
        Light tractorLight;
        Mesh beamMesh;
        Material beamMaterial, coreMaterial;
        float intake, beamMouth, nextSweep, started;
        float[] bounds;
        Vector3 liftOrigin;
        Quaternion pose;
        Actor lifting;
        Animator animationRig;
        Action retireLifting;
        int nextCell, delivered;

        internal static MothershipAbductions Instance;
        internal int Delivered => delivered; internal bool Lifting => lifting;
        internal void SweepNow() => nextSweep = 0;
        internal void Build(Transform ship, Transform arrival, float[] area, float hullBottom, WorldAssets art)
        {
            Instance = this;
            chamber = arrival;
            laboratory = chamber.GetComponent<MothershipLaboratory>();
            bounds = area;
            intake = ship.position.y + 3f;
            beamMouth = hullBottom;
            nextSweep = Time.time + UnityEngine.Random.Range(18f,42f);
            beamMesh = Tube();
            beamMaterial = new Material(art.hologram) { name = "Mothership tractor beam envelope" };
            coreMaterial = new Material(art.hologram) { name = "Mothership tractor beam core" };
            column = MakeBeam("Mothership tractor beam", beamMaterial);
            core = MakeBeam("Tractor beam inner light", coreMaterial);
            var lamp = new GameObject("Tractor beam spill");
            lamp.transform.SetParent(transform, false);
            tractorLight = lamp.AddComponent<Light>();
            tractorLight.type = LightType.Point;
            tractorLight.lightUnit = LightUnit.Lumen;
            tractorLight.color = new Color(.35f,.92f,1f);
            tractorLight.range = 11;
            tractorLight.shadows = LightShadows.None;
            lamp.AddComponent<HDAdditionalLightData>();
            Show(false);

        }

        void Update()
        {
            var game = GameBootstrap.Instance;
            if (!game || !game.Player || !chamber) return;
            if (lifting)
            {
                TickLift();
                return;
            }
            if (retireLifting != null)
            {
                retireLifting();
                retireLifting = null;
                Show(false);
            }
            if (Time.time < nextSweep || Story.MainMenu.Open) return;
            var observer = game.Player.transform.position;
            if (observer.y < -5 || observer.y > intake - 7 || observer.x < bounds[0] || observer.x > bounds[2] ||
                observer.z < bounds[1] || observer.z > bounds[3]) return;
            lifting = Pedestrians.TakeForAbduction(observer,beamMouth,bounds,out retireLifting);
            nextSweep = Time.time + (lifting ? UnityEngine.Random.Range(42f,95f) : 6f);
            if (!lifting) return;
            liftOrigin = lifting.transform.position;
            pose = lifting.transform.rotation;
            lifting.transform.SetParent(transform,true);
            lifting.enabled=false;
            foreach (var collider in lifting.GetComponentsInChildren<Collider>()) collider.enabled=false;
            animationRig=lifting.GetComponentInChildren<Animator>();
            if (animationRig) animationRig.SetFloat("Speed",0);
            started=Time.time;
            Show(true);
            TickLift();
        }

        void TickLift()
        {
            float elapsed = Time.time-started;
            float descent = Mathf.Clamp01(elapsed/StrikeSeconds);
            float ascent = Mathf.Clamp01((elapsed-StrikeSeconds)/LiftSeconds);
            float eased = Mathf.SmoothStep(0,1,ascent);
            var mouth = new Vector3(liftOrigin.x,intake,liftOrigin.z);
            var victim = Vector3.Lerp(liftOrigin,mouth,eased);
            lifting.transform.position=victim;
            lifting.transform.rotation=pose*Quaternion.Euler(-12f*ascent,Mathf.Sin(elapsed*1.9f)*12f*ascent,6f*ascent);
            if (animationRig && descent >= 1) animationRig.SetBool("Flying",true);

            var foot = descent < 1 ? Vector3.Lerp(new Vector3(mouth.x, beamMouth, mouth.z),liftOrigin,descent) : victim-Vector3.up*.55f;
            float length = Mathf.Max(.2f,beamMouth-foot.y);
            float pulse = .94f + Mathf.Sin(elapsed*14f)*.085f;
            Size(column,foot,2.35f*pulse,length);
            Size(core,foot,.73f*pulse,length);
            beamMaterial.SetColor("_UnlitColor",new Color(.14f,1.6f,2.4f,.13f*pulse));
            coreMaterial.SetColor("_UnlitColor",new Color(.5f,2.8f,3.6f,.22f));
            tractorLight.transform.position=foot+Vector3.up*2.45f;
            tractorLight.intensity=3400*pulse;

            if (ascent < 1) return;
            int slot=nextCell;
            nextCell=(nextCell+1)%captives.Length;
            captives[slot].retire?.Invoke();
            var dock = laboratory.Intake(slot);
            lifting.transform.SetParent(dock,true);
            lifting.transform.SetPositionAndRotation(dock.position,Quaternion.Euler(0,90,0));
            if (animationRig) animationRig.SetBool("Flying",false);
            captives[slot]=new Captive { actor=lifting, retire=retireLifting };
            delivered++;
            retireLifting=null;
            lifting=null;
            animationRig=null;
            Show(false);
        }

        static void Size(Transform beam, Vector3 foot, float radius, float height)
        {
            beam.position=foot;
            beam.localScale=new Vector3(radius,height,radius);
        }

        void Show(bool visible)
        {
            column.gameObject.SetActive(visible);
            core.gameObject.SetActive(visible);
            tractorLight.enabled=visible;
        }

        Transform MakeBeam(string label,Material material)
        {
            var shell=new GameObject(label);
            shell.transform.SetParent(transform,false);
            shell.AddComponent<MeshFilter>().sharedMesh=beamMesh;
            var renderer=shell.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return shell.transform;
        }

        static Mesh Tube()
        {
            const int sides=32;
            var mesh=new Mesh { name="Open tapered tractor beam" };
            var vertices=new Vector3[(sides+1)*2];
            var uv=new Vector2[vertices.Length];
            var indices=new int[sides*6];
            for(int side=0;side<=sides;side++)
            {
                float u=(float)side/sides;
                float angle=u*Mathf.PI*2;
                var unit=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                int j=side*2;
                vertices[j]=unit;
                vertices[j+1]=unit*.52f+Vector3.up;
                uv[j]=new Vector2(u,0);
                uv[j+1]=new Vector2(u,1);
                if (side==sides) continue;
                int k=side*6;
                indices[k]=j; indices[k+1]=j+1; indices[k+2]=j+2;
                indices[k+3]=j+1; indices[k+4]=j+3; indices[k+5]=j+2;
            }
            mesh.vertices=vertices;
            mesh.uv=uv;
            mesh.triangles=indices;
            return mesh;
        }

        void OnDestroy()
        {
            retireLifting?.Invoke();
            foreach (var captive in captives) captive.retire?.Invoke();
            if (beamMesh) Destroy(beamMesh);
            if (beamMaterial) Destroy(beamMaterial);
            if (coreMaterial) Destroy(coreMaterial);
        }
    }
}

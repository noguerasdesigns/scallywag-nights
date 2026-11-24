using System.Collections.Generic;
using System.Linq;
using ScallywagNights.Game;
using UnityEngine;

namespace ScallywagNights.Traffic
{
    // Presentation only. Traffic and PlayerVehicle retain ownership, suspension, water rules and controls.
    internal sealed class RetroCoupeVisual : MonoBehaviour
    {
        struct Articulation { internal Transform pivot;internal Quaternion rest;internal float side;internal byte kind;internal Vector3 at; }
        static int nextClass;
        internal string VehicleClass {get;private set;}
        internal bool AlwaysFlying, AmbientHover=true;
        readonly List<Articulation> wheels=new(),doors=new();
        readonly List<Renderer> propulsion=new(),brakes=new();
        MaterialPropertyBlock properties;
        float fold,foldVelocity,doorUntil;
        bool wasOccupied,lodDirty;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetShowcase()=>nextClass=0;
        static readonly string[] Classes={"coupe","sedan","sport","suv","van","executive"};
        internal static Transform CreateShowcase(Transform holder)=>Create(holder,Classes[(nextClass++)%Classes.Length]);
        internal static Transform Create(Transform holder,string kind,bool flying=false)
        {
            var prefab=Resources.Load<GameObject>("Vehicles/retro-"+kind);if(!prefab)return null;
            var model=Instantiate(prefab,holder,false).transform;
            var visual=holder.gameObject.AddComponent<RetroCoupeVisual>();visual.VehicleClass=kind;visual.AlwaysFlying=flying;visual.Prepare(model);
            holder.name="Scallywag Motors · "+kind;return model;
        }
        internal void RejoinTraffic(){AmbientHover=true;AlwaysFlying=false;wasOccupied=false;}
        void Prepare(Transform model)
        {
            foreach(var t in model.GetComponentsInChildren<Transform>())
            {
                if(t.name.StartsWith("WheelPivot_"))wheels.Add(new Articulation{pivot=t,rest=t.localRotation,side=Mathf.Sign(transform.InverseTransformPoint(t.position).x)});
                if(t.name.StartsWith("Gullwing_"))doors.Add(new Articulation{pivot=t,rest=t.localRotation,side=Mathf.Sign(transform.InverseTransformPoint(t.position).x)});
                if(t.name.StartsWith("Swing_")||t.name.StartsWith("Sliding_"))doors.Add(new Articulation{pivot=t,rest=t.localRotation,at=t.localPosition,side=Mathf.Sign(transform.InverseTransformPoint(t.position).x),kind=(byte)(t.name.StartsWith("Sliding_")?2:1)});
            }
            foreach(var r in model.GetComponentsInChildren<Renderer>())
            {
                if(r.name.StartsWith("Hover propulsion"))propulsion.Add(r);
                if(r.name.StartsWith("Horizontal rear lamp"))brakes.Add(r);
            }
        }
        internal void ApplyFaction(string faction,bool taxi=false)
        {
            var prior=transform.Find("Faction equipment");
            foreach(var renderer in GetComponentsInChildren<Renderer>())
            {
                if(prior&&renderer.transform.IsChildOf(prior))continue;
                var material=renderer.sharedMaterial;if(!material)continue;
                material.enableInstancing=true;
                bool paint=material.name.Contains("Brushed stainless exterior")||material.name.Contains("Obsidian black chrome");
                bool trim=material.name.Contains("Polished alloy");if(!paint&&!trim)continue;
                string property=material.HasProperty("baseColorFactor")?"baseColorFactor":material.HasProperty("_BaseColor")?"_BaseColor":null;
                if(property==null)continue;
                Color color=material.GetColor(property);
                if(paint)color=taxi?new Color(.8f,.42f,.035f):faction switch{
                    Factions.Scallywags=>new Color(.028f,.032f,.04f),Factions.OchoKings=>new Color(.39f,.035f,.23f),
                    Factions.Dogs=>new Color(.12f,.16f,.15f),Factions.Dragons=>new Color(.017f,.021f,.026f),
                    Factions.OTBoys=>new Color(.29f,.20f,.14f),Factions.Police=>new Color(.085f,.105f,.14f),_=>color};
                else if(faction==Factions.Scallywags)color=new Color(.65f,.42f,.15f);
                properties??=new MaterialPropertyBlock();renderer.GetPropertyBlock(properties);properties.SetColor(property,color);renderer.SetPropertyBlock(properties);
            }
            if(prior){prior.gameObject.SetActive(false);Destroy(prior.gameObject);}
            lodDirty=true;
            if(faction is not(Factions.Police or Factions.Dogs or Factions.OTBoys)&&!taxi)return;
            var equipment=new GameObject("Faction equipment").transform;equipment.SetParent(transform,false);
            var renderers=GetComponentsInChildren<Renderer>().Where(r=>!r.transform.IsChildOf(equipment)&&(!prior||!r.transform.IsChildOf(prior))).ToArray();
            if(renderers.Length==0)return;
            var bounds=new Bounds();bool first=true;
            foreach(var renderer in renderers)
            {
                var local=renderer.localBounds;var matrix=transform.worldToLocalMatrix*renderer.localToWorldMatrix;
                for(int corner=0;corner<8;corner++)
                {
                    var point=matrix.MultiplyPoint3x4(local.center+Vector3.Scale(local.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1)));
                    if(first){bounds=new Bounds(point,Vector3.zero);first=false;}else bounds.Encapsulate(point);
                }
            }
            var centre=bounds.center;var size=bounds.size;
            // These are body-mounted fittings only; the native hull and vehicle physics remain unchanged.
            void Part(string name,Vector3 at,Vector3 scale,Material finish)
            {
                var part=new GameObject(name).transform;part.SetParent(equipment,false);part.localPosition=at;part.localScale=scale;
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=World.WorldAssets.Instance.cube;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
            }
            var art=World.WorldAssets.Instance;if(!art)return;
            if(faction==Factions.Police)
            {
                Part("Patrol roof mounting",centre+Vector3.up*(size.y*.5f+.04f),new Vector3(1,.05f,.30f),art.metalDark);
                Part("Red patrol beacon",centre+new Vector3(-.26f,size.y*.5f+.1f,0),new Vector3(.47f,.10f,.28f),art.signalRed);
                Part("Blue patrol beacon",centre+new Vector3(.26f,size.y*.5f+.1f,0),new Vector3(.47f,.10f,.28f),art.portBlue);
            }
            if(faction is Factions.Police or Factions.Dogs)
                foreach(int side in new[]{-1,1})Part("Armored side protection",centre+new Vector3(side*size.x*.43f,-size.y*.10f,0),new Vector3(.06f,.35f,size.z*.34f),art.metalDark);
            if(faction==Factions.OTBoys)
                Part("Repaired steel quarter panel",centre+new Vector3(-size.x*.43f,-size.y*.15f,-size.z*.23f),new Vector3(.04f,.31f,size.z*.20f),art.storeTrim);
            if(taxi)Part("Uzer amber roof beacon",centre+Vector3.up*(size.y*.5f+.1f),new Vector3(.55f,.12f,.22f),art.signalAmber);
        }
        void LateUpdate()
        {
            if(lodDirty){lodDirty=false;RetroFleetLod.Configure(transform,VehicleClass);}
            var native=PlayerVehicle.Instance;bool occupied=native&&native.DrivenVehicle==transform;
            if(occupied!=wasOccupied){doorUntil=Time.time+1.15f;wasOccupied=occupied;if(occupied)AmbientHover=false;}
            // Road traffic already hovers; a parked coupe folds back when native suspension settles it.
            float clearance=0;
            var hull=GetComponent<BoxCollider>();bool enabledHull=!(AlwaysFlying||AmbientHover)&&hull&&hull.enabled;if(enabledHull)hull.enabled=false;
            RaycastHit hit=default;
            bool ground=!(AlwaysFlying||AmbientHover)&&Physics.Raycast(transform.position+Vector3.up*.05f,Vector3.down,out hit,3.0f,Player.PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore);
            if(enabledHull)hull.enabled=true;
            if(ground)clearance=transform.position.y-hit.point.y;
            bool hovering=AlwaysFlying||AmbientHover||(occupied?(native.Airborne||clearance>.28f):clearance>.28f);
            fold=Mathf.SmoothDamp(fold,hovering?1:0,ref foldVelocity,.38f);
            foreach(var wheel in wheels)
            {
                if(!wheel.pivot)continue;
                var axis=wheel.pivot.parent.InverseTransformDirection(transform.forward);
                wheel.pivot.localRotation=Quaternion.AngleAxis(-wheel.side*90*fold,axis)*wheel.rest;
            }
            float door=Time.time<doorUntil?Mathf.Sin(Mathf.Clamp01((doorUntil-Time.time)/1.15f)*Mathf.PI):0;
            foreach(var leaf in doors)
            {
                if(!leaf.pivot)continue;
                var axis=leaf.pivot.parent.InverseTransformDirection(transform.forward);
                if(leaf.kind==2)leaf.pivot.localPosition=leaf.at+leaf.pivot.parent.InverseTransformDirection(-transform.forward)*door*1.1f;
                else leaf.pivot.localRotation=Quaternion.AngleAxis((leaf.kind==1?leaf.side:-leaf.side)*68*door,leaf.kind==1?leaf.pivot.parent.InverseTransformDirection(Vector3.up):axis)*leaf.rest;
            }
            foreach(var r in propulsion)Glow(r,new Color(.025f,.6f,1),fold*2.5f);
            foreach(var r in brakes)Glow(r,new Color(.7f,.008f,.01f),occupied&&native.BrakeLights?5:1);
        }
        void Glow(Renderer renderer,Color color,float strength)
        {
            if(!renderer)return;properties??=new MaterialPropertyBlock();renderer.GetPropertyBlock(properties);
            // The project's glTF graph exposes emissiveFactor; HDRP assets use the standard emissive colour.
            properties.SetColor("emissiveFactor",color*strength);properties.SetColor("_EmissiveColor",color*strength);
            renderer.SetPropertyBlock(properties);
        }
    }
}

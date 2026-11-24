using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ScallywagNights.Game;
using ScallywagNights.World;

namespace ScallywagNights.Underwater
{
    internal sealed class SeaCityLife : MonoBehaviour
    {
        enum Breed { Thalassar, Nereid, Krakenid, Abyssal, Reefborn, Leviathan, Sirenth }

        sealed class Resident
        {
            internal Transform body, tail;
            internal Vector3[] route;
            internal int next;
            internal string routeId;
            internal float phase, pause;
        }

        sealed class Vessel
        {
            internal Transform body;
            internal float radius, phase, speed, elevation;
        }

        readonly List<Resident> residents=new();
        readonly List<Vessel> traffic=new();
        readonly List<Material> owned=new();
        Mesh ellipsoid;
        SeaSettlement site;
        Transform merchant, envoy;
        Transform shuttle, distantAnimal, distantTail;
        SouthBeach historic;
        Material historicSkin;
        Material[] historicColors;
        float nextPatrol;
        int rotationSeed;
        float nextTick, lastTick;
        const string Cargo = "abyssal_concord_cargo_in_transit";
        const string Delivered = "abyssal_concord_first_delivery";
        internal int Population => residents.Count+(merchant ? 1 : 0)+(envoy ? 1 : 0);
        internal int Vessels => traffic.Count;

        internal void Setup(SeaSettlement settlement)
        {
            site=settlement;
            PrepareAppearance(out var skin,out var variants);
            var hull=Pigment(WorldAssets.Instance.metalDark,new Color(.10f,.18f,.27f),new Color(.05f,.14f,.2f));

            merchant=Swimmer("Nereid trade liaison",Breed.Nereid,site.Floor+new Vector3(-5,1,-23),skin,variants[1],out _);
            envoy=Swimmer(site.Style==SeaArchitecture.Royal ? "King Thalor Vex" : "Abyssal Concord envoy",
                Breed.Sirenth,site.Landmark+new Vector3(0,1,1),skin,variants[6],out _);
            int count=site.Style==SeaArchitecture.Royal?14:8;
            for(int i=0;i<count;i++)
            {
                var breed=(Breed)(i%variants.Length);
                bool upper=i>=7;
                int bank=i%2==0?-1:1;
                float x=bank*(18+i%4*4);
                float z=-20+i%5*7;
                float y=upper?16:3.9f+i%3*1.3f;
                var a=site.Floor+new Vector3(x,y,z);
                var path=new[]{a,a+new Vector3(bank*11,4,0),a+new Vector3(bank*10,4,11),a+new Vector3(0,0,9)};
                var body=Swimmer(breed.ToString(),breed,a,skin,variants[(int)breed],out var tail);
                residents.Add(new Resident {body=body,tail=tail,route=path,next=1,phase=i*.73f});
            }

            distantAnimal=Swimmer("Distant leviathan",Breed.Leviathan,site.Floor,skin,variants[5],out distantTail);
            distantAnimal.localScale=Vector3.one*8.1f;
            shuttle=Submersible("Accord passenger submarine",7.7f,hull,variants[1]);
            shuttle.SetPositionAndRotation(site.Berth(2)+new Vector3(0,1.5f,-4.2f),Quaternion.Euler(0,180,0));
            int vessels=site.Style==SeaArchitecture.Royal?5:3;
            for(int i=0;i<vessels;i++)
            {
                float size=i==0?12:i==1?6.6f:3.8f;
                var root=Submersible(i==0?"Concord cargo submersible":i==1?"Abyssal patrol submarine":"Personal submersible",
                    size,hull,variants[i]);
                traffic.Add(new Vessel{body=root,radius=42+i*8,phase=i*1.35f,speed=.11f+i*.022f,elevation=site.Style==SeaArchitecture.Royal?92+i*5:68+i*5});
            }
            Tick(0,0);
        }

        void PrepareAppearance(out Material skin,out Material[] variants)
        {
            ellipsoid=CreateEllipsoid();
            skin=Pigment(WorldAssets.Instance.metalDark,new Color(.12f,.31f,.32f),new Color(.026f,.12f,.13f));
            Color[] colors={new(.19f,.84f,1),new(.21f,1,.76f),new(.91f,.52f,.20f),new(.38f,.21f,1),
                new(.85f,.35f,.65f),new(.14f,.91f,.60f),new(.98f,.72f,.30f)};
            variants=new Material[colors.Length];
            for(int i=0;i<variants.Length;i++) variants[i]=Pigment(WorldAssets.Instance.neonCyan,colors[i],colors[i]*1.28f);

        }

        internal void SetupHistoric(SeaSettlement settlement,SouthBeach district)
        {
            site=settlement;
            historic=district;
            PrepareAppearance(out historicSkin,out historicColors);
            var dock=SouthBeach.Dock(site);
            merchant=Swimmer("Ocean Drive SeaDweller medic",Breed.Nereid,
                dock+new Vector3(-.6f,.42f,6.4f),historicSkin,historicColors[1],out _);
            envoy=Swimmer("South Beach SeaDweller guide",Breed.Sirenth,
                dock+new Vector3(1f,.48f,-6.9f),historicSkin,historicColors[6],out _);
            var hull=Pigment(WorldAssets.Instance.metalDark,new Color(.10f,.19f,.24f),new Color(.04f,.16f,.18f));
            shuttle=Submersible("Ocean Drive ferry",6.4f,hull,historicColors[1]);
            shuttle.SetPositionAndRotation(dock+new Vector3(0,5.1f,-2.8f),Quaternion.identity);
        }

        void HistoricPatrols(Vector3 player,float now)
        {
            if(now<nextPatrol)return;
            nextPatrol=now+.42f;
            for(int i=residents.Count-1;i>=0;i--)
            {
                var unit=residents[i];
                if(unit.body && (unit.body.position-player).sqrMagnitude<205f*205f && historic.Supports(unit.body.position))continue;
                if(unit.body)Destroy(unit.body.gameObject);
                residents.RemoveAt(i);
            }
            if (residents.Count>=14)return;
            var roads=SouthBeach.Data.roads;
            RoadData candidate=null;
            Vector3 start=default,end=default;
            int seen=0;
            foreach(var road in roads)
            {
                if(road.highway is "footway" or "service" or "path" or "cycleway")continue;
                var pts=road.pts;
                for(int i=2;i<pts.Length;i+=2)
                {
                    var a=site.Floor+new Vector3(pts[i-2],3.6f,pts[i-1]);
                    var b=site.Floor+new Vector3(pts[i],3.6f,pts[i+1]);
                    float length=Vector3.Distance(a,b);
                    if(length<14)continue;
                    var center=(a+b)*.5f;
                    float distance=(center-player).sqrMagnitude;
                    if(distance>125f*125f || distance<7f*7f || !historic.Supports(center))continue;
                    bool reserved=false;
                    foreach(var unit in residents)
                        if(unit.routeId==road.id || (unit.body.position-center).sqrMagnitude<7f*7f) { reserved=true;break; }
                    if(reserved || Random.Range(0,++seen)!=0)continue;
                    candidate=road;
                    start=Vector3.Lerp(a,b,.2f);
                    end=Vector3.Lerp(a,b,.8f);
                }
            }
            if(candidate==null)return;
            var delta=end-start;
            if(Physics.CheckSphere(start,.8f,Player.PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore) ||
                Physics.SphereCast(start,.8f,delta.normalized,out _,delta.magnitude,Player.PlayerCamera.WorldMask,
                    QueryTriggerInteraction.Ignore))return;
            var breed=(Breed)(rotationSeed++%historicColors.Length);
            var model=Swimmer("South Beach "+breed,breed,start,historicSkin,historicColors[(int)breed],out var tail);
            model.rotation=Quaternion.LookRotation(delta.normalized);
            residents.Add(new Resident {body=model,tail=tail,route=new[]{start,end},routeId=candidate.id,next=1,phase=rotationSeed*.7f});
        }

        Transform Submersible(string name,float size,Material hull,Material glow)
        {
            var root=new GameObject(name).transform;
            root.SetParent(transform,false);
            Part(root,Vector3.zero,new Vector3(size*.36f,size*.28f,size),hull);
            Part(root,new Vector3(0,size*.16f,size*.09f),new Vector3(size*.19f,size*.19f,size*.32f),hull);
            Part(root,new Vector3(0,size*.22f,size*.14f),new Vector3(size*.13f,size*.078f,size*.18f),glow);
            for(int side=-1;side<=1;side+=2)
            {
                Part(root,new Vector3(side*size*.23f,-size*.03f,-size*.14f),new Vector3(size*.14f,size*.15f,size*.43f),hull);
                Part(root,new Vector3(side*size*.23f,-size*.03f,-size*.344f),new Vector3(size*.078f,size*.078f,size*.048f),glow);
            }
            return root;
        }

        internal IEnumerator Depart(Player.PlayerController player,Vector3 berth)
        {
            // The seaward departure channel is kept clear of the dock and plaza colliders.
            var from=berth+new Vector3(0,1.5f,-4.2f);
            var to=from+new Vector3(0,2.1f,-16f);
            var controller=player.GetComponent<CharacterController>();
            var visible=new List<Renderer>();
            foreach(var draw in player.GetComponentsInChildren<Renderer>())
                if(draw.enabled) { visible.Add(draw); draw.enabled=false; }
            controller.enabled=false;
            try
            {
                float elapsed=0;
                while(elapsed<1.9f && player && shuttle)
                {
                    elapsed+=Time.unscaledDeltaTime;
                    shuttle.position=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,elapsed/1.9f));
                    player.transform.position=shuttle.position+Vector3.up*.95f;
                    yield return null;
                }
            }
            finally
            {
                if(controller) controller.enabled=true;
                foreach(var draw in visible) if(draw) draw.enabled=true;
            }
        }

        Transform Swimmer(string label,Breed breed,Vector3 at,Material skin,Material glow,out Transform tail)
        {
            var root=new GameObject(label).transform;
            root.SetParent(transform,false);
            root.position=at;
            float size=breed switch { Breed.Krakenid=>1.6f,Breed.Leviathan=>2.8f,Breed.Reefborn=>1.22f,_=>1 };
            if(breed!=Breed.Krakenid && breed!=Breed.Leviathan && Characters.CharacterCatalog.Instance?.Get("seadweller")?.prefab)
            {   // a SeaDweller: the rigged model laid out face down along the swimming direction, kicking
                var model=Characters.CharacterCatalog.Instance.Spawn("seadweller",at,Quaternion.identity,root);
                if(model)
                {
                    var fg=model.GetComponent<Characters.FootGrounder>(); if(fg) Destroy(fg);
                    model.transform.localRotation=Quaternion.Euler(90,0,0); model.transform.localPosition=new Vector3(0,0,-.95f*size); model.transform.localScale*=size;
                    Characters.SwimPose.Apply(model);
                    tail=new GameObject("Swimming tail joint").transform; tail.SetParent(root,false);   // callers sway this; the body kicks on its own
                    return root;
                }
            }
            var shape=new GameObject("SeaDweller articulated body").transform;
            shape.SetParent(root,false);
            shape.localScale=Vector3.one*size;
            Part(shape,new Vector3(0,.15f,.02f),new Vector3(.62f,.63f,1.13f),skin);
            Part(shape,new Vector3(0,.29f,.62f),new Vector3(.43f,.39f,.49f),skin);
            Part(shape,new Vector3(0,.32f,.82f),new Vector3(.31f,.12f,.13f),glow);
            tail=new GameObject("Swimming tail joint").transform;
            tail.SetParent(shape,false);
            tail.localPosition=new Vector3(0,.1f,-.46f);
            Part(tail,new Vector3(0,-.05f,-.34f),new Vector3(.36f,.28f,.87f),skin);
            Part(tail,new Vector3(0,-.07f,-.78f),new Vector3(.69f,.095f,.44f),glow);
            for(int side=-1;side<=1;side+=2)
            {
                var p=Part(shape,new Vector3(side*.35f,.1f,-.06f),new Vector3(.2f,.23f,breed==Breed.Thalassar?.92f:.64f),skin);
                p.localRotation=Quaternion.Euler(0,side*43,side*18);
                if(breed is Breed.Reefborn or Breed.Krakenid or Breed.Sirenth)
                    Part(shape,new Vector3(side*.29f,.47f,.03f),new Vector3(.24f,.43f,.48f),glow);
                if(breed is Breed.Krakenid or Breed.Leviathan)
                    Part(tail,new Vector3(side*.3f,0,-.43f),new Vector3(.16f,.19f,.7f),skin);
                if(breed is Breed.Sirenth or Breed.Abyssal)
                    Part(shape,new Vector3(side*.16f,.59f,.43f),new Vector3(.09f,.42f,.11f),glow);
            }
            return root;
        }

        Transform Part(Transform parent,Vector3 local,Vector3 size,Material mat)
        {
            var visual=new GameObject("Marine hull").transform;
            visual.SetParent(parent,false);
            visual.localPosition=local;
            visual.localScale=size;
            visual.gameObject.AddComponent<MeshFilter>().sharedMesh=ellipsoid;
            var renderer=visual.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return visual;
        }

        Material Pigment(Material template,Color color,Color emission)
        {
            var material=new Material(template){name="Abyssal resident material",enableInstancing=true};
            if(material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",color);
            if(material.HasProperty("_EmissiveColor")) material.SetColor("_EmissiveColor",emission);
            if(material.HasProperty("_UnlitColor")) material.SetColor("_UnlitColor",emission);
            owned.Add(material);
            return material;
        }

        void Update()
        {
            if(Time.time<nextTick) return;
            float now=Time.time;
            float dt=Mathf.Min(.15f,now-lastTick);
            lastTick=now;
            nextTick=now+.05f;
            Tick(now,dt);
        }

        void Tick(float now,float dt)
        {
            var game=GameBootstrap.Instance;
            if(!game || !game.Player)return;
            var player=game.Player.transform.position;
            if(historic)HistoricPatrols(player,now);
            foreach(var unit in residents)
            {
                if((player-unit.body.position).sqrMagnitude>160*160) continue;
                unit.tail.localRotation=Quaternion.Euler(0,Mathf.Sin(now*4.7f+unit.phase)*26f,0);
                if(now<unit.pause || historic && (unit.body.position-player).sqrMagnitude<1.7f*1.7f) continue;
                var delta=unit.route[unit.next]-unit.body.position;
                if(delta.sqrMagnitude<.36f)
                {
                    unit.next=(unit.next+1)%unit.route.Length;
                    unit.pause=now+.30f;
                    continue;
                }
                var direction=delta.normalized;
                var step=direction*(2.2f*dt);
                if(step.sqrMagnitude<.00001f ||
                    Physics.SphereCast(unit.body.position,.43f,direction,out _,step.magnitude+.45f,
                        Player.PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore))
                {
                    unit.next=(unit.next+1)%unit.route.Length;
                    unit.pause=now+.32f;
                    continue;
                }
                unit.body.position+=step;
                unit.body.rotation=Quaternion.Slerp(unit.body.rotation,Quaternion.LookRotation(direction),dt*3);
            }

            if (!distantAnimal) return;
            float phase=now*.035f+.66f;
            var migration=new Vector3(Mathf.Sin(phase)*98,74+Mathf.Sin(phase*2)*5,Mathf.Cos(phase)*98);
            distantAnimal.SetPositionAndRotation(site.Floor+migration,
                Quaternion.LookRotation(new Vector3(Mathf.Cos(phase),0,-Mathf.Sin(phase))));
            distantTail.localRotation=Quaternion.Euler(0,Mathf.Sin(now*1.6f)*16,0);
            foreach(var vessel in traffic)
            {
                vessel.phase+=vessel.speed*dt;
                var offset=new Vector3(Mathf.Sin(vessel.phase)*vessel.radius,
                    vessel.elevation+Mathf.Sin(vessel.phase*2)*1.1f,Mathf.Cos(vessel.phase)*vessel.radius);
                vessel.body.position=site.Floor+offset;
                vessel.body.rotation=Quaternion.LookRotation(new Vector3(Mathf.Cos(vessel.phase),0,-Mathf.Sin(vessel.phase)));
            }
        }

        internal string Interact(Vector3 position,bool pressed)
        {
            if(merchant && (merchant.position-position).sqrMagnitude<3.1f*3.1f)
            {
                if(site.Style==SeaArchitecture.Trade && !GameState.Flags.Contains(Cargo) && !GameState.Done(Delivered))
                {
                    if(pressed)
                    {
                        GameState.SetFlag(Cargo);
                        GameState.ShowBanner("Accord courier · Bring the sealed cargo to King Thalor Vex in Nerevath",6);
                    }
                    return "E / Y · Accept Accord courier cargo";
                }
                if(pressed)
                {
                    var actor=GameBootstrap.Instance.Player.GetComponent<Actor>();
                    if(actor.health>=100) GameState.ShowBanner("Nereid medic · You are already at full health",3);
                    else if(GameState.Cash<12) GameState.ShowBanner("A pressure tonic costs $12",3);
                    else
                    {
                        actor.health=Mathf.Min(100,actor.health+30);
                        GameState.Cash-=12;
                        GameState.ShowBanner("Pressure tonic · +30 health",3);
                    }
                }
                return "E / Y · Nereid merchant · pressure tonic $12";
            }

            if(!envoy || (envoy.position-position).sqrMagnitude>=3.4f*3.4f) return null;
            bool royal=site.Style==SeaArchitecture.Royal;
            if(pressed)
            {
                if(royal && GameState.Flags.Remove(Cargo) && !GameState.Done(Delivered))
                {
                    GameState.Completed.Add(Delivered);
                    GameState.Cash+=70;
                    GameState.ShowBanner("Thalor Vex · Cargo received under the Accord. $70 paid.",6);
                }
                else if(historic) GameState.ShowBanner("South Beach guide · The marked swim lanes follow Ocean Drive and the old streets.",5);
                else GameState.ShowBanner(royal ? "Thalor Vex · The Accord stands. Be welcome in Nerevath."
                    : "Abyssal Concord · We are at peace with Scallywag Industries.",5);
            }
            return historic ? "E / Y · Speak with the South Beach guide" :
                royal ? "E / Y · Speak with King Thalor Vex" : "E / Y · Speak with the Accord envoy";
        }

        static Mesh CreateEllipsoid()
        {
            const int rings=7, spokes=12;
            var points=new List<Vector3>();
            var normals=new List<Vector3>();
            var faces=new List<int>();
            for(int y=0;y<=rings;y++)
            {
                float phi=Mathf.PI*y/rings;
                for(int x=0;x<=spokes;x++)
                {
                    float angle=Mathf.PI*2*x/spokes;
                    Vector3 n=new(Mathf.Sin(phi)*Mathf.Cos(angle),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Sin(angle));
                    points.Add(n*.5f);
                    normals.Add(n);
                    if(x==spokes || y==rings) continue;
                    int a=y*(spokes+1)+x,b=a+spokes+1;
                    faces.Add(a);faces.Add(a+1);faces.Add(b);
                    faces.Add(b);faces.Add(a+1);faces.Add(b+1);
                }
            }
            var mesh=new Mesh{name="Shared underwater hull form"};
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        void OnDestroy()
        {
            foreach(var material in owned) if(material) Destroy(material);
            if(ellipsoid) Destroy(ellipsoid);
        }
    }
}

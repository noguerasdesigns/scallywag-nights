using System.Collections.Generic;
using ScallywagNights.Characters;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal sealed class MothershipLaboratory : MonoBehaviour
    {
        readonly List<Material> materials = new();
        readonly Transform[] intake = new Transform[2];
        readonly List<Light> lamps = new();
        Transform wing;
        WorldAssets art;
        Mesh tube, signFace;
        const float Height = 5f;

        internal Transform Intake(int index) => intake[index];

        internal void Build(WorldAssets assets)
        {
            art = assets;
            wing = new GameObject("Black Slab laboratory wing").transform;
            wing.SetParent(transform,false);
            tube = Tube();
            signFace = new Mesh {name="Laboratory sign face"};
            signFace.vertices = new[] {new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),
                new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)};
            signFace.uv = new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            signFace.triangles = new[]{0,1,2,0,2,3};

            Room("Deck 07 access hallway",-42,0,56,6, east:6, west:6, accent:art.neonCyan);
            Room("Laboratory junction",-76,0,12,10,east:6,west:6,north:4.8f,south:4.8f,accent:art.neonCyan);
            Room("Life support hallway",-76,11.5f,4.8f,13,north:4.8f,south:4.8f,accent:art.neonCyan);
            Room("Cryostasis hallway",-76,-12,4.8f,14,north:4.8f,south:4.8f,accent:art.portBlue);
            Room("Intake hallway",-87,0,10,6,east:6,west:6,accent:art.neonPink);
            var life=Room("Life Support Laboratory",-76,27,16,18,south:4.8f,accent:art.neonCyan);
            var cryo=Room("Cryostasis Laboratory",-76,-29,18,20,north:4.8f,accent:art.portBlue);
            var capture=Room("Human Intake",-102,0,20,18,east:6,accent:art.neonPink);
            Label("HUMAN RESEARCH",new(-13.82f,3.95f,0),-90,4.6f);
            Label("LIFE SUPPORT",new(-76,3.7f,17.85f),0,3.9f);
            Label("CRYOSTASIS",new(-76,3.7f,-18.85f),180,3.9f);
            Label("TRACTOR INTAKE",new(-91.85f,3.7f,0),-90,4.3f);
            for(int bay=0;bay<7;bay++)
            {
                float x=-17f-bay*8f;
                foreach(int side in new[]{-1,1})
                    SkydeckDestinations.Box(wing,"Corridor structural rib",new(x,2.52f,side*2.82f),
                        new(.35f,4.75f,.37f),art.storeTrim,art);
                Illuminate(wing,new(x,4.25f,0),new(.32f,.63f,1f));
            }
            Illuminate(wing,new(-76,4.2f,0),new(.38f,.74f,1f));
            Illuminate(life,new(0,4.3f,3),new(.34f,.85f,1f));
            Illuminate(cryo,new(0,4.3f,-3),new(.43f,.51f,1f));
            Illuminate(capture,new(-1.5f,4.3f,0),new(.83f,.35f,.94f));
            Capsule(life,new(-4.1f,0,3),art.neonCyan,"capsule_human");
            Capsule(life,new(4.1f,0,3),art.neonCyan,"capsule_human");
            Capsule(cryo,new(-4.3f,0,-3),art.portBlue,"capsule_human");
            Capsule(cryo,new(4.3f,0,-3),art.portBlue,"capsule_human");
            intake[0]=Capsule(capture,new(-3,0,-3),art.neonPink,null);
            intake[1]=Capsule(capture,new(-3,0,3),art.neonPink,null);
            // the crew: aliens and hazmat technicians working the capsules in each laboratory
            var lifeStations=new[]{new Vector3(-4.1f,0,3),new Vector3(4.1f,0,3)}; var cryoStations=new[]{new Vector3(-4.3f,0,-3),new Vector3(4.3f,0,-3)}; var intakeStations=new[]{new Vector3(-3,0,-3),new Vector3(-3,0,3)};
            MothershipCrew.Spawn("alien_worker",life,new Vector2(16,18),lifeStations,11); MothershipCrew.Spawn("hazmat_worker",life,new Vector2(16,18),lifeStations,12);
            MothershipCrew.Spawn("alien_worker",cryo,new Vector2(18,20),cryoStations,21); MothershipCrew.Spawn("alien_worker",cryo,new Vector2(18,20),cryoStations,22); MothershipCrew.Spawn("hazmat_worker",cryo,new Vector2(18,20),cryoStations,23);
            MothershipCrew.Spawn("alien_worker",capture,new Vector2(20,18),intakeStations,31); MothershipCrew.Spawn("hazmat_worker",capture,new Vector2(20,18),intakeStations,32);
        }

        Transform Room(string name,float x,float z,float w,float d,float east=0,float west=0,
            float north=0,float south=0,Material accent=null)
        {
            var root=new GameObject(name).transform;
            root.SetParent(wing,false);
            root.localPosition=new Vector3(x,0,z);
            void Part(string label,Vector3 at,Vector3 size,Material m,bool solid=true) =>
                SkydeckDestinations.Box(root,label,at,size,m,art,solid);
            Part("Deck floor",new(0,-.18f,0),new(w,.36f,d),art.storeFloor);
            Part("Ceiling",new(0,Height,0),new(w,.24f,d),art.metalDark);
            Edge(true,1,east); Edge(true,-1,west); Edge(false,1,north); Edge(false,-1,south);
            if(accent)
            {
                for(int side=-1;side<=1;side+=2)
                    Part("Room ceiling light",new(0,4.8f,side*Mathf.Max(.2f,d*.5f-.8f)),
                        new(Mathf.Max(.1f,w-.55f),.07f,.095f),accent,false);
            }
            return root;

            void Edge(bool xWall,int sign,float opening)
            {
                float span=xWall?d:w;
                float fixedAxis=sign*(xWall?w:d)*.5f;
                void Segment(float from,float to,float y,float height)
                {
                    if(to-from<.05f)return;
                    float middle=(from+to)*.5f;
                    Part("Laboratory bulkhead",xWall?new(fixedAxis,y,middle):new(middle,y,fixedAxis),
                        xWall?new(.22f,height,to-from):new(to-from,height,.22f),art.metalDark);
                }
                if(opening<=0) Segment(-span*.5f,span*.5f,Height*.5f,Height);
                else
                {
                    Segment(-span*.5f,-opening*.5f,Height*.5f,Height);
                    Segment(opening*.5f,span*.5f,Height*.5f,Height);
                    Segment(-opening*.5f,opening*.5f,4.3f,1.4f);
                }
            }
        }

        Transform Capsule(Transform room,Vector3 at,Material accent,string subject)
        {
            var pod=new GameObject("Human stasis capsule").transform;
            pod.SetParent(room,false);
            pod.localPosition=at;
            Surface(pod,"Pressure glass",new(0,.35f,0),new(.72f,2.49f,.72f),art.storeGlass);
            Surface(pod,"Capsule base",new(0,0,0),new(.82f,.38f,.82f),art.storeTrim);
            Surface(pod,"Capsule top",new(0,2.84f,0),new(.82f,.29f,.82f),art.storeTrim);
            Surface(pod,"Life support collar",new(0,.32f,0),new(.80f,.08f,.80f),accent);
            Surface(pod,"Power collar",new(0,2.79f,0),new(.80f,.08f,.80f),accent);
            var solid=pod.gameObject.AddComponent<CapsuleCollider>();
            solid.radius=.72f;
            solid.height=3.13f;
            solid.center=new Vector3(0,1.56f,0);
            var bed=new GameObject("Capsule occupant").transform;
            bed.SetParent(pod,false);
            bed.localPosition=new(0,.38f,0);
            if(!string.IsNullOrEmpty(subject) && CharacterCatalog.Instance)
            {   // floating in stasis: the idle barely moving
                var occ=CharacterCatalog.Instance.Spawn(subject,bed.position,room.localPosition.z>0?Quaternion.Euler(0,180,0):Quaternion.identity,bed);
                var oa=occ?occ.GetComponentInChildren<Animator>():null; if(oa) oa.speed=.12f;
                if(occ) { var fg=occ.GetComponent<FootGrounder>(); if(fg) Destroy(fg); }
            }
            var lamp=new GameObject("Specimen light").transform;
            lamp.SetParent(pod,false);
            lamp.localPosition=new(0,2.46f,.39f);
            Illuminate(lamp,Vector3.zero,new(.53f,.87f,1f),360);
            return bed;
        }

        void Surface(Transform parent,string name,Vector3 at,Vector3 scale,Material artMaterial)
        {
            var part=new GameObject(name);
            part.transform.SetParent(parent,false);
            part.transform.localPosition=at;
            part.transform.localScale=scale;
            part.AddComponent<MeshFilter>().sharedMesh=tube;
            part.AddComponent<MeshRenderer>().sharedMaterial=artMaterial;
        }

        void Label(string text,Vector3 at,float yaw,float width)
        {
            var label=new GameObject(text);
            label.transform.SetParent(wing,false);
            label.transform.SetLocalPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            label.transform.localScale=new(width,.47f,1);
            var mat=new Material(art.neonCyan) {name=text};
            materials.Add(mat);
            mat.SetColor("_UnlitColor",Color.white*1.45f);
            mat.SetTexture("_UnlitColorMap",PixelFont.Texture(text,new Color(.66f,.92f,1f),new Color(.02f,.033f,.074f)));
            label.AddComponent<MeshFilter>().sharedMesh=signFace;
            label.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }

        void Illuminate(Transform parent,Vector3 at,Color tint,float power=1680f)
        {
            var fixture=new GameObject("Laboratory light");
            fixture.transform.SetParent(parent,false);
            fixture.transform.localPosition=at;
            var lamp=fixture.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.lightUnit=UnityEngine.Rendering.LightUnit.Lumen;
            lamp.color=tint;
            lamp.range=power<400f?4f:10f;
            lamp.intensity=power;
            lamp.shadows=LightShadows.None;
            fixture.AddComponent<HDAdditionalLightData>();
            lamp.enabled=false;
            lamps.Add(lamp);
        }

        void Update()
        {
            var game=GameBootstrap.Instance;
            if(!game || !game.Player)return;
            var at=game.Player.transform.position;
            foreach(var lamp in lamps)
            {
                bool near=(at-lamp.transform.position).sqrMagnitude<28f*28f;
                if(lamp.enabled!=near)lamp.enabled=near;
            }
        }

        static Mesh Tube()
        {
            const int sides=32;
            var vertex=new Vector3[sides*2+2];
            var indices=new int[sides*12];
            for(int i=0;i<sides;i++)
            {
                float angle=i*Mathf.PI*2/sides;
                var p=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                int a=i*2,b=(i+1)%sides*2;
                vertex[a]=p;vertex[a+1]=p+Vector3.up;
                int n=i*12;
                indices[n]=a;indices[n+1]=b;indices[n+2]=a+1;
                indices[n+3]=b;indices[n+4]=b+1;indices[n+5]=a+1;
                indices[n+6]=sides*2;indices[n+7]=b;indices[n+8]=a;
                indices[n+9]=sides*2+1;indices[n+10]=a+1;indices[n+11]=b+1;
            }
            vertex[sides*2+1]=Vector3.up;
            var mesh=new Mesh {name="Closed stasis capsule"};
            mesh.vertices=vertex;mesh.triangles=indices;
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }

        void OnDestroy()
        {
            if(tube)Destroy(tube);
            if(signFace)Destroy(signFace);
            foreach(var material in materials) Destroy(material);
        }
    }
}

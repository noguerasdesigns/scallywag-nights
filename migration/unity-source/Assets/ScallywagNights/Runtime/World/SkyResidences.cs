using System.Collections.Generic;
using ScallywagNights.Characters;
using ScallywagNights.Game;
using ScallywagNights.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // Four deliberately different plans share the commercial core and its physical lift shaft.
    internal sealed class SkyResidences : MonoBehaviour
    {
        readonly List<Material> owned = new();
        readonly List<Home> homes = new();
        readonly Dictionary<string, Stack<Resident>> pool = new();
        readonly List<Resident> residents = new();
        bool disposing;
        SkyCityNavigation navigation;
        void EnsureHome(Home home)
        {
            if(!home.contents){Furnish(home);BuildNavigation(home);}
        }
        internal static readonly List<SkyResidences> All = new();
        internal static IEnumerable<Vector3> Walkers()
        {
            foreach (var floor in All) foreach (var actor in floor.residents)
                if (actor && actor.gameObject.activeInHierarchy) yield return actor.transform.position;
        }
        Material white, dark, oak, brass, velvet, terrazzo, screenMaterial; RenderTexture picture; Camera broadcast; float nextBroadcast;
        Material Finish(string name, Color color, float metal = 0, float smooth = .45f, string texture = null)
        {
            var m = new Material(Shader.Find("HDRP/Lit")) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", color); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (texture != null)
            {
                string surface = texture == "marble" ? "marble_01" : texture == "wood_floor" ? "oak_veneer_01" : null;
                var diffuseMap = surface != null ? Resources.Load<Texture2D>("Housing/Surfaces/" + surface + "_color") : null;
                m.SetTexture("_BaseColorMap", diffuseMap ? diffuseMap : Resources.Load<Texture2D>("Bodega/" + texture));
                m.SetTextureScale("_BaseColorMap", new Vector2(2, 2));
                var normal = surface != null ? Resources.Load<Texture2D>("Housing/Surfaces/" + surface + "_normal") : null;
                if (normal) { m.SetTexture("_NormalMap", normal); m.SetFloat("_NormalScale", .35f); m.EnableKeyword("_NORMALMAP_TANGENT_SPACE"); }
            }
            HDMaterial.ValidateMaterial(m); owned.Add(m); return m;
        }
        internal static void Build(Transform parent)
        {
            var owner = new GameObject("Brickell residential collection").AddComponent<SkyResidences>();
            owner.transform.SetParent(parent, false); All.Add(owner);
            owner.white = owner.Finish("Honed pale limestone", new Color(.83f,.82f,.77f), smooth:.58f, texture:"marble");
            owner.dark = owner.Finish("Polished graphite stone", new Color(.07f,.085f,.10f), smooth:.68f, texture:"marble");
            owner.oak = owner.Finish("Quarter-cut oak", new Color(.65f,.48f,.31f), smooth:.38f, texture:"wood_floor");
            owner.brass = owner.Finish("Brushed champagne bronze", new Color(.66f,.43f,.19f), .86f,.62f);
            owner.velvet = owner.Finish("Deep petrol woven finish", new Color(.045f,.17f,.18f), smooth:.12f);
            owner.terrazzo = owner.Finish("Miami pale terrazzo", new Color(.76f,.80f,.77f), smooth:.36f, texture:"terrazzo");
            owner.AddHome("01 · Gallery Residence", new Vector3(-8.15f,18,-9.3f),180,13.1f,15.2f,0);
            owner.AddHome("02 · Nightfall Loft", new Vector3(9.35f,18,-9.3f),180,15.5f,15.2f,1);
            owner.AddHome("03 · Deco Collector", new Vector3(-8.15f,18,9.3f),0,13.1f,15.2f,2);
            owner.AddHome("04 · Biscayne Garden", new Vector3(9.35f,18,9.3f),0,15.5f,15.2f,3);
            owner.AddHome("05 · Crown House",new Vector3(1.3f,26,0),0,30.5f,33.5f,4);
        }
        void AddHome(string name, Vector3 centre, float yaw, float width, float depth, int style)
        {
            var root = new GameObject(name).transform; root.SetParent(transform,false); root.localPosition=centre; root.localRotation=Quaternion.Euler(0,yaw,0);
            var home = new Home { root=root, W=width, D=depth, style=style, penthouse=style==4 };
            homes.Add(home); Shell(home);
        }
        Transform Panel(Transform parent,string title,Vector3 at,Vector3 size,Material material,bool solid=true)
        {
            var go=new GameObject(title).transform;go.SetParent(parent,false);go.localPosition=at;go.localScale=size;
            go.gameObject.AddComponent<MeshFilter>().sharedMesh=WorldAssets.Instance.cube;
            go.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            if(solid)go.gameObject.AddComponent<BoxCollider>();if(title=="Penthouse stair tread")go.gameObject.AddComponent<SkyWalkable>();return go;
        }
        void Wall(Transform parent,string title,Vector3 a,Vector3 b,float height,Material material)
        {
            var delta=b-a;var p=Panel(parent,title,(a+b)*.5f+Vector3.up*height*.5f,new Vector3(.12f,height,delta.magnitude),material);
            p.localRotation=Quaternion.LookRotation(delta,Vector3.up);
        }
        void Door(Transform parent,Vector3 at,Material finish,string label)
        {
            var frame=new GameObject(label).transform;frame.SetParent(parent,false);frame.localPosition=at;
            Panel(frame,"Door jamb",new Vector3(-.69f,1.22f,0),new Vector3(.10f,2.44f,.16f),brass);
            Panel(frame,"Door jamb",new Vector3(.69f,1.22f,0),new Vector3(.10f,2.44f,.16f),brass);
            Panel(frame,"Door head",new Vector3(0,2.45f,0),new Vector3(1.48f,.12f,.16f),brass);
            var pivot=new GameObject("Residential automatic hinge").transform;pivot.SetParent(frame,false);pivot.localPosition=new Vector3(.65f,0,0);
            Panel(pivot,"Detailed timber door",new Vector3(-.64f,1.2f,0),new Vector3(1.27f,2.4f,.07f),finish);
            Panel(pivot,"Recessed door pull",new Vector3(-1.10f,1.05f,-.05f),new Vector3(.025f,.32f,.045f),brass,false);
            pivot.gameObject.AddComponent<AutoDoor>();
        }
        void Partition(Transform parent,float x,float z0,float z1,float opening,Material finish,float height=3.2f)
        {
            if(opening-.8f>z0)Wall(parent,"Room partition",new Vector3(x,0,z0),new Vector3(x,0,opening-.8f),height,finish);
            if(opening+.8f<z1)Wall(parent,"Room partition",new Vector3(x,0,opening+.8f),new Vector3(x,0,z1),height,finish);
        }
        void Shell(Home home)
        {
            var r=home.root;float w=home.W,d=home.D;var finish=home.style==1?dark:home.style==2?oak:white;
            // A furnished corridor on the common floor opens to each apartment. Outer glazing belongs to the tower shell.
            if(!home.penthouse)
            {
                float front=-d*.5f;
                for(int side=-1;side<=1;side+=2)
                    Wall(r,"Apartment corridor wall",new Vector3(side*.8f,0,front),new Vector3(side*w*.5f,0,front),7.8f,finish);
                Panel(r,"Entrance transom",new Vector3(0,5.15f,front),new Vector3(1.6f,5.4f,.12f),finish);
                Door(r,new Vector3(0,0,front),finish,"Residence entrance");
                Wall(r,"Party wall",new Vector3(home.style is 0 or 3 ? -w*.5f : w*.5f,0,front),new Vector3(home.style is 0 or 3 ? -w*.5f : w*.5f,0,d*.5f),7.8f,finish);
                float outer=home.style is 0 or 3 ? w*.5f : -w*.5f;
                Wall(r,"Private panoramic side window",new Vector3(outer,0,front),new Vector3(outer,0,d*.5f),7.8f,WorldAssets.Instance.storeGlass);
                Wall(r,"Private panoramic rear window",new Vector3(-w*.5f,0,d*.5f),new Vector3(w*.5f,0,d*.5f),7.8f,WorldAssets.Instance.storeGlass);
                Panel(r,"Bathroom ceiling",new Vector3(-w*.5f+1.65f,2.9f,d*.5f-1.85f),new Vector3(3.3f,.12f,3.7f),finish);
                // Plans change room proportions and circulation, as well as furniture collections.
                float divider=home.style switch {0=>1.1f,1=>-1.6f,2=>.3f,_=>2.1f};
                Partition(r,divider,-d*.5f+2,d*.5f,-.6f,finish);
                Wall(r,"Enclosed bathroom wall",new Vector3(-w*.5f+3.3f,0,d*.5f-3.7f),new Vector3(-w*.5f+3.3f,0,d*.5f),2.8f,finish);
                Wall(r,"Bathroom return",new Vector3(-w*.5f,0,d*.5f-3.7f),new Vector3(-w*.5f+1.2f,0,d*.5f-3.7f),2.8f,finish);
                Wall(r,"Bathroom return",new Vector3(-w*.5f+2.6f,0,d*.5f-3.7f),new Vector3(-w*.5f+3.3f,0,d*.5f-3.7f),2.8f,finish);
                home.entry=r.TransformPoint(new Vector3(0,.06f,front+1.1f));
            }
            else
            {
                // Crown House uses the same left-side lift corridor, with an open double-height south salon.
                home.entry=r.TransformPoint(new Vector3(-w*.5f+1,.08f,-12));
                Partition(r,4,-d*.5f,d*.5f,-2,oak,3.4f);
                Wall(r,"Private bedroom partition",new Vector3(4,0,6),new Vector3(w*.5f,0,6),3.4f,oak);
                Wall(r,"Penthouse bathroom partition",new Vector3(-w*.5f,0,9),new Vector3(-5,0,9),3.2f,white);
            }
        }
        internal static Bounds LocalBounds(Transform root)
        {
            var b=new Bounds();bool first=true;
            foreach(var mf in root.GetComponentsInChildren<MeshFilter>())if(mf.sharedMesh)
            {
                var local=mf.sharedMesh.bounds;var matrix=root.worldToLocalMatrix*mf.transform.localToWorldMatrix;
                for(int i=0;i<8;i++)
                {
                    var p=matrix.MultiplyPoint3x4(local.center+Vector3.Scale(local.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                    if(first){first=false;b=new Bounds(p,Vector3.zero);}else b.Encapsulate(p);
                }
            }
            return b;
        }
        Transform Asset(Transform parent,string id,Vector3 at,float width,float yaw=0,bool solid=true)
        {
            _=BodegaInterior.Ready;
            GameObject prefab=Resources.Load<GameObject>("Housing/"+id);
            if(!prefab)prefab=Resources.Load<GameObject>("Marina/"+(id=="lounge_sofa"?"sofa_02":id=="lounge_chair"?"modern_arm_chair_01":id));
            if(!prefab)prefab=Resources.Load<GameObject>("Bodega/ph_"+id);
            var root=new GameObject("Residential furniture · "+id).transform;root.SetParent(parent,false);root.localPosition=at;root.localRotation=Quaternion.Euler(0,yaw,0);
            Transform visual;
            if(prefab)visual=Instantiate(prefab,root,false).transform;
            else
            {
                var p=BodegaInterior.Get(id);if(p==null){Debug.LogError("[residences] Missing approved furnishing "+id);Destroy(root.gameObject);return null;}
                visual=new GameObject(id).transform;visual.SetParent(root,false);visual.gameObject.AddComponent<MeshFilter>().sharedMesh=p.mesh;visual.gameObject.AddComponent<MeshRenderer>().sharedMaterials=p.mats;
            }
            var b=LocalBounds(root);float scale=width/Mathf.Max(.01f,b.size.x);
            visual.localScale*=scale;visual.localPosition-=new Vector3(b.center.x,b.min.y,b.center.z)*scale;
            var normalized=new Bounds(new Vector3(0,b.size.y*scale*.5f,0),b.size*scale);
            if(solid){var c=root.gameObject.AddComponent<BoxCollider>();c.center=normalized.center;c.size=normalized.size;}
            Seat.Configure(root,id,normalized);
            if (id == "WeightBench") { var seat=root.gameObject.AddComponent<Seat>();seat.pose=SeatPose.Bench;seat.facing=90;seat.positions=new[]{new Vector3(0,normalized.size.y*.95f,0)};seat.entry=seat.exit=new Vector3(.9f,0,0); }
            if (id == "event_screen")
            {
                EnsureBroadcast();
                foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    var materials=renderer.sharedMaterials;bool changed=false;
                    for(int i=0;i<materials.Length;i++)if(materials[i]&&materials[i].name.StartsWith("event_screen")){materials[i]=screenMaterial;changed=true;}
                    if(changed)renderer.sharedMaterials=materials;
                }
            }
            return root;
        }
        void Light(Transform parent,Vector3 at,int style)
        {
            var g=new GameObject("Residential architectural light");g.transform.SetParent(parent,false);g.transform.localPosition=at;
            var l=g.AddComponent<UnityEngine.Light>();l.type=LightType.Point;l.lightUnit=LightUnit.Lumen;l.intensity=200;l.range=7;
            l.color=style==1?new Color(.5f,.78f,1):new Color(1,.87f,.69f);g.AddComponent<HDAdditionalLightData>().volumetricDimmer=0;
        }
        void Kitchen(Transform parent,Vector3 at,int style,float yaw=0)
        {
            var root=new GameObject(style==1?"Gallery kitchen island":"Residential fitted kitchen").transform;root.SetParent(parent,false);root.localPosition=at;root.localRotation=Quaternion.Euler(0,yaw,0);
            Asset(root,"range",new Vector3(0,0,0),.85f);Asset(root,"hood",new Vector3(0,1.8f,0),1.0f,0,false);
            Asset(root,"kitchen_fridge",new Vector3(1.2f,0,0),.95f);Asset(root,"sink",new Vector3(-1.1f,0,0),.9f);
            Asset(root,"wall_unit",new Vector3(-2.2f,0,0),1.1f);Asset(root,"prep_table",new Vector3(-1.0f,0,-1.7f),1.6f);
            Asset(root,"espresso_machine",new Vector3(-1.1f,.91f,-1.7f),.5f,0,false);
            Asset(root,"bar_stool",new Vector3(-1.1f,0,-2.6f),.5f,180);Asset(root,"glass_water",new Vector3(-1.5f,.93f,-1.7f),.08f,0,false);
        }
        void Bathroom(Transform parent,Vector3 at,int style)
        {
            var root=new GameObject("Private bathroom").transform;root.SetParent(parent,false);root.localPosition=at;
            Asset(root,"toilet",new Vector3(-.9f,0,.7f),.58f,180);Asset(root,"sink_vanity",new Vector3(.65f,0,-.6f),.95f);
            Asset(root,"mirror_lit",new Vector3(.65f,1.1f,-1),.85f,0,false);
            Asset(root,"BathTub",new Vector3(.6f,0,1.15f),1.7f,90);
            // Walk-in shower, actual transparent enclosure and a drain/fitting from the imported sanitary kit.
            Panel(root,"Shower screen",new Vector3(-.2f,1.2f,-.5f),new Vector3(.035f,2.4f,1.3f),WorldAssets.Instance.storeGlass);
        }
        void Dining(Transform root,Vector3 at,int style)
        {
            Asset(root,style==2?"table_round":"table_square",at,1.2f);
            foreach(int side in new[]{-1,1})
            {
                Asset(root,"chair_bistro",at+new Vector3(side*.95f,0,0),.5f,-side*90);
                Asset(root,"plate",at+new Vector3(side*.38f,.78f,0),.25f,0,false);
                Asset(root,"glass_water",at+new Vector3(side*.35f,.78f,.30f),.07f,0,false);
            }
        }
        void Furnish(Home home)
        {
            var root=new GameObject("Streamed home furnishings").transform;root.SetParent(home.root,false);home.contents=root;
            float w=home.W,d=home.D;int s=home.style;
            var floor=s==1?dark:s==2?oak:s==3?terrazzo:white;
            Panel(root,"Residential finished floor",new Vector3(0,.015f,0),new Vector3(w,.03f,d),floor,false);
            if(home.penthouse){Penthouse(home,root);return;}
            // Distinct plans: gallery axis, reversed nightfall plan, diagonal Deco salon, garden kitchen/dining axis.
            float side=s==1?-1:1;
            var living=new Vector3(-side*w*.24f,0,-1.8f+(s==2?1.4f:0));
            var couch=Asset(root,"lounge_sofa",living,2.65f,s==2?90:0);
            Asset(root,"vip_table",living+new Vector3(s==2?1.3f:0,0,s==2?0:1.25f),1.0f);
            Asset(root,"lounge_chair",living+new Vector3(-1.7f,0,1.9f),.9f,145);
            Asset(root,"event_screen",living+new Vector3(0,.65f,3.2f),1.6f,180);
            Panel(root,"Bound living-room rug",living+new Vector3(0,.05f,1),new Vector3(3.8f,.016f,3.8f),s==1?velvet:s==2?dark:terrazzo,false);
            var bed=new Vector3(side*w*.28f,0,d*.17f);Asset(root,new[]{"BedMinimal","BedCyber","BedDeco","BedMiami"}[s],bed,2.25f,s==1?90:180);
            Asset(root,"vip_table",bed+new Vector3(-1.65f,0,.7f),.55f);Asset(root,"candle_jar",bed+new Vector3(-1.65f,.50f,.7f),.13f,0,false);
            Asset(root,"wall_unit",new Vector3(side*(w*.5f-1),0,d*.5f-1.5f),1.3f,90);
            Asset(root,"mirror_full",new Vector3(side*(w*.5f-1.1f),0,-.5f),.8f,-side*90);
            Kitchen(root,new Vector3(-side*(w*.27f),0,-d*.5f+1),s,180);
            Dining(root,new Vector3(side*w*.25f,0,-d*.30f),s);
            Bathroom(root,new Vector3(-w*.5f+1.65f,0,d*.5f-1.85f),s);
            Asset(root,"steel_frame_shelves_01",new Vector3(-side*(w*.5f-1),0,.5f),.8f,side*90);
            Asset(root,"potted_plant_04",new Vector3(w*.5f-.8f,0,d*.5f-.8f),.65f);
            Asset(root,"potted_plant_04",new Vector3(-w*.5f+.8f,0,-d*.5f+3),.55f);
            for(int band=0;band<5;band++)
            {
                var sculpture=Panel(root,"Original geometric wall sculpture",new Vector3(2.0f+band*.18f,1.7f,-d*.5f+.12f),new Vector3(.055f,.65f+band*.12f,.06f),s==1?velvet:brass,false);
                sculpture.localRotation=Quaternion.Euler(0,0,-20+band*10);
            }
            if(s is 1 or 2)
            {
                Asset(root,"prep_table",new Vector3(side*w*.25f,0,d*.5f-1.4f),1.3f);
                Asset(root,"laptop",new Vector3(side*w*.25f,.93f,d*.5f-1.4f),.4f,0,false);
                Asset(root,"chair_diner",new Vector3(side*w*.25f,0,d*.5f-2.4f),.52f);
            }
            foreach(var p in new[]{new Vector3(-w*.25f,2.7f,-d*.20f),new Vector3(w*.25f,2.7f,d*.2f)})
            {Light(root,p,s);Asset(root,"pendant_lamp",p+Vector3.up*.5f,.55f,0,false);}
            home.activities=new[]{home.entry,root.TransformPoint(living+new Vector3(1.6f,0,1)),root.TransformPoint(new Vector3(0,0,-d*.25f)),root.TransformPoint(bed+new Vector3(-1.4f,0,-1.3f))};
        }
        void Penthouse(Home home,Transform root)
        {
            // Double-height south salon; private suites, gym and cinema occupy the north mezzanine.
            var salon=new Vector3(-6,0,-7);
            Asset(root,"lounge_sofa",salon,3.4f,90);Asset(root,"lounge_sofa",salon+new Vector3(6,0,0),3.4f,270);
            Asset(root,"vip_table",salon+new Vector3(3,0,0),1.6f);Asset(root,"event_screen",new Vector3(-3,1.1f,-14.5f),3.2f);
            Kitchen(root,new Vector3(-9,0,3),4,90);Dining(root,new Vector3(-1,0,4),2);
            Asset(root,"BedDeco",new Vector3(10,0,11),2.5f,180);Bathroom(root,new Vector3(-9,0,12),4);
            Asset(root,"rail_rack",new Vector3(10,0,3),2.6f);Asset(root,"mirror_full",new Vector3(12,0,4),1.0f,270);
            Asset(root,"dj_booth",new Vector3(10,0,-10),2.5f);Asset(root,"champagne",new Vector3(10,1.05f,-10),.15f,0,false);
            Asset(root,"bar_stool",new Vector3(9,0,-8.5f),.55f,180);Asset(root,"bar_stool",new Vector3(11,0,-8.5f),.55f,180);
            Asset(root,"prep_table",new Vector3(9,6,8),2);Asset(root,"laptop",new Vector3(9,6.93f,8),.45f,0,false);
            Asset(root,"chair_diner",new Vector3(9,6,6.7f),.6f);Asset(root,"BedMinimal",new Vector3(9,6,13.5f),2.25f,180);
            Asset(root,"event_screen",new Vector3(-7,6.8f,15.5f),2.7f,180);
            for(int row=0;row<2;row++)for(int i=0;i<2;i++)Asset(root,"lounge_chair",new Vector3(-8+i*2,6,11+row*2),1.0f);
            Asset(root,"potted_plant_04",new Vector3(-11,0,-12),1.1f);Asset(root,"potted_plant_04",new Vector3(12,0,-13),1.0f);
            // Physical stairs join the two internal levels; the shared lift also stops at both.
            const int steps=30;for(int i=0;i<steps;i++)Panel(root,"Penthouse stair tread",new Vector3(-9,.2f*(i+1)-.04f,-1+i*.35f),new Vector3(2.6f,.08f,.37f),oak);
            var ramp=new Mesh {name="Penthouse continuous stair collision"};ramp.vertices=new[]{new Vector3(-10.3f,0,-1.2f),new Vector3(-7.7f,0,-1.2f),new Vector3(-7.7f,6,9.45f),new Vector3(-10.3f,6,9.45f)};ramp.triangles=new[]{0,2,1,0,3,2};ramp.RecalculateBounds();home.meshes.Add(ramp);var rampGo=new GameObject(ramp.name);rampGo.transform.SetParent(root,false);rampGo.AddComponent<MeshCollider>().sharedMesh=ramp;rampGo.AddComponent<SkyWalkable>();
            for(int side=-1;side<=1;side+=2)
            {
                var rail=Panel(root,"Stair glass balustrade",new Vector3(-9+side*1.31f,3.65f,4.125f),new Vector3(.06f,1.15f,12.2f),WorldAssets.Instance.storeGlass);rail.localRotation=Quaternion.Euler(-29.4f,0,0);
            }
            // A sunken, contained plunge pool has real floor and walls, not an unsupported water plane.
            Panel(root,"Penthouse pool basin",new Vector3(-2,-.06f,-12.5f),new Vector3(4.3f,.12f,3.6f),white);
            foreach(int side in new[]{-1,1})
            {
                Panel(root,"Pool edge",new Vector3(-2+side*2.05f,.35f,-12.5f),new Vector3(.18f,.7f,3.6f),white);
                Panel(root,"Pool edge",new Vector3(-2,.35f,-12.5f+side*1.7f),new Vector3(4.3f,.7f,.18f),white);
            }
            Panel(root,"Penthouse plunge pool",new Vector3(-2,.42f,-12.5f),new Vector3(3.85f,.018f,3.15f),(LuxuryMarina.Instance ? LuxuryMarina.Instance.water : WorldAssets.Instance.storeGlass),false);
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)Light(root,new Vector3(x*10,3,z*10),4);
            Asset(root,"ExerciseBike",new Vector3(-12,6,3),.9f,90);Asset(root,"WeightBench",new Vector3(-12,6,6),1.25f);
            Light(root,new Vector3(-7,8,8),4);Light(root,new Vector3(9,8,10),4);
            home.activities=new[]{home.entry,root.TransformPoint(new Vector3(-3,0,-5)),root.TransformPoint(new Vector3(-4,0,4)),root.TransformPoint(new Vector3(8,0,8))};
        }
        float nextScan;
        void Update()
        {
            var gb=GameBootstrap.Instance;if(!gb||!gb.Player||Time.unscaledTime<nextScan)return;nextScan=Time.unscaledTime+.5f;
            foreach(var home in homes)
            {
                var p=home.root.InverseTransformPoint(gb.Player.transform.position);
                bool close=Mathf.Abs(p.y)<(home.penthouse?12:5)&&new Vector2(p.x,p.z).sqrMagnitude<48*48;
                if(close&&!home.contents){Furnish(home);BuildNavigation(home);if(home.people.Count==0)SpawnResident(home);}
                else if(!close&&home.contents&&(Mathf.Abs(p.y)>16||new Vector2(p.x,p.z).sqrMagnitude>65*65))Unload(home);
            }
        }
        void BuildNavigation(Home home)
        {
            if(!navigation)navigation=GetComponentInParent<SkyCityNavigation>();
            if(navigation){navigation.Invalidate();navigation.Rebuild();}
        }
        void SpawnResident(Home home)
        {
            if(!navigation||!navigation.Ready||!CharacterCatalog.Instance)return;
            int count=home.penthouse?3:1;var ids=CharacterCatalog.UpperCityCivilians;
            for(int i=0;i<count;i++)
            {
                string id=ids[(home.style+i*3)%ids.Length];Resident actor=null;
                if(pool.TryGetValue(id,out var spare)&&spare.Count>0)actor=spare.Pop();
                if(!actor)
                {
                    var slot=new GameObject("Resident navigation root");slot.transform.SetParent(transform,false);slot.transform.SetPositionAndRotation(home.entry,home.root.rotation);
                    var model=CharacterCatalog.Instance.Spawn(id,home.entry,home.root.rotation,slot.transform);if(!model){Destroy(slot);continue;}
                    var target=slot.AddComponent<Actor>();target.characterId=id;target.faction=Factions.Civilian;
                    var body=slot.AddComponent<CapsuleCollider>();body.radius=.27f;body.height=1.65f;body.center=new Vector3(0,.825f,0);
                    actor=slot.AddComponent<Resident>();actor.id=id;
                }
                actor.transform.SetParent(transform,true);actor.gameObject.SetActive(true);actor.Initialize(this,home,i);residents.Add(actor);home.people.Add(actor);
            }
        }
        void Unload(Home home)
        {
            foreach(var actor in home.people)if(actor)
            {
                if(!disposing&&actor.Travelling)continue;
                actor.Stop();residents.Remove(actor);
                if(disposing)continue;
                actor.transform.SetParent(transform,true);actor.gameObject.SetActive(false);
                if(!pool.TryGetValue(actor.id,out var spare))pool[actor.id]=spare=new Stack<Resident>();spare.Push(actor);
            }
            home.people.RemoveAll(actor=>!actor||disposing||!actor.Travelling);
            if(navigation)navigation.Invalidate();
            foreach(var mesh in home.meshes)if(mesh)Destroy(mesh);home.meshes.Clear();if(home.contents)Destroy(home.contents.gameObject);home.contents=null;
        }
        void EnsureBroadcast()
        {
            if(picture)return;
            picture=new RenderTexture(512,288,16){name="Live New Miami residential broadcast"};picture.Create();
            screenMaterial=new Material(Shader.Find("HDRP/Unlit")){name="Residential live city channel"};screenMaterial.SetTexture("_UnlitColorMap",picture);screenMaterial.SetColor("_UnlitColor",Color.white*.65f);owned.Add(screenMaterial);
            var camera=new GameObject("Residential live bay camera");camera.transform.SetParent(transform,false);camera.transform.localPosition=new Vector3(130,90,-80);camera.transform.localRotation=Quaternion.Euler(9,55,0);
            broadcast=camera.AddComponent<Camera>();broadcast.enabled=false;broadcast.targetTexture=picture;broadcast.farClipPlane=2500;broadcast.nearClipPlane=.3f;broadcast.fieldOfView=60;
        }
        void LateUpdate()
        {
            if(!broadcast||Time.unscaledTime<nextBroadcast||!homes.Exists(h=>h.contents))return;
            nextBroadcast=Time.unscaledTime+1;broadcast.Render();
        }
        void OnDestroy(){disposing=true;All.Remove(this);foreach(var home in homes)Unload(home);foreach(var m in owned)if(m)Destroy(m);if(picture){picture.Release();Destroy(picture);}}
        sealed class Home
        {
            internal Transform root,contents;internal float W,D;internal int style;internal bool penthouse;internal Vector3 entry;internal Vector3[] activities;
            internal readonly List<Resident> people=new();internal readonly List<Mesh> meshes=new();
        }
        sealed class Resident : MonoBehaviour
        {
            internal string id;SkyResidences owner;Home home;NavMeshAgent agent;Animator animator;HumanPoser poser;Actor actor;
            Seat seat;int seatSlot,step;float until;bool sitting;Vector3 goal;
            int tripStage,visitFloor,visitChoice;Vector3 visitPoint;VerticalLift lift;
            internal bool Travelling=>tripStage!=0;
            int HomeFloor=>home.penthouse?4:3;
            bool AtGoal=>!agent.pathPending&&(!agent.hasPath||agent.remainingDistance<.32f);
            bool Go(Vector3 destination)
            {
                if(!agent.enabled||!agent.isOnNavMesh||!NavMesh.SamplePosition(destination,out var hit,.7f,NavMesh.AllAreas)||Mathf.Abs(hit.position.y-destination.y)>.4f)return false;
                var path=new NavMeshPath();if(!agent.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
                agent.SetPath(path);goal=hit.position;return true;
            }
            bool BeginVisit()
            {
                visitChoice=step+home.style;
                if(!Stores.Instance||!Stores.Instance.TrySkyVisit(SkyCity.Site,visitChoice,out visitPoint,out visitFloor))return false;
                lift=owner.GetComponentInParent<SkyCityNavigation>().GetComponentInChildren<VerticalLift>();
                if(!lift||!Go(lift.WaitingAt(HomeFloor)))return false;
                tripStage=1;return true;
            }
            void Visit()
            {
                if(!lift){tripStage=0;return;}
                if(tripStage==1&&AtGoal)tripStage=2;
                if(tripStage==2)
                {
                    if(lift.IsUsing(agent))return;
                    if(Mathf.Abs(transform.position.y-lift.CabinAt(lift.StopHeights[visitFloor]).y)<.35f)
                    {if(Go(visitPoint))tripStage=3;}
                    else lift.TryJourney(agent,HomeFloor,visitFloor);
                }
                else if(tripStage==3&&AtGoal)
                {
                    tripStage=4;until=Time.time+12+home.style*3;
                    foreach(var candidate in Stores.Instance.SkySeats(SkyCity.Site,visitChoice))
                    {
                        if(Mathf.Abs(candidate.transform.position.y-transform.position.y)>1)continue;
                        for(int i=0;i<candidate.Capacity;i++)
                        {
                            if(candidate.Occupant(i))continue;
                            for(int approach=0;approach<4;approach++)
                            {
                                if(!Go(candidate.Approach(i,approach)))continue;
                                if(candidate.TryClaim(transform,i)){seat=candidate;seatSlot=i;tripStage=8;return;}
                            }
                        }
                    }
                }
                else if(tripStage==8&&AtGoal)
                {
                    if(!seat||seat.Occupant(seatSlot)!=transform){tripStage=4;return;}
                    Sit();tripStage=9;until=Time.time+18+home.style*3;
                }
                else if(tripStage==9&&Time.time>=until)
                {
                    if(!FreeExit(out var exit)){until=Time.time+2;return;}
                    seat.Release(transform);seat=null;sitting=false;poser.seatHeight=-1;
                    transform.position=exit;agent.enabled=true;agent.Warp(exit);
                    if(Go(lift.WaitingAt(visitFloor)))tripStage=5;else tripStage=4;
                }
                else if(tripStage==4&&Time.time>=until){if(Go(lift.WaitingAt(visitFloor)))tripStage=5;}
                else if(tripStage==5&&AtGoal)tripStage=6;
                else if(tripStage==6)
                {
                    if(lift.IsUsing(agent))return;
                    if(Mathf.Abs(transform.position.y-lift.CabinAt(lift.StopHeights[HomeFloor]).y)<.35f)
                    {owner.EnsureHome(home);if(Go(home.entry))tripStage=7;}
                    else lift.TryJourney(agent,visitFloor,HomeFloor);
                }
                else if(tripStage==7&&AtGoal){tripStage=0;until=Time.time+6;}
            }
            void Sit()
            {
                agent.enabled=false;var p=seat.Position(seatSlot);
                var floor=seat.transform.TransformPoint(new Vector3(seat.positions[seatSlot].x,seat.entry.y,seat.positions[seatSlot].z));
                transform.SetPositionAndRotation(floor,seat.Heading);poser.seatHeight=p.y-floor.y;
                poser.footHeight=seat.pose==SeatPose.Stool?Mathf.Max(0,poser.seatHeight-.5f):0;poser.kneeForward=.4f;
                sitting=true;if(animator)animator.SetFloat("Speed",0);
            }
            internal void Initialize(SkyResidences owner,Home home,int index)
            {
                this.owner=owner;this.home=home;step=index*2+home.style;seat=null;sitting=false;tripStage=0;
                animator=GetComponentInChildren<Animator>();actor=GetComponent<Actor>();poser=GetComponent<HumanPoser>();if(!poser)poser=gameObject.AddComponent<HumanPoser>();poser.seatHeight=-1;
                agent=GetComponent<NavMeshAgent>();if(!agent)agent=gameObject.AddComponent<NavMeshAgent>();agent.enabled=false;
                agent.radius=.27f;agent.height=1.75f;agent.speed=1.05f+index*.08f;agent.acceleration=2.4f;agent.angularSpeed=160;
                var at=home.entry+home.root.right*index*.5f;if(NavMesh.SamplePosition(at,out var hit,2,NavMesh.AllAreas))
                {transform.position=hit.position;agent.enabled=true;agent.Warp(hit.position);}
                if(animator){animator.SetBool("Grounded",true);animator.SetFloat("Speed",0);animator.SetBool("Dance",false);}
                until=Time.time+1+index*2;
            }
            bool FreeExit(out Vector3 point)
            {
                point=seat?seat.ExitFor(seatSlot):transform.position;
                if(!NavMesh.SamplePosition(point,out var hit,1.2f,NavMesh.AllAreas)||Mathf.Abs(hit.position.y-transform.position.y)>1)return false;
                point=hit.position;return true;
            }
            internal void Stop()
            {
                if(lift)lift.CancelJourney(agent);tripStage=0;
                if(seat)seat.Release(transform);seat=null;sitting=false;if(poser)poser.seatHeight=-1;if(agent)agent.enabled=false;
            }
            void Update()
            {
                if(actor&&actor.dead){Stop();return;}
                if(tripStage!=0)
                {
                    if(animator)animator.SetFloat("Speed",agent&&agent.enabled&&agent.isOnNavMesh?agent.velocity.magnitude:0);
                    Visit();return;
                }
                if(sitting)
                {
                    if(!seat||!seat.isActiveAndEnabled){Stop();return;}
                    if(Time.time<until)return;
                    if(!FreeExit(out var exit)){until=Time.time+2;return;}
                    seat.Release(transform);seat=null;poser.seatHeight=-1;sitting=false;transform.position=exit;agent.enabled=true;agent.Warp(exit);until=Time.time+1;return;
                }
                if(!agent||!agent.enabled||!agent.isOnNavMesh)return;
                if(animator){float speed=agent.velocity.magnitude;if(speed<.025f)animator.SetFloat("Speed",0);else animator.SetFloat("Speed",speed,.12f,Time.deltaTime);}
                if(agent.pathPending||agent.hasPath&&agent.remainingDistance>.28f)return;
                if(seat)
                {
                    if(seat.Occupant(seatSlot)==transform&&(transform.position-goal).sqrMagnitude<.35f)
                    {
                        Sit();until=Time.time+10+(step*7%24);return;
                    }
                    seat.Release(transform);seat=null;
                }
                if(Time.time<until)return;step++;until=Time.time+5+step%8;
                if(step%5==0&&BeginVisit())return;
                if(step%3==0)
                {
                    foreach(var candidate in home.contents.GetComponentsInChildren<Seat>())for(int i=0;i<candidate.Capacity;i++)
                    {
                        if(candidate.Occupant(i))continue;
                        for(int approach=0;approach<4;approach++)
                        {
                            if(!NavMesh.SamplePosition(candidate.Approach(i,approach),out var entry,.6f,NavMesh.AllAreas)||Mathf.Abs(entry.position.y-transform.position.y)>.4f)continue;
                            var path=new NavMeshPath();if(!agent.CalculatePath(entry.position,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                            if(candidate.TryClaim(transform,i)){seat=candidate;seatSlot=i;goal=entry.position;agent.SetDestination(goal);return;}
                        }
                    }
                }
                if(home.activities==null||home.activities.Length==0)return;goal=home.activities[step%home.activities.Length];
                if(NavMesh.SamplePosition(goal,out var destination,1.5f,NavMesh.AllAreas))agent.SetDestination(destination.position);
            }
            void OnDisable(){Stop();}
        }
    }
}

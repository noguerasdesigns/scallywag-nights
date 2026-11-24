using System;
using System.Collections;
using System.Collections.Generic;
using ScallywagNights.Game;
using ScallywagNights.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal sealed class LuxuryMarina : MonoBehaviour
    {
        internal static LuxuryMarina Instance { get; private set; }
        internal readonly List<MarinaYacht> Yachts = new();
        internal MarinaGeometry geometry;
        internal Material paint, chrome, teak, glass, stone, fabric, leather, dark, warm, cyan, gold, water;
        readonly List<Material> materials = new();
        readonly List<Texture2D> textures = new();
        readonly Dictionary<string,Material> signs = new();
        Mesh signMesh;
        readonly List<Transform> lounges = new();
        // Keep the complete row in the bay beside the Towers, beyond the river approach.
        internal static Vector3 Entrance => Instance ? Instance.transform.TransformPoint(new Vector3(3077,.35f,-610)) : new Vector3(3447,.35f,770);
        internal static bool OnVessel(Vector3 point) => Instance && Instance.Find(point);
        internal MarinaYacht Find(Vector3 point)
        {
            foreach(var yacht in Yachts)if(yacht && yacht.Contains(point))return yacht;
            return null;
        }

        void Awake()=>Instance=this;
        void Start()
        {
            var tower=WorldData.Load().tower;
            var firstBerth=tower!=null?new Vector3(tower.x+368,0,tower.z+15):new Vector3(3494,0,560);
            transform.position=firstBerth-new Vector3(3124,0,-820);
            geometry=new MarinaGeometry();
            var a=WorldAssets.Instance;
            paint=Material(a.metalDark,"Pearl marine polyurethane",new Color(.89f,.91f,.94f),.32f,.85f);
            chrome=Material(a.metalDark,"Polished marine stainless",new Color(.60f,.67f,.73f),.96f,.87f);
            teak=Material(a.concrete,"Quarter-sawn teak",new Color(.37f,.19f,.079f),0,.49f);
            stone=Material(a.concrete,"Calacatta marble",new Color(.73f,.72f,.68f),.05f,.73f);
            fabric=Material(a.concrete,"Woven marine upholstery",new Color(.71f,.70f,.63f),0,.24f);
            leather=Material(a.metalDark,"Saddle leather",new Color(.24f,.10f,.043f),0,.41f);
            dark=Material(a.metalDark,"Carbon composite",new Color(.025f,.034f,.047f),.65f,.69f);
            gold=Material(a.metalDark,"Champagne bronze",new Color(.64f,.42f,.14f),.85f,.72f);
            glass=new Material(a.storeGlass){name="Marine architectural glass"};materials.Add(glass);
            glass.SetColor("_BaseColor",new Color(.23f,.44f,.49f,.13f));
            warm=Emission(a.neonCyan,"Warm deck illumination",new Color(1.4f,.72f,.30f));
            cyan=Emission(a.neonCyan,"Submerged hull illumination",new Color(.035f,.73f,1.1f));
            water=Material(a.towerGlass,"Illuminated pool surface",new Color(.035f,.34f,.39f),.48f,.96f);
            Surface(teak,0);Surface(stone,1);Surface(fabric,2);Surface(leather,3);Surface(dark,4);
            BuildQuay();
            BuildYacht(0);
            gameObject.AddComponent<MarinaQuayLife>().Build(this);
            StartCoroutine(CompleteFleet());
        }

        IEnumerator CompleteFleet()
        {
            // Sovereign was commissioned and verified first. Spread the remaining mesh work across frames.
            for(int index=1;index<10;index++)
            {
                yield return null;
                BuildYacht(index);
            }
        }

        internal Material Material(Material source,string label,Color color,float metal,float smooth)
        {
            var m=new Material(source){name=label,enableInstancing=true};
            m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
            materials.Add(m);return m;
        }
        Material Emission(Material source,string label,Color color)
        {
            var m=new Material(source){name=label,enableInstancing=true};m.SetTexture("_UnlitColorMap",Texture2D.whiteTexture);
            m.SetColor("_UnlitColor",color);materials.Add(m);return m;
        }

        void Surface(Material material,int style)
        {
            const int n=256;var pixels=new Color[n*n];var normal=new Color[n*n];var mask=new Color[n*n];
            var random=new System.Random(101+style);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float grain=(float)random.NextDouble(),line=Mathf.Sin(x*.31f+Mathf.Sin(y*.04f)*.9f);
                float value=style==0 ? .72f+line*.10f+grain*.1f : style==1 ? .91f-Mathf.Pow(Mathf.Abs(Mathf.Sin(x*.033f+y*.023f+Mathf.Sin(y*.07f))),32)*.3f :
                    style==2 ? .84f+(((x+y)%2)*.10f) : style==3 ? .82f+grain*.15f : .74f+((x/3+y/3)%2)*.16f;
                if(style==0&&x%64<2)value=.13f;
                pixels[y*n+x]=new Color(value,value,value);
                float bump=(grain-.5f)*(style==2?.18f:.055f);
                normal[y*n+x]=new Color(.5f+bump,.5f+bump,1);
                mask[y*n+x]=new Color(style==4?.65f:0,1,1,style==0?.45f:style==1?.8f:.35f);
            }
            Texture2D Make(Color[] data,bool linear)
            {
                var t=new Texture2D(n,n,TextureFormat.RGBA32,true,linear){wrapMode=TextureWrapMode.Repeat};
                t.SetPixels(data);t.Apply(true,true);textures.Add(t);return t;
            }
            material.SetTexture("_BaseColorMap",Make(pixels,false));
            material.SetTexture("_NormalMap",Make(normal,true));material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MaskMap",Make(mask,true));material.EnableKeyword("_MASKMAP");
            material.SetTextureScale("_BaseColorMap",new Vector2(2,2));
        }

        void BuildQuay()
        {
            var g=geometry;
            // A piled quay and shore bridge preserve the source coastline and the water beneath them.
            var slab=g.Part(transform,"Piled marina promenade",g.Round,new Vector3(3110,.37f,-596),new Vector3(10,.50f,496),stone,true);
            for(int i=0;i<42;i++)
            {
                float z=-841+i*12;
                g.Part(transform,"Quay pile",g.Cylinder,new(3110,-2,z),new(1,5,1),dark);
                g.Part(transform,"Promenade edge light",g.Round,new(3115.05f,.62f,z),new(.05f,.05f,3),warm);
                if(i%3==0)
                {
                    g.Part(transform,"Bollard base",g.Round,new(3113.8f,.68f,z),new(.58f,.13f,.7f),dark);
                    g.Part(transform,"Mooring bollard",g.Cylinder,new(3113.8f,.94f,z),new(.21f,.5f,.21f),chrome);
                    g.Bar(transform,"Bollard crossbar",new(3113.5f,1.10f,z),new(3114.1f,1.1f,z),.13f,chrome);
                }
            }
            g.Part(transform,"Shore access bridge",g.Round,new(3090,.34f,-610),new(40,.45f,5),stone,true);
            foreach(int side in new[]{-1,1})
                g.Bar(transform,"Shore bridge handrail",new(3071,1.44f,-610+side*2.4f),new(3109,1.44f,-610+side*2.4f),.065f,chrome);
            // The original seawall remains operational beneath this crossing.
            MarinaAccessLift.Create(this,new Vector3(3074,.65f,-603),"Towers promenade marina lift");
            MarinaAccessLift.Create(this,new Vector3(3109,.65f,-603),"Marina quay bridge lift");
            geometry.Part(transform,"Flood-safe pedestrian bridge",geometry.Round,new Vector3(3091.5f,49.17f,-606),
                new Vector3(39,.16f,3),stone,true);
            foreach(int side in new[]{-1,1})
                geometry.Bar(transform,"Marina skybridge balustrade",new Vector3(3072,50.3f,-606+side*1.4f),
                    new Vector3(3111,50.3f,-606+side*1.4f),.07f,chrome);
            Label(transform,"SCALLYWAG TOWERS MARINA",new(3100,3.8f,-606),90,10);
            for(int i=0;i<10;i++)
            {
                float z=-820+i*48;
                g.Part(transform,"Shore power pedestal",g.Round,new(3106.5f,1.2f,z-10),new(.65f,1.2f,.47f),paint,true);
                g.Part(transform,"Power status",g.Round,new(3106.85f,1.4f,z-10),new(.03f,.11f,.23f),cyan);
            }
        }

        internal void BuildYacht(int index)
        {
            if(Yachts.Exists(y=>y.Index==index))return;
            var root=new GameObject(MarinaYacht.Names[index]).transform;root.SetParent(transform,false);
            root.localPosition=new Vector3(3124,0,-820+index*48);
            root.localRotation=Quaternion.Euler(0,90,0);
            var yacht=root.gameObject.AddComponent<MarinaYacht>();Yachts.Add(yacht);yacht.Build(this,index);
        }

        internal void Label(Transform parent,string text,Vector3 at,float yaw,float width)
        {
            var label=new GameObject(text).transform;label.SetParent(parent,false);label.localPosition=at;
            label.localRotation=Quaternion.Euler(0,yaw,0);label.localScale=new Vector3(width,width*.12f,1);
            if(!signMesh)
            {
                var quad=new Mesh();
                quad.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(.5f,.5f),new Vector3(-.5f,.5f)};
                quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};quad.triangles=new[]{0,2,1,0,3,2};quad.RecalculateNormals();signMesh=geometry.Keep(quad);
            }
            var mesh=signMesh;
            if(!signs.TryGetValue(text,out var m))
            {
                m=Emission(WorldAssets.Instance.neonCyan,text,Color.white*.95f);
                m.SetTexture("_UnlitColorMap",PixelFont.Texture(text,new Color(.91f,.80f,.55f),new Color(.015f,.024f,.035f)));
                signs[text]=m;
            }
            label.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;label.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m;
        }

        internal void Lamp(Transform parent,Vector3 at)
        {
            var light=new GameObject("Warm marine downlight").AddComponent<Light>();light.transform.SetParent(parent,false);
            light.transform.localPosition=at;light.type=LightType.Point;light.lightUnit=LightUnit.Lumen;
            light.intensity=240;light.range=7;light.color=new Color(1,.78f,.52f);light.shadows=LightShadows.None;
            light.gameObject.AddComponent<HDAdditionalLightData>();
        }

        void OnDestroy()
        {
            geometry?.Dispose();foreach(var m in materials)if(m)Destroy(m);foreach(var t in textures)if(t)Destroy(t);
            if(Instance==this)Instance=null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // Surveyed plan geometry is separate from the original city archive. The fictional
    // raised profile is explicit in the manifest; no mainland buildings are moved.
    internal sealed class CoastalInfrastructure : MonoBehaviour
    {
        [Serializable] internal sealed class Network
        {
            public string crs,attribution,verticalSource,sourceWorldSha256;
            public string[] replaceIds;public float[] bounds,anchorPoints;public RoadData[] roads;
        }
        sealed class Chunk
        {
            internal Vector2Int key;internal readonly List<(RoadData road,int index)> spans=new();
            internal GameObject root;internal readonly List<Mesh> meshes=new();internal Bounds bounds;
            internal readonly List<(Vector3 at,Vector3 right,Quaternion rotation,float width,bool east,bool sign)> fixtures=new();
            internal readonly List<Light> lights=new();
        }
        static Network data;static bool checkedData;
        internal static CoastalInfrastructure Instance{get;private set;}
        readonly Dictionary<Vector2Int,Chunk> chunks=new();readonly List<Material> owned=new();
        Material pavement,concrete,rail,white,eastSign,westSign;Mesh signQuad;float nextScan;
        readonly List<Texture2D> signTextures=new();
        internal int Loaded=>chunks.Values.Count(c=>c.root);
        internal static Network Data
        {
            get
            {
                if(checkedData)return data;checkedData=true;
                var file=Path.Combine(Application.streamingAssetsPath,"Coastal/network.json");if(!File.Exists(file))return null;
                var candidate=JsonUtility.FromJson<Network>(File.ReadAllText(file));
                using var sha=SHA256.Create();string hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Path.Combine(WorldData.CityFolder,"world.json")))).Replace("-","").ToLowerInvariant();
                if(candidate?.roads==null||candidate.sourceWorldSha256!=hash){Debug.LogWarning("[coast] Source city changed; rebuild the surveyed extension before activating it.");return null;}
                return data=candidate;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){Instance=null;data=null;checkedData=false;}
        internal static void Install(WorldData world)
        {
            var chart=Data;if(chart==null)return;
            var replaced=new HashSet<string>(chart.replaceIds??Array.Empty<string>());
            world.roads=world.roads.Where(r=>!replaced.Contains(r.id)).Concat(chart.roads).ToArray();
            world.bounds=new[]{Mathf.Min(world.bounds[0],chart.bounds[0]),Mathf.Min(world.bounds[1],chart.bounds[1]),Mathf.Max(world.bounds[2],chart.bounds[2]),Mathf.Max(world.bounds[3],chart.bounds[3])};
        }
        internal static bool MappedJunction(float x,float z)
        {
            var anchors=Data?.anchorPoints;if(anchors==null)return false;
            for(int i=0;i+2<anchors.Length;i+=3)
                if(Mathf.Abs(anchors[i]-x)<.05f&&Mathf.Abs(anchors[i+2]-z)<.05f)return true;
            return false;
        }
        internal static bool PublicCauseway(Vector3 point)
        {
            var roads=Data?.roads;if(roads==null)return false;
            foreach(var road in roads)
            {
                if(road.name!="MacArthur Causeway"&&road.name!="5th Street")continue;
                float margin=road.width*.5f+2;
                for(int i=0;i<road.pts.Length/2-1;i++)
                {
                    var a=Point(road,i);var b=Point(road,i+1);var d=b-a;
                    if(point.x<Mathf.Min(a.x,b.x)-margin||point.x>Mathf.Max(a.x,b.x)+margin||point.z<Mathf.Min(a.z,b.z)-margin||point.z>Mathf.Max(a.z,b.z)+margin)continue;
                    float t=Mathf.Clamp01(((point.x-a.x)*d.x+(point.z-a.z)*d.z)/Mathf.Max(.001f,d.x*d.x+d.z*d.z));var closest=a+d*t;
                    if(Mathf.Abs(point.y-closest.y)<3.5f&&new Vector2(point.x-closest.x,point.z-closest.z).sqrMagnitude<margin*margin)return true;
                }
            }
            return false;
        }
        void Awake(){Instance=this;}
        void Start()
        {
            if(Data==null){enabled=false;return;}
            var art=WorldAssets.Instance;
            Material Finish(string title,Color color,float smooth)
            {
                var material=new Material(art.concrete){name=title,enableInstancing=true};
                material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",smooth);owned.Add(material);return material;
            }
            pavement=Finish("MacArthur wet asphalt",new Color(.065f,.07f,.08f),.48f);
            concrete=Finish("MacArthur structural concrete",new Color(.39f,.42f,.42f),.24f);
            rail=Finish("MacArthur galvanized parapets",new Color(.42f,.47f,.51f),.56f);rail.SetFloat("_Metallic",.72f);
            white=Finish("MacArthur road markings",new Color(.80f,.83f,.80f),.26f);
            foreach(var road in Data.roads)for(int i=0;i<road.pts.Length/2-1;i++)
            {
                var a=Point(road,i);var b=Point(road,i+1);if((b-a).sqrMagnitude<.01f)continue;
                var cell=WorldData.CellOf((a.x+b.x)*.5f,(a.z+b.z)*.5f);
                if(!chunks.TryGetValue(cell,out var chunk))chunks[cell]=chunk=new Chunk{key=cell};
                chunk.spans.Add((road,i));
            }
            Material Sign(string text)
            {
                var texture=PixelFont.CreateTexture(text,Color.white,new Color(.015f,.11f,.075f),5,3);
                signTextures.Add(texture);var material=new Material(Shader.Find("HDRP/Unlit")){name=text};material.SetTexture("_UnlitColorMap",texture);material.SetColor("_UnlitColor",Color.white*1.3f);owned.Add(material);return material;
            }
            eastSign=Sign("MIAMI BEACH  /  5TH ST");westSign=Sign("DOWNTOWN  /  I-395");
            signQuad=new Mesh{name="Causeway directional sign face"};signQuad.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)};signQuad.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};signQuad.triangles=new[]{0,1,2,0,2,3};signQuad.RecalculateNormals();
            var placed=new List<Vector3>();
            foreach(var road in Data.roads.Where(r=>r.name=="MacArthur Causeway"))for(int i=0;i<road.pts.Length/2-1;i+=5)
            {
                var at=Point(road,i);if(placed.Exists(p=>(p-at).sqrMagnitude<55*55))continue;
                var forward=Point(road,i+1)-at;forward.y=0;if(forward.sqrMagnitude<.001f)continue;forward.Normalize();
                var right=Vector3.Cross(Vector3.up,forward);var key=WorldData.CellOf(at.x,at.z);if(!chunks.TryGetValue(key,out var chunk))continue;
                chunk.fixtures.Add((at,right,Quaternion.LookRotation(forward),road.width,forward.x>0,placed.Count%8==0));placed.Add(at);
            }
        }
        internal static Vector3 Point(RoadData road,int i)=>new(road.pts[i*2],road.elevations!=null&&i<road.elevations.Length?road.elevations[i]:road.deck,road.pts[i*2+1]);
        internal bool HasGroundNear(Vector3 point)
        {
            foreach(var chunk in chunks.Values)if(chunk.root&&chunk.bounds.Contains(new Vector3(point.x,chunk.bounds.center.y,point.z)))return true;
            return false;
        }
        void Update()
        {
            var gb=GameBootstrap.Instance;if(!gb||!gb.Player||Time.unscaledTime<nextScan)return;nextScan=Time.unscaledTime+.12f;
            Vector3 focus=gb.Player.transform.position;Chunk nearest=null;float distance=480*480;
            foreach(var chunk in chunks.Values)
            {
                var centre=new Vector3((chunk.key.x+.5f)*250,focus.y,-(chunk.key.y+.5f)*250);
                float d=(centre-focus).sqrMagnitude;
                if(chunk.root&&d>720*720)Release(chunk);
                else if(!chunk.root&&d<distance){nearest=chunk;distance=d;}
            }
            if(nearest!=null)Build(nearest);
            foreach(var chunk in chunks.Values)foreach(var lamp in chunk.lights)if(lamp)lamp.enabled=(lamp.transform.position-focus).sqrMagnitude<110*110;
        }
        void Build(Chunk chunk)
        {
            chunk.root=new GameObject("Surveyed MacArthur structures "+chunk.key);chunk.root.transform.SetParent(transform,false);
            var structures=new Megacity.Batches(chunk.root.transform,"Bridge structure",chunk.meshes);
            var surfaces=new Megacity.Batches(chunk.root.transform,"Bridge pavement",chunk.meshes);
            var markings=new Megacity.Batches(chunk.root.transform,"Bridge lane markings",chunk.meshes);
            foreach(var (road,index)in chunk.spans)
            {
                var a=Point(road,index);var b=Point(road,index+1);var direction=b-a;float length=direction.magnitude;
                var rotation=Quaternion.LookRotation(direction);var up=rotation*Vector3.up;var right=rotation*Vector3.right;var centre=(a+b)*.5f;
                structures.Box(centre-up*.40f,rotation,new Vector3(road.width,.8f,length+.12f),concrete);
                surfaces.Box(centre+up*.008f,rotation,new Vector3(road.width-.12f,.016f,length+.08f),pavement);
                foreach(int side in new[]{-1,1})
                {
                    var edge=centre+right*side*(road.width*.5f-.13f);
                    structures.Box(edge+up*.30f,rotation,new Vector3(.26f,.60f,length+.10f),concrete);
                    structures.Box(edge+up*.98f,rotation,new Vector3(.10f,.12f,length+.10f),rail);
                    structures.Box(edge+up*.70f,rotation,new Vector3(.07f,.55f,.09f),rail);
                    markings.Box(centre+right*side*(road.width*.5f-.62f)+up*.019f,rotation,new Vector3(.11f,.012f,length+.05f),white);
                }
                if(index%2==0)for(int lane=1;lane<Mathf.Max(1,road.lanes);lane++)
                    markings.Box(centre+right*((lane/(float)road.lanes-.5f)*(road.width-1.4f))+up*.021f,rotation,new Vector3(.10f,.012f,Mathf.Min(3,length)),white);
                // Paired concrete piers and a crosshead physically carry the elevated deck.
                // End-to-end sampling uses original road indices, so chunk boundaries do not duplicate piers.
                if(index%5==0&&centre.y>2.2f)
                {
                    float foot=-12f,top=centre.y-.82f;
                    foreach(int side in new[]{-1,1})structures.Box(new Vector3(centre.x,foot+(top-foot)*.5f,centre.z)+right*side*road.width*.30f,Quaternion.Euler(0,rotation.eulerAngles.y,0),new Vector3(1.10f,top-foot,1.35f),concrete);
                    structures.Box(centre-up*.95f,rotation,new Vector3(road.width*.82f,.65f,1.70f),concrete);
                }
            }
            foreach(var fixture in chunk.fixtures)
            {
                var post=fixture.at+fixture.right*(fixture.width*.5f+.50f);
                structures.Box(post+Vector3.up*3.5f,Quaternion.identity,new Vector3(.14f,7,.14f),rail);
                structures.Box(post+Vector3.up*7-fixture.right*.9f,fixture.rotation,new Vector3(1.9f,.12f,.13f),rail);
                var head=post+Vector3.up*6.96f-fixture.right*1.8f;
                surfaces.Box(head,fixture.rotation,new Vector3(.65f,.09f,.32f),WorldAssets.Instance.neonCyan);
                var go=new GameObject("Causeway carriageway lamp");go.transform.SetParent(chunk.root.transform,false);go.transform.position=head;
                var light=go.AddComponent<Light>();light.type=LightType.Point;light.lightUnit=LightUnit.Lumen;light.intensity=18000;light.range=34;light.color=new Color(.98f,.90f,.76f);light.shadows=LightShadows.None;go.AddComponent<HDAdditionalLightData>();chunk.lights.Add(light);
                if(fixture.sign)
                {
                    var at=fixture.at+Vector3.up*7.5f;
                    structures.Box(at,fixture.rotation,new Vector3(fixture.width+1.2f,.18f,.20f),rail);
                    structures.Box(at-Vector3.up*.50f,fixture.rotation,new Vector3(5.2f,1.05f,.08f),concrete);
                    var sign=new GameObject("Causeway public direction sign");sign.transform.SetParent(chunk.root.transform,false);sign.transform.SetPositionAndRotation(at-Vector3.up*.50f-fixture.rotation*Vector3.forward*.045f,fixture.rotation);sign.transform.localScale=new Vector3(5.05f,.94f,1);sign.AddComponent<MeshFilter>().sharedMesh=signQuad;sign.AddComponent<MeshRenderer>().sharedMaterial=fixture.east?eastSign:westSign;
                }
            }
            bool first=true;
            foreach(var renderer in structures.Build(true))
            {
                var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
                renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
                renderer.shadowCastingMode=ShadowCastingMode.On;
                if(first){chunk.bounds=renderer.bounds;first=false;}else chunk.bounds.Encapsulate(renderer.bounds);
            }
            surfaces.Build();markings.Build();
        }
        void Release(Chunk chunk)
        {
            if(chunk.root){chunk.root.SetActive(false);Destroy(chunk.root);chunk.root=null;}
            foreach(var mesh in chunk.meshes)if(mesh)Destroy(mesh);chunk.meshes.Clear();chunk.lights.Clear();
        }
        void OnDestroy(){foreach(var chunk in chunks.Values)Release(chunk);foreach(var material in owned)if(material)Destroy(material);foreach(var texture in signTextures)if(texture)Destroy(texture);if(signQuad)Destroy(signQuad);if(Instance==this)Instance=null;}
    }
}

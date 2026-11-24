using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // Above-water geographic extension; the separate SeaDweller settlement is unchanged.
    internal sealed class SurfaceBeach : MonoBehaviour
    {
        [Serializable] internal sealed class Chart
        {
            public string sourceWorldSha256,elevationSourceSha256,attribution,verticalSource;
            public float cellSize;public float[] bounds,shoreline;
            public CellInfo[] cells;public RoadData[] roads;
        }
        static Chart chart;static bool checkedChart;
        internal static SurfaceBeach Instance{get;private set;}
        GeographicDistrict district,architecture;readonly List<Material> owned=new();
        static string Folder=>Path.Combine(Application.streamingAssetsPath,"SurfaceBeach");
        internal static Chart Data
        {
            get
            {
                if(checkedChart)return chart;checkedChart=true;
                string file=Path.Combine(Folder,"district.json");if(!File.Exists(file))return null;
                var candidate=JsonUtility.FromJson<Chart>(File.ReadAllText(file));
                using var sha=SHA256.Create();string hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Path.Combine(WorldData.CityFolder,"world.json")))).Replace("-","").ToLowerInvariant();
                if(candidate?.cells==null||candidate.sourceWorldSha256!=hash){Debug.LogWarning("[surface beach] Rebuild geographic extension for changed mainland.");return null;}
                return chart=candidate;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){chart=null;checkedChart=false;Instance=null;}
        void Awake(){Instance=this;}
        void Start()
        {
            var data=Data;if(data==null){enabled=false;return;}
            var palette=new Material[10];
            Material Finish(string title,Color color,float smooth,float metal=0)
            {
                var material=new Material(WorldAssets.Instance.concrete){name=title,enableInstancing=true};
                material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",smooth);material.SetFloat("_Metallic",metal);owned.Add(material);return material;
            }
            void SurfaceTexture(Material material,string texture,float metresPerTile,float uvPerMetre=1f)
            {
                var color=Resources.Load<Texture2D>("Havana/"+texture+"_albedo");var normal=Resources.Load<Texture2D>("Havana/"+texture+"_normal");var mask=Resources.Load<Texture2D>("Havana/"+texture+"_mask");
                if(color)material.SetTexture("_BaseColorMap",color);
                if(normal){material.SetTexture("_NormalMap",normal);material.SetFloat("_NormalScale",.45f);}
                if(mask){material.SetTexture("_MaskMap",mask);material.SetFloat("_SmoothnessRemapMin",0);material.SetFloat("_SmoothnessRemapMax",.46f);material.SetFloat("_AORemapMin",.6f);material.SetFloat("_AORemapMax",1);}
                material.SetTextureScale("_BaseColorMap",Vector2.one/(metresPerTile*uvPerMetre));HDMaterial.ValidateMaterial(material);
            }
            palette[2]=Finish("Miami Beach limestone terrain",new Color(.42f,.39f,.31f),.15f);
            palette[3]=Finish("Mapped beach streets",new Color(.085f,.09f,.10f),.38f);
            palette[4]=Finish("Silver pedestrian walkways",new Color(.48f,.53f,.57f),.46f,.65f);
            palette[5]=Finish("Lummus and South Pointe parkland",new Color(.11f,.20f,.095f),.14f);
            palette[9]=Finish("Atlantic beach sand",new Color(.73f,.66f,.48f),.11f);
            void GroundTexture(Material material,string texture,float metresPerTile)
            {
                material.SetColor("_BaseColor",Color.white);material.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Beach/Surfaces/"+texture+"_color"));material.SetTexture("_NormalMap",Resources.Load<Texture2D>("Beach/Surfaces/"+texture+"_normal"));material.SetFloat("_NormalScale",.35f);material.SetTextureScale("_BaseColorMap",Vector2.one/(.14f*metresPerTile));HDMaterial.ValidateMaterial(material);
            }
            GroundTexture(palette[9],"sand_03",2f);GroundTexture(palette[5],"grass_path_2",1f);

            district=gameObject.AddComponent<GeographicDistrict>();
            district.Configure(data.cells,Path.Combine(Folder,"cells"),data.cellSize,palette,false);
            string file=Path.Combine(Folder,"Architecture/architecture.json");
            if(File.Exists(file))
            {
                var plan=JsonUtility.FromJson<Chart>(File.ReadAllText(file));
                if(plan?.cells!=null&&plan.sourceWorldSha256==data.sourceWorldSha256&&plan.elevationSourceSha256==data.elevationSourceSha256)
                {
                    var colors=new[]{new Color(.73f,.46f,.43f),new Color(.46f,.65f,.58f),new Color(.77f,.72f,.57f),new Color(.50f,.63f,.69f),new Color(.72f,.64f,.72f),new Color(.70f,.72f,.66f),new Color(.83f,.71f,.57f),new Color(.63f,.72f,.69f)};
                    var plaster=new Material[colors.Length];for(int i=0;i<colors.Length;i++){plaster[i]=Finish("South Beach pastel plaster "+i,colors[i],.24f);SurfaceTexture(plaster[i],"stucco",3f);}
                    var skins=new Material[10];skins[6]=plaster[0];skins[7]=Finish("Beach roofs and structural floors",new Color(.34f,.35f,.34f),.30f);skins[8]=Finish("Streamline cornices",new Color(.81f,.80f,.69f),.38f);
                    SurfaceTexture(skins[7],"concrete",4f);SurfaceTexture(skins[8],"stucco",3f);
                    skins[9]=new Material(WorldAssets.Instance.storeGlass){name="Beach transparent architectural glazing",enableInstancing=true};owned.Add(skins[9]);skins[9].SetColor("_BaseColor",new Color(.28f,.43f,.45f,.16f));
                    var child=new GameObject("Mapped South Beach architecture");child.transform.SetParent(transform,false);architecture=child.AddComponent<GeographicDistrict>();
                    architecture.ConfigureFootprints(plan.cells,Path.Combine(Folder,"Architecture/cells"),plan.cellSize,skins,style:(kind,sub)=>kind==6?plaster[sub%plaster.Length]:null,nearRadius:260f,farRadius:900f,keepRadius:1150f);
                }
                else Debug.LogWarning("[surface beach] Rebuild architecture for the current terrain reference.");
            }
        }
        void Update()
        {
            var game=GameBootstrap.Instance;
            if(game&&game.Player){if(district)district.Focus(game.Player.transform.position);if(architecture)architecture.Focus(game.Player.transform.position);}
        }
        internal bool HasGroundNear(Vector3 point)
        {
            if(!district||!district.HasCell(point))return false;
            // A streamed coastal cell can contain both land and open water.
            // Loading it must never grant hover/landing support across the bay or ocean.
            return ContainsLand(point.x,point.z);
        }
        internal static bool ContainsLand(float x,float z)
        {
            var data=Data;var bounds=data?.bounds;
            if(bounds==null||x<bounds[0]||z<bounds[1]||x>bounds[2]||z>bounds[3])return false;
            var ring=data.shoreline;return ring!=null&&ring.Length>=6&&WorldData.InRing(ring,x,z);
        }
        void OnDestroy(){if(Instance==this)Instance=null;foreach(var material in owned)if(material)Destroy(material);}
    }
}

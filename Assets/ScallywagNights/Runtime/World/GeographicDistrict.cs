using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.World
{
    // Owns an independently streamed district, its render meshes and its collision surfaces.
    internal sealed class GeographicDistrict : MonoBehaviour
    {
        float loadRadius = 420f, retainRadius = 645f, detailRadius = float.PositiveInfinity,colliderRadius=float.PositiveInfinity;
        const float DetailHysteresis = 100f;
        readonly Dictionary<Vector2Int, CellInfo> sourceGrid = new();
        readonly Dictionary<string, CellInfo> detailedSources = new(), proxySources = new();
        readonly HashSet<string> detailedFailures = new(), proxyFailures = new();
        string proxyFolder;
        bool useLod;
        Func<string, bool, List<CityStreamer.Layer>> cellReader;
        readonly Dictionary<string, Cell> loaded = new();
        readonly List<string> expired = new();
        CellInfo[] sources;
        float cellSize, deadline;
        string folder;
        Material[] palette;
        bool reflect;
        Vector3 focus;
        Task<(List<CityStreamer.Layer> layers, bool skyline)> read;
        CellInfo pending;
        bool pendingDetailed;
        internal int LastScanLookups { get; private set; }
        Func<int, Material> windowMaterial;
        Func<int,int,Material> surfaceMaterial;
        bool mirrorSkyline,castShadows;

        sealed class Cell
        {
            internal GameObject root;
            internal CellInfo info;
            internal bool detailed,collisionActive;
            internal readonly List<CollisionPart> collision=new();
            internal readonly List<SupportTriangle> support=new();
            internal List<Mesh> meshes = new();
        }

        readonly struct SupportTriangle
        {
            readonly Vector2 a,b,c,min,max;
            internal SupportTriangle(Vector3 first,Vector3 second,Vector3 third)
            {
                a=new Vector2(first.x,first.z);b=new Vector2(second.x,second.z);c=new Vector2(third.x,third.z);
                min=Vector2.Min(a,Vector2.Min(b,c));max=Vector2.Max(a,Vector2.Max(b,c));
            }
            internal bool Contains(Vector2 p)
            {
                if(p.x<min.x-.001f||p.y<min.y-.001f||p.x>max.x+.001f||p.y>max.y+.001f)return false;
                float Cross(Vector2 first,Vector2 second)=>(second.x-first.x)*(p.y-first.y)-(second.y-first.y)*(p.x-first.x);
                float first=Cross(a,b),second=Cross(b,c),third=Cross(c,a);
                return !((first<-.001f||second<-.001f||third<-.001f)&&(first>.001f||second>.001f||third>.001f));
            }
        }
        sealed class CollisionPart { internal GameObject item;internal Mesh mesh;internal MeshCollider collider; }

        internal void Configure(CellInfo[] cells, string path, float size, Material[] materials, bool reflected,
            Func<int, Material> windows = null, bool skyline = false, Func<int,int,Material> style = null, bool shadows = false)
        {
            foreach(var cell in loaded.Values)Release(cell);loaded.Clear();read=null;pending=null;deadline=0;
            sources = cells ?? Array.Empty<CellInfo>();
            detailedSources.Clear(); proxySources.Clear(); sourceGrid.Clear();
            detailedFailures.Clear(); proxyFailures.Clear();
            foreach(var info in sources){detailedSources[info.key]=info;sourceGrid[new Vector2Int(info.x,info.z)]=info;}
            loadRadius=420f;retainRadius=645f;detailRadius=float.PositiveInfinity;colliderRadius=float.PositiveInfinity;useLod=false;cellReader=null;proxyFolder=null;
            folder = path;
            cellSize = size;
            palette = materials;
            reflect = reflected;
            windowMaterial = windows;
            surfaceMaterial = style;
            mirrorSkyline = skyline;
            castShadows = shadows;
        }

        // Optional LOD is explicit so original Mirror/SeaDweller behavior stays unchanged.
        // Detailed cells replace proxies atomically; both levels retain solid collision.
        internal void ConfigureLod(CellInfo[] proxyCells,string path,float nearRadius=260f,float farRadius=1100f,float keepRadius=1350f)
        {
            if(cellSize<=0)throw new InvalidOperationException("Configure the district before its LOD sources.");
            proxySources.Clear();
            foreach(var info in proxyCells??Array.Empty<CellInfo>())
            {
                proxySources[info.key]=info;
                if(!sourceGrid.ContainsKey(new Vector2Int(info.x,info.z)))sourceGrid[new Vector2Int(info.x,info.z)]=info;
            }
            proxyFolder=path;detailRadius=Mathf.Max(cellSize*.5f,nearRadius);
            loadRadius=Mathf.Max(detailRadius+DetailHysteresis,farRadius);
            retainRadius=Mathf.Max(loadRadius+cellSize*.5f,keepRadius);useLod=true;
        }

        // Regional datasets keep lightweight footprints on disk. Only the local cells are
        // expanded into window/floor meshes, on the worker, instead of global fine geometry.
        internal void ConfigureFootprints(CellInfo[] cells,string path,float size,Material[] materials,
            Func<int,int,Material> style=null,Func<Vector2,bool> exclude=null,float nearRadius=260f,float farRadius=1100f,float keepRadius=1350f,Func<string,string> cellText=null,SurveyedEnvelopes surveys=null)
        {
            Configure(cells,path,size,materials,false,style:style,shadows:true);
            ConfigureLod(cells,path,nearRadius,farRadius,keepRadius);
            cellReader = (file, detailed) => RegionalBuildingGeometry.Parse(
                cellText == null ? File.ReadAllText(file) : cellText(file), file, detailed, exclude, surveys);
            colliderRadius=Mathf.Max(420f,nearRadius+DetailHysteresis);
        }
        // Terrain/road collision remains active. Optional distance cooking applies only
        // to building walls, roofs/floors and glass; defaults preserve existing realms.
        internal void ConfigureColliderRadius(float radius)=>colliderRadius=Mathf.Max(cellSize*.5f,radius);
        void UpdateCollision(Cell cell)
        {
            bool want=Distance(cell.info)<colliderRadius+(cell.collisionActive?DetailHysteresis:0);
            if(want==cell.collisionActive)return;cell.collisionActive=want;
            foreach(var part in cell.collision)
            {
                if(want){part.collider=part.item.AddComponent<MeshCollider>();part.collider.sharedMesh=part.mesh;}
                else if(part.collider){part.collider.enabled=false;Destroy(part.collider);part.collider=null;}
            }
        }

        internal Vector3 ToWorld(Vector3 source) => transform.position + new Vector3(reflect ? -source.x : source.x, source.y, source.z);
        internal Vector3 ToSource(Vector3 world)
        {
            var relative = world - transform.position;
            if (reflect) relative.x = -relative.x;
            return relative;
        }

        internal void Focus(Vector3 at) => focus = ToSource(at);
        internal int Loaded => loaded.Count;
        internal int DetailedLoaded { get { int count=0;foreach(var cell in loaded.Values)if(cell.detailed)count++;return count; } }
        internal int ProxyLoaded => Loaded-DetailedLoaded;
        internal bool HasCell(Vector3 at)
        {
            var source = ToSource(at);
            var key = WorldData.CellOf(source.x, source.z, cellSize);
            return sourceGrid.TryGetValue(key,out var info)&&loaded.TryGetValue(info.key,out var cell)&&cell.root;
        }

        // A loaded empty/building-only cell is not ground. Water holes and clipped
        // authored areas remain unsupported even when another part of the cell is loaded.
        internal bool HasGround(Vector3 at)
        {
            var source=ToSource(at);var key=WorldData.CellOf(source.x,source.z,cellSize);
            if(!sourceGrid.TryGetValue(key,out var info)||!loaded.TryGetValue(info.key,out var cell)||!cell.root)return false;
            var local=at-transform.position;var point=new Vector2(local.x,local.z);
            foreach(var triangle in cell.support)if(triangle.Contains(point))return true;return false;
        }

        float Distance(CellInfo info)
        {
            float x = (info.x + .5f) * cellSize, z = -(info.z + .5f) * cellSize;
            return Mathf.Max(Mathf.Abs(x - focus.x), Mathf.Abs(z - focus.z));
        }

        bool WantsDetail(CellInfo info,float distance)
        {
            if(!useLod)return true;
            if(!detailedSources.ContainsKey(info.key)||detailedFailures.Contains(info.key))return false;
            if(!proxySources.ContainsKey(info.key)||proxyFailures.Contains(info.key))return true;
            return distance < detailRadius+(loaded.TryGetValue(info.key,out var cell)&&cell.detailed?DetailHysteresis:0);
        }

        void Update()
        {
            if(sources==null)return;
            if(read!=null&&read.IsCompleted)
            {
                if(read.IsFaulted)
                {
                    (pendingDetailed?detailedFailures:proxyFailures).Add(pending.key);
                    Debug.LogWarning($"[{name}] {(pendingDetailed?"detail":"proxy")} cell {pending.key}: {read.Exception?.GetBaseException().Message}");
                }
                else if(Distance(pending)<retainRadius)
                    Build(pending,read.Result.layers,read.Result.skyline,pendingDetailed);
                read=null;
            }
            if(Time.unscaledTime<deadline)return;deadline=Time.unscaledTime+.15f;
            expired.Clear();
            foreach(var pair in loaded)if(Distance(pair.Value.info)>retainRadius)expired.Add(pair.Key);
            foreach(var key in expired){Release(loaded[key]);loaded.Remove(key);}
            foreach(var cell in loaded.Values)UpdateCollision(cell);
            if(read!=null)return;
            CellInfo nearest=null;bool detailed=true;float best=float.PositiveInfinity;
            // Lookup cost depends on the active radius, not on every city cell in the dataset.
            var centre=WorldData.CellOf(focus.x,focus.z,cellSize);int reach=Mathf.CeilToInt(loadRadius/cellSize)+1;LastScanLookups=0;
            for(int x=centre.x-reach;x<=centre.x+reach;x++)for(int z=centre.y-reach;z<=centre.y+reach;z++)
            {
                LastScanLookups++;
                if(!sourceGrid.TryGetValue(new Vector2Int(x,z),out var info))continue;
                float distance=Distance(info);if(distance>=loadRadius)continue;
                bool want=WantsDetail(info,distance);
                if((want?detailedFailures:proxyFailures).Contains(info.key))continue;
                if(loaded.TryGetValue(info.key,out var current)&&current.detailed==want)continue;
                // Fill an empty nearby cell before cosmetic LOD changes further away.
                float priority=distance+(current!=null?cellSize*.35f:0);
                if(priority>=best)continue;nearest=info;detailed=want;best=priority;
            }
            if(nearest==null)return;
            pending=nearest;pendingDetailed=detailed;
            string baseFolder=detailed?folder:proxyFolder;
            string path=Path.Combine(baseFolder,nearest.key+(cellReader!=null?".json":".bin"));
            var plan=mirrorSkyline?Megacity.Data:null;
            string keyForRead=nearest.key;bool adaptMainland=mirrorSkyline;var reader=cellReader;
            read=Task.Run(()=>
            {
                if(reader!=null)return (reader(path,detailed),false);
                var bytes=File.ReadAllBytes(path);
                return (CityStreamer.Parse(bytes,adaptMainland),plan!=null&&plan.MatchesCell(keyForRead,bytes));
            });
        }

        void Build(CellInfo info, List<CityStreamer.Layer> layers, bool skyline, bool detailed)
        {
            var cell = new Cell { root = new GameObject("District cell " + info.key),info=info,detailed=detailed };
            cell.root.transform.SetParent(transform, false);
            loaded.TryGetValue(info.key,out var previous);
            if (skyline && Megacity.Data != null && WorldAssets.Instance)
            {
                Vector3 Reflect(Vector3 p) => new(-p.x, p.y, p.z);
                Material Recolor(Material m) => m.HasProperty("_UnlitColor") ? palette[8] :
                    surfaceMaterial?.Invoke(6,0) ?? palette[6];
                var shells = new Megacity.Batches(cell.root.transform, "Mirror skyline", cell.meshes, Reflect, Recolor);
                Megacity.Data.AddMirrorShells(info.key, WorldAssets.Instance, shells);
                foreach (var renderer in shells.Build(keepReadable: true)) renderer.gameObject.AddComponent<MeshCollider>();
            }
            foreach (var layer in layers)
            {
                if (layer.kind >= palette.Length || layer.i.Length == 0 || !palette[layer.kind]) continue;
                if (reflect)
                {
                    for (int i = 0; i < layer.p.Length; i++) layer.p[i].x = -layer.p[i].x;
                    if (!layer.lines)
                        for (int i = 0; i < layer.i.Length; i += 3)
                            (layer.i[i + 1], layer.i[i + 2]) = (layer.i[i + 2], layer.i[i + 1]);
                }
                if(!layer.lines&&(layer.kind is 2 or 3 or 4 || !reflect&&layer.kind==0))
                    for(int i=0;i+2<layer.i.Length;i+=3)cell.support.Add(new SupportTriangle(layer.p[layer.i[i]],layer.p[layer.i[i+1]],layer.p[layer.i[i+2]]));
                var mesh = new Mesh { name = $"District {info.key}:{layer.kind}", indexFormat = IndexFormat.UInt32 };
                cell.meshes.Add(mesh);
                mesh.vertices = layer.p;
                mesh.uv = layer.uv;
                mesh.uv2 = layer.uv2;
                mesh.SetIndices(layer.i, layer.lines ? MeshTopology.Lines : MeshTopology.Triangles, 0);
                var skin = surfaceMaterial?.Invoke(layer.kind,layer.sub);
                var resolvedMaterial=skin?skin:palette[layer.kind];
                if (!layer.lines)
                {
                    mesh.RecalculateNormals();
                    if (resolvedMaterial&&resolvedMaterial.HasProperty("_NormalMap")&&resolvedMaterial.GetTexture("_NormalMap")) mesh.RecalculateTangents();
                }
                var label = reflect && layer.kind == 3 ? "Roads " + layer.sub : palette[layer.kind].name;
                var item = new GameObject(label);
                item.transform.SetParent(cell.root.transform, false);
                item.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = item.AddComponent<MeshRenderer>();
                draw.sharedMaterial = resolvedMaterial;
                draw.shadowCastingMode = castShadows && (layer.kind is 6 or 7) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                var windows = layer.kind == 6 ? windowMaterial?.Invoke(layer.sub / 16) : null;
                if (windows) draw.sharedMaterials = new[] { draw.sharedMaterial, windows };
                if(!layer.lines&&(layer.kind is 6 or 7 or 9))cell.collision.Add(new CollisionPart{item=item,mesh=mesh});
                else if(!layer.lines&&(layer.kind is 2 or 3 or 4 || !reflect&&layer.kind==0))item.AddComponent<MeshCollider>().sharedMesh=mesh;
                else mesh.UploadMeshData(true);
            }
            UpdateCollision(cell);
            loaded[info.key]=cell;
            if(previous!=null)Release(previous);
        }

        static void Release(Cell cell)
        {
            if(cell.root){cell.root.SetActive(false);Destroy(cell.root);}
            foreach (var mesh in cell.meshes) Destroy(mesh);
        }

        void OnDestroy()
        {
            foreach(var cell in loaded.Values)Release(cell);loaded.Clear();
        }
    }
}

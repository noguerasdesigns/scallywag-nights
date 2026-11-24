using System.Collections.Generic;
using System.Linq;
using ScallywagNights.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.Traffic
{
    // The close model retains its real cabin and articulated wheels. Distant traffic
    // shares a two-draw silhouette instead of simulating hundreds of body fittings.
    internal static class RetroFleetLod
    {
        static readonly Dictionary<string,Mesh[]> meshes=new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){foreach(var pair in meshes)foreach(var mesh in pair.Value)if(mesh)Object.Destroy(mesh);meshes.Clear();}
        internal static void Configure(Transform root,string kind)
        {
            var art=WorldAssets.Instance;if(!art||!art.cube)return;
            var proxy=root.Find("Far traffic proxy");
            var detailed=root.GetComponentsInChildren<Renderer>().Where(r=>!proxy||!r.transform.IsChildOf(proxy)).ToArray();
            if(detailed.Length==0)return;
            var bounds=new Bounds();bool first=true;
            foreach(var renderer in detailed)
            {
                var local=renderer.localBounds;var matrix=root.worldToLocalMatrix*renderer.localToWorldMatrix;
                for(int corner=0;corner<8;corner++)
                {
                    var p=matrix.MultiplyPoint3x4(local.center+Vector3.Scale(local.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1)));
                    if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);
                }
            }
            var paint=detailed.FirstOrDefault(r=>r.sharedMaterial&&(r.sharedMaterial.name.Contains("Brushed stainless exterior")||r.sharedMaterial.name.Contains("Obsidian black chrome")));
            if(!proxy)
            {
                proxy=new GameObject("Far traffic proxy").transform;proxy.SetParent(root,false);
                if(!meshes.TryGetValue(kind,out var pair))
                {
                    Vector3 size=bounds.size;
                    var hull=new List<CombineInstance>();var cabin=new List<CombineInstance>();
                    void Box(List<CombineInstance> target,Vector3 at,Vector3 scale)=>target.Add(new CombineInstance{mesh=art.cube,transform=Matrix4x4.TRS(at,Quaternion.identity,scale)});
                    Box(hull,new Vector3(0,-size.y*.24f,0),new Vector3(size.x*.92f,size.y*.42f,size.z*.96f));
                    Box(cabin,new Vector3(0,size.y*.16f,-size.z*.06f),new Vector3(size.x*.74f,size.y*.48f,size.z*(kind=="van"||kind=="suv"?.67f:kind=="sport"?.28f:.45f)));
                    foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1})Box(hull,new Vector3(side*size.x*.43f,-size.y*.42f,end*size.z*.32f),new Vector3(.43f,.10f,.43f));
                    Mesh Bake(string title,List<CombineInstance> parts){var mesh=new Mesh{name=title};mesh.CombineMeshes(parts.ToArray(),true,true);return mesh;}
                    pair=new[]{Bake("Distant "+kind+" chassis",hull),Bake("Distant "+kind+" cabin",cabin)};meshes[kind]=pair;
                }
                for(int i=0;i<2;i++)
                {
                    var part=new GameObject(i==0?"Distant coachwork":"Distant cabin");part.transform.SetParent(proxy,false);
                    part.AddComponent<MeshFilter>().sharedMesh=pair[i];var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterial=i==0&&paint?paint.sharedMaterial:i==0?art.metalDark:art.glassOpaque;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                }
            }
            proxy.localPosition=bounds.center;
            var distant=proxy.GetComponentsInChildren<Renderer>();
            if(paint&&distant.Length>0){var block=new MaterialPropertyBlock();paint.GetPropertyBlock(block);distant[0].SetPropertyBlock(block);}
            var group=root.GetComponent<LODGroup>();if(!group)group=root.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]{new LOD(.07f,detailed),new LOD(.001f,distant)});group.RecalculateBounds();
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ScallywagNights.World
{
    // Surveyed placements clone an approved StoreData template, preserving its seed, dimensions,
    // category and layout. Stores remains the sole interior, service, door, staff and streaming system.
    internal static class StorefrontReplication
    {
        [Serializable] internal sealed class Placement { public string templateId; public bool allowLayoutVariant; public StoreData store; }
        [Serializable] sealed class Manifest { public int version; public Placement[] replicas; }
        static Placement[] placements=Array.Empty<Placement>();
        internal static int Count=>placements.Length;
        internal static void Install(WorldData world)
        {
            var accepted=new List<Placement>();var stores=new List<StoreData>(world.stores);
            foreach(var filename in new[]{"critical-storefronts.json","storefront-replication.json","district-storefronts.json"})
            {
                var file=Path.Combine(WorldData.CityFolder,filename);if(!File.Exists(file))continue;
                var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(file));
                foreach(var entry in manifest?.replicas??Array.Empty<Placement>())
                {
                    var source=stores.Find(s=>s.id==entry.templateId);var target=entry.store;
                    if(source==null||target==null||source.category=="nightclub"||stores.Exists(s=>s.id==target.id))continue;
                    target.category=source.category;target.seed=source.seed;target.layoutVariation=source.layoutVariation;
                    if(!entry.allowLayoutVariant){target.width=source.width;target.depth=source.depth;target.height=source.height;}
                    target.doorOffset=Mathf.Clamp(target.doorOffset,-target.width/2+1.08f,target.width/2-1.08f);
                    if(stores.Exists(s=>RoomsOverlap(s,target)))continue;
                    accepted.Add(entry);stores.Add(target);
                }
            }
            placements=accepted.ToArray();world.stores=stores.ToArray();
            Debug.Log($"[stores] {placements.Length} surveyed storefronts reuse approved business templates");
        }
        static bool RoomsOverlap(StoreData a,StoreData b)
        {
            float range=a.width+a.depth+b.width+b.depth;
            if(Mathf.Abs(a.origin[0]-b.origin[0])>range||Mathf.Abs(a.origin[1]-b.origin[1])>range)return false;
            var af=new Vector2(a.inward[0],a.inward[1]).normalized;var ar=new Vector2(af.y,-af.x);
            var bf=new Vector2(b.inward[0],b.inward[1]).normalized;var br=new Vector2(bf.y,-bf.x);
            var ac=new Vector2(a.origin[0],a.origin[1])+af*(a.depth/2);
            var bc=new Vector2(b.origin[0],b.origin[1])+bf*(b.depth/2);
            foreach(var axis in new[]{af,ar,bf,br})
            {
                float radius=Mathf.Abs(Vector2.Dot(ar,axis))*a.width/2+Mathf.Abs(Vector2.Dot(af,axis))*a.depth/2+
                    Mathf.Abs(Vector2.Dot(br,axis))*b.width/2+Mathf.Abs(Vector2.Dot(bf,axis))*b.depth/2;
                if(Mathf.Abs(Vector2.Dot(ac-bc,axis))>=radius-.04f)return false;
            }
            return true;
        }
        internal static void OpenFrontages(List<CityStreamer.Layer> layers)
        {
            if(placements.Length==0)return;
            foreach(var layer in layers)
            {
                if(layer.kind!=9||layer.lines)continue;
                var vertices=new List<Vector3>(layer.p);var uv=new List<Vector2>(layer.uv);var uv2=new List<Vector2>(layer.uv2);var indices=new List<int>();bool changed=false;
                for(int offset=0;offset+5<layer.i.Length;offset+=6)
                {
                    var unique=new List<int>(4);
                    for(int k=0;k<6;k++){int id=layer.i[offset+k];if(!unique.Contains(id))unique.Add(id);}
                    var bottom=unique.FindAll(id=>layer.p[id].y<.2f);
                    if(unique.Count!=4||bottom.Count!=2){for(int k=0;k<6;k++)indices.Add(layer.i[offset+k]);continue;}
                    int ia=bottom[0],ib=bottom[1];var a=layer.p[ia];var b=layer.p[ib];var axis=b-a;float length=axis.magnitude;
                    if(length<.01f){for(int k=0;k<6;k++)indices.Add(layer.i[offset+k]);continue;}axis/=length;
                    var cuts=new List<Vector2>();
                    foreach(var placement in placements)
                    {
                        var s=placement.store;if(s.zone!=layer.sub)continue;
                        var middle=new Vector3(s.origin[0],a.y,s.origin[1]);var delta=middle-a;
                        float along=Vector3.Dot(delta,axis);float off=(delta-axis*along).magnitude;
                        var tangent=new Vector3(s.u[0],0,s.u[1]);
                        if(Mathf.Abs(Vector3.Dot(tangent.normalized,axis))<.995f||along+s.width/2<0||along-s.width/2>length)continue;
                        if(off>.12f)
                        {   // a nested shell (podium inside podium) crossing the room behind the shopfront: open it too
                            var inward=new Vector3(s.inward[0],0,s.inward[1]).normalized;float behind=Vector3.Dot(a-middle,inward);
                            if(behind<.3f||behind>s.depth-.05f)continue;
                        }
                        cuts.Add(new Vector2(Mathf.Clamp(along-s.width/2-.02f,0,length),Mathf.Clamp(along+s.width/2+.02f,0,length)));
                    }
                    if(cuts.Count==0){for(int k=0;k<6;k++)indices.Add(layer.i[offset+k]);continue;}
                    cuts.Sort((x,y)=>x.x.CompareTo(y.x));changed=true;
                    int ita=unique.Find(id=>layer.p[id].y>.2f&&Vector3.ProjectOnPlane(layer.p[id]-a,Vector3.up).sqrMagnitude<.001f);
                    int itb=unique.Find(id=>layer.p[id].y>.2f&&Vector3.ProjectOnPlane(layer.p[id]-b,Vector3.up).sqrMagnitude<.001f);
                    var normal=Vector3.Cross(layer.p[layer.i[offset+1]]-layer.p[layer.i[offset]],layer.p[layer.i[offset+2]]-layer.p[layer.i[offset]]);
                    void Span(float from,float to)
                    {
                        if(to-from<.01f)return;int start=vertices.Count;
                        float t0=from/length,t1=to/length;
                        vertices.Add(Vector3.Lerp(a,b,t0));vertices.Add(Vector3.Lerp(layer.p[ita],layer.p[itb],t0));vertices.Add(Vector3.Lerp(a,b,t1));vertices.Add(Vector3.Lerp(layer.p[ita],layer.p[itb],t1));
                        uv.Add(Vector2.Lerp(layer.uv[ia],layer.uv[ib],t0));uv.Add(Vector2.Lerp(layer.uv[ita],layer.uv[itb],t0));uv.Add(Vector2.Lerp(layer.uv[ia],layer.uv[ib],t1));uv.Add(Vector2.Lerp(layer.uv[ita],layer.uv[itb],t1));
                        for(int n=0;n<4;n++)uv2.Add(layer.uv2[ia]);
                        bool forward=Vector3.Dot(Vector3.Cross(Vector3.up,axis),normal)>0;
                        foreach(int n in forward?new[]{0,1,2,2,1,3}:new[]{0,2,1,2,3,1})indices.Add(start+n);
                    }
                    float end=0;foreach(var cut in cuts){Span(end,cut.x);end=Mathf.Max(end,cut.y);}Span(end,length);
                }
                if(changed){layer.p=vertices.ToArray();layer.uv=uv.ToArray();layer.uv2=uv2.ToArray();layer.i=indices.ToArray();}
            }
        }
    }
}

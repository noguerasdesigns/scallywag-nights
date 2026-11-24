using System.Collections.Generic;
using ScallywagNights.Game;
using UnityEngine;
using UnityEngine.AI;

namespace ScallywagNights.World
{
    // A single navigation graph covers the real shared floors; moving between floors
    // still requires boarding the existing physical elevator.
    internal sealed class SkyDynamicDoor : MonoBehaviour { }
    internal sealed class SkyCityNavigation : MonoBehaviour
    {
        readonly List<NavMeshBuildSource> sources = new();
        NavMeshData data; NavMeshDataInstance handle;
        AsyncOperation pending;
        bool dirty = true; float nextBuild; int storeRevision = -1;
        internal bool Ready => data;
        internal void Invalidate() => dirty = true;
        void Update()
        {
            if(Stores.Instance && storeRevision != Stores.Instance.SkyNavigationRevision)
            { storeRevision = Stores.Instance.SkyNavigationRevision; dirty = true; }
            if(dirty && (pending==null || pending.isDone) && Time.unscaledTime >= nextBuild) Rebuild();
        }
        internal void Rebuild()
        {
            if(NavMesh.GetSettingsCount()==0 || pending!=null&&!pending.isDone)return;
            dirty=false;nextBuild=Time.unscaledTime+1;
            sources.Clear();
            var colliders=new List<Collider>(GetComponentsInChildren<Collider>());
            if(Stores.Instance)colliders.AddRange(Stores.Instance.SkyColliders(SkyCity.Site));
            foreach(var collider in colliders)
            {
                if(!collider || !collider.enabled || collider.isTrigger || collider.GetComponentInParent<Actor>() ||
                   collider.GetComponentInParent<AutoDoor>() || collider.GetComponentInParent<SkyDynamicDoor>() ||
                   collider.GetComponentInParent<VerticalLift>())continue;
                int area=collider.GetComponent<SkyWalkable>()?0:1;
                if(collider is BoxCollider box)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=box.transform.localToWorldMatrix*Matrix4x4.Translate(box.center),size=box.size,area=area});
                else if(collider is MeshCollider mesh && mesh.sharedMesh)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,transform=mesh.transform.localToWorldMatrix,sourceObject=mesh.sharedMesh,area=area});
            }
            var lift=GetComponentInChildren<VerticalLift>();
            if(lift)foreach(var floor in lift.StopHeights)
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(lift.CabinAt(floor)-Vector3.up*.08f,lift.transform.rotation,Vector3.one),size=new Vector3(2.4f,.16f,2.9f),area=0});
            var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=.28f;settings.agentHeight=1.75f;settings.agentClimb=.30f;settings.agentSlope=34;
            var bounds=new Bounds(transform.position+Vector3.up*20,new Vector3(42,46,42));
            // Update the same registered data in place: active agents keep their bindings.
            if(!data){data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);if(data)handle=NavMesh.AddNavMeshData(data);}
            else pending=NavMeshBuilder.UpdateNavMeshDataAsync(data,settings,sources,bounds);
        }
        void OnDestroy(){if(data)NavMeshBuilder.Cancel(data);handle.Remove();if(data)Destroy(data);}
    }
}

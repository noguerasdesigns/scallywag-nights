using UnityEngine;

namespace ScallywagNights.Player
{
    // Final-output safety for Cinemachine blends, including casts that start inside a ceiling.
    // The probe is disabled: it never participates in structural collision or gameplay triggers.
    internal sealed class CameraObstruction : System.IDisposable
    {
        readonly Transform player;
        readonly SphereCollider probe;
        readonly RaycastHit[] hits=new RaycastHit[64];
        readonly Collider[] overlaps=new Collider[64];
        float distance=-1, releaseVelocity;
        Vector3 previous;
        bool valid;
        internal CameraObstruction(Transform owner)
        {
            player=owner;
            var go=new GameObject("Camera clearance query"){hideFlags=HideFlags.HideAndDontSave,layer=2};
            probe=go.AddComponent<SphereCollider>();probe.enabled=false;
        }
        bool Relevant(Collider c)=>c&& !c.isTrigger && !c.transform.IsChildOf(player) && c!=probe;
        bool Clear(Vector3 p,float radius)
        {
            int n=Physics.OverlapSphereNonAlloc(p,radius,overlaps,PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore);
            if(n==overlaps.Length)return false;
            for(int i=0;i<n;i++)if(Relevant(overlaps[i]))return false;
            return true;
        }
        float Limit(Vector3 origin,Vector3 direction,float length,float radius,float skin)
        {
            int n=Physics.SphereCastNonAlloc(origin,radius,direction,hits,length,PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore);
            float safe=length;
            for(int i=0;i<n;i++)if(Relevant(hits[i].collider))safe=Mathf.Min(safe,Mathf.Max(0,hits[i].distance-skin));
            if(n==hits.Length)
                foreach(var hit in Physics.SphereCastAll(origin,radius,direction,length,PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore))
                    if(Relevant(hit.collider))safe=Mathf.Min(safe,Mathf.Max(0,hit.distance-skin));
            return safe;
        }
        internal Vector3 Solve(Vector3 eye,Vector3 desired,float radius,float skin,float recover,float dt)
        {
            probe.radius=radius;
            var anchor=eye;
            // A head-height pivot can briefly sit in an upper-floor lip while stepping up.
            // Search the player's own upper-body column for a clear cast origin.
            if(!Clear(anchor,radius))
            {
                bool found=false;
                for(int i=1;i<=8;i++)
                {
                    var candidate=eye-Vector3.up*(i*.1f);
                    if(Clear(candidate,radius)){anchor=candidate;found=true;break;}
                }
                if(!found)anchor=Depenetrate(eye,radius,skin);
            }
            var offset=desired-anchor;float wanted=offset.magnitude;
            if(wanted<.001f)return anchor;
            var direction=offset/wanted;
            float limit=Limit(anchor,direction,wanted,radius,skin);
            if(!valid||Vector3.Distance(previous,desired)>12){distance=limit;releaseVelocity=0;valid=true;}
            // Collision entry is bounded by the safe surface; recovery is deliberately slower.
            if(limit<distance){distance=limit;releaseVelocity=0;}
            else distance=Mathf.SmoothDamp(distance,limit,ref releaseVelocity,recover,Mathf.Infinity,Mathf.Max(.001f,dt));
            var result=anchor+direction*Mathf.Min(distance,limit);
            result=Depenetrate(result,radius,skin);
            // Depenetration must not push the camera through a floor onto another storey.
            var resolved=result-anchor;float len=resolved.magnitude;
            if(len>.001f)result=anchor+resolved/len*Limit(anchor,resolved/len,len,radius,skin);
            if(!Clear(result,radius*.98f))result=anchor;
            previous=result;return result;
        }
        Vector3 Depenetrate(Vector3 p,float radius,float skin)
        {
            for(int pass=0;pass<8;pass++)
            {
                int n=Physics.OverlapSphereNonAlloc(p,radius,overlaps,PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore);bool moved=false;
                for(int i=0;i<n;i++)
                {
                    var c=overlaps[i];if(!Relevant(c))continue;
                    if(Physics.ComputePenetration(probe,p,Quaternion.identity,c,c.transform.position,c.transform.rotation,out var direction,out float depth))
                    {p+=direction*(depth+skin);moved=true;}
                }
                if(!moved)break;
            }
            return p;
        }
        internal void Reset(){valid=false;distance=-1;releaseVelocity=0;}
        public void Dispose(){if(probe)Object.Destroy(probe.gameObject);}
    }
}

using ScallywagNights.Game;
using ScallywagNights.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ScallywagNights.World
{
    // Uses PlayerVehicle's unmodified drive, takeoff, water, collision, camera and dismount paths.
    internal sealed class MarinaPhantom : MonoBehaviour
    {
        bool occupied;float settle;
        internal static void Create(MarinaYacht yacht,LuxuryMarina marina,Transform frame)
        {
            if(!WorldAssets.Instance.hoverCar||!WorldAssets.Instance.helicopter)return;
            var ground=new Vector3(0,yacht.DeckY(7),yacht.Aft(7)+15);
            var f=new MarinaFurnishings(marina,frame);
            // Normalise imported aircraft independently of its source export units.
            Fit(WorldAssets.Instance.helicopter,frame,ground+Vector3.up*.06f,11,"Scallywag One helicopter");
            var holder=new GameObject("Scallywag Phantom").transform;holder.SetParent(frame,false);holder.localPosition=new Vector3(0,yacht.DeckY(7)+.06f,87);
            var visual=Fit(WorldAssets.Instance.hoverCar,holder,Vector3.zero,6.3f,"Executive hovercar body");
            var body=holder.gameObject.AddComponent<BoxCollider>();body.size=new Vector3(2.6f,1.5f,6.3f);body.center=new Vector3(0,.75f,0);
            var rb=holder.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;holder.gameObject.AddComponent<MarinaPhantom>();
            foreach(var renderer in visual.GetComponentsInChildren<Renderer>())
            {
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)if(mats[i]&&mats[i].name.ToLowerInvariant().Contains("paint"))mats[i]=marina.dark;
                renderer.sharedMaterials=mats;
            }
            foreach(int side in new[]{-1,1})for(int door=0;door<2;door++)
            {
                float z=-1.0f+door*1.8f;
                marina.geometry.Bar(holder,"Executive door chrome belt",new Vector3(side*1.29f,.95f,z-.7f),new Vector3(side*1.29f,.95f,z+.7f),.025f,marina.chrome);
                marina.geometry.Bar(holder,"Four door handle",new Vector3(side*1.31f,.85f,z-.15f),new Vector3(side*1.31f,.85f,z+.15f),.035f,marina.gold);
            }
            foreach(int side in new[]{-1,1})marina.geometry.Part(holder,"Cyan hover field illumination",marina.geometry.Round,new Vector3(side*1.08f,.12f,0),new Vector3(.06f,.035f,4.8f),marina.cyan);
            marina.Label(frame,"PHANTOM · SCALLYWAG LEADERSHIP",new Vector3(0,yacht.DeckY(7)+.04f,92),0,6);
        }
        static Transform Fit(GameObject prefab,Transform parent,Vector3 point,float length,string name)
        {
            var root=new GameObject(name).transform;root.SetParent(parent,false);root.localPosition=point;
            var model=Object.Instantiate(prefab,root,false).transform;
            var bounds=new Bounds();bool first=true;
            foreach(var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                var b=mf.sharedMesh.bounds;var matrix=root.worldToLocalMatrix*mf.transform.localToWorldMatrix;
                for(int i=0;i<8;i++){var p=matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}
            }
            float scale=length/Mathf.Max(.1f,bounds.size.z);model.localScale*=scale;model.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
            return root;
        }
        internal bool CanBoard(Actor actor)=>SkydeckDestinations.ExecutiveAccess(actor);
        internal void Parked(){occupied=false;settle=0;}
        void Update()
        {
            var game=GameBootstrap.Instance;if(!game||!game.Player||occupied)return;
            if(!PlayerVehicle.Driving)PlayerVehicle.Instance?.SettleMarine(transform,ref settle,Time.deltaTime);
            if(PlayerVehicle.Driving||game.Player.Frozen||game.Player.InputLocked||Vector3.Distance(game.Player.transform.position,transform.position)>4.5f)return;
            if(Keyboard.current!=null&&Keyboard.current.fKey.wasPressedThisFrame)
            {
                if(!CanBoard(game.Player.GetComponent<Actor>())){GameState.ShowBanner("Scallywag leadership access required",2);return;}
                if(PlayerVehicle.Instance&&PlayerVehicle.Instance.BoardMarine(transform)){occupied=true;transform.SetParent(null,true);}
            }
        }
    }
}

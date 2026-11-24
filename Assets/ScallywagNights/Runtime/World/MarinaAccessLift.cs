using ScallywagNights.Game;
using ScallywagNights.Player;
using UnityEngine;

namespace ScallywagNights.World
{
    // A physical shore-to-quay crossing stays above the existing 46 m flood defense.
    internal sealed class MarinaAccessLift : MonoBehaviour
    {
        Transform cabin;
        readonly Collider[] gates=new Collider[2];
        readonly Renderer[] gateRenderers=new Renderer[2];
        float position,target;
        const float Travel=48.6f;
        PlayerController rider;
        Vector3 offset;
        string prompt;
        internal static void Create(LuxuryMarina marina,Vector3 local,string label)
        {
            var root=new GameObject(label).transform;root.SetParent(marina.transform,false);root.localPosition=local;
            var lift=root.gameObject.AddComponent<MarinaAccessLift>();
            var g=marina.geometry;
            lift.cabin=new GameObject("Marina access cabin").transform;lift.cabin.SetParent(root,false);
            g.Part(lift.cabin,"Cabin floor",g.Round,new(0,-.08f,0),new(2.6f,.16f,2.8f),marina.stone,true);
            g.Part(lift.cabin,"Cabin rear glass",g.Round,new(0,1.2f,1.37f),new(2.5f,2.4f,.06f),marina.glass,true);
            for(int side=-1;side<=1;side+=2)
            {
                g.Part(lift.cabin,"Cabin side glass",g.Round,new(side*1.28f,1.2f,0),new(.06f,2.4f,2.7f),marina.glass,true);
                g.Bar(root,"Lift mast",new(side*1.5f,0,1.5f),new(side*1.5f,Travel+3,1.5f),.22f,marina.chrome);
            }
            for(int floor=0;floor<2;floor++)
            {
                var gate=g.Part(root,"Access safety gate",g.Round,new(0,floor*Travel+.7f,-1.45f),new(2.6f,1.4f,.07f),marina.chrome,true);
                lift.gates[floor]=gate.GetComponent<Collider>();lift.gateRenderers[floor]=gate.GetComponent<Renderer>();
                g.Part(root,"Access threshold",g.Round,new(0,floor*Travel-.08f,-2.7f),new(3.2f,.16f,2.6f),marina.stone,true);
                marina.Label(root,floor==0?"MARINA BRIDGE LIFT":"MARINA QUAY LIFT",new(0,floor*Travel+2.4f,-1.55f),0,3);
            }
        }
        void Update()
        {
            var game=GameBootstrap.Instance;var player=game?game.Player:null;if(!player||!cabin)return;
            if(prompt!=null&&GameState.Prompt==prompt)GameState.Prompt="";prompt=null;
            bool moving=Mathf.Abs(target-position)>.01f;
            if(moving)
            {
                position=Mathf.MoveTowards(position,target,Time.deltaTime*4.5f);
                cabin.localPosition=Vector3.up*position;
                if(rider)rider.transform.position=cabin.TransformPoint(offset);
            }
            else if(rider)
            {
                var point=cabin.TransformPoint(offset);rider.Frozen=false;rider.Teleport(point,rider.Yaw);rider=null;
            }
            for(int floor=0;floor<2;floor++)
            {
                bool closed=moving||Mathf.Abs(position-floor*Travel)>.1f;
                gates[floor].enabled=closed;gateRenderers[floor].enabled=closed;
            }
            if(moving||player.Frozen||player.Flying||player.InputLocked||Cursor.lockState!=CursorLockMode.Locked)return;
            var p=transform.InverseTransformPoint(player.transform.position);
            int level=Mathf.Abs(p.y-Travel)<.8f?1:Mathf.Abs(p.y)<.8f?0:-1;
            if(level<0||Mathf.Abs(p.x)>1.7f||p.z<-3.4f||p.z>1.3f)return;
            bool docked=Mathf.Abs(position-level*Travel)<.1f;
            bool aboard=Mathf.Abs(p.x)<1.05f&&p.z> -1.15f&&p.z<1.15f;
            prompt=docked?(aboard?"E / Y · Ride marina bridge lift":"Walk into the marina lift"):"E / Y · Call marina bridge lift";
            if(string.IsNullOrEmpty(GameState.Prompt))GameState.Prompt=prompt;
            if(!GameInput.Interact.WasPressedThisFrame())return;
            if(!docked)target=level*Travel;
            else if(aboard)
            {
                rider=player;offset=cabin.InverseTransformPoint(player.transform.position);
                target=(1-level)*Travel;player.Frozen=true;player.GetComponent<CharacterController>().enabled=false;
            }
        }
        void OnDestroy()
        {
            if(prompt!=null&&GameState.Prompt==prompt)GameState.Prompt="";
            if(!rider)return;rider.Frozen=false;rider.GetComponent<CharacterController>().enabled=true;
        }
    }
}

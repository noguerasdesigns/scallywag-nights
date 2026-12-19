using ScallywagNights.Game;
using ScallywagNights.Player;
using UnityEngine;

namespace ScallywagNights.World
{
    internal sealed class MarinaElevator : MonoBehaviour
    {
        MarinaYacht yacht;
        Transform frame,cabin;
        readonly System.Collections.Generic.List<(Collider body,Renderer view,int floor)> gates=new();
        Vector3 baseLocal;
        float height;
        int goal;
        PlayerController rider;
        Vector3 offset;
        string prompt;
        internal void Build(MarinaYacht vessel,LuxuryMarina marina,Transform movingFrame,Vector3 origin)
        {
            yacht=vessel;frame=movingFrame;baseLocal=origin;
            var g=marina.geometry;
            var shaft=new GameObject("Panoramic elevator").transform;shaft.SetParent(frame,false);shaft.localPosition=origin;
            cabin=new GameObject("Moving scenic lift cabin").transform;cabin.SetParent(shaft,false);
            g.Part(cabin,"Lift floor",g.Round,new(0,-.10f,0),new(2.6f,.2f,2.7f),marina.stone,true);
            foreach(int side in new[]{-1,1})
                g.Part(cabin,"Glass lift side",g.Round,new(0,1.1f,side*1.31f),new(2.6f,2.2f,.07f),marina.glass,true);
            g.Part(cabin,"Glass rear",g.Round,new(1.27f,1.1f,0),new(.07f,2.2f,2.6f),marina.glass,true);
            for(int d=0;d<yacht.Decks;d++)
            {
                float y=d*3.55f;
                float x=-(origin.x-(yacht.Beam*.5f-1-d*1.05f))*.5f;
                float width=Mathf.Abs(x)*2-1.1f;
                g.Part(shaft,"Elevator landing",g.Round,new(x-.65f,y-.10f,0),new(width,.20f,2.65f),marina.teak,true);
                var gate=g.Part(shaft,"Lift landing safety gate",g.Round,new(-1.38f,y+.7f,0),new(.07f,1.4f,2.6f),marina.chrome,true);
                gates.Add((gate.GetComponent<Collider>(),gate.GetComponent<Renderer>(),d));
                marina.Label(shaft,"LIFT - DECK "+(d+1),new(-1.55f,y+2.4f,1.4f),0,2);
            }
            for(int side=-1;side<=1;side+=2)
                g.Bar(shaft,"Elevator guide rail",new(1.6f,0,side*1.45f),new(1.6f,(yacht.Decks-1)*3.55f+3,side*1.45f),.13f,marina.chrome);
        }
        void Update()
        {
            var player=GameBootstrap.Instance?GameBootstrap.Instance.Player:null;if(!player||!cabin)return;
            if(prompt!=null&&GameState.Prompt==prompt)GameState.Prompt="";prompt=null;
            float target=goal*3.55f;
            bool moving=Mathf.Abs(target-height)>.01f;
            foreach(var gate in gates)
            {
                bool closed=moving||Mathf.Abs(height-gate.floor*3.55f)>.1f;
                gate.body.enabled=closed;gate.view.enabled=closed;
            }
            if(moving)
            {
                height=Mathf.MoveTowards(height,target,Time.deltaTime*1.2f);
                cabin.localPosition=Vector3.up*height;
                if(rider)rider.transform.position=cabin.TransformPoint(offset);
                return;
            }
            if(rider)
            {
                var feet=cabin.TransformPoint(offset);rider.Frozen=false;rider.Teleport(feet,rider.Yaw);rider=null;
            }
            if(player.Frozen||player.Flying||player.InputLocked||Cursor.lockState!=CursorLockMode.Locked)return;
            var local=frame.InverseTransformPoint(player.transform.position)-baseLocal;
            int deck=Mathf.RoundToInt(local.y/3.55f);
            if(deck<0||deck>=yacht.Decks||Mathf.Abs(local.y-deck*3.55f)>.7f||Mathf.Abs(local.z)>1.6f||local.x<-2.4f||local.x>1.3f)return;
            bool aboard=local.x>-.9f&&Mathf.Abs(local.z)<1.1f;
            bool docked=Mathf.Abs(height-deck*3.55f)<.1f;
            prompt=docked?(aboard?"E / Y · Lift to next deck":"Walk into the scenic lift"):"E / Y · Call scenic lift";
            if(string.IsNullOrEmpty(GameState.Prompt))GameState.Prompt=prompt;
            if(!GameInput.Interact.WasPressedThisFrame())return;
            if(!docked)goal=deck;
            else if(aboard)
            {
                goal=(deck+1)%yacht.Decks;rider=player;offset=cabin.InverseTransformPoint(player.transform.position);
                player.Frozen=true;player.GetComponent<CharacterController>().enabled=false;
            }
        }
        void OnDestroy()
        {
            if(prompt!=null&&GameState.Prompt==prompt)GameState.Prompt="";
            if(!rider)return;
            rider.Frozen=false;rider.GetComponent<CharacterController>().enabled=true;
        }
    }
}

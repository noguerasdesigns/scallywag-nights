using System.Collections.Generic;
using System.Linq;
using ScallywagNights.Characters;
using ScallywagNights.Game;
using ScallywagNights.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Unity.AI.Navigation;

namespace ScallywagNights.World
{
    internal sealed class MarinaYacht : MonoBehaviour
    {
        internal static readonly string[] Names={"Sovereign","Obsidian","Eclipse 2099","The Monarch","Neptune","Black Pearl","The Empress","Scallywag One","Atlantis","Paradise"};
        internal static readonly float[] Lengths={180,155,165,145,170,130,160,220,150,140};
        internal int Index { get; private set; }
        internal float Length => Lengths[Index];
        internal float Beam => Index==7?32:Index==0?29:Index is 4 or 8?27:Index==5?23:26;
        internal int Decks => Index==7?8:Index==0?6:5;
        internal Transform Interior {get;private set;}
        internal readonly List<Vector3> RoomCentres=new();
        internal readonly List<MarinaDoor> Doors=new();
        internal float DeckY(int deck)=>1.55f+deck*3.55f;
        internal Vector3 Boarding => transform.TransformPoint(new Vector3(0,DeckY(0),.4f));
        LuxuryMarina marina;
        MarinaGeometry geo;
        MarinaElevator elevator;
        Material hullPaint;
        Transform afloat;
        readonly List<Renderer> exterior=new();
        readonly List<MarinaCrew> crew=new();
        NavMeshDataInstance navigation;
        NavMeshData navData;
        float scan;
        readonly Dictionary<int,Mesh> stairMeshes = new();
        PlayerController passenger;
        Vector3 oldPosition;
        Quaternion oldRotation;
        Vector3 berth;
        internal bool Contains(Vector3 at)
        {
            var p=transform.InverseTransformPoint(at);
            return p.x>-Beam*.6f&&p.x<Beam*.6f&&p.z>-1&&p.z<Length+1&&p.y>-4&&p.y<DeckY(Decks)+8;
        }

        internal void Build(LuxuryMarina owner,int index)
        {
            marina=owner;geo=owner.geometry;Index=index;berth=transform.position;
            afloat=new GameObject("Buoyant vessel").transform;afloat.SetParent(transform,false);
            Color[] colors={new(.89f,.91f,.94f),new(.018f,.024f,.033f),new(.43f,.49f,.55f),new(.93f,.91f,.85f),
                new(.035f,.12f,.25f),new(.035f,.028f,.027f),new(.72f,.80f,.82f),new(.018f,.028f,.039f),
                new(.12f,.35f,.41f),new(.9f,.86f,.73f)};
            hullPaint=owner.Material(owner.paint,Names[index]+" marine finish",colors[index],index is 1 or 2 or 7?.7f:.32f,.87f);
            BuildHull();
            BuildExterior();
            BuildGangway();
            if(Index==7)MarinaPhantom.Create(this,marina,afloat);
            var group=afloat.gameObject.AddComponent<LODGroup>();
            var detailed=afloat.GetComponentsInChildren<Renderer>();
            var distant=detailed.Where(r=>r.name is "Displacement hull" or "Panoramic glazing" or "Marine window sill" or "Swept overhang" or "Swept bow deck" ||
                r.name.StartsWith("Marine deck") || r.name.StartsWith("Transom")).ToArray();
            group.SetLODs(new[]{new LOD(.09f,detailed),new LOD(.009f,distant)});
            group.RecalculateBounds();
            oldPosition=afloat.position;oldRotation=afloat.rotation;
        }

        Transform Part(Transform parent,string name,Vector3 at,Vector3 size,Material material,bool solid=false,Mesh shape=null)
        {
            var p=geo.Part(parent,name,shape?shape:geo.Round,at,size,material,solid);
            if(parent==afloat)exterior.Add(p.GetComponent<Renderer>());
            return p;
        }

        float Width(float z)
        {
            float t=z/Length;
            float stern=.90f+.10f*Mathf.SmoothStep(0,1,t*8);
            float bowStart=Index is 1 or 2?.66f:Index==4?.74f:.70f;
            if(t<=bowStart)return Beam*.5f*stern;
            float u=(t-bowStart)/(1-bowStart);
            float factor=Index==4?Mathf.Pow(1-u, .53f):Index is 1 or 2?1-u:Mathf.Sqrt(Mathf.Max(0,1-u*u));
            return Mathf.Max(.07f,Beam*.5f*factor);
        }

        void BuildHull()
        {
            var v=new List<Vector3>();var t=new List<int>();var glazing=new List<int>();var uv=new List<Vector2>();
            const int rings=160, sides=20;
            for(int i=0;i<=rings;i++)
            {
                float z=Length*i/rings,hw=Width(z);
                for(int j=0;j<=sides;j++)
                {
                    float a=Mathf.PI*j/sides;
                    float x=-Mathf.Cos(a)*hw;
                    float y=4.45f-Mathf.Pow(Mathf.Max(0,Mathf.Sin(a)),.57f)*9f;
                    if(z>Length*.86f)y=Mathf.Lerp(y,4.5f,(z/Length-.86f)/.14f*.85f);
                    v.Add(new Vector3(x,y,z));uv.Add(new Vector2(i/8f,j/8f));
                    if(i==0||j==0)continue;
                    int b=v.Count-1,a0=b-1,c=b-sides-1,d=c-1;
                    bool window=(Index is 7 or 8) && z>StairZ-16 && z<StairZ+21 && (j is >=2 and <=9 or >=12 and <=19);
                    var faces=window?glazing:t;
                    faces.Add(a0);faces.Add(d);faces.Add(c);faces.Add(a0);faces.Add(c);faces.Add(b);
                }
            }
            var hull=geo.Finish(Names[Index]+" · individually lofted hull",v,t,uv);
            if(glazing.Count>0)
            {
                hull.subMeshCount=2;hull.SetTriangles(t,0);hull.SetTriangles(glazing,1);
            }
            var shell=geo.Part(afloat,"Displacement hull",hull,Vector3.zero,Vector3.one,hullPaint);
            if(glazing.Count>0)shell.GetComponent<MeshRenderer>().sharedMaterials=new[]{hullPaint,marina.glass};
            shell.gameObject.AddComponent<MeshCollider>().sharedMesh=hull;exterior.Add(shell.GetComponent<Renderer>());
            // Stern is partitioned around the beach-club doorway, never closed across the boarding route.
            foreach(int side in new[]{-1,1})
                Part(afloat,"Transom cheeks",new(side*(Beam/4+1),2.8f,.2f),new(Beam/2-2,3.3f,.28f),hullPaint,true);
            Part(afloat,"Transom below water",new(0,-.9f,.2f),new(Beam*.89f,4.5f,.3f),hullPaint,true);
        }

        internal float DeckHalf(int d)=>Beam*.5f-1.0f-d*(Index==6?.55f:1.05f);
        internal float Aft(int d)=>d==0?0:d==1?3:Index switch
        {
            1=>7+d*6.3f,
            2=>5+d*4.5f,
            3=>7+d*5,
            4=>4+d*2.5f,
            5=>7+d*4,
            6=>3+d*2.0f,
            7=>8+d*3.7f,
            8=>5+d*3.1f,
            9=>4+d*5.7f,
            _=>7+d*3.2f
        };
        internal float Forward(int d)=>Length*(Index==6?.84f:.82f)-d*(Index is 1 or 2?9:6.5f);
        float EnclosureAft(int d)=>Aft(d)+11+(Index==9?5:Index==7&&d==1?13:0);
        float StairZ=>Length*(Index is 4 or 8?.37f:.30f);

        void DeckFloor(Transform parent,int d)
        {
            float hw=DeckHalf(d),aft=Aft(d),front=Forward(d),y=DeckY(d);
            float hole=StairZ;
            void Floor(float x,float z,float width,float depth)
                =>Part(parent,"Marine deck "+d,new(x,y-.12f,z),new(width,.24f,depth),d==0?marina.stone:marina.teak,true);
            if(d==0&&Index is not (7 or 8))Floor(0,(aft+front)/2,hw*2,front-aft);
            else
            {
                Floor(0,(aft+hole)/2,hw*2,hole-aft);
                Floor(0,(hole+10+front)/2,hw*2,front-hole-10);
                foreach(int side in new[]{-1,1})Floor(side*(hw+2.1f)/2,hole+5,hw-2.1f,10);
            }
        }

        void BuildExterior()
        {
            for(int d=0;d<Decks;d++)
            {
                DeckFloor(afloat,d);
                float y=DeckY(d),hw=DeckHalf(d),aft=Aft(d),front=Forward(d);
                bool top=d==Decks-1;
                if(!top)
                {
                    float enclosureAft=EnclosureAft(d);
                    float enclosureFront=front-7;
                    for(int side=-1;side<=1;side+=2)
                    {
                        void Glazing(float from,float to)
                        {
                            if(to<=from)return;
                            Part(afloat,"Marine window sill",new(side*(hw-.4f),y+.46f,(from+to)/2),
                                new(.22f,.92f,to-from),hullPaint,true);
                            Part(afloat,"Panoramic glazing",new(side*(hw-.4f),y+1.85f,(from+to)/2),
                                new(.10f,1.84f,to-from),marina.glass,true);
                        }
                        float liftEntry=StairZ-9;
                        bool liftDoor=side>0&&(Index is 0 or 4 or 7)&&liftEntry>enclosureAft&&liftEntry<enclosureFront;
                        if(liftDoor)
                        {
                            Glazing(enclosureAft,liftEntry-1.5f);
                            Glazing(liftEntry+1.5f,enclosureFront);
                        }
                        else Glazing(enclosureAft,enclosureFront);
                        Part(afloat,"Swept overhang",new(side*(hw-.24f),y+3.24f,(aft+front)/2),
                            new(.60f,.36f,front-aft),hullPaint);
                        for(float z=enclosureAft;z<enclosureFront;z+=5.4f)
                        {
                            if(liftDoor&&Mathf.Abs(z-liftEntry)<1.65f)continue;
                            var stanchion=Part(afloat,"Window mullion",new(side*(hw-.38f),y+1.9f,z),new(.20f,2.9f,.15f),Index==6?marina.chrome:hullPaint);
                            stanchion.localRotation=Quaternion.Euler(0,0,side*(Index is 1 or 2?15:4));
                        }
                    }
                    EndWall(afloat,enclosureAft,y,hw-.4f,"Aft salon entry",true);
                    EndWall(afloat,enclosureFront,y,hw-.4f,"Forward terrace entry",true);
                }
                Rail(afloat,new Vector3(-hw,y, aft+.6f),new Vector3(-hw,y,front-.6f));
                Rail(afloat,new Vector3(hw,y,aft+.6f),new Vector3(hw,y,front-.6f));
                foreach(int side in new[]{-1,1})
                    Rail(afloat,new Vector3(side*2.1f,y,aft+.45f),new Vector3(side*(hw-.1f),y,aft+.45f));
                if(top)
                {
                    if(Index!=7)Pool(afloat,new Vector3(-hw*.43f,y,front-15),new Vector2(hw*.65f,11),true);
                    Radar(y,front-4);
                    if(Index is 0 or 4 or 7)
                    {
                        float padZ=aft+15;
                        Part(afloat,"Helicopter landing deck",new(0,y+.015f,padZ),new(hw*1.65f,.04f,18),marina.dark,true);
                        marina.Label(afloat,"H",new(0,y+.055f,padZ),0,6);
                        var label=afloat.GetChild(afloat.childCount-1);label.localRotation=Quaternion.Euler(90,0,0);
                    }
                }
                if(d==1)
                {
                    if(Index!=7)Pool(afloat,new Vector3(-hw*.50f,y,aft+(Index==7?11:5.7f)),new Vector2(Index==7?8:5.6f,Index==7?17:7),false);
                    marina.Label(afloat,Names[Index].ToUpperInvariant(),new(0,y+2.5f,aft+10.75f),0,8);
                }
                if(d==0)
                    foreach(int side in new[]{-1,1})
                        for(float z=10;z<Length*.8f;z+=12)
                            Part(afloat,"Underwater hull light",new(side*(Width(z)+.05f),-.5f,z),new(.05f,.10f,1.2f),marina.cyan);
                for(float z=aft+2;z<front;z+=7)
                    foreach(int side in new[]{-1,1})
                        Part(afloat,"Warm toe lighting",new(side*(hw-.15f),y+.12f,z),new(.04f,.045f,3),marina.warm);
            }
            SignatureArchitecture();
            if(Index==7)
                marina.Label(afloat,"SCALLYWAG INDUSTRIES",new(0,DeckY(4)+1.7f,Aft(4)+10.7f),0,13);
            // Foredeck follows the hull taper instead of extending a rectangular tower to the bow.
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            for(int i=0;i<36;i++)
            {
                float a=Forward(1)+(Length-Forward(1))*i/36,b=Forward(1)+(Length-Forward(1))*(i+1)/36;
                int n=v.Count;
                v.Add(new(-Width(a),4.48f,a));v.Add(new(Width(a),4.48f,a));v.Add(new(Width(b),4.48f,b));v.Add(new(-Width(b),4.48f,b));
                uv.Add(new(0,a));uv.Add(new(1,a));uv.Add(new(1,b));uv.Add(new(0,b));
                t.AddRange(new[]{n,n+2,n+1,n,n+3,n+2});
                foreach(int side in new[]{-1,1})
                    geo.Bar(afloat,"Foredeck sheer rail",new(side*Width(a),5.5f,a),new(side*Width(b),5.5f,b),.055f,marina.chrome);
            }
            var deck=geo.Finish("Swept foredeck",v,t,uv);
            var floor=geo.Part(afloat,"Swept bow deck",deck,Vector3.zero,Vector3.one,marina.teak);
            floor.gameObject.AddComponent<MeshCollider>().sharedMesh=deck;exterior.Add(floor.GetComponent<Renderer>());
        }

        void SignatureArchitecture()
        {
            float top=DeckY(Decks-1),z=Forward(Decks-1)-17,hw=DeckHalf(Decks-1);
            switch(Index)
            {
                case 1:
                    // Aft-raked carbon arches and a low, angular bridge distinguish the black concept yacht.
                    for(int side=-1;side<=1;side+=2)
                        for(int deck=2;deck<Decks;deck++)
                        {
                            var brace=Part(afloat,"Swept carbon buttress",new(side*(DeckHalf(deck)-.5f),DeckY(deck)+1.3f,Aft(deck)+14),
                                new(.34f,3.7f,1.2f),marina.dark);
                            brace.localRotation=Quaternion.Euler(28,0,side*8);
                        }
                    break;
                case 2:
                    for(int side=-1;side<=1;side+=2)
                    {
                        var fin=Part(afloat,"Stealth communication fin",new(side*2.6f,top+2,z),new(.22f,5.5f,1.9f),marina.dark);
                        fin.localRotation=Quaternion.Euler(-26,0,side*-17);
                    }
                    break;
                case 3:
                    foreach(int side in new[]{-1,1})
                    {
                        var funnel=Part(afloat,"Classic oval funnel",new(side*2.2f,top+1.5f,z),new(2,3,2.8f),hullPaint,false,geo.Cylinder);
                        funnel.localRotation=Quaternion.Euler(12,0,0);
                        Part(afloat,"Funnel crown",new(side*2.2f,top+3,z+.3f),new(2.05f,.26f,2.8f),marina.dark,false,geo.Cylinder);
                        for(float pz=12;pz<Length*.7f;pz+=6)
                        {
                            var port=Part(afloat,"Classic porthole chrome rim",new(side*(Width(pz)+.03f),2.7f,pz),new(.7f,.08f,.7f),marina.chrome,false,geo.Cylinder);
                            port.localRotation=Quaternion.Euler(0,0,90);
                        }
                    }
                    break;
                case 4:
                    // Explorer carries a working-deck crane, aft tender saddles and a forward lookout.
                    var baseAt=new Vector3(hw-2,top,z-15);
                    Part(afloat,"Explorer crane pedestal",baseAt+Vector3.up*.7f,new(1.5f,1.4f,1.5f),marina.chrome,false,geo.Cylinder);
                    geo.Bar(afloat,"Articulated crane boom",baseAt+Vector3.up*1.3f,baseAt+new Vector3(0,5,4),.32f,marina.chrome);
                    geo.Bar(afloat,"Crane jib",baseAt+new Vector3(0,5,4),baseAt+new Vector3(-4,5,7),.27f,marina.chrome);
                    geo.Bar(afloat,"Crane lifting cable",baseAt+new Vector3(-4,5,7),baseAt+new Vector3(-4,1.5f,7),.025f,marina.dark);
                    break;
                case 5:
                    for(int side=-1;side<=1;side+=2)
                        geo.Bar(afloat,"Black Pearl bronze arch",new(side*hw,DeckY(2),Aft(2)+3),new(side*(hw-1.3f),top+2,Aft(3)+10),.24f,marina.gold);
                    geo.Bar(afloat,"Pearl arch crown",new(-hw+1.3f,top+2,Aft(3)+10),new(hw-1.3f,top+2,Aft(3)+10),.28f,marina.gold);
                    break;
                case 6:
                    for(int deck=2;deck<Decks-1;deck++)
                    {
                        float y=DeckY(deck),width=DeckHalf(deck)*.8f;
                        for(int panel=0;panel<12;panel++)
                        {
                            float angle=(panel-5.5f)*8*Mathf.Deg2Rad;
                            var glass=Part(afloat,"Empress curved atrium glazing",new(Mathf.Sin(angle)*width,y+1.4f,Aft(deck)+11-Mathf.Cos(angle)*3),
                                new(width*.15f,2.8f,.06f),marina.glass,true);
                            glass.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
                        }
                    }
                    break;
                case 7:
                    for(int side=-1;side<=1;side+=2)
                    {
                        var wing=Part(afloat,"Flagship chrome bridge wing",new(side*(hw+1),top-2,z-10),new(4,.42f,8),marina.chrome);
                        wing.localRotation=Quaternion.Euler(0,side*-19,0);
                        var dish=Part(afloat,"Secure satellite dish",new(side*3.7f,top+2.5f,z+4),new(2.5f,.38f,2.5f),marina.chrome,false,geo.Sphere);
                        dish.localRotation=Quaternion.Euler(side*24,0,0);
                    }
                    break;
                case 8:
                    var ring=geo.Lathe(new[]{new Vector2(1.7f,-.18f),new Vector2(2,-.1f),new Vector2(2,.1f),new Vector2(1.7f,.18f)},48);
                    Part(afloat,"Atlantis dive gantry",new(0,top+2,z-16),new(1,1,1),marina.chrome,false,ring).localRotation=Quaternion.Euler(90,0,0);
                    break;
                case 9:
                    for(int side=-1;side<=1;side+=2)
                    {
                        for(int beam=0;beam<7;beam++)
                            Part(afloat,"Tropical terrace pergola",new(side*hw*.55f,top+2.5f,Aft(Decks-1)+32+beam*.65f),
                                new(hw*.9f,.11f,.15f),marina.teak);
                        for(int post=0;post<2;post++)
                            Part(afloat,"Pergola turned column",new(side*(hw-.5f),top+1.25f,Aft(Decks-1)+31+post*5),
                                new(.18f,2.5f,.18f),marina.teak,false,geo.Cylinder);
                    }
                    break;
            }
        }

        void EndWall(Transform parent,float z,float y,float hw,string label,bool doors)
        {
            foreach(int side in new[]{-1,1})
                Part(parent,label+" frame",new(side*(hw+1.25f)/2,y+1.55f,z),new(hw-1.25f,3.1f,.18f),marina.glass,true);
            Part(parent,label+" lintel",new(0,y+2.98f,z),new(2.5f,.35f,.22f),hullPaint,true);
        }

        void Rail(Transform parent,Vector3 a,Vector3 b)
        {
            float opening=StairZ-9;
            if(parent==afloat && (Index is 0 or 4 or 7) && a.x>0 && Mathf.Abs(a.x-b.x)<.01f &&
                a.z<opening-1.5f && b.z>opening+1.5f)
            {
                Rail(parent,a,new Vector3(a.x,a.y,opening-1.5f));
                Rail(parent,new Vector3(a.x,a.y,opening+1.5f),b);
                return;
            }
            geo.Bar(parent,"Stainless handrail",a+Vector3.up*1.08f,b+Vector3.up*1.08f,.055f,marina.chrome);
            float length=(b-a).magnitude;
            for(float s=0;s<=length;s+=2.2f)
            {
                var p=Vector3.Lerp(a,b,s/Mathf.Max(.1f,length));
                geo.Bar(parent,"Balustrade stanchion",p,p+Vector3.up*1.08f,.043f,marina.chrome);
            }
            geo.Bar(parent,"Lower safety rail",a+Vector3.up*.51f,b+Vector3.up*.51f,.025f,marina.chrome);
            var collision=new GameObject("Transparent safety rail collision").transform;collision.SetParent(parent,false);
            collision.localPosition=(a+b)/2+Vector3.up*.52f;
            collision.localRotation=Quaternion.LookRotation(b-a);
            collision.gameObject.AddComponent<BoxCollider>().size=new Vector3(.12f,1.04f,length);
        }

        void Pool(Transform parent,Vector3 p,Vector2 size,bool spa)
        {
            // Raised basins have real rims and water inset below the surrounding coping.
            Part(parent,spa?"Sun deck spa":"Aft pool coping",p+Vector3.up*.38f,new(size.x+.6f,.76f,size.y+.6f),marina.stone,true);
            Part(parent,"Pool water",p+Vector3.up*.77f,new(size.x,.025f,size.y),marina.water);
            for(int side=-1;side<=1;side+=2)
                Part(parent,"Pool light",p+new Vector3(side*size.x/2,.79f,0),new(.04f,.025f,size.y*.8f),marina.cyan);
        }

        void Radar(float y,float z)
        {
            Part(afloat,"Navigation mast",new(0,y+2.8f,z),new(.32f,5.6f,.32f),marina.chrome,false,geo.Cylinder);
            for(int side=-1;side<=1;side+=2)
            {
                Part(afloat,"Satellite radome",new(side*2.1f,y+1.1f,z),new(1.8f,1.9f,1.8f),hullPaint,false,geo.Sphere);
                Part(afloat,"Radar aerial",new(0,y+4.4f,z),new(4.1f,.18f,.35f),hullPaint);
                Part(afloat,"Navigation light",new(side*DeckHalf(Decks-1),y+.6f,z),new(.12f,.12f,.3f),side<0?WorldAssets.Instance.signalRed:WorldAssets.Instance.signalGreen);
            }
        }

        Transform gangway;
        void BuildGangway()
        {
            var end=transform.TransformPoint(new Vector3(0,DeckY(0),.2f));
            var start=marina.transform.TransformPoint(new Vector3(3114.8f,.64f,-820+Index*48));
            gangway=new GameObject("Articulated gangway · "+Names[Index]).transform;gangway.SetParent(marina.transform,true);
            AlignGangway(start,end);
            foreach(int side in new[]{-1,1})
            {
                geo.Bar(marina.transform,"Stern mooring rope",marina.transform.TransformPoint(new Vector3(3114.2f,.98f,-820+Index*48+side*13)),
                    transform.TransformPoint(new Vector3(side*(Beam*.41f),2,.8f)),.075f,marina.fabric);
            }
        }

        void AlignGangway(Vector3 start,Vector3 end)
        {
            gangway.position=(start+end)*.5f;gangway.rotation=Quaternion.LookRotation(end-start);
            if(gangway.childCount==0)
            {
                float length=(end-start).magnitude+.25f;
                geo.Part(gangway,"Gangway walking surface",geo.Round,Vector3.zero,new Vector3(2.15f,.14f,length),marina.teak,true);
                foreach(int side in new[]{-1,1})
                {
                    geo.Bar(gangway,"Gangway handrail",new(side*1.05f,1.1f,-length/2),new(side*1.05f,1.1f,length/2),.055f,marina.chrome);
                    for(float z=-length/2;z<length/2;z+=1.3f)
                        geo.Bar(gangway,"Gangway baluster",new(side*1.05f,0,z),new(side*1.05f,1.1f,z),.035f,marina.chrome);
                }
            }
        }

        void Update()
        {
            var game=GameBootstrap.Instance;
            if(!game||!game.Player||!afloat)return;
            float localZ=transform.InverseTransformPoint(game.Player.transform.position).z;
            float range=(game.Player.transform.position-Boarding).sqrMagnitude;
            if(Time.unscaledTime>=scan)
            {
                scan=Time.unscaledTime+.7f;
                bool occupy=Contains(game.Player.transform.position);
                if((range<82*82||occupy)&&!Interior)BuildInterior();
                else if(range>108*108&&!occupy&&Interior)UnloadInterior();
            }
            // All furnished rooms, passengers and navmesh share the moored vessel's small rigid motion.
            float phase=Time.time*.32f+Index*.7f;
            afloat.localPosition=new Vector3(0,Mathf.Sin(phase)*.018f,0);
            afloat.localRotation=Quaternion.Euler(Mathf.Sin(phase*.83f)*.009f,0,Mathf.Sin(phase*1.1f)*.025f);
            var feet=game.Player.transform.position;
            if(!game.Player.Flying&&!game.Player.Frozen&&Contains(feet))
            {
                var local=Quaternion.Inverse(oldRotation)*(feet-oldPosition);
                var carried=afloat.position+afloat.rotation*local-feet;
                var cc=game.Player.GetComponent<CharacterController>();
                if(cc&&cc.enabled)cc.Move(carried);
            }
            oldPosition=afloat.position;oldRotation=afloat.rotation;
            AlignGangway(marina.transform.TransformPoint(new Vector3(3114.8f,.64f,-820+Index*48)),afloat.TransformPoint(new Vector3(0,DeckY(0),.2f)));
            foreach(var member in crew)member.Tick(Time.deltaTime);
        }

        internal void BuildInterior()
        {
            if(Interior)return;
            Interior=new GameObject(Names[Index]+" · streamed interior").transform;Interior.SetParent(afloat,false);
            var furnishing=new MarinaFurnishings(marina,Interior);
            RoomCentres.Clear();Doors.Clear();
            for(int d=0;d<Decks;d++)
            {
                Stairs(d);
                float y=DeckY(d),hw=DeckHalf(d),aft=Aft(d),front=Forward(d);
                if(d==Decks-1)
                {
                    if(Index!=7)furnishing.Entertainment(new Vector3(hw*.40f,y,front-17),hw*.60f,10);
                    for(int row=0;Index!=7&&row<4;row++)furnishing.Lounger(new Vector3(-hw*.42f,y,aft+30+row*3.1f),0);
                    continue;
                }
                float a=EnclosureAft(d),b=front-7;
                if(Index!=7||d!=2)
                {
                    furnishing.Salon(new Vector3(-hw*.48f,y,a+9),hw*.75f,10,d);
                    furnishing.Dining(new Vector3(hw*.48f,y,a+9),6.5f,7);
                }
                furnishing.Bar(new Vector3(hw*.48f,y,b-5),5);
                RoomCentres.Add(new Vector3(a+5>=StairZ&&a+5<=StairZ+10?3.5f:0,y,a+5));
                if(d>0)marina.Lamp(Interior,new Vector3(0,y+2.9f,a+6));
                if(d==0)
                {
                    furnishing.Engine(new Vector3(-hw*.49f,y,b-10),6);
                    furnishing.Galley(new Vector3(hw*.45f,y,a+26));
                    marina.Label(Interior,"BEACH CLUB",new Vector3(0,y+2.6f,4),0,5);
                }
                if(d==1)
                    marina.Label(Interior,"GRAND SALON",new Vector3(0,y+2.7f,a+.1f),0,5);
                if(d==Decks-2)
                {
                    furnishing.Bridge(new Vector3(0,y,b-7),hw*1.45f);
                    marina.Label(Interior,"NAVIGATION BRIDGE",new Vector3(0,y+2.7f,b-12),0,6);
                }
                float roomStart=Mathf.Max(StairZ+13,a+22);
                int cabin=0;
                for(float z=roomStart;z+10<b-12;z+=12)
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        string room=d==0?(cabin%3==0?"CREW QUARTERS":cabin%3==1?"LAUNDRY":"TECHNICAL STORE"):
                            d==Decks-3?(cabin%3==0?"OWNER SUITE":cabin%3==1?"PRIVATE OFFICE":"WARDROBE"):
                            d==Decks-2?"VIP SUITE":"GUEST SUITE";
                        if(Index==7)room=MarinaFlagship.RoomName(d,cabin,room);
                        Room(room,side,y,z,hw,furnishing);
                        cabin++;
                    }
                }
                Door(Interior,new Vector3(0,y,a),0,"Salon entrance");
                Door(Interior,new Vector3(0,y,b),0,"Forward terrace door");
            }
            if(Index is 7 or 8)
            {
                float y=DeckY(-1);
                Part(Interior,"Underwater observation floor",new(0,y-.12f,StairZ+2),new(12,.24f,38),marina.stone,true);
                foreach(int side in new[]{-1,1})
                    Part(Interior,"Observation lounge glazing",new(side*5.8f,y+1.6f,StairZ+2),new(.08f,3.2f,37),marina.glass,true);
                Stairs(-1);
                furnishing.Salon(new Vector3(0,y,StairZ-10),8,8,Index);
                RoomCentres.Add(new Vector3(0,y,StairZ-7));
                marina.Label(Interior,"UNDERWATER OBSERVATION",new Vector3(0,y+2.5f,StairZ-15),0,5);
                marina.Lamp(Interior,new Vector3(0,y+2.9f,StairZ-9));
            }
            if(Index==7)Interior.gameObject.AddComponent<MarinaFlagship>().Build(this,marina,afloat);
            furnishing.Dispose();
            if(Index is 0 or 4 or 7)
            {
                elevator=Interior.gameObject.AddComponent<MarinaElevator>();
                elevator.Build(this,marina,afloat,new Vector3(Beam*.5f+2.4f,DeckY(0),StairZ-9));
            }
            BuildNavigation();
            SpawnCrew();
        }

        void Room(string label,int side,float y,float z,float hw,MarinaFurnishings furnishings)
        {
            float inner=3.2f,outer=hw-.6f,centre=side*(inner+outer)*.5f;
            Part(Interior,label+" bulkhead",new(side*inner,y+1.48f,z+2.2f),new(.16f,2.96f,4.4f),marina.stone,true);
            Part(Interior,label+" bulkhead",new(side*inner,y+1.48f,z+8.65f),new(.16f,2.96f,2.7f),marina.stone,true);
            Part(Interior,label+" door lintel",new(side*inner,y+2.75f,z+5.85f),new(.18f,.5f,2.9f),marina.stone,true);
            Part(Interior,label+" forward wall",new(centre,y+1.48f,z+10),new(outer-inner,2.96f,.16f),marina.stone,true);
            Door(Interior,new Vector3(side*inner,y,z+5.85f),90,label);
            var point=new Vector3(centre,y,z+5);
            RoomCentres.Add(point);
            if(Index==7&&MarinaFlagship.FurnishRoom(label,point,outer-inner-1,marina,Interior)){}
            else switch(label)
            {
                case "LAUNDRY": furnishings.Laundry(point);break;
                case "TECHNICAL STORE": furnishings.Storage(point);break;
                case "PRIVATE OFFICE":case "SECURE COMMUNICATIONS": furnishings.Office(point);break;
                case "WARDROBE": furnishings.Wardrobe(point);break;
                case "EXECUTIVE CONFERENCE": furnishings.Dining(point,6,5);break;
                default: furnishings.Bedroom(point,outer-inner-1,label=="CREW QUARTERS");break;
            }
            marina.Lamp(Interior,new Vector3(centre,y+2.9f,z+5));
            marina.Label(Interior,label,new Vector3(side*(inner-.12f),y+2.53f,z+5.85f),side<0?90:-90,2.3f);
        }

        void Door(Transform parent,Vector3 p,float yaw,string label)
        {
            var root=new GameObject(label+" · opening door").transform;root.SetParent(parent,false);root.localPosition=p;root.localRotation=Quaternion.Euler(0,yaw,0);
            var leaf=Part(root,"Sliding marine door",new(0,1.16f,0),new(2.45f,2.32f,.12f),marina.glass,true);
            var door=root.gameObject.AddComponent<MarinaDoor>();door.leaf=leaf;Doors.Add(door);
            Part(root,"Door handle",new(.85f,1.15f,-.1f),new(.045f,.44f,.06f),marina.chrome);
        }

        void Stairs(int d)
        {
            if(d>=Decks-1)return;
            float y=DeckY(d),z=StairZ+.45f;
            const int count=20;const float depth=.43f;
            // Individual treads and a continuous ramp collider keep the CharacterController stable.
            for(int i=0;i<count;i++)
                Part(Interior,"Stair tread",new(0,y+(i+1)*3.55f/count-.07f,z+i*depth),new(3.65f,.14f,depth+.025f),marina.teak);
            float start=z-depth/2,end=z+(count-.5f)*depth;
            Part(Interior,"Stair upper landing",new(0,y+3.55f-.10f,(end+StairZ+10.1f)*.5f),
                new(4.16f,.20f,StairZ+10.1f-end+.04f),marina.teak,true);
            if(!stairMeshes.TryGetValue(d,out var mesh))
            {
                mesh=new Mesh();
                mesh.vertices=new[]{new Vector3(-1.84f,y,start),new Vector3(1.84f,y,start),new Vector3(1.84f,y+3.55f,end),new Vector3(-1.84f,y+3.55f,end)};
                mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateBounds();geo.Keep(mesh);stairMeshes[d]=mesh;
            }
            var ramp=new GameObject("Continuous walkable stair collision").transform;ramp.SetParent(Interior,false);ramp.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            foreach(int side in new[]{-1,1})
                geo.Bar(Interior,"Stair handrail",new(side*1.84f,y+1.04f,start),new(side*1.84f,y+4.59f,end),.055f,marina.chrome);
            marina.Label(Interior,"DECK "+(d+2),new(2.7f,y+2.2f,z+4),90,2);
        }

        void BuildNavigation()
        {
            var sources=new List<NavMeshBuildSource>();
            foreach(var collider in GetComponentsInChildren<Collider>())
            {
                if(collider.GetComponentInParent<MarinaDoor>())continue;
                if(collider is BoxCollider box)
                    sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=box.transform.localToWorldMatrix*Matrix4x4.Translate(box.center),size=box.size,area=0});
                else if(collider is MeshCollider mesh&&mesh.sharedMesh)
                    sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,transform=mesh.transform.localToWorldMatrix,sourceObject=mesh.sharedMesh,area=0});
            }
            if(NavMesh.GetSettingsCount()==0)return;
            var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=.30f;settings.agentHeight=1.8f;settings.agentClimb=.32f;settings.agentSlope=35;
            navData=NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(transform.TransformPoint(new Vector3(0,10,Length*.5f)),new Vector3(Length+40,60,Length+40)),Vector3.zero,Quaternion.identity);
            if(navData)navigation=NavMesh.AddNavMeshData(navData);
            for(int deck=(Index is 7 or 8)?-1:0;deck<Decks-1;deck++)
            {
                var crossing=new GameObject("Stair navigation connection "+deck).transform;
                crossing.SetParent(Interior,false);
                var link=crossing.gameObject.AddComponent<NavMeshLink>();
                link.startPoint=new Vector3(0,DeckY(deck)+.07f,StairZ-.7f);
                link.endPoint=new Vector3(0,DeckY(deck+1)+.07f,StairZ+10.7f);
                link.width=1.2f;link.bidirectional=true;link.autoUpdate=true;
            }
        }

        void SpawnCrew()
        {
            var catalog=CharacterCatalog.Instance;if(!catalog)return;
            var ids=CharacterCatalog.StreetCivilians;
            for(int i=0;i<8;i++)
            {
                int d=i%Mathf.Max(1,Decks-1);
                var p=afloat.TransformPoint(new Vector3(i%2==0?4:-4,DeckY(d)+.12f,Aft(d)+5+i*.22f));
                var model=catalog.Spawn(i==7?"bodyguard":ids[(Index*7+i*3)%ids.Length],p,transform.rotation,Interior);
                if(!model)continue;
                string[] roles={"Captain","Deckhand","Engineer","Bartender","Chef","Guest","Maintenance","Security"};
                model.name=Names[Index]+" · "+roles[i];
                var member=model.AddComponent<MarinaCrew>();member.Initialize(this,i);crew.Add(member);
            }
        }

        internal Vector3 PatrolPoint(int role,int step)
        {
            int d=role switch {0=>Decks-2,2 or 4=>0,3=>1,7=>0,_=>(step/4)%(Decks-1)};
            float y=DeckY(d)+.1f;
            float a=EnclosureAft(d),b=Forward(d)-7;
            Vector3 local=role switch
            {
                0=>new Vector3(step%2==0?1.5f:-1.5f,y,b-9),
                2=>new Vector3(-DeckHalf(d)*.49f+step%2,y,b-5),
                3=>new Vector3(DeckHalf(d)*.48f,y,b-3.5f),
                4=>new Vector3(DeckHalf(d)*.45f,y,a+24),
                7=>new Vector3(2.7f,y,5+step%2*3),
                _=>new Vector3(step%2==0?2.5f:-2.5f,y,step%4<2?Aft(d)+7:StairZ+15)
            };
            return afloat.TransformPoint(local);
        }

        void UnloadInterior()
        {
            foreach(var member in crew)if(member)member.Stop();
            crew.Clear();
            if(navigation.valid)navigation.Remove();
            if(navData)Destroy(navData);navData=null;
            Destroy(Interior.gameObject);Interior=null;Doors.Clear();RoomCentres.Clear();
        }

        void OnDestroy()
        {
            if(navigation.valid)navigation.Remove();
            if(navData)Destroy(navData);
        }
    }

    internal sealed class MarinaDoor : MonoBehaviour
    {
        internal Transform leaf;
        float open;
        void Update()
        {
            var player=GameBootstrap.Instance?GameBootstrap.Instance.Player:null;
            bool near=player&&(player.transform.position-transform.position).sqrMagnitude<3.5f*3.5f;
            var members=GetComponentInParent<MarinaYacht>();
            if(!near&&members)
                foreach(var agent in members.GetComponentsInChildren<NavMeshAgent>())
                    if((agent.transform.position-transform.position).sqrMagnitude<12){near=true;break;}
            open=Mathf.MoveTowards(open,near?1:0,Time.deltaTime*1.8f);
            leaf.localPosition=new Vector3(open*2.6f,1.16f,0);
        }
    }

    internal sealed class MarinaCrew : MonoBehaviour
    {
        MarinaYacht yacht;
        NavMeshAgent agent;
        Animator animator;
        int leg,role;
        float until;
        internal void Initialize(MarinaYacht vessel,int seed)
        {
            yacht=vessel;role=seed;leg=seed*3;
            animator=GetComponentInChildren<Animator>();if(animator)animator.SetBool("Grounded",true);
            agent=gameObject.AddComponent<NavMeshAgent>();agent.radius=.27f;agent.height=1.75f;agent.speed=1.1f;agent.angularSpeed=100;agent.acceleration=2.5f;agent.autoTraverseOffMeshLink=false;
            if(NavMesh.SamplePosition(transform.position,out var hit,3,NavMesh.AllAreas))agent.Warp(hit.position);
            else agent.enabled=false;
            until=Time.time+seed;
        }
        internal void Tick(float dt)
        {
            if(!agent||!agent.enabled||!agent.isOnNavMesh)return;
            if(agent.isOnOffMeshLink)
            {
                agent.updatePosition=false;
                var end=agent.currentOffMeshLinkData.endPos;
                var next=Vector3.MoveTowards(transform.position,end,agent.speed*dt);
                if(Physics.Raycast(next+Vector3.up*.9f,Vector3.down,out var support,2,
                    PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore))next.y=support.point.y+.04f;
                transform.position=next;
                if(Vector3.ProjectOnPlane(next-end,Vector3.up).sqrMagnitude<.03f)
                {
                    agent.CompleteOffMeshLink();
                    agent.updatePosition=true;
                }
                if(animator)animator.SetFloat("Speed",agent.speed);
                return;
            }
            if(Time.time>=until&&(!agent.hasPath||agent.remainingDistance<.5f))
            {
                until=Time.time+6+leg%11;leg++;
                var target=yacht.PatrolPoint(role,leg);
                if(NavMesh.SamplePosition(target,out var hit,2,NavMesh.AllAreas))agent.SetDestination(hit.position);
            }
            if(animator)animator.SetFloat("Speed",agent.velocity.magnitude);
        }
        internal void Stop(){if(agent)agent.enabled=false;}
    }
}

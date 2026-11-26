using System.Collections.Generic;
using System.Linq;
using ScallywagNights.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScallywagNights.World
{
    // Dedicated fit-out; all geometry lives in the yacht's existing streamed, buoyant frame.
    internal sealed class MarinaFlagship : MonoBehaviour
    {
        MarinaYacht yacht; LuxuryMarina marina;
        readonly List<Object> owned=new();
        readonly List<Renderer> water=new();
        readonly List<Transform> swimmers=new();
        BodegaInterior.Result clubResources;
        Camera broadcast; RenderTexture picture; Material screenMaterial;
        float nextFrame;
        internal static string RoomName(int deck,int cabin,string fallback)
        {
            if(deck==3&&cabin<2)return cabin==0?"GRAND CINEMA":"VIP THEATER";
            if(deck==4)return new[]{"SPA & MASSAGE","SAUNA","FITNESS CENTER","BEAUTY SALON","WINE CELLAR","STEAM ROOM"}[cabin%6];
            if(deck==5)return new[]{"OWNER SUITE","PRIVATE OFFICE","WARDROBE","OWNER DINING","OWNER BATHROOM","PRIVATE LOUNGE"}[cabin%6];
            if(deck==6&&cabin<2)return cabin==0?"EXECUTIVE CONFERENCE":"SECURE COMMUNICATIONS";
            return fallback;
        }
        internal static bool FurnishRoom(string label,Vector3 p,float width,LuxuryMarina m,Transform root)
        {
            var f=new MarinaFurnishings(m,root);
            switch(label)
            {
                case "GRAND CINEMA":case "VIP THEATER":return true; // fitted by the dedicated cinema builder
                case "EXECUTIVE CONFERENCE":f.Dining(p,6,5);f.Asset("event_screen",p+new Vector3(0,1,3.8f),3);return true;
                case "SPA & MASSAGE":
                    for(int i=-1;i<=1;i+=2){f.Lounger(p+Vector3.right*i*1.3f,0);f.Asset("folded_tee_0",p+new Vector3(i*1.3f,.7f,0),.5f);}
                    f.Asset("sink_vanity",p+new Vector3(0,0,3.3f),2);return true;
                case "SAUNA":case "STEAM ROOM":
                    for(int side=-1;side<=1;side+=2)for(int row=0;row<2;row++)
                    {
                        var at=p+new Vector3(side*(width/2-.7f-row*.65f),.35f+row*.3f,0);
                        m.geometry.Part(root,"Slatted thermal bench",m.geometry.Round,at,new(.7f,.15f,5),label=="SAUNA"?m.teak:m.stone,true);
                        for(int slat=0;slat<5;slat++)m.geometry.Part(root,"Bench joinery",m.geometry.Round,at+new Vector3(-.25f+slat*.12f,.09f,0),new(.08f,.025f,4.8f),m.teak);
                    }
                    f.Asset("sink_vanity",p+new Vector3(0,0,3.5f),1.2f);return true;
                case "FITNESS CENTER":
                    for(int i=-1;i<=1;i++){f.Lounger(p+new Vector3(i*1.8f,0,0),0);for(int j=-1;j<=1;j+=2){var a=p+new Vector3(i*1.8f+j*.35f,.9f,0);m.geometry.Bar(root,"Chrome training dumbbell",a-Vector3.right*.2f,a+Vector3.right*.2f,.05f,m.chrome);foreach(int side in new[]{-1,1})m.geometry.Part(root,"Rubber training weight",m.geometry.Cylinder,a+Vector3.right*side*.21f,new(.22f,.12f,.22f),m.dark).localRotation=Quaternion.Euler(0,0,90);}}
                    f.Asset("mirror_full",p+new Vector3(0,0,3.5f),2);return true;
                case "BEAUTY SALON":
                    for(int i=-1;i<=1;i+=2){f.Asset("lounge_chair",p+new Vector3(i*1.4f,0,0),.95f);f.Asset("mirror_lit",p+new Vector3(i*1.4f,1,2),1);f.Asset("sink_vanity",p+new Vector3(i*1.4f,0,2),1.1f);}return true;
                case "WINE CELLAR":
                    for(int side=-1;side<=1;side+=2){f.Asset("club_backbar",p+new Vector3(side*width*.33f,0,0),2,side*90);for(int shelf=0;shelf<4;shelf++)for(int bottle=0;bottle<6;bottle++)f.Asset("liquor_"+bottle%4,p+new Vector3(side*width*.33f,.4f+shelf*.46f,-1+bottle*.4f),.12f,0,false);}f.Dining(p,3,3);return true;
                case "OWNER DINING":f.Dining(p,6,7);f.Bar(p+new Vector3(0,0,3),3);return true;
                case "OWNER BATHROOM":f.Asset("sink_vanity",p,2.5f);f.Asset("mirror_lit",p+new Vector3(0,1.5f,1),2);f.Asset("toilet",p+new Vector3(-2,0,3),.8f);f.Asset("bench_ottoman",p+new Vector3(1.5f,0,-2),1.4f);return true;
                case "PRIVATE LOUNGE":f.Salon(p,width,7,7);return true;
                default:return false;
            }
        }
        internal void Build(MarinaYacht vessel,LuxuryMarina owner,Transform frame)
        {
            yacht=vessel;marina=owner;
            Nightclub();Cinemas();Fishing();
            Pool(new Vector3(-7,yacht.DeckY(1),14),new Vector2(8,17),"Aft infinity pool");
            Pool(new Vector3(-3,yacht.DeckY(7),111),new Vector2(4,9),"Upper panoramic pool");
            Pool(new Vector3(-4,yacht.DeckY(5),yacht.Aft(5)+5),new Vector2(4,5),"Owner plunge pool");
            var f=new MarinaFurnishings(marina,transform);
            f.Bar(new Vector3(6,yacht.DeckY(1),14),5);
            for(int i=0;i<5;i++)f.Lounger(new Vector3(6,yacht.DeckY(1),22+i*3),0);
            f.Bar(new Vector3(4,yacht.DeckY(7),109),3);
            for(int i=0;i<3;i++)f.Lounger(new Vector3(4,yacht.DeckY(7),115+i*3),0);
            marina.Label(transform,"SCALLYWAG ONE · OWNER PENTHOUSE",new Vector3(0,yacht.DeckY(5)+2.6f,yacht.Aft(5)+11),0,9);
        }
        Transform Part(string name,Vector3 p,Vector3 size,Material mat,bool solid=false)
            =>marina.geometry.Part(transform,name,marina.geometry.Round,p,size,mat,solid);
        void Nightclub()
        {
            var root=new GameObject("Scallywag Afterdark").transform;root.SetParent(transform,false);
            root.localPosition=new Vector3(0,yacht.DeckY(2),27);
            clubResources=new BodegaInterior.Result();
            var data=new StoreData{id="scallywag-afterdark",name="SCALLYWAG AFTERDARK",zone=1,seed=2099};
            var layout=BodegaInterior.BuildOchoNights(root,data,22,29,3.12f,clubResources);layout.name=data.name;
            // Remove the source venue's named advertising, retaining its actual furniture and lighting kit.
            foreach(var t in root.GetComponentsInChildren<Transform>())if(t.name.ToLowerInvariant().Contains("neon_ocho"))t.gameObject.SetActive(false);
            var venue=ClubVenue.BuildMarine(root,data,layout);root.gameObject.AddComponent<ClubShow>().Setup(venue,layout);
            marina.Label(root,"SCALLYWAG AFTERDARK",new Vector3(0,2.65f,.05f),0,8);
            var catalog=CharacterCatalog.Instance;
            var guests=catalog.characters.Where(c=>c.prefab&&c.group=="Civilian"&&c.id!="civ_npc1").OrderByDescending(c=>c.sex=="f").ToArray();
            if(guests.Length==0)return;
            for(int i=0;i<24&&i<layout.danceSpots.Count+layout.groupSpots.Count;i++)
            {
                bool dancing=i<layout.danceSpots.Count;var spot=dancing?layout.danceSpots[i]:layout.groupSpots[i-layout.danceSpots.Count];
                var model=catalog.Spawn(guests[i%guests.Length].id,root.TransformPoint(spot.p),root.rotation*Quaternion.LookRotation(spot.facing),root);
                if(!model)continue;model.name="Afterdark adult guest "+i;
                var an=model.GetComponentInChildren<Animator>();if(an){an.SetBool("Dance",dancing);an.SetBool("Talk",!dancing);an.SetFloat("DanceStyle",i%4);an.speed=.91f+(i%7)*.027f;an.Play(0,0,(i*.137f)%1);}
            }
            GuestAt(root,layout.djSpot,"Resident DJ",false,true,layout.decks);
            GuestAt(root,layout.bartenderA,"Afterdark bartender",false,false,null).AddComponent<HumanPoser>().wipe=true;
            GuestAt(root,layout.security,"Afterdark security",false,false,null);
            foreach(var seat in layout.seats.Take(8))
            {
                var go=GuestAt(root,seat.p,"Seated VIP guest",false,false,null);var poser=go.AddComponent<HumanPoser>();poser.seatHeight=seat.height;poser.footHeight=seat.p.y;
                go.transform.rotation=root.rotation*Quaternion.LookRotation(seat.facing);
            }
            for(int i=0;i<2;i++)
            {
                var go=GuestAt(root,layout.holo+Vector3.right*i*1.4f,"Holographic performer",true,false,null);
                Hologram(go);
            }
        }
        GameObject GuestAt(Transform root,Vector3 p,string role,bool dance,bool dj,Vector3[] decks)
        {
            var catalog=CharacterCatalog.Instance;var id=CharacterCatalog.StreetCivilians[Mathf.Abs(role.GetHashCode())%CharacterCatalog.StreetCivilians.Length];
            var model=catalog.Spawn(id,root.TransformPoint(p),root.rotation,root);model.name=role;
            var an=model.GetComponentInChildren<Animator>();if(an){an.SetBool("Grounded",true);an.SetBool("Dance",dance);an.SetFloat("DanceStyle",2);}
            if(dj){var poser=model.AddComponent<HumanPoser>();poser.dj=true;poser.decks=decks.Select(root.TransformPoint).ToArray();}
            return model;
        }
        void Cinemas()
        {
            picture=new RenderTexture(640,360,16){name="Original live Biscayne broadcast"};picture.Create();
            screenMaterial=new Material(Shader.Find("HDRP/Unlit")){name="Scallywag One live broadcast"};screenMaterial.SetTexture("_UnlitColorMap",picture);screenMaterial.SetColor("_UnlitColor",Color.white);owned.Add(screenMaterial);
            var cam=new GameObject("Cinema live bay camera");cam.transform.SetParent(transform,false);cam.transform.localPosition=new Vector3(0,27,175);cam.transform.localRotation=Quaternion.Euler(8,90,0);
            broadcast=cam.AddComponent<Camera>();broadcast.enabled=false;broadcast.targetTexture=picture;broadcast.farClipPlane=2500;broadcast.nearClipPlane=.3f;broadcast.fieldOfView=65;
            Theater(new Vector3(-7.4f,yacht.DeckY(3),84),4,5,"Grand Cinema");
            Theater(new Vector3(7.4f,yacht.DeckY(3),84),2,4,"Private VIP Theater");
        }
        Mesh ScreenQuad()
        {
            var mesh=new Mesh{name="Cinema screen plane"};mesh.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)};
            mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);return mesh;
        }
        void Theater(Vector3 p,int rows,int columns,string title)
        {
            var f=new MarinaFurnishings(marina,transform);
            for(int row=0;row<rows;row++)
            {
                var at=p+new Vector3(0,row*.16f,-3+row*1.35f);
                Part(title+" tier "+row,at+new Vector3(0,-.10f,0),new(columns*1.04f,.2f,1.32f),marina.teak,true);
                for(int col=0;col<columns;col++)f.Asset("lounge_chair",at+Vector3.right*(col-(columns-1)*.5f)*1.04f,.91f,0);
            }
            // A native quad keeps a 16:9 live original feed upright, without touching any existing playlists.
            var screen=new GameObject(title+" · live original screen").transform;screen.SetParent(transform,false);screen.localPosition=p+new Vector3(0,1.85f,4.6f);screen.localRotation=Quaternion.Euler(0,180,0);screen.localScale=new Vector3(5.2f,2.0f,1);
            screen.gameObject.AddComponent<MeshFilter>().sharedMesh=ScreenQuad();screen.gameObject.AddComponent<MeshRenderer>().sharedMaterial=screenMaterial;
            foreach(int side in new[]{-1,1}){f.Asset("speaker_top",p+new Vector3(side*2.8f,0,3.5f),.5f);Part("Acoustic wall panel",p+new Vector3(side*3.4f,1.4f,0),new(.12f,2,6),marina.fabric);}
            f.Asset("prep_table",p+new Vector3(2.3f,0,-3.8f),.7f);f.Asset("kitchen_fridge",p+new Vector3(-2.3f,0,-3.8f),.7f);
            marina.Label(transform,title.ToUpperInvariant(),p+new Vector3(0,2.8f,4.7f),180,4);
        }
        void Pool(Vector3 p,Vector2 size,string name)
        {
            var root=new GameObject(name).transform;root.SetParent(transform,false);root.localPosition=p;
            void Shell(string n,Vector3 at,Vector3 s,Material m)=>marina.geometry.Part(root,n,marina.geometry.Round,at,s,m,true);
            Shell("Pool tiled bottom",new Vector3(0,.08f,0),new Vector3(size.x,.16f,size.y),marina.stone);
            foreach(int side in new[]{-1,1})
            {
                Shell("Raised pool coping",new Vector3(side*(size.x/2+.14f),.63f,0),new Vector3(.28f,1.26f,size.y+.56f),marina.stone);
                Shell("Infinity glass wall",new Vector3(0,.63f,side*(size.y/2+.14f)),new Vector3(size.x,1.26f,.28f),marina.glass);
                marina.geometry.Part(root,"Underwater luminous strip",marina.geometry.Round,new Vector3(side*(size.x/2-.04f),.7f,0),new Vector3(.04f,.07f,size.y),marina.cyan);
            }
            var material=new Material(marina.water);owned.Add(material);
            var surface=marina.geometry.Part(root,"Animated pool water",marina.geometry.Round,new Vector3(0,1.13f,0),new Vector3(size.x,.025f,size.y),material).GetComponent<Renderer>();water.Add(surface);
            for(int i=0;i<2;i++)
            {
                var guest=GuestAt(root,new Vector3((i==0?-.23f:.23f)*size.x,.7f,0),"Pool guest "+i,false,false,null).transform;
                var ground=guest.GetComponent<FootGrounder>();if(ground)ground.enabled=false;
                guest.localRotation=Quaternion.Euler(75,0,0);SwimPose.Apply(guest.gameObject);swimmers.Add(guest);
            }
            // Shallow access steps and fixed collision keep the raised basin separate from the vessel floor.
            for(int step=0;step<4;step++)Shell("Pool access step",new Vector3(0,.15f+step*.3f,-size.y/2-1.5f+step*.3f),new Vector3(1.5f,.3f+step*.6f,.35f),marina.teak);
        }
        void Fishing()
        {
            float y=yacht.DeckY(0);var f=new MarinaFurnishings(marina,transform);
            foreach(int side in new[]{-1,1})
            {
                f.Asset("prep_table",new Vector3(side*9,y,7),2.2f);f.Asset("kitchen_fridge",new Vector3(side*11,y,10),1.2f);
                f.Asset("sink",new Vector3(side*9,y,9),1.5f);f.Asset("locked_cabinet",new Vector3(side*10,y,13),1.3f);
                f.Asset("lounge_chair",new Vector3(side*7,y,4),1.0f,180);f.Asset("bar_pos",new Vector3(side*9,y+1,7),.5f);
                for(int rod=0;rod<3;rod++)
                {
                    var a=new Vector3(side*(4.5f+rod),y+.5f,1);var b=a+new Vector3(side*.6f,1.8f,-2.0f);
                    marina.geometry.Bar(transform,"Carbon deep sea fishing rod",a,b,.025f,marina.dark);
                    marina.geometry.Bar(transform,"Fishing rod grip",a,a+(b-a)*.15f,.07f,marina.leather);
                    marina.geometry.Part(transform,"Machined fishing reel",marina.geometry.Cylinder,a+new Vector3(.1f,.3f,-.3f),new Vector3(.18f,.12f,.18f),marina.chrome).localRotation=Quaternion.Euler(0,0,90);
                    marina.geometry.Bar(transform,"Fishing line",b,b+Vector3.down*2,.003f,marina.chrome);
                }
            }
            marina.Label(transform,"SPORT FISHING · BAIT & TACKLE",new Vector3(0,y+2.6f,10),0,8);
        }
        void Update()
        {
            foreach(var r in water)if(r&&r.sharedMaterial)r.sharedMaterial.SetTextureOffset("_BaseColorMap",new Vector2(Time.time*.018f,Mathf.Sin(Time.time*.2f)*.025f));
            for(int i=0;i<swimmers.Count;i++)if(swimmers[i]){var p=swimmers[i].localPosition;p.z=Mathf.Sin(Time.time*.19f+i*2)*1.6f;p.y=.72f+Mathf.Sin(Time.time*.8f+i)*.025f;swimmers[i].localPosition=p;}
            if(broadcast&&Time.unscaledTime>=nextFrame){nextFrame=Time.unscaledTime+.25f;broadcast.Render();}
        }
        void OnDestroy()
        {
            foreach(var o in owned)if(o)Destroy(o);
            if(picture){picture.Release();Destroy(picture);}
            if(clubResources!=null)foreach(var mesh in clubResources.owned)if(mesh)Destroy(mesh);
        }
    
        static void Hologram(GameObject go)
        {
            var wa = World.WorldAssets.Instance; if (wa == null || wa.hologram == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = wa.hologram; r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }
}
}

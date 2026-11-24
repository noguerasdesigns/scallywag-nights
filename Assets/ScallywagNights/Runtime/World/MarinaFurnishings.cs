using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.World
{
    // Reuses the project's imported furniture meshes. New bedding and marine hardware are shaped meshes.
    internal sealed class MarinaFurnishings : System.IDisposable
    {
        readonly LuxuryMarina owner;
        readonly Transform parent;
        MarinaGeometry g=>owner.geometry;
        internal MarinaFurnishings(LuxuryMarina owner,Transform parent)
        {
            this.owner=owner;this.parent=parent;_ = BodegaInterior.Ready;
        }

        Transform Part(string name,Vector3 at,Vector3 size,Material m,bool solid=false,Mesh mesh=null)
            =>g.Part(parent,name,mesh?mesh:g.Round,at,size,m,solid);
        internal Transform Asset(string id,Vector3 at,float width,float yaw=0,bool solid=true)
        {
            string model=id switch
            {
                "lounge_sofa"=>"Marina/sofa_02",
                "lounge_chair"=>"Marina/modern_arm_chair_01",
                _=>null
            };
            if(model!=null && Resources.Load<GameObject>(model) is GameObject prefab)
                return Imported(prefab,at,width,yaw,solid);
            var data=BodegaInterior.Get(id);
            if(data==null)return null;
            var root=new GameObject("Imported furnishing · "+id).transform;root.SetParent(parent,false);
            root.localPosition=at;root.localRotation=Quaternion.Euler(0,yaw,0);
            float scale=width/Mathf.Max(.05f,data.bounds.size.x);
            var visual=new GameObject(id).transform;visual.SetParent(root,false);
            visual.localScale=Vector3.one*scale;
            visual.localPosition=new Vector3(-data.bounds.center.x,-data.bounds.min.y,-data.bounds.center.z)*scale;
            visual.gameObject.AddComponent<MeshFilter>().sharedMesh=data.mesh;
            visual.gameObject.AddComponent<MeshRenderer>().sharedMaterials=data.mats;
            if(solid)
            {
                var collider=root.gameObject.AddComponent<BoxCollider>();
                collider.center=new Vector3(0,data.bounds.size.y*scale*.5f,0);collider.size=data.bounds.size*scale;
            }
            Seat.Configure(root, id, new Bounds(new Vector3(0, data.bounds.size.y * scale * .5f, 0), data.bounds.size * scale));
            return root;
        }

        Transform Imported(GameObject prefab,Vector3 at,float width,float yaw,bool solid)
        {
            var root=new GameObject("Poly Haven · "+prefab.name).transform;root.SetParent(parent,false);
            root.localPosition=at;root.localRotation=Quaternion.Euler(0,yaw,0);
            var visual=Object.Instantiate(prefab,root,false).transform;
            var bounds=new Bounds();bool first=true;
            foreach(var mf in visual.GetComponentsInChildren<MeshFilter>())
            {
                if(!mf.sharedMesh)continue;
                var local=mf.sharedMesh.bounds;
                var matrix=root.worldToLocalMatrix*mf.transform.localToWorldMatrix;
                for(int corner=0;corner<8;corner++)
                {
                    var p=matrix.MultiplyPoint3x4(local.center+Vector3.Scale(local.extents,
                        new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1)));
                    if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);
                }
            }
            if(first){Object.Destroy(root.gameObject);return null;}
            float scale=width/Mathf.Max(.05f,bounds.size.x);
            visual.localScale*=scale;
            visual.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
            if(solid)
            {
                var body=root.gameObject.AddComponent<BoxCollider>();
                body.center=new Vector3(0,bounds.size.y*scale*.5f,0);body.size=bounds.size*scale;
            }
            Seat.Configure(root, prefab.name, new Bounds(new Vector3(0, bounds.size.y * scale * .5f, 0), bounds.size * scale));
            return root;
        }

        internal void Salon(Vector3 at,float width,float depth,int variant)
        {
            Part("Bound wool rug",at+Vector3.up*.012f,new(width*.85f,.024f,depth*.8f),owner.fabric);
            Asset("lounge_sofa",at+new Vector3(-width*.26f,0,0),2.7f,90);
            Asset("lounge_sofa",at+new Vector3(width*.26f,0,0),2.7f,270);
            Asset("vip_table",at+new Vector3(0,0,.5f),1.4f);
            Asset("lounge_chair",at+new Vector3(-1.5f,0,depth*.3f),1.0f,180);
            Asset("lounge_chair",at+new Vector3(1.5f,0,depth*.3f),1.0f,180);
            Asset("champagne",at+new Vector3(.25f,.57f,.5f),.12f,0,false);
            Asset("glass_flute",at+new Vector3(-.30f,.57f,.5f),.08f,0,false);
            Asset("palm_planter",at+new Vector3(-width*.38f,0,depth*.36f),.7f);
            Asset("event_screen",at+new Vector3(0,.7f,depth*.4f),2.2f);
            Asset("club_poster_"+variant%8,at+new Vector3(width*.45f,.8f,depth*.35f),1,270,false);
            Asset("pendant_lamp",at+new Vector3(0,2.4f,0),.8f,0,false);
        }

        internal void Dining(Vector3 at,float width,float depth)
        {
            Asset("table_cloth",at,2.5f);
            for(int i=0;i<3;i++)
            {
                Asset("chair_bistro",at+new Vector3(-1.1f,0,-1.15f+i*1.1f),.55f,90);
                Asset("chair_bistro",at+new Vector3(1.1f,0,-1.15f+i*1.1f),.55f,270);
                foreach(int side in new[]{-1,1})
                {
                    Asset("plate",at+new Vector3(side*.65f,.83f,-1.15f+i*1.1f),.25f,0,false);
                    Asset("cutlery_set",at+new Vector3(side*.82f,.83f,-1.15f+i*1.1f),.18f,0,false);
                    Asset("glass_water",at+new Vector3(side*.55f,.83f,-.85f+i*1.1f),.08f,0,false);
                }
            }
            Asset("pendant_lamp",at+Vector3.up*2.55f,.9f,0,false);
        }

        internal void Bar(Vector3 at,float width)
        {
            Asset("club_bar",at,width);
            Asset("club_backbar",at+new Vector3(0,0,2),width);
            for(int i=0;i<4;i++)
            {
                Asset("bar_stool",at+new Vector3(-width*.34f+i*width*.23f,0,-1.1f),.47f);
                Asset("liquor_"+i,at+new Vector3(-width*.30f+i*width*.20f,1.08f,.12f),.12f,0,false);
            }
            Asset("cocktail_shaker",at+new Vector3(.2f,1.08f,0),.10f,0,false);
        }

        internal void Bedroom(Vector3 at,float width,bool crew)
        {
            float bedWidth=crew?1.15f:2.1f;
            var bed=at+new Vector3(-width*.15f,0,0);
            Part("Upholstered bed foundation",bed+Vector3.up*.25f,new(bedWidth+.18f,.5f,2.25f),owner.leather,true);
            Part("Pocket-sprung mattress",bed+Vector3.up*.58f,new(bedWidth,.22f,2.08f),owner.fabric,true);
            Part("Quilted duvet",bed+new Vector3(0,.72f,-.20f),new(bedWidth+.05f,.18f,1.69f),owner.fabric);
            Part("Padded leather headboard",bed+new Vector3(0,.78f,1.13f),new(bedWidth+.3f,1.55f,.18f),owner.leather,true);
            foreach(int side in new[]{-1,1})
            {
                var pillow=Part("Stitched feather pillow",bed+new Vector3(side*bedWidth*.23f,.79f,.73f),new(bedWidth*.43f,.16f,.46f),owner.fabric);
                pillow.localRotation=Quaternion.Euler(-9,side*6,0);
                Asset("vip_table",bed+new Vector3(side*(bedWidth*.5f+.50f),0,.65f),.6f);
                Asset("candle_jar",bed+new Vector3(side*(bedWidth*.5f+.50f),.52f,.65f),.15f,0,false);
            }
            for(int stitch=0;stitch<16;stitch++)
                Part("Duvet stitched pleat",bed+new Vector3(-bedWidth/2+stitch*bedWidth/16,.807f,-.18f),
                    new(.008f,.009f,1.46f),owner.stone);
            Asset("mirror_full",at+new Vector3(width*.30f,0,3.7f),.9f);
            Asset("sink_vanity",at+new Vector3(width*.24f,0,-3.2f),1.5f);
            Asset("toilet",at+new Vector3(-width*.27f,0,-3.3f),.72f);
            Asset("mirror_lit",at+new Vector3(width*.24f,1.4f,-3.8f),1.1f);
            Part("Bathroom privacy screen",at+new Vector3(0,1.35f,-2.1f),new(width*.57f,2.7f,.10f),owner.glass,true);
            Asset("palm_planter",at+new Vector3(width*.37f,0,2),.55f);
            Asset("wall_unit",at+new Vector3(width*.32f,0,3),1.25f);
            Asset("folded_tee_0",at+new Vector3(width*.32f,1.2f,3),.4f,0,false);
        }

        internal void Galley(Vector3 at)
        {
            Asset("range",at,1.2f);
            Asset("hood",at+Vector3.up*1.8f,1.3f);
            Asset("kitchen_fridge",at+new Vector3(1.4f,0,0),1.1f);
            Asset("prep_table",at+new Vector3(-1.5f,0,0),1.6f);
            Asset("espresso_machine",at+new Vector3(-1.6f,.92f,0),.65f);
            Asset("sink",at+new Vector3(-3,0,0),1.1f);
            Asset("pot_rack",at+new Vector3(-2,2.1f,.4f),1.2f,0);
        }

        internal void Engine(Vector3 at,float width)
        {
            for(int side=-1;side<=1;side+=2)
            {
                var origin=at+Vector3.right*side*1.7f;
                Part("Diesel generator crankcase",origin+Vector3.up*.65f,new(1.3f,1.25f,4.4f),owner.dark,true);
                for(int cylinder=0;cylinder<8;cylinder++)
                {
                    Part("Generator cylinder head",origin+new Vector3(0,1.4f,-1.8f+cylinder*.48f),new(1,.28f,.38f),owner.chrome);
                    g.Bar(parent,"High pressure fuel line",origin+new Vector3(.5f,1.3f,-1.8f+cylinder*.48f),origin+new Vector3(.5f,1.8f,-1.8f+cylinder*.48f),.035f,owner.gold);
                }
                g.Bar(parent,"Engine exhaust",origin+new Vector3(.8f,1,-2),origin+new Vector3(.8f,2.8f,2),.24f,owner.chrome);
                for(int i=0;i<4;i++)
                    g.Bar(parent,"Overhead service pipe",origin+new Vector3(-.5f+i*.3f,2.85f,-3),origin+new Vector3(-.5f+i*.3f,2.85f,3),.10f,owner.chrome);
            }
            Asset("workbench",at+new Vector3(0,0,5),2.4f);
        }

        internal void Office(Vector3 at)
        {
            Asset("prep_table",at,1.7f);
            Asset("laptop",at+Vector3.up*.94f,.43f,0,false);
            Asset("chair_diner",at+new Vector3(0,0,-1.1f),.6f);
            Asset("steel_frame_shelves_01",at+new Vector3(2,0,1),1);
            Asset("lounge_chair",at+new Vector3(-1.7f,0,2),.9f,90);
        }

        internal void Wardrobe(Vector3 at)
        {
            Asset("wall_unit",at+new Vector3(-1.5f,0,0),2.2f,90);
            Asset("rail_rack",at+new Vector3(1.5f,0,0),1.8f,270);
            Asset("mirror_full",at+new Vector3(0,0,3),1.0f);
            Asset("bench_ottoman",at,1.3f);
        }

        internal void Laundry(Vector3 at)
        {
            for(int i=0;i<3;i++)
            {
                var p=at+Vector3.right*(i-1)*1.1f;
                Part("Laundry appliance casing",p+Vector3.up*.5f,new(.85f,1,.8f),owner.paint,true);
                var drum=Part("Circular washer drum",p+new Vector3(0,.50f,-.42f),new(.55f,.08f,.55f),owner.chrome,false,g.Cylinder);
                drum.localRotation=Quaternion.Euler(90,0,0);
                var window=Part("Washer glass",p+new Vector3(0,.5f,-.47f),new(.43f,.025f,.43f),owner.glass,false,g.Cylinder);
                window.localRotation=Quaternion.Euler(90,0,0);
                Part("Washer control strip",p+new Vector3(0,.89f,-.43f),new(.72f,.10f,.04f),owner.dark);
            }
            Asset("prep_table",at+new Vector3(0,0,2),1.8f);
            Asset("folded_tee_0",at+new Vector3(0,.92f,2),.6f,0,false);
        }

        internal void Storage(Vector3 at)
        {
            Asset("locked_cabinet",at+new Vector3(-1.5f,0,1),1.2f);
            Asset("bottle_crate",at+new Vector3(1.4f,0,0),.7f);
            Asset("prep_table",at+new Vector3(0,0,3),1.7f);
        }

        internal void Bridge(Vector3 at,float width)
        {
            for(int i=-1;i<=1;i++)
            {
                var p=at+Vector3.right*i*2.8f;
                Asset("dj_booth",p,2.2f);
                Asset("laptop",p+new Vector3(-.5f,1.1f,0),.47f,0,false);
                Asset("bar_pos",p+new Vector3(.5f,1.1f,0),.4f,0,false);
                Asset("chair_diner",p+Vector3.back*1.4f,.7f);
            }
            Asset("dome_camera",at+new Vector3(0,2.75f,0),.23f,0,false);
        }

        internal void Entertainment(Vector3 at,float width,float depth)
        {
            Bar(at+Vector3.forward*3,width*.8f);
            Asset("dj_booth",at+Vector3.back*3,2.7f);
            Asset("cdj",at+new Vector3(-.65f,1.1f,-3),.4f,0,false);
            Asset("mixer",at+new Vector3(.15f,1.1f,-3),.3f,0,false);
            Asset("lounge_sofa",at+Vector3.left*3,2.5f,90);
            Asset("lounge_sofa",at+Vector3.right*3,2.5f,270);
            // Venue music is controlled by the existing game systems.
        }

        internal void Lounger(Vector3 at,float yaw)
        {
            var root=new GameObject("Sculpted teak chaise longue").transform;root.SetParent(parent,false);root.localPosition=at;root.localRotation=Quaternion.Euler(0,yaw,0);
            var seat=root.gameObject.AddComponent<Seat>();seat.pose=SeatPose.Lounge;seat.facing=180;seat.positions=new[]{new Vector3(0,.535f,-.2f)};seat.entry=seat.exit=new Vector3(1,0,-.2f);
            g.Part(root,"Slatted chaise frame",g.Round,new(0,.34f,0),new(.78f,.11f,2.13f),owner.teak,true);
            g.Part(root,"Marine chaise cushion",g.Round,new(0,.46f,-.2f),new(.69f,.15f,1.65f),owner.fabric);
            var back=g.Part(root,"Reclined cushion",g.Round,new(0,.64f,.76f),new(.69f,.14f,.76f),owner.fabric);
            back.localRotation=Quaternion.Euler(-28,0,0);
            for(int i=0;i<12;i++)g.Part(root,"Chaise teak slat",g.Round,new(0,.407f,-.95f+i*.17f),new(.76f,.025f,.115f),owner.teak);
            foreach(int side in new[]{-1,1})g.Bar(root,"Chaise leg",new(side*.29f,.06f,-.75f),new(side*.29f,.29f,.75f),.065f,owner.chrome);
        }

        public void Dispose(){}
    }
}

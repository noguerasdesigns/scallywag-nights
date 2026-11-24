using System.Collections.Generic;
using ScallywagNights.Characters;
using UnityEngine;

namespace ScallywagNights.World
{
    internal sealed class MarinaQuayLife : MonoBehaviour
    {
        LuxuryMarina marina;
        readonly List<Transform> furnished = new();
        readonly List<Transform> patrons = new();
        float nextScan;
        internal void Build(LuxuryMarina owner)
        {
            marina=owner;
            var g=marina.geometry;
            foreach(float z in new[]{-775f,-450f})
            {
                var root=new GameObject("Marina waterfront lounge").transform;root.SetParent(transform,false);root.localPosition=new(3094,.65f,z);
                g.Part(root,"Restaurant piled deck",g.Round,new(0,-.14f,0),new(22,.28f,18),marina.stone,true);
                foreach(int side in new[]{-1,1})for(int end=-1;end<=1;end+=2)
                {
                    g.Part(root,"Pavilion stainless column",g.Cylinder,new(side*9,1.75f,end*7),new(.16f,3.5f,.16f),marina.chrome,true);
                    g.Part(root,"Foundation pile",g.Cylinder,new(side*9,-2,end*7),new(.7f,5,.7f),marina.dark);
                }
                g.Part(root,"Pavilion sculpted canopy",g.Round,new(0,3.6f,0),new(21.5f,.16f,17.5f),marina.paint,true);
                owner.Label(root,z<-600?"THE MOORING - DINING":"BISCAYNE SKY LOUNGE",new(0,3,8.9f),180,10);
                furnished.Add(root);
            }
            var checkpoint=new GameObject("Marina security reception").transform;checkpoint.SetParent(transform,false);checkpoint.localPosition=new(3102,.65f,-607);
            g.Part(checkpoint,"Security podium",g.Round,new(0,.55f,0),new(1.8f,1.1f,.75f),marina.dark,true);
            owner.Label(checkpoint,"MARINA SECURITY",new(0,1.7f,.5f),180,2.4f);
            for(int i=0;i<10;i++)
            {
                float z=-820+i*48;
                // Catenary cable stays entirely within the quay and gangway envelope.
                Vector3 prior=new(3106.8f,1,z-10);
                for(int k=1;k<=15;k++)
                {
                    float u=k/15f;
                    var p=Vector3.Lerp(new(3106.8f,1,z-10),new(3123.9f,1.7f,z-2),u);
                    p.y-=Mathf.Sin(u*Mathf.PI)*.65f;
                    g.Bar(transform,"Shore power cable",prior,p,.055f,marina.dark);prior=p;
                }
            }
        }

        void Update()
        {
            var game=GameBootstrap.Instance;if(!game||!game.Player||!marina)return;
            var p=game.Player.transform.position;
            if(Time.unscaledTime<nextScan)return;nextScan=Time.unscaledTime+1;
            foreach(var root in furnished)
            {
                bool near=(root.position-p).sqrMagnitude<145*145;
                var detail=root.Find("Restaurant fittings");
                if(near&&!detail)
                {
                    var interior=new GameObject("Restaurant fittings").transform;interior.SetParent(root,false);
                    using var f=new MarinaFurnishings(marina,interior);
                    f.Bar(new Vector3(-6,0,-4),6);
                    for(int i=0;i<4;i++)f.Dining(new Vector3(3+(i%2)*5,0,-4+(i/2)*8),4,4);
                    for(int i=0;i<3;i++)f.Asset("palm_planter",new Vector3(-9+i*9,0,6.8f),.7f);
                    for(int i=0;i<4;i++)
                    {
                        var cat=CharacterCatalog.Instance;if(!cat)continue;
                        var model=cat.Spawn(i%2==0?"ingrid":"bigmama",root.TransformPoint(new Vector3(2+i%2*5,0,-2+i/2*8)),Quaternion.Euler(0,i*90,0),interior);
                        if(model)patrons.Add(model.transform);
                    }
                    marina.Lamp(interior,new Vector3(-3,3.1f,0));marina.Lamp(interior,new Vector3(5,3.1f,0));
                }
                else if(!near&&detail)Destroy(detail.gameObject);
            }
        }
    }
}

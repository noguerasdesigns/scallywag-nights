using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ScallywagNights.World;

namespace ScallywagNights.Underwater
{
    internal sealed class SeaCityBuilder : MonoBehaviour
    {
        readonly List<Mesh> meshes = new();
        readonly List<Material> materials = new();
        WorldAssets art;
        SeaSettlement site;
        Material shell, edge, neon, alternate, floor;
        Megacity.Batches details, silhouette;
        Transform sector;
        System.Random random;

        internal ConcordSecurityGate Security { get; private set; }

        internal IEnumerator Build(SeaSettlement settlement)
        {
            site = settlement;
            art = WorldAssets.Instance;
            random = new System.Random(2091 + (int)site.Style * 703);
            // Material ownership is per city. Surface materials are used as templates only.
            shell = Tint(art.metalDark, new Color(.07f,.18f,.25f), new Color(.018f,.05f,.075f));
            edge = Tint(art.metalDark, Color.Lerp(site.Glow,new Color(.13f,.23f,.30f),.76f), site.Glow * .075f);
            floor = Tint(art.concrete, new Color(.065f,.16f,.19f), new Color(.023f,.065f,.073f));
            SetSeabedPattern();
            neon = Tint(art.neonCyan, site.Glow, site.Glow * 1.18f);
            alternate = Tint(art.neonPink, Color.Lerp(site.Glow,new Color(.8f,.27f,.69f),.55f), new Color(.7f,.2f,.4f) * 1.5f);
            Begin("Arrival docks and central avenue", site.Floor);
            Box(site.Floor + Vector3.down * 1.6f, new Vector3(site.Radius * 2.2f,3,site.Radius * 2.2f), floor, true);
            Box(site.Floor + new Vector3(0,.2f,-34), new Vector3(34,.6f,15), shell, true, true);
            Box(site.Floor + new Vector3(0,.18f,-5), new Vector3(8,.5f,47), edge, true, true);
            for(int i=0;i<SeaSettlement.Chart.Length;i++)
            {
                var at=site.Berth(i) + new Vector3(0,0,-2.5f);
                Box(at,new Vector3(3.65f,.35f,4.4f),edge,true,true);
                Box(at+new Vector3(0,.28f,1.8f),new Vector3(3.3f,.08f,.18f),i % 2 == 0 ? neon : alternate);
            }
            for (int side=-1;side<=1;side+=2)
            {
                Box(site.Arrival+new Vector3(side*3.3f,1.6f,0),new Vector3(.65f,6.5f,.8f),edge,true,true);
                Box(site.Arrival+new Vector3(side*3.3f,1,0),new Vector3(.68f,4.2f,.86f),neon);
                var from = site.Floor + new Vector3(side*4.0f,.6f,-27);
                Beam(from,from+Vector3.forward*46,.19f,neon);
            }
            Drum(site.Plaza,16,2.3f,12,edge,true);
            for (int i = 0; i < 12; i++)
            {
                var turn = Quaternion.Euler(0, i*30, 0);
                var at = site.Plaza + turn * new Vector3(0,2.18f,11.85f);
                Box(at,new Vector3(4.4f,.12f,.23f),neon,false,true,turn);
            }
            for (int i = 0; i < 16; i++)
            {
                int side=i%2==0 ? -1 : 1;
                var rock=site.Floor+new Vector3(side*(15+i%4*3.4f),0,-24+i*3.15f);
                Reef(rock,i*13);
                Box(rock,new Vector3(3.8f,.58f,2.7f),edge,false,true,
                    Quaternion.Euler(3,i*11,8));
            }
            if(site.Style==SeaArchitecture.Royal) Monument(site.Plaza+Vector3.up*2.2f);
            End(190);
            yield return null;

            Begin("Settlement landmark",site.Landmark);
            CentralLandmark();
            DistrictTower(site.Landmark+Vector3.forward*26,57,0);
            DistrictTower(site.Landmark+new Vector3(-25,0,12),35,1);
            DistrictTower(site.Landmark+new Vector3(25,0,12),38,2);
            End(240);
            yield return null;

            for(int ring=0;ring<site.Rings;ring++)
            {
                float radius = Mathf.Lerp(75,site.Radius*.85f,(ring+1f)/site.Rings);
                for(int start=0;start<site.Spokes;start+=3)
                {
                    Begin($"District {ring+1}.{start/3+1}",site.Floor);
                    for(int slot=start;slot<Mathf.Min(start+3,site.Spokes);slot++)
                    {
                        float angle = (slot + ring * .28f) * Mathf.PI * 2/site.Spokes;
                        var outwards=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                        var at=site.Floor+outwards*radius;
                        float top=(17+(float)random.NextDouble()*30)*(site.Style==SeaArchitecture.Royal ? 1.75f : 1f);
                        DistrictTower(at,top,slot);
                        DistrictTower(at+Vector3.Cross(outwards,Vector3.up)*18,top*.70f,slot+1);
                        if(slot%3==0) Habitat(at+outwards*16,8.2f,4.5f,false);
                        var afterAngle=angle+Mathf.PI*2/site.Spokes;
                        var next=site.Floor+new Vector3(Mathf.Sin(afterAngle),0,Mathf.Cos(afterAngle))*radius;
                        Corridor(at,next,slot);
                        if(ring==0 && slot%2==0)
                            Corridor(site.Floor+outwards*55,at,slot);
                        Reef(at-outwards*15,ring+slot);
                    }
                    End(160 + ring * 20);
                    yield return null;
                }
            }
        }

        void SetSeabedPattern()
        {
            if(!floor.HasProperty("_BaseColorMap")) return;
            const int side=96;
            var pixels=new Color32[side*side];
            for(int y=0;y<side;y++) for(int x=0;x<side;x++)
            {
                float u=x*Mathf.PI*2/side, v=y*Mathf.PI*2/side;
                float ripple = Mathf.Sin(u*3+Mathf.Sin(v*2)*1.25f),
                    sediment=Mathf.Sin(u*11+v*7)*Mathf.Sin(v*9-u*6);
                byte value=(byte)Mathf.Clamp(164+47*ripple+21*sediment,35,250);
                pixels[y*side+x]=new Color32(value,value,value,255);
            }
            var map=new Texture2D(side,side,TextureFormat.RGBA32,true)
                { name="Periodic seabed sand ripples",wrapMode=TextureWrapMode.Repeat,anisoLevel=4 };
            map.SetPixels32(pixels);
            map.Apply(true,true);
            textures.Add(map);
            floor.SetTexture("_BaseColorMap",map);
            floor.SetTextureScale("_BaseColorMap",Vector2.one*(site.Radius*.11f));
        }

        void CentralLandmark()
        {
            var at=site.Landmark;
            switch(site.Style)
            {
                case SeaArchitecture.Royal:
                    Habitat(at,19,17,true);
                    for(int i=0;i<4;i++)
                    {
                        var side=i<2?-1:1;
                        var pillar=at+new Vector3(side*(14+i%2*6),0,8+i%2*10);
                        Drum(pillar,3.8f,25+i%2*6,10,shell,true);
                        Drum(pillar+Vector3.up*(26+i%2*6),4.1f,1,10,neon,false);
                        Beam(pillar+Vector3.up*26,at+Vector3.up*29,.65f,edge,true);
                    }
                    break;
                case SeaArchitecture.Military:
                    // Armored command bunker with a four-metre public inspection threshold.
                    Box(at+new Vector3(0,.13f,0),new Vector3(32,.42f,26),edge,true,true);
                    Box(at+new Vector3(0,9.5f,0),new Vector3(32,1.2f,26),shell,true,true);
                    Box(at+new Vector3(0,4.7f,12.7f),new Vector3(32,9.4f,1.3f),shell,true,true);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Box(at+new Vector3(side*15.6f,4.7f,0),new Vector3(1.1f,9.4f,26),shell,true,true);
                        Box(at+new Vector3(side*9.35f,4.7f,-12.5f),new Vector3(12.6f,9.4f,1.5f),shell,true,true);
                        Box(at+new Vector3(side*3.2f,4.15f,-12.95f),new Vector3(.38f,7,.31f),neon,false,true);
                        Box(at+new Vector3(side*8,.63f,1),new Vector3(5,1.15f,6),edge,true,true);
                    }
                    Box(at+new Vector3(0,7.8f,-12.66f),new Vector3(6.5f,3.45f,.8f),edge,true,true);
                    Label(at+new Vector3(0,8.4f,-13.22f),"ABYSSAL DEFENSE COMMAND",16,1.1f);
                    float bayZ=6.2f;
                    for(int side=-1;side<=1;side+=2)
                        Box(at+new Vector3(side*8.93f,4.45f,bayZ),new Vector3(13.6f,8.9f,.55f),shell,true);
                    Box(at+new Vector3(0,6.46f,bayZ),new Vector3(4.4f,5.1f,.6f),shell,true);
                    var door=new GameObject("Concord armory pressure shutter").transform;
                    door.SetParent(sector,false);
                    door.position=at+new Vector3(0,1.96f,bayZ);
                    var steel=new GameObject("Armored panel").transform;
                    steel.SetParent(door,false);
                    steel.localScale=new Vector3(4.35f,3.98f,.53f);
                    steel.gameObject.AddComponent<MeshFilter>().sharedMesh=art.cube;
                    steel.gameObject.AddComponent<MeshRenderer>().sharedMaterial=edge;
                    steel.gameObject.AddComponent<BoxCollider>();
                    Security=door.gameObject.AddComponent<ConcordSecurityGate>();
                    Security.Setup(at+new Vector3(-2.75f,1.2f,bayZ-1.1f));
                    Label(at+new Vector3(0,4.62f,bayZ-.43f),"CONCORD SECURITY CHECK",7,.72f);
                    break;
                case SeaArchitecture.Reef:
                    Habitat(at,13,8,true);
                    for(int i=0;i<8;i++)
                    {
                        var axis=Quaternion.Euler(0,45*i,0)*Vector3.forward;
                        var root=at+axis*19;
                        var elbow=at+axis*16+Vector3.up*(12+i%3*2);
                        var tip=at+axis*(4+i%2*3)+Vector3.up*(23+i%3*3);
                        Beam(root,elbow,3,edge,true);
                        Beam(elbow,tip,2.35f,edge,true);
                        Beam(elbow+Vector3.up*.9f,tip+Vector3.up*.9f,.48f,alternate,true);
                        Reef(root,i*21);
                    }
                    break;
                case SeaArchitecture.Ruins:
                    var rust=Tint(art.metalDark,new Color(.31f,.19f,.16f),new Color(.064f,.031f,.016f));
                    Habitat(at,12,8,true);
                    for(int i=0;i<4;i++)
                    {
                        var root=at+new Vector3((i%2==0?-1:1)*(12+i*2.9f),0,-18+i*4.5f);
                        var yaw=Quaternion.Euler(0,i*49+25,11+i*4);
                        Box(root+Vector3.up*.45f,new Vector3(2.05f,.72f,4.5f),rust,true,true,yaw);
                        Box(root+Vector3.up*.96f,new Vector3(1.75f,.52f,2.45f),shell,true,false,yaw);
                        for(int side=-1;side<=1;side+=2)
                            Box(root+yaw*new Vector3(side*.57f,.61f,-2.17f),new Vector3(.31f,.12f,.13f),neon,false,false,yaw);
                        Reef(root+Vector3.right*1.4f,i);
                    }
                    var tunnel=at+new Vector3(13,0,1);
                    Box(tunnel+Vector3.up*.17f,new Vector3(3.5f,.38f,26),edge,true,true);
                    Box(tunnel+Vector3.up*2.9f,new Vector3(3.5f,.41f,26),shell,true,true);
                    for(int i=-1;i<=1;i+=2)
                    {
                        Box(tunnel+new Vector3(i*1.68f,1.4f,0),new Vector3(.21f,2.8f,26),shell,true,true);
                        Beam(tunnel+new Vector3(i*1.4f,1.9f,-12),tunnel+new Vector3(i*1.4f,1.9f,12),.08f,alternate);
                    }
                    break;
                default:
                    Habitat(at,15,10,true);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var stand=at+new Vector3(side*23,0,-19);
                        Box(stand+Vector3.up*.24f,new Vector3(9,.5f,13),shell,true,true);
                        for(int row=-1;row<=1;row++)
                        {
                            Box(stand+new Vector3(0,1.05f,row*3.25f),new Vector3(5,1.2f,2.15f),edge,true);
                            Box(stand+new Vector3(0,1.7f,row*3.25f),new Vector3(4.9f,.11f,1.9f),neon);
                        }
                    }
                    break;
            }
        }

        void Begin(string label, Vector3 centre)
        {
            sector = new GameObject(label).transform;
            sector.SetParent(transform,false);
            sector.position=centre;
            var low = new GameObject("Distance silhouettes").transform;
            low.SetParent(sector,false);
            details=new Megacity.Batches(sector,label,meshes);
            silhouette=new Megacity.Batches(low,label+" distance",meshes);
        }

        void End(float range)
        {
            var near=details.Build();
            var far=silhouette.Build();
            var lod=sector.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(Mathf.Clamp(21/range,.055f,.22f),near),new LOD(.009f,far)});
            lod.RecalculateBounds();
        }

        Material Tint(Material template, Color pigment, Color emission)
        {
            var m=new Material(template){name="SeaDweller · "+materials.Count};
            if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",pigment);
            if(m.HasProperty("_UnlitColor")) m.SetColor("_UnlitColor",emission);
            if(m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor",emission);
            materials.Add(m);
            return m;
        }

        void Box(Vector3 at,Vector3 size,Material mat,bool solid=false,bool distant=false,
            Quaternion rotation=default)
        {
            if(rotation==default) rotation=Quaternion.identity;
            details.Box(at,rotation,size,mat);
            if(distant) silhouette.Box(at,rotation,size,mat);
            if(!solid) return;
            var shape=new GameObject("Architecture collision").transform;
            shape.SetParent(sector,false);
            shape.SetPositionAndRotation(at,rotation);
            shape.gameObject.AddComponent<BoxCollider>().size=size;
        }

        void Beam(Vector3 a,Vector3 b,float thickness,Material mat,bool distant=false)
        {
            if((b-a).sqrMagnitude<.01f) return;
            Box((a+b)*.5f,new Vector3(thickness,thickness,Vector3.Distance(a,b)),mat,false,distant,Quaternion.LookRotation(b-a));
        }

        void Drum(Vector3 at,float radius,float height,int sides,Material mat,bool solid)
        {
            // The walkable deck uses a conservative inscribed collider; the perimeter is a segmented hull.
            Box(at+Vector3.up*height*.5f,new Vector3(radius*1.4f,height,radius*1.4f),mat,solid,true);
            for(int i=0;i<sides;i++)
            {
                float angle=i*360f/sides;
                var rotation=Quaternion.Euler(0,angle,0);
                Box(at+Vector3.up*height*.5f+rotation*(Vector3.forward*radius*.71f),
                    new Vector3(radius*.75f,height,radius*.26f),mat,solid,false,rotation);
            }
        }

        void Habitat(Vector3 at,float radius,float height,bool main)
        {
            // Four-meter threshold aligned to the arrival avenue. Encircling arches
            // leave the entrance unobstructed for a normal player capsule.
            Drum(at,radius,.55f,12,edge,true);
            var crown=at+Vector3.up*(height+radius*.33f);
            for(int i=0;i<12;i++)
            {
                float angle=i*30;
                var rot=Quaternion.Euler(0,angle,0);
                var foot=at+rot*Vector3.forward*radius;
                if(i!=6) Box(foot+Vector3.up*height*.34f,new Vector3(.6f,height*.68f,.6f),edge,true);
                var shoulder=at+Vector3.up*height+rot*Vector3.forward*radius*.9f;
                Beam(foot+Vector3.up*height*.70f,shoulder,.43f,neon);
                Beam(shoulder,crown,.33f,neon,true);
                var middle=Quaternion.Euler(0,angle+15,0);
                if(i!=5 && i!=6)
                    Box(at+middle*Vector3.forward*radius*.963f+Vector3.up*height*.37f,
                        new Vector3(radius*.50f,height*.74f,.14f),art.storeGlass,true,false,middle);
            }
            DomeGlass(at, radius, height);
            Box(crown,new Vector3(radius*.62f,.46f,radius*.62f),edge,false,true);
            Box(at+Vector3.up*1.9f+Vector3.back*radius*.89f,new Vector3(3.5f,3.8f,.18f),art.storeGlass,false);
            float length = main? 4.5f : 2f;
            for(int i=-1;i<=1;i+=2)
            {
                Box(at+new Vector3(i*radius*.52f,.97f,0),new Vector3(1.8f,.82f,length),shell,true);
                Box(at+new Vector3(i*radius*.52f,1.44f,0),new Vector3(1.85f,.12f,length),neon);
            }
            if(main)
            {
                string title = site.Style switch {
                    SeaArchitecture.Royal => "PALACE OF THALOR VEX",SeaArchitecture.Military => "ABYSSAL DEFENSE COMMAND",
                    SeaArchitecture.Reef => "CORALIS RESEARCH GARDENS",SeaArchitecture.Ruins => "SUBMERGED EXCHANGE",
                    _ => "ACCORD EXCHANGE 2091" };
                Label(at+new Vector3(0,height*.81f,-radius-.4f),title,11,1.25f);
            }
        }

        void DomeGlass(Vector3 at,float radius,float height)
        {
            const int spokes=24, rings=5;
            var vertices=new Vector3[(spokes+1)*(rings+1)];
            var triangles=new List<int>(spokes*rings*12);
            for(int ring=0;ring<=rings;ring++)
            {
                float sweep=ring*Mathf.PI*.5f/rings;
                float y=height+Mathf.Sin(sweep)*radius*.33f;
                float span=radius*.90f*Mathf.Cos(sweep);
                for(int i=0;i<=spokes;i++)
                {
                    int a=ring*(spokes+1)+i;
                    float angle=i*Mathf.PI*2/spokes;
                    vertices[a]=at-sector.position+new Vector3(Mathf.Sin(angle)*span,y,Mathf.Cos(angle)*span);
                    if(ring==rings || i==spokes) continue;
                    int b=a+spokes+1;
                    triangles.Add(a); triangles.Add(a+1); triangles.Add(b);
                    triangles.Add(b); triangles.Add(a+1); triangles.Add(b+1);
                }
            }
            var mesh=new Mesh {name="Curved pressure dome glazing"};
            mesh.vertices=vertices;
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var roof=new GameObject("Curved pressure dome");
            roof.transform.SetParent(sector,false);
            roof.AddComponent<MeshFilter>().sharedMesh=mesh;
            roof.AddComponent<MeshRenderer>().sharedMaterial=art.storeGlass;
            // Physics must stop a swimmer coming from either side of the shell.
            var boundary=new Mesh {name="Two-sided pressure dome collision"};
            boundary.vertices=vertices;
            int faceCount=triangles.Count;
            for(int i=0;i<faceCount;i+=3)
            {
                triangles.Add(triangles[i]);
                triangles.Add(triangles[i+2]);
                triangles.Add(triangles[i+1]);
            }
            boundary.SetTriangles(triangles,0);
            roof.AddComponent<MeshCollider>().sharedMesh=boundary;
            meshes.Add(mesh);
            meshes.Add(boundary);
        }

        void Label(Vector3 at,string words,float width,float height)
        {
            var mat=new Material(art.hologram){name=words};
            var tex=PixelFont.CreateTexture(words,Color.white,Color.clear,4);
            textures.Add(tex); materials.Add(mat);
            mat.SetTexture("_UnlitColorMap",tex);
            mat.SetColor("_UnlitColor",site.Glow * 1.3f);
            Box(at,new Vector3(width,height,.09f),mat);
        }

        readonly List<Texture2D> textures=new();

        void Corridor(Vector3 a,Vector3 b,int index)
        {
            var delta=b-a;
            var along=delta.normalized;
            var right=Vector3.Cross(Vector3.up,along);
            var rotation=Quaternion.LookRotation(along);
            Vector3 endA=a+along*13,endB=b-along*13;
            if(Vector3.Dot(endB-endA,along)<6) return;
            float length=Vector3.Distance(endA,endB);
            Vector3 t=(endA+endB)*.5f;
            Box(t+Vector3.up*.46f,new Vector3(5,.72f,length),shell,true,true,rotation);
            for(int side=-1;side<=1;side+=2)
                Beam(endA+right*2.3f+Vector3.up*.9f,endB+right*2.3f+Vector3.up*.9f,.13f,neon,true);
            if(index%2==0)
            {
                for(int i=0;i<=4;i++)
                {
                    Vector3 port=Vector3.Lerp(endA,endB,i*.25f);
                    Beam(port-right*2.4f,port-right*2.4f+Vector3.up*3.6f,.18f,edge);
                    Beam(port+right*2.4f,port+right*2.4f+Vector3.up*3.6f,.18f,edge);
                    Beam(port-right*2.4f+Vector3.up*3.6f,port+right*2.4f+Vector3.up*3.6f,.18f,neon);
                }
                Box(t+Vector3.up*3.6f,new Vector3(5,.12f,length),art.storeGlass,false,false,rotation);
            }
        }

        void DistrictTower(Vector3 at,float h,int variant)
        {
            float w=7+variant%4*1.6f;
            switch(site.Style)
            {
                case SeaArchitecture.Royal:
                    Drum(at, w, 4f, 8, edge, true);
                    for(int tier=0;tier<4;tier++)
                    {
                        float s=w*(1-tier*.18f);
                        var raised=at+Vector3.up*(4+tier*h*.22f);
                        Drum(raised,s,h*.23f,8,shell,tier==0);
                        Drum(raised+Vector3.up*h*.20f,s*1.06f,.55f,8,tier%2==0?neon:alternate,false);
                    }
                    for(int face=0;face<6;face++)
                    {
                        var tangent=Quaternion.Euler(0,face*60,0)*Vector3.forward;
                        Beam(at+tangent*w*.9f+Vector3.up*5,at+tangent*w*.19f+Vector3.up*(h+11),.48f,edge,true);
                    }
                    Drum(at+Vector3.up*(h*.94f),w*.22f,h*.23f,8,neon,false);
                    break;
                case SeaArchitecture.Military:
                    Box(at+Vector3.up*h*.39f,new Vector3(w*1.6f,h*.78f,w*1.5f),shell,true,true);
                    Box(at+Vector3.up*h*.82f,new Vector3(w*1.95f,2.5f,w*1.76f),edge,false,true);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Beam(at+new Vector3(side*w,1,-w),at+new Vector3(side*w*.64f,h*.90f,-w*.58f),1.25f,edge,true);
                        Box(at+new Vector3(side*w*.5f,h*.79f,-w*.9f),new Vector3(2,.55f,1),neon);
                        Beam(at+new Vector3(side*2,h*.93f,0),at+new Vector3(side*2,h*.94f,10),1.5f,shell,true);
                    }
                    Breakwater(at-Vector3.forward*w, w);
                    break;
                case SeaArchitecture.Reef:
                    Drum(at,w,3,7,edge,true);
                    for(int limb=0;limb<7;limb++)
                    {
                        var branch=Quaternion.Euler(0,limb*(360f/7),0)*Vector3.forward;
                        var elbow=at+branch*w*.82f+Vector3.up*h*.45f;
                        var end=elbow+branch*w*.46f+Vector3.up*h*(.26f+limb%3*.09f);
                        Beam(at+Vector3.up*2,elbow,w*.45f,edge,true);
                        Beam(elbow,end,w*.35f,edge,true);
                        Beam(elbow+Vector3.up*.5f,end+Vector3.up*.55f,.45f,limb%2==0?neon:alternate,true);
                        Drum(elbow,w*.31f,2,6,art.storeGlass,false);
                    }
                    Drum(at+Vector3.up*2,w*.48f,h*.76f,9,shell,true);
                    break;
                case SeaArchitecture.Ruins:
                    Box(at+Vector3.up*h*.27f,new Vector3(w*1.44f,h*.54f,w*1.31f),shell,true,true);
                    for(int f=2;f<h*.29f;f+=3)
                    {
                        var off=new Vector3(0,f*1.8f,0);
                        Box(at+off,new Vector3(w*1.48f,.36f,w*1.34f),edge,false,true);
                        for(int broken=0;broken<4;broken++)
                            if((broken+f+variant)%4!=0)
                                Box(at+off+new Vector3((broken-1.5f)*w*.33f,.6f,-w*.663f),
                                    new Vector3(w*.24f,.7f,.09f),art.storeGlass);
                    }
                    for(int broken=0;broken<4;broken++)
                        Box(at+new Vector3((broken-1.5f)*w*.36f,h*.57f+broken*.75f,0),
                            new Vector3(w*.25f,7+broken*1.7f,w),shell,false,true,Quaternion.Euler(0,broken*2f,broken-2f));
                    Beam(at+Vector3.up*h*.42f+Vector3.back*w*.67f,
                        at+Vector3.up*h*.42f+Vector3.back*w*.67f+Vector3.right*w*.55f,.25f,alternate,true);
                    break;
                default:
                    Drum(at,w,6,8,shell,true);
                    for(int tier=0;tier<3;tier++)
                    {
                        var level=at+Vector3.up*(5+tier*h*.13f);
                        Drum(level,w*(.9f-tier*.17f),h*.16f,8,tier==0?edge:art.storeGlass,false);
                        Drum(level+Vector3.up*h*.14f,w*(.93f-tier*.17f),.35f,8,neon,false);
                    }
                    break;
            }
        }

        void Breakwater(Vector3 at,float w)
        {
            for(int i=-2;i<=2;i++)
                Box(at+new Vector3(i*2.8f,2.3f,0),new Vector3(2,4.6f,1.15f),edge,true);
            Beam(at+new Vector3(-w*.8f,3.8f,-.8f),at+new Vector3(w*.8f,3.8f,-.8f),.22f,neon);
        }

        void Reef(Vector3 at,int seed)
        {
            for(int j=0;j<4;j++)
            {
                var angle=Quaternion.Euler(0,j*90+seed*17,0);
                var elbow=at+angle*new Vector3(.5f,1.7f,1.8f);
                Beam(at,elbow,.6f,edge);
                for(int i=0;i<3;i++)
                {
                    var tip=elbow+angle*new Vector3((i-1)*.86f,1.3f+i*.41f,.88f);
                    Beam(elbow,tip,.28f,edge);
                    Box(tip,Vector3.one*.37f,i%2==0?neon:alternate);
                }
            }
        }

        void Monument(Vector3 at)
        {
            Drum(at,3.4f,1.9f,12,edge,true);
            Drum(at+Vector3.up*2,1.8f,6.7f,8,shell,true);
            Drum(at+Vector3.up*8.7f,1.12f,2,8,edge,false);
            for(int side=-1;side<=1;side+=2)
            {
                Beam(at+new Vector3(side*.6f,7.9f,0),at+new Vector3(side*2.3f,5.35f,0),.67f,edge,true);
                Beam(at+new Vector3(side*2.8f,1.8f,0),at+new Vector3(side*2.8f,13.1f,0),.22f,neon,true);
            }
            Drum(at+Vector3.up*10.9f,1.46f,.64f,10,neon,false);
        }

        void OnDestroy()
        {
            foreach(var mesh in meshes) if(mesh) Destroy(mesh);
            foreach(var material in materials) if(material) Destroy(material);
            foreach(var texture in textures) if(texture) Destroy(texture);
        }
    }
    internal sealed class ConcordSecurityGate : MonoBehaviour
    {
        Vector3 start, button;
        bool opened;
        float slide;

        internal void Setup(Vector3 console)
        {
            start=transform.position;
            button=console;
        }

        internal string Interact(Vector3 player,bool pressed)
        {
            if((button-player).sqrMagnitude>2.7f*2.7f) return null;
            if(pressed)
            {
                var actor=GameBootstrap.Instance.Player.GetComponent<Game.Actor>();
                bool allowed=actor && actor.faction==Game.Factions.Scallywags ||
                    Game.GameState.Done("abyssal_concord_first_delivery");
                if(!allowed) Game.GameState.ShowBanner("Concord security · Diplomatic clearance required",3);
                else if(!opened)
                {
                    opened=true;
                    Game.Sfx.Ui(420);
                    Game.GameState.ShowBanner("Concord security · Clearance accepted",3);
                }
            }
            return opened ? "Concord security · Access open" : "E / Y · Request Concord security clearance";
        }

        void Update()
        {
            if(!opened || slide>=1) return;
            slide=Mathf.MoveTowards(slide,1,Time.deltaTime*.8f);
            transform.position=start+Vector3.up*(4.08f*Mathf.SmoothStep(0,1,slide));
        }
    }
}

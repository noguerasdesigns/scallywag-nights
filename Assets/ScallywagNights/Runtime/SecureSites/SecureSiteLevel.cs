using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using ScallywagNights.Characters;
using ScallywagNights.Game;
using ScallywagNights.World;

namespace ScallywagNights.SecureSites
{
    internal sealed class SecureSiteLevel : MonoBehaviour
    {
        sealed class Terminal
        {
            internal Vector3 position;
            internal string label;
            internal Action activate;
        }

        sealed class Worker
        {
            internal Transform root, task;
            internal Animator animator;
            internal Vector3 station;
            internal float phase;
        }

        readonly List<Mesh> meshes=new();
        readonly List<Material> materials=new();
        readonly List<Texture2D> textures=new();
        readonly List<Terminal> terminals=new();
        readonly List<Worker> workers=new();
        WorldAssets art;
        Megacity.Batches batch;
        Material black, panel, glow, accent, glass;
        Material[] borgBadges;
        Transform animatedCore, blastDoor;
        VolumeProfile profile;
        float effectTick;
        bool shutterOpen;
        int pods, screens;
        VeyrShip? ship;
        const float EntryZ=-61;
        internal string Title { get; private set; }
        internal Vector3 Arrival => Point(new Vector3(0,.13f,EntryZ));
        internal string Counts => $"workstations {screens}, crew {workers.Count}, cryogenic pods {pods}, terminals {terminals.Count}";

        static readonly Color[] ShipColors = {
            new(.63f,.38f,1),new(.4f,.80f,1),new(.18f,1,.76f),new(1,.43f,.16f),new(.43f,.6f,1)
        };

        static readonly string[] HackerDepartments = {
            "CYBER INTELLIGENCE", "SOFTWARE ENGINEERING", "HARDWARE ENGINEERING", "POLICE NETWORK OPERATIONS",
            "VEYR DOMINION LIAISON", "SEADWELLER COMMUNICATIONS", "CYBERSECURITY", "ROBOTICS PROGRAMMING"
        };

        static readonly string[][] ShipWings = {
            new[] {"IMPERIAL HALL","ROYAL PALACE","RESIDENCES","IMPERIAL MARKETS","BIOLOGICAL RESEARCH","DIPLOMATIC CHAMBER","TRANSIT NEXUS","VAELITH OBSERVATION GALLERY"},
            new[] {"MILITARY BRIDGE","STRATEGIC OPERATIONS","HANGAR CONTROL","WEAPONS ENGINEERING","BARRACKS","SECURITY CONTROL","PROPULSION REACTOR","MILITARY ARCHIVES"},
            new[] {"VERTICAL RESEARCH CORE","ANTI-GRAVITY SHAFT","NEURAL INTERFACE LAB","ALIEN MEDICAL WING","BIOLOGICAL CHAMBER","COMPUTING CORE","ENERGY EXPERIMENTS","SCIENTIFIC ARCHIVES"},
            new[] {"DEFENSE BRIDGE","PROPULSION CHAMBER","ENGINEERING DECK","HANGAR OPERATIONS","MECHANICAL MAINTENANCE","CREW QUARTERS","OBSERVATION GALLERY","ISOLATION FACILITY"},
            new[] {"OBSERVATION CHAMBER","EARTH MONITORING","SURVEILLANCE CONTROL","NEURAL COMMUNICATIONS","INTELLIGENCE ARCHIVES","SENSOR PROCESSING","SECURE COMMUNICATIONS","COMMAND CORE"}
        };

        internal IEnumerator Build(string title,int floor,VeyrShip? vessel)
        {
            Title=title;
            ship=vessel;
            art=WorldAssets.Instance;
            Color color=ship.HasValue?ShipColors[(int)ship.Value]:new Color(.16f,.90f,.78f);
            black=Tint(art.metalDark,new Color(.06f,.10f,.14f),new Color(.021f,.037f,.052f));
            panel=Tint(art.metalDark,Color.Lerp(new Color(.15f,.23f,.29f),color,.25f),color*.10f);
            glow=Tint(art.neonCyan,color,color*1.15f);
            accent=Tint(art.neonPink,new Color(.88f,.43f,.16f),new Color(.78f,.28f,.11f)*1.2f);
            glass=art.storeGlass;
            AddProfile(color);

            Begin("Pressure hull");
            float rear=ship.HasValue?121:70;
            float span=rear+74;
            float z=(rear-74)*.5f;
            float width=ship==VeyrShip.ShroudedCrown?138:112;
            float height=ship==VeyrShip.Obelisk?36:ship.HasValue?22:13;
            Box(new(0,-.5f,z),new(width,1,span),black,true);
            Box(new(0,height,z),new(width,1,span),black,true);
            Box(new(0,height/2,-74),new(width,height,1),black,true);
            Box(new(0,height/2,rear),new(width,height,1),black,true);
            for(int side=-1;side<=1;side+=2)
            {
                Box(new(side*width*.5f,height/2,z),new(1,height,span),black,true);
                Box(new(side*3.6f,.024f,z),new(.16f,.04f,span-8),glow);
                Box(new(side*(width*.5f-1),height*.56f,z),new(.15f,.17f,span-6),glow);
            }
            for(int i=-68;i<rear-6;i+=9)
            {
                Box(new(0,.04f,i),new(3.3f,.08f,.19f),i%2==0?panel:accent);
                if(ship.HasValue) Arch(0,i,width*.40f,height*.91f,glow);
                else
                {
                    Beam(new(-width*.47f,11.6f,i),new(width*.47f,11.6f,i),.42f,panel);
                    Beam(new(-width*.37f,11.25f,i),new(width*.37f,11.25f,i),.16f,glow);
                }
            }
            Label(new(0,4.65f,-55),ship.HasValue?title.ToUpperInvariant():"THE UNDERGROUND",11,1.4f,true);
            BuildTransit(floor);
            EdgeLight(new Vector3(0,6,-61),color,1800,23);
            End();
            yield return null;

            if(ship.HasValue)
            {
                for(int i=0;i<ShipWings[(int)ship.Value].Length;i++)
                {
                    Vector3 centre=RoomCentre(i);
                    Begin(ShipWings[(int)ship.Value][i]);
                    AlienWing(centre,i,(int)ship.Value);
                    End();
                    yield return null;
                }
                Begin("Anti-gravity gallery");
                BuildGravityGallery(ship.Value);
                End();
                yield return null;
                Begin("Cryogenic archive");
                CryogenicArchive(ship.Value);
                End();
                yield return null;
            }
            else if(floor==1)
            {
                for(int i=0;i<HackerDepartments.Length;i++)
                {
                    Begin(HackerDepartments[i]);
                    HackerDepartment(RoomCentre(i),i);
                    End();
                    yield return null;
                }
            }
            else
            {
                Begin(Title);
                switch(floor)
                {
                    case 0: Security(); break;
                    case 2: Engineering(); break;
                    case 3: Nexus(); break;
                    case 4: Command(); break;
                }
                End();
                yield return null;
            }
        }

        void BuildTransit(int floor)
        {
            Box(new(0,3,-57.2f),new(13,.45f,9.5f),panel);
            for(int side=-1;side<=1;side+=2)
            {
                Box(new(side*6.4f,1.6f,-59.6f),new(.5f,3.4f,8.8f),panel,true);
                Box(new(side*6.12f,1.76f,-59.6f),new(.08f,1.8f,8.5f),glow);
            }
            Console(new(-2.8f,0,-65),"RETURN TO MIAMI",
                () => SecureSiteManager.Instance.Leave());
            if(!ship.HasValue)
            {
                for(int i=0;i<SecureSiteManager.FloorNames.Length;i++)
                {
                    int next=i;
                    Console(new(-5.0f+2.5f*i,0,-57.5f),"B"+(i+1)+" "+(i==floor?"HERE":SecureSiteManager.FloorNames[i]),
                        () => SecureSiteManager.Instance.SelectFloor(next),1.9f);
                }
            }
            else Console(new(2.8f,0,-65),"VEYR IDENTIFICATION",()=>
                GameState.ShowBanner("Neural signature matched · diplomatic visitor",4));
        }

        static Vector3 RoomCentre(int i) => new(i%2==0?-29:29,0,-36+i/2*28);

        void HackerDepartment(Vector3 centre,int index)
        {
            Room(centre,39,22,5,HackerDepartments[index]);
            for(int z=0;z<4;z++)
            for(int x=0;x<6;x++)
            {
                var at=centre+new Vector3((x-2.5f)*5.8f,0,-7.7f+z*4.7f);
                Desk(at,index+x+z);
                if((x+z*6)%7==index%3)
                    AddWorker(at+new Vector3(0,0,-.84f),
                        index==3 || index==7?"cyborg":"bodyguard",
                        HackerDepartments[index]+" operator",true);
            }
            for(int i=0;i<6;i++) Server(centre+new Vector3(-14+i*5.4f,0,10.1f),i);
            Box(centre+new Vector3(0,3.4f,8.3f),new Vector3(37,.33f,2.1f),panel,true);
            for(int i=0;i<10;i++)
                Box(centre+new Vector3(-17+i*.68f,.15f+i*.36f,8.3f),new Vector3(.77f,.34f,2.0f),panel,true);
            Console(centre+new Vector3(0,0,-9.25f),HackerDepartments[index],()=>
            {
                string status=index switch {
                    0=>"Encrypted intelligence queue · Project NULL references unconfirmed",
                    3=>$"Miami Police · Current alert tier {Police.Wanted}",
                    4=>"Veyr Liaison · Encrypted fleet channel available to command",
                    5=>"Abyssal Concord · Rivermouth liaison channel",
                    _=>HackerDepartments[index]+" · Work orders synchronized" };
                GameState.ShowBanner(status,5);
            },5.4f);
            EdgeLight(centre+Vector3.up*6,new Color(.21f,.63f,.67f),900,28);
        }

        void Security()
        {
            Room(new Vector3(-28,0,-21),34,26,6,"SURVEILLANCE AND SCREENING");
            Room(new Vector3(28,0,-21),34,26,6,"FLOOD CONTROL");
            for(int i=0;i<12;i++)
            {
                Desk(new Vector3(-41+(i%4)*8,0,-29+i/4*7),i);
                Server(new Vector3(15+(i%6)*4.2f,0,-14+i/6*4),i);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Box(new(side*3.7f,2.7f,-34),new(1.2f,5.4f,1.8f),panel,true);
                Box(new(side*3.1f,2.7f,-34),new(.12f,4.9f,1.8f),glow);
                Box(new(side*28,2.4f,9),new(16,4.8f,6),panel,true);
                AddWorker(new(side*6,0,-27),"cyborg","Security Borg",false);
            }
            for(int side=-1;side<=1;side+=2)
                Box(new(side*29.7f,6.5f,-32.7f),new(53.6f,13,.68f),panel,true);
            blastDoor=LiveBox("Reinforced pressure door",new(0,1.65f,-32.7f),new(5.8f,3.35f,.48f),panel,true);
            Box(new(0,4.5f,-32.7f),new(6.2f,2.5f,.65f),black,true);
            Console(new(-3.7f,0,-38),"BIOMETRIC AND RETINAL SCAN",()=>
            {
                shutterOpen=!shutterOpen;
                SecureSiteManager.Instance.SetClearance(shutterOpen);
                GameState.ShowBanner(shutterOpen?"B1 · Personnel cleared":"B1 · Pressure door secured",4);
            },4);
            Console(new(27,0,-26),"INDEPENDENT PUMPS",()=>
                GameState.ShowBanner("Pressure envelope sealed · Pump loops A, B and C online",4),4.5f);
        }

        void Engineering()
        {
            string[] jobs={"Engineer Borg","Security Borg","Research Borg","Maintenance Borg","Network Borg"};
            for(int i=0;i<8;i++)
            {
                var c=RoomCentre(i);
                string name=i<5?jobs[i].ToUpperInvariant():i==5?"NEURAL DIAGNOSTICS":i==6?"SYNTHETIC LIMB FABRICATION":"CHARGING AND TESTING";
                Room(c,39,22,6,name);
                for(int t=0;t<4;t++)
                {
                    var bay=c+new Vector3(-13+t*8.6f,0,2.75f);
                    Box(bay+Vector3.up*.62f,new Vector3(4.5f,1.2f,8.5f),panel,true);
                    Box(bay+new Vector3(.6f,1.32f,0),new Vector3(.34f,.42f,3.2f),glow);
                    var arm=bay+new Vector3(-1.83f,2.7f,-2);
                    Beam(bay+new Vector3(-2,1.15f,-2),arm,.59f,black);
                    Beam(arm,bay+new Vector3(-.1f,3.8f,-1),.48f,panel);
                    Beam(bay+new Vector3(-.1f,3.8f,-1),bay+new Vector3(.55f,1.65f,-.5f),.26f,accent);
                    Server(bay+Vector3.forward*5.9f,t);
                }
                AddWorker(c+new Vector3(-6,0,-4),"cyborg",i<5?jobs[i]:"Borg fabrication technician",true,i);
                AddWorker(c+new Vector3(7,0,-4),"cyborg",i<5?jobs[i]:"Borg diagnostic technician",true,i);
                Console(c+new Vector3(0,0,-8),name,()=>GameState.ShowBanner(name+" · Qualified personnel on station",4),4.2f);
            }
        }

        void Nexus()
        {
            for(int i=0;i<8;i++)
            {
                var c=RoomCentre(i);
                Room(c,37,21,7,i<4?"ENCRYPTED DATA ARRAY "+(i+1):"COOLING AND REDUNDANCY "+(i-3));
                for(int x=0;x<8;x++)
                for(int z=0;z<3;z++)
                    Server(c+new Vector3(-14+x*3.9f,0,-5+z*5.1f),x+z,4.6f);
                AddWorker(c+new Vector3(0,0,-8.5f),"cyborg","Maintenance Borg",true,3);
            }
            Core(new Vector3(0,6.2f,24),4.25f,"SCALLYWAG NEXUS");
            Console(new(4.5f,0,13),"PRIVATE TRANSIT",UndergroundTransit.FromNexus,4);
            Console(new(0,0,13),"NEXUS TELEMETRY",()=>GameState.ShowBanner("Scallywag Nexus · Subordinate to Bobby · All data banks online",5),4);
            for(int side=-1;side<=1;side+=2)
            {
                Beam(new(side*7,1,19),new(side*7,1,56),.55f,glow);
                for(int z=22;z<57;z+=6)
                    Box(new(side*7,2.25f,z),new(1.48f,4.5f,2.3f),panel,true);
            }
        }

        void Command()
        {
            string[] rooms={"BOBBY WORKSHOP","PRIVATE QUARTERS","SECURE BRIEFING ROOM","INTELLIGENCE ARCHIVES",
                "DRONE TELEMETRY","POLICE SURVEILLANCE","VEYR FLEET LIAISON","PROJECT NULL CASEBOARD"};
            for(int i=0;i<8;i++)
            {
                var c=RoomCentre(i);
                Room(c,36,22,6,rooms[i]);
                for(int t=0;t<5;t++) Desk(c+new Vector3((t-2)*6,0,1.7f),t);
                Console(c+new Vector3(0,0,-7.8f),rooms[i],()=>GameState.ShowBanner("Secure channel · "+Title,4),4.8f);
            }
            for(int i=0;i<20;i++)
            {
                if(i==0 || i==10) continue;
                var rot=Quaternion.Euler(0,18*i,0);
                Box(new Vector3(0,0,12)+rot*new Vector3(0,.8f,12),new Vector3(3.65f,1.6f,1.3f),panel,true,rot);
                Box(new Vector3(0,0,12)+rot*new Vector3(0,2.4f,12.2f),new Vector3(3.5f,.14f,.19f),glow,false,rot);
            }
            // Actual Miami territory boundaries drive the command-table picture.
            var world=WorldData.Load();
            foreach(var land in world.territories)
            {
                if(land.ring==null)continue;
                int count=land.ring.Length/2;
                for(int i=0;i<count;i++)
                {
                    int j=(i+1)%count;
                    Vector3 From(int k)=>new((land.ring[k*2]-2740)*.0032f,3.5f,18+(land.ring[k*2+1]-1050)*.0032f);
                    Beam(From(i),From(j),.086f,land.zone==6?accent:glow);
                }
            }
            Console(new(0,0,2),"BOBBY PRIVATE FLEET TERMINAL",()=>
            {
                var player=GameBootstrap.Instance.Player.GetComponent<Actor>();
                if(player.characterId!="bobbybeyond") {GameState.ShowBanner("Liaison request · Reserved for Bobby",4);return;}
                if(VeyrBoardingPoint.ActiveLocators==0) {GameState.ShowBanner("Veyr fleet · No physical boarding locator online",5);return;}
                GameState.ShowBanner("Encrypted transport request transmitted · Proceed to an active boarding point",5);
            },5.5f);
            AddWorker(new Vector3(-4,0,12),"cyborg","Network Borg",false,4);
        }

        void AlienWing(Vector3 c,int index,int vessel)
        {
            string label=ShipWings[vessel][index];
            Room(c,40,22,9,label);
            float h=vessel==2?21:11;
            for(int i=0;i<4;i++) Arch(c.x,c.z-8+i*4.9f,17,h,glow);
            if(index==0)
            {
                Core(c+new Vector3(0,6,5),vessel==4?4.3f:3.15f,
                    vessel==0?"VAELITH · IMPERIAL DAIS":vessel==4?"EARTH SENSOR CORE":"VEYR COMMAND ARRAY");
                for(int i=0;i<7;i++)
                    Box(c+new Vector3(0,.13f+i*.23f,-5+i*.55f),new Vector3(6.6f,.26f,1.5f),panel,true);
                FlagshipFeature(c,vessel);
            }
            for(int i=0;i<7;i++)
            {
                float x=-15+i*4.9f;
                Vector3 station=c+new Vector3(x,0,7);
                int type=(vessel+index)%4;
                if(type==0) Server(station,i,5.9f);
                else if(type==1)
                {
                    Box(station+Vector3.up*1.2f,new Vector3(3.6f,2.4f,4.6f),black,true);
                    Beam(station+new Vector3(-1.65f,2.6f,-2.15f),station+new Vector3(1.65f,3.15f,1.4f),.21f,glow);
                }
                else
                {
                    Desk(station,i);
                    Box(station+new Vector3(0,4.1f,.15f),new Vector3(2.5f,.1f,2.1f),accent,false,Quaternion.Euler(0,i*32,12));
                }
            }
            AlienWorker(c+new Vector3(-5,0,1),index+vessel);
            AlienWorker(c+new Vector3(8,0,1),index+vessel+3);
            Console(c+new Vector3(0,0,-6),label,()=>
                GameState.ShowBanner(vessel==0 && index==0 ? "Empress Vaelith · Peace is maintained under the Accord" :
                    label+" · Veyr visitor view",4),4.2f);
            EdgeLight(c+Vector3.up*8,ShipColors[vessel],1300,32);
        }

        void FlagshipFeature(Vector3 c,int vessel)
        {
            switch((VeyrShip)vessel)
            {
                case VeyrShip.ShroudedCrown:
                    Box(c+new Vector3(0,1.0f,3.1f),new(6,2,4.7f),panel,true);
                    Box(c+new Vector3(0,2.54f,3.2f),new(2.4f,.42f,2.0f),accent,true);
                    Box(c+new Vector3(0,3.68f,4.26f),new(2.6f,2.5f,.4f),black,true);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Beam(c+new Vector3(side*2,2.9f,2.6f),c+new Vector3(side*4.4f,8.3f,4),.3f,accent);
                        Beam(c+new Vector3(side*4.4f,8.3f,4),c+new Vector3(side*1.4f,10.1f,5),.21f,glow);
                    }
                    break;
                case VeyrShip.Sovereign:
                    for(int i=0;i<4;i++)
                    {
                        var console=c+new Vector3(-9+i*6,0,3.7f);
                        Box(console+Vector3.up*1.1f,new(4.2f,2.2f,3.5f),black,true);
                        Box(console+new Vector3(0,2.75f,0),new(3.8f,.12f,2.1f),accent,false,Quaternion.Euler(27,0,0));
                        Beam(console+new Vector3(0,2.1f,1),console+new Vector3(0,5.7f,3),.22f,glow);
                    }
                    break;
                case VeyrShip.Obelisk:
                    for(int side=-1;side<=1;side+=2)
                    {
                        var spine=c+new Vector3(side*7,0,4.5f);
                        Box(spine+Vector3.up*14,new(1.3f,28,2.2f),glass,true);
                        for(int i=0;i<6;i++)
                            Box(spine+Vector3.up*(4+i*3.7f),new(2.25f,.42f,2.6f),glow,false,Quaternion.Euler(0,i*19,0));
                    }
                    break;
                case VeyrShip.Harbinger:
                    for(int ring=0;ring<4;ring++)
                    {
                        float z=2+ring*2.3f;
                        for(int i=0;i<14;i++)
                        {
                            float a=i*Mathf.PI*2/14;
                            var at=c+new Vector3(Mathf.Cos(a)*6,6.1f+Mathf.Sin(a)*6,z);
                            Box(at,new(1.3f,2.9f,.78f),i%3==0?glow:panel,false,Quaternion.Euler(0,0,a*Mathf.Rad2Deg));
                        }
                    }
                    break;
                case VeyrShip.Watcher:
                    for(int i=0;i<6;i++)
                    {
                        float a=i*Mathf.PI/5;
                        var outside=c+new Vector3(Mathf.Cos(a)*9,3.4f,Mathf.Sin(a)*6+2);
                        Beam(outside,outside+new Vector3(-Mathf.Cos(a)*3,3,-Mathf.Sin(a)*2),.22f,glow);
                        Box(outside,new(3.2f,2.1f,.18f),glass,false,Quaternion.Euler(0,90-i*33,0));
                    }
                    break;
            }
        }

        void BuildGravityGallery(VeyrShip vessel)
        {
            float y=vessel==VeyrShip.Obelisk?13.8f:7.5f;
            for(int side=-1;side<=1;side+=2)
            {
                Box(new(38,y-.22f,-60+side*5.4f),new(16,.45f,7.96f),panel,true);
                Box(new(38,y+.67f,-60+side*8.78f),new(16,1.3f,.16f),glass,true);
                Beam(new(30,y+.09f,-60+side*8.45f),new(46,y+.09f,-60+side*8.45f),.15f,glow);
            }
            Box(new(44.3f,y-.22f,-60),new(4.4f,.45f,18),panel,true);
            Box(new(46.45f,y+.62f,-60),new(.14f,1.25f,18),glass,true);
            VerticalLift.Create(transform,Point(new(39,0,-60)),y,Quaternion.identity,
                "Veyr concourse","Observation gallery",requiresStreamedGround:false);
            Label(new(39,3.9f,-62.1f),"GRAVITIC ELEVATOR",6.8f,.72f);
            Console(new(43,0,-64.7f),"LOCAL GRAVITY",()=>
                GameState.ShowBanner("Veyr gravity grid · Galley deck synchronized",4),4.4f);
        }

        void CryogenicArchive(VeyrShip vessel)
        {
            Room(new Vector3(0,0,85),93,57,11,"HUMAN CRYOGENIC ARCHIVE");
            var vapor=Tint(art.metalDark,new Color(.10f,.24f,.36f),new Color(.045f,.17f,.27f));
            var skin = new Material[6];
            Color[] tones={new(.42f,.27f,.20f),new(.27f,.15f,.11f),new(.64f,.43f,.34f),
                new(.25f,.36f,.49f),new(.45f,.51f,.56f),new(.14f,.18f,.24f)};
            for(int i=0;i<skin.Length;i++) skin[i]=Tint(art.metalDark,tones[i],tones[i]*.25f);
            for(int bank=0;bank<10;bank++)
            {
                int side=bank<5?-1:1;
                float x=side*(8+bank%5*7.9f);
                for(int slot=0;slot<15;slot++)
                {
                    float z=64+slot*3.02f;
                    int variant=(slot+bank+(int)vessel)%3;
                    Vector3 at=new(x,variant==2?3.35f:0,z);
                    Pod(at,bank*15+slot,variant,skin,vapor);
                    if(variant==2) Pod(at+Vector3.up*2.7f,150+bank*15+slot,0,skin,vapor);
                }
                Box(new(x,1.05f,84.6f),new(1.61f,2.1f,44),vapor,true);
                Beam(new(x,5.85f,62),new(x,5.85f,106),.25f,glow);
            }
            for(int row=0;row<6;row++)
            {
                int address=row;
                Console(new(row%2==0?-3.3f:3.3f,0,64+row*7.3f),"PRESERVATION MONITOR "+(row+1),
                    ()=>GameState.ShowBanner($"Archive station {address+1:00} · Pulse trace stable · Origin record restricted",5),3.25f);
            }
            Label(new(0,8.4f,58),"PRESERVATION WING",14,2);
            for(int i=0;i<3;i++) EdgeLight(new Vector3(0,8,70+i*15),ShipColors[(int)vessel],1500,27);
            AlienWorker(new Vector3(-3.5f,0,104),1);
        }

        void Pod(Vector3 at,int id,int variant,Material[] skin,Material vapor)
        {
            pods++;
            var rot=variant==1?Quaternion.Euler(90,0,0):Quaternion.identity;
            Vector3 center=at+Vector3.up*(variant==1?1.28f:1.31f);
            void Part(Vector3 delta,Vector3 size,Material material)=>Box(center+rot*delta,size,material,false,rot);
            Part(new(0,0,.40f),new(1.12f,2.6f,.35f),vapor);
            for(int side=-1;side<=1;side+=2)
            {
                Part(new(side*.49f,0,0),new(.13f,2.48f,.75f),panel);
                Part(new(side*.50f,.39f,-.39f),new(.06f,.48f,.04f),glow);
                Part(new(side*.16f,-.47f,.10f),new(.20f,.49f,.22f),skin[3+id%3]);
            }
            Part(new(0,.18f,.10f),new(.50f,.65f,.29f),skin[3+(id+1)%3]);
            Part(new(0,.68f,.05f),new(.28f+(id%4)*.022f,.30f,.27f),skin[id%3]);
            Part(new(0,.85f,.02f),new(.31f,.10f,.27f),id%4==0?skin[4]:black);
            Part(new(0,0,-.36f),new(.93f,2.23f,.095f),glass);
            Part(new(0,1.23f,.03f),new(1.18f,.18f,.91f),vapor);
            Part(new(0,-1.23f,.03f),new(1.18f,.18f,.91f),vapor);
        }

        void Room(Vector3 c,float width,float depth,float height,string title)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Box(c+new Vector3(side*width*.5f,height*.5f,0),new(.52f,height,depth),panel,true);
                Box(c+new Vector3(side*(width+5)*.25f,height*.5f,-depth*.5f),new((width-5)*.5f,height,.54f),panel,true);
                Box(c+new Vector3(side*width*.26f,2.9f,-depth*.5f-.31f),new(width*.39f,.13f,.07f),glow);
            }
            Box(c+new Vector3(0,height*.5f,depth*.5f),new(width,height,.58f),panel,true);
            Box(c+new Vector3(0,3.3f,-depth*.5f),new(5.2f,.71f,.72f),panel,true);
            Label(c+new Vector3(0,4.15f,-depth*.5f-.35f),title,Mathf.Min(16,width*.55f),.97f);
        }

        void Desk(Vector3 at,int variant)
        {
            screens++;
            Box(at+new Vector3(0,.91f,0),new(2.55f,.18f,.97f),panel,true);
            Box(at+new Vector3(0,.48f,.14f),new(2.35f,.93f,.57f),black,true);
            var rot=Quaternion.Euler(-12,0,0);
            Box(at+new Vector3(0,1.43f,.30f),new(1.19f,.63f,.085f),black,false,rot);
            Box(at+new Vector3(0,1.43f,.246f),new(1.11f,.54f,.026f),variant%4==0?accent:glow,false,rot);
            for(int i=0;i<4;i++)
                Box(at+new Vector3(-.33f+i*.19f,1.43f+(i%3)*.045f,.208f),new(.125f,.13f+(i%3)*.026f,.041f),black,false,rot);
            Box(at+new Vector3(0,1.026f,-.21f),new(.52f,.06f,.19f),accent);
        }

        void Server(Vector3 at,int index,float height=3.45f)
        {
            Box(at+Vector3.up*height*.5f,new(1.47f,height,1.23f),black,true);
            for(int i=0;i<8;i++)
            {
                Box(at+new Vector3(0,.35f+i*(height-.67f)/8,-.63f),new(1.31f,.19f,.084f),panel);
                Box(at+new Vector3((i%3)*.23f-.39f,.36f+i*(height-.67f)/8,-.687f),
                    new(.16f,.042f,.04f),(index+i)%5==0?accent:glow);
            }
        }

        void Core(Vector3 at,float r,string title)
        {
            if(!animatedCore)
            {
                var root=new GameObject("Suspended sphere").transform;
                root.SetParent(transform,false);
                root.position=Point(at);
                animatedCore=root;
                var lattice=new Megacity.Batches(root,"Core lattice",meshes);
                for(int y=-4;y<=4;y++)
                {
                    float h=y*r*.22f;
                    float radius=Mathf.Sqrt(r*r-h*h);
                    for(int i=0;i<20;i++)
                    {
                        var turn=Quaternion.Euler(0,i*18+y*7,0);
                        lattice.Box(Point(at)+turn*new Vector3(0,h,radius),turn,new(radius*.32f,.13f,.19f),glow);
                    }
                }
                lattice.Build();
            }
            else
            {
                for(int i=0;i<12;i++)
                {
                    var rot=Quaternion.Euler(0,i*30,0);
                    Box(at+rot*Vector3.forward*r,new(r*.51f,.22f,.17f),glow,false,rot);
                }
            }
            Box(at+Vector3.down*(r+1.34f),new(r*2.14f,.48f,r*1.96f),panel,true);
            Label(at+new Vector3(0,-r*.88f,-r-.42f),title,11,1);
        }

        void Arch(float x,float z,float width,float h,Material line)
        {
            Vector3 from=new(x-width,.52f,z);
            for(int i=1;i<=7;i++)
            {
                float a=Mathf.PI*(1-i/7f);
                var to=new Vector3(x+Mathf.Cos(a)*width,.52f+Mathf.Sin(a)*h,z);
                Beam(from,to,.48f,panel);
                Beam(from+Vector3.back*.32f,to+Vector3.back*.32f,.12f,line);
                from=to;
            }
        }

        void Console(Vector3 at,string label,Action action,float labelWidth=4)
        {
            Box(at+new Vector3(0,.5f,0),new(1.14f,1,.67f),panel,true);
            Box(at+new Vector3(0,1.05f,-.07f),new(.98f,.15f,.44f),glow);
            Label(at+new Vector3(0,1.88f,-.42f),label,labelWidth,.53f);
            terminals.Add(new Terminal { position=Point(at+new Vector3(0,.35f,-.59f)),label=label,activate=action });
        }

        internal string Interact(Vector3 at,bool pressed)
        {
            Terminal selected=null;
            float limit=2.15f*2.15f;
            foreach(var candidate in terminals)
            {
                float squared=(at-candidate.position).sqrMagnitude;
                if(squared>=limit)continue;
                selected=candidate;
                limit=squared;
            }
            if(selected==null)return null;
            if(pressed)selected.activate();
            return "E / Y · "+selected.label;
        }

        void AddWorker(Vector3 at,string id,string title,bool task,int variant=0)
        {
            var catalog=CharacterCatalog.Instance;
            var actor=catalog?catalog.Spawn(id,Point(at),Quaternion.identity,transform):null;
            if(!actor)return;
            actor.name=title;
            var root=actor.transform;
            foreach(var body in actor.GetComponentsInChildren<Collider>()) body.enabled=false;
            foreach(var animator in actor.GetComponentsInChildren<Animator>()) animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
            Transform badge=null;
            if(id=="cyborg")
            {
                if(borgBadges==null)
                {
                    Color[] colors={new(.15f,.62f,1),new(1,.22f,.14f),new(.66f,.31f,1),new(1,.62f,.15f),new(.14f,1,.69f)};
                    borgBadges=new Material[colors.Length];
                    for(int i=0;i<colors.Length;i++) borgBadges[i]=Tint(art.neonCyan,colors[i],colors[i]*1.15f);
                }
                int assignment=title=="Security Borg"?1:variant%borgBadges.Length;
                Material uniform=borgBadges[assignment];
                badge=LiveBox(title+" designation",at+new Vector3(0,1.28f,.22f),new(.35f,.22f,.13f),uniform,false);
                badge.SetParent(root,true);
                (Vector3 position,Vector3 scale) accessory=assignment switch
                {
                    0 => (new(.34f,1.08f,.11f),new(.2f,.42f,.24f)),
                    1 => (new(.31f,1.49f,0),new(.42f,.20f,.36f)),
                    2 => (new(0,1.64f,.2f),new(.29f,.16f,.15f)),
                    3 => (new(0,1.02f,-.25f),new(.42f,.62f,.24f)),
                    _ => (new(.28f,1.64f,-.18f),new(.10f,.65f,.10f))
                };
                var gear=LiveBox(title+" rig",at+accessory.position,accessory.scale,uniform,false);
                gear.SetParent(root,true);
            }
            workers.Add(new Worker {root=root,task=badge,animator=actor.GetComponentInChildren<Animator>(),station=Point(at),phase=workers.Count*1.36f+(task?0:3)});
        }

        void AlienWorker(Vector3 at,int variant)
        {
            string[] breeds={"Vorax","Syleth","Kranos","Zephra","Thrax","Vexa"};
            string[] jobs={"guard","navigator","engineer","diplomat","medical specialist","scientist"};
            int breed=variant%breeds.Length;
            Vector3 origin=Point(at);
            var root=new GameObject(breeds[breed]+" "+jobs[breed]).transform;
            root.SetParent(transform,false);
            root.position=origin;
            float height=1.8f+breed*.14f;
            void Part(Vector3 offset,Vector3 size,Material mat)
            {
                var item=LiveBox("Articulated Veyr silhouette",at+offset,size,mat,false);
                item.SetParent(root,true);
            }
            Part(new(0,height*.62f,0),new(.61f+breed*.045f,.68f,.43f), panel);
            Part(new(0,height*.91f,0),new(.36f+breed*.04f,.46f,.38f),black);
            Part(new(0,height*.94f,.21f),new(.35f,.075f,.095f),breed%2==0?glow:accent);
            for(int side=-1;side<=1;side+=2)
            {
                Part(new(side*.4f,height*.64f,0),new(.15f,.63f,.15f),black);
                Part(new(side*.21f,height*.26f,0),new(.22f,height*.54f,.24f),black);
                Part(new(side*.14f,height*.91f+.29f,-.06f),new(.075f,.25f+breed*.047f,.135f),panel);
            }
            workers.Add(new Worker{root=root,station=origin,phase=variant*.71f});
        }

        void Update()
        {
            if(animatedCore) animatedCore.Rotate(Vector3.up,Time.deltaTime*12,Space.World);
            if(blastDoor)
            {
                var target=Point(new(0,shutterOpen?5.16f:1.65f,-32.7f));
                blastDoor.position=Vector3.MoveTowards(blastDoor.position,target,Time.deltaTime*2.7f);
            }
            if(Time.time<effectTick || !GameBootstrap.Instance.Player)return;
            effectTick=Time.time+.12f;
            Vector3 focus=GameBootstrap.Instance.Player.transform.position;
            foreach(var d in workers)
            {
                if(!d.root || (d.station-focus).sqrMagnitude>55*55)continue;
                float phase=Time.time*.32f+d.phase;
                var offset=new Vector3(Mathf.Sin(phase)*.42f,0,Mathf.Sin(phase*.66f)*.19f);
                var pos=d.station+offset;
                d.root.position=pos;
                d.root.rotation=Quaternion.Euler(0,Mathf.Sin(phase)*23,0);
                if(d.task) d.task.localRotation=Quaternion.Euler(0, Time.time*17+d.phase*14,0);
                if(d.animator && d.animator.runtimeAnimatorController)
                    d.animator.SetFloat("Speed",Mathf.Abs(Mathf.Cos(phase))*.34f);
            }
        }

        Vector3 Point(Vector3 local)=>transform.position+local;
        void Begin(string label)
        {
            var group=new GameObject(label).transform;
            group.SetParent(transform,false);
            batch=new Megacity.Batches(group,label,meshes);
        }
        void End()=>batch.Build();

        void Box(Vector3 position,Vector3 size,Material mat,bool solid=false,Quaternion rotation=default)
        {
            if(rotation==default)rotation=Quaternion.identity;
            batch.Box(Point(position),rotation,size,mat);
            if(!solid)return;
            var shape=new GameObject("Shell collision").transform;
            shape.SetParent(transform,false);
            shape.localPosition=position;
            shape.localRotation=rotation;
            shape.gameObject.AddComponent<BoxCollider>().size=size;
        }

        Transform LiveBox(string title,Vector3 pos,Vector3 size,Material mat,bool solid)
        {
            var go=new GameObject(title).transform;
            go.SetParent(transform,false);
            go.localPosition=pos;
            go.localScale=size;
            go.gameObject.AddComponent<MeshFilter>().sharedMesh=art.cube;
            go.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            if(solid)go.gameObject.AddComponent<BoxCollider>();
            return go;
        }

        void Beam(Vector3 first,Vector3 end,float width,Material mat)
        {
            Vector3 axis=end-first;
            if(axis.sqrMagnitude<.0001f)return;
            Box((first+end)*.5f,new(width,width,axis.magnitude),mat,false,Quaternion.LookRotation(axis));
        }

        Material Tint(Material template,Color pigment,Color emission)
        {
            var material=new Material(template){enableInstancing=true};
            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",pigment);
            if(material.HasProperty("_EmissiveColor"))material.SetColor("_EmissiveColor",emission);
            if(material.HasProperty("_UnlitColor"))material.SetColor("_UnlitColor",emission);
            materials.Add(material);
            return material;
        }

        void Label(Vector3 at,string title,float width,float height,bool illuminated=false)
        {
            var font=PixelFont.CreateTexture(title,Color.white,Color.clear,4);
            var material=new Material(art.hologram){name=title};
            material.SetTexture("_UnlitColorMap",font);
            material.SetColor("_UnlitColor",illuminated ? new Color(.51f,1.65f,1.58f) : new Color(.69f,1.04f,1.12f));
            textures.Add(font);
            materials.Add(material);
            // One oriented panel keeps the lettering legible from the approach.
            var quad=new Mesh {name="Secure terminal label"};
            quad.vertices=new[] {new Vector3(-width/2,-height/2,0),new Vector3(width/2,-height/2,0),
                new Vector3(width/2,height/2,0),new Vector3(-width/2,height/2,0)};
            quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            quad.triangles=new[]{0,2,1,0,3,2};
            quad.RecalculateBounds();
            quad.UploadMeshData(true);
            meshes.Add(quad);
            var label=new GameObject(title).transform;
            label.SetParent(transform,false);
            label.localPosition=at;
            label.gameObject.AddComponent<MeshFilter>().sharedMesh=quad;
            label.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        }

        void EdgeLight(Vector3 position,Color color,float strength,float range)
        {
            var mount=new GameObject("Sector lighting").transform;
            mount.SetParent(transform,false);
            mount.localPosition=position;
            var light=mount.gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=color;
            light.range=range;
            light.intensity=strength;
            light.shadows=LightShadows.None;
        }

        void AddProfile(Color color)
        {
            var volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=90;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile=profile;
            var visual=profile.Add<VisualEnvironment>();
            visual.skyType.Override(0);
            var fog=profile.Add<Fog>();
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(false);
            fog.colorMode.Override(FogColorMode.ConstantColor);
            fog.color.Override(Color.Lerp(new Color(.009f,.018f,.039f),color*.1f,.2f));
            fog.baseHeight.Override(transform.position.y-60);
            fog.maximumHeight.Override(transform.position.y+40);
            fog.meanFreePath.Override(121);
        }

        void OnDestroy()
        {
            foreach(var mesh in meshes)if(mesh)Destroy(mesh);
            foreach(var material in materials)if(material)Destroy(material);
            foreach(var texture in textures)if(texture)Destroy(texture);
            if(!profile)return;
            foreach(var effect in profile.components)Destroy(effect);
            Destroy(profile);
        }
    }
}

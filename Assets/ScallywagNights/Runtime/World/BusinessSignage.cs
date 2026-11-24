using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // Exterior-only fit-out. The existing store owns all doors, furnishings, staff, services and audio.
    internal sealed class BusinessSignage : MonoBehaviour
    {
        internal enum Style { Painted, Channel, Neon, Acrylic, Metal, Wood, Blade, Awning, Window, Vintage, Roof, Hologram, Led, Marquee, Damaged }
        static readonly Dictionary<string,Style> choices=new();
        static readonly Dictionary<int,Material> materials=new();
        static readonly HashSet<BusinessSignage> active=new();
        static MarinaGeometry geometry;
        static Font font;
        static Texture2D fontAtlas;
        static bool fontDirty;
        readonly List<Mesh> meshes=new();
        readonly List<(Mesh mesh,string name,float width,float height)> lettering=new();
        readonly List<Renderer> animated=new();
        Style style;float phase;
        readonly List<Renderer> bulbs=new();
        MaterialPropertyBlock pulse;
        internal Style SignStyle=>style;
        internal static bool PilotOnly=false;
        internal static bool PilotEligible(StoreData data)
        {
            if(!PilotOnly)return true;
            var anchor=WorldData.Load().stores.First(s=>s.id=="calle-ocho-1");
            return new Vector2(data.origin[0]-anchor.origin[0],data.origin[1]-anchor.origin[1]).sqrMagnitude<70*70;
        }
        static uint Hash(string text){uint value=2166136261;foreach(char c in text)value=(value^c)*16777619;return value;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            if(font)Font.textureRebuilt-=Rebuilt;
            foreach(var material in materials.Values)if(material)Object.Destroy(material);
            materials.Clear();choices.Clear();active.Clear();geometry?.Dispose();geometry=null;if(fontAtlas)Object.Destroy(fontAtlas);fontAtlas=null;font=null;fontDirty=false;
        }
        static void Rebuilt(Font changed){if(changed==font)fontDirty=true;}
        static void Prepare()
        {
            geometry??=new MarinaGeometry();
            if(!font)
            {
                font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                font.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 $-.'&/+:()",80,FontStyle.Normal);
                Font.textureRebuilt+=Rebuilt;
                RefreshFontAtlas();
            }
            if(choices.Count>0)return;
            var selected=new List<StoreData>();
            foreach(var data in WorldData.Load().stores.OrderBy(s=>s.id,System.StringComparer.Ordinal))
            {
                var options=Options(data);uint hash=Hash(data.id);int index=(int)(hash%(uint)options.Length);var choice=options[index];
                for(int attempt=0;attempt<options.Length;attempt++)
                {
                    bool duplicate=selected.Any(s=>choices[s.id]==choice&&
                        new Vector2(s.origin[0]-data.origin[0],s.origin[1]-data.origin[1]).sqrMagnitude<24*24);
                    if(!duplicate)break;choice=options[(index+attempt+1)%options.Length];
                }
                choices[data.id]=choice;selected.Add(data);
            }
        }
        static void RefreshFontAtlas()
        {
            var source=font.material.mainTexture;if(!source)return;
            var target=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var previous=RenderTexture.active;
            var image=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false,true){name="White storefront glyph mask",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            try{Graphics.Blit(source,target);RenderTexture.active=target;image.ReadPixels(new Rect(0,0,source.width,source.height),0,0);image.Apply();}
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
            var pixels=image.GetPixels32();for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,pixels[i].a);
            image.SetPixels32(pixels);image.Apply();
            var old=fontAtlas;fontAtlas=image;
            foreach(var material in materials.Values)if(material&&material.name.StartsWith("Store lettering"))material.SetTexture("_UnlitColorMap",fontAtlas);
            if(old)Object.Destroy(old);
        }
        static Style[] Options(StoreData data)
        {
            if(data.id.StartsWith("skycity/",System.StringComparison.Ordinal))return data.category=="nightclub"?new[]{Style.Neon,Style.Channel,Style.Marquee}:new[]{Style.Channel,Style.Acrylic,Style.Metal};
            if(data.id.StartsWith(SkyportTower.StorePrefix))return new[]{Style.Channel,Style.Acrylic};
            if(data.zone==6)return new[]{Style.Painted,Style.Metal,Style.Painted,Style.Blade};
            if(data.category=="nightclub")return new[]{Style.Neon,Style.Channel,Style.Neon,Style.Marquee};
            if(data.category=="barber")return data.zone==3?new[]{Style.Painted,Style.Damaged,Style.Vintage}:new[]{Style.Painted,Style.Vintage,Style.Blade,Style.Neon};
            if(data.category=="tattoo")return new[]{Style.Neon,Style.Metal,Style.Window,Style.Painted};
            if(data.category is "garage" or "motorcycle" or "boxing" or "laundry")return new[]{Style.Painted,Style.Metal,Style.Damaged,Style.Blade,Style.Roof};
            if(data.zone==3)return new[]{Style.Damaged,Style.Painted,Style.Wood,Style.Vintage,Style.Neon};
            if(data.zone==5)return new[]{Style.Painted,Style.Awning,Style.Wood,Style.Vintage,Style.Blade,Style.Neon};
            if(data.zone==1&&data.category is "boutique" or "sneaker" or "jewelry")return new[]{Style.Metal,Style.Channel,Style.Metal,Style.Acrylic};
            if(data.category is "cyberclinic" or "robotics" or "electronics")return new[]{Style.Acrylic,Style.Channel,Style.Hologram,Style.Led};
            if(data.category=="convenience")return new[]{Style.Vintage,Style.Acrylic,Style.Painted,Style.Window};
            if(data.zone==4)return new[]{Style.Metal,Style.Channel,Style.Awning,Style.Neon};
            return new[]{Style.Painted,Style.Channel,Style.Neon,Style.Acrylic,Style.Blade,Style.Awning,Style.Vintage,Style.Led,Style.Roof};
        }
        internal static BusinessSignage Build(Transform store,StoreData data,float width,float ceiling,float fasciaTop)
        {
            Prepare();var go=new GameObject("Business signage · "+data.name);go.transform.SetParent(store,false);
            var sign=go.AddComponent<BusinessSignage>();sign.style=choices.TryGetValue(data.id,out var choice)?choice:Options(data)[(int)(Hash(data.id)%(uint)Options(data).Length)];
            sign.phase=Hash(data.id)%1000*.013f;active.Add(sign);sign.Construct(data,width,ceiling,fasciaTop);return sign;
        }
        Material Finish(int key,Color color,bool glow=false,bool wood=false)
        {
            if(materials.TryGetValue(key,out var found)&&found)return found;
            var m=new Material(Shader.Find(glow?"HDRP/Unlit":"HDRP/Lit")){name="Business sign finish "+key,enableInstancing=true};
            if(glow)m.SetColor("_UnlitColor",color);else{m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",wood?0:.55f);m.SetFloat("_Smoothness",wood?.25f:.48f);}
            if(wood)
            {
                var grain=Resources.Load<Texture2D>("Housing/Surfaces/oak_veneer_01_color");
                if(grain){m.SetTexture("_BaseColorMap",grain);m.SetTextureScale("_BaseColorMap",new Vector2(2,.5f));}
            }
            HDMaterial.ValidateMaterial(m);materials[key]=m;return m;
        }
        Material Ink(Color color,bool luminous)
        {
            int key=1000+(int)style*10+Mathf.RoundToInt(color.r*3)+Mathf.RoundToInt(color.g*2);
            if(materials.TryGetValue(key,out var existing)&&existing)return existing;
            var material=new Material(Shader.Find("HDRP/Unlit")){name="Store lettering · "+style,enableInstancing=true};
            material.SetTexture("_UnlitColorMap",fontAtlas);material.SetColor("_UnlitColor",color*(luminous?3:1));
            material.SetFloat("_AlphaCutoffEnable",1);material.SetFloat("_AlphaCutoff",.35f);material.EnableKeyword("_ALPHATEST_ON");material.SetFloat("_DoubleSidedEnable",1);HDMaterial.ValidateMaterial(material);
            materials[key]=material;return material;
        }
        Transform Part(string label,Vector3 p,Vector3 size,Material material,Mesh shape=null)
            =>geometry.Part(transform,label,shape?shape:geometry.Round,p,size,material);
        void Text(string text,Vector3 p,float width,float height,Color color,bool luminous,float yaw=0)
        {
            var go=new GameObject("Lettering · "+text);go.transform.SetParent(transform,false);go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var mesh=new Mesh{name="Store identity · "+text};meshes.Add(mesh);WriteGlyphs(mesh,text,width,height);lettering.Add((mesh,text,width,height));
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=Ink(color,luminous);renderer.shadowCastingMode=ShadowCastingMode.Off;
            if(style is Style.Marquee or Style.Hologram or Style.Neon or Style.Damaged)animated.Add(renderer);
        }
        static void WriteGlyphs(Mesh mesh,string text,float width,float height)
        {
            text=PixelFont.Plain(text);var points=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();float cursor=0,minY=0,maxY=0;
            foreach(char c in text)
            {
                if(!font.GetCharacterInfo(c,out var glyph,80))continue;
                int n=points.Count;points.Add(new Vector3(cursor+glyph.minX,glyph.minY,0));points.Add(new Vector3(cursor+glyph.minX,glyph.maxY,0));points.Add(new Vector3(cursor+glyph.maxX,glyph.maxY,0));points.Add(new Vector3(cursor+glyph.maxX,glyph.minY,0));
                uv.Add(glyph.uvBottomLeft);uv.Add(glyph.uvTopLeft);uv.Add(glyph.uvTopRight);uv.Add(glyph.uvBottomRight);indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});cursor+=glyph.advance;minY=Mathf.Min(minY,glyph.minY);maxY=Mathf.Max(maxY,glyph.maxY);
            }
            float scale=Mathf.Min(width/Mathf.Max(1,cursor),height/Mathf.Max(1,maxY-minY));
            for(int i=0;i<points.Count;i++)points[i]=new Vector3((points[i].x-cursor/2)*scale,(points[i].y-(minY+maxY)/2)*scale,0);
            mesh.Clear();mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();mesh.RecalculateNormals();
        }
        void Construct(StoreData data,float width,float ceiling,float top)
        {
            float h=Mathf.Clamp(top-ceiling-.12f,.35f,.75f);float y=(ceiling+top)/2;float w=Mathf.Min(width-.5f,12);
            bool luxury=data.zone is 1 or 4;bool worn=data.zone==3;
            Color text=luxury?new Color(.90f,.78f,.52f):data.zone==5?new Color(.96f,.83f,.57f):new Color(.7f,.94f,1);
            var dark=Finish(1,new Color(.026f,.034f,.044f));var metal=Finish(2,new Color(.45f,.49f,.53f));var wood=Finish(3,new Color(.22f,.10f,.045f),false,true);
            var paint=Finish(20+data.zone,data.zone==5?new Color(.15f,.33f,.32f):worn?new Color(.22f,.20f,.16f):new Color(.045f,.065f,.08f),false,true);
            bool board=style is Style.Painted or Style.Wood or Style.Acrylic or Style.Vintage or Style.Damaged or Style.Led or Style.Marquee;
            if(board)
            {
                Part(style+" sign housing",new Vector3(0,y,-.24f),new Vector3(w,h+.08f,.12f),style==Style.Wood?wood:style==Style.Painted?paint:dark);
                foreach(int side in new[]{-1,1})geometry.Bar(transform,"Sign wall standoff",new Vector3(side*w*.42f,y,-.22f),new Vector3(side*w*.42f,y,.03f),.035f,metal);
            }
            switch(style)
            {
                case Style.Roof:
                    float rise=top+.75f;
                    Part("Rooftop identity backing",new Vector3(0,rise,-.05f),new Vector3(w,.85f,.10f),dark);
                    foreach(int side in new[]{-1,1})
                        geometry.Bar(transform,"Rooftop steel sign support",new Vector3(side*w*.36f,top,-.01f),new Vector3(side*w*.36f,rise-.15f,-.01f),.045f,metal);
                    Text(data.name,new Vector3(0,rise,-.12f),w-.25f,.62f,text,true);break;
                case Style.Blade:
                    float x=-width/2+.5f;
                    geometry.Bar(transform,"Blade sign steel bracket",new Vector3(x,top+.15f,0),new Vector3(x,top+.15f,-1.15f),.04f,metal);
                    Part("Double sided hanging sign",new Vector3(x,ceiling+.1f,-.7f),new Vector3(.10f,1.0f,.95f),paint);
                    Text(data.name,new Vector3(x+.065f,ceiling+.1f,-.7f),.82f,.75f,text,false,90);
                    Text(data.name,new Vector3(x-.065f,ceiling+.1f,-.7f),.82f,.75f,text,false,-90);break;
                case Style.Awning:
                    var canopy=Part("Woven storefront awning",new Vector3(0,ceiling+.15f,-.65f),new Vector3(width-.3f,.07f,1.35f),paint);canopy.localRotation=Quaternion.Euler(9,0,0);
                    Part("Awning fabric valance",new Vector3(0,ceiling-.02f,-1.31f),new Vector3(width-.3f,.34f,.04f),paint);
                    Text(data.name,new Vector3(0,ceiling-.02f,-1.35f),w,.26f,text,false);break;
                case Style.Window:
                    Text(data.name,new Vector3(width*.25f,2.05f,-.065f),Mathf.Max(1,width*.4f),.34f,text,false);
                    Text(data.category.ToUpperInvariant(),new Vector3(width*.25f,1.68f,-.065f),Mathf.Max(1,width*.4f),.16f,text,false);break;
                case Style.Hologram:
                    Part("Holographic projector rail",new Vector3(0,y-h*.6f,-.28f),new Vector3(w*.65f,.08f,.15f),metal);
                    Text(data.name,new Vector3(0,y,-.31f),w,h*.72f,new Color(.16f,.8f,1),true);break;
                default:
                    bool luminous=style is Style.Neon or Style.Channel or Style.Acrylic or Style.Vintage or Style.Led or Style.Marquee;
                    if(style is Style.Channel or Style.Metal)
                        for(int slice=0;slice<4;slice++)Text(data.name,new Vector3(0,y,-.11f-slice*.015f),w,h*.75f,text,slice==3&&luminous);
                    else Text(data.name,new Vector3(0,y,-.32f),w,h*.75f,text,luminous);
                    if(style is Style.Vintage or Style.Acrylic)Part("Backlit acrylic lower trim",new Vector3(0,y-h*.52f,-.31f),new Vector3(w,.035f,.035f),Finish(80+data.zone,text*.8f,true));
                    break;
            }
            if(style==Style.Marquee)
            {
                var lamp=Finish(180+data.zone,text*3,true);
                int columns=Mathf.Clamp(Mathf.CeilToInt(w/.30f),8,40);
                for(int edge=0;edge<2;edge++)for(int i=0;i<columns;i++)
                {
                    var bulb=Part("Chasing marquee lamp",new Vector3(Mathf.Lerp(-w*.48f,w*.48f,i/(float)(columns-1)),y+(edge==0?-1:1)*(h*.5f+.025f),-.325f),new Vector3(.045f,.045f,.03f),lamp);
                    bulbs.Add(bulb.GetComponent<Renderer>());
                }
            }
            if(data.category=="barber")BarberPole(new Vector3(width/2-.3f,1.85f,-.3f),metal);
            if(style==Style.Damaged)
            {
                var repair=Part("Patched sign corner",new Vector3(w*.42f,y-.08f,-.34f),new Vector3(.42f,h*.7f,.018f),metal);repair.localRotation=Quaternion.Euler(0,0,8);
                for(int i=0;i<3;i++)Part("Faded paint scratch",new Vector3(-w*.35f+i*.27f,y-h*.25f,-.335f),new Vector3(.18f,.012f,.005f),paint);
            }
        }
        void BarberPole(Vector3 p,Material metal)
        {
            Part("Traditional barber pole",p,new Vector3(.19f,.85f,.19f),Finish(91,Color.white),geometry.Cylinder);
            foreach(int side in new[]{-1,1})Part("Barber pole chrome cap",p+Vector3.up*side*.46f,new Vector3(.24f,.09f,.24f),metal,geometry.Cylinder);
            for(int band=0;band<14;band++)
            {
                float y=-.4f+band*.06f;float a=band*.85f;
                geometry.Bar(transform,"Barber pole helical stripe",p+new Vector3(Mathf.Cos(a)*.101f,y,Mathf.Sin(a)*.101f),p+new Vector3(Mathf.Cos(a+.85f)*.101f,y+.06f,Mathf.Sin(a+.85f)*.101f),.027f,Finish(92+band%2,band%2==0?new Color(.6f,.025f,.03f):new Color(.025f,.12f,.5f)));
            }
        }
        void LateUpdate()
        {
            if(fontDirty)
            {
                fontDirty=false;
                RefreshFontAtlas();
                foreach(var sign in active)if(sign)foreach(var label in sign.lettering)WriteGlyphs(label.mesh,label.name,label.width,label.height);
                foreach(var material in materials.Values)if(material&&material.HasProperty("_UnlitColorMap")&&material.name.StartsWith("Store lettering"))material.SetTexture("_UnlitColorMap",fontAtlas);
            }
            if(bulbs.Count>0)
            {
                pulse??=new MaterialPropertyBlock();int chase=Mathf.FloorToInt(Time.time*6+phase);
                for(int i=0;i<bulbs.Count;i++)if(bulbs[i])
                {
                    pulse.SetColor("_UnlitColor",bulbs[i].sharedMaterial.GetColor("_UnlitColor")*((i+chase)%5<2?.25f:1));
                    bulbs[i].SetPropertyBlock(pulse);
                }
            }
            if(animated.Count==0)return;
            float level=style==Style.Damaged?(Mathf.Sin(Time.time*2.3f+phase)>.95f?.2f:1):style==Style.Hologram?.75f+.12f*Mathf.Sin(Time.time+phase):1;
            foreach(var renderer in animated)if(renderer)renderer.forceRenderingOff=level<.3f;
        }
        void OnDestroy(){active.Remove(this);foreach(var mesh in meshes)if(mesh)Destroy(mesh);}
    }
}

using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.World;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.Characters
{
    internal sealed class CharacterCreator : MonoBehaviour
    {
        const int PreviewLayer = 31;
        readonly List<CharacterEntry> models = new();
        GameObject stage, preview;
        RenderTexture portrait;
        Transform previewAnchor;
        string selectedId, characterName, message;
        int modelIndex, tint;
        float scale, rotation;
        Vector2 rosterScroll;
        bool showRoster;
        int firstModel;
        static Texture2D artwork, knob, silhouette;
        static readonly Dictionary<Vector2Int, Texture2D> outlines = new();
        static readonly Color Cyan = new(.17f,.94f,1), Pink = new(1,.035f,.63f), Ink = new(.005f,.008f,.017f);
        static readonly Color[] Swatches = { new(.09f,.19f,.26f),new(.23f,.56f,.83f),new(.75f,.17f,.42f),new(.02f,.56f,.46f),new(.83f,.24f,.05f) };
        GUIStyle labels, centered, field, sliderThumb;
        readonly List<Material> previewMaterials = new();

        internal void Begin()
        {
            models.Clear();
            var catalog = CharacterCatalog.Instance;
            if (catalog) foreach (var entry in catalog.characters)
                if (CustomCharacters.IsBase(entry)) models.Add(entry);
            Select(null);
        }

        void Select(CustomCharacter profile)
        {
            selectedId = profile?.id;
            characterName = profile?.name ?? "";
            scale = CustomCharacters.Scale(profile);
            tint = profile?.tint ?? 0;
            modelIndex = profile == null ? 0 : Mathf.Max(0, models.FindIndex(entry => entry.id == profile.model));
            message = "";
            showRoster = false;
            firstModel = Mathf.Clamp(modelIndex - 2,0,Mathf.Max(0,models.Count-5));
            RebuildPreview();
        }

        void RebuildPreview()
        {
            if (preview) { preview.SetActive(false); Destroy(preview); }
            if (models.Count == 0) return;
            if (!stage)
            {
                stage = new GameObject("Character creator preview");
                stage.transform.position = new Vector3(0, 3000, 0);
                previewAnchor = stage.transform;
                portrait = new RenderTexture(560, 608, 24);
                var camera = new GameObject("Portrait camera").AddComponent<Camera>();
                camera.transform.SetParent(stage.transform, false);
                camera.transform.localPosition = new Vector3(0, 1.08f, 3.65f);
                camera.transform.localRotation = Quaternion.Euler(0, 180, 0);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.035f, .05f, .08f);
                camera.cullingMask = 1 << PreviewLayer;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 8f;
                camera.fieldOfView = 37f;
                camera.targetTexture = portrait;
                var hd = camera.gameObject.AddComponent<HDAdditionalCameraData>();
                hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
                hd.backgroundColorHDR = new Color(.014f, .019f, .036f, 1);
                BuildSet();
                AddPreviewLight("Portrait key", new Vector3(.7f, 2.2f, 2.4f), new Color(.83f,.88f,1), 120);
                AddPreviewLight("Magenta rim", new Vector3(1.45f,1.35f,-.25f),new Color(1,.025f,.41f),260);
                AddPreviewLight("Cyan rim", new Vector3(-1.4f,1.6f,-.15f),new Color(.04f,.73f,1),250);
            }
            var entry = models[modelIndex];
            preview = CharacterCatalog.Instance.Spawn(entry.id, previewAnchor.position, Quaternion.identity, previewAnchor);
            if (!preview) return;
            foreach (var child in preview.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = PreviewLayer;
            foreach (var collider in preview.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            UpdatePreview();
        }

        void BuildSet()
        {
            var art = WorldAssets.Instance;
            var pink = Glow(art.neonPink,"Portrait pink",new Color(1.9f,.022f,.64f));
            var blue = Glow(art.neonCyan,"Portrait cyan",new Color(.035f,.74f,1.5f));
            var windows = Glow(art.neonCyan,"Distant windows",new Color(.035f,.16f,.21f));

            SetPiece(PrimitiveType.Plane,"Rain-dark floor",new(0,-.251f,-1),new(.7f,1,.9f),art.storeFloor);
            SetPiece(PrimitiveType.Cylinder,"Display pedestal",new(0,-.164f,0),new(1.85f,.09f,1.85f),art.metalDark);
            SetPiece(PrimitiveType.Cylinder,"Cyan pedestal seam",new(0,-.101f,0),new(1.86f,.007f,1.86f),blue);
            SetPiece(PrimitiveType.Cylinder,"Pedestal face",new(0,-.064f,0),new(1.8f,.064f,1.8f),art.metalDark);
            for (int side=-1;side<=1;side+=2)
            {
                var band = SetPiece(PrimitiveType.Cube,"Magenta base lights",new(side*.48f,-.14f,.77f),new(.35f,.033f,.026f),pink);
                band.localRotation = Quaternion.Euler(0,side*-25,0);
            }
            var random = new System.Random(4321);
            for (int i=0;i<23;i++)
            {
                float x = -4+i*.36f, z = -3.6f+(float)random.NextDouble()*.6f;
                float h = .7f+(float)random.NextDouble()*3.3f;
                SetPiece(PrimitiveType.Cube,"Distant tower",new(x,h/2-.2f,z),new(.28f,h,.43f),art.metalDark);
                if (i%4 == 1)
                    SetPiece(PrimitiveType.Cube,"Skyline neon",new(x-.115f,h/2,z+.224f),new(.018f,h*.68f,.015f),i%8 == 1 ? blue : pink);
                for (float y=.25f;y<h-.4f;y+=.23f)
                    if (random.NextDouble()>.28)
                        SetPiece(PrimitiveType.Cube,"Distant window",new(x,y,z+.225f),new(.13f,.033f,.015f),windows);
            }
        }

        Material Glow(Material source, string label, Color color)
        {
            var material = new Material(source) { name = label };
            material.SetColor("_UnlitColor",color);
            previewMaterials.Add(material);
            return material;
        }

        Transform SetPiece(PrimitiveType type,string label,Vector3 position,Vector3 size,Material material)
        {
            var piece = GameObject.CreatePrimitive(type);
            piece.name = label;
            piece.layer = PreviewLayer;
            piece.GetComponent<Collider>().enabled = false;
            Destroy(piece.GetComponent<Collider>());
            piece.GetComponent<Renderer>().sharedMaterial = material;
            piece.transform.SetParent(stage.transform,false);
            piece.transform.localPosition = position;
            piece.transform.localScale = size;
            return piece.transform;
        }

        void AddPreviewLight(string lightName, Vector3 position, Color color, float lumens)
        {
            var light = new GameObject(lightName).AddComponent<Light>();
            light.transform.SetParent(stage.transform, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.lightUnit = LightUnit.Lumen;
            light.intensity = lumens;
            light.color = color;
            light.range = 6f;
            light.shadows = LightShadows.None;
            light.gameObject.AddComponent<HDAdditionalLightData>();
        }

        void UpdatePreview()
        {
            if (!preview) return;
            preview.transform.localScale = models[modelIndex].prefab.transform.localScale * scale;
            preview.transform.localRotation = Quaternion.Euler(0, rotation, 0);
            CustomCharacters.ApplyTint(preview, tint);
        }

        internal void Close()
        {
            if (stage) { stage.SetActive(false); Destroy(stage); }
            if (portrait) Destroy(portrait);
            foreach (var material in previewMaterials) Destroy(material);
            previewMaterials.Clear();
            stage = preview = null;
            portrait = null;
        }

        void OnDestroy() => Close();

        internal void Draw(System.Action back)
        {
            if (!artwork) artwork = Resources.Load<Texture2D>("NeonCharacterCreator");
            NeonMenu.BeginArtwork(artwork);
            EnsureStyles();
            NeonMenu.Fill(new Rect(185,175,696,700),Ink);
            NeonMenu.Fill(new Rect(916,201,558,608),Ink);
            if (portrait) GUI.DrawTexture(new Rect(916,201,558,608),portrait,ScaleMode.ScaleToFit);
            Frame(new Rect(913,198,564,614),new Color(.27f,.68f,.76f),18);
            if (!artwork) Label(new Rect(915,115,565,58),"CHARACTER CREATOR",Color.white,true,36);

            string profile = CustomCharacters.Find(selectedId)?.name ?? "NEW CHARACTER";
            if (Button(new Rect(205,186,660,52),profile,Cyan))
            {
                showRoster = !showRoster;
                rosterScroll = Vector2.zero;
            }
            Label(new Rect(808,187,54,48),showRoster ? "▴" : "▾",Cyan,true,29);
            Label(new Rect(209,253,200,33),"NAME  ///",Pink);
            var nameBox = new Rect(209,287,655,47);
            Frame(nameBox,new Color(.51f,.42f,.61f),8);
            GUI.SetNextControlName("CreatorCharacterName");
            characterName = GUI.TextField(new Rect(224,288,625,44),characterName,28,field);
            if (characterName.Length == 0 && GUI.GetNameOfFocusedControl() != "CreatorCharacterName")
                Label(new Rect(226,289,625,42),"ENTER CHARACTER NAME…",new Color(.64f,.69f,.78f));

            if (models.Count > 0)
            {
                Label(new Rect(209,345,320,32),"BASE MODEL  ///",Pink);
                DrawModels();
                int inches = Mathf.RoundToInt(models[modelIndex].heightCm * scale / 2.54f);
                Label(new Rect(209,471,220,37),"HEIGHT  ///",Pink);
                Label(new Rect(645,470,217,37),$"{inches / 12} ft {inches % 12} in",Color.white,false,21,TextAnchor.MiddleRight);
                float newScale = Slider(new Rect(209,504,655,31),scale,.85f,1.15f);
                Label(new Rect(209,545,320,35),"COLOR TINT  ///",Pink);
                int newTint = tint;
                for (int i=0;i<CustomCharacters.TintNames.Length;i++)
                {
                    var r = new Rect(209+i*133,584,123,67);
                    NeonMenu.Fill(new Rect(r.x+6,r.y+5,r.width-12,34),Swatches[i]);
                    if (Button(r,CustomCharacters.TintNames[i].ToUpperInvariant(),tint == i ? Cyan : new Color(.44f,.48f,.65f),
                            tint == i,17,TextAnchor.LowerCenter)) newTint = i;
                }
                Label(new Rect(209,665,370,37),"ROTATE PREVIEW  ///",Pink);
                Label(new Rect(588,665,278,37),"CONVENTIONAL HUMAN",Cyan,false,16,TextAnchor.MiddleRight);
                float newRotation = Slider(new Rect(209,696,655,31),rotation,-180,180);
                if (scale != newScale || tint != newTint || rotation != newRotation)
                {
                    scale = newScale;
                    tint = newTint;
                    rotation = newRotation;
                    UpdatePreview();
                }
                GUI.enabled = !string.IsNullOrWhiteSpace(characterName);
                if (Button(new Rect(205,752,307,46),"SAVE CHARACTER",Pink)) Save(false);
                if (Button(new Rect(548,752,320,46),"PLAY IN BRICKELL",Pink)) Save(true);
                GUI.enabled = true;
            }
            else Label(new Rect(209,355,645,48),"No playable base models are available.",Color.white);

            if (Button(new Rect(205,827,150,40),"‹  BACK",new Color(.59f,.66f,.78f))) back();
            Label(new Rect(370,825,495,43),message,Color.white);
            if (showRoster) DrawRoster();
        }

        void EnsureStyles()
        {
            if (labels != null) return;
            labels = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, clipping = TextClipping.Clip };
            centered = new GUIStyle(labels) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(2,2,2,6) };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 20, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(2,2,0,0) };
            foreach (var state in new[] { field.normal,field.hover,field.active,field.focused })
            {
                state.background = null;
                state.textColor = Color.white;
            }
            sliderThumb = new GUIStyle { fixedWidth = 24, fixedHeight = 28 };
            if (!knob) knob = NeonMenu.Mask(30,30,(x,y) =>
            {
                float radius = Vector2.Distance(new Vector2(x,y),new Vector2(14.5f,14.5f));
                return Mathf.Max(1-Mathf.SmoothStep(0,1,(Mathf.Abs(radius-9f)-.9f)/1.4f),
                    .35f*Mathf.Exp(-Mathf.Abs(radius-9f)*.36f));
            });
            if (!silhouette) silhouette = NeonMenu.Mask(44,44,(x,y) =>
            {
                float head = 1-Mathf.SmoothStep(0,1,(Vector2.Distance(new Vector2(x,y),new Vector2(21.5f,28))-9)/2);
                float torso = 1-Mathf.SmoothStep(0,1,(new Vector2((x-21.5f)*.57f,(y-6)*1.1f).magnitude-10)/2);
                return Mathf.Max(head,torso);
            });
        }

        void DrawModels()
        {
            int last = Mathf.Min(firstModel + 5,models.Count);
            if (Button(new Rect(209,391,48,61),"‹",Cyan,size:40)) ScrollModels(-1);
            if (Button(new Rect(817,391,48,61),"›",Cyan,size:40)) ScrollModels(1);
            for (int i=firstModel;i<last;i++)
            {
                var r = new Rect(275+(i-firstModel)*107,382,101,78);
                bool chosen = i == modelIndex;
                var color = chosen ? Pink : new Color(.43f,.49f,.65f);
                NeonMenu.DrawMask(new Rect(r.center.x-19,r.y+7,38,38),silhouette,chosen ? Pink : new Color(.58f,.67f,.79f));
                if (Button(r,models[i].displayName.ToUpperInvariant(),color,chosen,15,TextAnchor.LowerCenter) && i != modelIndex)
                {
                    modelIndex = i;
                    RebuildPreview();
                }
            }
        }

        void ScrollModels(int direction)
        {
            modelIndex = (modelIndex + direction + models.Count) % models.Count;
            firstModel = Mathf.Clamp(modelIndex - 2,0,Mathf.Max(0,models.Count-5));
            RebuildPreview();
        }

        void DrawRoster()
        {
            var list = new Rect(205,241,660,Mathf.Min(256,49+CustomCharacters.All.Count*43));
            NeonMenu.Fill(list,new Color(.014f,.019f,.037f));
            Frame(list,Cyan,8);
            var viewport = new Rect(list.x+8,list.y+4,list.width-16,list.height-8);
            rosterScroll = GUI.BeginScrollView(viewport,rosterScroll,new Rect(0,0,viewport.width-22,43*(CustomCharacters.All.Count+1)));
            if (Button(new Rect(2,2,viewport.width-26,38),"NEW CHARACTER",Cyan)) Select(null);
            int row = 1;
            foreach (var profile in CustomCharacters.All)
            {
                if (profile == null) continue;
                if (Button(new Rect(2,43*row++,viewport.width-26,38),profile.name,Cyan)) Select(profile);
            }
            GUI.EndScrollView();
        }

        float Slider(Rect rect,float value,float minimum,float maximum)
        {
            float newValue = GUI.HorizontalSlider(rect,value,minimum,maximum,GUIStyle.none,sliderThumb);
            float knobX = Mathf.Lerp(rect.x+12,rect.xMax-12,Mathf.InverseLerp(minimum,maximum,newValue));
            NeonMenu.Fill(new Rect(rect.x+2,rect.center.y-4,rect.width-4,8),new Color(.12f,.13f,.21f));
            NeonMenu.Fill(new Rect(rect.x+2,rect.center.y-4,knobX-rect.x-2,8),Pink);
            NeonMenu.DrawMask(new Rect(knobX-15,rect.center.y-15,30,30),knob,Pink);
            return newValue;
        }

        bool Button(Rect r,string text,Color color,bool selected = false,int size = 21,TextAnchor align = TextAnchor.MiddleCenter)
        {
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            Frame(r,GUI.enabled ? color : new Color(.31f,.26f,.37f),10);
            if (selected || hover) Frame(new Rect(r.x-2,r.y-2,r.width+4,r.height+4),new Color(color.r,color.g,color.b,.45f),12);
            Label(r,text,GUI.enabled ? Color.white : new Color(.46f,.43f,.53f),true,size,align);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        static void Frame(Rect rect,Color color,int bevel)
        {
            var size = new Vector2Int(Mathf.RoundToInt(rect.width),Mathf.RoundToInt(rect.height));
            if (!outlines.TryGetValue(size,out var outline))
            {
                outline = NeonMenu.Mask(size.x,size.y,(x,y) =>
                {
                    int dx = Mathf.Min(x,size.x-1-x), dy = Mathf.Min(y,size.y-1-y);
                    float edge = Mathf.Min(Mathf.Min(dx,dy),(dx+dy-bevel)*.7071f);
                    return 1-Mathf.SmoothStep(0,1,(Mathf.Abs(edge-1)-.6f)/1.15f);
                });
                outlines[size] = outline;
            }
            NeonMenu.DrawMask(rect,outline,color);
        }

        void Label(Rect r,string text,Color color,bool center=false,int size=21,TextAnchor alignment=TextAnchor.MiddleLeft)
        {
            var style = center ? centered : labels;
            style.alignment = alignment == TextAnchor.MiddleLeft && center ? TextAnchor.MiddleCenter : alignment;
            style.fontSize = size;
            style.normal.textColor = color;
            GUI.Label(r,text,style);
        }

        void Save(bool play)
        {
            selectedId = CustomCharacters.Save(selectedId, characterName, models[modelIndex], scale, tint);
            message = selectedId == null ? "Enter a name to save your character." : "Character saved.";
            if (play && selectedId != null) Story.MainMenu.Launch(selectedId, null);
        }
    }
}

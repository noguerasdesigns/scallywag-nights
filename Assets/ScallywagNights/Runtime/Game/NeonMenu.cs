using UnityEngine;

namespace ScallywagNights.Game
{
    internal sealed class NeonMenu
    {
        const float Width = 1672, Height = 941;
        static readonly Color Cyan = new(.02f,.92f,1);
        static readonly Color Red = new(1,.035f,.24f);
        static readonly Color Ink = new(.0014f,.0032f,.006f);
        static Texture2D art, plate, outline, activeOutline;
        static GUIStyle action, link, heading;
        readonly Rect[] rows = { new(106,330,443,66), new(106,420,443,66), new(106,510,443,66), new(106,600,443,66), new(106,690,443,66), new(106,780,443,66) };

        internal void Draw()
        {
            if (!art) art = Resources.Load<Texture2D>("NeonMiamiMenu");
            BeginArtwork(art);
            if (!art)
            {
                Label(new Rect(76,90,850,82),"SCALLYWAG NIGHTS",new Color(1,.04f,.76f),Heading);
                Label(new Rect(79,166,620,40),"MIAMI 2099",Cyan,Heading);
            }

            // Live buttons sit over the sample button artwork, leaving the title, frame and skyline visible.
            if (!plate) plate = Mask(128,96,(x,y) =>
                Mathf.SmoothStep(0,1,Mathf.Min(x/2f,Mathf.Min(y/2f,(95-y)/2f))) *
                (1-Mathf.SmoothStep(0,1,(x-108)/19f)));
            DrawMask(new Rect(61,300,618,560),plate,Ink);
        }

        internal static void BeginArtwork(Texture2D background)
        {
            float scale = Mathf.Min(Screen.width / Width, Screen.height / Height);
            GUI.matrix = Matrix4x4.identity;
            Fill(new Rect(0,0,Screen.width,Screen.height),Ink);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-Width*scale)*.5f,(Screen.height-Height*scale)*.5f,0),
                Quaternion.identity,new Vector3(scale,scale,1));
            if (background) GUI.DrawTexture(new Rect(0,0,Width,Height),background);
        }

        static GUIStyle Action => action ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter
        };
        static GUIStyle LinkStyle => link ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false
        };
        static GUIStyle Heading => heading ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft
        };
        internal static void Title(string label) => Label(new Rect(105,310,430,30),label,Cyan,LinkStyle);

        internal bool Button(int row,string label,bool enabled = true,bool danger = false,bool primary = false)
        {
            var r = rows[row];
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            var color = danger ? Red : Cyan;
            if (!enabled) color = new Color(.29f,.52f,.57f);
            bool selected = hover || (enabled && primary);
            if (!outline)
            {
                outline = ButtonMask(false);
                activeOutline = ButtonMask(true);
            }
            DrawMask(new Rect(r.x-16,r.y-16,r.width+32,r.height+32),selected ? activeOutline : outline,color);
            if (selected)
                Label(new Rect(r.x-34,r.y+17,34,42),"»",color,Action);
            Label(r,label,hover || (enabled && primary) ? Color.white : color,Action);
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            bool pressed = GUI.Button(r,GUIContent.none,GUIStyle.none);
            GUI.enabled = previous;
            return pressed;
        }

        internal static bool Link(Rect r,string text)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Label(r,text,hover ? Color.white : Cyan,LinkStyle);
            Fill(new Rect(r.x+8,r.yMax,r.width-16,1.5f),hover ? Cyan : new Color(.08f,.42f,.49f));
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        static Texture2D ButtonMask(bool active) => Mask(475,104,(x,y) =>
        {
            float horizontal = Mathf.Abs(x-237f) - 221.5f;
            float vertical = Mathf.Abs(y-51.5f) - 36;
            float diagonal = (horizontal+vertical+24)*.7071068f;
            float edge = Mathf.Max(horizontal,Mathf.Max(vertical,diagonal));
            float stroke = 1-Mathf.SmoothStep(0,1,(Mathf.Abs(edge)-(active ? 1.9f : 1.1f))/1.4f);
            if (!active) return stroke;
            float glow = .32f*Mathf.Exp(-Mathf.Abs(edge)*.18f);
            float tint = edge < 0 ? Mathf.Lerp(.10f,.28f,Mathf.Abs(y-51.5f)/36f) : 0;
            return Mathf.Max(stroke,glow+tint);
        });

        internal static Texture2D Mask(int width,int height,System.Func<int,int,float> opacity)
        {
            var texture = new Texture2D(width,height,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width*height];
            for (int y=0;y<height;y++)
            for (int x=0;x<width;x++)
                pixels[y*width+x] = new Color32(255,255,255,(byte)Mathf.RoundToInt(255*Mathf.Clamp01(opacity(x,y))));
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        internal static void DrawMask(Rect r,Texture2D texture,Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r,texture);
            GUI.color = previous;
        }

        internal static void Fill(Rect r,Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color = previous;
        }

        static void Label(Rect r,string value,Color color,GUIStyle style)
        {
            style.normal.textColor = color;
            GUI.Label(r,value,style);
        }

        static Vector2 settingsScroll;
        internal static void Settings()
        {
            GUILayout.BeginArea(new Rect(107,350,441,380));
            settingsScroll = GUILayout.BeginScrollView(settingsScroll);
            var style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            style.normal.textColor = Cyan;
            GUILayout.Label($"Look sensitivity  {GameState.Sensitivity:F2}",style);
            GameState.Sensitivity = GUILayout.HorizontalSlider(GameState.Sensitivity,.03f,.4f);
            GUILayout.Space(9);
            GUILayout.Label($"Volume  {Mathf.RoundToInt(GameState.Volume*100)}%",style);
            GameState.Volume = GUILayout.HorizontalSlider(GameState.Volume,0,1);
            GameState.InvertY = GUILayout.Toggle(GameState.InvertY,"Invert look Y");
            GameState.Invincible = GUILayout.Toggle(GameState.Invincible,"Invincible (you take no damage)");
            GameState.Gore = GUILayout.Toggle(GameState.Gore,"Blood and gore");
            GameState.ReduceFlashing = GUILayout.Toggle(GameState.ReduceFlashing,"Reduce flashing lights (clubs)");
            World.Realism.Enabled = GUILayout.Toggle(World.Realism.Enabled,"Realistic lighting (fog, reflections)");
            bool fullscreen = GUILayout.Toggle(Screen.fullScreen,"Fullscreen");
            if (fullscreen != Screen.fullScreen) Screen.fullScreen = fullscreen;
            GUILayout.Label("Graphics  " + QualitySettings.names[QualitySettings.GetQualityLevel()],style);
            GUILayout.BeginHorizontal();
            for (int i=0;i<QualitySettings.names.Length;i++)
                if (GUILayout.Button(QualitySettings.names[i],GUILayout.Height(30))) QualitySettings.SetQualityLevel(i,true);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            GUILayout.Label("Render scale",style);
            float previous = PlayerPrefs.GetFloat("renderScale",1);
            float scale = GUILayout.HorizontalSlider(previous,.5f,1f);
            if (Mathf.Abs(scale - previous) > .01f)
            {
                PlayerPrefs.SetFloat("renderScale",scale);
                GameBootstrap.ApplyRenderScale();
            }
            bool noir = GUILayout.Toggle(World.MiamiNoir.Enabled,"Miami Noir color grade");
            if (noir != World.MiamiNoir.Enabled) World.MiamiNoir.Enabled = noir;
            GUILayout.Space(10);
            CombatSettings.DrawSettings(style);
            if (GUI.changed) GameState.SaveSettings();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}

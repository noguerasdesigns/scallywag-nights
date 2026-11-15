// A tiny built-in 5x7 bitmap font, so signs (shop names, POLICE, UZER, club names) can be painted into
// textures without any font asset. Used by the editor texture generator and by runtime signs.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.World
{
    public static class PixelFont
    {
        const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789$-.'&";
        static readonly string[] Rows = {
            "0E11111F111111","1E11111E11111E","0E11101010110E","1E11111111111E","1F10101E10101F","1F10101E101010","0E11101711110F","1111111F111111","0E04040404040E","0702020202120C",
            "11121418141211","1010101010101F","111B1515111111","11191513111111","0E11111111110E","1E11111E101010","0E11111115120D","1E11111E141211","0F10100E01011E","1F040404040404",
            "1111111111110E","11111111110A04","1111111515150A","11110A040A1111","1111110A040404","1F01020408101F",
            "0E11131519110E","040C040404040E","0E11010204081F","1F02040201110E","02060A121F0202","1F101E0101110E","0608101E11110E","1F010204080808","0E11110E11110E","0E11110F01020C","040F140E051E04","0000001F000000","00000000000C0C","04040800000000","0C12140815120D" };

        const string Lower = "abcdefghijklmnopqrstuvwxyz";
        static readonly string[] LowerRows = { "00000E010F110F","1010161911111E","00000E1010110E","01010D1311110F","00000E111F100E","0609081C080808","000F11110F010E","10101619111111","04000C0404040E","0200060202120C","10101214181412","0C04040404040E","00001A15151111","00001619111111","00000E1111110E","00001E111E1010","00000D130F0101","00001619101010","00000E100E011E","08081C08080906","0000111111130D","00001111110A04","0000111115150A","0000110A040A11","000011110F010E","00001F0204081F" };

        public static int Width(string text, int scale) => text.Length * 6 * scale - scale;

        // Draws text with its bottom-left corner at (x, y); texture rows run bottom to top.
        public static void Draw(Color[] px, int W, int H, string text, int x, int y, int scale, Color c, bool keepCase = false)
        {
            text = keepCase ? StripAccents(text) : Plain(text);
            for (int k = 0; k < text.Length; k++)
            {
                string g; int li = Lower.IndexOf(text[k]), gi = Chars.IndexOf(char.ToUpperInvariant(text[k]));
                if (li >= 0) g = LowerRows[li]; else if (gi >= 0) g = Rows[gi]; else continue;
                for (int r = 0; r < 7; r++)
                {
                    int bits = System.Convert.ToInt32(g.Substring(r * 2, 2), 16);
                    for (int b = 0; b < 5; b++)
                    {
                        if ((bits & (1 << (4 - b))) == 0) continue;
                        for (int sy = 0; sy < scale; sy++) for (int sx = 0; sx < scale; sx++)
                        {
                            int X = x + (k * 6 + b) * scale + sx, Y = y + (6 - r) * scale + sy;
                            if (X >= 0 && X < W && Y >= 0 && Y < H) px[Y * W + X] = c;
                        }
                    }
                }
            }
        }

        // Upper case with accents removed (Café → CAFE), so every name can be drawn.
        public static string StripAccents(string text)
        {
            var d = (text ?? "").Normalize(System.Text.NormalizationForm.FormD); var sb = new System.Text.StringBuilder();
            foreach (var ch in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return sb.ToString().Replace('’', '\'');
        }

        public static string Plain(string text)
        {
            var d = (text ?? "").Normalize(System.Text.NormalizationForm.FormD); var sb = new System.Text.StringBuilder();
            foreach (var ch in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return sb.ToString().ToUpperInvariant().Replace('’', '\'');
        }

        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        public static Texture2D Texture(string text, Color fg, Color bg, int scale = 6, int pad = 2, bool keepCase = false)
        {
            string key = text + fg + bg + scale + keepCase;
            if (cache.TryGetValue(key, out var t) && t) return t;
            return cache[key] = CreateTexture(text, fg, bg, scale, pad, keepCase);
        }

        // Callers that destroy a texture with their streamed object must own a separate instance.
        public static Texture2D CreateTexture(string text, Color fg, Color bg, int scale = 6, int pad = 2, bool keepCase = false)
        {
            text = keepCase ? StripAccents(text) : Plain(text); int W = Width(text, scale) + pad * 2 * scale, H = (7 + pad * 2) * scale;
            var px = new Color[W * H]; for (int i = 0; i < px.Length; i++) px[i] = bg;
            Draw(px, W, H, text, pad * scale, pad * scale, scale, fg, keepCase);
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Sign " + text, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px); t.Apply(); return t;
        }
    }
}

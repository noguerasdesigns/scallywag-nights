using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace ScallywagNights.Game
{
    public partial class GameUI
    {
        [Serializable] sealed class AerialManifest { public AerialTile[] tiles; }
        [Serializable] sealed class AerialTile
        {
            public string file;
            public float[] bounds;
            public float minimumZoom;
        }

        bool aerialChecked;
        string aerialFolder, aerialLoaded, aerialPending;
        AerialTile[] aerialTiles;
        Task<byte[]> aerialRead;
        Texture2D aerialTexture;

        void DrawAtlasImagery(Rect viewport, Func<Vector3, Vector2> project)
        {
            if (Event.current.type != EventType.Repaint || mapMode != 0) return;
            if (!aerialChecked)
            {
                aerialChecked = true;
                aerialFolder = Path.Combine(Application.streamingAssetsPath, "Atlas");
                var manifest = Path.Combine(aerialFolder, "naip-manifest.json");
                if (File.Exists(manifest))
                    aerialTiles = JsonUtility.FromJson<AerialManifest>(File.ReadAllText(manifest))?.tiles;
            }
            if (aerialTiles == null) return;
            if (aerialRead?.IsCompleted == true)
            {
                if (aerialRead.IsFaulted) Debug.LogWarning("[atlas aerial] " + aerialRead.Exception.GetBaseException().Message);
                else
                {
                    if (aerialTexture) Destroy(aerialTexture);
                    aerialTexture = new Texture2D(2, 2) { wrapMode = TextureWrapMode.Clamp, name = "USGS NAIP map pilot" };
                    if (aerialTexture.LoadImage(aerialRead.Result, true)) aerialLoaded = aerialPending;
                }
                aerialRead = null;
            }

            Rect ScreenBounds(AerialTile tile)
            {
                float[] b = tile.bounds;
                var upper = project(new Vector3(b[0], 0, b[3]));
                var lower = project(new Vector3(b[2], 0, b[1]));
                return Rect.MinMaxRect(upper.x, upper.y, lower.x, lower.y);
            }

            AerialTile chosen = null;
            foreach (var tile in aerialTiles)
            {
                if (tile.bounds?.Length != 4 || mapZoom + .05f < tile.minimumZoom) continue;
                if (!ScreenBounds(tile).Overlaps(viewport)) continue;
                if (chosen == null || tile.minimumZoom > chosen.minimumZoom) chosen = tile;
            }
            if (chosen == null) return;
            if (aerialLoaded == chosen.file && aerialTexture)
            {
                GUI.color = new Color(.55f, .62f, .64f);
                GUI.DrawTexture(ScreenBounds(chosen), aerialTexture, ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
                return;
            }
            if (aerialRead == null && Path.GetFileName(chosen.file) == chosen.file)
            {
                aerialPending = chosen.file;
                string path = Path.Combine(aerialFolder, aerialPending);
                aerialRead = Task.Run(() => File.ReadAllBytes(path));
            }
        }
    }
}

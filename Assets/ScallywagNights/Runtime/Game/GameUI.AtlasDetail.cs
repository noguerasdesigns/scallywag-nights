using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ScallywagNights.World;
using UnityEngine;

namespace ScallywagNights.Game
{
    public partial class GameUI
    {
        const int DetailPixels = 1536;
        readonly HashSet<RoadData> detailRoadIndex = new();
        Task<Color32[]> pendingAtlas;
        Texture2D atlasDetail;
        Rect detailWorld, requestedWorld;
        int detailMode = -1, requestedMode = -1;

        void DrawAtlasDetail(Rect view, Func<Vector3, Vector2> project, float pixelsPerMetre, float x, float z)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (pendingAtlas?.IsCompleted == true)
            {
                if (pendingAtlas.IsFaulted) Debug.LogWarning("[atlas detail] " + pendingAtlas.Exception.GetBaseException().Message);
                else
                {
                    if (!atlasDetail)
                        atlasDetail = new Texture2D(DetailPixels, DetailPixels, TextureFormat.RGBA32, false)
                            { wrapMode = TextureWrapMode.Clamp, name = "Greater Miami detail window" };
                    atlasDetail.SetPixels32(pendingAtlas.Result);
                    atlasDetail.Apply(false);
                    detailWorld = requestedWorld;
                    detailMode = requestedMode;
                }
                pendingAtlas = null;
            }
            if (mapZoom < 4f) return;

            if (atlasDetail && detailMode == mapMode)
            {
                Vector2 corner = project(new Vector3(detailWorld.xMin, 0, detailWorld.yMax));
                float span = detailWorld.width * pixelsPerMetre;
                GUI.DrawTexture(new Rect(corner.x, corner.y, span, span), atlasDetail);
            }
            if (pendingAtlas != null || Mathf.Abs(mapZoom - targetMapZoom) > .15f
                || (mapPan - targetMapPan).sqrMagnitude > 16f) return;

            var visible = new Rect(x - view.width / (2 * pixelsPerMetre), z - view.height / (2 * pixelsPerMetre),
                view.width / pixelsPerMetre, view.height / pixelsPerMetre);
            float width = Mathf.Max(visible.width, visible.height) * 1.19f;
            if (atlasDetail && detailMode == mapMode && detailWorld.Contains(visible.min)
                && detailWorld.Contains(visible.max) && detailWorld.width <= width * 1.22f) return;
            var window = new Rect(x - width / 2, z - width / 2, width, width);
            world.RoadIndex.Collect(new Vector3(x, 0, z), width / 2, detailRoadIndex);
            var roads = new List<RoadData>(detailRoadIndex);
            var chunks = new List<string>();
            if (width < 3300 && mapMode != 3)
            {
                CollectAtlasChunks(chunks, window, world.cells, world.cellSize, Path.Combine(WorldData.CityFolder, "cells"));
                var beach = SurfaceBeach.Data;
                if (beach != null)
                    CollectAtlasChunks(chunks, window, beach.cells, beach.cellSize,
                        Path.Combine(Application.streamingAssetsPath, "SurfaceBeach", "cells"));
            }
            requestedWorld = window;
            int mode = requestedMode = mapMode;
            pendingAtlas = Task.Run(() => RasterizeAtlas(window, mode, roads, chunks));
        }

        static void CollectAtlasChunks(List<string> paths, Rect range, CellInfo[] cells, float size, string folder)
        {
            if (cells == null) return;
            foreach (var cell in cells)
            {
                var coverage = new Rect(cell.x * size, -(cell.z + 1) * size, size, size);
                if (coverage.Overlaps(range)) paths.Add(Path.Combine(folder, cell.key + ".bin"));
            }
        }

        static Color32[] RasterizeAtlas(Rect window, int mode, List<RoadData> roads, List<string> chunks)
        {
            int size = DetailPixels;
            float scale = size / window.width;
            var pixels = new Color32[size * size];
            Array.Fill(pixels, AtlasWater);
            DrawRegionalLand(pixels, size, window.x, window.y, scale, mode == 2, mode == 0, AtlasWater);
            DrawBeachLand(pixels, size, window.x, window.y, scale);
            var roofs = new List<CityStreamer.Layer>();
            foreach (string chunk in chunks)
            {
                if (!File.Exists(chunk)) continue;
                foreach (var layer in CityStreamer.Parse(File.ReadAllBytes(chunk), false))
                {
                    if (layer.lines) continue;
                    if (layer.kind == 7) roofs.Add(layer);
                    else if (layer.kind is 0 or 1 or 2 or 3 or 4) PaintAtlasLayer(pixels, window, scale, layer, mode);
                }
            }
            var pixelRect = new Rect(0, 0, size - 1, size - 1);
            foreach (var road in roads)
            {
                if (mode == 3 && !road.bridge && road.layer <= 0 && road.deck <= 2) continue;
                bool main = road.highway is "primary" or "motorway" or "trunk" or "secondary";
                var color = main ? new Color32(159, 146, 113, 255) : new Color32(77, 95, 91, 255);
                for (int i = 2; i + 1 < road.pts.Length; i += 2)
                {
                    Vector2 a = new((road.pts[i - 2] - window.x) * scale, (road.pts[i - 1] - window.y) * scale);
                    Vector2 b = new((road.pts[i] - window.x) * scale, (road.pts[i + 1] - window.y) * scale);
                    if (ClipLine(pixelRect, ref a, ref b)) Line(pixels, size, a.x, a.y, b.x, b.y, color, main);
                }
            }
            foreach (var layer in roofs) PaintAtlasLayer(pixels, window, scale, layer, mode);
            DrawLandmarkReferences(pixels, size, window.x, window.y, scale);
            return pixels;
        }

        static void PaintAtlasLayer(Color32[] pixels, Rect window, float scale, CityStreamer.Layer layer, int mode)
        {
            Color32 color = layer.kind switch
            {
                0 => AtlasWater,
                1 => new Color32(8, 38, 52, 255),
                2 => mode == 0 ? new Color32(36, 57, 45, 255) : new Color32(33, 43, 48, 255),
                3 => new Color32(60, 68, 70, 255),
                4 => new Color32(72, 77, 78, 255),
                _ => new Color32(92, 91, 86, 255)
            };
            Color32 Shade(Vector3 position)
            {
                if (layer.kind != 7) return color;
                int tone = Mathf.Clamp(Mathf.RoundToInt(position.y * .22f), 0, 46) + layer.sub % 7;
                return new Color32((byte)(color.r + tone), (byte)(color.g + tone), (byte)(color.b + tone), 255);
            }
            Vector2 Project(Vector3 point) => new((point.x - window.x) * scale, (point.z - window.y) * scale);
            for (int i = 2; i < layer.i.Length; i += 3)
            {
                Vector3 a = layer.p[layer.i[i - 2]], b = layer.p[layer.i[i - 1]], c = layer.p[layer.i[i]];
                FillAtlasTriangle(pixels, Project(a), Project(b), Project(c), Shade(a));
            }
        }

        static void FillAtlasTriangle(Color32[] pixels, Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            float Edge(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            float area = Edge(a, b, c);
            if (Mathf.Abs(area) < .01f) return;
            float sign = area < 0 ? -1 : 1;
            int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int right = Mathf.Min(DetailPixels - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int bottom = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int top = Mathf.Min(DetailPixels - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            for (int y = bottom; y <= top; y++)
                for (int x = left; x <= right; x++)
                {
                    var point = new Vector2(x + .5f, y + .5f);
                    if (Edge(a, b, point) * sign >= 0 && Edge(b, c, point) * sign >= 0 && Edge(c, a, point) * sign >= 0)
                        pixels[y * DetailPixels + x] = color;
                }
        }
    }
}

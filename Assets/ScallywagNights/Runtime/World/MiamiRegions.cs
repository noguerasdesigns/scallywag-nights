using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // County geography supplements the authored city and the higher-detail South Beach district.
    internal sealed class MiamiRegions : MonoBehaviour
    {
        [Serializable] internal sealed class Polygon
        {
            public float[] points, bounds;
            public Polygon[] holes;

            internal void Prepare()
            {
                if (points == null || points.Length < 6) return;
                if (bounds?.Length != 4)
                {
                    bounds = new[] { points[0], points[1], points[0], points[1] };
                    for (int i = 2; i + 1 < points.Length; i += 2)
                    {
                        bounds[0] = Mathf.Min(bounds[0], points[i]);
                        bounds[1] = Mathf.Min(bounds[1], points[i + 1]);
                        bounds[2] = Mathf.Max(bounds[2], points[i]);
                        bounds[3] = Mathf.Max(bounds[3], points[i + 1]);
                    }
                }
                if (holes != null) foreach (var hole in holes) hole.Prepare();
            }

            internal bool Contains(float x, float z)
            {
                if (bounds == null || x < bounds[0] || z < bounds[1] || x > bounds[2] || z > bounds[3]) return false;
                if (!WorldData.InRing(points, x, z)) return false;
                if (holes != null) foreach (var hole in holes) if (hole.Contains(x, z)) return false;
                return true;
            }
        }

        [Serializable] internal sealed class Municipality
        {
            public string name;
            public float[] label;
            public Polygon[] parts;

            internal string DisplayName => name switch
            {
                "MIAMI" => "Miami",
                "MIAMI BEACH" => "Miami Beach",
                "HIALEAH" => "Hialeah",
                "SOUTH MIAMI" => "South Miami",
                _ => name
            };
        }

        [Serializable] internal sealed class DataShard
        {
            public string file;
            public int bytes;
        }

        [Serializable] internal sealed class Chart
        {
            public string crs, sourceWorldSha256, cellEncoding;
            public DataShard[] shards;
            public float cellSize;
            public float[] bounds;
            public CellInfo[] cells;
            public Municipality[] municipalities;
            public Polygon[] land;
            public RoadData[] roads;
        }

        sealed class PackedCells
        {
            readonly string root;
            readonly DataShard[] shards;
            readonly Dictionary<string, CellInfo> index = new();

            internal PackedCells(string root, Chart chart)
            {
                this.root = root;
                shards = chart.shards ?? throw new InvalidDataException("Regional atlas is missing its shards.");
                foreach (var cell in chart.cells) index.Add(cell.key, cell);
            }

            internal string Read(string requestedPath)
            {
                string key = Path.GetFileNameWithoutExtension(requestedPath);
                if (!index.TryGetValue(key, out var cell) || cell.shard < 0 || cell.shard >= shards.Length)
                    throw new InvalidDataException("Missing regional cell " + key);
                var shard = shards[cell.shard];
                if (cell.offset < 0 || cell.length <= 0 || (long)cell.offset + cell.length > shard.bytes ||
                    cell.rawLength <= 0 || cell.rawLength > 32 * 1024 * 1024 ||
                    Path.GetFileName(shard.file) != shard.file)
                    throw new InvalidDataException("Invalid regional cell slice " + key);

                var compressed = new byte[cell.length];
                using (var file = File.OpenRead(Path.Combine(root, shard.file)))
                {
                    if (file.Length != shard.bytes) throw new InvalidDataException("Incomplete atlas shard " + shard.file);
                    file.Seek(cell.offset, SeekOrigin.Begin);
                    ReadFull(file, compressed);
                }

                var utf8 = new byte[cell.rawLength];
                using var stream = new MemoryStream(compressed, false);
                using var gzip = new GZipStream(stream, CompressionMode.Decompress);
                ReadFull(gzip, utf8);
                if (gzip.ReadByte() != -1) throw new InvalidDataException("Invalid regional cell length " + key);
                return Encoding.UTF8.GetString(utf8);
            }

            static void ReadFull(Stream stream, byte[] bytes)
            {
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int count = stream.Read(bytes, offset, bytes.Length - offset);
                    if (count == 0) throw new EndOfStreamException("Incomplete regional cell");
                    offset += count;
                }
            }
        }

        static Chart chart;
        static bool checkedChart;
        static string Folder => Path.Combine(Application.streamingAssetsPath, "MiamiRegions");
        internal static MiamiRegions Instance { get; private set; }
        GeographicDistrict district;
        Material[] regionalWalls;
        Material glazing;

        internal static Chart Data
        {
            get
            {
                if (checkedChart) return chart;
                checkedChart = true;
                var path = Path.Combine(Folder, "regions.json");
                if (!File.Exists(path)) return null;

                try
                {
                    var source = JsonUtility.FromJson<Chart>(File.ReadAllText(path));
                    using var sha = SHA256.Create();
                    var world = Path.Combine(WorldData.CityFolder, "world.json");
                    string baseline = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(world))).Replace("-", "").ToLowerInvariant();
                    if (source?.bounds?.Length != 4 || source.cellSize <= 0 || source.cells == null ||
                        source.land == null || source.sourceWorldSha256 != baseline)
                    {
                        Debug.LogWarning("[Miami regions] Rebuild regional geography for this mainland baseline.");
                        return null;
                    }
                    foreach (var polygon in source.land) polygon.Prepare();
                    foreach (var city in source.municipalities ?? Array.Empty<Municipality>())
                        foreach (var part in city.parts ?? Array.Empty<Polygon>()) part.Prepare();
                    return chart = source;
                }
                catch (Exception error)
                {
                    Debug.LogWarning("[Miami regions] Could not load atlas: " + error.Message);
                    return null;
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Instance = null;
            chart = null;
            checkedChart = false;
        }

        void Awake() => Instance = this;

        void Start()
        {
            var data = Data;
            if (data == null)
            {
                enabled = false;
                return;
            }

            var cityMaterials = CityMaterials.Instance;
            var art = WorldAssets.Instance;
            var finishes = new[]
            {
                new Color(.64f, .61f, .53f), new Color(.58f, .63f, .57f),
                new Color(.75f, .69f, .59f), new Color(.51f, .60f, .64f),
                new Color(.70f, .57f, .53f), new Color(.66f, .68f, .66f),
                new Color(.70f, .62f, .49f), new Color(.60f, .65f, .63f)
            };
            var plaster = Resources.Load<Texture2D>("Havana/stucco_albedo");
            var normal = Resources.Load<Texture2D>("Havana/stucco_normal");
            regionalWalls = new Material[finishes.Length];
            for (int i = 0; i < regionalWalls.Length; i++)
            {
                var material = new Material(art.concrete) { name = $"Regional masonry {i}", enableInstancing = true };
                material.SetColor("_BaseColor", finishes[i]);
                material.SetTexture("_BaseColorMap", plaster);
                material.SetTextureScale("_BaseColorMap", Vector2.one / 3f);
                material.SetTexture("_NormalMap", normal);
                material.SetFloat("_NormalScale", .40f);
                HDMaterial.ValidateMaterial(material);
                regionalWalls[i] = material;
            }

            glazing = new Material(art.storeGlass) { name = "Regional window glass", enableInstancing = true };
            glazing.SetColor("_BaseColor", new Color(.29f, .41f, .44f, .26f));
            var palette = new Material[10];
            palette[2] = cityMaterials.For(2, 0);
            palette[3] = cityMaterials.For(3, 0);
            palette[4] = cityMaterials.For(4, 0);
            palette[6] = regionalWalls[0];
            palette[7] = cityMaterials.For(7, 0);
            palette[8] = art.concrete;
            palette[9] = glazing;

            Func<string, string> cellText = null;
            if (data.cellEncoding == "gzip-json-slices")
            {
                var atlas = new PackedCells(Folder, data);
                cellText = atlas.Read;
            }

            district = gameObject.AddComponent<GeographicDistrict>();
            district.ConfigureFootprints(data.cells, Path.Combine(Folder, "cells"), data.cellSize, palette,
                style: (kind, variant) => kind == 6 ? regionalWalls[variant % regionalWalls.Length] : null,
                cellText: cellText, surveys: new SurveyedEnvelopes(Folder));
            Debug.Log($"[Miami regions] {data.cells.Length} geographic cells indexed.");
        }

        void Update()
        {
            var game = GameBootstrap.Instance;
            if (district && game && game.Player) district.Focus(game.Player.transform.position);
        }

        internal static string MunicipalityAt(float x, float z)
        {
            var cities = Data?.municipalities;
            if (cities == null) return null;
            foreach (var city in cities)
                if (city.parts != null)
                    foreach (var part in city.parts)
                        if (part.Contains(x, z)) return city.DisplayName;
            return null;
        }

        internal bool HasGroundNear(Vector3 point) => district && district.HasGround(point);

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (regionalWalls != null)
                foreach (var material in regionalWalls) if (material) Destroy(material);
            if (glazing) Destroy(glazing);
        }
    }
}

// Data model for StreamingAssets/City/world.json, written by Converter/convert-city.mjs from the original
// Three.js repo. All coordinates are already in Unity space (x east, z north, metres).
using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ScallywagNights.World
{
    [Serializable] public class WaterLevels { public float bay = -0.08f, river = -0.35f; }
    [Serializable] public class Territory { public string id; public int zone; public float[] ring; }
    [Serializable] public class TowerPlacement { public string source, lot, referenceName; public float x, z, yaw, yawUnity, scale = 1; public float[] siteOffsetMetres; }
    [Serializable] public class CellInfo
    {
        public string key;
        public int x, z, zone, buildings;
        public int shard, offset, length, rawLength;  // Optional packed regional geometry slice.
    }
    [Serializable] public class RoadData { public string id, highway, name; public float[] pts,elevations; public int oneway, lanes, layer; public float width, deck; public bool bridge, tunnel; }
    [Serializable] public class PathData { public string id; public float[] pts; }
    [Serializable] public class Junction { public float x, z; public string[] names; }
    [Serializable] public class Landmark { public string name; public float x, z, yaw, width, depth; }
    [Serializable] public class StreetProp { public string source; public float[] from, to; public float scale; }
    [Serializable] public class PortRoad { public float[] pts; public float width; }
    [Serializable] public class PortBuilding { public string id; public float[] footprint; }
    [Serializable] public class SkydeckData { public float deck = 110; public float[] centre, bar, pool, dance, helipad, elevator, lobbyDoor, tattooDoor, spots, lounge; }
    [Serializable] public class StoreData { public string id, name, category, buildingId, street; public float[] origin, u, inward; public float width, depth, height, doorOffset; public bool panoramaRear, panoramaSides; public int seed, layoutVariation, zone; }
    [Serializable] public class StoreSlot { public string fixture; public int side; public float depth, width; }
    [Serializable] public class StoreLayout { public string id; public bool rearPartition; public int displayStyle; public StoreSlot[] slots; }
    [Serializable] public class StoreCategory { public string id, label; public string[] fixtures; public StoreLayout[] layouts; }
    [Serializable] public class RingData { public float[] ring; }
    [Serializable] public class BuildingInfo { public string id; public float x, z, h; public int zone; }

    [Serializable]
    public class WorldData
    {
        public int version;
        public float cellSize = 250;
        public WaterLevels waterLevels;
        public float[] bounds;          // minX, minZ, maxX, maxZ
        public float[] spawn, portSpawn;
        public string[] districts;
        public Territory[] territories;
        public TowerPlacement tower;
        public CellInfo[] cells;
        public RoadData[] roads;
        public PathData[] paths;
        public Junction[] junctions;
        public Landmark[] landmarks;
        public StreetProp[] streetProps;
        public PortRoad[] portRoads;
        public PortBuilding[] portBuildings;
        public BuildingInfo[] buildings;
        public RingData[] portLand;
        public SkydeckData skydeck;
        public float[] trees;
        public StoreData[] stores;
        public StoreCategory[] storeCatalog;            // x, z, variety (0-1) for landscaping on open land

        static WorldData cached;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cached = null;
        [NonSerialized] RoadData[] chartRoads;
        // Cartography includes pedestrian/local beach routes without admitting them to traffic.
        public RoadData[] ChartRoads => chartRoads ??= roads
            .Concat(SurfaceBeach.Data?.roads ?? Array.Empty<RoadData>())
            .Concat(MiamiRegions.Data?.roads ?? Array.Empty<RoadData>()).ToArray();

        [NonSerialized] ChartRoadIndex chartRoadIndex;
        internal ChartRoadIndex RoadIndex => chartRoadIndex ??= new ChartRoadIndex(ChartRoads);
        [NonSerialized] float[] chartBounds;
        internal float[] ChartBounds => chartBounds ??= ExpandedChartBounds();

        float[] ExpandedChartBounds()
        {
            var region = MiamiRegions.Data?.bounds;
            if (region == null) return bounds;
            return new[] { Mathf.Min(bounds[0], region[0]), Mathf.Min(bounds[1], region[1]),
                Mathf.Max(bounds[2], region[2]), Mathf.Max(bounds[3], region[3]) };
        }
        public static string CityFolder => Path.Combine(Application.streamingAssetsPath, "City");

        public static WorldData Load()
        {
            if (cached != null) return cached;
            var text = File.ReadAllText(Path.Combine(CityFolder, "world.json"));
            cached = JsonUtility.FromJson<WorldData>(text);
            StorefrontReplication.Install(cached);
            CoastalInfrastructure.Install(cached);
            var beachBounds=SurfaceBeach.Data?.bounds;
            if(beachBounds?.Length==4)cached.bounds=new[]{Mathf.Min(cached.bounds[0],beachBounds[0]),Mathf.Min(cached.bounds[1],beachBounds[1]),Mathf.Max(cached.bounds[2],beachBounds[2]),Mathf.Max(cached.bounds[3],beachBounds[3])};
            return cached;
        }

        public Vector3 SpawnPoint => new Vector3(spawn[0], 0.1f, spawn[1]);
        // The player's start: the mapped spawn moved onto the nearest footway, so you begin on the sidewalk, not in a lane.
        public Vector3 StreetSpawn { get { if (streetSpawn == null) { var near = SpawnPoint; float best = 1e12f; var at = near; if (paths != null) foreach (var path in paths) for (int i = 0; i < path.pts.Length; i += 2) { float dx = path.pts[i] - near.x, dz = path.pts[i + 1] - near.z, d = dx * dx + dz * dz; if (d < best) { best = d; at = new Vector3(path.pts[i], 0.3f, path.pts[i + 1]); } } streetSpawn = at; } return streetSpawn.Value; } }
        [System.NonSerialized] Vector3? streetSpawn;

        // District number at a point: 1 Brickell, 2 Downtown, 3 Overtown, 4 Edgewater, 5 Little Havana, 6 Port, 0 elsewhere.
        public int Zone(float x, float z)
        {
            if (territories == null) return 0;
            foreach (var t in territories)
            {
                var r = t.ring; bool inside = false; int n = r.Length / 2;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    float ax = r[i * 2], az = r[i * 2 + 1], bx = r[j * 2], bz = r[j * 2 + 1];
                    if ((az > z) != (bz > z) && x < (bx - ax) * (z - az) / (bz - az) + ax) inside = !inside;
                }
                if (inside) return t.zone;
            }
            return 0;
        }

        public static bool InRing(float[] r, float x, float z)
        {
            bool inside = false; int n = r.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++) { float ax = r[i * 2], az = r[i * 2 + 1], bx = r[j * 2], bz = r[j * 2 + 1]; if ((az > z) != (bz > z) && x < (bx - ax) * (z - az) / (bz - az) + ax) inside = !inside; }
            return inside;
        }

        public Vector3 ZoneCentre(int zone)
        {
            foreach (var t in territories) if (t.zone == zone) { float x = 0, z = 0; int n = t.ring.Length / 2; for (int i = 0; i < n; i++) { x += t.ring[i * 2]; z += t.ring[i * 2 + 1]; } return new Vector3(x / n, 0, z / n); }
            return SpawnPoint;
        }

        public string ZoneName(float x, float z)
        {
            if (SurfaceBeach.ContainsLand(x, z)) return "South Beach";
            var municipality = MiamiRegions.MunicipalityAt(x, z);
            if (municipality != null && municipality != "Miami") return municipality;
            int zone = Zone(x, z);
            return districts != null && zone > 0 ? districts[zone] : municipality ?? (districts?[0] ?? "Miami");
        }

        // Three.js chunk key for a Unity position (chunk z index counts south in the original data).
        public static Vector2Int CellOf(float x, float z, float size = 250) => new Vector2Int(Mathf.FloorToInt(x / size), Mathf.FloorToInt(-z / size));
    }
}

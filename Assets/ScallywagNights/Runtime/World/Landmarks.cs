// Places Scallywag Tower (with the Skydeck) on its real site, exactly as the original: tower.glb at the
// runtime.json tower placement. Three.js → Unity world mapping mirrors z while the glTF importer mirrors x,
// so a Three.js yaw θ becomes 180° − θ here.
using UnityEngine;

namespace ScallywagNights.World
{
    public class Landmarks : MonoBehaviour
    {
        public Transform Tower { get; private set; }
        public static Landmarks Instance { get; private set; }
        const float TowerCentreX = 156f, DeckY = 110f;
        Vector3 root;

        void Awake() { Instance = this; }

        // A point in the original tower frame (TOWER data in index.html) → Unity world.
        public Vector3 TowerLocal(float lx, float ly, float lz) => root + new Vector3(lx, ly, -lz);
        public Vector3 SkydeckCentre => TowerLocal(TowerCentreX, DeckY, 0);

        void Staff(string id, float lx, float lookX, float lz)
        {
            var cast = Characters.CharacterCatalog.Instance; if (cast == null) return;
            var at = TowerLocal(lx, DeckY, lz); var face = TowerLocal(lookX, DeckY, lz) - at; face.y = 0;
            var go = cast.Spawn(id, at, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward), transform);
            if (go) go.name = id == "blondie" ? "Blondie (Skydeck bar)" : "Coco (Skydeck)";
        }

        void Start()
        {
            var w = WorldData.Load(); var a = WorldAssets.Instance;
            if (a && a.tower && w.tower != null)
            {
                // tower.glb is modelled in the old grid frame with the tower centre at (156, 0); the original moves
                // it so that centre lands on the real lot (migrateBrickellTower), plus the site offset.
                var off = w.tower.siteOffsetMetres != null && w.tower.siteOffsetMetres.Length == 2 ? new Vector3(w.tower.siteOffsetMetres[0], 0, -w.tower.siteOffsetMetres[1]) : Vector3.zero;
                root = new Vector3(w.tower.x, 0, w.tower.z) + off - new Vector3(TowerCentreX, 0, 0);
                var go = Instantiate(a.tower, root, Quaternion.Euler(0, 180f, 0), transform);
                go.transform.localScale = Vector3.one * (w.tower.scale > 0 ? w.tower.scale : 1);
                go.name = "Scallywag Tower";
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    var n = mf.name;
                    // The tower's curtain wall is dark reflective glass (the kit's flat coloured-squares texture reads as a toy).
                    if (n.StartsWith("TW_GLASS") && a.towerGlass) mf.GetComponent<Renderer>().sharedMaterial = a.towerGlass;
                    if (n.StartsWith("NEON") || n.StartsWith("DANCE") || n.Contains("WATER")) continue;   // light strips and water are not solid
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }
                Tower = go.transform;
                // Blondie and Coco work the Skydeck and stay there (they never walk around town).
                var sd = WorldData.Load().skydeck;
                if (sd != null && sd.bar != null) { Staff("blondie", sd.bar[0] + 1.2f, sd.bar[0] + 6, sd.bar[1]); Staff("coco", sd.bar[0] + 1.2f, sd.bar[0] + 6, sd.bar[1] - 3.2f); }
                else { Staff("blondie", 156 - 11, 156 - 0, -14); Staff("coco", 156, 156, -19); }
                gameObject.AddComponent<Skydeck>().Build(this);
            }
        }
    }
}

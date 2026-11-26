// Places Scallywag Tower (with the Skydeck) on its real site, exactly as the original: tower.glb at the
// runtime.json tower placement. Three.js → Unity world mapping mirrors z while the glTF importer mirrors x,
// so a Three.js yaw θ becomes 180° − θ here.
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    public class Landmarks : MonoBehaviour
    {
        public Transform Tower { get; private set; }
        public static readonly Vector3 SeaShift = new Vector3(22f, 0, 0);
        public const string YachtName = "Slice of Life";   // Proph's yacht (the model's hull still says LEVIATHAN underneath)

        // Name boards over the old painted name: both sides near the stern and across the transom.
        static void NameYacht(Transform tower, string name)
        {
            var hull = tower.Find("TW_HULL"); var r = hull ? hull.GetComponent<Renderer>() : null; var wa = WorldAssets.Instance; if (r == null || wa == null || wa.portBlue == null) return;
            var b = r.bounds; var tex = PixelFont.Texture(name, new Color(0.96f, 0.97f, 1f), new Color(0.03f, 0.04f, 0.07f), 6, 2, true);
            var mat = new Material(wa.portBlue) { name = "Yacht Name" }; mat.SetTexture("_UnlitColorMap", tex); mat.SetColor("_UnlitColor", Color.white * 1.4f);
            float h = 1.15f, w = h * tex.width / tex.height, y = Mathf.Max(b.min.y + 2.6f, 1.8f), z = b.min.z + 2f + w / 2;
            void Board(Vector3 at, Vector3 outward, float width)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(q.GetComponent<Collider>()); q.name = "Yacht Name"; q.transform.SetParent(tower, true);
                q.transform.position = at; q.transform.rotation = Quaternion.LookRotation(-outward); q.transform.localScale = new Vector3(width, h, 1);
                var qr = q.GetComponent<Renderer>(); qr.sharedMaterial = mat; qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Board(new Vector3(b.min.x - 0.04f, y, z), Vector3.left, w);
            Board(new Vector3(b.max.x + 0.04f, y, z), Vector3.right, w);
            Board(new Vector3(b.center.x, y, b.min.z - 0.04f), Vector3.back, Mathf.Min(w, b.size.x - 0.6f));
        }
        public static Landmarks Instance { get; private set; }
        const float TowerCentreX = 156f, DeckY = 110f;
        public const float PlaygroundLift = 403f;
        bool raisedTower;
        const float KeelCenterY = -20f, KeelHeight = 8f;
        Material mothershipHull, mothershipRibs, cloudMaterial;
        Texture2D cloudTexture;
        Mesh cloudMesh;
        readonly System.Collections.Generic.List<Mesh> towerMeshes = new();
        Vector3 root;
        readonly CityFinishes deckFinishes = new();
        Material poolSurface, deckFronds;
        Texture2D deckFrondTexture;

        void Awake() { Instance = this; }

        // A point in the original tower frame (TOWER data in index.html) → Unity world.
        float TowerHeight(float y) => raisedTower ? y + PlaygroundLift * Mathf.InverseLerp(8f, 108f, y) : y;
        public Vector3 TowerLocal(float lx, float ly, float lz) => root + new Vector3(lx, TowerHeight(ly), -lz);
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
                // The mapped shoreline runs ~20 m further out than the model's quay, which left the yacht LEVIATHAN
                // sitting on pavement. Moving the whole group 22 m toward the bay keeps the tower and quay on land and
                // floats the yacht on open water (every Skydeck/yacht position derives from this root, so all follow).
                root += SeaShift;
                raisedTower = Megacity.Data?.Empire != null;
                var go = Instantiate(a.tower, root, Quaternion.Euler(0, 180f, 0), transform);
                go.transform.localScale = Vector3.one * (w.tower.scale > 0 ? w.tower.scale : 1);
                go.name = raisedTower ? "Scallywag Towers · The Playground" : "Scallywag Tower";
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    var n = mf.name;
                    if (raisedTower && n != "TW_HULL" && n != "TW_YGLASS" && n != "NEON_ff3355" &&
                        n != "TW_QUAY" && n != "TW_WOOD" && n != "BAY_WATER")
                        RaiseShaft(mf);
                    // The tower's curtain wall is dark reflective glass (the kit's flat coloured-squares texture reads as a toy).
                    if (n.StartsWith("TW_GLASS") && a.towerGlass) mf.GetComponent<Renderer>().sharedMaterial = a.towerGlass;
                    var surface = deckFinishes.Deck(n, a);
                    var collisionMesh = surface ? ApplyDeckFinish(mf, surface) : null;
                    if (n == "POOL_WATER") poolSurface = surface;
                    if (n.StartsWith("NEON") || n.StartsWith("DANCE") || n.Contains("WATER")) continue;   // light strips and water are not solid
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = collisionMesh ? collisionMesh : mf.sharedMesh;
                }
                Tower = go.transform;
                RefineDeckPalms(a);
                // Proph's mega yacht replaces the model's small one (which sat half on the quay).
                ProphYacht.HideGlbYacht(go.transform);
                new GameObject("Slice of Life (Proph's mega yacht)").AddComponent<ProphYacht>().Build();
                // Blondie and Coco work the Skydeck and stay there (they never walk around town).
                var sd = WorldData.Load().skydeck;
                if (sd != null && sd.bar != null) { Staff("blondie", sd.bar[0] + 1.2f, sd.bar[0] + 6, sd.bar[1]); Staff("coco", sd.bar[0] + 1.2f, sd.bar[0] + 6, sd.bar[1] - 3.2f); }
                else { Staff("blondie", 156 - 11, 156 - 0, -14); Staff("coco", 156, 156, -19); }
                gameObject.AddComponent<Skydeck>().Build(this);
                gameObject.AddComponent<SkydeckDestinations>().Build(this, a);
                if (raisedTower) gameObject.AddComponent<TwinTowers>().Build(this, Megacity.Data.Empire);
            }
        }



        void RefineDeckPalms(WorldAssets art)
        {
            var old = Tower.Find("TW_LEAF");
            if (!old || !art.palm || !art.palm.isReadable || art.palm.subMeshCount < 2 || !art.palmFrond) return;
            var crown = Instantiate(art.palm);
            crown.name = "Skydeck royal palm crown";
            var triangles = crown.GetTriangles(1);
            crown.subMeshCount = 1;
            crown.SetTriangles(triangles, 0);
            towerMeshes.Add(crown);
            deckFronds = StreetProps.BuildFrondMaterial(art.palmFrond, out deckFrondTexture);

            // These are the trunk centres in the imported tower model's local survey.
            Vector2[] pairs = { new(147.31f, 15), new(166.98f, 17), new(138.87f, 18), new(170.98f, 6), new(158.39f, 19) };
            for (int i = 0; i < pairs.Length; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                var tree = new GameObject("Royal palm canopy");
                tree.transform.SetParent(Tower, true);
                var rotation = Quaternion.Euler(0, i * 67f + side * 31f, 0);
                var scale = new Vector3(.74f + i * .028f, .61f, .78f);
                var tipOffset = rotation * Vector3.Scale(new Vector3(.466f, 9f, 0), scale);
                tree.transform.SetPositionAndRotation(TowerLocal(pairs[i].x, 116.2f, pairs[i].y * side) - tipOffset, rotation);
                tree.transform.localScale = scale;
                tree.AddComponent<MeshFilter>().sharedMesh = crown;
                tree.AddComponent<MeshRenderer>().sharedMaterial = deckFronds;
            }
            var original = old.GetComponent<Renderer>();
            if (original) original.enabled = false;
        }

        // Texture scale is measured in world metres even on the raised version of the deck.
        Mesh ApplyDeckFinish(MeshFilter filter, Material surface)
        {
            var collisionMesh = filter.sharedMesh;
            if (!collisionMesh || !collisionMesh.isReadable) return null;
            var mesh = Instantiate(collisionMesh);
            var points = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 position = filter.transform.TransformPoint(points[i]);
                Vector3 normal = filter.transform.TransformDirection(normals[i]);
                uv[i] = Mathf.Abs(normal.y) > .55f ? new Vector2(position.x, position.z) :
                    Mathf.Abs(normal.x) > Mathf.Abs(normal.z) ? new Vector2(position.z, position.y) :
                    new Vector2(position.x, position.y);
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
            filter.sharedMesh = mesh;
            filter.GetComponent<Renderer>().sharedMaterial = surface;
            towerMeshes.Add(mesh);
            return collisionMesh;
        }

        void Update()
        {
            if (!poolSurface) return;
            float time = Time.time;
            poolSurface.SetTextureOffset("_BaseColorMap", new Vector2(Mathf.Repeat(time * .014f, 1), Mathf.Repeat(time * .009f, 1)));
        }

        void RaiseShaft(MeshFilter filter)
        {
            if (!filter.sharedMesh || !filter.sharedMesh.isReadable) return;
            var mesh = Instantiate(filter.sharedMesh);
            var vertices = mesh.vertices;
            var t = filter.transform;
            for (int i = 0; i < vertices.Length; i++)
            {
                var point = t.TransformPoint(vertices[i]);
                point.y = root.y + TowerHeight(point.y - root.y);
                vertices[i] = t.InverseTransformPoint(point);
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
            towerMeshes.Add(mesh);
        }

        void OnDestroy()
        {
            deckFinishes.Dispose();
            if (deckFronds) Destroy(deckFronds);
            if (deckFrondTexture) Destroy(deckFrondTexture);
            foreach (var mesh in towerMeshes) Destroy(mesh);
            if (mothershipHull) Destroy(mothershipHull);
            if (mothershipRibs) Destroy(mothershipRibs);
            if (cloudMaterial) Destroy(cloudMaterial);
            if (cloudTexture) Destroy(cloudTexture);
            if (cloudMesh) Destroy(cloudMesh);
        }
    }
}

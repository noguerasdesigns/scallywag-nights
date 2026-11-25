using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    // Surface artwork for the real El Bosque address. The source walls keep their collision.
    public static class ElBosqueExterior
    {
        [Serializable] sealed class Reference
        {
            public string cell, name, address;
            public float[] footprint, roofTriangles;
            public int stories;
        }

        static Reference reference;
        static bool loaded;
        static Material stucco, trim, glass, metal, tile, recess, sign;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            reference = null;
            loaded = false;
            stucco = trim = glass = metal = tile = recess = sign = null;
        }

        static Reference Data()
        {
            if (loaded) return reference;
            loaded = true;
            var path = Path.Combine(WorldData.CityFolder, "el-bosque-reference.json");
            if (!File.Exists(path)) return null;
            try
            {
                var candidate = JsonUtility.FromJson<Reference>(File.ReadAllText(path));
                if (candidate?.footprint?.Length == 26 && candidate.stories == 5)
                    reference = candidate;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[El Bosque] " + error.Message);
            }
            return reference;
        }

        internal static bool TryMapProperty(out string name, out string address, out Vector3 approach, out float[] footprint)
        {
            var model = Data();
            name = model?.name;
            address = model?.address;
            footprint = model?.footprint;
            // Public approach along the avenue, separate from the county's parcel point.
            approach = new Vector3(1054.6f, 0, 77f);
            return model != null;
        }

        static Vector3 Point(Reference model, int index) =>
            new(model.footprint[index * 2], 0, model.footprint[index * 2 + 1]);

        // The outline is small and concave. Match edge direction and distance, not a bounding box.
        internal static bool Owns(string cell, Vector3 start, Vector3 tangent, float length)
        {
            var model = Data();
            if (model == null || model.cell != cell) return false;
            var middle = start + tangent * (length / 2);
            middle.y = 0;
            for (int i = 0; i < model.footprint.Length / 2 - 1; i++)
            {
                var a = Point(model, i);
                var edge = Point(model, i + 1) - a;
                float span = edge.magnitude;
                if (span < .01f) continue;
                var direction = edge / span;
                if (Mathf.Abs(Vector3.Dot(direction, tangent)) < .995f) continue;
                float along = Vector3.Dot(direction, middle - a);
                if (along >= -.2f && along <= span + .2f &&
                    ((middle - a) - direction * along).sqrMagnitude < .18f * .18f) return true;
            }
            return false;
        }

        static void Materials()
        {
            if (stucco) return;
            var art = WorldAssets.Instance;
            Material Finish(string name, Color color, float smoothness, float metallic = 0f)
            {
                var material = new Material(art.concrete) { name = name, enableInstancing = true };
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", smoothness);
                material.SetFloat("_Metallic", metallic);
                HDMaterial.ValidateMaterial(material);
                return material;
            }

            stucco = Finish("Cool gray painted stucco", new Color(.65f, .65f, .68f), .29f);
            var plaster = Resources.Load<Texture2D>("Havana/stucco_albedo");
            if (plaster)
            {
                stucco.SetTexture("_BaseColorMap", plaster);
                stucco.SetTextureScale("_BaseColorMap", new Vector2(3, 3));
                stucco.SetTexture("_NormalMap", Resources.Load<Texture2D>("Havana/stucco_normal"));
                stucco.SetTexture("_MaskMap", Resources.Load<Texture2D>("Havana/stucco_mask"));
                stucco.SetFloat("_NormalScale", .38f);
                stucco.SetFloat("_SmoothnessRemapMax", .46f);
                HDMaterial.ValidateMaterial(stucco);
            }
            trim = Finish("White painted balustrade and sills", new Color(.85f, .84f, .82f), .36f);
            glass = Finish("Dark window glass", new Color(.09f, .13f, .15f), .76f, .22f);
            recess = Finish("Shade behind the garage grille", new Color(.026f, .026f, .025f), .18f);
            metal = Finish("Dark painted iron rails", new Color(.048f, .049f, .047f), .51f, .35f);
            tile = Finish("Dark concrete barrel tiles", new Color(.17f, .17f, .16f), .36f);
            sign = new Material(Shader.Find("HDRP/Unlit")) { name = "El Bosque entry lettering" };
            sign.SetTexture("_UnlitColorMap", PixelFont.CreateTexture("EL BOSQUE CONDOMINIUM",
                new Color(.09f, .09f, .085f), new Color(.66f, .66f, .69f), 6, 1));
        }

        internal static void Build(string cell, Transform parent, List<Mesh> meshes)
        {
            var model = Data();
            if (model == null || model.cell != cell || !WorldAssets.Instance) return;
            var prefab = Resources.Load<GameObject>("Architecture/El Bosque Condominium");
            if (prefab)
            {
                var instance = UnityEngine.Object.Instantiate(prefab, parent);
                instance.transform.position = Point(model, 0);
                // The streamed source already supplies city collision.
                foreach (var hit in instance.GetComponentsInChildren<Collider>(true)) hit.enabled = false;
                var roof = instance.transform.Find("Standalone roof");
                if (roof) roof.gameObject.SetActive(false);
                return;
            }
            BuildGeometry(model, parent, meshes, false);
        }

        // Editor baking uses the same generator and address coordinates as streaming.
        public static GameObject CreatePrefabSource()
        {
            var model = Data();
            if (model == null || !WorldAssets.Instance) throw new InvalidOperationException("El Bosque reference data is missing.");
            var root = new GameObject("El Bosque Condominium");
            root.transform.position = Point(model, 0);
            BuildGeometry(model, root.transform, new List<Mesh>(), true);
            if (model.roofTriangles is { Length: > 0 } points)
            {
                var deck = new GameObject("Standalone roof");
                deck.transform.SetParent(root.transform, false);
                var mesh = new Mesh { name = "El Bosque flat roof" };
                var positions = new Vector3[points.Length / 2];
                var indices = new int[positions.Length];
                for (int i = 0; i < positions.Length; i++)
                {
                    positions[i] = new Vector3(points[2 * i], 17f, points[2 * i + 1]) - root.transform.position;
                    indices[i] = i;
                }
                // This source is XY in GIS, XZ in Unity. Force an upward-facing winding.
                for (int i = 0; i < indices.Length; i += 3)
                    if (Vector3.Cross(positions[i + 1] - positions[i], positions[i + 2] - positions[i]).y < 0)
                        (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
                mesh.vertices = positions;
                mesh.triangles = indices;
                mesh.RecalculateNormals();
                deck.AddComponent<MeshFilter>().sharedMesh = mesh;
                deck.AddComponent<MeshRenderer>().sharedMaterial = recess;
                deck.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            return root;
        }

        static void BuildGeometry(Reference model, Transform parent, List<Mesh> meshes, bool bake)
        {
            Materials();
            var near = new GameObject("El Bosque near").transform;
            near.SetParent(parent, false);
            var far = new GameObject("El Bosque distant").transform;
            far.SetParent(parent, false);
            var high = Elevations(model, near, meshes, true, bake);
            var low = Elevations(model, far, meshes, false, bake);
            var group = near.gameObject.AddComponent<LODGroup>();
            // The LODGroup must own both sets of renderers.
            far.SetParent(near, true);
            group.SetLODs(new[] { new LOD(.24f, high), new LOD(.014f, low) });
            group.RecalculateBounds();
        }

        static Renderer[] Elevations(Reference model, Transform parent, List<Mesh> meshes, bool detail, bool bake)
        {
            var body = new Megacity.Batches(parent, "El Bosque · 777 SW 9th Avenue", meshes);
            for (int side = 0; side < model.footprint.Length / 2 - 1; side++)
            {
                var a = Point(model, side);
                var b = Point(model, side + 1);
                float width = Vector3.Distance(a, b);
                if (width < .02f) continue;
                var direction = (b - a) / width;
                var normal = new Vector3(direction.z, 0, -direction.x);
                var yaw = Quaternion.LookRotation(normal);
                Vector3 At(float u, float y, float depth) => a + direction * u + Vector3.up * y + normal * depth;
                void Box(float u, float y, float depth, float w, float h, float d, Material material) =>
                    body.Box(At(u, y, depth), yaw, new Vector3(w, h, d), material);

                // The public photos show the long street frontage and the perpendicular corner wing.
                bool streetElevation = side == 10 || side == 11;
                Box(width * .5f, 8.5f, -.02f, width, 17f, .16f, stucco);
                if (bake && detail)
                {
                    var collider = new GameObject("Mapped exterior wall").AddComponent<BoxCollider>();
                    collider.transform.SetParent(parent, false);
                    collider.transform.SetPositionAndRotation(At(width / 2, 8.5f, -.1f), yaw);
                    collider.size = new Vector3(width, 17f, .22f);
                }
                if (!streetElevation) continue;

                // Wider loggias alternate with narrow projected balconies in the street photographs.
                var widths = side == 10
                    ? new[] { .105f, .080f, .122f, .097f, .134f, .088f, .111f, .120f, .143f }
                    : new[] { .19f, .24f, .15f, .21f, .21f };
                float cursor = 0;
                float entry = side == 10 ? width * .38f : -100f;
                for (int i = 0; i < widths.Length; i++)
                {
                    float bay = width * widths[i];
                    float center = cursor + bay / 2;
                    cursor += bay;
                    bool vaulted = side == 10 ? (i == 0 || i == 3 || i == 4 || i == 6 || i == 7)
                        : (i == 1 || i == 3);
                    float opening = bay * (vaulted ? .80f : .70f);
                    Box(center, 1.65f, .079f, opening, 2.48f, .16f, recess);
                    for (float fence = center - opening / 2 + .12f; fence < center + opening / 2; fence += detail ? .15f : .60f)
                        Box(fence, 1.05f, .185f, .023f, 1.15f, .035f, metal);

                    for (int floor = 0; floor < 4; floor++)
                    {
                        float slabY = 3.6f + floor * 3.10f;
                        float balconyDepth = vaulted ? .63f : .96f;
                        float slider = floor == 3 && vaulted ? opening : Mathf.Min(2.55f, opening * .66f);
                        float sliderX = center + (i % 2 == 0 ? -.13f : .14f) * (opening - slider);
                        Box(sliderX, slabY + 1.10f, .09f, slider, 2.14f, .14f, glass);
                        Box(sliderX, slabY + 1.10f, .178f, .07f, 2.14f, .045f, trim);
                        if (floor < 3 && opening - slider > 1.55f)
                            Box(center + opening * .34f, slabY + 1.36f, .09f, .84f, .90f, .14f, glass);
                        Box(center, slabY, balconyDepth * .47f, opening + .19f, .20f, balconyDepth + .16f, trim);
                        var rail = (i + floor) % 3 == 1 ? trim : metal;
                        Box(center, slabY + 1.01f, balconyDepth, opening, .06f, .055f, rail);
                        Box(center, slabY + .13f, balconyDepth, opening, .075f, .055f, rail);
                        for (float bar = center - opening / 2; bar <= center + opening / 2; bar += detail ? (rail == trim ? .19f : .13f) : .60f)
                            Box(bar, slabY + .56f, balconyDepth, rail == trim ? .06f : .025f, .87f, .045f, rail);
                        if (floor != 3 || !vaulted) continue;

                        // The wider Calle Ocho loggias carry more arches than the avenue bays.
                        int count = side == 11 ? 5 : 3;
                        int curveSteps = detail ? 14 : 5;
                        float space = opening / count;
                        for (int arch = 0; arch < count; arch++)
                        {
                            float x = center - opening * .5f + (arch + .5f) * space;
                            float spring = slabY + 1.74f;
                            float radius = space * .45f;
                            Box(x - space * .5f, slabY + .92f, balconyDepth, .16f, 1.84f, .28f, stucco);
                            for (int step = 0; step < curveSteps; step++)
                            {
                                float angleA = Mathf.PI * step / curveSteps, angleB = Mathf.PI * (step + 1) / curveSteps;
                                var p = At(x + Mathf.Cos(angleA) * radius, spring + Mathf.Sin(angleA) * radius, balconyDepth);
                                var q = At(x + Mathf.Cos(angleB) * radius, spring + Mathf.Sin(angleB) * radius, balconyDepth);
                                var spin = Quaternion.AngleAxis(Mathf.Atan2(q.y - p.y,
                                    Vector3.Dot(q - p, yaw * Vector3.right)) * Mathf.Rad2Deg, normal);
                                body.Box((p + q) * .5f, spin * yaw, new Vector3(Vector3.Distance(p, q) + .03f, .18f, .28f), stucco);
                            }
                        }
                        Box(center + opening * .5f, slabY + .92f, balconyDepth, .16f, 1.84f, .28f, stucco);
                    }

                    // Alternating roof caps and the lower tiled canopy are visible in the aerial source.
                    if (vaulted)
                        TiledSlope(body, At(center, 16.70f, -.45f), yaw, opening + .42f, 3.0f, 37f, detail);
                }

                if (side == 11)
                {
                    TiledSlope(body, At(width / 2, 3.46f, 1.05f), yaw, width, 2.45f, 19f, detail);
                    Box(width / 2, .75f, 1.48f, width, .065f, .075f, metal);
                    for (float u = .15f; u < width; u += detail ? .17f : .65f)
                        Box(u, .42f, 1.48f, .028f, .69f, .04f, metal);
                }
                else
                {
                    float front = width * .42f;
                    TiledSlope(body, At(front + (width - front) / 2, 3.46f, .83f), yaw,
                        width - front, 2.05f, 19f, detail);
                }
                if (entry >= 0)
                {
                    Box(entry, 1.23f, .285f, 2.15f, 2.46f, .19f, glass);
                    Box(entry, 1.23f, .398f, .075f, 2.46f, .045f, metal);
                    Box(entry, 2.85f, .36f, 3.22f, .34f, .10f, sign);
                    Box(entry - 1.73f, 1.55f, .9f, .25f, 3.1f, .25f, trim);
                    Box(entry + 1.73f, 1.55f, .9f, .25f, 3.1f, .25f, trim);
                }
            }

            var renderers = body.Build(bake || detail);
            foreach (var renderer in renderers)
            {
                if (renderer.sharedMaterial != sign) renderer.shadowCastingMode = ShadowCastingMode.On;
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                if (mesh.isReadable) mesh.RecalculateTangents();
            }
            return renderers;
        }

        static void TiledSlope(Megacity.Batches body, Vector3 center, Quaternion yaw, float width, float depth, float slope, bool detail)
        {
            var tilt = yaw * Quaternion.Euler(slope, 0, 0);
            body.Box(center, tilt, new Vector3(width, .135f, depth), tile);
            if (!detail) return;
            for (float u = -width / 2 + .09f; u < width / 2; u += .17f)
            {
                var ridge = center + tilt * new Vector3(u, .085f, 0);
                body.Box(ridge, tilt, new Vector3(.074f, .076f, depth), tile);
            }
        }
    }
}

using System.Collections.Generic;
using ScallywagNights.Characters;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.World
{
    internal sealed class BullyMonument : MonoBehaviour
    {
        internal const float StatueHeight = 175f;
        internal const string PlaceName = "Omar ‘Bully’ Memorial";
        internal static readonly Vector3 Position = new(2570, 0, -510);
        readonly List<Mesh> bakedMeshes = new();
        Material steel, granite, inscription;
        Texture2D inscriptionTexture;

        void Start()
        {
            var catalog = CharacterCatalog.Instance;
            var entry = catalog ? catalog.Get("bully") : null;
            if (entry == null || !entry.prefab) return;
            var shader = Shader.Find("HDRP/Lit");
            if (!shader) return;

            transform.position = Position;
            transform.rotation = Quaternion.Euler(0, 24, 0);
            steel = new Material(shader) { name = "Satin stainless steel" };
            steel.SetColor("_BaseColor", new Color(.55f, .58f, .61f));
            steel.SetFloat("_Metallic", .95f);
            steel.SetFloat("_Smoothness", .57f);
            granite = new Material(shader) { name = "Charcoal granite memorial plinth" };
            granite.SetColor("_BaseColor", new Color(.075f, .083f, .095f));
            granite.SetFloat("_Smoothness", .37f);

            var figure = new GameObject("Bully · 175 m static steel statue").transform;
            figure.SetParent(transform, false);
            var source = Instantiate(entry.prefab, figure);
            source.transform.localPosition = Vector3.zero;
            source.transform.localRotation = Quaternion.identity;
            var animator = source.GetComponentInChildren<Animator>();
            if (animator)
            {
                if (entry.avatar) animator.avatar = entry.avatar;
                if (!animator.runtimeAnimatorController) animator.runtimeAnimatorController = catalog.locomotion;
                animator.applyRootMotion = false;
                animator.Rebind();
                if (animator.runtimeAnimatorController) animator.Update(0);
            }

            var renderers = new List<MeshRenderer>();
            foreach (var rig in source.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh { name = rig.name + " · fixed monument pose" };
                rig.BakeMesh(mesh);
                bakedMeshes.Add(mesh);
                AddSculpturePiece(figure, rig.transform, mesh, renderers);
            }
            foreach (var rigid in source.GetComponentsInChildren<MeshFilter>())
                if (rigid.sharedMesh && rigid.GetComponent<MeshRenderer>())
                    AddSculpturePiece(figure, rigid.transform, rigid.sharedMesh, renderers);
            source.SetActive(false);
            Destroy(source);

            if (renderers.Count == 0)
            {
                Debug.LogWarning("[Bully monument] The canon model has no renderable sculpture mesh.");
                Destroy(figure.gameObject);
                return;
            }
            var bounds = renderers[0].bounds;
            foreach (var piece in renderers) bounds.Encapsulate(piece.bounds);
            if (bounds.size.y < .05f) { Destroy(figure.gameObject); return; }

            float scale = StatueHeight / bounds.size.y;
            const float top = 9.6f;
            var centre = transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            figure.localScale = Vector3.one * scale;
            figure.localPosition = new Vector3(-centre.x * scale, top - centre.y * scale, -centre.z * scale);
            Block("Granite forecourt", new Vector3(0, .16f, 0), new Vector3(30, .32f, 30), granite);
            Block("Lower steel course", new Vector3(0, .63f, 0), new Vector3(22, .62f, 22), steel);
            Block("Main plinth", new Vector3(0, 4.9f, 0), new Vector3(17, 8f, 17), granite);
            Block("Steel crown", new Vector3(0, 9.23f, 0), new Vector3(18.5f, .74f, 18.5f), steel);
            Inscribe();
            Uplight(new Vector3(-7, 1, 10), new Vector3(0, 75, 0));
            Uplight(new Vector3(7, 1, 10), new Vector3(0, 75, 0));
            Debug.Log($"[Bully monument] {StatueHeight:F0} m steel figure installed at {Position}.");
        }

        void AddSculpturePiece(Transform figure, Transform source, Mesh mesh, List<MeshRenderer> renderers)
        {
            if (!mesh || mesh.vertexCount == 0) return;
            var piece = new GameObject(source.name + " · cast steel").transform;
            piece.SetParent(figure, false);
            piece.SetPositionAndRotation(source.position, source.rotation);
            piece.localScale = source.lossyScale;
            piece.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.gameObject.AddComponent<MeshRenderer>();
            var materials = new Material[mesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = steel;
            renderer.sharedMaterials = materials;
            renderers.Add(renderer);
            piece.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        void Block(string label, Vector3 centre, Vector3 size, Material material)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = label;
            cube.transform.SetParent(transform, false);
            cube.transform.localPosition = centre;
            cube.transform.localScale = size;
            cube.GetComponent<Renderer>().sharedMaterial = material;
        }

        void Inscribe()
        {
            var shader = Shader.Find("HDRP/Unlit");
            if (!shader) return;
            inscription = new Material(shader) { name = "Bully memorial dedication" };
            inscriptionTexture = PixelFont.Texture("OMAR  BULLY\nSAVIOR OF MIAMI", new Color(.87f, .92f, .97f),
                new Color(.07f, .09f, .11f), 8, 3, true);
            inscription.SetTexture("_UnlitColorMap", inscriptionTexture);
            var plaque = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(plaque.GetComponent<Collider>());
            plaque.name = "Omar ‘Bully’ · Savior of Miami";
            plaque.transform.SetParent(transform, false);
            plaque.transform.localPosition = new Vector3(0, 5.5f, 8.53f);
            plaque.transform.localRotation = Quaternion.Euler(0, 180, 0);
            plaque.transform.localScale = new Vector3(12, 12f * inscriptionTexture.height / inscriptionTexture.width, 1);
            plaque.GetComponent<Renderer>().sharedMaterial = inscription;
        }

        void Uplight(Vector3 point, Vector3 target)
        {
            var light = new GameObject("Memorial uplight").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = point;
            light.transform.localRotation = Quaternion.LookRotation(target - point);
            light.type = LightType.Spot;
            light.range = 190;
            light.spotAngle = 24;
            light.lightUnit = UnityEngine.Rendering.LightUnit.Lumen;
            light.intensity = 36000;
            light.color = new Color(.65f, .8f, 1);
            if (!light.GetComponent<HDAdditionalLightData>()) light.gameObject.AddComponent<HDAdditionalLightData>();
        }

        void OnDestroy()
        {
            foreach (var mesh in bakedMeshes) if (mesh) Destroy(mesh);
            if (steel) Destroy(steel);
            if (granite) Destroy(granite);
            if (inscription) Destroy(inscription);
            if (inscriptionTexture) Destroy(inscriptionTexture);
        }
    }
}

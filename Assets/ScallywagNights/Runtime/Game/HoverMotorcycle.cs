using UnityEngine;
using ScallywagNights.World;

namespace ScallywagNights.Game
{
    internal static class HoverMotorcycle
    {
        internal static Transform Build(Vector3 position, Quaternion facing, WorldAssets assets)
        {
            var root = new GameObject("Hover motorcycle");
            root.transform.SetPositionAndRotation(position, facing);
            var hull = root.AddComponent<BoxCollider>();
            hull.center = new Vector3(0, .51f, 0);
            hull.size = new Vector3(.92f, .98f, 2.55f);

            void Part(string name, Vector3 at, Vector3 size, Material material, float pitch = 0)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name = name;
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = at;
                part.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
                part.transform.localScale = size;
                var collider = part.GetComponent<Collider>();
                collider.enabled = false;
                Object.Destroy(collider);
                if (material) part.GetComponent<Renderer>().sharedMaterial = material;
            }

            Part("Chassis", new(0, .41f, 0), new(.43f, .35f, 1.42f), assets.metalDark);
            Part("Power tank", new(0, .69f, .28f), new(.49f, .29f, .69f), assets.neonPink, -12);
            Part("Saddle", new(0, .70f, -.36f), new(.33f, .12f, .59f), assets.metalDark);
            Part("Tail", new(0, .55f, -.87f), new(.36f, .22f, .51f), assets.metalDark, -12);
            Part("Handlebar stem", new(0, .76f, .66f), new(.11f, .39f, .12f), assets.metalDark, -22);
            Part("Handlebars", new(0, .97f, .60f), new(.67f, .05f, .09f), assets.metalDark);
            Part("Headlight", new(0, .64f, .74f), new(.32f, .095f, .06f), assets.headlight);
            Part("Brake light", new(0, .57f, -1.14f), new(.30f, .065f, .045f), assets.taillight);
            foreach (float end in new[] { -.88f, .88f })
            {
                foreach (float side in new[] { -.30f, .30f })
                {
                    Part("Lift pod", new(side, .21f, end), new(.27f, .25f, .68f), assets.metalDark);
                    Part("Lift emitter", new(side, .074f, end), new(.20f, .033f, .55f), assets.hoverGlow);
                }
            }

            return root.transform;
        }
    }
}

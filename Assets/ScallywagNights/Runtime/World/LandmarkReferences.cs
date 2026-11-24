using System;
using System.IO;
using UnityEngine;

namespace ScallywagNights.World
{
    internal static class LandmarkReferences
    {
        [Serializable] internal sealed class Outline { public float[] points; }

        [Serializable] internal sealed class Feature
        {
            public string id, name, reconstructionStatus;
            public float x, z;
            public Outline[] outlines;
        }

        [Serializable] sealed class Catalog { public Feature[] features; }

        static Feature[] features;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => features = null;

        internal static Feature[] Features => features ??= Read();

        static Feature[] Read()
        {
            var path = Path.Combine(WorldData.CityFolder, "landmark-reference.json");
            if (!File.Exists(path)) return Array.Empty<Feature>();
            try
            {
                return JsonUtility.FromJson<Catalog>(File.ReadAllText(path))?.features ?? Array.Empty<Feature>();
            }
            catch (Exception error)
            {
                Debug.LogWarning("[landmark references] " + error.Message);
                return Array.Empty<Feature>();
            }
        }
    }
}

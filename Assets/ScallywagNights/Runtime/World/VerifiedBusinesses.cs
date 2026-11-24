using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace ScallywagNights.World
{
    internal static class VerifiedBusinesses
    {
        [Serializable] internal sealed class Business
        {
            public string id, name, address, category, buildingId, source, verifiedOn, interiorStatus;
            public float x, z;
            public float[] footprint;
        }

        [Serializable] sealed class Registry
        {
            public string worldSha256;
            public Business[] businesses;
        }

        static Business[] entries;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => entries = null;

        internal static Business[] Entries => entries ??= Load();

        static Business[] Load()
        {
            var path = Path.Combine(WorldData.CityFolder, "verified-businesses.json");
            if (!File.Exists(path)) return Array.Empty<Business>();
            try
            {
                var registry = JsonUtility.FromJson<Registry>(File.ReadAllText(path));
                using var sha = SHA256.Create();
                var bytes = File.ReadAllBytes(Path.Combine(WorldData.CityFolder, "world.json"));
                string worldHash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                if (registry?.worldSha256 == worldHash && registry.businesses != null) return registry.businesses;
                Debug.LogWarning("[businesses] The city baseline changed. Rebuild verified business locations.");
            }
            catch (Exception error)
            {
                Debug.LogWarning("[businesses] " + error.Message);
            }
            return Array.Empty<Business>();
        }
    }
}

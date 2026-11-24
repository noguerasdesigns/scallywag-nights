using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ScallywagNights.World
{
    // Immutable after loading. A worker only applies a survey to its original footprint.
    internal sealed class SurveyedEnvelopes
    {
        [Serializable] sealed class Profile
        {
            public string id;
            public float height;
            public float[] footprint, originalFootprint, roofTriangles;
        }

        [Serializable] sealed class Catalog { public Profile[] entries; }

        readonly Dictionary<string, Profile> profiles = new();

        internal SurveyedEnvelopes(string folder)
        {
            string path = Path.Combine(folder, "surveyed-envelopes.json");
            if (!File.Exists(path)) return;
            try
            {
                var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(path));
                foreach (var entry in catalog?.entries ?? Array.Empty<Profile>())
                {
                    if (string.IsNullOrEmpty(entry.id) || !(entry.height > 2 && entry.height < 400) ||
                        entry.originalFootprint?.Length < 6 || entry.footprint == null ||
                        entry.roofTriangles == null || entry.roofTriangles.Length % 6 != 0) continue;
                    profiles.Add(entry.id, entry);
                }
            }
            catch (Exception error)
            {
                profiles.Clear();
                Debug.LogWarning("[surveyed envelopes] " + error.Message);
            }
        }

        internal void Apply(RegionalBuildingGeometry.Building building)
        {
            if (building?.id == null || !profiles.TryGetValue(building.id, out var profile)) return;
            var original = building.footprint;
            if (profile.originalFootprint == null || original == null || profile.originalFootprint.Length != original.Length) return;
            for (int index = 0; index < original.Length; index++)
                if (Math.Abs(original[index] - profile.originalFootprint[index]) > .002f) return;
            building.footprint = profile.footprint;
            building.roofTriangles = profile.roofTriangles;
            building.height = profile.height;
            building.holes = null;
            building.surveyedEnvelope = true;
        }
    }
}

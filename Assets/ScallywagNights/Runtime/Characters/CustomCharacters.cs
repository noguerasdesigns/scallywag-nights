using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Characters
{
    [Serializable]
    internal sealed class CustomCharacter
    {
        public string id, name, model;
        public float scale = 1;
        public int tint;
    }

    internal static class CustomCharacters
    {
        const string Key = "customCharacters_v1";
        [Serializable] sealed class Roster { public List<CustomCharacter> entries = new(); }
        static Roster roster;
        static readonly Color[] Colors = { Color.white, new(.53f, .8f, 1f), new(1f, .59f, .7f), new(.66f, 1f, .77f), new(1f, .82f, .54f) };
        internal static readonly string[] TintNames = { "Original", "Ice", "Rose", "Mint", "Amber" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => roster = null;

        static List<CustomCharacter> Entries
        {
            get
            {
                if (roster == null)
                {
                    try { roster = JsonUtility.FromJson<Roster>(PlayerPrefs.GetString(Key, "{}")); }
                    catch (ArgumentException) { }
                    roster ??= new Roster();
                    roster.entries ??= new List<CustomCharacter>();
                }
                return roster.entries;
            }
        }

        internal static IReadOnlyList<CustomCharacter> All => Entries;

        internal static bool IsBase(CharacterEntry entry) => entry != null && entry.prefab && entry.playable &&
            Story.Canon.Character(entry.id)?.playable == true && !Story.Canon.GodTier(entry.id);

        internal static CustomCharacter Find(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith("custom:", StringComparison.Ordinal)) return null;
            foreach (var entry in All) if (entry != null && entry.id == id) return entry;
            return null;
        }

        internal static CharacterEntry Resolve(string id, CharacterCatalog catalog)
        {
            var custom = Find(id);
            var basis = custom == null ? null : catalog.characters.Find(c => c.id == custom.model);
            if (!IsBase(basis)) return null;
            return new CharacterEntry
            {
                id = id, displayName = custom.name, realName = custom.name, sex = basis.sex,
                prefab = basis.prefab, avatar = basis.avatar, faction = Game.Factions.Civilian,
                heightCm = basis.heightCm * Scale(custom), playable = true
            };
        }

        internal static float Scale(CustomCharacter profile) => profile == null ? 1f : Mathf.Clamp(profile.scale, .85f, 1.15f);

        internal static void ApplyTint(GameObject model, int tint)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    var material = materials[slot];
                    if (!material) continue;
                    string property = material.HasProperty("_BaseColor") ? "_BaseColor" :
                        material.HasProperty("_Color") ? "_Color" : null;
                    if (property == null) continue;
                    renderer.GetPropertyBlock(block, slot);
                    Color color = material.GetColor(property);
                    Color tinted = color * Colors[Mathf.Clamp(tint, 0, Colors.Length - 1)];
                    tinted.a = color.a;
                    block.SetColor(property, tinted);
                    renderer.SetPropertyBlock(block, slot);
                }
            }
        }

        internal static string Save(string id, string name, CharacterEntry basis, float scale, int tint)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Length > 28 || !IsBase(basis)) return null;
            var previous = Find(id);
            var entry = previous ?? new CustomCharacter { id = "custom:" + Guid.NewGuid().ToString("N") };
            entry.name = name;
            entry.model = basis.id;
            entry.scale = Mathf.Clamp(scale, .85f, 1.15f);
            entry.tint = Mathf.Clamp(tint, 0, Colors.Length - 1);
            if (previous == null) Entries.Add(entry);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(roster));
            PlayerPrefs.Save();
            return entry.id;
        }
    }
}

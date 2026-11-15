using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ScallywagNights.Characters
{
    internal sealed class CharacterCreator : MonoBehaviour
    {
        const int PreviewLayer = 31;
        readonly List<CharacterEntry> models = new();
        GameObject stage, preview;
        RenderTexture portrait;
        Transform previewAnchor;
        string selectedId, characterName, message;
        int modelIndex, tint;
        float scale, rotation;
        Vector2 rosterScroll;

        internal void Begin()
        {
            models.Clear();
            var catalog = CharacterCatalog.Instance;
            if (catalog) foreach (var entry in catalog.characters)
                if (CustomCharacters.IsBase(entry)) models.Add(entry);
            Select(null);
        }

        void Select(CustomCharacter profile)
        {
            selectedId = profile?.id;
            characterName = profile?.name ?? "";
            scale = CustomCharacters.Scale(profile);
            tint = profile?.tint ?? 0;
            modelIndex = profile == null ? 0 : Mathf.Max(0, models.FindIndex(entry => entry.id == profile.model));
            message = "";
            RebuildPreview();
        }

        void RebuildPreview()
        {
            if (preview) { preview.SetActive(false); Destroy(preview); }
            if (models.Count == 0) return;
            if (!stage)
            {
                stage = new GameObject("Character creator preview");
                stage.transform.position = new Vector3(0, 3000, 0);
                previewAnchor = stage.transform;
                portrait = new RenderTexture(480, 600, 24);
                var camera = new GameObject("Portrait camera").AddComponent<Camera>();
                camera.transform.SetParent(stage.transform, false);
                camera.transform.localPosition = new Vector3(0, 1.05f, 3.7f);
                camera.transform.localRotation = Quaternion.Euler(0, 180, 0);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.035f, .05f, .08f);
                camera.cullingMask = 1 << PreviewLayer;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 8f;
                camera.fieldOfView = 38f;
                camera.targetTexture = portrait;
                var hd = camera.gameObject.AddComponent<HDAdditionalCameraData>();
                hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
                hd.backgroundColorHDR = new Color(.045f, .060f, .085f, 1);
                AddPreviewLight("Portrait key", new Vector3(1.1f, 1.9f, 2.1f), Color.white, 150);
                AddPreviewLight("Portrait fill", new Vector3(-1.3f, 1.2f, 1.4f), new Color(.73f, .84f, 1f), 80);
            }
            var entry = models[modelIndex];
            preview = CharacterCatalog.Instance.Spawn(entry.id, previewAnchor.position, Quaternion.identity, previewAnchor);
            foreach (var child in preview.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = PreviewLayer;
            foreach (var collider in preview.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            UpdatePreview();
        }

        void AddPreviewLight(string lightName, Vector3 position, Color color, float lumens)
        {
            var light = new GameObject(lightName).AddComponent<Light>();
            light.transform.SetParent(stage.transform, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.lightUnit = LightUnit.Lumen;
            light.intensity = lumens;
            light.color = color;
            light.range = 6f;
            light.shadows = LightShadows.None;
            light.gameObject.AddComponent<HDAdditionalLightData>();
        }

        void UpdatePreview()
        {
            if (!preview) return;
            preview.transform.localScale = models[modelIndex].prefab.transform.localScale * scale;
            preview.transform.localRotation = Quaternion.Euler(0, rotation, 0);
            CustomCharacters.ApplyTint(preview, tint);
        }

        internal void Close()
        {
            if (stage) { stage.SetActive(false); Destroy(stage); }
            if (portrait) Destroy(portrait);
            stage = preview = null;
            portrait = null;
        }

        void OnDestroy() => Close();

        internal void Draw(float width, System.Action back)
        {
            float panelWidth = Mathf.Min(width - 40, 1040);
            var panel = new Rect((width - panelWidth) / 2, 85, panelWidth, 730);
            GUI.color = new Color(.035f, .05f, .08f, .98f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(panel.x + 24, panel.y + 20, panel.width - 48, panel.height - 40));
            GUILayout.Label("CHARACTER CREATOR", new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold });
            GUILayout.Space(14);
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(panelWidth * .48f));
            if (GUILayout.Button("New character", GUILayout.Height(38))) Select(null);
            rosterScroll = GUILayout.BeginScrollView(rosterScroll, GUILayout.Height(112));
            foreach (var profile in CustomCharacters.All)
                if (profile != null && GUILayout.Button(profile.name, GUILayout.Height(32))) Select(profile);
            GUILayout.EndScrollView();
            if (models.Count > 0)
            {
                GUILayout.Label("Name");
                characterName = GUILayout.TextField(characterName, 28, GUILayout.Height(34));
                GUILayout.Space(8);
                GUILayout.Label("Base model");
                GUILayout.BeginHorizontal();
                int direction = GUILayout.Button("‹", GUILayout.Width(32), GUILayout.Height(34)) ? -1 : 0;
                GUILayout.Label(models[modelIndex].displayName, GUILayout.Height(34));
                if (GUILayout.Button("›", GUILayout.Width(32), GUILayout.Height(34))) direction = 1;
                GUILayout.EndHorizontal();
                if (direction != 0)
                {
                    modelIndex = (modelIndex + direction + models.Count) % models.Count;
                    RebuildPreview();
                }
                int inches = Mathf.RoundToInt(models[modelIndex].heightCm * scale / 2.54f);
                GUILayout.Label($"Height · {inches / 12} ft {inches % 12} in");
                float newScale = GUILayout.HorizontalSlider(scale, .85f, 1.15f);
                GUILayout.Label("Color tint");
                int newTint = GUILayout.SelectionGrid(tint, CustomCharacters.TintNames, 3, GUILayout.Height(58));
                GUILayout.Label("Rotate preview");
                float newRotation = GUILayout.HorizontalSlider(rotation, -180, 180);
                if (scale != newScale || tint != newTint || rotation != newRotation)
                {
                    scale = newScale;
                    tint = newTint;
                    rotation = newRotation;
                    UpdatePreview();
                }
                GUILayout.Space(14);
                GUILayout.BeginHorizontal();
                GUI.enabled = !string.IsNullOrWhiteSpace(characterName);
                if (GUILayout.Button("Save character", GUILayout.Height(42))) Save(false);
                if (GUILayout.Button("Play in Brickell", GUILayout.Height(42))) Save(true);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            else GUILayout.Label("No playable base models are available.");
            GUILayout.Label(message);
            if (GUILayout.Button("Back", GUILayout.Height(38))) back();
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            if (portrait) GUILayout.Box(portrait, GUILayout.Width(Mathf.Min(420, panelWidth * .43f)), GUILayout.Height(525));
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void Save(bool play)
        {
            selectedId = CustomCharacters.Save(selectedId, characterName, models[modelIndex], scale, tint);
            message = selectedId == null ? "Enter a name to save your character." : "Character saved.";
            if (play && selectedId != null) Story.MainMenu.Launch(selectedId, null);
        }
    }
}

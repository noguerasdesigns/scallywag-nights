// Procedural sound effects (the original game synthesised its audio too): gunshots, hits, UI blips.
using System.Collections.Generic;
using UnityEngine;

namespace ScallywagNights.Game
{
    public static class Sfx
    {
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public static AudioClip Shot(float pitch, float length)
        {
            string key = "shot" + pitch + "_" + length; if (clips.TryGetValue(key, out var c) && c) return c;
            int rate = 44100, n = (int)(rate * length); var d = new float[n]; var r = new System.Random(3);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, env = Mathf.Exp(-t * 26f / length * 0.25f) * (1 - Mathf.Exp(-t * 4000));
                float noise = (float)(r.NextDouble() * 2 - 1); lp += (noise - lp) * Mathf.Clamp01(0.35f * pitch);
                d[i] = Mathf.Clamp((lp * 1.6f + Mathf.Sin(t * 2 * Mathf.PI * 90 * pitch) * Mathf.Exp(-t * 30) * 0.9f) * env, -1, 1);
            }
            c = AudioClip.Create(key, n, 1, rate, false); c.SetData(d, 0); clips[key] = c; return c;
        }

        public static AudioClip Tone(float hz, float length)
        {
            string key = "tone" + hz + "_" + length; if (clips.TryGetValue(key, out var c) && c) return c;
            int rate = 44100, n = (int)(rate * length); var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)rate; d[i] = Mathf.Sin(t * 2 * Mathf.PI * hz) * Mathf.Exp(-t * 9) * 0.5f; }
            c = AudioClip.Create(key, n, 1, rate, false); c.SetData(d, 0); clips[key] = c; return c;
        }

        public static void At(AudioClip clip, Vector3 pos, float volume = 1f, float maxDistance = 120)
        {
            var go = new GameObject("sfx"); go.transform.position = pos;
            var s = go.AddComponent<AudioSource>(); s.clip = clip; s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 4; s.maxDistance = maxDistance; s.volume = volume * GameState.Volume; s.Play();
            Object.Destroy(go, clip.length + 0.1f);
        }

        public static void Ui(float hz = 880) { var cam = Camera.main; if (cam) { var s = cam.GetComponent<AudioSource>(); if (!s) { s = cam.gameObject.AddComponent<AudioSource>(); s.spatialBlend = 0; } s.PlayOneShot(Tone(hz, 0.12f), 0.5f * GameState.Volume); } }
    }
}

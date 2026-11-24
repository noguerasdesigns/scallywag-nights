// Story content lives in data, not code (§9, §18): StreamingAssets/Story/story.json holds campaigns, missions,
// conversations, cinematics and combat barks. Text is keyed by id so it can be localised; a voice file at
// StreamingAssets/Voice/<conversation>_<line>.mp3 (or <cinematic>_<shot>_<line>.mp3) plays with its line.
using System;
using System.IO;
using UnityEngine;

namespace ScallywagNights.Story
{
    [Serializable] public class RepDelta { public string faction; public int delta; }
    [Serializable] public class Campaign { public string id, title, lead, tagline, bio, intro, ending, startAnchor; public string[] missions; public string[] companions; public string[] targets; public bool noDeath; }
    [Serializable] public class Objective
    {
        public string type, text, anchor, conversation, npc, npcName, cinematic, faction, label, item;
        public string[] chars, companions; public float radius = 6, seconds; public int count = 1, guards; public bool undetected, lethal;
    }
    [Serializable] public class Mission { public string id, campaign, title, description, start, onComplete, next, playAs, category = "story", character, giver, giverName, giverAnchor, giverConversation; public string[] requires; public Objective[] objectives; public int rewardCash; public RepDelta[] rep; }
    [Serializable] public class Choice { public string text, next, flag; public RepDelta[] rep; }
    [Serializable] public class Line { public string id, speaker, text, next; public Choice[] choices; }
    [Serializable] public class Conversation { public string id; public Line[] lines; }
    [Serializable] public class CineActor { public string key, character, anchor, anim; public float[] offset, moveTo; public float yaw, moveAt, moveSpeed = 1.4f; public bool hologram; }
    [Serializable] public class Subtitle { public string speaker, text; public float at, dur = 3.5f; }
    [Serializable] public class Shot { public string anchor, lookAt, title; public float[] from, to, look; public float duration = 5, fov = 50; public bool fadeIn, fadeOut; public Subtitle[] lines; }
    [Serializable] public class Cinematic { public string id, next; public CineActor[] actors; public Shot[] shots; }
    [Serializable] public class BarkSet { public string id; public string[] lines; }
    // A world event: when every mission in `requires` has been completed (in any campaign, ever), its cinematic plays once.
    [Serializable] public class StoryEvent { public string id, cinematic, banner; public string[] requires; }

    [Serializable]
    public class StoryFile
    {
        public Campaign[] campaigns; public Mission[] missions; public Conversation[] conversations; public Cinematic[] cinematics; public BarkSet[] barks; public StoryEvent[] events;
        static StoryFile cached;
        public static StoryFile Load()
        {
            if (cached != null) return cached;
            var p = Path.Combine(Application.streamingAssetsPath, "Story", "story.json");
            cached = File.Exists(p) ? JsonUtility.FromJson<StoryFile>(File.ReadAllText(p)) : new StoryFile();
            return cached;
        }
        public Campaign Campaign(string id) => Array.Find(campaigns ?? new Campaign[0], c => c.id == id);
        public Mission Mission(string id) => Array.Find(missions ?? new Mission[0], m => m.id == id);
        public Conversation Conversation(string id) => Array.Find(conversations ?? new Conversation[0], c => c.id == id);
        public Cinematic Cinematic(string id) => Array.Find(cinematics ?? new Cinematic[0], c => c.id == id);
        public string Bark(string id) { var b = Array.Find(barks ?? new BarkSet[0], x => x.id == id); return b == null || b.lines.Length == 0 ? null : b.lines[UnityEngine.Random.Range(0, b.lines.Length)]; }
    }
}

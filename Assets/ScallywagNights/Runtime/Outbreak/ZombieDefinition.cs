// One zombie variant: stats, movement style, behaviour flags, and the art/audio hooks it uses. Edit the assets in
// Assets/ScallywagNights/Resources/Zombies/ in the Inspector (created by Scallywag ▸ Outbreak ▸ Create Default Assets);
// if they don't exist the game builds the same defaults in memory.
using UnityEngine;

namespace ScallywagNights.Outbreak
{
    public enum ZombieGait { Walk, Run, Crawl, Climb }

    [CreateAssetMenu(menuName = "Scallywag Nights/Zombie Definition", fileName = "Zombie")]
    public class ZombieDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string id = "runner";
        public string displayName = "Runner";
        [Tooltip("Relative frequency when an outbreak picks variants (0 = never by chance).")] public float weight = 10;
        public bool elite;
        [Header("Movement")]
        public ZombieGait gait = ZombieGait.Run;
        [Tooltip("Multiplier on normal NPC movement speed (NPC run = 3.4 m/s, walk = 1.4 m/s).")] public float speedMultiplier = 1.8f;
        public float roamSpeed = 1.1f;
        [Tooltip("Climb gait only: metres per second up walls.")] public float climbSpeed = 2.4f;
        [Header("Combat")]
        public float health = 45;
        public float damage = 6;
        public float attackRange = 1.6f;
        public float attackCooldown = 1.0f;
        [Tooltip("Metres a hit shoves the victim (Brute).")] public float knockback;
        [Header("Senses & behaviour")]
        public float detectRange = 28;
        [Tooltip("Lose the target after this many seconds out of sight; then search the last place it was seen.")] public float memorySeconds = 5;
        [Tooltip("Stays low and quiet until close, then pounces (Stalker).")] public bool ambush;
        [Tooltip("Keeps the chase going round corners for longer and flanks (Revenant).")] public bool advancedPursuit;
        [Header("Presentation (hooks; empty = generated placeholder)")]
        public string[] modelIds = { "outlander1" };
        public Color tint = new Color(0.5f, 0.58f, 0.5f);
        public float scale = 1f;
        public AudioClip[] groans, attacks, deaths;
        public string riseTrigger = "", attackTriggers = "Jab,Hook,Cross", hitTrigger = "Hit", deathTrigger = "Die";

        public float ChaseSpeed => gait == ZombieGait.Walk ? 1.4f * speedMultiplier : gait == ZombieGait.Crawl ? 1.4f * speedMultiplier : 3.4f * speedMultiplier;

        public static ZombieDefinition Make(string id, string name, ZombieGait gait, float speed, float hp, float dmg, float weight, string[] models, Color tint, System.Action<ZombieDefinition> extra = null)
        {
            var d = CreateInstance<ZombieDefinition>(); d.name = name; d.id = id; d.displayName = name; d.gait = gait; d.speedMultiplier = speed; d.health = hp; d.damage = dmg; d.weight = weight; d.modelIds = models; d.tint = tint;
            extra?.Invoke(d); return d;
        }

        // The defaults: the four variants in the outbreak brief plus walkers and crawlers.
        public static ZombieDefinition[] Defaults() => new[]
        {
            Make("runner", "Runner", ZombieGait.Run, 1.8f, 45, 6, 40, new[] { "otboy4", "otgirl2", "ochoking2", "twerker", "dex", "scallywag" }, new Color(0.55f, 0.6f, 0.52f), d => { d.detectRange = 32; }),
            Make("shambler", "Shambler", ZombieGait.Walk, 1.0f, 60, 7, 30, new[] { "bigmama", "ingrid", "hale", "outlander2" }, new Color(0.5f, 0.55f, 0.5f), d => { d.detectRange = 20; d.attackCooldown = 1.4f; }),
            Make("crawler", "Crawler", ZombieGait.Crawl, 0.45f, 35, 5, 15, new[] { "outlander2", "ingrid", "dex" }, new Color(0.45f, 0.5f, 0.45f), d => { d.detectRange = 14; d.attackRange = 1.3f; d.roamSpeed = 0.4f; }),
            Make("brute", "Brute", ZombieGait.Walk, 1.1f * 3.4f / 1.4f, 260, 16, 10, new[] { "bodyguard" }, new Color(0.48f, 0.52f, 0.46f), d => { d.knockback = 2.5f; d.attackRange = 2.0f; d.attackCooldown = 1.7f; d.scale = 1.18f; d.attackTriggers = "Hook,Kick"; d.hitTrigger = ""; }),
            Make("stalker", "Stalker", ZombieGait.Climb, 2.2f, 55, 9, 5, new[] { "outlander1", "outlander3" }, new Color(0.42f, 0.47f, 0.44f), d => { d.ambush = true; d.detectRange = 40; d.climbSpeed = 2.8f; }),
            Make("revenant", "Revenant", ZombieGait.Run, 1.5f, 220, 12, 0, new[] { "dog1", "dog2", "dog3", "dog4" }, new Color(0.5f, 0.5f, 0.55f), d => { d.elite = true; d.advancedPursuit = true; d.detectRange = 45; d.memorySeconds = 12; d.attackTriggers = "Jab,Cross,Kick"; }),
        };
    }
}

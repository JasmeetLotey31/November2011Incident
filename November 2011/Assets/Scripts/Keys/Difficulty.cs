using UnityEngine;

public enum DifficultyLevel
{
    /// <summary>Scary and dangerous, but readable: a careful player can hold out.</summary>
    TenseButFair,
    /// <summary>Chaos: walkers and flying flocks everywhere, fast tells, plenty of ammo from kills.</summary>
    Brutal,
    /// <summary>For learning the game: slow tells, light hits, lots of ammo.</summary>
    Easy,
}

/// <summary>
/// One place for every number that decides how hard the hold-out is. The horde director picks the
/// level and applies it to the keys, the pack brain, the player and the ammo restocks.
/// </summary>
public static class Difficulty
{
    public struct Preset
    {
        public float lungeDamage;
        public float windUpSeconds;
        public float grabChance;
        public float grabFailDamage;
        public int grabPresses;
        public int maxRushers;
        public int vulnerableExtraRushers;
        public int blackoutExtraRushers;
        public float regenCap;
        public float regenDelay;
        public int startingReserve;
        public int roundsPerBox;
        /// <summary>Chance a normal kill drops ammo scrap (finishers always drop).</summary>
        public float lootChance;

        // ---- the flying keys and the waves ----
        /// <summary>Every hit the player takes is multiplied by this (bites, swallows, pins, dives, spit...).</summary>
        public float damageTaken;
        /// <summary>Time between one key's attacks, times this (2 = they attack half as often).</summary>
        public float attackGap;
        /// <summary>Keys' health, times this.</summary>
        public float keyHealth;
        /// <summary>Keys per wave, and how many are in the room at once, times these.</summary>
        public float keysPerWave, aliveAtOnce;
        /// <summary>Time between keys arriving, times this.</summary>
        public float spawnGap;
        /// <summary>The nastier moves (swallow, spear, dive, pin...) come this many waves later.</summary>
        public int movesDelay;
        /// <summary>How fast the player's health comes back, times this.</summary>
        public float regenRate;
    }

    public static DifficultyLevel Level = DifficultyLevel.Brutal;

    // NORMAL: a fair fight. Hits a little lighter than Hard, keys a little fewer and slower to come.
    static readonly Preset TenseButFair = new Preset
    {
        lungeDamage = 18f, windUpSeconds = .55f, grabChance = .15f, grabFailDamage = 25f, grabPresses = 6,
        maxRushers = 2, vulnerableExtraRushers = 2, blackoutExtraRushers = 1,
        regenCap = .6f, regenDelay = 4f, startingReserve = 24, roundsPerBox = 8, lootChance = .7f,
        damageTaken = .7f, attackGap = 1.3f, keyHealth = .9f, keysPerWave = .85f, aliveAtOnce = .85f,
        spawnGap = 1.2f, movesDelay = 1, regenRate = 1.25f,
    };

    // EASY: actually easy. A third of the damage, keys that attack far less often and die quicker, smaller waves
    // with only two keys at once to start, the swallow and the pin held back two waves, and your
    // health comes all the way back, fast.
    static readonly Preset Easy = new Preset
    {
        lungeDamage = 10f, windUpSeconds = .75f, grabChance = .08f, grabFailDamage = 14f, grabPresses = 4,
        maxRushers = 1, vulnerableExtraRushers = 1, blackoutExtraRushers = 1,
        regenCap = 1f, regenDelay = 2.5f, startingReserve = 40, roundsPerBox = 12, lootChance = .9f,
        damageTaken = .35f, attackGap = 2.2f, keyHealth = .7f, keysPerWave = .7f, aliveAtOnce = .67f,
        spawnGap = 1.6f, movesDelay = 2, regenRate = 2f,
    };

    // Brutal = CHAOTIC: lots of keys at once and fast tells, but every hit is survivable on its own
    // and kills keep you stocked. Pressure from numbers and speed, not from cheap one-shots.
    static readonly Preset Brutal = new Preset
    {
        lungeDamage = 16f, windUpSeconds = .42f, grabChance = .2f, grabFailDamage = 20f, grabPresses = 6,
        maxRushers = 4, vulnerableExtraRushers = 3, blackoutExtraRushers = 2,
        regenCap = .4f, regenDelay = 4f, startingReserve = 32, roundsPerBox = 10, lootChance = .85f,
        damageTaken = 1f, attackGap = 1f, keyHealth = 1f, keysPerWave = 1f, aliveAtOnce = 1f,
        spawnGap = 1f, movesDelay = 0, regenRate = 1f,
    };

    public static Preset Current => Level == DifficultyLevel.Brutal ? Brutal : Level == DifficultyLevel.Easy ? Easy : TenseButFair;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Level = DifficultyLevel.Brutal;
}

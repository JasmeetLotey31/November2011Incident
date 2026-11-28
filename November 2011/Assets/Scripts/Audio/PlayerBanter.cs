using UnityEngine;

/// <summary>
/// The player talking through the fight (our own recordings): first kill, kills in a row, a wave
/// won, a crowd of keys arriving, getting hurt, emptying the gun. One line at a time, never
/// cut off, with gaps between so it stays a surprise.
/// </summary>
public sealed class PlayerBanter : MonoBehaviour
{
    [Tooltip("Quiet seconds after any line before another may start.")]
    [SerializeField] float gap = 3.5f;
    [Range(0, 1)] [SerializeField] float volume = .7f;

    AudioClip firstKill, moreKills, streak, doubleKill, keysArrive, dying, losing, shooting, waveWon;
    AudioSource source;
    KeyHordeDirector director;
    PlayerVitals vitals;
    Sidearm gun;
    float quietUntil, lastKillAt = -99f, shotWindowStart;
    float nextStreak, nextArrive, nextDying, nextLosing, nextShooting, nextKillLine;
    int kills = -1, streakCount, shotsInWindow, lastAlive;
    bool saidFirstKill;
    AudioClip queued;
    float queuedUntil;

    void Start()
    {
        firstKill = Load("first_kill"); moreKills = Load("more_kills"); streak = Load("kill_streak");
        doubleKill = Load("kill_streak_x2"); keysArrive = Load("keys_arrive"); dying = Load("dying");
        losing = Load("fighting_losing"); shooting = Load("shooting"); waveWon = Load("wave_won");

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false; source.spatialBlend = 0f; source.priority = 8; source.volume = volume;

        director = KeyHordeDirector.Active;
        if (director != null) director.WaveCleared += OnWaveCleared;
        vitals = FindAnyObjectByType<PlayerVitals>();
        if (vitals != null) { vitals.Hurt += OnHurt; vitals.Died += OnDied; }
        nextShooting = Time.time + 12f;
    }

    void OnDestroy()
    {
        if (director != null) director.WaveCleared -= OnWaveCleared;
        if (vitals != null) { vitals.Hurt -= OnHurt; vitals.Died -= OnDied; }
        if (gun != null) gun.Fired -= OnFired;
    }

    static AudioClip Load(string name) => Resources.Load<AudioClip>("Voice/" + name);

    void Update()
    {
        // Follow whichever gun is in hand.
        KeyTarget target = KeyTarget.Current;
        Sidearm now = target != null ? target.Gun : null;
        if (now != gun)
        {
            if (gun != null) gun.Fired -= OnFired;
            gun = now;
            if (gun != null) gun.Fired += OnFired;
        }

        PlayerPoints points = PlayerPoints.Instance;
        if (points != null)
        {
            if (kills < 0) kills = points.Kills;
            while (kills < points.Kills) { kills++; OnKill(); }
        }

        if (director != null)
        {
            // A crowd just showed up.
            int alive = director.Alive;
            if (alive >= 4 && lastAlive < 4 && Time.time >= nextArrive && Say(keysArrive)) nextArrive = Time.time + 45f;
            lastAlive = alive;
        }

        if (queued != null && !source.isPlaying)
        {
            if (Time.time <= queuedUntil) Play(queued);
            queued = null;
        }
    }

    void OnKill()
    {
        streakCount = Time.time - lastKillAt < 3f ? streakCount + 1 : 1;
        lastKillAt = Time.time;
        if (!saidFirstKill) { saidFirstKill = true; Say(firstKill, true); return; }
        if (streakCount == 2 && Time.time >= nextStreak) { if (Say(doubleKill)) nextStreak = Time.time + 12f; }
        else if (streakCount >= 3 && Time.time >= nextStreak) { if (Say(streak)) nextStreak = Time.time + 20f; }
        else if (Time.time >= nextKillLine && Random.value < .35f && Say(moreKills)) nextKillLine = Time.time + 10f;
    }

    void OnWaveCleared(int wave) => Say(waveWon, true);

    void OnHurt(DamageInfo info)
    {
        if (vitals == null || vitals.IsDead) return;
        float health = vitals.Health.Fraction;
        int alive = director != null ? director.Alive : 0;
        if (health < .35f && Time.time >= nextDying) { if (Say(dying)) nextDying = Time.time + 25f; }
        else if (health < .7f && alive >= 3 && Time.time >= nextLosing && Random.value < .6f) { if (Say(losing)) nextLosing = Time.time + 40f; }
    }

    void OnDied()
    {
        // Unless the dying line was only just said.
        if (Time.time >= nextDying - 20f) { source.Stop(); Play(dying); }
    }

    void OnFired()
    {
        if (Time.time - shotWindowStart > 4f) { shotWindowStart = Time.time; shotsInWindow = 0; }
        shotsInWindow++;
        if (Time.time < nextShooting) return;
        // Hosing the room down ("Shooting alot" is the same recording as "Fighting and losing"),
        // or now and then just a shot.
        if (shotsInWindow >= 9) { if (Say(losing)) nextShooting = Time.time + 45f; }
        else if (Random.value < .05f && Say(shooting)) nextShooting = Time.time + 60f;
    }

    /// <summary>Say a line if nothing else is being said. <paramref name="important"/> lines wait their turn instead of being dropped.</summary>
    bool Say(AudioClip clip, bool important = false)
    {
        if (clip == null) return false;
        if (source.isPlaying || Time.time < quietUntil)
        {
            if (important) { queued = clip; queuedUntil = Time.time + 6f; }
            return false;
        }
        Play(clip);
        return true;
    }

    void Play(AudioClip clip)
    {
        if (clip == null) return;
        source.clip = clip;
        source.Play();
        quietUntil = Time.time + clip.length + gap;
    }
}

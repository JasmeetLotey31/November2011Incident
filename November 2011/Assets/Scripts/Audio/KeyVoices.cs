using UnityEngine;

/// <summary>
/// Everything the keys say comes from one recording of ours. Built once per run from it:
/// - the whole recording with an echoing room on it (each key loops this at its own pitch);
/// - short pieces of it, for screams, barks and gurgles.
/// Also gives every key that arrives its own <see cref="KeyVoice"/>.
/// The echo is mixed into the sound once here, so it costs nothing while playing.
/// </summary>
public sealed class KeyVoices : MonoBehaviour
{
    const int Pieces = 5;

    static AudioClip clip;
    static AudioClip[] pieces;
    static bool built;

    /// <summary>The whole recording, with reverb (null if it is missing).</summary>
    public static AudioClip Clip { get { Build(); return clip; } }

    /// <summary>
    /// Play a short piece of the recording on a key's own speaker, at that key's pitch.
    /// False if there is no recording (the caller then plays its old sound).
    /// </summary>
    public static bool Say(Component key, AudioSource speaker, float volume)
    {
        Build();
        if (pieces == null || speaker == null) return false;
        KeyVoice voice = key.GetComponent<KeyVoice>();
        speaker.pitch = (voice != null ? voice.Pitch : 1f) * Random.Range(.92f, 1.1f);
        speaker.PlayOneShot(pieces[Random.Range(0, pieces.Length)], volume);
        return true;
    }

    /// <summary>A last cry left behind where a key died (its own speaker dies with it).</summary>
    public static bool SayAt(Component key, Vector3 at)
    {
        Build();
        if (pieces == null) return false;
        KeyVoice voice = key.GetComponent<KeyVoice>();
        AudioClip piece = pieces[Random.Range(0, pieces.Length)];
        var go = new GameObject("Key Death Cry");
        go.transform.position = at;
        var s = go.AddComponent<AudioSource>();
        s.clip = piece; s.pitch = (voice != null ? voice.Pitch : 1f) * .85f;
        s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 5f; s.maxDistance = 45f; s.dopplerLevel = 0f;
        s.volume = 1f;
        s.Play();
        Object.Destroy(go, piece.length / s.pitch + .2f);
        return true;
    }

    static void Build()
    {
        if (built) return;
        built = true;
        AudioClip dry = Resources.Load<AudioClip>("Voice/key_voice");
        if (dry == null) return;
        int rate = dry.frequency, channels = dry.channels, frames = dry.samples;
        var raw = new float[frames * channels];
        if (!dry.GetData(raw, 0)) { clip = dry; return; }
        var mono = new float[frames];
        for (int i = 0; i < frames; i++)
        {
            float sum = 0f;
            for (int c = 0; c < channels; c++) sum += raw[i * channels + c];
            mono[i] = sum / channels;
        }

        float[] wet = Reverb(mono, rate);
        clip = Make("Key Voice", wet, rate);

        // Equal pieces, each with its echo ringing out and soft edges so none of them click.
        pieces = new AudioClip[Pieces];
        int length = frames / Pieces, tail = rate * 35 / 100, fade = rate / 100;
        for (int p = 0; p < Pieces; p++)
        {
            int start = p * length, n = Mathf.Min(length + tail, wet.Length - start);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float edge = Mathf.Min(1f, i / (float)fade) * Mathf.Clamp01((n - i) / (float)tail);
                data[i] = wet[start + i] * edge;
            }
            pieces[p] = Make("Key Voice " + p, data, rate);
        }
    }

    /// <summary>A metal hall: four echoes feeding back at different lengths, smeared, mixed under the voice.</summary>
    static float[] Reverb(float[] dry, int rate)
    {
        int n = dry.Length + rate * 9 / 10;
        var wet = new float[n];
        float[] delaysMs = { 29.7f, 37.1f, 41.1f, 53.7f };
        foreach (float ms in delaysMs)
        {
            int d = Mathf.Max(1, Mathf.RoundToInt(ms * rate / 1000f));
            var line = new float[n];
            for (int i = 0; i < n; i++)
            {
                float input = i < dry.Length ? dry[i] : 0f;
                line[i] = input + (i >= d ? line[i - d] * .78f : 0f);
                wet[i] += line[i] * .25f;
            }
        }
        // Smear the echoes together and take the hiss off them.
        int ap = Mathf.RoundToInt(.005f * rate);
        var smeared = new float[n];
        float low = 0f, peak = 0f;
        for (int i = 0; i < n; i++)
        {
            float delayedIn = i >= ap ? wet[i - ap] : 0f, delayedOut = i >= ap ? smeared[i - ap] : 0f;
            smeared[i] = -.6f * wet[i] + delayedIn + .6f * delayedOut;
            low += (smeared[i] - low) * .35f;
            float mixed = (i < dry.Length ? dry[i] * .8f : 0f) + low * .4f;
            wet[i] = mixed;
            peak = Mathf.Max(peak, Mathf.Abs(mixed));
        }
        // Always left with headroom: several keys talk at once.
        if (peak > 0f) for (int i = 0; i < n; i++) wet[i] *= .85f / peak;
        return wet;
    }

    static AudioClip Make(string name, float[] data, int rate)
    {
        AudioClip made = AudioClip.Create(name, data.Length, 1, rate, false);
        made.SetData(data, 0);
        return made;
    }

    float nextLook;

    void Update()
    {
        if (Time.time < nextLook) return;
        nextLook = Time.time + .25f;
        var flyers = KeyHorde.Flyers;
        for (int i = 0; i < flyers.Count; i++)
            if (flyers[i] != null && flyers[i].GetComponent<KeyVoice>() == null) flyers[i].gameObject.AddComponent<KeyVoice>();
        var walkers = KeyHorde.Members;
        for (int i = 0; i < walkers.Count; i++)
            if (walkers[i] != null && walkers[i].GetComponent<KeyVoice>() == null) walkers[i].gameObject.AddComponent<KeyVoice>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { clip = null; pieces = null; built = false; }
}

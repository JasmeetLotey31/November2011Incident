using UnityEngine;

/// <summary>
/// The voice of one key: the same recording for every key (with an echoing room on it), but each
/// one says it at its own speed and pitch. Some are deep and slow, some fast and squeaky, and no
/// two sound alike. It replaces the old chanting loop. Added to every key as it arrives
/// (see <see cref="KeyVoices"/>).
/// </summary>
public sealed class KeyVoice : MonoBehaviour
{
    /// <summary>This key's playback speed (1 = as recorded). Slower is deeper.</summary>
    public float Pitch { get; private set; } = 1f;

    AudioSource source;
    AudioSource[] others;
    float next;

    void Awake()
    {
        // A third deep and slow, a third fast and squeaky, the rest in between.
        float roll = Random.value;
        Pitch = roll < .34f ? Random.Range(.5f, .72f) : roll < .67f ? Random.Range(.8f, 1.2f) : Random.Range(1.4f, 1.95f);
    }

    void Start()
    {
        AudioClip clip = KeyVoices.Clip;
        if (clip == null) { enabled = false; return; }
        others = GetComponentsInChildren<AudioSource>(true);
        foreach (AudioSource other in others) if (other.loop || other.playOnAwake) other.mute = true;
        source = gameObject.AddComponent<AudioSource>();
        source.clip = clip; source.playOnAwake = false; source.loop = false;
        source.spatialBlend = 1f; source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 5f; source.maxDistance = 45f; source.dopplerLevel = 0f;
        source.volume = Random.Range(.7f, .9f); source.priority = 140;
        source.pitch = Pitch;
        next = Time.time + Random.Range(.1f, 1.5f);
    }

    void Update()
    {
        // The old chanting and whispering loops are never heard: this is the only voice a key has.
        for (int i = 0; i < others.Length; i++)
            if (others[i] != null && others[i].loop) others[i].mute = true;
        if (source.isPlaying || Time.time < next) return;
        source.Play();
        next = Time.time + source.clip.length / Pitch + Random.Range(.8f, 4f);
    }
}

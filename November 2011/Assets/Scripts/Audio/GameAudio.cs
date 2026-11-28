using UnityEngine;

/// <summary>
/// The sound that outlives a level: quiet background music and the menu beeps. Both keep
/// playing while the game is paused. One of these, made on first use.
/// </summary>
public sealed class GameAudio : MonoBehaviour
{
    /// <summary>The music sits under everything else.</summary>
    const float MusicVolume = .07f;

    static GameAudio instance;
    AudioSource music, ui;

    public static GameAudio Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("Game Audio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
        return instance;
    }

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("Music/background");
        music.loop = true; music.playOnAwake = false; music.spatialBlend = 0f;
        music.volume = MusicVolume; music.priority = 0; music.ignoreListenerPause = true;
        if (music.clip != null) music.Play();

        // Overall level: everything a notch down, so loud moments stay clean.
        AudioListener.volume = .7f;
        ui = gameObject.AddComponent<AudioSource>();
        ui.playOnAwake = false; ui.spatialBlend = 0f; ui.priority = 0; ui.ignoreListenerPause = true;
    }

    /// <summary>A menu sound or a line that must play even while paused.</summary>
    public static void PlayUi(AudioClip clip, float volume = 1f)
    {
        if (clip != null) Ensure().ui.PlayOneShot(clip, volume);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;
}

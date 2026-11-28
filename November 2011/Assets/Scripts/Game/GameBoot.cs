using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds the parts every hold-out level gets, with nothing to set up in the scene: the music, the
/// alarm (sirens and red lighting), the player's voice lines, the keys' voices, and the tutorial.
/// </summary>
public static class GameBoot
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Setup();
    }

    // The scene Play mode starts in may not report itself as loaded (Editor play mode options).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Setup()
    {
        if (GameObject.Find("Station Extras") != null) return;
        // Only levels with a horde to hold out against.
        if (Object.FindAnyObjectByType<KeyHordeDirector>() == null) return;
        GameAudio.Ensure();
        CrtScreen.Ensure();
        var go = new GameObject("Station Extras");
        go.AddComponent<StationAlarm>();
        go.AddComponent<PlayerBanter>();
        go.AddComponent<KeyVoices>();
        if (GameSession.Current == GameSession.Mode.Tutorial || !GameSession.HasPlayedBefore) go.AddComponent<Tutorial>();
    }
}

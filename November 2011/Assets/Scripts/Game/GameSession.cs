using UnityEngine;

/// <summary>
/// What the player picked on the title screen, kept between scene reloads (and the difficulty and
/// "has played before" between runs of the game, in PlayerPrefs).
/// </summary>
public static class GameSession
{
    public enum Mode { Holdout, Tutorial }

    const string DifficultyKey = "n11.difficulty";
    const string PlayedKey = "n11.played";

    /// <summary>Set before a reload so the level starts straight away instead of on the title.</summary>
    public static bool SkipTitle;
    public static Mode Current = Mode.Holdout;

    /// <summary>Order on the menu: easy, normal, hard.</summary>
    public static readonly DifficultyLevel[] Levels = { DifficultyLevel.Easy, DifficultyLevel.TenseButFair, DifficultyLevel.Brutal };
    public static readonly string[] LevelNames = { "EASY", "NORMAL", "HARD" };

    public static int DifficultyIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, Levels.Length - 1);
        set { PlayerPrefs.SetInt(DifficultyKey, Mathf.Clamp(value, 0, Levels.Length - 1)); PlayerPrefs.Save(); }
    }

    /// <summary>The level the horde should run at (the tutorial is always easy).</summary>
    public static DifficultyLevel ChosenLevel => Current == Mode.Tutorial ? DifficultyLevel.Easy : Levels[DifficultyIndex];

    public static bool HasPlayedBefore
    {
        get => PlayerPrefs.GetInt(PlayedKey, 0) != 0;
        set { PlayerPrefs.SetInt(PlayedKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { SkipTitle = false; Current = Mode.Holdout; }
}

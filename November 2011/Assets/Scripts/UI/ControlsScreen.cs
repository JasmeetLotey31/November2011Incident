using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The title screen and the pause menu: a plain list you move through with W/S (or the arrows,
/// or the mouse) and pick with Enter.
///   Title:  START / TUTORIAL / DIFFICULTY / CONTROLS / QUIT
///   Pause:  RESUME / CONTROLS / RESTART / TITLE SCREEN / QUIT   (Esc in game)
/// The game is frozen behind it. A restart after death skips the title.
/// Built at runtime (no prefab). Put it on any object in the level.
/// </summary>
[DisallowMultipleComponent]
public sealed class ControlsScreen : MonoBehaviour
{
    [SerializeField] string title = "NOVEMBER 2011 INCIDENT";

    enum Page { Title, Pause, Controls }

    /// <summary>True while a menu is up (the game is frozen).</summary>
    public static bool Showing { get; private set; }

    const int MaxItems = 6;
    static readonly Color Dim = new Color(.45f, .43f, .4f, 1f);

    GameObject root;
    Text headline, footer, controlsLeft, controlsRight;
    readonly Text[] items = new Text[MaxItems];
    string[] labels = new string[0];
    Page page, backTo;
    int selected, difficulty;
    bool quitting;
    FirstPersonController motor;
    PlayerVitals vitals;
    Vector2 lastMouse;
    Camera uiCamera;
    readonly Image[] meter = new Image[3];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Showing = false;

    void Awake()
    {
        motor = FindAnyObjectByType<FirstPersonController>();
        vitals = FindAnyObjectByType<PlayerVitals>();
        difficulty = GameSession.DifficultyIndex;
        Build();
        root.SetActive(false);
    }

    void Start()
    {
        if (GameSession.SkipTitle) GameSession.SkipTitle = false;
        else Open(Page.Title);
    }

    void OnDestroy()
    {
        if (Showing) { Time.timeScale = 1f; AudioListener.pause = false; Showing = false; }
        if (root != null) Destroy(root);
    }

    // ---------------- opening and closing ----------------

    void Open(Page which)
    {
        Showing = true;
        root.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true;
        // The look controller recaptures the mouse on any click; keep it off until we are done.
        if (motor != null) motor.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Go(which);
    }

    void Close()
    {
        Showing = false;
        root.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (motor != null) motor.enabled = true; // re-locks the cursor
    }

    void Go(Page which)
    {
        if (which == Page.Controls) backTo = page;
        page = which;
        selected = 0;
        bool controls = which == Page.Controls;
        controlsLeft.gameObject.SetActive(controls);
        controlsRight.gameObject.SetActive(controls);
        headline.text = which == Page.Title ? title : which == Page.Pause ? "PAUSED" : "CONTROLS";
        footer.text = controls ? "ENTER  BACK" : "W / S  SELECT        ENTER  OK";
        Refresh();
    }

    void Refresh()
    {
        switch (page)
        {
            case Page.Title:
                labels = new[] { "START", "TUTORIAL", "DIFFICULTY   " + GameSession.LevelNames[difficulty], "CONTROLS", "QUIT" };
                break;
            case Page.Pause:
                labels = new[] { "RESUME", "CONTROLS", "RESTART", "TITLE SCREEN", "QUIT" };
                break;
            default:
                labels = new[] { "BACK" };
                break;
        }
        float top = page == Page.Controls ? -330f : 90f;
        for (int i = 0; i < MaxItems; i++)
        {
            bool used = i < labels.Length;
            items[i].gameObject.SetActive(used);
            if (!used) continue;
            items[i].rectTransform.anchoredPosition = new Vector2(0f, top - i * 84f);
            items[i].text = i == selected ? "> " + labels[i] + " <" : labels[i];
            items[i].color = i == selected ? HudKit.Ivory : Dim;
        }
        // The difficulty meter: one block per level, filled up to the one picked.
        for (int i = 0; i < meter.Length; i++)
        {
            meter[i].gameObject.SetActive(page == Page.Title);
            meter[i].color = i <= difficulty ? (difficulty == 2 ? HudKit.Danger : HudKit.Ivory) : new Color(.2f, .19f, .18f, 1f);
        }
    }

    // ---------------- input ----------------

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        bool escape = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);

        if (!Showing)
        {
            bool dead = vitals != null && vitals.IsDead;
            if (!dead && escape) Open(Page.Pause);
            return;
        }
        if (quitting) return;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        // The picked line blinks, like an old console menu.
        if (selected < labels.Length)
            items[selected].color = Mathf.Repeat(Time.unscaledTime, .5f) < .32f ? HudKit.Ivory : HudKit.Danger;

        if (escape)
        {
            if (page == Page.Controls) { Beep(Synth.BlipOk); Go(backTo); }
            else if (page == Page.Pause) Close();
            return;
        }

        int move = 0, side = 0;
        if (keyboard != null)
        {
            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame) move = -1;
            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) move = 1;
            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame) side = -1;
            if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) side = 1;
        }
        if (pad != null)
        {
            if (pad.dpad.up.wasPressedThisFrame) move = -1;
            if (pad.dpad.down.wasPressedThisFrame) move = 1;
            if (pad.dpad.left.wasPressedThisFrame) side = -1;
            if (pad.dpad.right.wasPressedThisFrame) side = 1;
        }
        if (move != 0) Select((selected + move + labels.Length) % labels.Length);

        // The mouse picks whatever line it is over (only when it moves, so it doesn't fight the keys).
        bool mouseOver = false;
        if (mouse != null)
        {
            Vector2 at = mouse.position.ReadValue();
            int over = -1;
            for (int i = 0; i < labels.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(items[i].rectTransform, at, uiCamera)) over = i;
            mouseOver = over >= 0;
            if (mouseOver && over != selected && (at - lastMouse).sqrMagnitude > .01f) Select(over);
            lastMouse = at;
        }

        bool isDifficulty = page == Page.Title && selected == 2;
        if (side != 0 && isDifficulty) { ChangeDifficulty(side); return; }

        // Mouse on release, so the click that starts the game does not also fire the gun.
        bool ok = (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                  || (pad != null && pad.buttonSouth.wasPressedThisFrame)
                  || (mouseOver && mouse.leftButton.wasReleasedThisFrame);
        if (ok) Pick();
    }

    void Select(int index)
    {
        selected = index;
        Beep(Synth.BlipMove);
        Refresh();
    }

    void ChangeDifficulty(int step)
    {
        int count = GameSession.LevelNames.Length;
        difficulty = (difficulty + step + count) % count;
        GameSession.DifficultyIndex = difficulty;
        Beep(Synth.BlipMove);
        Refresh();
    }

    void Pick()
    {
        Beep(Synth.BlipOk);
        string choice = labels[selected];
        if (page == Page.Controls) { Go(backTo); return; }
        if (choice.StartsWith("DIFFICULTY")) { ChangeDifficulty(1); return; }
        switch (choice)
        {
            case "START": StartGame(GameSession.Mode.Holdout); break;
            case "TUTORIAL": StartGame(GameSession.Mode.Tutorial); break;
            case "RESUME": Close(); break;
            case "CONTROLS": Go(Page.Controls); break;
            case "RESTART": Reload(true); break;
            case "TITLE SCREEN": GameSession.Current = GameSession.Mode.Holdout; Reload(false); break;
            case "QUIT": StartCoroutine(Quit()); break;
        }
    }

    void StartGame(GameSession.Mode mode)
    {
        // The level was set up for the mode and difficulty it loaded with: if either changed, load it again.
        bool same = mode == GameSession.Current && Difficulty.Level == (mode == GameSession.Mode.Tutorial ? DifficultyLevel.Easy : GameSession.Levels[difficulty]);
        GameSession.Current = mode;
        if (same) Close();
        else Reload(true);
    }

    void Reload(bool skipTitle)
    {
        GameSession.SkipTitle = skipTitle;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Showing = false;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0) { SceneManager.LoadScene(scene.buildIndex); return; }
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
    }

    /// <summary>Says goodbye first, then leaves.</summary>
    IEnumerator Quit()
    {
        quitting = true;
        AudioClip bye = Resources.Load<AudioClip>("Voice/quit_game");
        for (int i = 0; i < labels.Length; i++) items[i].gameObject.SetActive(false);
        headline.text = "BYE";
        footer.text = "";
        if (bye != null)
        {
            GameAudio.PlayUi(bye);
            yield return new WaitForSecondsRealtime(bye.length + .2f);
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static void Beep(AudioClip clip) => GameAudio.PlayUi(clip, .5f);

    // ---------------- layout ----------------

    void Build()
    {
        root = HudKit.Canvas("Menu", 1000);
        Transform t = root.transform;
        var canvas = root.GetComponent<Canvas>();
        uiCamera = canvas.renderMode == RenderMode.ScreenSpaceCamera ? canvas.worldCamera : null;
        Image dim = HudKit.Img("Dim", t, new Color(0f, 0f, 0f, .86f));
        HudKit.Stretch(dim.rectTransform);

        headline = HudKit.Txt("Title", t, 96, TextAnchor.MiddleCenter);
        headline.color = HudKit.Danger;
        HudKit.Place(headline.rectTransform, new Vector2(.5f, 1f), new Vector2(0f, -130f), new Vector2(1800f, 130f));
        Image rule = HudKit.Img("Rule", t, HudKit.Danger);
        HudKit.Place(rule.rectTransform, new Vector2(.5f, 1f), new Vector2(0f, -250f), new Vector2(900f, 6f));

        for (int i = 0; i < MaxItems; i++)
        {
            items[i] = HudKit.Txt("Item " + i, t, 52, TextAnchor.MiddleCenter);
            HudKit.Place(items[i].rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(900f, 72f));
        }

        for (int i = 0; i < meter.Length; i++)
        {
            meter[i] = HudKit.Img("Difficulty " + i, t, HudKit.Ivory);
            HudKit.Place(meter[i].rectTransform, new Vector2(.5f, .5f), new Vector2(380f + i * 46f, 90f - 2 * 84f), new Vector2(34f, 44f));
        }

        controlsLeft = HudKit.Txt("Controls Left", t, 36, TextAnchor.UpperLeft);
        controlsLeft.lineSpacing = 1.15f;
        controlsLeft.text = "W A S D       MOVE\nSHIFT         SPRINT\nSPACE         JUMP\nMOUSE         LOOK\nLEFT CLICK    SHOOT\nRIGHT CLICK   AIM\nR             RELOAD";
        HudKit.Place(controlsLeft.rectTransform, new Vector2(.5f, .5f), new Vector2(-420f, 40f), new Vector2(700f, 520f));
        controlsRight = HudKit.Txt("Controls Right", t, 36, TextAnchor.UpperLeft);
        controlsRight.lineSpacing = 1.15f;
        controlsRight.text = "1 / 2    SWITCH GUNS\nE        PICK UP / HOLD TO BUY\nLEFT ALT DASH\nV        KICK\nF        FLASHLIGHT\nESC      PAUSE";
        HudKit.Place(controlsRight.rectTransform, new Vector2(.5f, .5f), new Vector2(430f, 40f), new Vector2(700f, 520f));

        footer = HudKit.Txt("Footer", t, 30, TextAnchor.MiddleCenter);
        footer.color = Dim;
        HudKit.Place(footer.rectTransform, new Vector2(.5f, 0f), new Vector2(0f, 70f), new Vector2(1400f, 40f));
    }
}

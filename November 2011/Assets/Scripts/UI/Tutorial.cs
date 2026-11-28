using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Teaches the game one line at a time: "do this" at the top of the screen, and it moves on when
/// you have done it. The keys are held back until it is over.
/// - The first time you ever press START: a few quick steps (move, shoot, reload), then wave 1.
/// - TUTORIAL on the title screen: every mechanic, with live keys to practise on, then back to the title.
/// TAB skips a step. Added by <see cref="GameBoot"/>.
/// </summary>
public sealed class Tutorial : MonoBehaviour
{
    sealed class Step
    {
        public string title, text;
        public Action begin;
        public Func<bool> done;
    }

    readonly List<Step> steps = new List<Step>();
    GameObject root;
    Text titleText, bodyText, countText;
    Image panel;
    KeyHordeDirector director;
    KeyTarget player;
    PlayerCloseCombat close;
    int index = -1;
    float stepStarted, moved, sprinted;
    Vector3 lastPosition;
    int shots;
    bool reloaded, kicked, dashed, switched, jumped, light0;
    Sidearm gun, firstGun;
    KeyFlyer practiceKey;
    bool full, holding, finished;

    void Start()
    {
        full = GameSession.Current == GameSession.Mode.Tutorial;
        director = KeyHordeDirector.Active;
        player = KeyTarget.Current;
        if (player == null) { enabled = false; return; }
        close = player.GetComponent<PlayerCloseCombat>();
        if (close != null) { close.Kicked += OnKicked; close.Dashed += OnDashed; }
        lastPosition = player.Position;
        Build();
        if (full) FullSteps(); else QuickSteps();
        root.SetActive(false);
    }

    void OnDestroy()
    {
        if (close != null) { close.Kicked -= OnKicked; close.Dashed -= OnDashed; }
        if (gun != null) { gun.Fired -= OnFired; gun.ReloadStarted -= OnReload; }
        if (root != null) Destroy(root);
    }

    void OnKicked() => kicked = true;
    void OnDashed() => dashed = true;
    void OnFired() => shots++;
    void OnReload() => reloaded = true;

    // ---------------- the lessons ----------------

    void QuickSteps()
    {
        Add("MOVE", "W A S D", null, () => moved > 3f);
        Add("SHOOT", "LEFT CLICK", null, () => shots >= 2);
        Add("RELOAD", "R", null, () => reloaded);
        Add("KICK  /  DASH", "V  /  LEFT ALT", null, () => kicked || dashed);
        Add("HERE THEY COME", "SHOOT THEM IN THE MOUTH", null, () => Since > 2.5f);
    }

    void FullSteps()
    {
        Add("MOVE", "W A S D TO WALK.  MOUSE TO LOOK.", null, () => moved > 4f);
        Add("SPRINT", "HOLD SHIFT WHILE YOU MOVE.", null, () => sprinted > 1.2f);
        Add("JUMP", "SPACE.  JUMP OVER A SWINGING TONGUE.", null, () => jumped);
        Add("SHOOT", "LEFT CLICK.  FIRE THREE SHOTS.", null, () => shots >= 3);
        Add("AIM", "HOLD RIGHT CLICK.  SLOWER, BUT TIGHTER.", null, () => gun != null && gun.AimAmount > .9f);
        Add("RELOAD", "R.  THEY RUSH YOU WHILE YOU RELOAD.", null, () => reloaded);
        Add("FLASHLIGHT", "F.  YOU NEED IT WHEN THE POWER DIES.", () => light0 = player.FlashlightOn, () => player.FlashlightOn != light0);
        Add("DASH", "LEFT ALT.  NOTHING CAN HIT YOU MID-DASH.", null, () => dashed);
        Add("KICK", "V.  KICK A KEY THAT IS STAGGERED OR STUCK IN THE FLOOR.", null, () => kicked);
        Add("POINTS", "HITS AND KILLS EARN POINTS.  HERE ARE 2000.\nHOLD E AT A WEAPON LOCKER ON THE WALL TO BUY A GUN.",
            () => { firstGun = player.Gun; if (PlayerPoints.Instance != null) PlayerPoints.Instance.Add(2000, "TUTORIAL"); },
            () => player.Gun != firstGun);
        Add("SWITCH GUNS", "1 / 2 OR THE MOUSE WHEEL.  YOU CARRY TWO.", () => { firstGun = player.Gun; switched = false; }, () => switched);
        Add("A KEY", "ONE IS COMING.  SHOOT INTO ITS OPEN MOUTH.\nTHE BLADE IS ARMOURED.  THE THROAT IS NOT.", SpawnKey, KeyDead);
        Add("ANOTHER", "SHOOT IT UNTIL IT STAGGERS, THEN KICK IT WITH V.", SpawnKey, KeyDead);
        Info("DIVES", "A RED GLOW ON THE FLOOR UNDER YOU MEANS ONE IS DIVING AT YOU.  MOVE.");
        Info("TONGUES", "IF A TONGUE GRABS YOU, SHOOT THE TONGUE OR DASH TO RIP FREE.");
        Info("PINNED", "IF ONE PINS YOU DOWN, MASH A AND D TO SHOVE IT BACK, THEN V TO STAB.");
        Info("SWALLOWED", "INSIDE A MOUTH, SHOOT THE THROAT OR MASH V BEFORE IT BITES.");
        Info("SCRAP", "DEAD KEYS DROP AMMO AND HEALTH.  WALK OVER IT.\nAMMO BOXES ARRIVE BETWEEN WAVES.  E TO GRAB.");
        Info("LIGHTS OUT", "WHEN A KEY SCREAMS THE POWER DIES AND THEY ALL COME.  FLASHLIGHT ON.");
        Info("THAT IS EVERYTHING", "SURVIVE THE WAVES.  GOOD LUCK.");
    }

    void Add(string title, string text, Action begin, Func<bool> done) => steps.Add(new Step { title = title, text = text, begin = begin, done = done });

    void Info(string title, string text) =>
        Add(title, text + "\nENTER  NEXT", null, () => Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame));

    float Since => Time.time - stepStarted;

    void SpawnKey()
    {
        practiceKey = director != null ? director.SpawnLoneKey() : null;
        // Start each fight healthy and loaded.
        if (player.Health != null) player.Health.ResetHealth();
        if (player.Gun != null) player.Gun.AddReserve(24);
    }

    bool KeyDead() => practiceKey == null || practiceKey.IsDead;

    // ---------------- running them ----------------

    void Update()
    {
        if (finished) return;
        // Hold the horde back (its Start has run by now, so the player is fully set up).
        if (!holding && director != null) { director.enabled = false; holding = true; }
        if (ControlsScreen.Showing || Time.timeScale <= 0f) { root.SetActive(false); return; }
        if (player == null || player.IsDead) { root.SetActive(false); return; }
        root.SetActive(true);
        if (index < 0) Next();

        Track();
        Keyboard keyboard = Keyboard.current;
        bool skip = keyboard != null && keyboard.tabKey.wasPressedThisFrame;
        if (skip || (Since > .4f && steps[index].done()))
        {
            GameAudio.PlayUi(Synth.BlipOk, .4f);
            Next();
        }
    }

    void Track()
    {
        Vector3 at = player.Position;
        Vector3 step = at - lastPosition; step.y = 0f;
        lastPosition = at;
        if (step.magnitude < 2f) moved += step.magnitude;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.leftShiftKey.isPressed && step.sqrMagnitude > 1e-6f) sprinted += Time.deltaTime;
            if (keyboard.spaceKey.wasPressedThisFrame) jumped = true;
        }
        Sidearm now = player.Gun;
        if (now != gun)
        {
            if (gun != null) { gun.Fired -= OnFired; gun.ReloadStarted -= OnReload; switched = true; }
            gun = now;
            if (gun != null) { gun.Fired += OnFired; gun.ReloadStarted += OnReload; }
        }
    }

    void Next()
    {
        index++;
        if (index >= steps.Count) { Finish(); return; }
        stepStarted = Time.time;
        moved = sprinted = 0f;
        shots = 0;
        reloaded = kicked = dashed = jumped = false;
        Step s = steps[index];
        s.begin?.Invoke();
        titleText.text = s.title;
        bodyText.text = s.text;
        countText.text = (index + 1) + " / " + steps.Count + "     TAB  SKIP";
        int lines = s.text.Split('\n').Length;
        panel.rectTransform.sizeDelta = new Vector2(1500f, 110f + lines * 72f);
    }

    void Finish()
    {
        finished = true;
        root.SetActive(false);
        GameSession.HasPlayedBefore = true;
        if (!full)
        {
            if (director != null) director.enabled = true; // wave 1
            return;
        }
        // Back to the title, ready for the real thing.
        GameSession.Current = GameSession.Mode.Holdout;
        GameSession.SkipTitle = false;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0) { SceneManager.LoadScene(scene.buildIndex); return; }
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
    }

    void Build()
    {
        root = HudKit.Canvas("Tutorial", 300);
        Transform t = root.transform;
        panel = HudKit.Img("Panel", t, new Color(0f, 0f, 0f, .7f));
        HudKit.Place(panel.rectTransform, new Vector2(.5f, 1f), new Vector2(0f, -150f), new Vector2(1500f, 200f));
        Image bar = HudKit.Img("Bar", panel.transform, HudKit.Danger);
        bar.rectTransform.anchorMin = new Vector2(0f, 1f);
        bar.rectTransform.anchorMax = new Vector2(1f, 1f);
        bar.rectTransform.pivot = new Vector2(.5f, 1f);
        bar.rectTransform.sizeDelta = new Vector2(0f, 6f);
        bar.rectTransform.anchoredPosition = Vector2.zero;

        titleText = HudKit.Txt("Title", panel.transform, 60, TextAnchor.UpperCenter);
        titleText.color = HudKit.Danger;
        HudKit.Place(titleText.rectTransform, new Vector2(.5f, 1f), new Vector2(0f, -18f), new Vector2(1440f, 70f));
        bodyText = HudKit.Txt("Body", panel.transform, 36, TextAnchor.UpperCenter);
        bodyText.lineSpacing = 1.1f;
        HudKit.Place(bodyText.rectTransform, new Vector2(.5f, 1f), new Vector2(0f, -92f), new Vector2(1440f, 200f));
        countText = HudKit.Txt("Count", panel.transform, 24, TextAnchor.LowerRight);
        countText.color = new Color(.45f, .43f, .4f, 1f);
        HudKit.Place(countText.rectTransform, new Vector2(1f, 0f), new Vector2(-16f, -72f), new Vector2(600f, 30f));
    }
}

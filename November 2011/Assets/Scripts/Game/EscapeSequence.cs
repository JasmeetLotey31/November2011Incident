using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The ending. When wave 10 is beaten (KeyHordeDirector.EscapeUnlocked):
/// 1. POD 3's lamp turns green and the blast door grinds down into the floor; every vent opens and the
///    keys pour in without end (the director's Escape phase): get across the room and into the pod.
/// 2. Inside, the door slams up behind you; the bolts fire and the pod launches; the station's noise
///    falls away and it goes quiet.
/// 3. Something taps on the glass. A key with his face drifts up to the porthole and looks in. It opens
///    its mouth. The recording breaks up into static.
/// 4. The black box's end card: END OF RECORDING, the run's numbers, what was found, then the title.
/// Wired up by EscapePodBuilder (Tools / Armory / Build Escape Pod).
/// </summary>
public sealed class EscapeSequence : MonoBehaviour
{
    [Header("POD 3")]
    [SerializeField] Transform door;
    [SerializeField] Collider doorCollider;
    [SerializeField] float doorDrop = 2.85f;
    [SerializeField] EmergencyLight lamp;
    [Tooltip("Where you have to be to make it (world space).")]
    [SerializeField] Bounds pod = new Bounds(new Vector3(0f, 1.3f, -11.4f), new Vector3(2.8f, 2.6f, 2.8f));
    [SerializeField] Transform porthole;
    [SerializeField] Renderer stars;
    [SerializeField] Light podLight;
    [SerializeField] KeyFlyer keyPrefab;

    [Header("Sound")]
    [SerializeField] AudioClip doorGrind;
    [SerializeField] AudioClip doorSlam;
    [SerializeField] AudioClip bolts;
    [SerializeField] AudioClip launch;
    [SerializeField] AudioClip podHum;
    [SerializeField] AudioClip[] taps;
    [SerializeField] AudioClip staticBurst;

    enum Step { Waiting, Opening, Run, Launch, Card }
    Step step;
    KeyHordeDirector director;
    AudioSource sfx, hum;
    Vector3 doorShut;
    float shake;
    Transform cam;
    Vector3 camRest;
    RawImage staticImage;
    GameObject banner;
    Text bannerText;
    float bannerUntil;

    void Start()
    {
        director = Object.FindAnyObjectByType<KeyHordeDirector>();
        if (director != null) director.EscapeUnlocked += Open;
        if (door != null) doorShut = door.localPosition;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false; sfx.spatialBlend = 0f; sfx.priority = 8;
        hum = gameObject.AddComponent<AudioSource>();
        hum.playOnAwake = false; hum.spatialBlend = 0f; hum.loop = true; hum.clip = podHum; hum.volume = 0f;
    }

    void OnDestroy()
    {
        if (director != null) director.EscapeUnlocked -= Open;
    }

    // ================= 1. the door opens, the run =================

    void Open()
    {
        if (step != Step.Waiting) return;
        StartCoroutine(OpenDoor());
    }

    IEnumerator OpenDoor()
    {
        step = Step.Opening;
        if (lamp != null) lamp.SetColor(new Color(.25f, 1f, .35f), new Color(.3f, 1f, .4f) * 2.2f);
        StartCoroutine(BannerLater(3f, "POD 3 IS OPEN\nRUN", 5f));      // after the HUD's WAVE 10 CLEARED has gone
        Play(doorGrind, 1f);
        if (director != null) director.BeginEscape();
        for (float t = 0f; t < 2.8f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 2.8f);
            if (door != null) door.localPosition = doorShut + Vector3.down * doorDrop * k;
            if (doorCollider != null && k > .7f) doorCollider.enabled = false;
            yield return null;
        }
        if (door != null) door.localPosition = doorShut + Vector3.down * doorDrop;
        if (doorCollider != null) doorCollider.enabled = false;
        step = Step.Run;
    }

    /// <summary>F9 skips straight to the ending (wave 10 beaten, POD 3 opens). Editor and development builds only.</summary>
    static bool DevKeys => Application.isEditor || Debug.isDebugBuild;

    void Update()
    {
        if (DevKeys && step == Step.Waiting && director != null && !ControlsScreen.Showing
            && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            director.SkipToEscape();
        KeyTarget player = KeyTarget.Current;
        if ((step == Step.Run || step == Step.Opening) && player != null && !player.IsDead && pod.Contains(player.Position + Vector3.up * .5f))
            StartCoroutine(Launch(player));
        if (banner != null) banner.SetActive(Time.time < bannerUntil && step != Step.Card && step != Step.Launch);
        if (staticImage != null && staticImage.enabled)
            staticImage.uvRect = new Rect(Random.value, Random.value, 1.6f, .9f);
    }

    void LateUpdate()
    {
        if (cam == null || shake <= 0f) return;
        cam.localPosition = camRest + Random.insideUnitSphere * shake * .03f;
    }

    // ================= 2. into the pod, launch =================

    IEnumerator Launch(KeyTarget player)
    {
        step = Step.Launch;
        if (director != null) director.EndEscape();
        Lock(player);

        // The door slams up behind you.
        Play(doorSlam, 1f);
        if (doorCollider != null) doorCollider.enabled = true;
        Vector3 from = door != null ? door.localPosition : Vector3.zero;
        for (float t = 0f; t < .3f; t += Time.deltaTime)
        {
            if (door != null) door.localPosition = Vector3.Lerp(from, doorShut, t / .3f);
            shake = 1.2f * (1f - t / .3f);
            yield return null;
        }
        if (door != null) door.localPosition = doorShut;
        StartCoroutine(FadeOutTheStation(1.5f));
        hum.Play();
        StartCoroutine(Turn(player, 1.6f));
        for (float t = 0f; t < 1.2f; t += Time.deltaTime) { hum.volume = Mathf.Lerp(0f, .35f, t / 1.2f); shake = .2f; yield return null; }

        // Bolts, launch, the station falling away.
        Play(bolts, 1f);
        yield return Shake(.9f, 1.4f);
        Play(launch, 1f);
        if (podLight != null) podLight.color = new Color(1f, .45f, .25f);
        for (float t = 0f; t < 4.5f; t += Time.deltaTime)
        {
            shake = Mathf.Sin(Mathf.Clamp01(t / 4.5f) * Mathf.PI) * 2.2f;
            ScrollStars(Mathf.Lerp(.6f, .02f, t / 4.5f));
            yield return null;
        }
        shake = 0f;
        if (cam != null) cam.localPosition = camRest;
        if (podLight != null) podLight.color = new Color(1f, .7f, .45f);

        // Quiet. Just the pod.
        for (float t = 0f; t < 2.5f; t += Time.deltaTime) { ScrollStars(.02f); yield return null; }

        // ================= 3. the face at the window =================
        float[] gaps = { 0f, .55f, .5f, .9f };
        for (int i = 0; i < gaps.Length; i++)
        {
            yield return new WaitForSeconds(gaps[i]);
            if (taps != null && taps.Length > 0) Play(taps[i % taps.Length], .9f);
        }
        yield return new WaitForSeconds(1.1f);
        KeyFlyer face = SpawnFace();
        if (face != null)
        {
            Vector3 rest = porthole.position - porthole.forward * .75f + Vector3.down * .1f;
            Vector3 below = rest + Vector3.down * 2.2f;
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                face.transform.position = Vector3.Lerp(below, rest, Mathf.SmoothStep(0f, 1f, t / 2.6f));
                face.CutscenePose(0f);
                ScrollStars(.02f);
                yield return null;
            }
            yield return new WaitForSeconds(2.2f);       // it just looks at you
            AudioClip voice = Resources.Load<AudioClip>("Voice/key_voice");
            if (voice != null) { sfx.pitch = .55f; sfx.PlayOneShot(voice, 1f); }
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                face.CutscenePose(Mathf.SmoothStep(0f, 1f, t / 1.8f));
                face.transform.position = rest + porthole.forward * (.3f * t / 1.8f);   // and comes for the glass
                yield return null;
            }
        }

        // The recording breaks up.
        sfx.pitch = 1f;
        Play(staticBurst, 1f);
        ShowStatic(true);
        hum.Stop();
        yield return new WaitForSeconds(1.3f);
        if (face != null) Destroy(face.gameObject);
        StartCoroutine(EndCard());
    }

    void Lock(KeyTarget player)
    {
        player.Health.invulnerable = true;
        var fpc = player.GetComponent<FirstPersonController>();
        if (fpc != null) fpc.enabled = false;
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;                    // the cutscene moves you
        if (Flashlight.Player != null)                         // the pod's own light, not a torch on the glass
            foreach (var l in Flashlight.Player.GetComponentsInChildren<Light>(true)) l.enabled = false;
        Camera ui = HudKit.UiCamera();
        if (ui != null) ui.enabled = false;                    // no HUD: just the pod and the window
        foreach (var b in new Behaviour[] { player.GetComponent<PlayerCloseCombat>(), player.GetComponent<PlayerBuy>() })
            if (b != null) b.enabled = false;
        var slots = Object.FindAnyObjectByType<WeaponSlots>();
        if (slots != null) slots.gameObject.SetActive(false);   // the gun goes down
        cam = player.View != null ? player.View.transform : null;
        if (cam != null) camRest = cam.localPosition;
    }

    /// <summary>Turn the player to the porthole.</summary>
    IEnumerator Turn(KeyTarget player, float seconds)
    {
        if (porthole == null || cam == null) yield break;
        Quaternion bodyFrom = player.transform.rotation, camFrom = cam.localRotation;
        Vector3 posFrom = player.transform.position;
        Vector3 posTo = porthole.position + porthole.forward * 1.05f;      // up to the window
        posTo.y = posFrom.y;
        Vector3 flat = porthole.position - posTo; flat.y = 0f;
        Quaternion bodyTo = Quaternion.LookRotation(flat.sqrMagnitude > .01f ? flat : Vector3.back);
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            player.transform.position = Vector3.Lerp(posFrom, posTo, k);
            player.transform.rotation = Quaternion.Slerp(bodyFrom, bodyTo, k);
            Vector3 toPort = player.transform.InverseTransformDirection(porthole.position - cam.position);
            float pitch = -Mathf.Atan2(toPort.y, new Vector2(toPort.x, toPort.z).magnitude) * Mathf.Rad2Deg;
            cam.localRotation = Quaternion.Slerp(camFrom, Quaternion.Euler(pitch, 0f, 0f), k);
            yield return null;
        }
    }

    IEnumerator Shake(float seconds, float amount)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime) { shake = amount * (1f - t / seconds); yield return null; }
        shake = 0f;
    }

    /// <summary>Every sound in the level dies away (the music, which lives outside it, carries on).</summary>
    IEnumerator FadeOutTheStation(float seconds)
    {
        Scene level = gameObject.scene;
        var sources = Object.FindObjectsByType<AudioSource>();
        var start = new float[sources.Length];
        for (int i = 0; i < sources.Length; i++) start[i] = sources[i] != null ? sources[i].volume : 0f;
        foreach (var ambience in Object.FindObjectsByType<StationAmbience>()) ambience.enabled = false;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource s = sources[i];
                if (s == null || s == sfx || s == hum || s.gameObject.scene != level) continue;
                s.volume = start[i] * (1f - t / seconds);
            }
            yield return null;
        }
        foreach (AudioSource s in sources)
            if (s != null && s != sfx && s != hum && s.gameObject.scene == level) s.Stop();
    }

    void ScrollStars(float speed)
    {
        if (stars == null) return;
        Material m = stars.material;
        Vector4 st = m.GetVector("_BaseMap_ST");
        st.w += speed * Time.deltaTime;            // the station drops away below: the stars climb
        m.SetVector("_BaseMap_ST", st);
    }

    KeyFlyer SpawnFace()
    {
        if (keyPrefab == null || porthole == null) return null;
        KeyFlyer k = Instantiate(keyPrefab, porthole.position - porthole.forward * 1.25f + Vector3.down * 2.3f, Quaternion.LookRotation(porthole.forward));
        k.enabled = false;                                  // no brain: it only looks in
        foreach (var c in k.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var s in k.GetComponentsInChildren<AudioSource>(true)) s.Stop();
        k.CutscenePose(0f);
        return k;
    }

    // ================= 4. the end card =================

    IEnumerator EndCard()
    {
        step = Step.Card;
        Transform root = OverlayCanvas("End Card", 4000).transform;
        var black = HudKit.Img("Black", root, Color.black);
        HudKit.Stretch(black.rectTransform);

        ShowStatic(false);

        var points = PlayerPoints.Instance;
        float seconds = director != null ? director.SurvivedSeconds : 0f;
        string level = GameSession.Current == GameSession.Mode.Tutorial ? "TUTORIAL" : GameSession.LevelNames[GameSession.DifficultyIndex];
        Line(root, "END OF RECORDING", 96, HudKit.Danger, 300f);
        Line(root, "CVR-2   STATION JUPITER   13 NOV 2011", 46, HudKit.Ivory, 200f);
        Line(root, $"SURVIVORS  1        TIME  {(int)(seconds / 60f):00}:{(int)(seconds % 60f):00}", 52, HudKit.Ivory, 40f);
        Line(root, $"KEYS KILLED  {(points != null ? points.Kills : 0)}        WAVES  {(director != null ? director.Wave : 10)}        {level}", 52, HudKit.Ivory, -30f);
        var epilogue = Line(root, "POD 3 WAS RECOVERED 41 DAYS LATER, DRIFTING.\nTHE RECORDER WAS THE ONLY THING ABOARD.", 44, new Color(.75f, .72f, .66f), -190f);
        var prompt = Line(root, "PRESS ANY KEY", 40, HudKit.Ivory, -380f);
        epilogue.gameObject.SetActive(false); prompt.gameObject.SetActive(false);

        yield return new WaitForSeconds(2.5f);
        epilogue.gameObject.SetActive(true);
        yield return new WaitForSeconds(2.5f);
        prompt.gameObject.SetActive(true);
        while (!AnyKey()) { prompt.enabled = Mathf.Repeat(Time.unscaledTime, 1f) < .65f; yield return null; }

        // Back to the title.
        GameSession.Current = GameSession.Mode.Holdout;
        GameSession.SkipTitle = false;
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
#if UNITY_EDITOR
        else UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
    }

    static bool AnyKey()
    {
        var k = Keyboard.current; var m = Mouse.current; var p = Gamepad.current;
        return (k != null && k.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame)
            || (p != null && (p.buttonSouth.wasPressedThisFrame || p.startButton.wasPressedThisFrame));
    }

    static Text Line(Transform parent, string text, int size, Color color, float y)
    {
        var t = HudKit.Txt("Line", parent, size, TextAnchor.MiddleCenter);
        HudKit.Place(t.rectTransform, new Vector2(.5f, .5f), new Vector2(0f, y), new Vector2(1800f, size * 2.6f));
        t.text = text; t.color = color;
        return t;
    }

    void Banner(string text, float seconds)
    {
        if (banner == null)
        {
            var canvas = HudKit.Canvas("Escape Banner", 300);
            banner = canvas;
            bannerText = HudKit.Txt("Banner", canvas.transform, 110, TextAnchor.MiddleCenter);
            HudKit.Place(bannerText.rectTransform, new Vector2(.5f, .5f), new Vector2(0f, 250f), new Vector2(1800f, 320f));
            bannerText.color = new Color(.35f, 1f, .45f);
        }
        bannerText.text = text;
        bannerUntil = Time.time + seconds;
    }

    void ShowStatic(bool on)
    {
        if (staticImage == null)
        {
            GameObject canvas = OverlayCanvas("Static", 4500);
            staticImage = new GameObject("Static", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            staticImage.transform.SetParent(canvas.transform, false);
            HudKit.Stretch(staticImage.rectTransform);
            staticImage.texture = HudKit.Noise();
        }
        staticImage.enabled = on;
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip != null) sfx.PlayOneShot(clip, volume);
    }

    IEnumerator BannerLater(float delay, string text, float seconds)
    {
        yield return new WaitForSeconds(delay);
        if (step == Step.Opening || step == Step.Run) Banner(text, seconds);
    }

    /// <summary>A canvas drawn at the screen's full sharpness (the HUD's own is chunky on purpose, which
    /// small lines of text don't survive), still under the CRT glass (sorting order 5000).</summary>
    static GameObject OverlayCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;
        return go;
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The old-television look over everything (game, HUD and menus): bowed scanlines, a red/green/blue
/// phosphor mask, dark rounded corners and tube edge, a band rolling down the screen, flicker and
/// grain. One full-screen image with the shader Retro/CRT Glass (Resources/Shaders/CrtGlass), drawn
/// on the real screen at full sharpness, so it costs almost nothing.
/// Made once and kept for the whole run (see <see cref="GameBoot"/>).
/// </summary>
public sealed class CrtScreen : MonoBehaviour
{
    [Tooltip("Scanlines down the screen. Fewer = thicker, easier to see lines.")]
    [SerializeField] float lines = 240f;
    [Range(0, 1)] [SerializeField] float lineDarkness = .6f;
    [Range(0, 1)] [SerializeField] float lineGlow = .35f;
    [Range(0, 1)] [SerializeField] float phosphorMask = .22f;
    [Range(0, .3f)] [SerializeField] float tubeCurve = .05f;
    [Range(0, 2)] [SerializeField] float cornerDarkness = .55f;
    [Range(0, .5f)] [SerializeField] float rollingBand = .07f;
    [Range(0, .2f)] [SerializeField] float flicker = .025f;
    [Range(0, .3f)] [SerializeField] float grain = .06f;

    static readonly int LinesId = Shader.PropertyToID("_Lines"), ClockId = Shader.PropertyToID("_Clock");

    static CrtScreen instance;
    Material glass;

    public static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("CRT Screen", typeof(RectTransform), typeof(Canvas));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CrtScreen>();
    }

    void Awake()
    {
        Shader shader = Resources.Load<Shader>("Shaders/CrtGlass");
        // No shader (or one this machine cannot run): no effect, rather than a broken screen.
        if (shader == null || !shader.isSupported) { enabled = false; return; }
        glass = new Material(shader);
        glass.SetFloat("_LineDark", lineDarkness);
        glass.SetFloat("_LineGlow", lineGlow);
        glass.SetFloat("_Mask", phosphorMask);
        glass.SetFloat("_Curve", tubeCurve);
        glass.SetFloat("_Corner", cornerDarkness);
        glass.SetFloat("_Band", rollingBand);
        glass.SetFloat("_Flicker", flicker);
        glass.SetFloat("_Grain", grain);

        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; // on the real screen, over everything
        canvas.sortingOrder = 5000;
        var go = new GameObject("Glass", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var image = go.AddComponent<RawImage>();
        image.material = glass;
        image.raycastTarget = false;
        var r = image.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    void Update()
    {
        // Never finer than one line per four screen pixels, or small windows turn to grey mush.
        glass.SetFloat(LinesId, Mathf.Min(lines, Screen.height / 4f));
        // Keeps moving while the game is paused.
        glass.SetFloat(ClockId, Mathf.Repeat(Time.unscaledTime, 1000f));
    }

    void OnDestroy()
    {
        if (glass != null) Destroy(glass);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;
}

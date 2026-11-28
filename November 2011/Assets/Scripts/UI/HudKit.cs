using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Small helpers for HUDs built in code (uGUI): canvases, images, text, generated sprites.</summary>
public static class HudKit
{
    public static readonly Color Ivory = new Color(.92f, .88f, .8f, 1f);
    public static readonly Color Danger = new Color(1f, .22f, .15f, 1f);
    public static readonly Color Panel = new Color(0f, 0f, 0f, .55f);

    static Font font;
    /// <summary>The pixel font everything on screen is written in (falls back to the built-in font).</summary>
    public static Font Font
    {
        get
        {
            if (font != null) return font;
            font = Resources.Load<Font>("Fonts/VT323-Regular");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static GameObject Canvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.hideFlags = HideFlags.DontSave;
        var canvas = go.GetComponent<Canvas>();
        // Drawn by a camera of its own on top of the game camera, at the same low resolution as the
        // world, so the HUD and menus are as chunky as everything else (but not blurred by the lens effects).
        Camera cam = UiCamera();
        if (cam != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
        }
        else canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        go.layer = UiLayer;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        return go;
    }

    const int UiLayer = 5;
    static Camera uiCamera;

    /// <summary>The camera that draws the HUD over the game camera (made on first use; null if there is no game camera).</summary>
    public static Camera UiCamera()
    {
        if (uiCamera != null) return uiCamera;
        Camera main = Camera.main;
        if (main == null) return null;
        var go = new GameObject("UI Camera");
        go.transform.SetParent(main.transform, false);
        uiCamera = go.AddComponent<Camera>();
        uiCamera.cullingMask = 1 << UiLayer;
        uiCamera.clearFlags = CameraClearFlags.Depth;
        uiCamera.orthographic = true;
        uiCamera.nearClipPlane = .1f;
        uiCamera.farClipPlane = 10f;
        var data = uiCamera.GetUniversalAdditionalCameraData();
        data.renderType = CameraRenderType.Overlay;
        data.renderPostProcessing = false;
        main.cullingMask &= ~(1 << UiLayer);
        main.GetUniversalAdditionalCameraData().cameraStack.Add(uiCamera);
        return uiCamera;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static Image Img(string name, Transform parent, Color color)
    {
        var img = Rect(name, parent).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Text Txt(string name, Transform parent, int size, TextAnchor anchor, FontStyle style = FontStyle.Bold)
    {
        var t = Rect(name, parent).gameObject.AddComponent<Text>();
        t.font = Font;
        // The pixel font is drawn smaller than its point size, and has no bold or italic.
        // The screen is drawn at a quarter of its size and the font is made of 16 pixel letters, so sizes
        // snap to steps that land on whole pixels (never under 64: at a quarter size that is exactly the 16 pixels the letters are drawn in).
        t.fontSize = Mathf.Max(64, Mathf.RoundToInt(size * 1.3f / 32f) * 32);
        t.fontStyle = FontStyle.Normal;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.alignment = anchor;
        t.color = Ivory;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        var shadow = t.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, .85f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    /// <summary>Anchor + pivot at <paramref name="anchor"/>, placed at <paramref name="position"/>.</summary>
    public static void Place(RectTransform r, Vector2 anchor, Vector2 position, Vector2 size)
    {
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = position;
        r.sizeDelta = size;
    }

    public static void Stretch(RectTransform r, float inset = 0f)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);
    }

    public static Sprite Circle(int size = 32)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
        float r = size * .5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
    }

    /// <summary>A soft-edged triangle pointing up (for direction arrows).</summary>
    public static Sprite Triangle(int size = 64)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = y / (size - 1f);                     // 0 bottom .. 1 tip
                float halfWidth = (1f - v) * .5f;              // narrows to the tip
                float dx = Mathf.Abs(x / (size - 1f) - .5f);
                float a = Mathf.Clamp01((halfWidth - dx) * size * .5f) * Mathf.Clamp01(v * size * .5f + 1f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
    }

    /// <summary>A ring of jagged fangs around the screen edge pointing inward (seen from inside a mouth).</summary>
    public static Texture2D TeethRing(int size = 256, int teeth = 22)
    {
        // Painted like the keys' own fangs (KeyFlyerModelBuilder): yellowed and stained, darker toward the
        // roots, one gone rotten, set in wet red gums; colour in a few soft steps, point-filtered pixels.
        Color32[] toothRamp = { new Color32(74, 48, 24, 255), new Color32(120, 88, 48, 255), new Color32(166, 136, 88, 255),
                                new Color32(204, 182, 134, 255), new Color32(230, 214, 170, 255), new Color32(244, 234, 200, 255) };
        Color32[] rotRamp = { new Color32(30, 18, 10, 255), new Color32(54, 34, 18, 255), new Color32(84, 58, 30, 255),
                              new Color32(118, 90, 52, 255), new Color32(150, 124, 80, 255), new Color32(176, 154, 108, 255) };
        Color32[] gumRamp = { new Color32(10, 2, 3, 255), new Color32(30, 6, 7, 255), new Color32(58, 11, 12, 255),
                              new Color32(88, 18, 17, 255), new Color32(116, 30, 22, 255), new Color32(140, 46, 26, 255) };
        Color Shade(Color32[] ramp, float f)
        {
            f = Mathf.Clamp(f, 0f, ramp.Length - 1);
            int k = Mathf.Min(ramp.Length - 2, Mathf.FloorToInt(f));
            return Color.Lerp(ramp[k], ramp[k + 1], Mathf.Round((f - k) * 3f) / 3f);
        }
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
        var jitter = new float[teeth];
        for (int i = 0; i < teeth; i++) jitter[i] = Random.Range(.75f, 1.2f);
        int rotten = Random.Range(0, teeth);
        float seed = Random.value * 100f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x / (size - 1f) - .5f, y / (size - 1f) - .5f) * 2f;
                float r = p.magnitude;
                float ang = (Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) + 1f) % 1f;
                int i = Mathf.FloorToInt(ang * teeth) % teeth;
                float local = ang * teeth - Mathf.Floor(ang * teeth); // 0..1 across one tooth
                float tip = .55f + .25f * (1f - jitter[i]);           // how far in this tooth reaches
                float toothEdge = Mathf.Lerp(1f, tip, 1f - Mathf.Abs(local - .5f) * 2f); // triangle
                const float gum = .97f;
                if (r <= toothEdge && r <= gum) { tex.SetPixel(x, y, Color.clear); continue; }
                float noise = Mathf.PerlinNoise(x * .07f + seed, y * .07f) - .5f;
                Color c;
                if (r > gum) c = Shade(gumRamp, 2.4f + noise * 1.6f + (Mathf.PerlinNoise(x * .15f, y * .15f + seed) > .72f ? .8f : 0f));
                else
                {
                    float root = Mathf.InverseLerp(toothEdge, gum, r);                 // 0 at the tip, 1 at the gum
                    float f = 4.7f - 2.6f * root - 1.2f * Mathf.Abs(local - .5f) + noise * 1.4f;
                    if (Mathf.PerlinNoise(x * .11f + seed * 2f, y * .11f) < .3f) f -= .9f;   // brown stains
                    c = Shade(i == rotten ? rotRamp : toothRamp, f);
                    if (root > .82f) c = Color.Lerp(c, Shade(gumRamp, 3.2f), Mathf.Round((root - .82f) / .18f * 3f) / 3f);
                }
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    /// <summary>A blood splatter for the screen: dense centre, droplets, a drip trail.</summary>
    public static Texture2D BloodSplat(int size = 128)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
        var blobs = new System.Collections.Generic.List<Vector3> { new Vector3(.5f, .55f, .2f) };
        for (int i = 0; i < 12; i++)
        {
            float ang = Random.value * Mathf.PI * 2f, d = Random.Range(.1f, .42f);
            blobs.Add(new Vector3(.5f + Mathf.Cos(ang) * d, .55f + Mathf.Sin(ang) * d, Random.Range(.015f, .07f)));
        }
        for (int i = 0; i < 6; i++) blobs.Add(new Vector3(.5f + Random.Range(-.05f, .05f), .45f - i * .06f, .035f - i * .004f)); // drip
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + .5f) / size, (y + .5f) / size);
                float v = 0f;
                foreach (Vector3 b in blobs) v = Mathf.Max(v, Mathf.Clamp01((b.z - Vector2.Distance(p, new Vector2(b.x, b.y))) * size * .3f));
                tex.SetPixel(x, y, new Color(.45f, .01f, .01f, v * .9f));
            }
        tex.Apply();
        return tex;
    }

    public static Sprite White() => Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f));

    /// <summary>Soft dark edges, clear centre (for damage vignettes).</summary>
    public static Texture2D Vignette(int size = 128)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x / (size - 1f) - .5f, y / (size - 1f) - .5f) * 2f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p.magnitude - .45f) / .75f));
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return tex;
    }

    /// <summary>Random grey noise for TV static.</summary>
    public static Texture2D Noise(int size = 256)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = Random.value;
                tex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
        tex.Apply();
        return tex;
    }

    /// <summary>Horizontal scanlines (tile vertically).</summary>
    public static Texture2D Scanlines()
    {
        var tex = new Texture2D(1, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, new Color(0, 0, 0, .35f));
        tex.SetPixel(0, 1, new Color(0, 0, 0, 0f));
        tex.SetPixel(0, 2, new Color(0, 0, 0, 0f));
        tex.SetPixel(0, 3, new Color(0, 0, 0, .1f));
        tex.Apply();
        return tex;
    }
}

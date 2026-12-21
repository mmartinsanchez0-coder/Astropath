using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Panel de misión (briefing y resultado) dibujado con uGUI en lugar de IMGUI.
/// Se construye por código y maneja ratón, pantalla táctil y atajos de teclado.
/// Las esquinas redondeadas y los degradados se generan por código (sin imágenes externas).
/// </summary>
public partial class MissionPanel : MonoBehaviour
{
    static readonly Color Cyan = new Color(0.16f, 0.78f, 1f, 1f);
    static readonly Color Green = new Color(0.2f, 0.92f, 0.6f, 1f);
    static readonly Color Orange = new Color(1f, 0.55f, 0.25f, 1f);

    class Btn
    {
        public RectTransform rect;
        public Image bg, glow;
        public Text label;
        public Action onClick;
        public Color color;
        public Vector2 defaultSize;
        public bool visible;
    }

    class ThemeItem { public Image image; public float alpha; public float pulse; }
    class Star { public Image image; public float phase, speed, baseAlpha; }

    static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

    Canvas _canvas;
    CanvasGroup _group;
    RectTransform _card;
    Text _kicker, _title, _subtitle, _intro, _factTag, _factText;
    RectTransform _hintsRoot, _factBox;
    readonly List<GameObject> _hintCards = new List<GameObject>();
    readonly List<Star> _stars = new List<Star>();
    readonly List<ThemeItem> _themed = new List<ThemeItem>();
    Btn _primary, _secondary, _tertiary;
    Text _menuText, _scoreSummary;
    RectTransform _creditsViewport, _creditsScrollHandle;
    Text _creditsText;
    bool _creditsDragging;
    Vector2 _creditsDragLast;
    float _creditsOffset, _creditsScrollMax;
    RectTransform _manualRoot;
    Image _touchChoice, _gyroChoice, _touchChoiceGlow, _gyroChoiceGlow, _musicChoice;
    Btn _manualBack;
    Text _manualTitle, _missionHeading, _missionDescription, _touchTitle, _gyroTitle,
        _touchDescription, _gyroDescription, _manualControlHeading, _manualNote, _musicLabel, _musicCheck;
    Action _manualOnBack;
    const float ManualWidth = 1400f, ManualHeight = 780f;
    class LevelCard { public RectTransform rect; public Image fill; public int level; public Sprite normal, bright; }
    readonly List<LevelCard> _levelCards = new List<LevelCard>();
    Action<int> _onLevel;
    bool _levelMode;
    int _preselected = 1;
    Font _font;
    float _shownAt;
    int _openedFrame;
    bool _isResult;
    Color _themeColor = Cyan;

    public bool IsVisible { get { return _canvas != null && _canvas.gameObject.activeSelf; } }

    /// <summary>
    /// Creates the mission panel under the specified parent and builds its canvas.
    /// </summary>
    public static MissionPanel Create(Transform parent)
    {
        GameObject go = new GameObject("Mission Panel");
        go.transform.SetParent(parent, false);
        MissionPanel panel = go.AddComponent<MissionPanel>();
        panel.Build();
        return panel;
    }

    // ---------------------------------------------------------------- sprites procedurales

    // Rectángulo redondeado (9-slice) con degradado vertical opcional.
    /// <summary>
    /// Creates and caches a rounded sprite with a vertical color gradient.
    /// </summary>
    public static Sprite Rounded(int radius, Color top, Color bottom)
    {
        string key = radius + "|" + top + "|" + bottom;
        Sprite cached;
        if (SpriteCache.TryGetValue(key, out cached) && cached != null) return cached;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            Color rowColor = Color.Lerp(bottom, top, y / (size - 1f));
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, radius, size - radius);
                float cy = Mathf.Clamp(py, radius, size - radius);
                float dist = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                Color c = rowColor;
                c.a *= alpha;
                pixels[y * size + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        SpriteCache[key] = sprite;
        return sprite;
    }

    /// <summary>
    /// Returns a rounded white sprite suitable for tinting.
    /// </summary>
    public static Sprite Solid(int radius) { return Rounded(radius, Color.white, Color.white); }

    // ---------------------------------------------------------------- construcción

    /// <summary>
    /// Builds the shared panel layout, including the backdrop, content containers and action buttons.
    /// </summary>
    void Build()
    {
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 24);

        GameObject canvasObject = new GameObject("Canvas");
        canvasObject.transform.SetParent(transform, false);
        _canvas = canvasObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 3000;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        _group = canvasObject.AddComponent<CanvasGroup>();
        RectTransform root = canvasObject.GetComponent<RectTransform>();

        // Fondo oscuro + estrellas parpadeantes
        Image dim = NewImage(root, "Dim", Vector2.zero, Vector2.zero, new Color(0.005f, 0.01f, 0.03f, 0.86f));
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
        for (int i = 0; i < 90; i++)
        {
            float size = UnityEngine.Random.Range(2f, 4.5f);
            Image star = NewImage(root, "Star", new Vector2(size, size),
                new Vector2(UnityEngine.Random.Range(-960f, 960f), UnityEngine.Random.Range(-540f, 540f)), Color.white);
            _stars.Add(new Star
            {
                image = star,
                phase = UnityEngine.Random.value * 6.28f,
                speed = UnityEngine.Random.Range(0.6f, 2.2f),
                baseAlpha = UnityEngine.Random.Range(0.25f, 0.9f)
            });
        }

        _card = NewImage(root, "Card", new Vector2(1120f, 780f), Vector2.zero, Color.clear).rectTransform;

        // Resplandor exterior (tres capas, pulsa suavemente)
        Themed(Rounded(26, Color.white, Color.white), _card, "Glow3", new Vector2(1190f, 850f), Vector2.zero, 0.05f, 0.04f);
        Themed(Rounded(24, Color.white, Color.white), _card, "Glow2", new Vector2(1160f, 820f), Vector2.zero, 0.09f, 0.05f);
        Themed(Rounded(22, Color.white, Color.white), _card, "Glow1", new Vector2(1138f, 798f), Vector2.zero, 0.16f, 0.06f);

        // Marco doble: borde exterior de color, cuerpo oscuro, línea interior fina, relleno
        Themed(Solid(20), _card, "Border", new Vector2(1124f, 784f), Vector2.zero, 1f, 0f);
        Img(Rounded(18, new Color(0.06f, 0.1f, 0.19f), new Color(0.015f, 0.03f, 0.07f)), _card, "Body",
            new Vector2(1116f, 776f), Vector2.zero, Color.white);
        Themed(Solid(14), _card, "InnerLine", new Vector2(1094f, 754f), Vector2.zero, 0.35f, 0f);
        Img(Rounded(13, new Color(0.045f, 0.085f, 0.165f), new Color(0.012f, 0.026f, 0.06f)), _card, "InnerFill",
            new Vector2(1090f, 750f), Vector2.zero, Color.white);

        // Cabecera con degradado y barra de acento
        Img(Rounded(14, new Color(0.11f, 0.22f, 0.4f), new Color(0.04f, 0.09f, 0.19f)), _card, "Header",
            new Vector2(1058f, 124f), new Vector2(0f, 303f), Color.white);
        Themed(Solid(4), _card, "Accent", new Vector2(8f, 96f), new Vector2(-508f, 303f), 1f, 0f);
        Themed(Solid(4), _card, "AccentR", new Vector2(8f, 96f), new Vector2(508f, 303f), 1f, 0f);

        _kicker = NewText(_card, "Kicker", 22, FontStyle.Bold, Cyan, TextAnchor.MiddleCenter,
            new Vector2(900f, 30f), new Vector2(0f, 338f));
        _title = NewText(_card, "Title", 56, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
            new Vector2(940f, 76f), new Vector2(0f, 292f));

        // Separador con rombo central
        Themed(Solid(1), _card, "SepLeft", new Vector2(420f, 2f), new Vector2(-250f, 232f), 0.55f, 0f);
        Themed(Solid(1), _card, "SepRight", new Vector2(420f, 2f), new Vector2(250f, 232f), 0.55f, 0f);
        Image diamond = Themed(Solid(2), _card, "Diamond", new Vector2(14f, 14f), new Vector2(0f, 232f), 1f, 0f);
        diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        // Esquinas tipo "visor"
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector2 c = new Vector2(sx * 540f, sy * 370f);
                Themed(Solid(1), _card, "CornerH", new Vector2(56f, 5f), new Vector2(c.x - sx * 28f, c.y), 1f, 0f);
                Themed(Solid(1), _card, "CornerV", new Vector2(5f, 56f), new Vector2(c.x, c.y - sy * 28f), 1f, 0f);
            }

        _subtitle = NewText(_card, "Subtitle", 28, FontStyle.Italic, new Color(0.65f, 0.82f, 1f), TextAnchor.MiddleCenter,
            new Vector2(1000f, 40f), new Vector2(0f, 196f));
        _intro = NewText(_card, "Intro", 30, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
            new Vector2(1000f, 44f), new Vector2(0f, 148f));

        _hintsRoot = NewImage(_card, "Hints", new Vector2(1000f, 400f), new Vector2(0f, -50f), Color.clear).rectTransform;

        // Caja del dato curioso (resultado)
        Image factFrame = Themed(Solid(18), _card, "FactFrame", new Vector2(984f, 254f), new Vector2(0f, -15f), 0.7f, 0f);
        _factBox = factFrame.rectTransform;
        Img(Rounded(16, new Color(0.08f, 0.15f, 0.26f), new Color(0.03f, 0.07f, 0.14f)), _factBox, "FactBody",
            new Vector2(980f, 250f), Vector2.zero, Color.white);
        _factTag = NewText(_factBox, "FactTag", 24, FontStyle.Bold, Cyan, TextAnchor.MiddleCenter,
            new Vector2(900f, 34f), new Vector2(0f, 90f));
        _factText = NewText(_factBox, "FactText", 32, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter,
            new Vector2(900f, 170f), new Vector2(0f, -20f));
        _factText.resizeTextForBestFit = true;
        _factText.resizeTextMinSize = 20;
        _factText.resizeTextMaxSize = 32;

        _primary = NewButton("Primary", new Vector2(430f, 86f));
        _secondary = NewButton("Secondary", new Vector2(360f, 86f));
        _tertiary = NewButton("Tertiary", new Vector2(300f, 86f));
        _scoreSummary = NewText(_card, "Score Summary", 32, FontStyle.Bold, Cyan, TextAnchor.MiddleCenter,
            new Vector2(1000f, 100f), new Vector2(0f, -210f));
        _scoreSummary.gameObject.SetActive(false);
        _menuText = NewText(_card, "MenuText", 30, FontStyle.Normal, Color.white,
            TextAnchor.MiddleCenter, new Vector2(1000f, 390f), new Vector2(0f, -55f));
        _menuText.resizeTextForBestFit = true;
        _menuText.resizeTextMinSize = 18;
        _menuText.resizeTextMaxSize = 30;
        _menuText.verticalOverflow = VerticalWrapMode.Truncate;
        _menuText.gameObject.SetActive(false);
        BuildCreditsScroll();
        _tertiary.rect.gameObject.SetActive(false);
        BuildManual(root);
        BuildAlbum(root);
        BuildHome(root);

        canvasObject.SetActive(false);
    }

    /// <summary>Builds a clipped, scrollable credits area inside the shared menu card.</summary>
    void BuildCreditsScroll()
    {
        _creditsViewport = NewImage(_card, "Credits Viewport", new Vector2(1000f, 410f),
            new Vector2(0f, -38f), Color.clear).rectTransform;
        _creditsViewport.gameObject.AddComponent<RectMask2D>();
        _creditsText = NewText(_creditsViewport, "Credits Text", 36, FontStyle.Normal, Color.white,
            TextAnchor.UpperLeft, new Vector2(950f, 100f), Vector2.zero);
        _creditsText.rectTransform.anchorMin = _creditsText.rectTransform.anchorMax = _creditsText.rectTransform.pivot = new Vector2(0.5f, 1f);
        _creditsText.lineSpacing = 1.15f;
        _creditsText.verticalOverflow = VerticalWrapMode.Overflow;
        Img(Solid(3), _creditsViewport, "Credits Scroll Track", new Vector2(7f, 400f), new Vector2(490f, 0f),
            new Color(0.065f, 0.115f, 0.18f));
        _creditsScrollHandle = Img(Solid(3), _creditsViewport, "Credits Scroll Handle", new Vector2(7f, 100f),
            new Vector2(490f, 0f), Cyan).rectTransform;
        _creditsViewport.gameObject.SetActive(false);
    }

    /// <summary>Shows the full localized credits at a fixed readable size and resets the scrolling position.</summary>
    void ShowCreditsScroll(string text)
    {
        _menuText.gameObject.SetActive(false);
        _creditsViewport.gameObject.SetActive(true);
        _creditsText.text = text;
        float height = Mathf.Max(_creditsViewport.rect.height, _creditsText.preferredHeight + 20f);
        _creditsText.rectTransform.sizeDelta = new Vector2(950f, height);
        _creditsScrollMax = Mathf.Max(0f, height - _creditsViewport.rect.height);
        _creditsDragging = false;
        SetCreditsScroll(0f);
    }

    /// <summary>Moves the credits text within its scrollable area and updates the scrollbar.</summary>
    void SetCreditsScroll(float offset)
    {
        _creditsOffset = Mathf.Clamp(offset, 0f, _creditsScrollMax);
        _creditsText.rectTransform.anchoredPosition = new Vector2(-9f, _creditsOffset);
        float height = Mathf.Max(42f, 400f * _creditsViewport.rect.height / _creditsText.rectTransform.rect.height);
        float fraction = _creditsScrollMax > 0f ? _creditsOffset / _creditsScrollMax : 0f;
        _creditsScrollHandle.sizeDelta = new Vector2(7f, height);
        _creditsScrollHandle.anchoredPosition = new Vector2(490f, (0.5f - fraction) * (400f - height));
    }

    /// <summary>Captures vertical drags over the credits and supports mouse-wheel scrolling without moving the back button.</summary>
    bool UpdateCreditsScroll(Vector2 pointer, bool click, bool held)
    {
        bool inside = RectTransformUtility.RectangleContainsScreenPoint(_creditsViewport, pointer);
        if (click && inside)
        {
            _creditsDragging = true;
            _creditsDragLast = pointer;
            return true;
        }
        if (_creditsDragging)
        {
            if (!held) _creditsDragging = false;
            else
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_creditsViewport, _creditsDragLast, null, out Vector2 previous);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_creditsViewport, pointer, null, out Vector2 current);
                SetCreditsScroll(_creditsOffset + current.y - previous.y);
                _creditsDragLast = pointer;
            }
            return true;
        }
        if (inside && Mouse.current != null)
        {
            float wheel = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) SetCreditsScroll(_creditsOffset - wheel * 0.65f);
        }
        return false;
    }

    /// <summary>
    /// Builds the compact, responsive flight manual with a mission row and one segmented control selector.
    /// </summary>
    void BuildManual(RectTransform root)
    {
        Color panel = new Color(0.035f, 0.065f, 0.11f, 1f);
        Color surface = new Color(0.065f, 0.115f, 0.18f, 1f);
        Color muted = new Color(0.82f, 0.88f, 0.95f, 1f);
        _manualRoot = Img(Solid(18), root, "Flight Manual",
            new Vector2(ManualWidth, ManualHeight), Vector2.zero, new Color(0.15f, 0.48f, 0.64f)).rectTransform;
        Img(Solid(16), _manualRoot, "Manual Surface", new Vector2(1394f, 774f), Vector2.zero, panel);

        _manualTitle = NewText(_manualRoot, "Manual Title", 54, FontStyle.Bold, Color.white,
            TextAnchor.MiddleCenter, new Vector2(1280f, 72f), new Vector2(0f, 330f));

        RectTransform mission = Img(Solid(12), _manualRoot, "Mission Row", new Vector2(1300f, 108f),
            new Vector2(0f, 230f), surface).rectTransform;
        _missionHeading = NewText(mission, "Mission Heading", 39, FontStyle.Bold, Cyan,
            TextAnchor.MiddleLeft, new Vector2(1240f, 44f), new Vector2(0f, 27f));
        _missionDescription = NewText(mission, "Mission Description", 36, FontStyle.Normal, Color.white,
            TextAnchor.MiddleLeft, new Vector2(1240f, 48f), new Vector2(0f, -20f));

        _manualControlHeading = NewText(_manualRoot, "Choose Controls", 35, FontStyle.Bold, Cyan,
            TextAnchor.MiddleCenter, new Vector2(1300f, 42f), new Vector2(0f, 148f));
        RectTransform choices = NewImage(_manualRoot, "Control Selector", new Vector2(1300f, 174f),
            new Vector2(0f, 40f), Color.clear).rectTransform;
        _touchChoiceGlow = Img(Solid(24), choices, "Touch Glow", new Vector2(632f, 174f), new Vector2(-326f, 0f), Cyan);
        _gyroChoiceGlow = Img(Solid(24), choices, "Gyroscope Glow", new Vector2(632f, 174f), new Vector2(326f, 0f), Cyan);
        Sprite buttonSurface = Rounded(20, Color.white, new Color(0.72f, 0.8f, 0.9f));
        _touchChoice = Img(buttonSurface, _touchChoiceGlow.transform, "Touch Button", new Vector2(614f, 156f), Vector2.zero, Cyan);
        _gyroChoice = Img(buttonSurface, _gyroChoiceGlow.transform, "Gyroscope Button", new Vector2(614f, 156f), Vector2.zero, Cyan);

        _touchTitle = NewText(_touchChoice.transform, "Touch Heading", 40, FontStyle.Bold, Color.white,
            TextAnchor.MiddleCenter, new Vector2(595f, 48f), new Vector2(0f, 45f));
        _gyroTitle = NewText(_gyroChoice.transform, "Gyroscope Heading", 40, FontStyle.Bold, Color.white,
            TextAnchor.MiddleCenter, new Vector2(595f, 48f), new Vector2(0f, 45f));
        _touchDescription = NewText(_touchChoice.transform, "Touch Description", 34, FontStyle.Normal, Color.white,
            TextAnchor.MiddleCenter, new Vector2(590f, 80f), new Vector2(0f, -24f));
        _gyroDescription = NewText(_gyroChoice.transform, "Gyroscope Description", 34, FontStyle.Normal, Color.white,
            TextAnchor.MiddleCenter, new Vector2(590f, 80f), new Vector2(0f, -24f));
        _touchDescription.lineSpacing = _gyroDescription.lineSpacing = 1.1f;

        _manualNote = NewText(_manualRoot, "Manual Note", 34, FontStyle.Normal, muted,
            TextAnchor.MiddleCenter, new Vector2(1280f, 115f), new Vector2(0f, -112f));
        _manualNote.lineSpacing = 1.15f;
        _musicChoice = Img(Solid(12), _manualRoot, "Music Toggle", new Vector2(500f, 72f),
            new Vector2(0f, -223f), surface);
        RectTransform musicBox = Img(Solid(7), _musicChoice.transform, "Music Checkbox", new Vector2(48f, 48f),
            new Vector2(-198f, 0f), Cyan).rectTransform;
        Img(Solid(5), musicBox, "Checkbox Interior", new Vector2(40f, 40f), Vector2.zero, panel);
        _musicCheck = NewText(musicBox, "Checked", 39, FontStyle.Bold, Cyan, TextAnchor.MiddleCenter,
            new Vector2(48f, 48f), Vector2.zero);
        _musicLabel = NewText(_musicChoice.transform, "Music Label", 39, FontStyle.Bold, Color.white,
            TextAnchor.MiddleLeft, new Vector2(390f, 60f), new Vector2(44f, 0f));
        _manualBack = NewButton("Manual Back", new Vector2(430f, 92f), _manualRoot);
        _manualRoot.gameObject.SetActive(false);
    }

    /// <summary>
    /// Fits the manual into the phone's safe area independently of the shared mission-card animation.
    /// </summary>
    void FitManual()
    {
        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, Screen.width, Screen.height);
        Vector2 anchor = safe.center / new Vector2(Screen.width, Screen.height);
        _manualRoot.anchorMin = _manualRoot.anchorMax = anchor;
        _manualRoot.anchoredPosition = Vector2.zero;
        float screenScale = 0.96f * Mathf.Min(safe.width / ManualWidth, safe.height / ManualHeight);
        _manualRoot.localScale = Vector3.one * (screenScale / Mathf.Max(0.01f, _canvas.scaleFactor));
    }

    /// <summary>
    /// Creates an image and configures supplied sprites for sliced resizing.
    /// </summary>
    Image Img(Sprite sprite, Transform parent, string name, Vector2 size, Vector2 pos, Color color)
    {
        Image img = NewImage(parent, name, size, pos, color);
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        return img;
    }

    // Imagen que toma el color del tema (cian / verde / naranja).
    /// <summary>
    /// Creates an image that follows the panel's accent color and optional pulse animation.
    /// </summary>
    Image Themed(Sprite sprite, Transform parent, string name, Vector2 size, Vector2 pos, float alpha, float pulse)
    {
        Image img = Img(sprite, parent, name, size, pos, new Color(Cyan.r, Cyan.g, Cyan.b, alpha));
        _themed.Add(new ThemeItem { image = img, alpha = alpha, pulse = pulse });
        return img;
    }

    /// <summary>
    /// Adds an image with the specified size, position and color.
    /// </summary>
    Image NewImage(Transform parent, string name, Vector2 size, Vector2 pos, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>
    /// Adds a text label with the requested font style and layout.
    /// </summary>
    Text NewText(Transform parent, string name, int size, FontStyle style, Color color,
                 TextAnchor anchor, Vector2 box, Vector2 pos)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = box;
        rt.anchoredPosition = pos;
        Text t = go.GetComponent<Text>();
        t.font = _font;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>
    /// Creates the visual elements for a mission action button.
    /// </summary>
    Btn NewButton(string name, Vector2 size, Transform parent = null)
    {
        Image glow = Img(Solid(24), parent != null ? parent : _card, name + "Glow", size + new Vector2(18f, 18f), Vector2.zero,
            new Color(Cyan.r, Cyan.g, Cyan.b, 0.3f));
        Image bg = Img(Rounded(20, Color.white, new Color(0.72f, 0.8f, 0.9f)), glow.transform, name, size, Vector2.zero, Cyan);
        Text label = NewText(bg.transform, "Label", 30, FontStyle.Bold, new Color(0.01f, 0.05f, 0.1f),
            TextAnchor.MiddleCenter, size, Vector2.zero);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 20;
        label.resizeTextMaxSize = 30;
        return new Btn { rect = glow.rectTransform, bg = bg, glow = glow, label = label, color = Cyan, defaultSize = size };
    }

    // ---------------------------------------------------------------- API pública

    /// <summary>
    /// Opens the main menu with actions to start playing, read the instructions or view the credits.
    /// </summary>
    public void ShowMainMenu(Action onPlay)
    {
        PrepareMenuPage("ASTROPATH", Localization.Text("Explora el sistema solar", "Explore the solar system", "Explora el sistema solar"), "");
        ShowHome(onPlay);
        Open();
    }

    /// <summary>
    /// Displays the five highest-scoring streaks in descending order, with their dates and completed mission counts.
    /// </summary>
    void ShowHistory(Action onPlay)
    {
        var records = MissionScoreHistory.Records;
        string body = string.Empty;
        for (int i = 0; i < records.Count; i++)
        {
            var record = records[i];
            string date = DateTime.TryParse(record.dateUtc, out DateTime when) ? when.ToLocalTime().ToString("dd/MM/yyyy") : "";
            string points = Localization.Text("puntos", "points", "punts");
            string missions = record.streakMissions == 1 ? Localization.Text("misión", "mission", "missió") :
                Localization.Text("misiones", "missions", "missions");
            body += $"<b><color=#29CFFF>{i + 1}.   {record.streakTotal} {points}</color></b>  ·  {record.streakMissions} {missions}  ·  {date}\n\n";
        }
        if (records.Count == 0) body = Localization.Text("Todavía no tienes ninguna puntuación.", "You do not have a score yet.", "Encara no tens cap puntuació.");
        PrepareMenuPage(Localization.Text("HISTORIAL", "HISTORY", "HISTORIAL"),
            Localization.Text("Las cinco mejores rachas", "Your five best streaks", "Les cinc millors ratxes"), body.TrimEnd());
        _menuText.rectTransform.sizeDelta = new Vector2(1000f, 420f);
        _menuText.rectTransform.anchoredPosition = new Vector2(0f, -37f);
        _menuText.resizeTextMaxSize = 30;
        SetButton(_primary, Localization.Text("VOLVER", "BACK", "TORNAR"), new Vector2(0f, -310f), Cyan, () => ShowMainMenu(onPlay));
        Open();
    }

    /// <summary>
    /// Returns the localized current streak and historical record for the menus.
    /// </summary>
    static string ScoreTotals()
    {
        return Localization.Text("Racha actual: ", "Current streak: ", "Ratxa actual: ") + MissionScoreHistory.CurrentScore +
            Localization.Text("   ·   Récord: ", "   ·   Best: ", "   ·   Rècord: ") + MissionScoreHistory.BestScore;
    }

    /// <summary>
    /// Lets the player select Spanish, English or Catalan and return to the menu in that language.
    /// </summary>
    void ShowLanguageSelect(Action onPlay)
    {
        PrepareMenuPage(Localization.Text("IDIOMA", "LANGUAGE", "IDIOMA"),
            Localization.Text("Elige tu idioma", "Choose your language", "Tria el teu idioma"), "");
        SetButton(_primary, "ESPAÑOL", new Vector2(0f, 55f), Cyan, () => SelectLanguage(Localization.Language.Spanish, onPlay));
        SetButton(_secondary, "ENGLISH", new Vector2(0f, -65f), Cyan, () => SelectLanguage(Localization.Language.English, onPlay));
        SetButton(_tertiary, "CATALÀ", new Vector2(0f, -185f), Cyan, () => SelectLanguage(Localization.Language.Catalan, onPlay));
        Open();
    }

    /// <summary>
    /// Saves the selected language and refreshes the main menu's texts.
    /// </summary>
    void SelectLanguage(Localization.Language language, Action onPlay)
    {
        Localization.SetLanguage(language);
        ShowMainMenu(onPlay);
    }

    /// <summary>
    /// Displays mission rules and allows the player to choose touch or tilt-based flight controls.
    /// </summary>
    void ShowInstructions(Action onPlay)
    {
        PrepareMenuPage("", "", "");
        _manualOnBack = onPlay;
        _card.gameObject.SetActive(false);
        _manualRoot.gameObject.SetActive(true);
        _manualTitle.text = Localization.Text("CÓMO JUGAR", "HOW TO PLAY", "COM ES JUGA");
        _missionHeading.text = Localization.Text("MISIÓN", "MISSION", "MISSIÓ");
        _missionDescription.text = Localization.Text("Sigue el radar, llega al destino y evita asteroides.",
            "Follow the radar, reach the target, dodge asteroids.",
            "Segueix el radar, arriba al destí i evita asteroides.");
        _manualControlHeading.text = Localization.Text("ELIGE TU CONTROL", "CHOOSE YOUR CONTROLS", "TRIA ELS CONTROLS");
        _touchDescription.text = Localization.Text("Arrastra para girar.\nArriba acelera, abajo frena.",
            "Drag to turn.\nUp accelerates, down brakes.", "Arrossega per girar.\nAmunt accelera, avall frena.");
        _gyroDescription.text = Localization.Text("Inclina para girar.\nAdelante acelera, atrás frena.",
            "Tilt to turn.\nForward accelerates, back brakes.", "Inclina per girar.\nEndavant accelera, enrere frena.");
        _manualNote.text = Localization.Text("Toca el radar para ampliar o volver. Pellizca para ajustar.\nCentra o suelta para mantener la velocidad. Pulsa X para pausar o salir.",
            "Tap the radar to zoom or reset. Pinch to adjust.\nReturn to neutral or release to keep speed. Tap X to pause or exit.",
            "Toca el radar per ampliar o tornar. Pessiga per ajustar.\nCentra o deixa anar per mantenir la velocitat. Toca X per pausar o sortir.");
        _musicLabel.text = Localization.Text("Música", "Music", "Música");
        SetButton(_manualBack, Localization.Text("VOLVER", "BACK", "TORNAR"), new Vector2(0f, -328f), Cyan,
            () => ShowMainMenu(_manualOnBack), fontSize: 36);
        RefreshManualSelection();
        FitManual();
        Open();
    }

    /// <summary>
    /// Highlights the active flight-control mode and reflects the saved music preference.
    /// </summary>
    void RefreshManualSelection()
    {
        bool touch = AndroidFlightControls.SelectedMode == AndroidFlightControls.ControlMode.Touch;
        Color unselected = new Color(0.13f, 0.37f, 0.52f);
        Color darkText = new Color(0.01f, 0.05f, 0.1f);
        _touchChoice.color = touch ? Cyan : unselected;
        _gyroChoice.color = touch ? unselected : Cyan;
        _touchChoiceGlow.color = new Color(Cyan.r, Cyan.g, Cyan.b, touch ? 0.65f : 0.35f);
        _gyroChoiceGlow.color = new Color(Cyan.r, Cyan.g, Cyan.b, touch ? 0.35f : 0.65f);
        _touchTitle.color = _touchDescription.color = touch ? darkText : Color.white;
        _gyroTitle.color = _gyroDescription.color = touch ? Color.white : darkText;
        string active = Localization.Text(" · ACTIVO", " · ACTIVE", " · ACTIU");
        _touchTitle.text = Localization.Text("TÁCTIL", "TOUCH", "TÀCTIL") + (touch ? active : "");
        _gyroTitle.text = Localization.Text("GIROSCOPIO", "GYROSCOPE", "GIROSCOPI") + (!touch ? active : "");
        _musicCheck.text = SolarSystemManager.MusicEnabled ? "✓" : "";
    }

    /// <summary>
    /// Dispatches taps on the flight-control selector, music checkbox and back button.
    /// </summary>
    void UpdateManual(Vector2 pointer, bool click)
    {
        if (click)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(_touchChoice.rectTransform, pointer))
                AndroidFlightControls.SetMode(AndroidFlightControls.ControlMode.Touch);
            else if (RectTransformUtility.RectangleContainsScreenPoint(_gyroChoice.rectTransform, pointer))
                AndroidFlightControls.SetMode(AndroidFlightControls.ControlMode.Gyroscope);
            else if (RectTransformUtility.RectangleContainsScreenPoint(_musicChoice.rectTransform, pointer))
                SolarSystemManager.SetMusicEnabled(!SolarSystemManager.MusicEnabled);
            else if (Hover(_manualBack, pointer))
            {
                _manualBack.onClick?.Invoke();
                return;
            }
            RefreshManualSelection();
        }
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            ShowMainMenu(_manualOnBack);
    }

    /// <summary>
    /// Displays the game's authorship and the credits for its sound and visual resources.
    /// </summary>
    void ShowCredits(Action onPlay)
    {
        PrepareMenuPage(Localization.Text("CRÉDITOS", "CREDITS", "CRÈDITS"),
            Localization.Text("Desarrollo y recursos", "Development and assets", "Desenvolupament i recursos"), Localization.Text(
            "<b>DESARROLLO</b>\nMiguel Martín Sánchez · Proyecto de fin de grado (UOC)\n\n" +
            "<b>MÚSICA</b> · Call To Adventure — Scott Buckley\n" +
            "CC BY 4.0 · www.scottbuckley.com.au\n\n" +
            "<b>TEXTURAS PLANETARIAS</b> · Solar System Scope · CC BY 4.0\n" +
            "www.solarsystemscope.com/textures/\nTexturas adicionales: www.deviantart.com\n\n" +
            "<b>RECURSOS DE UNITY</b>\nSF Fighter · HiRezSpaceshipsCreatorFree · SpaceSkies Free\n" +
            "Breakable Asteroids · Detonator Explosion Framework",
            "<b>DEVELOPMENT</b>\nMiguel Martín Sánchez · Bachelor's final project (UOC)\n\n" +
            "<b>MUSIC</b> · Call To Adventure — Scott Buckley\nCC BY 4.0 · www.scottbuckley.com.au\n\n" +
            "<b>PLANETARY TEXTURES</b> · Solar System Scope · CC BY 4.0\nwww.solarsystemscope.com/textures/\nAdditional textures: www.deviantart.com\n\n" +
            "<b>UNITY ASSETS</b>\nSF Fighter · HiRezSpaceshipsCreatorFree · SpaceSkies Free\nBreakable Asteroids · Detonator Explosion Framework",
            "<b>DESENVOLUPAMENT</b>\nMiguel Martín Sánchez · Treball de fi de grau (UOC)\n\n" +
            "<b>MÚSICA</b> · Call To Adventure — Scott Buckley\nCC BY 4.0 · www.scottbuckley.com.au\n\n" +
            "<b>TEXTURES PLANETÀRIES</b> · Solar System Scope · CC BY 4.0\nwww.solarsystemscope.com/textures/\nTextures addicionals: www.deviantart.com\n\n" +
            "<b>RECURSOS DE UNITY</b>\nSF Fighter · HiRezSpaceshipsCreatorFree · SpaceSkies Free\nBreakable Asteroids · Detonator Explosion Framework"));
        ShowCreditsScroll(_menuText.text);
        SetButton(_primary, Localization.Text("VOLVER", "BACK", "TORNAR"), new Vector2(0f, -310f), Cyan, () => ShowMainMenu(onPlay));
        Open();
    }

    /// <summary>
    /// Resets the shared panel for a menu or information page and clears its previous actions.
    /// </summary>
    void PrepareMenuPage(string title, string subtitle, string body)
    {
        _isResult = false;
        _levelMode = false;
        _levelCards.Clear();
        _onLevel = null;
        SetTheme(Cyan);
        HideMenuContent();
        _kicker.text = Localization.Text("CENTRO DE CONTROL", "MISSION CONTROL", "CENTRE DE CONTROL");
        _title.text = title;
        _subtitle.text = subtitle;
        _intro.text = "";
        _hintsRoot.gameObject.SetActive(false);
        _factBox.gameObject.SetActive(false);
        _menuText.rectTransform.sizeDelta = new Vector2(1000f, 390f);
        _menuText.rectTransform.anchoredPosition = new Vector2(0f, -55f);
        _menuText.resizeTextMaxSize = 30;
        _menuText.text = body;
        _menuText.gameObject.SetActive(!string.IsNullOrEmpty(body));
        SetButton(_primary, null, Vector2.zero, Cyan, null);
        SetButton(_secondary, null, Vector2.zero, Cyan, null);
        SetButton(_tertiary, null, Vector2.zero, Cyan, null);
    }

    /// <summary>
    /// Shows the difficulty cards and stores the callback for level selection.
    /// </summary>
    /// <param name="preselected">The initially highlighted difficulty level.</param>
    /// <param name="onSelected">The callback that receives the selected level.</param>
    public void ShowLevelSelect(int preselected, Action<int> onSelected)
    {
        HideMenuContent();
        _isResult = false;
        _levelMode = true;
        _onLevel = onSelected;
        _preselected = Mathf.Clamp(preselected, 1, 3);
        SetTheme(Cyan);
        _kicker.text = Localization.Text("CENTRO DE CONTROL  ·  ASTROPATH", "MISSION CONTROL  ·  ASTROPATH", "CENTRE DE CONTROL  ·  ASTROPATH");
        _title.text = Localization.Text("ELIGE TU NIVEL", "CHOOSE YOUR LEVEL", "TRIA EL TEU NIVELL");
        _subtitle.text = Localization.Text("¿Hasta dónde quieres llegar?", "How far do you want to go?", "Fins on vols arribar?");
        _intro.text = "";

        _factBox.gameObject.SetActive(false);
        _hintsRoot.gameObject.SetActive(true);
        foreach (GameObject g in _hintCards) Destroy(g);
        _hintCards.Clear();
        _levelCards.Clear();
        _themed.RemoveAll(x => x.image == null);

        string[] names = { Localization.Text("EXPLORADOR", "EXPLORER", "EXPLORADOR"),
            Localization.Text("NAVEGANTE", "NAVIGATOR", "NAVEGANT"),
            Localization.Text("COMANDANTE", "COMMANDER", "COMANDANT") };
        string[] descriptions =
        {
            Localization.Text("Solo planetas del sistema solar.", "Planets of the solar system only.", "Només planetes del sistema solar."),
            Localization.Text("Planetas y los principales satélites de Marte, Júpiter, Saturno, Urano y Neptuno, además de la Luna.",
                "Planets and major moons of Mars, Jupiter, Saturn, Uranus and Neptune, plus the Moon.",
                "Planetes i satèl·lits principals de Mart, Júpiter, Saturn, Urà i Neptú, a més de la Lluna."),
            Localization.Text("Cualquier cuerpo celeste: planetas, satélites y planetas enanos.",
                "Any celestial destination: planets, moons and dwarf planets.", "Qualsevol destinació celeste: planetes, satèl·lits i planetes nans.")
        };
        for (int i = 0; i < 3; i++)
        {
            Vector2 pos = new Vector2((i - 1) * 335f, 5f);
            Image frame = Themed(Solid(20), _hintsRoot, "Level " + (i + 1), new Vector2(310f, 330f), pos, 0.55f, 0f);
            Sprite normalSprite = Rounded(18, new Color(0.1f, 0.18f, 0.31f), new Color(0.04f, 0.09f, 0.18f));
            Sprite brightSprite = Rounded(18, new Color(0.2f, 0.36f, 0.58f), new Color(0.07f, 0.16f, 0.3f));
            Image fill = Img(normalSprite, frame.transform, "Fill", new Vector2(304f, 324f), Vector2.zero, Color.white);
            Image badge = Themed(Rounded(30, Color.white, new Color(0.7f, 0.85f, 0.97f)), frame.transform, "Badge",
                new Vector2(84f, 84f), new Vector2(0f, 95f), 1f, 0f);
            Text num = NewText(badge.transform, "Num", 52, FontStyle.Bold, new Color(0.01f, 0.05f, 0.1f),
                TextAnchor.MiddleCenter, new Vector2(84f, 84f), Vector2.zero);
            num.text = (i + 1).ToString();
            Text name = NewText(frame.transform, "Name", 30, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                new Vector2(280f, 40f), new Vector2(0f, 20f));
            name.text = names[i];
            Text desc = NewText(frame.transform, "Desc", 20, FontStyle.Normal, new Color(0.78f, 0.88f, 1f),
                TextAnchor.UpperCenter, new Vector2(276f, 140f), new Vector2(0f, -90f));
            desc.text = descriptions[i];
            _hintCards.Add(frame.gameObject);
            _levelCards.Add(new LevelCard { rect = frame.rectTransform, fill = fill, level = i + 1, normal = normalSprite, bright = brightSprite });
        }
        ApplyThemeColors();

        SetButton(_primary, null, Vector2.zero, Cyan, null);
        SetButton(_secondary, null, Vector2.zero, Cyan, null);
        Open();
    }

    /// <summary>
    /// Shows the destination category and clues with an action to accept the mission.
    /// </summary>
    /// <param name="kindPhrase">The localized description of the destination category.</param>
    /// <param name="hints">The clues to display in order.</param>
    /// <param name="onAccept">The callback invoked when the player accepts the mission.</param>
    public void ShowBriefing(string kindPhrase, string[] hints, Action onAccept)
    {
        HideMenuContent();
        _levelMode = false;
        _levelCards.Clear();
        _isResult = false;
        SetTheme(Cyan);
        _kicker.text = Localization.Text("CENTRO DE CONTROL  ·  ASTROPATH", "MISSION CONTROL  ·  ASTROPATH", "CENTRE DE CONTROL  ·  ASTROPATH");
        _title.text = Localization.Text("MISIÓN DE VUELO", "FLIGHT MISSION", "MISSIÓ DE VOL");
        _subtitle.text = ScoreTotals();
        _intro.text = Localization.Text("Aterriza en ", "Land on ", "Aterra a ") + kindPhrase + Localization.Text(" que...", " that...", " que...");
        if (Localization.Current == Localization.Language.Catalan) _intro.text = _intro.text.Replace("a el ", "al ");

        _factBox.gameObject.SetActive(false);
        _hintsRoot.gameObject.SetActive(true);
        foreach (GameObject g in _hintCards) Destroy(g);
        _hintCards.Clear();
        _themed.RemoveAll(x => x.image == null);

        int count = hints != null ? hints.Length : 0;
        float cardHeight = 92f, gap = 14f;
        float top = (count * cardHeight + (count - 1) * gap) * 0.5f - cardHeight * 0.5f;
        for (int i = 0; i < count; i++)
        {
            Vector2 pos = new Vector2(0f, top - i * (cardHeight + gap));
            Image frame = Themed(Solid(16), _hintsRoot, "Hint " + (i + 1), new Vector2(1004f, cardHeight + 4f), pos, 0.45f, 0f);
            Img(Rounded(14, new Color(0.1f, 0.18f, 0.31f), new Color(0.05f, 0.1f, 0.2f)), frame.transform, "Fill",
                new Vector2(1000f, cardHeight), Vector2.zero, Color.white);
            Image badge = Themed(Rounded(12, Color.white, new Color(0.75f, 0.85f, 0.95f)), frame.transform, "Badge",
                new Vector2(68f, cardHeight - 20f), new Vector2(-445f, 0f), 1f, 0f);
            Text num = NewText(badge.transform, "Num", 38, FontStyle.Bold, new Color(0.01f, 0.05f, 0.1f),
                TextAnchor.MiddleCenter, new Vector2(68f, cardHeight - 20f), Vector2.zero);
            num.text = (i + 1).ToString();
            Text body = NewText(frame.transform, "Text", 28, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft,
                new Vector2(860f, cardHeight - 12f), new Vector2(40f, 0f));
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 18;
            body.resizeTextMaxSize = 28;
            body.text = Capitalize(hints[i]) + ".";
            _hintCards.Add(frame.gameObject);
        }
        ApplyThemeColors();

        SetButton(_primary, Localization.Text("COMENZAR MISIÓN", "START MISSION", "INICIAR MISSIÓ"), new Vector2(0f, -310f), Cyan, onAccept);
        SetButton(_secondary, null, Vector2.zero, Cyan, null);
        Open();
    }

    /// <summary>
    /// Shows the mission outcome, a fact and actions to start another mission or quit.
    /// </summary>
    /// <param name="success">Whether the mission succeeded.</param>
    /// <param name="heading">The result title.</param>
    /// <param name="headline">The message that explains the outcome.</param>
    /// <param name="factTitle">The title of the fact section.</param>
    /// <param name="fact">The fact text.</param>
    /// <param name="onAnother">The action to start another mission.</param>
    /// <param name="onExit">The action to quit the game.</param>
    /// <param name="score">The completed mission record used to display the points and streak.</param>
    public void ShowResult(bool success, string heading, string headline, string factTitle, string fact,
                           Action onAnother, Action onExit, MissionScoreHistory.Record score = null)
    {
        HideMenuContent();
        _levelMode = false;
        _levelCards.Clear();
        _isResult = true;
        SetTheme(success ? Green : Orange);
        _kicker.text = Localization.Text("INFORME DE MISIÓN", "MISSION REPORT", "INFORME DE MISSIÓ");
        _title.text = heading;
        _subtitle.text = "";
        _intro.text = headline;
        _intro.rectTransform.sizeDelta = new Vector2(1000f, 90f);
        _intro.rectTransform.anchoredPosition = new Vector2(0f, 170f);

        _hintsRoot.gameObject.SetActive(false);
        _factBox.gameObject.SetActive(true);
        _factTag.text = factTitle;
        _factTag.color = _themeColor;
        _factText.text = fact;

        if (score != null)
        {
            _scoreSummary.text = Localization.Text("Puntuación obtenida: ", "Score obtained: ", "Puntuació obtinguda: ") + score.streakTotal;
            _scoreSummary.gameObject.SetActive(true);
        }

        SetButton(_primary, Localization.Text("OTRA MISIÓN", "ANOTHER MISSION", "UNA ALTRA MISSIÓ"), new Vector2(-215f, -310f), _themeColor, onAnother);
        SetButton(_secondary, Localization.Text("SALIR DEL JUEGO", "EXIT GAME", "SORTIR DEL JOC"), new Vector2(235f, -310f), new Color(0.6f, 0.68f, 0.8f), onExit);
        Open();
    }

    /// <summary>
    /// Hides the mission panel canvas.
    /// </summary>
    public void Hide()
    {
        if (_canvas != null) _canvas.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- interno

    /// <summary>
    /// Changes the accent color of the mission panel.
    /// </summary>
    void SetTheme(Color c)
    {
        _themeColor = c;
        _kicker.color = c;
        _title.color = c == Cyan ? Color.white : c;
        _intro.rectTransform.sizeDelta = new Vector2(1000f, 44f);
        _intro.rectTransform.anchoredPosition = new Vector2(0f, 148f);
        ApplyThemeColors();
    }

    /// <summary>
    /// Applies the current accent color and stored opacity to themed elements.
    /// </summary>
    void ApplyThemeColors()
    {
        foreach (ThemeItem t in _themed)
            if (t.image != null)
                t.image.color = new Color(_themeColor.r, _themeColor.g, _themeColor.b, t.alpha);
    }

    /// <summary>
    /// Updates the button size, label, position, accent and callback, restoring default dimensions for other screens.
    /// </summary>
    void SetButton(Btn b, string text, Vector2 pos, Color color, Action onClick, Vector2? size = null, int fontSize = 30)
    {
        b.visible = text != null;
        b.rect.gameObject.SetActive(b.visible);
        b.onClick = onClick;
        if (!b.visible) return;
        Vector2 buttonSize = size ?? b.defaultSize;
        b.rect.sizeDelta = buttonSize + new Vector2(18f, 18f);
        b.bg.rectTransform.sizeDelta = buttonSize;
        b.label.rectTransform.sizeDelta = buttonSize;
        b.label.fontSize = fontSize;
        b.label.resizeTextMaxSize = fontSize;
        b.label.text = text;
        b.rect.anchoredPosition = pos;
        b.color = color;
        b.glow.color = new Color(color.r, color.g, color.b, 0.3f);
    }

    /// <summary>
    /// Hides the information text and third action before showing a mission screen.
    /// </summary>
    void HideMenuContent()
    {
        _manualRoot.gameObject.SetActive(false);
        _albumRoot.gameObject.SetActive(false);
        _homeRoot.gameObject.SetActive(false);
        _card.gameObject.SetActive(true);
        _menuText.gameObject.SetActive(false);
        _creditsViewport.gameObject.SetActive(false);
        _creditsDragging = false;
        _scoreSummary.gameObject.SetActive(false);
        _scoreSummary.rectTransform.anchoredPosition = new Vector2(0f, -210f);
        _scoreSummary.rectTransform.sizeDelta = new Vector2(1000f, 100f);
        SetButton(_tertiary, null, Vector2.zero, Cyan, null);
    }

    /// <summary>
    /// Shows the canvas and resets the fade-in and input timing.
    /// </summary>
    void Open()
    {
        _canvas.gameObject.SetActive(true);
        _shownAt = Time.unscaledTime;
        _openedFrame = Time.frameCount;
        _group.alpha = 0f;
    }

    /// <summary>
    /// Uppercases the first character of a nonempty string.
    /// </summary>
    static string Capitalize(string s)
    {
        return string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }

    /// <summary>
    /// Updates difficulty card highlighting and submits the level selected by pointer or keyboard.
    /// </summary>
    void UpdateLevelSelect(Vector2 mouse, bool click, float pulse)
    {
        int chosen = 0;
        int hovered = 0;
        foreach (LevelCard card in _levelCards)
            if (RectTransformUtility.RectangleContainsScreenPoint(card.rect, mouse, null)) hovered = card.level;
        int highlight = hovered != 0 ? hovered : _preselected;

        foreach (LevelCard card in _levelCards)
        {
            bool on = card.level == highlight;
            card.rect.localScale = Vector3.one * (on ? 1.04f + 0.01f * pulse : 1f);
            card.fill.sprite = on ? card.bright : card.normal;
        }
        if (click && hovered != 0) chosen = hovered;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) chosen = 1;
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) chosen = 2;
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) chosen = 3;
            else if (kb.leftArrowKey.wasPressedThisFrame) _preselected = Mathf.Max(1, _preselected - 1);
            else if (kb.rightArrowKey.wasPressedThisFrame) _preselected = Mathf.Min(3, _preselected + 1);
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) chosen = _preselected;
        }
        if (chosen != 0 && _onLevel != null)
        {
            Action<int> callback = _onLevel;
            _onLevel = null;
            _levelMode = false;
            callback(chosen);
        }
    }

    /// <summary>
    /// Checks whether the pointer lies inside a button's screen-space rectangle.
    /// </summary>
    bool Hover(Btn b, Vector2 mouse)
    {
        return b.visible && RectTransformUtility.RectangleContainsScreenPoint(b.rect, mouse, null);
    }

    /// <summary>
    /// Animates the panel and dispatches pointer and keyboard actions when the pause dialog allows input.
    /// </summary>
    void Update()
    {
        if (!IsVisible) return;

        float t = Time.unscaledTime - _shownAt;
        _group.alpha = Mathf.Clamp01(t / 0.35f);
        float pop = Mathf.SmoothStep(0.94f, 1f, Mathf.Clamp01(t / 0.35f));
        _card.localScale = new Vector3(pop, pop, 1f);

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f);
        foreach (ThemeItem th in _themed)
        {
            if (th.pulse <= 0f || th.image == null) continue;
            Color c = th.image.color;
            c.a = th.alpha + th.pulse * (pulse - 0.5f) * 2f;
            th.image.color = c;
        }
        foreach (Star s in _stars)
        {
            Color c = s.image.color;
            c.a = s.baseAlpha * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * s.speed + s.phase));
            s.image.color = c;
        }

        if (MobileExitMenu.BlocksInput) return;

        Mouse mouse = Mouse.current;
        Vector2 pos = mouse != null ? mouse.position.ReadValue() : new Vector2(-1f, -1f);
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool pointerHeld = mouse != null && mouse.leftButton.isPressed;
        var touch = Touchscreen.current?.primaryTouch;
        if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
        {
            pos = touch.position.ReadValue();
            click = touch.press.wasPressedThisFrame;
            pointerHeld = touch.press.isPressed;
        }
        click &= Time.frameCount != _openedFrame;

        if (_homeRoot.gameObject.activeSelf)
        {
            FitHome();
            UpdateHome(pos, click, pulse);
            return;
        }

        if (_albumRoot.gameObject.activeSelf)
        {
            FitAlbum();
            UpdateAlbum(pos, click, pointerHeld);
            return;
        }

        if (_manualRoot.gameObject.activeSelf)
        {
            FitManual();
            UpdateManual(pos, click);
            return;
        }

        if (_levelMode)
        {
            UpdateLevelSelect(pos, click, pulse);
            return;
        }
        if (_creditsViewport.gameObject.activeSelf && UpdateCreditsScroll(pos, click, pointerHeld)) return;
        Btn[] buttons = { _primary, _secondary, _tertiary };
        foreach (Btn b in buttons)
        {
            if (!b.visible) continue;
            bool hover = Hover(b, pos);
            float breathe = (b == _primary && !hover) ? 1f + 0.02f * pulse : 1f;
            b.rect.localScale = Vector3.one * (hover ? 1.05f : breathe);
            b.bg.color = hover ? Color.Lerp(b.color, Color.white, 0.35f) : b.color;
            Color g = b.glow.color; g.a = hover ? 0.5f : 0.22f + 0.14f * pulse; b.glow.color = g;
            if (hover && click && b.onClick != null) { b.onClick(); return; }
        }

        Keyboard kb = Keyboard.current;
        if (kb == null || !_primary.visible || _primary.onClick == null || Time.frameCount == _openedFrame) return;
        if (!_isResult && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame ||
                           kb.spaceKey.wasPressedThisFrame))
            _primary.onClick();
        else if (_isResult && kb.rKey.wasPressedThisFrame)
            _primary.onClick();
    }
}

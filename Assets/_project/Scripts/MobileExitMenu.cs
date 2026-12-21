using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class MobileExitMenu : MonoBehaviour
{
    static MobileExitMenu _instance;
    bool _open;
    int _consumedFrame = -1;
    float _previousTimeScale;
    SolarSystemManager _system;
    RectTransform _safeArea, _close, _resume, _abandon, _quit;
    GameObject _dialog;
    Text _pauseTitle;
    Texture2D _circle;

    public static bool BlocksInput => _instance != null &&
        (_instance._open || _instance._consumedFrame == Time.frameCount);

    /// <summary>
    /// Creates the Android close control and pause dialog on a topmost canvas.
    /// </summary>
    void Awake()
    {
        _instance = this;
        _system = GetComponent<SolarSystemManager>();
        var root = new GameObject("Menú de salida", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        _safeArea = MakeRect("Área segura", root.transform, Vector2.zero, Vector2.zero);
        _close = MakeRect("Cerrar", _safeArea, Vector2.one, new Vector2(74f, 74f));
        _close.anchoredPosition = new Vector2(-55f, -55f);
        RawImage circleImage = _close.gameObject.AddComponent<RawImage>();
        _circle = BuildCircle();
        circleImage.texture = _circle;
        circleImage.raycastTarget = false;
        MakeLabel(_close, "×", 56);

        RectTransform panel = MakeRect("Pausa", _safeArea, Vector2.one * 0.5f, new Vector2(560f, 420f));
        _dialog = panel.gameObject;
        AddBackground(panel, new Color(0.025f, 0.065f, 0.12f, 0.98f));
        RectTransform title = MakeRect("Título", panel, Vector2.one * 0.5f, new Vector2(500f, 70f));
        title.anchoredPosition = new Vector2(0f, 150f);
        _pauseTitle = MakeLabel(title, "Partida en pausa", 40);
        _resume = MakeButton(panel, "Continuar", 56f);
        _abandon = MakeButton(panel, "Abandonar partida", -38f);
        _quit = MakeButton(panel, "Salir del juego", -132f);
        _dialog.SetActive(false);
    }

    /// <summary>
    /// Fits the controls inside the screen's safe area and checks new touches.
    /// </summary>
    void Update()
    {
        Rect safe = Screen.safeArea;
        var screenSize = new Vector2(Screen.width, Screen.height);
        _safeArea.anchorMin = safe.min / screenSize;
        _safeArea.anchorMax = safe.max / screenSize;
        _safeArea.offsetMin = _safeArea.offsetMax = Vector2.zero;

        Touchscreen screen = Touchscreen.current;
        if (screen == null) return;

        foreach (var touch in screen.touches)
        {
            if (!touch.press.wasPressedThisFrame) continue;
            if (HandlePress(touch.position.ReadValue())) return;
        }
    }

    /// <summary>
    /// Consumes touches on the close control or inside the pause menu and dispatches the selected action.
    /// </summary>
    bool HandlePress(Vector2 point)
    {
        bool hitClose = Contains(_close, point);
        if (!hitClose && !_open) return false;
        _consumedFrame = Time.frameCount;
        if (hitClose) SetOpen(!_open);
        else
        {
            if (Contains(_resume, point)) SetOpen(false);
            else if (_abandon.gameObject.activeSelf && Contains(_abandon, point))
            {
                SetOpen(false);
                _system.AbandonMobileMission();
            }
            else if (Contains(_quit, point))
            {
                SetOpen(false);
                SolarSystemManager.ExitGame();
            }
        }
        return true;
    }

    /// <summary>
    /// Shows or hides the dialog, conditionally offers mission abandonment and pauses or restores game time.
    /// </summary>
    void SetOpen(bool open)
    {
        if (_open == open) return;
        _open = open;
        _dialog.SetActive(open);
        if (open)
        {
            _pauseTitle.text = Localization.Text("Partida en pausa", "Game paused", "Partida en pausa");
            _resume.GetComponentInChildren<Text>().text = Localization.Text("Continuar", "Resume", "Continuar");
            _abandon.GetComponentInChildren<Text>(true).text = Localization.Text("Abandonar partida", "Abandon mission", "Abandonar partida");
            _quit.GetComponentInChildren<Text>().text = Localization.Text("Salir del juego", "Exit game", "Sortir del joc");
            _abandon.gameObject.SetActive(_system.CanAbandonMobileMission);
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
        else Time.timeScale = _previousTimeScale;
    }

    /// <summary>
    /// Tests whether a screen-space touch lies inside the UI rectangle.
    /// </summary>
    static bool Contains(RectTransform rect, Vector2 point) =>
        RectTransformUtility.RectangleContainsScreenPoint(rect, point);

    /// <summary>
    /// Creates and anchors a UI rectangle under the specified parent.
    /// </summary>
    static RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        return rect;
    }

    /// <summary>
    /// Adds a solid-color image behind the contents of a UI rectangle.
    /// </summary>
    static void AddBackground(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    /// <summary>
    /// Adds centered text that fills its parent rectangle.
    /// </summary>
    static Text MakeLabel(RectTransform parent, string label, int size)
    {
        RectTransform rect = MakeRect("Etiqueta", parent, Vector2.zero, Vector2.zero);
        rect.anchorMax = Vector2.one;
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>
    /// Creates a labeled dialog button at the specified vertical offset.
    /// </summary>
    static RectTransform MakeButton(RectTransform panel, string label, float y)
    {
        RectTransform button = MakeRect(label, panel, Vector2.one * 0.5f, new Vector2(440f, 76f));
        button.anchoredPosition = new Vector2(0f, y);
        AddBackground(button, new Color(0.08f, 0.19f, 0.29f));
        MakeLabel(button, label, 32);
        return button;
    }

    /// <summary>
    /// Creates the transparent texture for the circular close control and its outline.
    /// </summary>
    static Texture2D BuildCircle()
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        var center = Vector2.one * ((size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float radius = Vector2.Distance(new Vector2(x, y), center);
            pixels[y * size + x] = radius > 46f ? new Color32(0, 0, 0, 0) :
                radius > 43f ? new Color32(207, 228, 246, 220) : new Color32(12, 29, 45, 195);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }

    /// <summary>
    /// Restores game time if paused and releases the generated circle texture and instance reference.
    /// </summary>
    void OnDestroy()
    {
        if (_open) Time.timeScale = _previousTimeScale;
        if (_instance == this) _instance = null;
        if (_circle != null) Destroy(_circle);
    }
}

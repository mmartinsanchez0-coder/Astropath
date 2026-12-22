using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public partial class MissionPanel
{
    const float HomeWidth = 1600f, HomeHeight = 820f;
    static readonly Color HomeButtonColor = new Color(0.055f, 0.11f, 0.20f);
    static readonly Color HomeTextColor = new Color(0.86f, 0.94f, 1f);

    RectTransform _homeRoot, _homeContent, _homePlanet;
    RawImage _homePlanetImage, _homeSunImage;
    Image _homeCometImage;
    RectTransform _homeSunGlow, _homeSun, _homeComet;
    Material _homePlanetMaterial, _homeSunMaterial;
    float _homeCometWait = 4f, _homeCometElapsed, _homeCometDuration;
    Vector2 _homeCometStart, _homeCometEnd;
    float _homeLayoutScale;
    float _homePlanetYaw;
    Text _homeKicker, _homeSubtitle, _homeNotice;
    Btn _homePlay, _homeInstructions, _homeAlbum, _homeHistory, _homeLanguage, _homeCredits, _homeExit;
    Btn[] _homeButtons;

    /// <summary>Builds a two-column home screen with the Astropath identity, a rotating planet and navigation buttons.</summary>
    void BuildHome(RectTransform root)
    {
        _homeRoot = NewImage(root, "Home Menu", Vector2.zero, Vector2.zero, Color.clear).rectTransform;
        _homeRoot.anchorMin = Vector2.zero;
        _homeRoot.anchorMax = Vector2.one;
        _homeRoot.offsetMin = _homeRoot.offsetMax = Vector2.zero;
        _homeRoot.gameObject.AddComponent<RectMask2D>();

        Image background = NewImage(_homeRoot, "Home Background", Vector2.zero, Vector2.zero, Color.white);
        background.sprite = HomeBackgroundSprite();
        background.type = Image.Type.Simple;
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.anchorMax = Vector2.one;
        background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;

        var random = new System.Random(184);
        for (int i = 0; i < 90; i++)
        {
            float size = i % 5 == 0 ? 3f : 1.6f;
            Image star = NewImage(_homeRoot, "Home Star", Vector2.one * size, Vector2.zero,
                new Color(0.70f, 0.87f, 1f, 0.30f + (float)random.NextDouble() * 0.25f));
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
            star.rectTransform.anchoredPosition = Vector2.zero;
        }

        BuildHomeSpaceBackdrop();

        _homePlanetImage = MakeAlbumPicture(_homeRoot, Vector2.one * 940f, Vector2.zero);
        _homePlanetImage.color = new Color(0.70f, 0.82f, 1f, 1f);
        if (_albumPreviewMaterial != null)
        {
            _homePlanetMaterial = new Material(_albumPreviewMaterial);
            _homePlanetMaterial.SetFloat("_PreviewPitch", -12f * Mathf.Deg2Rad);
            _homePlanetMaterial.SetVector("_PreviewLight", new Vector4(-0.45f, 0.85f, 0.34f, 0f));
            _homePlanetMaterial.SetFloat("_PreviewAmbient", 0.24f);
            _homePlanetMaterial.SetFloat("_PreviewRim", 0.95f);
            _homePlanetImage.material = _homePlanetMaterial;
        }
        _homePlanet = _homePlanetImage.rectTransform;
        _homePlanet.anchorMin = _homePlanet.anchorMax = Vector2.zero;
        _homePlanet.pivot = Vector2.one * 0.5f;

        _homeContent = new GameObject("Home Content", typeof(RectTransform)).GetComponent<RectTransform>();
        _homeContent.SetParent(_homeRoot, false);
        _homeContent.anchorMin = _homeContent.anchorMax = _homeContent.pivot = Vector2.one * 0.5f;
        _homeContent.sizeDelta = new Vector2(HomeWidth, HomeHeight);

        _homeKicker = NewText(_homeContent, "Control Center", 32, FontStyle.Bold, Cyan, TextAnchor.MiddleLeft,
            new Vector2(700f, 45f), new Vector2(-390f, 110f));
        Texture titleTexture = Resources.Load<Texture2D>("HomeAstropathTitle");
        if (titleTexture != null)
        {
            RawImage title = MakeHomeImage(_homeContent, "Astropath Title", titleTexture);
            title.uvRect = new Rect(0f, 0.25f, 1f, 0.49f);
            title.rectTransform.sizeDelta = new Vector2(720f, 118f);
            title.rectTransform.anchoredPosition = new Vector2(-380f, 28f);
        }
        else
        {
            NewText(_homeContent, "Astropath Title", 96, FontStyle.BoldAndItalic, Color.white, TextAnchor.MiddleLeft,
                new Vector2(720f, 116f), new Vector2(-380f, 28f)).text = "ASTROPATH";
        }
        _homeSubtitle = NewText(_homeContent, "Home Subtitle", 37, FontStyle.Normal, HomeTextColor, TextAnchor.MiddleLeft,
            new Vector2(710f, 65f), new Vector2(-385f, -72f));

        _homePlay = NewButton("Home Play", new Vector2(720f, 132f), _homeContent);
        _homeAlbum = NewButton("Home Album", new Vector2(348f, 138f), _homeContent);
        _homeHistory = NewButton("Home History", new Vector2(348f, 138f), _homeContent);
        _homeInstructions = NewButton("Home Instructions", new Vector2(720f, 98f), _homeContent);
        _homeLanguage = NewButton("Home Language", new Vector2(178f, 66f), _homeContent);
        _homeCredits = NewButton("Home Credits", new Vector2(178f, 66f), _homeContent);
        _homeExit = NewButton("Home Exit", new Vector2(720f, 90f), _homeContent);
        _homeButtons = new[] { _homePlay, _homeAlbum, _homeHistory, _homeInstructions, _homeLanguage, _homeCredits, _homeExit };

        _homeAlbum.label.rectTransform.anchoredPosition = new Vector2(0f, -30f);
        _homeHistory.label.rectTransform.anchoredPosition = new Vector2(0f, -30f);
        AddHomeAlbumIcon(_homeAlbum.bg.transform);
        AddHomeHistoryIcon(_homeHistory.bg.transform);

        _homeNotice = NewText(_homeContent, "Scale Notice", 26, FontStyle.Normal, HomeTextColor,
            TextAnchor.MiddleCenter, new Vector2(1480f, 60f), new Vector2(0f, -365f));
        _homeNotice.resizeTextForBestFit = true;
        _homeNotice.resizeTextMinSize = 21;
        _homeNotice.resizeTextMaxSize = 26;
        _homeRoot.gameObject.SetActive(false);
    }

    /// <summary>Creates a non-interactive picture for the animated home background.</summary>
    RawImage MakeHomeImage(RectTransform parent, string name, Texture texture)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.one * 0.5f;
        image.rectTransform.pivot = Vector2.one * 0.5f;
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>Builds a glowing Sun and an occasional comet behind the Earth and menu content.</summary>
    void BuildHomeSpaceBackdrop()
    {
        Image glow = NewImage(_homeRoot, "Home Sun Glow", Vector2.zero, Vector2.zero, Color.white);
        glow.sprite = HomeSolarGlowSprite();
        glow.type = Image.Type.Simple;
        glow.raycastTarget = false;
        _homeSunGlow = glow.rectTransform;
        _homeSunGlow.anchorMin = _homeSunGlow.anchorMax = Vector2.zero;

        _homeSunImage = MakeAlbumPicture(_homeRoot, Vector2.zero, Vector2.zero);
        _homeSunImage.raycastTarget = false;
        _homeSun = _homeSunImage.rectTransform;
        _homeSun.anchorMin = _homeSun.anchorMax = Vector2.zero;
        if (_albumPreviewMaterial != null)
        {
            _homeSunMaterial = new Material(_albumPreviewMaterial);
            _homeSunMaterial.SetFloat("_PreviewEmission", 1.45f);
            _homeSunImage.material = _homeSunMaterial;
        }

        _homeCometImage = NewImage(_homeRoot, "Home Comet", Vector2.zero, Vector2.zero, Color.white);
        _homeCometImage.sprite = HomeCometSprite();
        _homeCometImage.type = Image.Type.Simple;
        _homeCometImage.raycastTarget = false;
        _homeComet = _homeCometImage.rectTransform;
        _homeComet.anchorMin = _homeComet.anchorMax = Vector2.zero;
        _homeComet.pivot = new Vector2(0.86f, 0.5f);
        _homeComet.gameObject.SetActive(false);
    }

    /// <summary>Creates a soft, warm radial glow with transparent edges around the solar disc.</summary>
    static Sprite HomeSolarGlowSprite()
    {
        const string key = "home-solar-glow";
        if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float radius = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
            float alpha = Mathf.Pow(Mathf.Max(0f, 1f - radius), 2.3f) * 0.95f;
            pixels[y * size + x] = new Color(1f, 0.52f, 0.18f, alpha);
        }
        texture.SetPixels(pixels);
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f);
        SpriteCache[key] = sprite;
        return sprite;
    }

    /// <summary>Creates a compact white comet head with a tapered, fading blue-white trail.</summary>
    static Sprite HomeCometSprite()
    {
        const string key = "home-comet";
        if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
        const int width = 256, height = 32;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = (x + 0.5f) / width;
            float v = ((y + 0.5f) / height - 0.5f) * 2f;
            float along = Mathf.Clamp01(u / 0.86f);
            float trailWidth = Mathf.Lerp(0.025f, 0.24f, along);
            float trail = u <= 0.86f ? Mathf.Pow(along, 1.65f) * Mathf.Exp(-v * v / (trailWidth * trailWidth)) * 0.8f : 0f;
            float dx = (u - 0.86f) * width / height * 2f;
            float radius = dx * dx + v * v;
            float halo = Mathf.Exp(-radius * 6f) * 0.55f;
            float core = Mathf.Exp(-radius * 45f);
            Color color = Color.Lerp(new Color(0.48f, 0.76f, 1f), Color.white, core);
            color.a = Mathf.Clamp01(trail + halo + core);
            pixels[y * width + x] = color;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), Vector2.one * 0.5f);
        SpriteCache[key] = sprite;
        return sprite;
    }

    /// <summary>Starts a comet at irregular intervals and moves it across the background before hiding it.</summary>
    void AnimateHomeComet()
    {
        if (_homeComet == null) return;
        float dt = Time.unscaledDeltaTime;
        if (!_homeComet.gameObject.activeSelf)
        {
            _homeCometWait -= dt;
            if (_homeCometWait > 0f) return;
            _homeCometElapsed = 0f;
            _homeCometDuration = UnityEngine.Random.Range(1.7f, 2.7f);
            float y = UnityEngine.Random.Range(0.65f, 0.98f);
            float endY = Mathf.Max(0.25f, y - UnityEngine.Random.Range(0.22f, 0.48f));
            bool moveRight = UnityEngine.Random.value < 0.5f;
            _homeCometStart = new Vector2(moveRight ? -0.15f : 1.15f, y);
            _homeCometEnd = new Vector2(moveRight ? 1.15f : -0.15f, endY);
            _homeComet.gameObject.SetActive(true);
        }

        _homeCometElapsed += dt;
        float progress = Mathf.Clamp01(_homeCometElapsed / _homeCometDuration);
        Vector2 area = _homeRoot.rect.size;
        Vector2 direction = Vector2.Scale(_homeCometEnd - _homeCometStart, area);
        _homeComet.anchoredPosition = Vector2.Scale(Vector2.Lerp(_homeCometStart, _homeCometEnd, progress), area);
        _homeComet.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        _homeComet.sizeDelta = new Vector2(230f, 28f) * _homeLayoutScale;
        float fade = Mathf.Clamp01(progress * 10f) * Mathf.Clamp01((1f - progress) * 8f);
        _homeCometImage.color = new Color(1f, 1f, 1f, fade);
        if (progress >= 1f)
        {
            _homeComet.gameObject.SetActive(false);
            _homeCometWait = UnityEngine.Random.Range(8f, 17f);
        }
    }
    /// <summary>Creates a horizontal navy gradient for the full-width home background.</summary>
    static Sprite HomeBackgroundSprite()
    {
        const string key = "home-background-gradient";
        if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
        const int size = 128;
        Texture2D texture = new Texture2D(size, 2, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * 2];
        for (int x = 0; x < size; x++)
        {
            Color color = Color.Lerp(new Color(0.065f, 0.11f, 0.24f), new Color(0.015f, 0.025f, 0.055f), x / (float)(size - 1));
            pixels[x] = pixels[size + x] = color;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, 2f), Vector2.one * 0.5f);
        SpriteCache[key] = sprite;
        return sprite;
    }

    /// <summary>Creates an outlined circular icon used for the album and history shortcuts.</summary>
    static Sprite HomeRingSprite()
    {
        const string key = "home-icon-ring";
        if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null) return cached;
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float radius = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude;
            pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(30f - radius) * Mathf.Clamp01(radius - 25f));
        }
        texture.SetPixels(pixels);
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f);
        SpriteCache[key] = sprite;
        return sprite;
    }

    /// <summary>Draws a compact orbit symbol above the album button label.</summary>
    void AddHomeAlbumIcon(Transform parent)
    {
        Image orbit = NewImage(parent, "Album Orbit", new Vector2(52f, 33f), new Vector2(0f, 34f), Cyan);
        orbit.sprite = HomeRingSprite();
        orbit.type = Image.Type.Simple;
        orbit.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        Image body = NewImage(parent, "Album Planet", new Vector2(21f, 21f), new Vector2(0f, 34f), Cyan);
        body.sprite = Solid(32);
        body.type = Image.Type.Simple;
    }

    /// <summary>Draws a compact clock symbol above the history button label.</summary>
    void AddHomeHistoryIcon(Transform parent)
    {
        Image clock = NewImage(parent, "History Clock", new Vector2(43f, 43f), new Vector2(0f, 34f), Cyan);
        clock.sprite = HomeRingSprite();
        clock.type = Image.Type.Simple;
        Img(Solid(2), clock.transform, "Clock Hand", new Vector2(3.5f, 14f), new Vector2(0f, 6f), Cyan);
        Img(Solid(2), clock.transform, "Clock Hand", new Vector2(10f, 3.5f), new Vector2(4f, 0f), Cyan);
    }

    /// <summary>Shows the home screen and links every shortcut to the existing game menus.</summary>
    void ShowHome(Action onPlay)
    {
        _card.gameObject.SetActive(false);
        _homeRoot.gameObject.SetActive(true);
        _homePlanetImage.texture = SolarSystemManager.Instance?.GetAlbumTexture("Earth");
        _homeSunImage.texture = SolarSystemManager.Instance?.GetAlbumTexture("Sun");
        _homeSunImage.gameObject.SetActive(_homeSunImage.texture != null);
        _homePlanetImage.gameObject.SetActive(_homePlanetImage.texture != null);
        _homeKicker.text = Localization.Text("CENTRO DE CONTROL", "MISSION CONTROL", "CENTRE DE CONTROL");
        _homeSubtitle.text = Localization.Text("Explora el sistema solar", "Explore the solar system", "Explora el sistema solar");
        _homeNotice.text = Localization.ScaleNotice;
        ConfigureHomeButton(_homePlay, Localization.Text("JUGAR", "PLAY", "JUGAR"), new Vector2(390f, 160f), Green, onPlay, 54, true);
        ConfigureHomeButton(_homeAlbum, Localization.Text("Álbum estelar", "Star album", "Àlbum estel·lar"), new Vector2(204f, 1f), HomeButtonColor,
            () => ShowAlbum(onPlay), 34);
        ConfigureHomeButton(_homeHistory, Localization.Text("Historial", "History", "Historial"), new Vector2(576f, 1f), HomeButtonColor,
            () => ShowHistory(onPlay), 34);
        ConfigureHomeButton(_homeInstructions, Localization.Text("Cómo jugar", "How to play", "Com es juga"), new Vector2(390f, -125f), HomeButtonColor,
            () => ShowInstructions(onPlay), 36);
        ConfigureHomeButton(_homeLanguage, Localization.Text("IDIOMA", "LANGUAGE", "IDIOMA"), new Vector2(465f, 325f), HomeButtonColor,
            () => ShowLanguageSelect(onPlay), 27);
        ConfigureHomeButton(_homeCredits, Localization.Text("CRÉDITOS", "CREDITS", "CRÈDITS"), new Vector2(662f, 325f), HomeButtonColor,
            () => ShowCredits(onPlay), 27);
        ConfigureHomeButton(_homeExit, Localization.Text("Salir del juego", "Exit game", "Sortir del joc"),
            new Vector2(390f, -237f), HomeButtonColor, SolarSystemManager.ExitGame, 34);
        FitHome();
    }

    /// <summary>Styles the primary green action and the outlined cyan shortcuts using the game's shared button components.</summary>
    void ConfigureHomeButton(Btn button, string text, Vector2 position, Color color, Action action, int fontSize, bool primary = false)
    {
        SetButton(button, text, position, color, action, fontSize: fontSize);
        button.rect.sizeDelta = button.defaultSize + Vector2.one * (primary ? 10f : 5f);
        button.bg.color = color;
        button.glow.color = primary ? new Color(Green.r, Green.g, Green.b, 0.55f) : Cyan;
        button.label.color = primary ? new Color(0.01f, 0.09f, 0.08f) : Color.white;
    }

    /// <summary>Fits the home content and background into the device's safe area without distorting the two-column layout.</summary>
    void FitHome()
    {
        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, Screen.width, Screen.height);
        Vector2 screen = new Vector2(Screen.width, Screen.height);
        _homeRoot.anchorMin = safe.min / screen;
        _homeRoot.anchorMax = safe.max / screen;
        _homeRoot.offsetMin = _homeRoot.offsetMax = Vector2.zero;
        float scale = Mathf.Min(safe.width / HomeWidth, safe.height / HomeHeight) / Mathf.Max(0.01f, _canvas.scaleFactor);
        _homeContent.localScale = Vector3.one * scale;
        _homeLayoutScale = scale;
        _homeSunGlow.sizeDelta = Vector2.one * (550f * scale);
        _homeSunGlow.anchoredPosition = new Vector2(-22f, 465f) * scale;
        _homeSun.sizeDelta = Vector2.one * (228f * scale);
        _homeSun.anchoredPosition = _homeSunGlow.anchoredPosition;
        _homePlanet.sizeDelta = Vector2.one * (940f * scale);
        _homePlanet.anchoredPosition = new Vector2(185f, -25f) * scale;
    }

    /// <summary>Animates the home buttons and dispatches touch, mouse and keyboard selections.</summary>
    void UpdateHome(Vector2 pointer, bool click, float pulse)
    {
        if (_homePlanetMaterial != null)
        {
            _homePlanetYaw = Mathf.Repeat(_homePlanetYaw + 9f * Time.unscaledDeltaTime, 360f);
            _homePlanetMaterial.SetFloat("_PreviewYaw", _homePlanetYaw * Mathf.Deg2Rad);
        }
        AnimateHomeComet();
        foreach (Btn button in _homeButtons)
        {
            bool primary = button == _homePlay;
            bool hover = Hover(button, pointer);
            button.rect.localScale = Vector3.one * (hover ? 1.035f : primary ? 1f + 0.008f * pulse : 1f);
            button.bg.color = hover ? Color.Lerp(button.color, primary ? Color.white : Cyan, primary ? 0.18f : 0.12f) : button.color;
            button.glow.color = primary ? new Color(Green.r, Green.g, Green.b, hover ? 0.85f : 0.5f + pulse * 0.12f) : Cyan;
            if (hover && click && button.onClick != null)
            {
                button.onClick();
                return;
            }
        }
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && Time.frameCount != _openedFrame &&
            (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            _homePlay.onClick?.Invoke();
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class MissionPanel
{
    const float AlbumWidth = 1500f, AlbumHeight = 840f;
    const int AlbumColumns = 4;
    const float AlbumRowHeight = 225f;
    const float AlbumFactsTop = 438f;
    const float AlbumRotationDegreesPerSecond = 18f;
    static readonly Color AlbumSurface = new Color(0.065f, 0.115f, 0.18f);
    static readonly Color AlbumMuted = new Color(0.78f, 0.87f, 0.94f);

    sealed class AlbumAction
    {
        public Image background;
        public Text label;
        public Action action;
    }

    sealed class AlbumSlot
    {
        public Image background;
        public RawImage picture;
        public Text name, locked;
        public CelestialAlbum.Entry entry;
    }

    RectTransform _albumRoot, _albumGrid, _albumDetail, _albumViewport, _albumScrollContent, _albumScrollHandle;
    RectTransform _albumGridViewport, _albumGridContent, _albumGridScrollHandle;
    Text _albumTitle, _albumProgress, _albumPhysical, _albumDiscovered, _albumFactTitle, _albumFacts;
    RawImage _albumPortrait;
    Btn _albumBack;
    readonly AlbumAction[] _albumTabs = new AlbumAction[4];
    readonly List<AlbumSlot> _albumSlots = new List<AlbumSlot>();
    readonly List<CelestialAlbum.Entry> _albumEntries = new List<CelestialAlbum.Entry>();
    Material _albumPreviewMaterial, _albumRingMaterial, _albumPortraitMaterial;
    Action _albumOnPlay;
    int _albumCategory;
    CelestialAlbum.Entry _albumSelected;
    enum AlbumGesture { None, Rotate, Scroll }
    AlbumGesture _albumGesture;
    Vector2 _albumDragLast;
    float _albumScrollOffset, _albumScrollMax, _albumYaw, _albumPitch;
    float _albumGridOffset, _albumGridMax;
    bool _albumGridPress, _albumGridDragged;
    Vector2 _albumGridStart, _albumGridLast;
    AlbumSlot _albumPressedSlot;

    /// <summary>Builds a responsive album with category tabs, a continuous scrollable collection and a separate detail view.</summary>
    void BuildAlbum(RectTransform root)
    {
        _albumRoot = Img(Solid(18), root, "Star Album", new Vector2(AlbumWidth, AlbumHeight), Vector2.zero,
            new Color(0.15f, 0.48f, 0.64f)).rectTransform;
        Img(Solid(16), _albumRoot, "Album Surface", new Vector2(1494f, 834f), Vector2.zero, new Color(0.035f, 0.065f, 0.11f));
        _albumTitle = NewText(_albumRoot, "Album Title", 52, FontStyle.Bold, Color.white,
            TextAnchor.MiddleCenter, new Vector2(1400f, 64f), new Vector2(0f, 370f));
        _albumProgress = NewText(_albumRoot, "Album Progress", 32, FontStyle.Bold, Cyan,
            TextAnchor.MiddleCenter, new Vector2(1400f, 44f), new Vector2(0f, 310f));

        Shader shader = Resources.Load<Shader>("AlbumPlanetPreview");
        if (shader != null && shader.isSupported)
        {
            _albumPreviewMaterial = new Material(shader);
            _albumRingMaterial = new Material(shader);
            _albumRingMaterial.SetFloat("_Ringed", 1f);
            _albumPortraitMaterial = new Material(shader);
        }
        _albumGrid = NewImage(_albumRoot, "Album Grid", new Vector2(AlbumWidth, AlbumHeight), Vector2.zero, Color.clear).rectTransform;
        for (int i = 0; i < _albumTabs.Length; i++)
        {
            int category = i - 1;
            _albumTabs[i] = MakeAlbumAction(_albumGrid, "Category", new Vector2(332f, 78f),
                new Vector2((i - 1.5f) * 350f, 228f), () => SelectAlbumCategory(category));
            _albumTabs[i].label.resizeTextForBestFit = true;
            _albumTabs[i].label.resizeTextMinSize = 25;
            _albumTabs[i].label.resizeTextMaxSize = 34;
        }
        _albumGridViewport = NewImage(_albumGrid, "Scrollable Collection", new Vector2(1400f, 480f),
            new Vector2(0f, -64f), Color.clear).rectTransform;
        _albumGridViewport.gameObject.AddComponent<RectMask2D>();
        _albumGridContent = new GameObject("Collection Content", typeof(RectTransform)).GetComponent<RectTransform>();
        _albumGridContent.SetParent(_albumGridViewport, false);
        _albumGridContent.anchorMin = _albumGridContent.anchorMax = _albumGridContent.pivot = new Vector2(0.5f, 1f);
        _albumGridContent.sizeDelta = new Vector2(1360f, 480f);
        for (int i = 0; i < CelestialAlbum.Catalog.Count; i++)
        {
            Image card = Img(Solid(12), _albumGridContent, "Body Card", new Vector2(320f, 208f), Vector2.zero, AlbumSurface);
            SetAlbumDetailPosition(card.rectTransform, (i % AlbumColumns - 1.5f) * 340f, 110f + i / AlbumColumns * AlbumRowHeight);
            RawImage picture = MakeAlbumPicture(card.transform, new Vector2(140f, 140f), new Vector2(0f, 29f));
            Text locked = NewText(card.transform, "Locked Symbol", 76, FontStyle.Bold, AlbumMuted, TextAnchor.MiddleCenter,
                new Vector2(140f, 140f), new Vector2(0f, 29f));
            Text name = NewText(card.transform, "Body Name", 34, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                new Vector2(316f, 48f), new Vector2(0f, -75f));
            _albumSlots.Add(new AlbumSlot { background = card, picture = picture, locked = locked, name = name });
        }
        Img(Solid(3), _albumGridViewport, "Collection Scroll Track", new Vector2(7f, 470f), new Vector2(690f, 0f), AlbumSurface);
        _albumGridScrollHandle = Img(Solid(3), _albumGridViewport, "Collection Scroll Handle", new Vector2(7f, 100f),
            new Vector2(690f, 0f), Cyan).rectTransform;

        _albumDetail = NewImage(_albumRoot, "Album Detail", new Vector2(AlbumWidth, AlbumHeight), Vector2.zero, Color.clear).rectTransform;
        _albumViewport = NewImage(_albumDetail, "Scrollable Detail", new Vector2(1400f, 560f), new Vector2(0f, -20f), Color.clear).rectTransform;
        _albumViewport.gameObject.AddComponent<RectMask2D>();
        _albumScrollContent = new GameObject("Detail Content", typeof(RectTransform)).GetComponent<RectTransform>();
        _albumScrollContent.SetParent(_albumViewport, false);
        _albumScrollContent.anchorMin = _albumScrollContent.anchorMax = _albumScrollContent.pivot = new Vector2(0.5f, 1f);
        _albumScrollContent.sizeDelta = new Vector2(1360f, 560f);
        _albumPortrait = MakeAlbumPicture(_albumScrollContent, new Vector2(300f, 300f), Vector2.zero);
        SetAlbumDetailPosition(_albumPortrait.rectTransform, -450f, 165f);
        _albumDiscovered = NewText(_albumScrollContent, "Discovery Date", 30, FontStyle.Bold, Cyan, TextAnchor.MiddleCenter,
            new Vector2(500f, 50f), Vector2.zero);
        SetAlbumDetailPosition(_albumDiscovered.rectTransform, -450f, 340f);
        _albumPhysical = NewText(_albumScrollContent, "Physical Data", 39, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft,
            new Vector2(850f, 285f), Vector2.zero);
        SetAlbumDetailPosition(_albumPhysical.rectTransform, 220f, 165f);
        _albumPhysical.lineSpacing = 1.22f;
        _albumFactTitle = NewText(_albumScrollContent, "Facts Title", 38, FontStyle.Bold, Cyan, TextAnchor.MiddleLeft,
            new Vector2(1280f, 52f), Vector2.zero);
        SetAlbumDetailPosition(_albumFactTitle.rectTransform, 0f, 400f);
        _albumFacts = NewText(_albumScrollContent, "Facts", 38, FontStyle.Normal, Color.white, TextAnchor.UpperLeft,
            new Vector2(1280f, 100f), Vector2.zero);
        _albumFacts.rectTransform.anchorMin = _albumFacts.rectTransform.anchorMax = _albumFacts.rectTransform.pivot = new Vector2(0.5f, 1f);
        _albumFacts.rectTransform.anchoredPosition = new Vector2(0f, -AlbumFactsTop);
        _albumFacts.lineSpacing = 1.25f;
        _albumFacts.verticalOverflow = VerticalWrapMode.Overflow;
        Img(Solid(3), _albumViewport, "Scroll Track", new Vector2(7f, 550f), new Vector2(690f, 0f), AlbumSurface);
        _albumScrollHandle = Img(Solid(3), _albumViewport, "Scroll Handle", new Vector2(7f, 100f), new Vector2(690f, 0f), Cyan).rectTransform;

        _albumBack = NewButton("Album Back", new Vector2(430f, 92f), _albumRoot);
        _albumRoot.gameObject.SetActive(false);
    }

    /// <summary>Anchors a detail element to the top of the scrollable page.</summary>
    static void SetAlbumDetailPosition(RectTransform rect, float x, float top)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = new Vector2(x, -top);
    }

    /// <summary>Creates a tappable album action using the game's shared panel styling.</summary>
    AlbumAction MakeAlbumAction(Transform parent, string name, Vector2 size, Vector2 position, Action action)
    {
        Image background = Img(Rounded(20, Color.white, new Color(0.72f, 0.8f, 0.9f)), parent, name, size, position, AlbumSurface);
        Text label = NewText(background.transform, "Label", 34, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
            size - new Vector2(12f, 8f), Vector2.zero);
        return new AlbumAction { background = background, label = label, action = action };
    }

    /// <summary>Creates a UI preview that displays an existing celestial texture projected onto a sphere.</summary>
    RawImage MakeAlbumPicture(Transform parent, Vector2 size, Vector2 position)
    {
        GameObject go = new GameObject("Celestial Preview", typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        RawImage image = go.GetComponent<RawImage>();
        image.raycastTarget = false;
        if (_albumPreviewMaterial != null) image.material = _albumPreviewMaterial;
        return image;
    }

    /// <summary>Applies the body surface and approximate physical shape to a thumbnail or detail portrait.</summary>
    void SetAlbumPicture(RawImage image, string id, float size)
    {
        image.texture = SolarSystemManager.Instance?.GetAlbumTexture(id);
        image.rectTransform.sizeDelta = new Vector2(size, size * CelestialShape.AlbumAspectRatio(id));
        if (image == _albumPortrait && _albumPortraitMaterial != null)
        {
            _albumPortraitMaterial.SetFloat("_Ringed", id == "Saturn" ? 1f : 0f);
            image.material = _albumPortraitMaterial;
        }
        else if (_albumPreviewMaterial != null)
            image.material = id == "Saturn" ? _albumRingMaterial : _albumPreviewMaterial;
        image.gameObject.SetActive(image.texture != null);
    }

    /// <summary>Opens the album from the main menu and restores its category grid.</summary>
    void ShowAlbum(Action onPlay)
    {
        PrepareMenuPage("", "", "");
        _albumOnPlay = onPlay;
        _card.gameObject.SetActive(false);
        _albumRoot.gameObject.SetActive(true);
        SelectAlbumCategory(-1);
        FitAlbum();
        Open();
    }

    /// <summary>Restricts the album to the phone's safe area while retaining its landscape aspect ratio.</summary>
    void FitAlbum()
    {
        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, Screen.width, Screen.height);
        _albumRoot.anchorMin = _albumRoot.anchorMax = safe.center / new Vector2(Screen.width, Screen.height);
        _albumRoot.anchoredPosition = Vector2.zero;
        float scale = 0.96f * Mathf.Min(safe.width / AlbumWidth, safe.height / AlbumHeight);
        _albumRoot.localScale = Vector3.one * (scale / Mathf.Max(0.01f, _canvas.scaleFactor));
    }

    /// <summary>Filters the album and orders unlocked bodies by their first discovery date, followed by locked bodies.</summary>
    void SelectAlbumCategory(int category)
    {
        _albumCategory = category;
        _albumGridOffset = 0f;
        _albumGridPress = false;
        _albumEntries.Clear();
        foreach (var entry in CelestialAlbum.Catalog)
            if (category == -1 || entry.category == category) _albumEntries.Add(entry);
        _albumEntries.Sort((a, b) =>
        {
            int order = CelestialAlbum.DiscoveryOrder(a.id).CompareTo(CelestialAlbum.DiscoveryOrder(b.id));
            return order != 0 ? order : string.CompareOrdinal(a.id, b.id);
        });
        RefreshAlbumGrid();
    }

    /// <summary>Displays category totals and the complete collection in the scrollable grid.</summary>
    void RefreshAlbumGrid()
    {
        _albumSelected = null;
        _albumDetail.gameObject.SetActive(false);
        _albumGrid.gameObject.SetActive(true);
        _albumTitle.text = Localization.Text("ÁLBUM ESTELAR", "STAR ALBUM", "ÀLBUM ESTEL·LAR");
        int[] counts = new int[3], discovered = new int[3];
        int total = 0;
        foreach (var entry in CelestialAlbum.Catalog)
        {
            counts[entry.category]++;
            if (!CelestialAlbum.IsDiscovered(entry.id)) continue;
            discovered[entry.category]++;
            total++;
        }
        _albumProgress.text = string.Format(Localization.Text("{0} de {1} destinos descubiertos", "{0} of {1} destinations discovered", "{0} de {1} destinacions descobertes"), total, CelestialAlbum.Catalog.Count);
        for (int i = 0; i < _albumTabs.Length; i++)
        {
            int category = i - 1;
            _albumTabs[i].label.text = category == -1 ? Localization.Text("Todos", "All", "Tots") + $"  {total}/{CelestialAlbum.Catalog.Count}" :
                CelestialAlbum.CategoryName(category) + $"  {discovered[category]}/{counts[category]}";
            _albumTabs[i].background.color = category == _albumCategory ? Cyan : new Color(0.13f, 0.37f, 0.52f);
            _albumTabs[i].label.color = category == _albumCategory ? new Color(0.01f, 0.05f, 0.1f) : Color.white;
        }
        for (int i = 0; i < _albumSlots.Count; i++)
        {
            AlbumSlot slot = _albumSlots[i];
            slot.entry = i < _albumEntries.Count ? _albumEntries[i] : null;
            slot.background.gameObject.SetActive(slot.entry != null);
            if (slot.entry == null) continue;
            bool unlocked = CelestialAlbum.IsDiscovered(slot.entry.id);
            if (unlocked) SetAlbumPicture(slot.picture, slot.entry.id, 140f);
            else
            {
                slot.picture.texture = null;
                slot.picture.gameObject.SetActive(false);
            }
            slot.locked.gameObject.SetActive(!unlocked || slot.picture.texture == null);
            slot.locked.text = unlocked ? "—" : "?";
            slot.name.text = unlocked ? MissionContent.GetShortName(slot.entry.id) : Localization.Text("Bloqueado", "Locked", "Bloquejat");
            slot.name.color = unlocked ? Color.white : AlbumMuted;
        }
        int rows = Mathf.CeilToInt(_albumEntries.Count / (float)AlbumColumns);
        _albumGridContent.sizeDelta = new Vector2(1360f, Mathf.Max(_albumGridViewport.rect.height, rows * AlbumRowHeight));
        _albumGridMax = Mathf.Max(0f, _albumGridContent.rect.height - _albumGridViewport.rect.height);
        SetAlbumGridScroll(_albumGridOffset);
        SetAlbumBackButton();
    }

    /// <summary>Displays the selected discovered body's surface image, physical data, discovery date and educational facts.</summary>
    void ShowAlbumDetail(CelestialAlbum.Entry entry)
    {
        if (!CelestialAlbum.IsDiscovered(entry.id)) return;
        _albumSelected = entry;
        _albumGesture = AlbumGesture.None;
        _albumYaw = _albumPitch = _albumScrollOffset = 0f;
        _albumGrid.gameObject.SetActive(false);
        _albumDetail.gameObject.SetActive(true);
        _albumTitle.text = MissionContent.GetShortName(entry.id).ToUpperInvariant();
        _albumProgress.text = entry.moon != null ? Localization.Text("Satélite de ", "Moon of ", "Satèl·lit de ") + MissionContent.GetShortName(entry.moon.Parent) : CelestialAlbum.CategoryName(entry.category);
        SetAlbumPicture(_albumPortrait, entry.id, 300f);
        ApplyAlbumRotation();
        _albumDiscovered.text = Localization.Text("Descubierto por ti: ", "Discovered by you: ", "Descobert per tu: ") + CelestialAlbum.DiscoveryDate(entry.id);
        _albumPhysical.text = CelestialAlbum.PhysicalData(entry);
        BuildAlbumFactList(MissionContent.GetAlbumFacts(entry.id));
        SetAlbumBackButton();
    }

    /// <summary>Places every educational fact in one vertically scrollable page without shrinking the text.</summary>
    void BuildAlbumFactList(string[] facts)
    {
        _albumFactTitle.text = Localization.Text("CURIOSIDADES", "FUN FACTS", "CURIOSITATS") + $" ({facts.Length})";
        string text = "";
        for (int i = 0; i < facts.Length; i++) text += (i == 0 ? "" : "\n\n") + (i + 1) + ". " + facts[i];
        _albumFacts.text = text;
        float textHeight = Mathf.Max(100f, _albumFacts.preferredHeight + 20f);
        _albumFacts.rectTransform.sizeDelta = new Vector2(1280f, textHeight);
        _albumScrollContent.sizeDelta = new Vector2(1360f, Mathf.Max(_albumViewport.rect.height, AlbumFactsTop + textHeight + 30f));
        _albumScrollMax = Mathf.Max(0f, _albumScrollContent.rect.height - _albumViewport.rect.height);
        SetAlbumScroll(0f);
    }

    /// <summary>Scrolls the detail page and updates the proportional position of its scrollbar.</summary>
    void SetAlbumScroll(float offset)
    {
        _albumScrollOffset = Mathf.Clamp(offset, 0f, _albumScrollMax);
        _albumScrollContent.anchoredPosition = new Vector2(0f, _albumScrollOffset);
        float handleHeight = Mathf.Max(45f, 550f * _albumViewport.rect.height / _albumScrollContent.rect.height);
        float fraction = _albumScrollMax > 0f ? _albumScrollOffset / _albumScrollMax : 0f;
        _albumScrollHandle.sizeDelta = new Vector2(7f, handleHeight);
        _albumScrollHandle.anchoredPosition = new Vector2(690f, (0.5f - fraction) * (550f - handleHeight));
    }

    /// <summary>Applies the current yaw and pitch exclusively to the enlarged body portrait.</summary>
    void ApplyAlbumRotation()
    {
        if (_albumPortraitMaterial == null) return;
        _albumPortraitMaterial.SetFloat("_PreviewYaw", _albumYaw * Mathf.Deg2Rad);
        _albumPortraitMaterial.SetFloat("_PreviewPitch", _albumPitch * Mathf.Deg2Rad);
    }

    /// <summary>Uses the shared menu button style for returning from either album view.</summary>
    void SetAlbumBackButton()
    {
        SetButton(_albumBack, Localization.Text("VOLVER", "BACK", "TORNAR"), new Vector2(0f, -357f), Cyan,
            ReturnFromAlbum, fontSize: 36);
    }

    /// <summary>Returns from a body detail to its category, or from the album to the main menu.</summary>
    void ReturnFromAlbum()
    {
        _albumGesture = AlbumGesture.None;
        _albumGridPress = false;
        if (_albumSelected != null) RefreshAlbumGrid();
        else ShowMainMenu(_albumOnPlay);
    }

    /// <summary>Handles album navigation, automatically rotates the detail portrait and allows manual rotation or scrolling.</summary>
    void UpdateAlbum(Vector2 pointer, bool click, bool held)
    {
        if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            ReturnFromAlbum();
            return;
        }
        if (_albumSelected != null)
        {
            bool handlingGesture = HandleAlbumDetailGesture(pointer, click, held);
            if (_albumGesture != AlbumGesture.Rotate)
            {
                _albumYaw = Mathf.Repeat(_albumYaw + AlbumRotationDegreesPerSecond * Time.unscaledDeltaTime, 360f);
                ApplyAlbumRotation();
            }
            if (handlingGesture) return;
        }
        if (_albumSelected == null && HandleAlbumGridGesture(pointer, click, held)) return;
        if (!click) return;
        if (Hover(_albumBack, pointer))
        {
            _albumBack.onClick?.Invoke();
            return;
        }
        if (_albumSelected != null) return;
        foreach (AlbumAction tab in _albumTabs)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(tab.background.rectTransform, pointer)) continue;
            tab.action();
            return;
        }
    }

    /// <summary>Scrolls the collection continuously and updates the scrollbar without changing the selected category.</summary>
    void SetAlbumGridScroll(float offset)
    {
        _albumGridOffset = Mathf.Clamp(offset, 0f, _albumGridMax);
        _albumGridContent.anchoredPosition = new Vector2(0f, _albumGridOffset);
        float handleHeight = Mathf.Max(45f, 470f * _albumGridViewport.rect.height / _albumGridContent.rect.height);
        float fraction = _albumGridMax > 0f ? _albumGridOffset / _albumGridMax : 0f;
        _albumGridScrollHandle.sizeDelta = new Vector2(7f, handleHeight);
        _albumGridScrollHandle.anchoredPosition = new Vector2(690f, (0.5f - fraction) * (470f - handleHeight));
    }

    /// <summary>Distinguishes a tap on a body from a drag, opening a discovered body only after a short tap is released.</summary>
    bool HandleAlbumGridGesture(Vector2 pointer, bool click, bool held)
    {
        bool insideGrid = RectTransformUtility.RectangleContainsScreenPoint(_albumGridViewport, pointer);
        float dragThreshold = Mathf.Max(6f, Screen.height * 0.012f);
        if (click && insideGrid)
        {
            _albumGridPress = true;
            _albumGridDragged = false;
            _albumGridStart = _albumGridLast = pointer;
            _albumPressedSlot = null;
            foreach (AlbumSlot slot in _albumSlots)
            {
                if (slot.entry == null || !slot.background.gameObject.activeInHierarchy ||
                    !RectTransformUtility.RectangleContainsScreenPoint(slot.background.rectTransform, pointer)) continue;
                _albumPressedSlot = slot;
                break;
            }
            if (held) return true;
        }
        if (_albumGridPress)
        {
            if ((pointer - _albumGridStart).sqrMagnitude > dragThreshold * dragThreshold) _albumGridDragged = true;
            if (held)
            {
                if (_albumGridDragged)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_albumRoot, _albumGridLast, null, out Vector2 previous);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_albumRoot, pointer, null, out Vector2 current);
                    SetAlbumGridScroll(_albumGridOffset + current.y - previous.y);
                }
                _albumGridLast = pointer;
                return true;
            }
            _albumGridPress = false;
            AlbumSlot pressedSlot = _albumPressedSlot;
            _albumPressedSlot = null;
            if (!_albumGridDragged && insideGrid && pressedSlot != null && pressedSlot.entry != null &&
                RectTransformUtility.RectangleContainsScreenPoint(pressedSlot.background.rectTransform, pointer) &&
                CelestialAlbum.IsDiscovered(pressedSlot.entry.id)) ShowAlbumDetail(pressedSlot.entry);
            return true;
        }
        if (insideGrid && UnityEngine.InputSystem.Mouse.current != null)
        {
            float wheel = UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) SetAlbumGridScroll(_albumGridOffset - wheel * 0.65f);
        }
        return false;
    }

    /// <summary>Captures a drag according to its origin, keeping rotation and page scrolling independent.</summary>
    bool HandleAlbumDetailGesture(Vector2 pointer, bool click, bool held)
    {
        bool insidePage = RectTransformUtility.RectangleContainsScreenPoint(_albumViewport, pointer);
        if (click)
        {
            bool insidePortrait = insidePage && _albumPortrait.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(_albumPortrait.rectTransform, pointer);
            _albumGesture = insidePortrait ? AlbumGesture.Rotate : insidePage ? AlbumGesture.Scroll : AlbumGesture.None;
            _albumDragLast = pointer;
        }
        if (!held) _albumGesture = AlbumGesture.None;
        if (_albumGesture != AlbumGesture.None && held && !click)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_albumRoot, _albumDragLast, null, out Vector2 previous);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_albumRoot, pointer, null, out Vector2 current);
            Vector2 delta = current - previous;
            if (_albumGesture == AlbumGesture.Rotate)
            {
                _albumYaw = Mathf.Repeat(_albumYaw - delta.x * 0.9f, 360f);
                _albumPitch = Mathf.Clamp(_albumPitch + delta.y * 0.6f, -85f, 85f);
                ApplyAlbumRotation();
            }
            else SetAlbumScroll(_albumScrollOffset + delta.y);
            _albumDragLast = pointer;
        }
        if (insidePage && UnityEngine.InputSystem.Mouse.current != null)
        {
            float wheel = UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) SetAlbumScroll(_albumScrollOffset - wheel * 0.65f);
        }
        return _albumGesture != AlbumGesture.None;
    }

    /// <summary>Releases the runtime materials used to draw body previews when the mission panel is destroyed.</summary>
    void OnDestroy()
    {
        if (_albumPreviewMaterial != null) Destroy(_albumPreviewMaterial);
        if (_albumRingMaterial != null) Destroy(_albumRingMaterial);
        if (_albumPortraitMaterial != null) Destroy(_albumPortraitMaterial);
        if (_homePlanetMaterial != null) Destroy(_homePlanetMaterial);
        if (_homeSunMaterial != null) Destroy(_homeSunMaterial);
    }
}

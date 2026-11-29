using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The pause menu's Settings page: master/music/SFX volume, fullscreen and the
/// screen-shake toggle. Rows are built at runtime from GameSettings, so only
/// the page shell (title, content root, Back) is authored.
///
/// Focus starts on Master Volume and moves down through the audio rows, the two
/// toggles and Back. Left/right changes a slider; Submit flips a toggle. The
/// page closes with Back or the pause action and hands focus back to the pause
/// menu's Settings button.
///
/// Wiring (Tools > Soledar > Apply HUD Design):
///   - Lives on "PausePanel/SettingsPanel" (full-screen ink overlay, inactive).
///   - contentRoot: "SettingsContent" (VerticalLayoutGroup container).
///   - backButton:  "SettingsBackButton".
/// </summary>
[DisallowMultipleComponent]
public class SettingsPanel : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private Button backButton;

    /// <summary>Raised after the page closes, so the pause menu can restore focus.</summary>
    public event Action Closed;

    public bool IsOpen { get; private set; }

    private Selectable firstControl;
    private Selectable lastControl;

    void Awake()
    {
        if (backButton != null)
            backButton.onClick.AddListener(Close);
    }

    /// <summary>Shows the page and rebuilds the rows from GameSettings.</summary>
    public void Open()
    {
        gameObject.SetActive(true);
        Rebuild();
        IsOpen = true;

        Selectable target = firstControl != null ? firstControl : backButton;
        if (EventSystem.current != null && target != null)
            EventSystem.current.SetSelectedGameObject(target.gameObject);
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        gameObject.SetActive(false);

        if (Closed != null) Closed();
    }

    private void Rebuild()
    {
        if (contentRoot == null)
        {
            Debug.LogError("[SettingsPanel] contentRoot is not wired - the page cannot be shown.", this);
            return;
        }

        ClearChildren();

        List<Selectable> controls = new List<Selectable>(5);

        CreateSection("AUDIO");
        controls.Add(CreateVolumeRow("Master Volume", GameSettings.MasterVolume,
            GameSettings.SetMasterVolume));
        controls.Add(CreateVolumeRow("Music Volume", GameSettings.MusicVolume,
            GameSettings.SetMusicVolume));
        controls.Add(CreateVolumeRow("SFX Volume", GameSettings.SfxVolume,
            GameSettings.SetSfxVolume));

        CreateSection("DISPLAY & FEEDBACK");
        controls.Add(CreateToggleRow("Fullscreen", GameSettings.Fullscreen,
            GameSettings.SetFullscreen));
        controls.Add(CreateToggleRow("Screen Shake", GameSettings.ScreenShakeEnabled,
            GameSettings.SetScreenShake));

        CreateNote("Changes are saved immediately.");

        firstControl = controls.Count > 0 ? controls[0] : backButton;
        lastControl = controls.Count > 0 ? controls[controls.Count - 1] : backButton;

        for (int i = 0; i < controls.Count; i++)
        {
            Selectable up = i > 0 ? controls[i - 1] : null;
            Selectable down = i < controls.Count - 1 ? controls[i + 1] : backButton;
            SetVerticalNavigation(controls[i], up, down);
        }

        SetVerticalNavigation(backButton, lastControl, null);
    }

    private void CreateSection(string title)
    {
        RectTransform row = CreateRow(title, 34f);

        Text label = CreateText(row, "Label", title, SoledarUITheme.LabelSize,
            SoledarUITheme.Muted, TextAnchor.MiddleLeft);
        label.fontStyle = FontStyle.Bold;
        Stretch(label.rectTransform, 16f, 0f, 16f, 0f);

        GameObject divider = CreateImage("Divider", row,
            SoledarUITheme.WithAlpha(SoledarUITheme.Rule, 0.8f), false);
        RectTransform dividerRect = (RectTransform)divider.transform;
        dividerRect.anchorMin = new Vector2(0f, 0f);
        dividerRect.anchorMax = new Vector2(1f, 0f);
        dividerRect.pivot = new Vector2(0.5f, 0f);
        dividerRect.offsetMin = new Vector2(16f, 0f);
        dividerRect.offsetMax = new Vector2(-16f, 1f);
    }

    private Selectable CreateVolumeRow(string label, float volume,
        Action<float> onChanged)
    {
        RectTransform row = CreateRow(label, 64f);

        Text name = CreateText(row, "Label", label, SoledarUITheme.LabelSize,
            SoledarUITheme.Ivory, TextAnchor.MiddleLeft);
        Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(16f, 0f), new Vector2(300f, 30f), new Vector2(0f, 0.5f));

        Text value = CreateText(row, "Value", string.Empty, SoledarUITheme.LabelSize,
            SoledarUITheme.Gold, TextAnchor.MiddleRight);
        Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-16f, 0f), new Vector2(80f, 30f), new Vector2(1f, 0.5f));

        Slider slider = CreateSlider(row);
        RectTransform sliderRect = (RectTransform)slider.transform;
        sliderRect.anchorMin = new Vector2(0f, 0.5f);
        sliderRect.anchorMax = new Vector2(1f, 0.5f);
        sliderRect.offsetMin = new Vector2(320f, -14f);
        sliderRect.offsetMax = new Vector2(-104f, 14f);

        // 20 steps = 5% each; coarse enough for a controller, fine for a mouse.
        int steps = Mathf.RoundToInt(Mathf.Clamp01(volume) * 20f);
        value.text = steps * 5 + "%";
        slider.SetValueWithoutNotify(steps);
        slider.onValueChanged.AddListener(raw =>
        {
            int current = Mathf.RoundToInt(raw);
            value.text = current * 5 + "%";
            onChanged(current / 20f);
        });

        return slider;
    }

    private Selectable CreateToggleRow(string label, bool initial, Action<bool> onChanged)
    {
        RectTransform row = CreateRow(label, 56f);

        Text name = CreateText(row, "Label", label, SoledarUITheme.LabelSize,
            SoledarUITheme.Ivory, TextAnchor.MiddleLeft);
        Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(16f, 0f), new Vector2(300f, 30f), new Vector2(0f, 0.5f));

        Button button = CreateToggleButton(row, out Text value);
        Place((RectTransform)button.transform, new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(220f, 44f),
            new Vector2(1f, 0.5f));

        bool enabled = initial;
        value.text = enabled ? "On" : "Off";
        value.color = enabled ? SoledarUITheme.Gold : SoledarUITheme.Muted;

        button.onClick.AddListener(() =>
        {
            enabled = !enabled;
            value.text = enabled ? "On" : "Off";
            value.color = enabled ? SoledarUITheme.Gold : SoledarUITheme.Muted;
            onChanged(enabled);
        });

        return button;
    }

    private Slider CreateSlider(Transform parent)
    {
        GameObject root = new GameObject("Slider", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(Slider));
        root.transform.SetParent(parent, false);

        // Transparent hit area so a click anywhere on the row reaches the Slider.
        Image hit = root.GetComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        hit.raycastTarget = true;

        GameObject track = CreateImage("Track", root.transform,
            SoledarUITheme.WithAlpha(SoledarUITheme.Rule, 0.9f), false);
        RectTransform trackRect = (RectTransform)track.transform;
        trackRect.anchorMin = new Vector2(0f, 0.5f);
        trackRect.anchorMax = new Vector2(1f, 0.5f);
        trackRect.offsetMin = new Vector2(0f, -2f);
        trackRect.offsetMax = new Vector2(0f, 2f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        RectTransform fillAreaRect = (RectTransform)fillArea.transform;
        fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
        fillAreaRect.offsetMin = new Vector2(0f, -2f);
        fillAreaRect.offsetMax = new Vector2(0f, 2f);

        GameObject fill = CreateImage("Fill", fillArea.transform, SoledarUITheme.Gold, false);
        RectTransform fillRect = (RectTransform)fill.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        RectTransform handleAreaRect = (RectTransform)handleArea.transform;
        handleAreaRect.anchorMin = new Vector2(0f, 0.5f);
        handleAreaRect.anchorMax = new Vector2(1f, 0.5f);
        handleAreaRect.offsetMin = new Vector2(9f, -9f);
        handleAreaRect.offsetMax = new Vector2(-9f, 9f);

        GameObject handle = CreateImage("Handle", handleArea.transform, Color.white, true);
        RectTransform handleRect = (RectTransform)handle.transform;
        handleRect.sizeDelta = new Vector2(18f, 18f);

        Outline handleOutline = handle.AddComponent<Outline>();
        handleOutline.effectColor = SoledarUITheme.Ink;
        handleOutline.effectDistance = new Vector2(1f, -1f);
        handleOutline.useGraphicAlpha = true;

        Image handleImage = handle.GetComponent<Image>();
        Slider slider = root.GetComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 20f;
        slider.wholeNumbers = true;
        slider.transition = Selectable.Transition.ColorTint;

        // ColorTint multiplies the white handle by these states.
        ColorBlock colors = slider.colors;
        colors.normalColor = SoledarUITheme.Ivory;
        colors.highlightedColor = SoledarUITheme.Gold;
        colors.selectedColor = SoledarUITheme.Gold;
        colors.pressedColor = SoledarUITheme.Gold;
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        colors.fadeDuration = 0.08f;
        slider.colors = colors;

        return slider;
    }

    private Button CreateToggleButton(Transform parent, out Text label)
    {
        GameObject root = new GameObject("Toggle", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(Button));
        root.transform.SetParent(parent, false);

        Image background = root.GetComponent<Image>();
        background.color = SoledarUITheme.PanelRaised;
        background.raycastTarget = true;

        Outline outline = root.AddComponent<Outline>();
        outline.effectColor = SoledarUITheme.Rule;
        outline.effectDistance = new Vector2(1f, -1f);
        outline.useGraphicAlpha = true;

        label = CreateText(root.transform, "Label", string.Empty,
            SoledarUITheme.LabelSize, SoledarUITheme.Gold, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform, 8f, 0f, 8f, 0f);

        Button button = root.GetComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.35f, 1.25f, 1.08f, 1f);
        colors.selectedColor = new Color(1.35f, 1.25f, 1.08f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        return button;
    }

    private void CreateNote(string content)
    {
        RectTransform row = CreateRow("Note", 30f);
        Text note = CreateText(row, "Label", content, SoledarUITheme.SmallSize,
            SoledarUITheme.Dim, TextAnchor.MiddleCenter);
        Stretch(note.rectTransform, 16f, 0f, 16f, 0f);
    }

    private RectTransform CreateRow(string name, float height)
    {
        GameObject row = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
        row.transform.SetParent(contentRoot, false);

        LayoutElement layout = row.GetComponent<LayoutElement>();
        layout.preferredHeight = height;
        layout.flexibleHeight = 0f;
        return (RectTransform)row.transform;
    }

    private void ClearChildren()
    {
        // Destroy is deferred to the end of the frame, so detach first: reopening
        // the page twice in one frame must not draw the old rows underneath.
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = contentRoot.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }

    private static void SetVerticalNavigation(Selectable selectable, Selectable up,
        Selectable down)
    {
        if (selectable == null) return;

        Navigation navigation = selectable.navigation;
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = up;
        navigation.selectOnDown = down;
        navigation.selectOnLeft = null;
        navigation.selectOnRight = null;
        selectable.navigation = navigation;
    }

    private static GameObject CreateImage(string name, Transform parent, Color color,
        bool raycast)
    {
        GameObject go = new GameObject(name, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return go;
    }

    private static Text CreateText(Transform parent, string name, string content, int size,
        Color color, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);

        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = size;
        text.fontStyle = FontStyle.Normal;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size, Vector2 pivot)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, float left, float bottom,
        float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }
}

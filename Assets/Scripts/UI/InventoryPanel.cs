using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The pause menu's inventory page. It lists owned relics and lets the player
/// commit three notches to them; changing the loadout immediately refreshes
/// PlayerCharmEffects, so the stat readout changes while the game is paused.
///
/// Rows are generated from CharmCatalog, so adding a data asset is enough to
/// make a relic appear here. The page shell (title, notch counter, content
/// root, status line and Back) is authored by SoledarUIPolish.
/// </summary>
[DisallowMultipleComponent]
public class InventoryPanel : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private Text notchText;
    [SerializeField] private Text statusText;
    [SerializeField] private Button backButton;

    [Header("Rows")]
    [SerializeField] private float rowHeight = 64f;

    /// <summary>Raised after the page closes, so the pause menu can restore focus.</summary>
    public event Action Closed;

    public bool IsOpen { get; private set; }

    private readonly List<Button> rows = new List<Button>();

    void Awake()
    {
        if (backButton != null)
            backButton.onClick.AddListener(Close);
    }

    public void Open()
    {
        gameObject.SetActive(true);
        Rebuild(0);
        IsOpen = true;
        SetStatus("Choose relics for the road.", false);
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        gameObject.SetActive(false);

        if (Closed != null) Closed();
    }

    /// <summary>Rebuilds the owned list and optional focus index after an equip change.</summary>
    private void Rebuild(int focusIndex)
    {
        if (contentRoot == null)
        {
            Debug.LogError("[InventoryPanel] contentRoot is not wired — the inventory cannot be shown.", this);
            return;
        }

        ClearChildren();
        rows.Clear();

        SaveManager save = SaveManager.EnsureInstance();
        List<CharmDefinition> owned = CharmCatalog.GetOwned(save);
        int used = CharmCatalog.GetEquippedNotchCost(save);

        if (notchText != null)
        {
            notchText.text = $"NOTCHES  {used} / {CharmCatalog.NotchCapacity}";
            notchText.color = used >= CharmCatalog.NotchCapacity
                ? SoledarUITheme.Gold
                : SoledarUITheme.Ivory;
        }

        if (owned.Count == 0)
        {
            CreateEmptyRow();
        }
        else
        {
            for (int i = 0; i < owned.Count; i++)
                CreateCharmRow(owned[i], i, save);
        }

        // Generated rows replace the previous controls, so rebuild the explicit
        // chain rather than relying on the old navigation references.
        for (int i = 0; i < rows.Count; i++)
        {
            Selectable up = i > 0 ? rows[i - 1] : null;
            Selectable down = i < rows.Count - 1 ? rows[i + 1] : backButton;
            SetVerticalNavigation(rows[i], up, down);
        }
        SetVerticalNavigation(backButton,
            rows.Count > 0 ? rows[rows.Count - 1] : null, null);

        if (EventSystem.current == null) return;

        if (rows.Count == 0)
        {
            if (backButton != null)
                EventSystem.current.SetSelectedGameObject(backButton.gameObject);
            return;
        }

        int target = Mathf.Clamp(focusIndex, 0, rows.Count - 1);
        EventSystem.current.SetSelectedGameObject(rows[target].gameObject);
    }

    private void CreateCharmRow(CharmDefinition charm, int index, SaveManager save)
    {
        bool equipped = save.IsCharmEquipped(charm.id);

        GameObject root = new GameObject(charm.displayName, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        root.transform.SetParent(contentRoot, false);

        LayoutElement layout = root.GetComponent<LayoutElement>();
        layout.preferredHeight = rowHeight;
        layout.flexibleHeight = 0f;

        Image background = root.GetComponent<Image>();
        background.color = SoledarUITheme.PanelRaised;
        background.raycastTarget = true;

        Button button = root.GetComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.35f, 1.25f, 1.08f, 1f);
        colors.selectedColor = new Color(1.35f, 1.25f, 1.08f, 1f);
        colors.pressedColor = new Color(0.82f, 0.77f, 0.65f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(() => ToggleCharm(charm, index));

        // A gold rule appears on focus; the same treatment the pause buttons use.
        GameObject focusBar = new GameObject("FocusBar", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        focusBar.transform.SetParent(root.transform, false);
        RectTransform focusRect = (RectTransform)focusBar.transform;
        focusRect.anchorMin = new Vector2(0f, 0.5f);
        focusRect.anchorMax = new Vector2(0f, 0.5f);
        focusRect.pivot = new Vector2(0.5f, 0.5f);
        focusRect.anchoredPosition = new Vector2(6f, 0f);
        focusRect.sizeDelta = new Vector2(3f, 34f);
        Image focusImage = focusBar.GetComponent<Image>();
        focusImage.color = SoledarUITheme.Gold;
        focusImage.raycastTarget = false;

        Text name = CreateText(root.transform, "Name", charm.displayName,
            SoledarUITheme.HeadingSize, SoledarUITheme.Ivory, FontStyle.Bold, TextAnchor.MiddleLeft);
        Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -7f), new Vector2(480f, 25f), new Vector2(0f, 1f));

        Text description = CreateText(root.transform, "Description", charm.description,
            SoledarUITheme.SmallSize, SoledarUITheme.Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
        Place(description.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(18f, 7f), new Vector2(500f, 24f), new Vector2(0f, 0f));

        string notchLabel = charm.notchCost == 1 ? "1 notch" : charm.notchCost + " notches";
        Text state = CreateText(root.transform, "State", equipped ? "EQUIPPED" : notchLabel,
            SoledarUITheme.LabelSize, equipped ? SoledarUITheme.Gold : SoledarUITheme.Muted,
            equipped ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleRight);
        Place(state.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-18f, 0f), new Vector2(190f, 30f), new Vector2(1f, 0.5f));

        GameObject divider = new GameObject("Divider", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        divider.transform.SetParent(root.transform, false);
        Image line = divider.GetComponent<Image>();
        line.color = SoledarUITheme.WithAlpha(SoledarUITheme.Rule, 0.8f);
        line.raycastTarget = false;
        Place((RectTransform)divider.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
            Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0f));

        SelectableFocusVisual focus = root.AddComponent<SelectableFocusVisual>();
        focus.Configure(focusBar, name, SoledarUITheme.Ivory, SoledarUITheme.Gold);

        rows.Add(button);
    }

    private void ToggleCharm(CharmDefinition charm, int index)
    {
        SaveManager save = SaveManager.EnsureInstance();
        bool equipped = save.IsCharmEquipped(charm.id);

        if (equipped)
        {
            save.UnequipCharm(charm.id);
            SetStatus($"Removed {charm.displayName}.", false);
            Rebuild(index);
            return;
        }

        int free = CharmCatalog.GetFreeNotches(save);
        if (free < Mathf.Max(1, charm.notchCost))
        {
            SetStatus($"Not enough notches — {charm.displayName} needs {charm.notchCost}.", true);
            return;
        }

        if (save.EquipCharm(charm.id))
        {
            SetStatus($"Equipped {charm.displayName}.", false);
            Rebuild(index);
        }
        else
        {
            SetStatus($"Could not equip {charm.displayName}.", true);
        }
    }

    private void CreateEmptyRow()
    {
        GameObject root = new GameObject("Empty", typeof(RectTransform), typeof(LayoutElement));
        root.transform.SetParent(contentRoot, false);
        LayoutElement layout = root.GetComponent<LayoutElement>();
        layout.preferredHeight = 72f;
        layout.flexibleHeight = 0f;

        Text note = CreateText(root.transform, "Label",
            "No relics yet — explore the Medina and the Palace.",
            SoledarUITheme.BodySize, SoledarUITheme.Dim, FontStyle.Normal, TextAnchor.MiddleCenter);
        Stretch(note.rectTransform, 16f, 0f, 16f, 0f);
    }

    private void SetStatus(string message, bool error)
    {
        if (statusText == null) return;
        statusText.text = message;
        statusText.color = error ? SoledarUITheme.Danger : SoledarUITheme.Muted;
    }

    private void ClearChildren()
    {
        // Detach before destroying: deferred Destroy would otherwise leave old
        // rows under the layout for the rest of the frame.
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

    private static Text CreateText(Transform parent, string name, string content, int size,
        Color color, FontStyle style, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);

        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = size;
        text.fontStyle = style;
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

    private static void Stretch(RectTransform rect, float left, float bottom, float right,
        float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }
}

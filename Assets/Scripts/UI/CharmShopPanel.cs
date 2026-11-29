using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The Relic Peddler's shop page. It lists every relic the player does not own
/// yet with its authored price, spends dirhams through SaveManager and hands
/// the relic straight to the inventory (owned, not equipped).
///
/// The page is a sibling of the other pause pages, so a merchant opens it by
/// asking PauseMenu to pause and show it. That reuses the existing clock
/// freeze and focus handling — the shop needs no input-lock code of its own.
///
/// Rows are generated from CharmCatalog; the authored shell (title, balance,
/// content root, status and Back) comes from SoledarUIPolish.
/// </summary>
[DisallowMultipleComponent]
public class CharmShopPanel : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private Text balanceText;
    [SerializeField] private Text statusText;
    [SerializeField] private Button backButton;

    [Header("Rows")]
    [SerializeField] private float rowHeight = 64f;

    /// <summary>Raised after the page closes, so the pause menu can resume play.</summary>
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
        SetStatus("The peddler unwraps the good pieces.", false);
    }

    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        gameObject.SetActive(false);

        if (Closed != null) Closed();
    }

    private void Rebuild(int focusIndex)
    {
        if (contentRoot == null)
        {
            Debug.LogError("[CharmShopPanel] contentRoot is not wired — the shop cannot be shown.", this);
            return;
        }

        ClearChildren();
        rows.Clear();

        SaveManager save = SaveManager.EnsureInstance();
        int balance = save != null ? save.AncientDirhams : 0;

        if (balanceText != null)
            balanceText.text = $"DIRHAMS  {balance}";

        List<CharmDefinition> stock = new List<CharmDefinition>();
        foreach (CharmDefinition charm in CharmCatalog.All)
        {
            if (charm != null && !CharmCatalog.IsOwned(save, charm) && charm.price > 0)
                stock.Add(charm);
        }

        if (stock.Count == 0)
            CreateEmptyRow();
        else
            for (int i = 0; i < stock.Count; i++)
                CreateStockRow(stock[i], i, save, balance);

        for (int i = 0; i < rows.Count; i++)
        {
            Selectable up = i > 0 ? rows[i - 1] : null;
            Selectable down = i < rows.Count - 1 ? rows[i + 1] : backButton;
            SetVerticalNavigation(rows[i], up, down);
        }
        SetVerticalNavigation(backButton, rows.Count > 0 ? rows[rows.Count - 1] : null, null);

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

    private void CreateStockRow(CharmDefinition charm, int index, SaveManager save, int balance)
    {
        bool affordable = balance >= charm.price;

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
        button.onClick.AddListener(() => Buy(charm, index));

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
            new Vector2(18f, -7f), new Vector2(460f, 25f), new Vector2(0f, 1f));

        string notchLabel = charm.notchCost == 1 ? "1 notch" : charm.notchCost + " notches";
        Text description = CreateText(root.transform, "Description",
            charm.description + "   ·   " + notchLabel,
            SoledarUITheme.SmallSize, SoledarUITheme.Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
        Place(description.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(18f, 7f), new Vector2(560f, 24f), new Vector2(0f, 0f));

        Text price = CreateText(root.transform, "Price",
            affordable ? charm.price + " dirhams" : charm.price + " dirhams  (short)",
            SoledarUITheme.LabelSize, affordable ? SoledarUITheme.Gold : SoledarUITheme.Dim,
            affordable ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleRight);
        Place(price.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-18f, 0f), new Vector2(230f, 30f), new Vector2(1f, 0.5f));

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

    private void Buy(CharmDefinition charm, int index)
    {
        SaveManager save = SaveManager.EnsureInstance();
        if (save == null || charm == null) return;

        if (CharmCatalog.IsOwned(save, charm))
        {
            Rebuild(index);
            return;
        }

        if (save.AncientDirhams < charm.price)
        {
            SetStatus($"Not enough dirhams — {charm.displayName} costs {charm.price}.", true);
            return;
        }

        if (!save.TrySpendDirhams(charm.price, charm.displayName))
        {
            SetStatus($"The peddler will not part with {charm.displayName}.", true);
            return;
        }

        // MarkCharmOwned also raises CharmLoadoutChanged, so an inventory page
        // opened later sees the new relic without a scene reload.
        save.MarkCharmOwned(charm.id);
        Debug.Log($"[CharmShop] Bought '{charm.displayName}' for {charm.price} dirhams " +
                  $"(balance {save.AncientDirhams}).", this);

        SetStatus($"Bought {charm.displayName} — equip it from Inventory.", false);
        Rebuild(Mathf.Max(0, index - 1));
    }

    private void CreateEmptyRow()
    {
        GameObject root = new GameObject("Empty", typeof(RectTransform), typeof(LayoutElement));
        root.transform.SetParent(contentRoot, false);
        LayoutElement layout = root.GetComponent<LayoutElement>();
        layout.preferredHeight = 72f;
        layout.flexibleHeight = 0f;

        Text note = CreateText(root.transform, "Label",
            "Nothing left to sell — the peddler's table is bare.",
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
        // Detach before destroying: deferred Destroy would otherwise leave the
        // previous rows under the layout for the rest of the frame.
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

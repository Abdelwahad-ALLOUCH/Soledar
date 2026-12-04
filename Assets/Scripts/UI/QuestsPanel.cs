using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The pause menu's quest log. Rows are generated from QuestCatalog and their
/// state is derived from the existing save, so the page is a readable view of
/// the run's progress rather than a second quest state machine.
///
/// The page is informational: Back is the only focus stop. The authored shell
/// (title, summary, content root, empty note and Back) comes from
/// SoledarUIPolish.
/// </summary>
[DisallowMultipleComponent]
public class QuestsPanel : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private Text summaryText;
    [SerializeField] private Text emptyText;
    [SerializeField] private Button backButton;

    [Header("Rows")]
    [SerializeField] private float rowHeight = 82f;

    /// <summary>Raised after the page closes, so the pause menu can restore focus.</summary>
    public event Action Closed;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        if (backButton != null)
            backButton.onClick.AddListener(Close);

        if (emptyText != null)
            emptyText.gameObject.SetActive(false);
    }

    public void Open()
    {
        gameObject.SetActive(true);
        Rebuild();
        IsOpen = true;

        if (EventSystem.current != null && backButton != null)
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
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
            Debug.LogError("[QuestsPanel] contentRoot is not wired — the quest log cannot be shown.", this);
            return;
        }

        ClearChildren();

        SaveManager save = SaveManager.EnsureInstance();
        List<QuestStatus> quests = QuestLog.GetVisible(save);

        int completed = 0;
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i].Completed) completed++;
        }
        int active = quests.Count - completed;

        if (summaryText != null)
        {
            if (quests.Count == 0)
            {
                summaryText.text = "NO QUESTS CHARTED";
                summaryText.color = SoledarUITheme.Muted;
            }
            else if (active == 0)
            {
                summaryText.text = "ALL QUESTS COMPLETE";
                summaryText.color = SoledarUITheme.Gold;
            }
            else
            {
                summaryText.text = $"{active} ACTIVE   ·   {completed} COMPLETE";
                summaryText.color = SoledarUITheme.Ivory;
            }
        }

        if (emptyText != null)
            emptyText.gameObject.SetActive(quests.Count == 0);

        for (int i = 0; i < quests.Count; i++)
            CreateRow(quests[i]);
    }

    private void CreateRow(QuestStatus status)
    {
        QuestDefinition quest = status.Definition;

        GameObject root = new GameObject(quest.title, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        root.transform.SetParent(contentRoot, false);

        LayoutElement layout = root.GetComponent<LayoutElement>();
        layout.preferredHeight = rowHeight;
        layout.flexibleHeight = 0f;

        Image background = root.GetComponent<Image>();
        background.color = SoledarUITheme.PanelRaised;
        background.raycastTarget = false;

        Text title = CreateText(root.transform, "Title", quest.title,
            SoledarUITheme.HeadingSize, SoledarUITheme.Ivory, FontStyle.Bold, TextAnchor.MiddleLeft);
        Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -5f), new Vector2(520f, 28f), new Vector2(0f, 1f));

        Text state = CreateText(root.transform, "State", status.Completed ? "COMPLETE" : "ACTIVE",
            SoledarUITheme.LabelSize, status.Completed ? SoledarUITheme.Gold : SoledarUITheme.Muted,
            status.Completed ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleRight);
        Place(state.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-18f, -5f), new Vector2(190f, 28f), new Vector2(1f, 1f));

        Text objective = CreateText(root.transform, "Objective", quest.objective,
            SoledarUITheme.SmallSize, SoledarUITheme.Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
        Place(objective.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -33f), new Vector2(650f, 22f), new Vector2(0f, 1f));

        Text reward = CreateText(root.transform, "Reward", quest.reward,
            SoledarUITheme.SmallSize,
            status.Completed ? SoledarUITheme.Gold : SoledarUITheme.Dim,
            status.Completed ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleLeft);
        Place(reward.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -55f), new Vector2(560f, 22f), new Vector2(0f, 1f));

        if (!string.IsNullOrEmpty(status.Progress))
        {
            Text progress = CreateText(root.transform, "Progress", status.Progress,
                SoledarUITheme.SmallSize, SoledarUITheme.Gold, FontStyle.Bold, TextAnchor.MiddleRight);
            Place(progress.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-18f, -55f), new Vector2(220f, 22f), new Vector2(1f, 1f));
        }

        GameObject divider = new GameObject("Divider", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        divider.transform.SetParent(root.transform, false);
        Image line = divider.GetComponent<Image>();
        line.color = SoledarUITheme.WithAlpha(SoledarUITheme.Rule, 0.8f);
        line.raycastTarget = false;
        Place((RectTransform)divider.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
            Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0f));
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
}

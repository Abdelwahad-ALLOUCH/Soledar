using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The pause menu's Map page: the current region's discovered rooms drawn as
/// plates, an ivory seat bar for each charted Forgotten Bench, a small gold
/// square for each charted NPC and a gold diamond for the player's position.
/// Rooms that have not been discovered are not drawn at all; the footer count
/// communicates how much of the region is still uncharted.
///
/// Layout and page shell are authored by
/// 'Tools > Soledar > Apply HUD Design (active scene)'; rooms, landmarks and the
/// markers are generated at runtime from RoomCatalog + SaveManager, so a new
/// room or landmark needs no scene work. Focus rests on Back (the pause actions
/// are covered by this page).
/// </summary>
[DisallowMultipleComponent]
public class MapPanel : MonoBehaviour
{
    [Header("Wiring")]
    [SerializeField] private RectTransform mapArea;
    [SerializeField] private Text regionText;
    [SerializeField] private Text footerText;
    [SerializeField] private Button backButton;

    /// <summary>Raised after the page closes, so the pause menu can restore focus.</summary>
    public event Action Closed;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        if (backButton != null)
            backButton.onClick.AddListener(Close);
    }

    /// <summary>Shows the page and rebuilds the chart from the current save.</summary>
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
        if (mapArea == null)
        {
            Debug.LogError("[MapPanel] mapArea is not wired — the map cannot be shown.", this);
            return;
        }

        ClearChildren();

        RoomCatalog.Region region =
            RoomCatalog.GetRegion(SceneManager.GetActiveScene().name);

        if (region == null)
        {
            if (regionText != null) regionText.text = "No chart for this region.";
            if (footerText != null) footerText.text = string.Empty;
            return;
        }

        SaveManager save = SaveManager.EnsureInstance();
        Rect worldBounds = RoomCatalog.GetBounds(region);

        // Fit the whole region inside the map area, preserving world aspect.
        Vector2 area = mapArea.rect.size;
        float scale = Mathf.Min(area.x / worldBounds.width, area.y / worldBounds.height);
        float padX = (area.x - worldBounds.width * scale) * 0.5f;
        float padY = (area.y - worldBounds.height * scale) * 0.5f;

        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        Vector2? playerPosition = player != null
            ? (Vector2)player.transform.position
            : (Vector2?)null;

        RoomCatalog.Room currentRoom = playerPosition.HasValue
            ? RoomCatalog.FindRoom(region, playerPosition.Value)
            : null;

        int discovered = 0;
        for (int i = 0; i < region.Rooms.Length; i++)
        {
            RoomCatalog.Room room = region.Rooms[i];
            if (!save.IsRoomDiscovered(room.Id)) continue;

            discovered++;
            CreateRoomCell(room, room == currentRoom, worldBounds, scale, padX, padY);
        }

        if (region.Landmarks != null)
        {
            for (int i = 0; i < region.Landmarks.Length; i++)
            {
                RoomCatalog.Landmark landmark = region.Landmarks[i];
                if (!save.IsRoomDiscovered(landmark.RoomId)) continue;

                CreateLandmarkMarker(landmark, worldBounds, scale, padX, padY);
            }
        }

        if (playerPosition.HasValue)
        {
            CreatePlayerMarker(playerPosition.Value, worldBounds, scale, padX, padY, area);
        }

        if (regionText != null)
            regionText.text = region.DisplayName;

        if (footerText != null)
            footerText.text = BuildFooter(currentRoom, discovered, region.Rooms.Length);
    }

    private static string BuildFooter(RoomCatalog.Room currentRoom, int discovered, int total)
    {
        string progress = discovered >= total
            ? "every chamber charted"
            : $"{discovered} of {total} chambers charted";

        return currentRoom != null
            ? $"{currentRoom.Name} — {progress}"
            : progress;
    }

    private void ClearChildren()
    {
        // Destroy is deferred to the end of the frame, so detach first: reopening
        // the page twice in one frame must not draw the old chart underneath.
        for (int i = mapArea.childCount - 1; i >= 0; i--)
        {
            Transform child = mapArea.GetChild(i);
            child.SetParent(null, false);
            Destroy(child.gameObject);
        }
    }

    private void CreateRoomCell(RoomCatalog.Room room, bool isCurrent, Rect worldBounds,
        float scale, float padX, float padY)
    {
        float left = (room.Bounds.xMin - worldBounds.xMin) * scale + padX;
        float top = (worldBounds.yMax - room.Bounds.yMax) * scale + padY;
        float width = room.Bounds.width * scale;
        float height = room.Bounds.height * scale;

        GameObject cell = new GameObject(room.Id, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        cell.transform.SetParent(mapArea, false);

        RectTransform rect = (RectTransform)cell.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);

        Image fill = cell.GetComponent<Image>();
        fill.color = isCurrent
            ? SoledarUITheme.WithAlpha(SoledarUITheme.Gold, 0.16f)
            : SoledarUITheme.PanelRaised;
        fill.raycastTarget = false;

        Outline edge = cell.AddComponent<Outline>();
        edge.effectColor = isCurrent ? SoledarUITheme.Gold : SoledarUITheme.Rule;
        edge.effectDistance = new Vector2(1f, -1f);
        edge.useGraphicAlpha = true;

        // Narrow cells in a future region may not fit a label; leave them blank.
        if (width < 56f || height < 30f) return;

        Text label = CreateText(cell.transform, "Name", room.Name,
            SoledarUITheme.SmallSize,
            isCurrent ? SoledarUITheme.Gold : SoledarUITheme.Muted,
            TextAnchor.MiddleCenter);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(6f, 4f);
        labelRect.offsetMax = new Vector2(-6f, -4f);
    }

    private void CreateLandmarkMarker(RoomCatalog.Landmark landmark, Rect worldBounds, float scale,
        float padX, float padY)
    {
        float markerX = (landmark.Position.x - worldBounds.xMin) * scale + padX;
        float markerY = (worldBounds.yMax - landmark.Position.y) * scale + padY;

        bool isBench = landmark.Kind == RoomCatalog.LandmarkKind.Bench;

        GameObject marker = new GameObject(isBench ? "BenchMarker" : "NpcMarker",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        marker.transform.SetParent(mapArea, false);

        RectTransform rect = (RectTransform)marker.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(markerX, -markerY);
        rect.sizeDelta = isBench ? new Vector2(10f, 6f) : new Vector2(7f, 7f);

        // Benches are ivory seat bars; NPCs are small gold squares. Both keep an
        // ink outline and stay distinct from the gold player diamond drawn last.
        Image image = marker.GetComponent<Image>();
        image.color = isBench ? SoledarUITheme.Ivory : SoledarUITheme.Gold;
        image.raycastTarget = false;

        Outline edge = marker.AddComponent<Outline>();
        edge.effectColor = SoledarUITheme.Ink;
        edge.effectDistance = new Vector2(1f, -1f);
        edge.useGraphicAlpha = true;
    }

    private void CreatePlayerMarker(Vector2 position, Rect worldBounds, float scale,
        float padX, float padY, Vector2 area)
    {
        float markerX = (position.x - worldBounds.xMin) * scale + padX;
        float markerY = (worldBounds.yMax - position.y) * scale + padY;

        const float halfSize = 6f;
        markerX = Mathf.Clamp(markerX, halfSize, area.x - halfSize);
        markerY = Mathf.Clamp(markerY, halfSize, area.y - halfSize);

        GameObject marker = new GameObject("PlayerMarker", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        marker.transform.SetParent(mapArea, false);

        RectTransform rect = (RectTransform)marker.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(markerX, -markerY);
        rect.sizeDelta = new Vector2(11f, 11f);
        rect.localRotation = Quaternion.Euler(0f, 0f, 45f);

        Image image = marker.GetComponent<Image>();
        image.color = SoledarUITheme.Gold;
        image.raycastTarget = false;

        // Ink outline so the diamond reads over a gold-tinted current room.
        Outline edge = marker.AddComponent<Outline>();
        edge.effectColor = SoledarUITheme.Ink;
        edge.effectDistance = new Vector2(1f, -1f);
        edge.useGraphicAlpha = true;
    }

    /// <summary>Creates a legacy Text child (no TMP in this project).</summary>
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
}

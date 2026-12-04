using UnityEngine;

/// <summary>How a quest is recognised as complete in the existing save.</summary>
public enum QuestCompletionType
{
    /// <summary>A named door has been opened (e.g. SealedPassage).</summary>
    DoorOpen,
    /// <summary>A named boss has been defeated (e.g. gatekeeper).</summary>
    BossDefeated,
    /// <summary>A named ability has been unlocked (e.g. windOfAtlas).</summary>
    AbilityUnlocked,
    /// <summary>Every relic in CharmCatalog is owned, including base-owned relics.</summary>
    AllCharmsOwned,
    /// <summary>No automatic completion; reserved for future authored quests.</summary>
    None
}

/// <summary>
/// Authored quest text plus the save flag that marks it complete.
///
/// The quest log is a projection of existing progress rather than a second
/// state machine: a quest never writes to the save and cannot disagree with the
/// door, boss or ability it describes. New quests are data assets under
/// Assets/Resources/Quests.
/// </summary>
[CreateAssetMenu(menuName = "Soledar/Quest", fileName = "Quest")]
public class QuestDefinition : ScriptableObject
{
    [Header("Identity")]
    public string id;
    public string title;
    [TextArea(2, 4)] public string summary;
    [TextArea(2, 4)] public string objective;
    [TextArea(1, 3)] public string reward;
    public int sortOrder;

    [Header("Completion")]
    public QuestCompletionType completion = QuestCompletionType.None;
    public string targetId;

    [Header("Reveal (optional)")]
    [Tooltip("Hidden until this ability is owned. Leave empty to show immediately.")]
    public string revealAbility;
    [Tooltip("Hidden until this room is discovered. Leave empty to show immediately.")]
    public string revealRoomId;
}

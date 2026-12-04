using System.Collections.Generic;

/// <summary>One visible quest and its current derived state.</summary>
public class QuestStatus
{
    public QuestDefinition Definition;
    public bool Completed;
    public string Progress;
}

/// <summary>
/// Read-only projection of the run's existing progression flags into quest
/// states. This deliberately has no save fields: opening the Quests page can
/// never create a state that disagrees with the door, boss or ability it names.
/// </summary>
public static class QuestLog
{
    public static bool IsCompleted(QuestDefinition quest, SaveManager save)
    {
        if (quest == null || save == null) return false;

        switch (quest.completion)
        {
            case QuestCompletionType.DoorOpen:
                return !string.IsNullOrEmpty(quest.targetId) && save.IsDoorOpen(quest.targetId);
            case QuestCompletionType.BossDefeated:
                return !string.IsNullOrEmpty(quest.targetId) && save.IsBossDefeated(quest.targetId);
            case QuestCompletionType.AbilityUnlocked:
                return !string.IsNullOrEmpty(quest.targetId) && save.HasAbility(quest.targetId);
            case QuestCompletionType.AllCharmsOwned:
                int total = CharmCatalog.All.Count;
                return total > 0 && CharmCatalog.GetOwned(save).Count >= total;
            default:
                return false;
        }
    }

    /// <summary>Completed quests are always visible; active ones respect their reveal gate.</summary>
    public static bool IsRevealed(QuestDefinition quest, SaveManager save, bool completed)
    {
        if (quest == null) return false;
        if (completed) return true;

        if (!string.IsNullOrEmpty(quest.revealAbility)
            && (save == null || !save.HasAbility(quest.revealAbility)))
            return false;

        if (!string.IsNullOrEmpty(quest.revealRoomId)
            && (save == null || !save.IsRoomDiscovered(quest.revealRoomId)))
            return false;

        return true;
    }

    public static string GetProgress(QuestDefinition quest, SaveManager save)
    {
        if (quest == null || quest.completion != QuestCompletionType.AllCharmsOwned)
            return string.Empty;

        int total = CharmCatalog.All.Count;
        int owned = save != null ? CharmCatalog.GetOwned(save).Count : 0;
        return $"{owned} / {total} relics";
    }

    /// <summary>Visible quests in catalog order, with their current state.</summary>
    public static List<QuestStatus> GetVisible(SaveManager save)
    {
        List<QuestStatus> visible = new List<QuestStatus>();

        foreach (QuestDefinition quest in QuestCatalog.All)
        {
            if (quest == null) continue;

            bool completed = IsCompleted(quest, save);
            if (!IsRevealed(quest, save, completed)) continue;

            visible.Add(new QuestStatus
            {
                Definition = quest,
                Completed = completed,
                Progress = GetProgress(quest, save)
            });
        }

        return visible;
    }
}

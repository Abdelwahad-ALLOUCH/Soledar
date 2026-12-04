using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loads and orders the authored quest assets. Like CharmCatalog, it holds no
/// gameplay values of its own; the definitions live in Resources/Quests.
/// </summary>
public static class QuestCatalog
{
    private const string ResourceFolder = "Quests";

    private static List<QuestDefinition> all;
    private static Dictionary<string, QuestDefinition> byId;
    private static bool loaded;

    /// <summary>All definitions, ordered by sortOrder then title.</summary>
    public static IReadOnlyList<QuestDefinition> All
    {
        get
        {
            EnsureLoaded();
            return all;
        }
    }

    public static QuestDefinition Get(string questId)
    {
        if (string.IsNullOrEmpty(questId)) return null;
        EnsureLoaded();
        QuestDefinition found;
        return byId.TryGetValue(questId, out found) ? found : null;
    }

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        QuestDefinition[] found = Resources.LoadAll<QuestDefinition>(ResourceFolder);
        List<QuestDefinition> ordered = new List<QuestDefinition>(found.Length);
        Dictionary<string, QuestDefinition> lookup = new Dictionary<string, QuestDefinition>();

        foreach (QuestDefinition quest in found)
        {
            if (quest == null) continue;

            if (string.IsNullOrEmpty(quest.id))
            {
                Debug.LogError($"[QuestCatalog] Quest asset '{quest.name}' has no id — it cannot be tracked.", quest);
                continue;
            }

            if (lookup.ContainsKey(quest.id))
            {
                Debug.LogError($"[QuestCatalog] Duplicate quest id '{quest.id}' on '{quest.name}' — keeping the first asset.", quest);
                continue;
            }

            lookup.Add(quest.id, quest);
            ordered.Add(quest);
        }

        ordered.Sort((a, b) =>
        {
            int order = a.sortOrder.CompareTo(b.sortOrder);
            return order != 0 ? order : string.CompareOrdinal(a.title, b.title);
        });

        all = ordered;
        byId = lookup;

        if (all.Count == 0)
            Debug.LogWarning("[QuestCatalog] No QuestDefinition assets found in Resources/Quests.");
    }
}

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates the authored quest data and rebuilds the pause UI in both gameplay
/// scenes. The quest log is a projection of existing save flags, so this tool
/// adds no save schema and never changes a run's progress.
///
/// Idempotent: existing quest assets are kept so Inspector edits survive.
/// </summary>
public static class SoledarQuestSetup
{
    private const string QuestFolder = "Assets/Resources/Quests";

    [MenuItem("Tools/Soledar/Setup Quest Log")]
    public static void Setup()
    {
        EnsureFolder();

        CreateQuest("CartographersSeal", "cartographers_seal",
            "The Cartographer's Seal",
            "The Old Cartographer can chart a path through the sealed wall.",
            "Speak with the Old Cartographer in the Medina plaza.",
            "The Sealed Passage opens.",
            sortOrder: 0,
            completion: QuestCompletionType.DoorOpen,
            targetId: "SealedPassage");

        CreateQuest("WindOfAtlas", "wind_of_atlas",
            "The Wind of the Atlas",
            "The Silent Merchant sells a breath of the old sky.",
            "Buy the Wind of the Atlas from the Silent Merchant (25 dirhams).",
            "Double jump.",
            sortOrder: 1,
            completion: QuestCompletionType.AbilityUnlocked,
            targetId: "windOfAtlas");

        CreateQuest("PalaceGate", "palace_gate",
            "The Palace Gate",
            "The sealed gate beyond the Upper Medina waits for its key.",
            "Open the Palace Gate beyond the Upper Medina.",
            "The Silent Palace.",
            sortOrder: 2,
            completion: QuestCompletionType.DoorOpen,
            targetId: "PalaceGate");

        CreateQuest("Gatekeeper", "gatekeeper",
            "The Gatekeeper",
            "Something enormous guards the descent beneath the Medina.",
            "Defeat the Gatekeeper in the Sunken Medina.",
            "Descent of Ash.",
            sortOrder: 3,
            completion: QuestCompletionType.BossDefeated,
            targetId: "gatekeeper");

        CreateQuest("ShadowPassage", "shadow_passage",
            "Shadow Passage",
            "The Lantern Keeper knows a way through the palace veils.",
            "Buy Shadow Passage from the Lantern Keeper.",
            "Walk through shadow veils.",
            sortOrder: 4,
            completion: QuestCompletionType.AbilityUnlocked,
            targetId: "shadowPassage",
            revealAbility: "windOfAtlas");

        CreateQuest("RelicsOfSoledar", "relics_of_soledar",
            "Relics of Soledar",
            "Seven relics are scattered between the Medina and the Palace.",
            "Recover all seven relics.",
            "A complete relic set.",
            sortOrder: 5,
            completion: QuestCompletionType.AllCharmsOwned);

        // Rebuild the pause page and the eight-action stack in both regions.
        SoledarCharmSetup.Setup();

        AssetDatabase.SaveAssets();
        Debug.Log("[QuestSetup] Quest log setup complete.");
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        if (!AssetDatabase.IsValidFolder(QuestFolder))
            AssetDatabase.CreateFolder("Assets/Resources", "Quests");
    }

    private static void CreateQuest(string assetName, string id, string title, string summary,
        string objective, string reward, int sortOrder, QuestCompletionType completion,
        string targetId = "", string revealAbility = "", string revealRoomId = "")
    {
        string path = $"{QuestFolder}/{assetName}.asset";
        if (AssetDatabase.LoadAssetAtPath<QuestDefinition>(path) != null)
        {
            Debug.Log($"[QuestSetup] Keeping existing quest asset '{path}'.");
            return;
        }

        QuestDefinition quest = ScriptableObject.CreateInstance<QuestDefinition>();
        quest.id = id;
        quest.title = title;
        quest.summary = summary;
        quest.objective = objective;
        quest.reward = reward;
        quest.sortOrder = sortOrder;
        quest.completion = completion;
        quest.targetId = targetId;
        quest.revealAbility = revealAbility;
        quest.revealRoomId = revealRoomId;

        AssetDatabase.CreateAsset(quest, path);
        Debug.Log($"[QuestSetup] Created '{path}' ({id}).");
    }
}
#endif

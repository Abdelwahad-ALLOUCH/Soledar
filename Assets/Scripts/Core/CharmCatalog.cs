using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loads and orders the charm data assets. The catalog intentionally has no
/// hardcoded gameplay values: CharmDefinition assets own them, and this class
/// only provides lookup, ownership and notch rules.
///
/// The folder must be under a Resources directory so builds include it.
/// </summary>
public static class CharmCatalog
{
    public const int NotchCapacity = 3;

    private const string ResourceFolder = "Charms";

    private static List<CharmDefinition> all;
    private static Dictionary<string, CharmDefinition> byId;
    private static bool loaded;

    /// <summary>All definitions, ordered by sortOrder then name.</summary>
    public static IReadOnlyList<CharmDefinition> All
    {
        get
        {
            EnsureLoaded();
            return all;
        }
    }

    public static CharmDefinition Get(string charmId)
    {
        if (string.IsNullOrEmpty(charmId)) return null;
        EnsureLoaded();
        CharmDefinition found;
        return byId.TryGetValue(charmId, out found) ? found : null;
    }

    public static bool IsOwned(SaveManager save, CharmDefinition charm)
    {
        if (charm == null) return false;
        return charm.startsOwned || (save != null && save.IsCharmOwned(charm.id));
    }

    public static bool IsOwned(SaveManager save, string charmId)
    {
        return IsOwned(save, Get(charmId));
    }

    /// <summary>Owned definitions in display order; base ownership is included.</summary>
    public static List<CharmDefinition> GetOwned(SaveManager save)
    {
        List<CharmDefinition> owned = new List<CharmDefinition>();
        foreach (CharmDefinition charm in All)
        {
            if (IsOwned(save, charm))
                owned.Add(charm);
        }
        return owned;
    }

    public static int GetEquippedNotchCost(SaveManager save)
    {
        if (save == null) return 0;

        int used = 0;
        foreach (CharmDefinition charm in All)
        {
            if (charm != null && save.IsCharmEquipped(charm.id))
                used += Mathf.Max(1, charm.notchCost);
        }
        return used;
    }

    public static int GetFreeNotches(SaveManager save)
    {
        return Mathf.Max(0, NotchCapacity - GetEquippedNotchCost(save));
    }

    public static bool CanEquip(SaveManager save, CharmDefinition charm)
    {
        if (save == null || charm == null || !IsOwned(save, charm)) return false;
        if (save.IsCharmEquipped(charm.id)) return false;
        return GetFreeNotches(save) >= Mathf.Max(1, charm.notchCost);
    }

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        CharmDefinition[] found = Resources.LoadAll<CharmDefinition>(ResourceFolder);
        List<CharmDefinition> ordered = new List<CharmDefinition>(found.Length);
        Dictionary<string, CharmDefinition> lookup = new Dictionary<string, CharmDefinition>();

        foreach (CharmDefinition charm in found)
        {
            if (charm == null) continue;

            if (string.IsNullOrEmpty(charm.id))
            {
                Debug.LogError($"[CharmCatalog] Charm asset '{charm.name}' has no id — it cannot be saved or equipped.", charm);
                continue;
            }

            if (lookup.ContainsKey(charm.id))
            {
                Debug.LogError($"[CharmCatalog] Duplicate charm id '{charm.id}' on '{charm.name}' — keeping the first asset.", charm);
                continue;
            }

            lookup.Add(charm.id, charm);
            ordered.Add(charm);
        }

        ordered.Sort((a, b) =>
        {
            int order = a.sortOrder.CompareTo(b.sortOrder);
            return order != 0 ? order : string.CompareOrdinal(a.displayName, b.displayName);
        });

        all = ordered;
        byId = lookup;

        if (all.Count == 0)
            Debug.LogWarning("[CharmCatalog] No CharmDefinition assets found in Resources/Charms.");
    }
}

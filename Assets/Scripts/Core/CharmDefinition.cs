using UnityEngine;

/// <summary>
/// The effect a charm applies while it is equipped. One charm has one effect;
/// keeping the enum small makes the player readout and save data predictable.
/// </summary>
public enum CharmEffectType
{
    MaxHealth,
    MoveSpeed,
    HealingEfficiency,
    DamageReduction,
    AttackDamage,
    CurrencyGain,
    EnergyGain
}

/// <summary>
/// A data asset for one equippable relic. The seven blueprint relics live as
/// assets under Assets/Resources/Charms so design values can change without a
/// code edit; CharmCatalog loads them in a stable order.
///
/// </summary>
[CreateAssetMenu(menuName = "Soledar/Charm Definition", fileName = "New Charm")]
public class CharmDefinition : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Stable id used by saves and scene stock. Never rename an existing id.")]
    public string id;
    public string displayName;
    [TextArea(2, 4)] public string description;
    [Min(1)] public int notchCost = 1;
    [Min(0)] public int price = 20;
    [Tooltip("Lower numbers appear first in the inventory.")]
    public int sortOrder;

    [Header("Acquisition")]
    [Tooltip("Base relics are owned without a save entry.")]
    public bool startsOwned;

    [Header("Effect")]
    public CharmEffectType effect;
    [Tooltip("Effect strength: masks for health/defense/damage, a fraction for multipliers.")]
    public float magnitude;
}

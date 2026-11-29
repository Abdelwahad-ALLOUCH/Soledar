using UnityEngine;

/// <summary>
/// Applies the equipped charm loadout to the Player's existing components.
///
/// Execution order -100 is deliberate: the max-health bonus must be in place
/// before SaveApplier.Start restores the saved current health, so a save made
/// with Zellige Heart equipped loads at the correct max instead of being
/// clamped to the unmodified five masks.
///
/// The component lives on the Player prefab and refreshes whenever SaveManager
/// raises CharmLoadoutChanged (inventory equip/unequip, shop acquisition).
/// </summary>
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public class PlayerCharmEffects : MonoBehaviour
{
    /// <summary>Multiplier used by Souk Coin-aware currency pickups.</summary>
    public float CurrencyMultiplier { get; private set; } = 1f;

    /// <summary>Current number of equipped charms (read-only diagnostic).</summary>
    public int EquippedCount { get; private set; }

    private PlayerHealth health;
    private PlayerMovement movement;
    private PlayerAttack attack;
    private PlayerHealing healing;
    private PlayerEnergy energy;
    private bool subscribed;

    void Awake()
    {
        health = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerMovement>();
        attack = GetComponent<PlayerAttack>();
        healing = GetComponent<PlayerHealing>();
        energy = GetComponent<PlayerEnergy>();

        SaveManager.CharmLoadoutChanged += Refresh;
        subscribed = true;
        Refresh();
    }

    void OnDestroy()
    {
        if (subscribed)
            SaveManager.CharmLoadoutChanged -= Refresh;
        subscribed = false;
    }

    /// <summary>
    /// Recomputes every modifier from the equipped set and pushes it into the
    /// live components. Safe to call repeatedly; setters replace, not add.
    /// </summary>
    public void Refresh()
    {
        SaveManager save = SaveManager.EnsureInstance();
        if (save == null) return;

        int healthBonus = 0;
        int damageBonus = 0;
        int defense = 0;
        float speedMultiplier = 1f;
        float healCostMultiplier = 1f;
        float currencyMultiplier = 1f;
        float energyMultiplier = 1f;
        int equippedCount = 0;

        foreach (CharmDefinition charm in CharmCatalog.All)
        {
            if (charm == null || !save.IsCharmEquipped(charm.id)) continue;
            if (!CharmCatalog.IsOwned(save, charm)) continue;

            equippedCount++;
            switch (charm.effect)
            {
                case CharmEffectType.MaxHealth:
                    healthBonus += Mathf.RoundToInt(charm.magnitude);
                    break;
                case CharmEffectType.MoveSpeed:
                    speedMultiplier += charm.magnitude;
                    break;
                case CharmEffectType.HealingEfficiency:
                    healCostMultiplier *= Mathf.Clamp(1f - charm.magnitude, 0.1f, 1f);
                    break;
                case CharmEffectType.DamageReduction:
                    defense += Mathf.RoundToInt(charm.magnitude);
                    break;
                case CharmEffectType.AttackDamage:
                    damageBonus += Mathf.RoundToInt(charm.magnitude);
                    break;
                case CharmEffectType.CurrencyGain:
                    currencyMultiplier += charm.magnitude;
                    break;
                case CharmEffectType.EnergyGain:
                    energyMultiplier += charm.magnitude;
                    break;
            }
        }

        EquippedCount = equippedCount;
        CurrencyMultiplier = Mathf.Max(0.1f, currencyMultiplier);

        if (health != null)
        {
            health.SetMaxHealthBonus(healthBonus);
            health.SetDamageReduction(defense);
        }

        if (movement != null) movement.SetMoveSpeedMultiplier(speedMultiplier);
        if (attack != null) attack.SetDamageBonus(damageBonus);
        if (healing != null) healing.SetEnergyCostMultiplier(healCostMultiplier);
        if (energy != null) energy.SetEnergyGainMultiplier(energyMultiplier);

        Debug.Log($"[PlayerCharmEffects] Applied {equippedCount} charm(s): " +
                  $"+{healthBonus} max health, +{damageBonus} damage, {defense} defense, " +
                  $"speed x{speedMultiplier:0.##}, heal cost x{healCostMultiplier:0.##}, " +
                  $"currency x{currencyMultiplier:0.##}, energy x{energyMultiplier:0.##}.", this);
    }
}

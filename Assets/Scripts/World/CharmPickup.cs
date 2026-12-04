using UnityEngine;

/// <summary>
/// A relic found in the world. Walking through it records the charm in the
/// save (ownedCharms) and it never respawns; the pause Inventory page then
/// lists it for equipping.
///
/// Visual: the shared placeholder square rotated 45 degrees and tinted gold —
/// the same diamond language the currency HUD and map markers use — so relics
/// read as treasure without new art.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CharmPickup : MonoBehaviour
{
    [Header("Stock")]
    [Tooltip("CharmDefinition id from Assets/Resources/Charms (e.g. desert_wind).")]
    [SerializeField] private string charmId = "";

    [Header("Motion")]
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 2.2f;
    [SerializeField] private float spinSpeed = 45f;

    private Vector3 basePosition;
    private float phase;

    void Awake()
    {
        if (string.IsNullOrEmpty(charmId))
        {
            Debug.LogError("[CharmPickup] No charmId assigned — this relic cannot be collected.", this);
            return;
        }

        // Already owned (including base-owned relics): remove before the first
        // frame so a saved game never shows a duplicate on the floor.
        if (CharmCatalog.IsOwned(SaveManager.EnsureInstance(), charmId))
        {
            Destroy(gameObject);
            return;
        }

        basePosition = transform.position;
        phase = basePosition.x * 0.7f + basePosition.y * 0.3f;
    }

    void Update()
    {
        float t = Time.time * bobSpeed + phase;
        transform.position = basePosition + Vector3.up * (Mathf.Sin(t) * bobHeight);
        transform.rotation = Quaternion.Euler(0f, 0f, transform.eulerAngles.z + spinSpeed * Time.deltaTime);
    }

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null) return;

        SaveManager save = SaveManager.EnsureInstance();
        if (CharmCatalog.IsOwned(save, charmId))
        {
            Destroy(gameObject);
            return;
        }

        CharmDefinition charm = CharmCatalog.Get(charmId);
        if (charm == null)
        {
            Debug.LogError($"[CharmPickup] Unknown charm id '{charmId}' — nothing granted.", this);
            return;
        }

        save.MarkCharmOwned(charm.id);
        GameAudio.PlaySfx(AudioId.Pickup, 0.85f, 1.35f);
        Debug.Log($"[CharmPickup] Found relic '{charm.displayName}' ({charm.id}) — equip it in the pause Inventory.", this);
        Destroy(gameObject);
    }
}

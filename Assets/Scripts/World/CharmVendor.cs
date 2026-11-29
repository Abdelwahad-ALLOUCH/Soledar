using UnityEngine;

/// <summary>
/// A merchant who sells relics. Interacting asks the scene's PauseMenu to open
/// the shop page, which pauses the game and spends dirhams through SaveManager
/// — the same freeze the pause menu already owns, so the vendor needs no lock
/// logic of its own.
///
/// Wiring: a trigger collider on the Interactable layer (PlayerInteractor
/// finds it) plus this component. The PauseMenu is resolved on first use.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CharmVendor : MonoBehaviour, IInteractable
{
    [Tooltip("Prompt shown by the HUD while the player stands in range.")]
    [SerializeField] private string prompt = "Browse the peddler's relics";

    [Tooltip("Optional; found in the scene when left empty.")]
    [SerializeField] private PauseMenu pauseMenu;

    public bool CanInteract { get { return true; } }

    public string GetPrompt()
    {
        return prompt;
    }

    public void Interact(GameObject interactor)
    {
        if (pauseMenu == null)
            pauseMenu = FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);

        if (pauseMenu == null)
        {
            Debug.LogError("[CharmVendor] No PauseMenu in the scene — the shop cannot open.", this);
            return;
        }

        pauseMenu.OpenShop();
    }

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }
}

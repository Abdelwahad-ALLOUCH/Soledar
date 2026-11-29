#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// One-time (and safely repeatable) setup for the relic inventory:
///   - creates the seven CharmDefinition assets under Resources/Charms;
///   - adds PlayerCharmEffects to the Player prefab;
///   - reapplies the pause/HUD design so both gameplay scenes receive the
///     Inventory page and the updated button stack.
///
/// Existing charm assets are left untouched so inspector tuning is not
/// overwritten by a later run.
/// </summary>
public static class SoledarCharmSetup
{
    private const string CharmFolder = "Assets/Resources/Charms";
    private const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";
    private const string PlaceholderSpritePath = "Assets/Art/Placeholder/PlaceholderSquare.png";
    private const string GroundTilemapName = "GroundTiles";

    /// <summary>One authored relic placement: charm asset, x and the floor it should sit above.</summary>
    private struct PickupSpot
    {
        public string assetName;
        public float x;
        public float floorY;

        public PickupSpot(string assetName, float x, float floorY)
        {
            this.assetName = assetName;
            this.x = x;
            this.floorY = floorY;
        }
    }

    // Relics are exploration rewards: three in the Medina, three in the Palace.
    // x/floorY are anchors, not final heights — the placement raycasts the
    // Ground layer and hangs each relic one unit above the first surface.
    private static readonly PickupSpot[] MedinaSpots =
    {
        new PickupSpot("DesertWind", 6.0f, 3f),
        new PickupSpot("LanternsMemory", 33.0f, 5f),
        new PickupSpot("SoukCoin", 90.0f, 10f)
    };

    private static readonly PickupSpot[] PalaceSpots =
    {
        new PickupSpot("SilentBlade", 12.0f, 3f),
        new PickupSpot("AtlasStone", 41.0f, 9f),
        new PickupSpot("MoonFragment", 61.0f, 9f)
    };

    private static readonly string[] GameplayScenes =
    {
        "Assets/Scenes/SunkenMedina.unity",
        "Assets/Scenes/SilentPalace.unity"
    };

    [MenuItem("Tools/Soledar/Setup Charm Inventory")]
    public static void Setup()
    {
        EnsureFolders();
        CreateCharmAssets();
        EnsurePlayerPrefabComponent();
        ApplyHudToGameplayScenes();
        PlacePickupsInGameplayScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[CharmSetup] Charm inventory setup complete.");
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        if (!AssetDatabase.IsValidFolder(CharmFolder))
            AssetDatabase.CreateFolder("Assets/Resources", "Charms");
    }

    private static void CreateCharmAssets()
    {
        EnsureCharm("ZelligeHeart", "zellige_heart", "Zellige Heart",
            "A blue tile from the old medina. Adds two masks to your maximum health.",
            notchCost: 2, price: 30, sortOrder: 0, startsOwned: true,
            effect: CharmEffectType.MaxHealth, magnitude: 2f);

        EnsureCharm("DesertWind", "desert_wind", "Desert Wind",
            "A dry wind at your back. Move 15% faster.",
            notchCost: 1, price: 20, sortOrder: 1,
            effect: CharmEffectType.MoveSpeed, magnitude: 0.15f);

        EnsureCharm("LanternsMemory", "lanterns_memory", "Lantern's Memory",
            "The Lantern remembers a whole mask. Focus costs 25% less Echo Energy.",
            notchCost: 1, price: 20, sortOrder: 2,
            effect: CharmEffectType.HealingEfficiency, magnitude: 0.25f);

        EnsureCharm("AtlasStone", "atlas_stone", "Atlas Stone",
            "A worn stone from the Atlas road. Each hit deals one less mask.",
            notchCost: 2, price: 30, sortOrder: 3,
            effect: CharmEffectType.DamageReduction, magnitude: 1f);

        EnsureCharm("SilentBlade", "silent_blade", "Silent Blade",
            "An edge that makes no sound. Khoumya strikes deal one extra damage.",
            notchCost: 1, price: 25, sortOrder: 4,
            effect: CharmEffectType.AttackDamage, magnitude: 1f);

        EnsureCharm("SoukCoin", "souk_coin", "Souk Coin",
            "A merchant's lucky dirham. Currency pickups are worth 25% more.",
            notchCost: 1, price: 20, sortOrder: 5,
            effect: CharmEffectType.CurrencyGain, magnitude: 0.25f);

        EnsureCharm("MoonFragment", "moon_fragment", "Moon Fragment",
            "A cold splinter of moonlight. Striking enemies restores 50% more Echo Energy.",
            notchCost: 1, price: 20, sortOrder: 6,
            effect: CharmEffectType.EnergyGain, magnitude: 0.5f);
    }

    private static void EnsureCharm(string assetName, string id, string displayName,
        string description, int notchCost, int price, int sortOrder, bool startsOwned = false,
        CharmEffectType effect = CharmEffectType.MaxHealth, float magnitude = 0f)
    {
        string path = $"{CharmFolder}/{assetName}.asset";
        if (AssetDatabase.LoadAssetAtPath<CharmDefinition>(path) != null)
        {
            Debug.Log($"[CharmSetup] Keeping existing charm asset '{path}'.");
            return;
        }

        CharmDefinition charm = ScriptableObject.CreateInstance<CharmDefinition>();
        charm.id = id;
        charm.displayName = displayName;
        charm.description = description;
        charm.notchCost = notchCost;
        charm.price = price;
        charm.sortOrder = sortOrder;
        charm.startsOwned = startsOwned;
        charm.effect = effect;
        charm.magnitude = magnitude;

        AssetDatabase.CreateAsset(charm, path);
        Debug.Log($"[CharmSetup] Created '{path}' ({id}).");
    }

    private static void EnsurePlayerPrefabComponent()
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        if (contents == null)
        {
            Debug.LogError($"[CharmSetup] Could not load '{PlayerPrefabPath}'.");
            return;
        }

        try
        {
            if (contents.GetComponent<PlayerCharmEffects>() == null)
            {
                contents.AddComponent<PlayerCharmEffects>();
                PrefabUtility.SaveAsPrefabAsset(contents, PlayerPrefabPath);
                Debug.Log("[CharmSetup] Added PlayerCharmEffects to the Player prefab.");
            }
            else
            {
                Debug.Log("[CharmSetup] Player prefab already has PlayerCharmEffects.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    /// <summary>Places (or repositions) the six relic pickups in both regions.</summary>
    private static void PlacePickupsInGameplayScenes()
    {
        string previousScene = EditorSceneManager.GetActiveScene().path;

        if (EditorSceneManager.GetActiveScene().isDirty)
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        PlaceScenePickups(GameplayScenes[0], MedinaSpots);
        PlaceScenePickups(GameplayScenes[1], PalaceSpots);

        if (!string.IsNullOrEmpty(previousScene) && System.IO.File.Exists(previousScene))
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }

    [MenuItem("Tools/Soledar/Place Charm Pickups (active scene)")]
    public static void PlacePickupsInActiveScene()
    {
        string scenePath = EditorSceneManager.GetActiveScene().path;
        PickupSpot[] spots = scenePath.EndsWith("SilentPalace.unity") ? PalaceSpots : MedinaSpots;
        int placed = PlacePickups(spots);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        Debug.Log($"[CharmSetup] Placed {placed} relic pickup(s) in '{EditorSceneManager.GetActiveScene().name}'.");
    }

    private static void PlaceScenePickups(string scenePath, PickupSpot[] spots)
    {
        if (!System.IO.File.Exists(scenePath))
        {
            Debug.LogWarning($"[CharmSetup] Scene '{scenePath}' is missing — relics not placed.");
            return;
        }

        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        int placed = PlacePickups(spots);

        if (scenePath.EndsWith("SunkenMedina.unity"))
            EnsureRelicPeddler();

        Debug.Log($"[CharmSetup] Placed {placed} relic pickup(s) in '{EditorSceneManager.GetActiveScene().name}'.");

        if (EditorSceneManager.GetActiveScene().isDirty)
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    private static int PlacePickups(PickupSpot[] spots)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
        if (sprite == null)
        {
            Debug.LogWarning($"[CharmSetup] Placeholder sprite '{PlaceholderSpritePath}' is missing — relics placed invisible.");
        }

        Tilemap ground = null;
        foreach (Tilemap map in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            if (map.name == GroundTilemapName) { ground = map; break; }
        }

        if (ground == null)
        {
            Debug.LogWarning($"[CharmSetup] No '{GroundTilemapName}' tilemap in the active scene — relics not placed.");
            return 0;
        }

        int placed = 0;

        foreach (PickupSpot spot in spots)
        {
            string assetPath = $"{CharmFolder}/{spot.assetName}.asset";
            CharmDefinition charm = AssetDatabase.LoadAssetAtPath<CharmDefinition>(assetPath);
            if (charm == null)
            {
                Debug.LogWarning($"[CharmSetup] Charm asset '{assetPath}' is missing — spot skipped.");
                continue;
            }

            // Read the tilemap directly: physics queries on the composite can be
            // stale in edit mode right after a scene load, while HasTile is exact.
            int cellX = Mathf.FloorToInt(spot.x);
            int startY = Mathf.CeilToInt(spot.floorY) + 3;
            int endY = Mathf.FloorToInt(spot.floorY) - 6;
            float surfaceY = float.NaN;

            for (int y = startY; y >= endY; y--)
            {
                if (ground.HasTile(new Vector3Int(cellX, y, 0)))
                {
                    surfaceY = y + 1f;
                    break;
                }
            }

            if (float.IsNaN(surfaceY))
            {
                Debug.LogWarning($"[CharmSetup] No ground under x={spot.x} (floor ~{spot.floorY}) in " +
                                 $"'{EditorSceneManager.GetActiveScene().name}' — '{charm.displayName}' not placed.");
                continue;
            }

            string objectName = $"Charm_{charm.id}";
            GameObject go = GameObject.Find(objectName);
            if (go == null)
            {
                go = new GameObject(objectName);
                Undo.RegisterCreatedObjectUndo(go, "Create charm pickup");
            }

            go.transform.position = new Vector3(spot.x, surfaceY + 0.9f, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            go.transform.localScale = Vector3.one * 0.34f;

            SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = SoledarUITheme.Gold;
            renderer.sortingOrder = 6;

            CircleCollider2D trigger = go.GetComponent<CircleCollider2D>();
            if (trigger == null) trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;

            CharmPickup pickup = go.GetComponent<CharmPickup>();
            if (pickup == null) pickup = go.AddComponent<CharmPickup>();

            SerializedObject serialized = new SerializedObject(pickup);
            serialized.FindProperty("charmId").stringValue = charm.id;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            placed++;
        }

        return placed;
    }

    /// <summary>
    /// Places the relic merchant in the Medina plaza. A vendor is just a trigger
    /// on the Interactable layer with CharmVendor on it; the component resolves
    /// the scene's PauseMenu when the player interacts.
    /// </summary>
    private static void EnsureRelicPeddler()
    {
        const string objectName = "RelicPeddler";
        const float x = 13.5f;
        const float floorY = 3f;

        GameObject go = GameObject.Find(objectName);
        if (go == null)
        {
            go = new GameObject(objectName);
            Undo.RegisterCreatedObjectUndo(go, "Create relic peddler");
        }

        Tilemap ground = null;
        foreach (Tilemap map in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            if (map.name == GroundTilemapName) { ground = map; break; }
        }

        if (ground == null)
        {
            Debug.LogWarning("[CharmSetup] No ground tilemap — the relic peddler was not positioned.");
            return;
        }

        int cellX = Mathf.FloorToInt(x);
        float surfaceY = float.NaN;
        for (int y = Mathf.CeilToInt(floorY) + 3; y >= Mathf.FloorToInt(floorY) - 6; y--)
        {
            if (ground.HasTile(new Vector3Int(cellX, y, 0)))
            {
                surfaceY = y + 1f;
                break;
            }
        }

        if (float.IsNaN(surfaceY))
        {
            Debug.LogWarning($"[CharmSetup] No ground at x={x} for the relic peddler.");
            return;
        }

        go.transform.position = new Vector3(x, surfaceY + 0.6f, 0f);
        go.transform.localScale = Vector3.one;

        SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = go.AddComponent<SpriteRenderer>();
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderSpritePath);
        if (sprite != null) renderer.sprite = sprite;
        renderer.color = new Color(0.78f, 0.55f, 0.22f, 1f);
        renderer.sortingOrder = 4;

        BoxCollider2D trigger = go.GetComponent<BoxCollider2D>();
        if (trigger == null) trigger = go.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.2f, 2f);

        int interactableLayer = LayerMask.NameToLayer("Interactable");
        if (interactableLayer >= 0) go.layer = interactableLayer;
        else Debug.LogWarning("[CharmSetup] Layer 'Interactable' is missing — the peddler cannot be talked to.");

        if (go.GetComponent<CharmVendor>() == null)
            Undo.AddComponent<CharmVendor>(go);

        Debug.Log($"[CharmSetup] Relic peddler at ({x}, {surfaceY + 1f}).");
    }

    private static void ApplyHudToGameplayScenes()
    {
        string previousScene = EditorSceneManager.GetActiveScene().path;

        if (EditorSceneManager.GetActiveScene().isDirty)
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        foreach (string scenePath in GameplayScenes)
        {
            if (!System.IO.File.Exists(scenePath))
            {
                Debug.LogWarning($"[CharmSetup] Gameplay scene '{scenePath}' is missing.");
                continue;
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            SoledarUIPolish.Apply();

            if (EditorSceneManager.GetActiveScene().isDirty)
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }

        if (!string.IsNullOrEmpty(previousScene) && System.IO.File.Exists(previousScene))
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }
}
#endif

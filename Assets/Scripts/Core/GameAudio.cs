using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Every one-shot clip the game can ask the audio layer to play.</summary>
public enum AudioId
{
    SwordSwing,
    SwordHitFlesh,
    SwordHitMetal,
    PlayerHurt,
    PlayerDeath,
    EnemyDeath,
    Jump,
    Land,
    Dash,
    FootstepSand,
    FootstepStone,
    Pickup,
    DoorOpen,
    BossRoar,
    BossPhase,
    BossSlam,
    BossSweep,
    BossVolley,
    BossDeath,
    EnemyLunge,
    ProjectileImpact,
    Lantern,
}

/// <summary>
/// The single audio entry point for the vertical slice.
///
/// A persistent [GameAudio] object is created before the first scene. It owns
/// one looping ambience source (the "music" bed controlled by
/// GameSettings.MusicVolume) and a small pool of 2D one-shot voices controlled
/// by GameSettings.SfxVolume. Clips live under Assets/Resources/Audio so any
/// script can call GameAudio.PlaySfx without scene wiring.
///
/// Ambience switches by scene: the desert bed in the menu/Sunken Medina and the
/// cave-drip bed in the Silent Palace. PlayerAudio is attached to the player at
/// runtime for footsteps, jumps, landings and dashes.
/// </summary>
[DisallowMultipleComponent]
public sealed class GameAudio : MonoBehaviour
{
    private const int SfxVoicePoolSize = 12;
    private const string DesertAmbience = "Audio/Ambience/DesertNight";
    private const string PalaceAmbience = "Audio/Ambience/PalaceDrips";

    private static GameAudio instance;
    private static readonly Dictionary<AudioId, AudioClip> clipCache =
        new Dictionary<AudioId, AudioClip>();
    private static readonly HashSet<AudioId> missingClips = new HashSet<AudioId>();

    private static readonly Dictionary<AudioId, string> clipPaths =
        new Dictionary<AudioId, string>
        {
            { AudioId.SwordSwing, "Audio/SFX/SwordSwing" },
            { AudioId.SwordHitFlesh, "Audio/SFX/SwordHitFlesh" },
            { AudioId.SwordHitMetal, "Audio/SFX/SwordHitMetal" },
            { AudioId.PlayerHurt, "Audio/SFX/PlayerHurt" },
            { AudioId.PlayerDeath, "Audio/SFX/PlayerDeath" },
            { AudioId.EnemyDeath, "Audio/SFX/EnemyDeath" },
            { AudioId.Jump, "Audio/SFX/Jump" },
            { AudioId.Land, "Audio/SFX/Land" },
            { AudioId.Dash, "Audio/SFX/Dash" },
            { AudioId.FootstepSand, "Audio/SFX/FootstepSand" },
            { AudioId.FootstepStone, "Audio/SFX/FootstepStone" },
            { AudioId.Pickup, "Audio/SFX/Pickup" },
            { AudioId.DoorOpen, "Audio/SFX/DoorOpen" },
            { AudioId.BossRoar, "Audio/SFX/BossRoar" },
            { AudioId.BossPhase, "Audio/SFX/BossPhase" },
            { AudioId.BossSlam, "Audio/SFX/BossSlam" },
            { AudioId.BossSweep, "Audio/SFX/BossSweep" },
            { AudioId.BossVolley, "Audio/SFX/BossVolley" },
            { AudioId.BossDeath, "Audio/SFX/BossDeath" },
            { AudioId.EnemyLunge, "Audio/SFX/EnemyLunge" },
            { AudioId.ProjectileImpact, "Audio/SFX/ProjectileImpact" },
            { AudioId.Lantern, "Audio/SFX/Lantern" },
        };

    private AudioSource ambienceSource;
    private AudioSource[] sfxSources;
    private int nextVoice;
    private string currentAmbiencePath;

    /// <summary>The persistent audio object, creating it if needed.</summary>
    public static GameAudio Instance
    {
        get
        {
            EnsureExists();
            return instance;
        }
    }

    public static bool Exists { get { return instance != null; } }

    public string CurrentAmbiencePath { get { return currentAmbiencePath; } }

    public AudioClip CurrentAmbienceClip
    {
        get { return ambienceSource != null ? ambienceSource.clip : null; }
    }

    public bool IsAmbiencePlaying
    {
        get { return ambienceSource != null && ambienceSource.isPlaying; }
    }

    public int SfxVoiceCount
    {
        get { return sfxSources != null ? sfxSources.Length : 0; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // Enter Play Mode Options can keep the domain alive between sessions;
        // never leave a destroyed object or a stale Resources cache behind.
        instance = null;
        clipCache.Clear();
        missingClips.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnsureExists()
    {
        if (instance != null) return;

        // A script reload during Play Mode can run the static reset while the
        // previous DontDestroyOnLoad object is still alive. Reuse it instead of
        // creating a second ambience bed.
        GameAudio existing = Object.FindFirstObjectByType<GameAudio>(FindObjectsInactive.Include);
        if (existing != null)
        {
            instance = existing;
            return;
        }

        GameObject go = new GameObject("[GameAudio]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (instance == null)
        {
            GameAudio[] existing = FindObjectsByType<GameAudio>(FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == this) continue;
                Destroy(gameObject);
                return;
            }
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.playOnAwake = false;
        ambienceSource.loop = true;
        ambienceSource.spatialBlend = 0f;
        ambienceSource.dopplerLevel = 0f;
        ambienceSource.priority = 32;
        ambienceSource.volume = GameSettings.MusicVolume;

        sfxSources = new AudioSource[SfxVoicePoolSize];
        for (int i = 0; i < sfxSources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = 128;
            source.volume = GameSettings.SfxVolume;
            sfxSources[i] = source;
        }

        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        Scene scene = SceneManager.GetActiveScene();
        ApplySceneAmbience(scene.name);
        AttachPlayerAudio(scene);
    }

    private void OnDestroy()
    {
        if (instance != this) return;

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        instance = null;
    }

    private void Update()
    {
        // Polling keeps the existing Settings sliders live without adding a
        // second event system to GameSettings.
        if (ambienceSource != null)
            ambienceSource.volume = GameSettings.MusicVolume;

        if (sfxSources == null) return;

        float sfxVolume = GameSettings.SfxVolume;
        for (int i = 0; i < sfxSources.Length; i++)
        {
            if (sfxSources[i] != null)
                sfxSources[i].volume = sfxVolume;
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySceneAmbience(scene.name);
        AttachPlayerAudio(scene);
    }

    private void ApplySceneAmbience(string sceneName)
    {
        string path = sceneName == "SilentPalace" ? PalaceAmbience : DesertAmbience;
        SetAmbience(path);
    }

    private void SetAmbience(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        if (currentAmbiencePath == path && ambienceSource != null && ambienceSource.isPlaying)
            return;

        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip == null)
        {
            Debug.LogWarning($"[GameAudio] Missing ambience clip at Resources/{path}.");
            return;
        }

        currentAmbiencePath = path;
        ambienceSource.Stop();
        ambienceSource.clip = clip;
        ambienceSource.Play();
    }

    /// <summary>Plays a registered one-shot. Safe to call from any scene system.</summary>
    public static void PlaySfx(AudioId id, float volume = 1f, float pitch = 1f)
    {
        EnsureExists();
        if (instance != null)
            instance.PlaySfxInternal(id, volume, pitch);
    }

    /// <summary>Surface-aware walking sound for the current region.</summary>
    public static void PlayFootstep()
    {
        AudioId id = SceneManager.GetActiveScene().name == "SilentPalace"
            ? AudioId.FootstepStone
            : AudioId.FootstepSand;

        PlaySfx(id, 0.5f, UnityEngine.Random.Range(0.94f, 1.06f));
    }

    private void PlaySfxInternal(AudioId id, float volume, float pitch)
    {
        AudioClip clip = GetClip(id);
        if (clip == null) return;

        AudioSource source = NextVoice();
        source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        source.volume = GameSettings.SfxVolume;
        source.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private AudioSource NextVoice()
    {
        if (sfxSources == null || sfxSources.Length == 0)
            return ambienceSource;

        for (int i = 0; i < sfxSources.Length; i++)
        {
            int index = (nextVoice + i) % sfxSources.Length;
            if (!sfxSources[index].isPlaying)
            {
                nextVoice = (index + 1) % sfxSources.Length;
                return sfxSources[index];
            }
        }

        AudioSource fallback = sfxSources[nextVoice];
        nextVoice = (nextVoice + 1) % sfxSources.Length;
        return fallback;
    }

    private static AudioClip GetClip(AudioId id)
    {
        AudioClip cached;
        if (clipCache.TryGetValue(id, out cached))
            return cached;

        string path;
        if (!clipPaths.TryGetValue(id, out path))
        {
            Debug.LogWarning($"[GameAudio] No clip path registered for {id}.");
            return null;
        }

        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip != null)
        {
            clipCache[id] = clip;
            return clip;
        }

        if (missingClips.Add(id))
            Debug.LogWarning($"[GameAudio] Missing clip at Resources/{path}.");

        return null;
    }

    private static void AttachPlayerAudio(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return;

        PlayerMovement movement = null;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            movement = roots[i].GetComponentInChildren<PlayerMovement>(true);
            if (movement != null) break;
        }

        if (movement == null)
            movement = FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);

        if (movement != null && movement.GetComponent<PlayerAudio>() == null)
            movement.gameObject.AddComponent<PlayerAudio>();
    }
}

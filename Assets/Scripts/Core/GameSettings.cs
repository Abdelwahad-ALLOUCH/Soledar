using UnityEngine;

/// <summary>
/// Player options that outlive a run: master/music/SFX volume, fullscreen and
/// the screen-shake toggle.
///
/// Stored in PlayerPrefs rather than soledar_save.json on purpose: starting a
/// New Game deletes the progress save, but options should survive it. Values
/// are loaded before the first scene and written on every change (the Settings
/// page is the only writer).
///
/// Master volume applies immediately through AudioListener.volume. GameAudio
/// polls MusicVolume/SfxVolume every frame, so the sliders also affect the
/// persistent ambience and one-shot voice pool without extra events.
/// </summary>
public static class GameSettings
{
    private const string MasterVolumeKey = "soledar.audio.master";
    private const string MusicVolumeKey = "soledar.audio.music";
    private const string SfxVolumeKey = "soledar.audio.sfx";
    private const string ScreenShakeKey = "soledar.feedback.screenShake";
    private const string FullscreenKey = "soledar.display.fullscreen";

    public const float DefaultMasterVolume = 0.8f;
    public const float DefaultMusicVolume = 0.7f;
    public const float DefaultSfxVolume = 0.8f;
    public const bool DefaultScreenShake = true;
    public const bool DefaultFullscreen = false;

    public static float MasterVolume { get; private set; }
    public static float MusicVolume { get; private set; }
    public static float SfxVolume { get; private set; }
    public static bool ScreenShakeEnabled { get; private set; }
    public static bool Fullscreen { get; private set; }

    static GameSettings()
    {
        MasterVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(MasterVolumeKey, DefaultMasterVolume));
        MusicVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume));
        SfxVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume));
        ScreenShakeEnabled = PlayerPrefs.GetInt(
            ScreenShakeKey, DefaultScreenShake ? 1 : 0) != 0;
        Fullscreen = PlayerPrefs.GetInt(
            FullscreenKey, DefaultFullscreen ? 1 : 0) != 0;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyBeforeFirstScene()
    {
        // Touching the class runs the static constructor (which loads the
        // stored values), then this applies the ones with live consumers.
        Apply();
    }

    public static void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterVolumeKey, MasterVolume);
        ApplyMasterVolume();
        PlayerPrefs.Save();
    }

    public static void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
        PlayerPrefs.Save();
    }

    public static void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolumeKey, SfxVolume);
        PlayerPrefs.Save();
    }

    public static void SetScreenShake(bool enabled)
    {
        ScreenShakeEnabled = enabled;
        PlayerPrefs.SetInt(ScreenShakeKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetFullscreen(bool enabled)
    {
        Fullscreen = enabled;
        PlayerPrefs.SetInt(FullscreenKey, enabled ? 1 : 0);
        ApplyFullscreen();
        PlayerPrefs.Save();
    }

    /// <summary>Re-applies every option that has a live consumer.</summary>
    public static void Apply()
    {
        ApplyMasterVolume();
        ApplyFullscreen();
    }

    private static void ApplyMasterVolume()
    {
        AudioListener.volume = Mathf.Clamp01(MasterVolume);
    }

    private static void ApplyFullscreen()
    {
        // Screen.fullScreen in the editor resizes the Game view, so the option
        // is persisted here and applied by the next standalone launch instead.
        if (Application.isEditor) return;

        Screen.fullScreen = Fullscreen;
    }
}

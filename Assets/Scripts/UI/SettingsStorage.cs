using UnityEngine;

public static class SettingsStorage
{
    private const string VolumeKey = "settings.masterVolume";
    private const string SensitivityKey = "settings.mouseSensitivity";
    private const string FullscreenKey = "settings.fullscreen";
    private const string QualityKey = "settings.quality";
    private const string ResolutionWidthKey = "settings.resolutionWidth";
    private const string ResolutionHeightKey = "settings.resolutionHeight";

    public const float DefaultVolume = 0.8f;
    public const float DefaultSensitivity = 0.2f;

    public static float Volume => PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
    public static float MouseSensitivity => PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity);
    public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
    public static int QualityLevel => PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel());
    public static int ResolutionWidth => PlayerPrefs.GetInt(ResolutionWidthKey, Screen.currentResolution.width);
    public static int ResolutionHeight => PlayerPrefs.GetInt(ResolutionHeightKey, Screen.currentResolution.height);

    public static void Save(float volume, float sensitivity, bool fullscreen, int qualityLevel, int width, int height)
    {
        PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(volume));
        PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(sensitivity, 0.05f, 1f));
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(QualityKey, Mathf.Clamp(qualityLevel, 0, QualitySettings.names.Length - 1));
        PlayerPrefs.SetInt(ResolutionWidthKey, width);
        PlayerPrefs.SetInt(ResolutionHeightKey, height);
        PlayerPrefs.Save();
    }

    public static void ApplySaved()
    {
        AudioListener.volume = Volume;
        QualitySettings.SetQualityLevel(Mathf.Clamp(QualityLevel, 0, QualitySettings.names.Length - 1), true);

        if (!Application.isEditor)
            Screen.SetResolution(ResolutionWidth, ResolutionHeight, Fullscreen);
    }
}

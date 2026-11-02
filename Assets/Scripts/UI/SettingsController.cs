using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsController : MonoBehaviour
{
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeValue;
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Text sensitivityValue;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Text qualityValue;
    [SerializeField] private TMP_Text resolutionValue;

    private readonly List<Vector2Int> resolutions = new();
    private int qualityIndex;
    private int resolutionIndex;

    private void Awake() => BuildResolutionList();
    private void OnEnable() => LoadSavedValues();

    public void PreviewVolume(float value)
    {
        AudioListener.volume = value;
        if (volumeValue != null)
            volumeValue.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    public void PreviewSensitivity(float value)
    {
        if (sensitivityValue != null)
            sensitivityValue.text = value.ToString("0.00");
    }

    public void PreviousQuality() => CycleQuality(-1);
    public void NextQuality() => CycleQuality(1);
    public void PreviousResolution() => CycleResolution(-1);
    public void NextResolution() => CycleResolution(1);

    public void Apply()
    {
        Vector2Int resolution = resolutions[Mathf.Clamp(resolutionIndex, 0, resolutions.Count - 1)];
        SettingsStorage.Save(
            volumeSlider.value,
            sensitivitySlider.value,
            fullscreenToggle.isOn,
            qualityIndex,
            resolution.x,
            resolution.y);

        SettingsStorage.ApplySaved();

        PlayerController playerController = FindAnyObjectByType<PlayerController>();
        if (playerController != null)
            playerController.SetMouseSensitivity(sensitivitySlider.value);
    }

    public void RestoreDefaults()
    {
        volumeSlider.value = SettingsStorage.DefaultVolume;
        sensitivitySlider.value = SettingsStorage.DefaultSensitivity;
        fullscreenToggle.isOn = true;
        qualityIndex = Mathf.Max(0, QualitySettings.names.Length - 1);
        resolutionIndex = FindResolutionIndex(Screen.currentResolution.width, Screen.currentResolution.height);
        RefreshLabels();
    }

    public void Discard()
    {
        AudioListener.volume = SettingsStorage.Volume;
        LoadSavedValues();
    }

    private void LoadSavedValues()
    {
        if (resolutions.Count == 0)
            BuildResolutionList();

        volumeSlider.SetValueWithoutNotify(SettingsStorage.Volume);
        sensitivitySlider.SetValueWithoutNotify(SettingsStorage.MouseSensitivity);
        fullscreenToggle.SetIsOnWithoutNotify(SettingsStorage.Fullscreen);
        qualityIndex = Mathf.Clamp(SettingsStorage.QualityLevel, 0, QualitySettings.names.Length - 1);
        resolutionIndex = FindResolutionIndex(SettingsStorage.ResolutionWidth, SettingsStorage.ResolutionHeight);
        RefreshLabels();
    }

    private void BuildResolutionList()
    {
        resolutions.Clear();
        foreach (Resolution resolution in Screen.resolutions)
        {
            var size = new Vector2Int(resolution.width, resolution.height);
            if (!resolutions.Contains(size))
                resolutions.Add(size);
        }

        if (resolutions.Count == 0)
            resolutions.Add(new Vector2Int(Screen.width, Screen.height));
    }

    private int FindResolutionIndex(int width, int height)
    {
        int bestIndex = 0;
        int bestDistance = int.MaxValue;
        for (int i = 0; i < resolutions.Count; i++)
        {
            int distance = Mathf.Abs(resolutions[i].x - width) + Mathf.Abs(resolutions[i].y - height);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }
        return bestIndex;
    }

    private void CycleQuality(int direction)
    {
        int count = QualitySettings.names.Length;
        qualityIndex = (qualityIndex + direction + count) % count;
        RefreshLabels();
    }

    private void CycleResolution(int direction)
    {
        resolutionIndex = (resolutionIndex + direction + resolutions.Count) % resolutions.Count;
        RefreshLabels();
    }

    private void RefreshLabels()
    {
        PreviewVolume(volumeSlider.value);
        PreviewSensitivity(sensitivitySlider.value);
        qualityValue.text = QualitySettings.names[qualityIndex];
        Vector2Int resolution = resolutions[resolutionIndex];
        resolutionValue.text = $"{resolution.x} x {resolution.y}";
    }
}

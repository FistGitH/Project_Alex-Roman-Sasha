using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class SettingsUI : MonoBehaviour
{
    [Header("Sliders")]

    public Slider volumeSlider;
    public Slider brightnessSlider;
    public Slider mouseSlider;


    [Header("Dropdowns")]

    public TMP_Dropdown qualityDropdown;



    private void OnEnable()
    {
        LoadUI();
    }



    public void LoadUI()
    {
        if (SettingsManager.Instance == null)
            return;


        // Volume

        if (volumeSlider != null)
        {
            volumeSlider.value =
                SettingsManager.Instance.volume;
        }



        // Brightness

        if (brightnessSlider != null)
        {
            brightnessSlider.value =
                SettingsManager.Instance.brightness;
        }



        // Mouse

        if (mouseSlider != null)
        {
            mouseSlider.value =
                SettingsManager.Instance.mouseSensitivity;
        }



        // Quality

        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            qualityDropdown.AddOptions(new System.Collections.Generic.List<string> {
                UnityEngine.Rendering.FSRUtils.IsSupported()?"Low  /  FSR 75%":"Low  /  FXAA",
                UnityEngine.Rendering.FSRUtils.IsSupported()?"Medium  /  FSR 86%":"Medium  /  SMAA",
                "High  /  SMAA", "Cinematic  /  TAA" });
            qualityDropdown.SetValueWithoutNotify(SettingsManager.Instance.Preset);
        }
    }
}
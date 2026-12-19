using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using System.Collections;

public class ChangeLanguage : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown languageDropdown;

    private void OnEnable()
    {
        if(!languageDropdown)return;
        languageDropdown.ClearOptions();
        languageDropdown.AddOptions(new System.Collections.Generic.List<string>(CampaignText.Names));
        var code=PlayerPrefs.GetString("Language","en");
        languageDropdown.SetValueWithoutNotify(code=="de"?2:code=="ru"?1:0);
        languageDropdown.onValueChanged.AddListener(CampaignText.Choose);
        CampaignText.Choose(languageDropdown.value);
    }

    private void OnDisable()
    {
        if(languageDropdown)languageDropdown.onValueChanged.RemoveListener(CampaignText.Choose);
    }
}

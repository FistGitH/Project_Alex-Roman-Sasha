using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private CanvasGroup fadeOverlay;
    private bool isLoading;

    private string destination;
    private UnityEngine.UI.Button resume;
    private string saved;
    private TMPro.TMP_Text playLabel;
    private string originalLabel;
    private float confirmStarted;
    private int confirmProfile;

    private void CancelOverwrite()
    {
        if(confirmProfile!=0 && playLabel)playLabel.text=originalLabel;
        confirmProfile=0;
    }

    private void Update()
    {
        if(confirmProfile==0)return;
        var keyboard=UnityEngine.InputSystem.Keyboard.current;
        var pad=UnityEngine.InputSystem.Gamepad.current;
        if(!playLabel || !playLabel.isActiveAndEnabled || Time.unscaledTime-confirmStarted>6 ||
           (keyboard!=null && keyboard.escapeKey.wasPressedThisFrame) ||
           (pad!=null && pad.buttonEast.wasPressedThisFrame))CancelOverwrite();
    }

    private void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        var menu = FindFirstObjectByType<CanvasManager>();
        if (!menu) return;
        var play=menu.EveryButton.transform.Find("Play_button");
        var launch=play?play.GetComponentInChildren<UnityEngine.UI.Button>(true):null;
        playLabel=launch?launch.GetComponentInChildren<TMPro.TMP_Text>(true):null;
        var row = menu.EveryButton.transform.Find("Continue_button");
        resume = row ? row.GetComponentInChildren<UnityEngine.UI.Button>(true) : null;
        if (!resume) return;
        resume.onClick.AddListener(ContinueSelected);
        RefreshContinue();
    }

    private void ContinueSelected()
    {
        if(isLoading || !resume.interactable)return;
        CampaignSave.Resume(saved);
        StartJourney(saved);
    }

#if !ABYSS_DEMO
    internal bool SwitchProfile(int index)
    {
        if(isLoading || !resume || !CampaignSave.SelectProfile(index))return false;
        CancelOverwrite();
        RefreshContinue();
        return true;
    }
#endif
    private void RefreshContinue()
    {
        #if ABYSS_DEMO
        saved = "";
#else
        saved = PlayerPrefs.GetString(CampaignSave.Key("CampaignScene"), PlayerPrefs.HasKey(CampaignSave.Key("CurrentMissionID")) ? "TheLand_Scene" : "");
#endif
        if(CampaignScene.Playable(CampaignSave.Data.scene))saved=CampaignSave.Data.scene;
        resume.interactable = CampaignScene.Playable(saved) && Application.CanStreamedLevelBeLoaded(saved);

    }

    public void LoadGame()
    {
        if (isLoading) return;
#if !ABYSS_DEMO
        if(resume && resume.interactable){
            if(!playLabel){Debug.LogError("Cannot confirm replacing the current save.");return;}
            if(confirmProfile!=CampaignSave.Profile || Time.unscaledTime-confirmStarted>6){
                CancelOverwrite();
                originalLabel=playLabel.text;
                confirmProfile=CampaignSave.Profile;
                confirmStarted=Time.unscaledTime;
                playLabel.text="Overwrite slot "+confirmProfile+"?";
                return;
            }
            if(Time.unscaledTime-confirmStarted<.55f)return;
            CancelOverwrite();
        }
#endif
        CampaignSave.Begin();
        #if ABYSS_DEMO
        StartJourney("Pier_Scene");
#else
        PlayerPrefs.DeleteKey(CampaignSave.Key("CampaignScene"));
        if (MissionManager.Instance) MissionManager.Instance.ResetProgress();
        else MissionManager.ClearSave();
        StartJourney("OpeningCutScene");
#endif
    }

    private void StartJourney(string scene)
    {
        if (isLoading)
            return;

        destination = scene;
        isLoading = true;
        StartCoroutine(FadeAndLoad());
    }

    private IEnumerator FadeAndLoad()
    {
        const float duration = 0.5f;
        fadeOverlay.alpha = 0f;
        fadeOverlay.gameObject.SetActive(true);
        const float startAlpha = 0f;
        float elapsed = 0f;

        fadeOverlay.blocksRaycasts = true;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeOverlay.alpha = Mathf.Lerp(startAlpha, 1f, elapsed / duration);
            yield return null;
        }

        fadeOverlay.alpha = 1f;
        yield return SceneManager.LoadSceneAsync(destination);
    }
}
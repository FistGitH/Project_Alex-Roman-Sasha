using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private CanvasGroup fadeOverlay;
    private bool isLoading;

    private string destination;

    private void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        var menu = FindFirstObjectByType<CanvasManager>();
        if (!menu) return;
        var row = menu.EveryButton.transform.Find("Continue_button");
        var resume = row ? row.GetComponentInChildren<UnityEngine.UI.Button>(true) : null;
        if (!resume) return;
        #if ABYSS_DEMO
        string saved = "";
#else
        string saved = PlayerPrefs.GetString("CampaignScene", PlayerPrefs.HasKey("CurrentMissionID") ? "TheLand_Scene" : "");
#endif
        if(CampaignScene.Playable(CampaignSave.Data.scene))saved=CampaignSave.Data.scene;
        resume.interactable = CampaignScene.Playable(saved) && Application.CanStreamedLevelBeLoaded(saved);
        if (resume.interactable) resume.onClick.AddListener(() => {CampaignSave.Resume(saved);StartJourney(saved);});
    }

    public void LoadGame()
    {
        if (isLoading) return;
        CampaignSave.Begin();
        #if ABYSS_DEMO
        StartJourney("Pier_Scene");
#else
        PlayerPrefs.DeleteKey("CampaignScene");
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
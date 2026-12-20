using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class ScenePassage : MonoBehaviour
{
    static ScenePassage current;
    public static bool Busy => current;

    public static void Begin(string scene)
    {
        if (current) return;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError("Scene unavailable: " + scene);
            return;
        }
        var overlay = new GameObject("Transit", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(ScenePassage));
        DontDestroyOnLoad(overlay);
        current = overlay.GetComponent<ScenePassage>();
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        var shade = new GameObject("Blackout", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shade.transform.SetParent(overlay.transform, false);
        shade.color = Color.black;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        if(scene=="UnderWaterBase_Scene" || scene=="RocketLaunching_Scene"){
            var voice=overlay.AddComponent<AudioSource>();
            voice.clip=CampaignVoice.Clip(scene=="UnderWaterBase_Scene"?"dock":"power");
            voice.volume=.68f;
            if(voice.clip)voice.Play();
        }
        current.StartCoroutine(current.Cross(scene));
    }

    IEnumerator Cross(string destination)
    {
        var group = GetComponent<CanvasGroup>();
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.SmoothStep(0, 1, t);
            yield return null;
        }
        group.alpha = 1;
        yield return SceneManager.LoadSceneAsync(destination);
        yield return null;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.SmoothStep(1, 0, t);
            yield return null;
        }
        Destroy(gameObject);
    }
}

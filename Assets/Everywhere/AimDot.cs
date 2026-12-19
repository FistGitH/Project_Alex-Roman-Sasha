using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AimDot
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    static void Install(Scene scene, LoadSceneMode mode)
    {
        if (mode!=LoadSceneMode.Single || scene.name=="Lobby_Scene" || scene.name=="TheLand_Scene" ||
            scene.buildIndex<0 || GameObject.Find("redDot")) return;
        var panel=new GameObject("Aim",typeof(Canvas)).GetComponent<Canvas>();
        panel.renderMode=RenderMode.ScreenSpaceOverlay;
        panel.sortingOrder=30;
        var dot=new GameObject("redDot",typeof(Image)).GetComponent<Image>();
        dot.transform.SetParent(panel.transform,false);
        dot.rectTransform.sizeDelta=new Vector2(4,4);
        dot.raycastTarget=false;
        dot.color=new Color(1,1,1,.8f);
        dot.gameObject.AddComponent<Outline>().effectDistance=new Vector2(1,-1);
    }
}
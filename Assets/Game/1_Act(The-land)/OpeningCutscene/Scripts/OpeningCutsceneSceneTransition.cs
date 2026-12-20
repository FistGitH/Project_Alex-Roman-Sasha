using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(PlayableDirector))]
public sealed class OpeningCutsceneSceneTransition : MonoBehaviour
{
    private PlayableDirector director;
    private bool leaving;

    private void OnEnable()
    {
        director = GetComponent<PlayableDirector>();
        director.stopped += LoadNextScene;
    }

    private void OnDisable()
    {
        director.stopped -= LoadNextScene;
    }

    float hold;
    bool released;
    void Update()
    {
        if (leaving || director.state != PlayState.Playing || CampaignPause.Open) {hold=0;return;}
        bool down = UnityEngine.InputSystem.Keyboard.current?.spaceKey.isPressed == true ||
                    UnityEngine.InputSystem.Gamepad.current?.buttonSouth.isPressed == true;
        if(!down){released=true;hold=0;return;}
        if(!released)return;
        hold += Time.unscaledDeltaTime;
        if(hold>=1.2f)director.Stop();
    }

    void OnGUI()
    {
        if(leaving || CampaignPause.Open || !director || director.state!=PlayState.Playing ||
           (hold==0 && director.time>4))return;
        var box=new Rect(Screen.width-276,Screen.height-72,252,42);
        HorrorUI.DrawFrame(box);
        GUI.Label(new Rect(box.x+12,box.y+10,230,24),"[Space / A]   "+CampaignText.T("Hold to skip"));
        var old=GUI.color;
        GUI.color=HorrorUI.Signal;
        GUI.DrawTexture(new Rect(box.x,box.yMax-3,252*Mathf.Clamp01(hold/1.2f),3),Texture2D.whiteTexture);
        GUI.color=old;
    }

    private void OnApplicationQuit() => leaving = true;

    private void LoadNextScene(PlayableDirector stoppedDirector)
    {
        if (leaving || !Application.isPlaying || !gameObject.scene.isLoaded || !Application.CanStreamedLevelBeLoaded("TheLand_Scene")) return;
        leaving = true;
        SceneManager.LoadSceneAsync("TheLand_Scene", LoadSceneMode.Single);
    }
}

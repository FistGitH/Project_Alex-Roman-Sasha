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

    private void OnApplicationQuit() => leaving = true;

    private void LoadNextScene(PlayableDirector stoppedDirector)
    {
        if (leaving || !Application.isPlaying || !gameObject.scene.isLoaded || !Application.CanStreamedLevelBeLoaded("TheLand_Scene")) return;
        leaving = true;
        SceneManager.LoadSceneAsync("TheLand_Scene", LoadSceneMode.Single);
    }
}

using UnityEngine;

public class GoInBase : MonoBehaviour
{


    private void OnTriggerEnter(Collider other)
    {
        var sub = other.GetComponentInParent<SubmarineController>();
        if (sub && !sub.IsDead && !ScenePassage.Busy)
        {
            sub.SetControlsEnabled(false);
            LoadScene();
        }
    }

    public void LoadScene()
    {
        #if ABYSS_DEMO
        CampaignSave.Begin();
        ScenePassage.Begin("Lobby_Scene");
#else
        ScenePassage.Begin("UnderWaterBase_Scene");
#endif
    }
}

using UnityEngine;

public class MissionSave : MonoBehaviour
{
    public static MissionSave Instance;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }


        Instance = this;

        DontDestroyOnLoad(gameObject);
    }



    // ===============================
    // ÑÎÕĞÀÍÈÒÜ ÈÃĞÓ
    // ===============================


    public void SaveGame()
    {
        if (MissionManager.Instance == null)
            return;


        CampaignSave.Write();
        PlayerPrefs.Save();
    }




    // ===============================
    // ÇÀÃĞÓÇÈÒÜ ÈÃĞÓ
    // ===============================


    public void LoadGame()
    {
        if (MissionManager.Instance == null)
            return;


        // MissionManager ñàì âîññòàíàâëèâàåò ìèññèş
        // ïğè çàïóñêå ÷åğåç PlayerPrefs
    }





    // ===============================
    // ÓÄÀËÈÒÜ ÑÎÕĞÀÍÅÍÈÅ
    // ===============================


    public void DeleteSave()
    {
        PlayerPrefs.DeleteKey(CampaignSave.Key("CampaignScene"));
        MissionManager.ClearSave();
        CampaignSave.Begin();

        PlayerPrefs.Save();
    }




    // ===============================
    // ÏĞÎÂÅĞÊÀ ÑÎÕĞÀÍÅÍÈß
    // ===============================


    public bool HasSave()
    {
        return CampaignScene.Playable(CampaignSave.Data.scene) || PlayerPrefs.HasKey(
            CampaignSave.Key("CurrentMissionID")
        );
    }
}
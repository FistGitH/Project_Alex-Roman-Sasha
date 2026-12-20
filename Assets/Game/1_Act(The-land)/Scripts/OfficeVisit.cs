using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public sealed class OfficeVisit : MonoBehaviour
{
    Movement player;
    TMP_Text goal;
    Image curtain;
    OpenDoor[] doors;
    int line;
    float fade;
    public static readonly Vector3 Reception = new(-25.45f,0,-23.25f);
    public static readonly Vector3 Boss = new(-17,0,-10);
    readonly string[] dialogue = {
        "Reception   /   Speak with the coordinator.",
        "Coordinator   /   The director needs you. Take the east door on the right, by the windows.",
        "Director   /   Our receivers picked up a pulse on the ocean floor.",
        "Director   /   Same coordinates every time. Nothing on the charts.",
        "Director   /   Take the sub from the pier. Find out what's transmitting."
    };

    void Start()
    {
        player = FindFirstObjectByType<Movement>();
        if(CampaignSave.Continuing)line=Mathf.Clamp(CampaignSave.Data.office,0,4);
        doors=FindObjectsByType<OpenDoor>(FindObjectsSortMode.None);
        var canvas = new GameObject("Briefing", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 210;
        HorrorUI.Prepare(canvas,false);
        goal = HorrorUI.Objective(canvas,"Office");
        curtain = new GameObject("Departure",typeof(Image)).GetComponent<Image>();
        curtain.transform.SetParent(canvas.transform,false);
        curtain.rectTransform.anchorMin=Vector2.zero;
        curtain.rectTransform.anchorMax=Vector2.one;
        curtain.rectTransform.sizeDelta=Vector2.zero;
        curtain.raycastTarget=false;
        curtain.color=Color.clear;
    }
    void Update()
    {
        if (!player || Time.timeScale<=0) return;
        if(line>=dialogue.Length)
        {
            fade=Mathf.Min(1,fade+Time.deltaTime*.8f);
            curtain.color=new Color(0,0,0,fade);
            if(fade>=1){enabled=false;SceneManager.LoadSceneAsync("Pier_Scene");}
            return;
        }
        var target = line==0 ? Reception : Boss;
        var delta=target-player.transform.position;
        bool near=delta.magnitude<3 && !Physics.Linecast(player.View.transform.position,target+Vector3.up*1.65f-delta.normalized*.55f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        string hint=near ? (line==0?"[E] Talk":line==1?"[E] Speak to the director":line==4?"[E] Leave for the pier":"[E] Continue") :
            $"{(line==0?"Coordinator":"Director")}   {delta.magnitude:F0} m";
        foreach(var door in doors)
        {
            if(!door || door.IsOpen || !door.TryGetComponent<BoxCollider>(out var zone) ||
               !zone.bounds.Contains(player.transform.position+Vector3.up))continue;
            hint="[E] Open door";
            near=false;
            break;
        }
        bool speaking=GetComponent<StreetLife>()?.Speaking==true;
        if(speaking)hint="...";
        goal.fontSizeMax=CampaignPause.CaptionSize+2;
        goal.fontStyle=CampaignPause.Bold?FontStyles.Bold:FontStyles.Normal;
        goal.text=dialogue[line]+"\n<size=75%>"+hint+"</size>";
        if(near && !speaking && Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if(line<4)GetComponent<StreetLife>()?.Say(new[]{"desk","signal","ocean","mission"}[line],target,line==0?1:.82f);
            if(line==1)GetComponent<CampaignScene>()?.Pulse(1,.17f,1.3f);
            line++;CampaignSave.Data.office=Mathf.Min(line,4);CampaignSave.Write();
        }
    }
}
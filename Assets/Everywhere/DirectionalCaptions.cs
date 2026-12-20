using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed partial class CampaignPause
{
    static CampaignPause captions;
    static bool cues;
    CanvasGroup cueGroup;
    TMP_Text cueLabel;
    float cueUntil;
    int cuePriority;

    public static void Describe(string message,Vector3 position,float range,int priority=1){
        if(!cues || !captions || Open || Time.timeScale<=0 || ScenePassage.Busy)return;
        var view=Camera.main;
        if(!view)return;
        var delta=position-view.transform.position;
        if(delta.sqrMagnitude>range*range)return;
        Vector3 relative=Quaternion.Euler(0,-view.transform.eulerAngles.y,0)*delta;
        string side=Mathf.Abs(relative.x)>Mathf.Abs(relative.z)?
            (relative.x>0?"Right":"Left"):(relative.z>0?"Ahead":"Behind");
        captions.Cue(relative.sqrMagnitude<.81f?message:side+"   /   "+message,priority);
    }

    void Cue(string message,int priority){
        if(Time.time<cueUntil && priority<cuePriority)return;
        if(!cueGroup){
            var root=CanvasRoot("Environmental captions",290);
            root.transform.SetParent(transform,false);
            cueGroup=root.gameObject.AddComponent<CanvasGroup>();
            cueGroup.blocksRaycasts=false;
            var back=Part<Image>(root.transform,"Backdrop",new Vector2(0,125),new Vector2(456,44),new Color(.015f,.033f,.042f,.87f));
            cueLabel=Text(back.transform,"",Vector2.zero,new Vector2(430,40),CaptionSize,mint);
            cueLabel.enableAutoSizing=true;
            cueLabel.fontSizeMin=12;
            cueLabel.alignment=TextAlignmentOptions.Center;
        }
        cueLabel.fontSizeMax=CaptionSize;
        cueLabel.fontStyle=Bold?FontStyles.Bold:FontStyles.Normal;
        cueLabel.text=message;
        cuePriority=priority;
        cueUntil=Time.time+1.85f;
        cueGroup.alpha=1;
    }
}

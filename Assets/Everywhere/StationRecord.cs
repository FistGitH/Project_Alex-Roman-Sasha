using UnityEngine;
using UnityEngine.InputSystem;

public sealed class StationRecord : MonoBehaviour
{
    string id;
    Transform observer;
    bool focused;
    public static bool Collected(int number) => PlayerPrefs.GetInt(CampaignSave.Key("Abyss.Note."+number))==1;

    public static void Mount(int number,RaycastHit hit)
    {
        if(Collected(number))return;
        var sheet=GameObject.CreatePrimitive(PrimitiveType.Cube);
        sheet.name="Survey log "+number;
        sheet.GetComponent<Collider>().enabled=false;
        sheet.transform.SetPositionAndRotation(hit.point+hit.normal*.035f,Quaternion.LookRotation(-hit.normal,Vector3.up));
        sheet.transform.localScale=new Vector3(.26f,.34f,.008f);
        var record=sheet.AddComponent<StationRecord>();
        record.id=CampaignSave.Key("Abyss.Note."+number);
        record.observer=FindFirstObjectByType<Movement>().View.transform;
        var label=new GameObject("Log number").AddComponent<TextMesh>();
        label.transform.SetPositionAndRotation(sheet.transform.position+hit.normal*.009f,sheet.transform.rotation);
        label.transform.SetParent(sheet.transform,true);
        label.anchor=TextAnchor.MiddleCenter;
        label.color=new Color(.05f,.14f,.19f);
        label.fontSize=64;
        label.characterSize=.041f;
        label.text="SURVEY   /   0"+number+"\n____________\n\n  SECTOR   B\n  RESTRICTED";
    }

    void Update()
    {
        if(!observer || Time.timeScale<=0)return;
        Vector3 delta=transform.position-observer.position;
        focused=delta.sqrMagnitude<5 && Vector3.Dot(observer.forward,delta.normalized)>.9f &&
            !Physics.Linecast(observer.position,transform.position,~0,QueryTriggerInteraction.Ignore);
        if(focused)FocusLine.Offer(transform,4);
        if(!focused || Keyboard.current==null || !Keyboard.current.fKey.wasPressedThisFrame)return;
        FieldHands.Reach(transform.position);
        FindFirstObjectByType<CampaignScene>()?.Pulse(.76f,.12f,.25f);
        PlayerPrefs.SetInt(id,1);
        PlayerPrefs.Save();CampaignSave.Write();

        focused=false;
        Destroy(gameObject);
    }

    void OnGUI()
    {
        if(CampaignPause.Open)return;
        if(focused)CampaignText.Box(new Rect(Screen.width*.5f-102,Screen.height*.62f,204,30),"[F]  Collect survey record");
    }
}
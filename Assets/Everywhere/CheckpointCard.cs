using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CheckpointCard : MonoBehaviour
{
    Texture2D photo;
    public Texture2D Decode(string encoded){
        if(string.IsNullOrEmpty(encoded) || encoded.Length>240000)return null;
        try{
            var data=Convert.FromBase64String(encoded);
            photo=new Texture2D(2,2,TextureFormat.RGB24,false);
            if(photo.LoadImage(data,true) && photo.width==448 && photo.height==252)return photo;
        }catch(FormatException){}
        return null;
    }
    void OnDestroy(){if(photo)Destroy(photo);}
}

public static partial class HorrorUI
{
    static void Checkpoint(Transform parent){
#if !ABYSS_DEMO
        var buttons=new Image[3];
        var names=new TMP_Text[3];
        void Refresh()
        {
            for(int i=0;i<buttons.Length;i++)
            {
                bool active=CampaignSave.Profile==i+1;
                buttons[i].color=active ? Color.white : new Color(.26f,.37f,.42f);
                names[i].color=active ? Signal : Paper;
                names[i].text=(active?"[ ":"")+"Slot   0"+(i+1)+(active?" ]":"");
            }
            var prior=parent.Find("Last checkpoint");
            if(prior){
                prior.name="Old checkpoint";
                prior.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(prior.gameObject);
            }
            ShowCheckpoint(parent);
        }
        for(int i=0;i<3;i++){
            int profile=i+1;
            var tile=new GameObject("Profile "+profile,typeof(RectTransform),typeof(Image),typeof(Button));
            var image=buttons[i]=tile.GetComponent<Image>();
            image.transform.SetParent(parent,false);
            image.sprite=Frame;image.type=Image.Type.Sliced;
            Place(image.rectTransform,new Vector2(1,0),new Vector2(-116-(2-i)*163,42),new Vector2(154,52));
            var label=names[i]=Caption(image.transform,"Slot   0"+profile,19,Paper);
            label.alignment=TextAlignmentOptions.Center;
            Place(label.rectTransform,Vector2.one*.5f,Vector2.zero,new Vector2(150,45));
            CampaignText.Register(label);
            var button=tile.GetComponent<Button>();
            button.targetGraphic=image;
            button.onClick.AddListener(()=>{
                var menu=UnityEngine.Object.FindFirstObjectByType<MainMenu>();
                if(menu && menu.SwitchProfile(profile))Refresh();
            });
        }
        Refresh();
#else
        ShowCheckpoint(parent);
#endif
    }

    static void ShowCheckpoint(Transform parent){
        var s=CampaignSave.Data;
        bool available=CampaignScene.Playable(s.scene) && Application.CanStreamedLevelBeLoaded(s.scene);
        var card=new GameObject("Last checkpoint",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        card.transform.SetParent(parent,false);
        card.sprite=Frame;card.type=Image.Type.Sliced;card.raycastTarget=false;
        var photo=available?card.gameObject.AddComponent<CheckpointCard>().Decode(s.photo):null;
        Place(card.rectTransform,new Vector2(1,0),new Vector2(-116,110),new Vector2(480,photo?392:124));
        var left=new Vector2(0,0);
        if(photo){
            var image=new GameObject("Camera frame",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(card.transform,false);
            image.texture=photo;image.raycastTarget=false;
            Place(image.rectTransform,left,new Vector2(16,124),new Vector2(448,252));
        }
        void Line(string text,float y,int size,Color color){
            var label=Caption(card.transform,text,size,color);
            Place(label.rectTransform,left,new Vector2(23,y),new Vector2(434,size+10));
            label.enableAutoSizing=true;
            label.fontSizeMin=size*.73f;label.fontSizeMax=size;
            label.textWrappingMode=TextWrappingModes.NoWrap;
            CampaignText.Register(label);
        }
        if(!available){
            Line("Empty slot",48,24,Paper);
            return;
        }
        string location=s.scene switch{
            "TheLand_Scene"=>"01    /    Apartment",
            "RideToWork"=>"01    /    Morning commute",
            "Office_Scene"=>"01    /    Harbour office",
            "Pier_Scene"=>"02    /    Repair dock",
            "SeaDiving_Scene"=>"02    /    Deep descent",
            "UnderWaterBase_Scene"=>"02    /    Submerged station",
            _=>string.IsNullOrEmpty(s.ship)?"03    /    Orbital vessel":"03    /    Blackout"
        };
        int pages=0;
        for(int i=1;i<=5;i++)if((s.notes&(1<<i))!=0)pages++;
        Line(CampaignSave.Recovered?"BACKUP RESTORED":"LAST CHECKPOINT",85,17,CampaignSave.Recovered?Alert:Signal);
        Line(location,44,28,Paper);
        var time=s.savedUtc>0?new DateTime(s.savedUtc,DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy   HH:mm"):"";
        Line(time+"      /      FIELD LOG    "+pages+" / 5",12,17,new Color32(161,187,198,255));
    }
}

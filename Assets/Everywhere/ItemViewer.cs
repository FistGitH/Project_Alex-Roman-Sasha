using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class CampaignPause
{
    inventory bag;
    RawImage display;
    RenderTexture preview;
    Camera studio;
    Transform pivot;
    int slot;
    float yaw,pitch;
    bool HasBag=>bag && bag.inv!=null && bag.inv.Length>0;

    void FinishView(){
        if(article)article.rectTransform.anchoredPosition=new Vector2(193,-36);
        if(display)display.gameObject.SetActive(false);
        if(studio){
            studio.targetTexture=null;
            studio.gameObject.SetActive(false);
            Destroy(studio.gameObject);
        }
        if(preview){preview.Release();Destroy(preview);}
    }

    void ViewItem(int direction){
        if(!HasBag){Back();return;}
        if(!display)display=Part<RawImage>(panel,"Object viewer",new Vector2(178,-5),new Vector2(318,318),Color.white);
        display.gameObject.SetActive(true);
        if(!studio){
            studio=new GameObject("Inspection camera").AddComponent<Camera>();
            studio.transform.position=new Vector3(0,-800,0);
            studio.clearFlags=CameraClearFlags.SolidColor;
            studio.backgroundColor=ink;
            studio.orthographic=true;
            studio.nearClipPlane=.1f;
            studio.farClipPlane=7;
            studio.allowHDR=false;
            preview=new RenderTexture(608,608,24,RenderTextureFormat.ARGB32);
            studio.targetTexture=preview;
            display.texture=preview;
            var fill=new GameObject("Inspection softbox").AddComponent<Light>();
            fill.transform.SetParent(studio.transform,false);
            fill.transform.localPosition=new Vector3(-1,1.3f,.6f);
            fill.range=6;fill.intensity=10;
            var rim=new GameObject("Inspection rim").AddComponent<Light>();
            rim.transform.SetParent(studio.transform,false);
            rim.transform.localPosition=new Vector3(1,.5f,4.4f);
            rim.range=4;rim.color=mint;rim.intensity=6;
        }
        if(pivot){pivot.gameObject.SetActive(false);Destroy(pivot.gameObject);}
        for(int i=0;i<bag.inv.Length;i++){
            slot=(slot+direction+bag.inv.Length)%bag.inv.Length;
            if(bag.inv[slot])break;
            if(direction==0)direction=1;
        }
        var current=bag.inv[slot];
        title.text="Inventory";
        heading.text="";
        footer.text="[ESC]  Back to pause menu";
        for(int i=0;i<rows.Length;i++)rows[i].gameObject.SetActive(false);
        edge.gameObject.SetActive(false);
        article.rectTransform.anchoredPosition=new Vector2(-188,-5);
        article.text=current ? (current.data?current.data.name:current.name)+"   × "+current.amount+
            "\n\n[<] [>]   Change item\n\nDrag to rotate\nScroll to zoom" : "Inventory empty";
        display.enabled=current;
        if(!current){studio.enabled=false;return;}
        pivot=new GameObject("Inspection pivot").transform;
        pivot.SetParent(studio.transform,false);
        pivot.localPosition=Vector3.forward*3;
        var model=new GameObject("Mesh assembly").transform;
        FieldHands.CopyGeometry(current.GetComponentsInChildren<MeshFilter>(true),model);
        var parts=model.GetComponentsInChildren<MeshRenderer>();
        if(parts.Length==0){
            Destroy(model.gameObject);
            display.texture=current.data && current.data.pic?current.data.pic.texture:null;
            display.enabled=display.texture;
            studio.enabled=false;
            return;
        }
        display.texture=preview;
        studio.enabled=true;
        var bounds=parts[0].bounds;
        foreach(var part in parts)bounds.Encapsulate(part.bounds);
        model.position-=bounds.center;
        model.SetParent(pivot,false);
        pivot.localRotation=Quaternion.Euler(18,-30,0);
        pivot.localScale=Vector3.one/Mathf.Max(.001f,bounds.extents.magnitude);
        yaw=-30;pitch=18;studio.orthographicSize=1.1f;
    }

    void InspectInput(Keyboard k,Mouse m,Gamepad pad){
        if(!HasBag){Back();Draw();return;}
        if((k!=null && k.leftArrowKey.wasPressedThisFrame) || (pad!=null && pad.dpad.left.wasPressedThisFrame))ViewItem(-1);
        if((k!=null && k.rightArrowKey.wasPressedThisFrame) || (pad!=null && pad.dpad.right.wasPressedThisFrame))ViewItem(1);
        if(m!=null && m.leftButton.wasPressedThisFrame && RectTransformUtility.RectangleContainsScreenPoint(footer.rectTransform,m.position.ReadValue())){
            Back();Draw();return;
        }
        if(!pivot || !studio)return;
        Vector2 motion=pad!=null?pad.rightStick.ReadValue()*Time.unscaledDeltaTime*285:Vector2.zero;
        if(m!=null){
            if(m.leftButton.isPressed)motion+=m.delta.ReadValue()*.43f;
            studio.orthographicSize=Mathf.Clamp(studio.orthographicSize-m.scroll.ReadValue().y*.001f,.48f,1.65f);
        }
        yaw-=motion.x;pitch=Mathf.Clamp(pitch+motion.y,-88,88);
        pivot.localRotation=Quaternion.Euler(pitch,yaw,0);
    }
}


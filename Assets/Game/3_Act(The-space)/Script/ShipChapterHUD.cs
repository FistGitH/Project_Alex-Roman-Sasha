using UnityEngine;
public sealed partial class ShipChapter
{
    string Objective()
    {
        switch(beat){
        case Beat.Inspect:return "Inspect the lifeboat controls in the port airlock.";
        case Beat.Nasa:return "Incoming call from NASA   [E] Answer";
        case Beat.Parts:return !Has(Gear.Wire)?"Cargo Bay: find a cable spool.":!Has(Gear.Clips)?"Workshop: take the terminal clamps.":"Assemble the jumper at the workshop bench.";
        case Beat.Install:return "Fit the power jumper at the port airlock.";
        case Beat.Pressure:return "Crouch through the Showers duct to Hydroponics. Open the valve.";
        case Beat.Test:return "Run the launch test in the engine room beyond Power Control.";
        case Beat.Recover:return "Return to the airlock and recover the jumper.";
        case Beat.Components:return !Has(Gear.Plate)?"Laboratory: recover a contact plate.":!Has(Gear.Case)?"Workshop salvage table: find the insulator case.":"Assemble the contact block at the bench.";
        case Beat.Arm:return "Reconnect the jumper and block to the emergency bus at the airlock.";
        case Beat.Board:return "Cabin occupied. Board the pod or hold the yellow purge lever outside.";
        default:return "";}
    }
    Vector3 Goal()
    {
        switch(beat){
        case Beat.Parts:return !Has(Gear.Wire)?ItemGoal(Gear.Wire):!Has(Gear.Clips)?ItemGoal(Gear.Clips):benchPosition;
        case Beat.Pressure:if(!seenValve&&Vector3.Distance(player.transform.position,new Vector3(16,0,70))<4)seenValve=true;
            return seenValve?valve.position:new Vector3(16,1,70);
        case Beat.Components:return !Has(Gear.Plate)?ItemGoal(Gear.Plate):!Has(Gear.Case)?ItemGoal(Gear.Case):benchPosition;
        case Beat.Test:return reactorPanel.position;
        case Beat.Arm:return secondary.position;
        default:return airPanel.position;}
    }
    float hotbarScale;
    float HudScale => Mathf.Min(Screen.width / 1100f, Screen.height / 680f);

    void LayoutHotbar()
    {
        if(!bag || !(bag.transform is RectTransform panel)) return;
        var canvas = panel.GetComponentInParent<Canvas>();
        if(!canvas) return;
        float unit = HudScale / Mathf.Max(.001f, canvas.rootCanvas.scaleFactor);
        for(int i=0;i<bag.slotpics.Count && i<bag.inv.Length;i++){
            var image=bag.slotpics[i];
            image.color=bag.inv[i]?Color.white:new Color(.06f,.10f,.12f,.65f);
            image.preserveAspect=true;
        }
        if(Mathf.Approximately(unit,hotbarScale)) return;
        hotbarScale = unit;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f,0);
        panel.localScale = Vector3.one;
        panel.anchoredPosition = Vector2.up * (10*unit);
        float step = 52*unit;
        int count = bag.slotpics.Count;
        panel.sizeDelta = new Vector2(step*count,step);
        for(int i=0;i<count;i++)
        {
            var slot = bag.slotpics[i].rectTransform;
            slot.anchorMin = slot.anchorMax = slot.pivot = Vector2.one*.5f;
            slot.localScale = Vector3.one;
            slot.sizeDelta = Vector2.one*(46*unit);
            slot.anchoredPosition = Vector2.right*((i-(count-1)*.5f)*step);
            var amount = bag.amounts[i];
            var label = amount.rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.localScale = Vector3.one;
            label.offsetMin = label.offsetMax = Vector2.zero;
            amount.fontSize = 15*unit;
            amount.alignment = TMPro.TextAlignmentOptions.BottomRight;
        }
    }

    GUIStyle caption;
    void Caption(string value,float width,float screenWidth,ref float bottom)
    {
        if(string.IsNullOrEmpty(value)) return;
        if(caption == null)
            caption = new GUIStyle(GUI.skin.label){fontSize=19,wordWrap=true,alignment=TextAnchor.MiddleCenter};
        float height = caption.CalcHeight(new GUIContent(value),width-28)+18;
        var rect = new Rect((screenWidth-width)*.5f,bottom-height,width,height);
        var original = GUI.color;
        GUI.color = new Color(.035f,.045f,.055f,.94f);
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(rect.x+14,rect.y+9,width-28,height-18),value,caption);
        GUI.color = original;
        bottom = rect.y-6;
    }
    void OnGUI()
    {
        LayoutHotbar();
        if(packOpen){DrawPack();return;}
        if(!artReady)return;
        var old=GUI.matrix;float s=HudScale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));float w=Screen.width/s,h=Screen.height/s;
        DrawGlare(w,h);if(beat==Beat.Boss){GUI.matrix=old;return;}DrawInjury(w,h);DrawOperations(w,h);
        if(console!=ConsoleMode.Deck){GUI.matrix=old;return;}
        if(!busy&&!hidden){var d=Goal()-player.transform.position;
            float a=Vector3.SignedAngle(Vector3.ProjectOnPlane(eyes.transform.forward,Vector3.up),Vector3.ProjectOnPlane(d,Vector3.up),Vector3.up);
            InstrumentPanel(new Rect(16,16,560,57),Objective()+(showBearing?"\n"+Mathf.RoundToInt(d.magnitude)+" m   ·   "+(Mathf.Abs(a)<18?"ahead":Mathf.Abs(a)>150?"behind":a<0?"left":"right")+"    [Tab]":""));
        }
        if(wounds>0 && !busy)
            GUI.Box(new Rect(w-224,16,208,34),wounds==1?"SUIT  /  2 HITS LEFT":"SUIT  /  1 HIT LEFT");
        float bottom=h-76;
        if(doorHint!=null && focus==null && !hidden && !busy)Caption(doorHint,410,w,ref bottom);
        Caption(dialog,820,w,ref bottom);
        if(hidden && !busy) Caption("Hidden   /   Mouse to look   /   [E] Leave cover",650,w,ref bottom);
        else if(!busy && focus!=null)
            Caption(focus.use==Use.Release ? "Hold E to purge both compartments   "+Mathf.RoundToInt(pull/3.5f*100)+"%" : "[E]  "+focus.label,650,w,ref bottom);
        if(Time.time<noticeUntil) Caption(notice,720,w,ref bottom);
        if(ownsPack && !hidden && !busy && focus==null && doorHint==null)
            GUI.Label(new Rect(w-245,h-93,226,28),"[E] Backpack     [F] Left hand");
        if(Time.time<hurtUntil)GUI.Box(new Rect(w*.5f-65,h*.42f,130,28),"SUIT DAMAGED");
        if(blackoutFade>0)
        {
            var original=GUI.color;
            GUI.color=new Color(0,0,0,blackoutFade);
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
            GUI.color=original;
            if(blackoutFade>=1)
            {
                float line=h*.56f;
                Caption(beat==Beat.Ending ? dialog : "SUIT SIGNAL LOST",620,w,ref line);
            }
        }
        GUI.matrix=old;
    }
}

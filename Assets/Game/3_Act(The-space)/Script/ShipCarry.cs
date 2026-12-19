using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class ShipChapter
{
    readonly item[] storage=new item[7];
    item offHand;
    Transform packModel;
    bool ownsPack,packOpen;
    int dragging=-1;
    CursorLockMode oldLock;
    bool oldCursor;
    void BuildPack(){
        var table=gearLocations[Gear.Cell];
        packModel=art.Group("Crew field backpack",table.position+Vector3.forward*.27f);
        art.Oval(packModel,"Canvas body",Vector3.up*.21f,new Vector3(.35f,.44f,.22f),trimMaterial);
        art.Box(packModel,"Front pocket",new Vector3(0,.14f,-.11f),new Vector3(.25f,.18f,.08f),art.rubber);
        foreach(float x in new[]{-.10f,.10f})
            art.Rod(packModel,"Webbing",new Vector3(x,.06f,.1f),new Vector3(x,.38f,.12f),.034f,art.rubber);
        Add(Use.Pack,"Take field backpack",packModel,Vector3.up*.2f);
    }
    void TogglePack(bool open){
        packOpen=open;dragging=-1;
        if(open){oldCursor=Cursor.visible;oldLock=Cursor.lockState;LockPlayer();}
        else UnlockPlayer(body.position);
        bag.enabled=!open;Cursor.lockState=open?CursorLockMode.None:oldLock;Cursor.visible=open||oldCursor;
    }
    void DropGear(item it){
        if(!it || busy || hidden || packOpen || console!=ConsoleMode.Deck)return;
        var flat=Vector3.ProjectOnPlane(eyes.transform.forward,Vector3.up).normalized;
        var start=body.position+Vector3.up*.65f;
        float reach=Physics.Raycast(start,flat,out var wall,1.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?Mathf.Max(0,wall.distance-.25f):1.2f;
        if(!Physics.Raycast(start+flat*reach,Vector3.down,out var floor,3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return;
        if(offHand==it)offHand=null;
        bag.it_remove(it);it.transform.position=floor.point+Vector3.up*.09f;it.gameObject.SetActive(true);
    }
    item[] Slots(int index)=>index<bag.inv.Length?bag.inv:storage;
    int SlotIndex(int index)=>index<bag.inv.Length?index:index-bag.inv.Length;
    void Transfer(int from,int to){
        if(from==to)return;
        var src=Slots(from);var dst=Slots(to);int a=SlotIndex(from),b=SlotIndex(to);
        var moving=src[a];if(!moving)return;
        var other=dst[b];
        if(src==bag.inv && dst==storage && other && other.data!=moving.data){
            int stack=bag.ininv(other);
            if(stack>=0){bag.inv[stack].amount+=other.amount;Destroy(other.gameObject);other=null;}
        }
        if(dst==bag.inv && src!=dst){
            int stack=bag.ininv(moving);
            if(stack>=0){bag.inv[stack].amount+=moving.amount;src[a]=null;Destroy(moving.gameObject);bag.RefreshSlots();return;}
        }
        if(other && moving.data==other.data){other.amount+=moving.amount;src[a]=null;Destroy(moving.gameObject);}
        else {src[a]=other;dst[b]=moving;}
        if(offHand && System.Array.IndexOf(bag.inv,offHand)<0)offHand=null;
        bag.RefreshSlots();
    }
    void DrawPack(){
        var saved=GUI.matrix;float scale=HudScale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        float step=58,width=step*Mathf.Max(storage.Length,bag.inv.Length)+40;
        Rect panel=new Rect((w-width)/2,(h-252)/2,width,252);
        InstrumentPanel(panel,"FIELD BACKPACK     /     7 SLOTS");
        var e=Event.current;
        for(int i=0;i<bag.inv.Length+storage.Length;i++){
            bool pack=i>=bag.inv.Length;int j=SlotIndex(i);item it=Slots(i)[j];
            Rect cell=new Rect(panel.x+18+j*step,panel.y+(pack?46:145),54,54);
            Fill(cell,new Color(.12f,.18f,.19f));if(it && i!=dragging){
                GUI.DrawTextureWithTexCoords(cell,it.data.pic.texture,SpriteUV(it));
                if(it.amount>1)CampaignText.Label(cell,it.amount.ToString());
            }
            if(cell.Contains(e.mousePosition) && e.button==0){
                if(e.type==EventType.MouseDown && it){dragging=i;e.Use();}
                else if(e.type==EventType.MouseUp && dragging>=0){Transfer(dragging,i);dragging=-1;e.Use();}
            }
        }
        CampaignText.Label(new Rect(panel.x+18,panel.y+116,width-36,26),"QUICK SLOTS");
        CampaignText.Label(new Rect(panel.x+18,panel.y+216,width-36,26),"Drag to move    /    E to close");
        if(dragging>=0 && Slots(dragging)[SlotIndex(dragging)] is item held){
            GUI.DrawTextureWithTexCoords(new Rect(e.mousePosition-Vector2.one*22,Vector2.one*44),held.data.pic.texture,SpriteUV(held));
            if(e.type==EventType.MouseUp)dragging=-1;
        }
        GUI.matrix=saved;
    }
    static Rect SpriteUV(item it){
        var s=it.data.pic;var r=s.textureRect;return new Rect(r.x/s.texture.width,r.y/s.texture.height,r.width/s.texture.width,r.height/s.texture.height);
    }
}
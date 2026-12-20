using UnityEngine;
using UnityEngine.InputSystem;

// A spring drives a real rigid body, keeping collisions active during inspection.
public sealed class PropHandling : MonoBehaviour
{
    Movement actor;
    MorningRoutine morning;
    ShipChapter chapter;
    HandlingProp focus;
    public HandlingProp Held { get; private set; }
    Quaternion rotation;
    float tilt,yaw,tiltPhase;
    public float Closing { get; private set; }
    public float Roll { get; private set; }
    public float GripWeight { get; private set; }
    public float TurnSpeed { get; private set; }
    float heldSince;
    GUIStyle text;
    readonly RaycastHit[] hits = new RaycastHit[16];
    public void Setup(Movement player)
    {
        actor = player;
        morning = FindFirstObjectByType<MorningRoutine>();
        chapter = FindFirstObjectByType<ShipChapter>();
    }

    void Update()
    {
        if (Time.timeScale<=0) return;
        var k=Keyboard.current;
        focus=null;
        if(actor && actor.MorningBusy)return;
        if(morning && morning.Carrying)return;
        if(k == null) return;
        if(!actor || !actor.isActiveAndEnabled || !actor.View.enabled || (chapter && !chapter.CanInspect))
        {
            Release(false);
            return;
        }
        if(Held)
        {
            if(k.rKey.wasPressedThisFrame)Drink();
            if(sip>0)
            {
                sip=Mathf.Max(0,sip-Time.deltaTime);
                float blend=SipBlend;
                rotation=Quaternion.Euler(Mathf.Lerp(tilt,dry?-43:-62,blend),0,0)*Quaternion.Euler(0,yaw,0);
                if(!dry)Held.SetLevel(startLevel-.25f*Mathf.SmoothStep(0,1,(.65f-sip/duration)/.3f));
                if(sip<=0 && dry)emptyUntil=Time.time+1;
                return;
            }
            if(k.gKey.wasPressedThisFrame || k.tKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)
                Release(k.tKey.wasPressedThisFrame);
            else
            {
                var x=(k.xKey.isPressed?1:0)-(k.zKey.isPressed?1:0);
                TurnSpeed=Mathf.MoveTowards(TurnSpeed,x,Time.deltaTime*6);
                yaw+=TurnSpeed*102*Time.deltaTime;
                // Rock back through neutral instead of turning the wrist inside out.
                if(k.vKey.isPressed)tiltPhase-=1.55f*Time.deltaTime;
                tilt=48f*Mathf.Sin(tiltPhase);
                Roll=Mathf.Lerp(Roll, Mathf.Clamp(TurnSpeed*14,-14,14),1-Mathf.Exp(-9*Time.deltaTime));
                rotation=Quaternion.Euler(0,yaw,0)*Quaternion.Euler(tilt,0,0);
                if(Held.Round)
                    rotation=Quaternion.Euler(tilt,0,0)*Quaternion.Euler(0,yaw,0);
                float elapsed=Time.time-heldSince;
                float distance=Vector3.Distance(Held.transform.position,transform.position);
                float near=1-Mathf.InverseLerp(.50f,.79f,distance);
                GripWeight=Mathf.SmoothStep(0,1,elapsed/.23f);
                Closing=Mathf.SmoothStep(0,1,Mathf.Min(near,elapsed/.38f));
            }
            return;
        }
        float range=actor.gameObject.scene.name=="TheLand_Scene"?2.9f:2.4f;
        if(Physics.Raycast(transform.position,transform.forward,out var hit,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            focus=hit.collider.GetComponentInParent<HandlingProp>();
        // Allow a slight miss on small cups without reaching through a wall.
        if(!focus)
        {
            int count=Physics.SphereCastNonAlloc(transform.position,.07f,transform.forward,hits,range,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var candidate=hits[i].collider.GetComponentInParent<HandlingProp>();
                if(!candidate || hits[i].distance>=range)continue;
                if(!Physics.Linecast(transform.position,hits[i].collider.bounds.center,out var first,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) || first.rigidbody!=candidate.Body)continue;
                focus=candidate;
                range=hits[i].distance;
            }
        }
        if(focus)FocusLine.Offer(focus.transform);
        if(!focus || !k.gKey.wasPressedThisFrame) return;
        Accept(focus);
    }

    float sip,duration,startLevel,emptyUntil;
    bool dry;
    float SipBlend=>sip<=0?0:Mathf.SmoothStep(0,1,Mathf.Sin(Mathf.PI*sip/duration));
    public void Drink(){
        if(!Held || !Held.Round || sip>0)return;
        startLevel=Held.Level;
        dry=startLevel<=0;
        sip=duration=dry?1.08f:1.9f;
    }
    public void Accept(HandlingProp cup)
    {
        if(Held || !cup)return;
        Held=cup;
        heldSince=Time.time;
        Closing=GripWeight=TurnSpeed=Roll=tilt=0;
        yaw=Held.Round ? 148 : 0;
        tilt=Held.Round ? -14 : 0;
        tiltPhase=Mathf.Asin(tilt/48f);
        rotation=Quaternion.Euler(tilt,0,0)*Quaternion.Euler(0,yaw,0);
        Held.Grab(true);
    }

    void FixedUpdate()
    {
        if(!Held) return;
        var body=Held.Body;
        var origin=transform.position;
        float reach=Held.Round ? .46f : .52f;
        float sipBlend=SipBlend;
        reach-=.232f*sipBlend;
        var direction=transform.TransformDirection(new Vector3(-.10f+.085f*sipBlend,-.071f+.022f*sipBlend,reach)).normalized;
        int n=Physics.SphereCastNonAlloc(origin,Held.Radius*.68f,direction,hits,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var h=hits[i];
            if(h.rigidbody==body || h.collider.transform.IsChildOf(actor.transform)) continue;
            reach=Mathf.Min(reach,h.distance-.025f);
        }
        var target=origin+direction*reach - transform.rotation*rotation*Held.AxisOffset;
        var delta=target-body.position;
        if(reach<.21f || delta.sqrMagnitude>8.5f) { Release(false); return; }
        float gain=1-Mathf.Exp(-32*Time.fixedDeltaTime);
        var velocity=Vector3.ClampMagnitude(delta*18,Mathf.Lerp(7.5f,4.7f,body.mass));
        body.linearVelocity=Vector3.Lerp(body.linearVelocity,velocity,gain);
        var q=transform.rotation*rotation*Quaternion.Inverse(body.rotation);
        q.ToAngleAxis(out float angle,out var axis);
        if(angle>180) angle-=360;
        body.angularVelocity=Vector3.ClampMagnitude(axis*(angle*Mathf.Deg2Rad*13),7);
    }

    void Release(bool toss)
    {
        if(!Held)return;
        Held.Grab(false);
        var body=Held.Body;
        body.linearVelocity=Vector3.ClampMagnitude(body.linearVelocity,1.3f);
        if(toss)
        {
            body.AddForce(transform.forward*4.8f+transform.up*.8f,ForceMode.VelocityChange);
            body.AddTorque(transform.right*2,ForceMode.VelocityChange);
        }
        sip=emptyUntil=0;
        Held=null;
        Closing=GripWeight=0;
    }

    void OnDisable() { Release(false); }
    void OnGUI()
    {
        if (Time.timeScale<=0 || (!focus && !Held)) return;
        if(text==null) text=new GUIStyle(GUI.skin.label){ alignment=TextAnchor.MiddleCenter,normal={textColor=HorrorUI.Paper} };
        text.fontSize=Mathf.Clamp(Screen.height/54,11,22);
        string hint=Held?"[Z/X] Turn     [V] Tilt     [G] Release     [T] Throw":"[G]  Inspect   /   "+focus.Label;
        string prompt=Held && Held.Round ? (Time.time<emptyUntil?"Empty cup":"[R] Drink")+"     ":"";
        var content=new GUIContent(CampaignText.T(prompt+hint));
        if(text.CalcSize(content).x>Screen.width-52)
            content.text=CampaignText.T(prompt)+CampaignText.T(Held?"Z/X  Turn    V  Tilt    G  Release    T  Throw":hint);
        while(text.fontSize>9 && text.CalcSize(content).x>Screen.width-52)text.fontSize--;
        var size=text.CalcSize(content);
        var rect=new Rect((Screen.width-size.x)/2-18,Screen.height*.77f,size.x+36,size.y+14);
        HorrorUI.DrawFrame(rect);
        GUI.Label(rect,content,text);
    }
}

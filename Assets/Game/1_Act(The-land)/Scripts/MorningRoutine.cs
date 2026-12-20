using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Apartment coordinates are in the imported building's world space. Keep the
// physical player on the floor while the head and hands lean over each station.
[DefaultExecutionOrder(80)]
public sealed partial class MorningRoutine : MonoBehaviour
{
    readonly struct Station
    {
        public readonly string id, prompt;
        public readonly Vector3 focus;
        public readonly float duration;
        public Station(string id,string prompt,Vector3 focus,float duration)
        { this.id=id;this.prompt=prompt;this.focus=focus;this.duration=duration; }
    }

    readonly Station[] route={
        new("Wash","Wash face",new(19.29f,2.1f,2.48f),4.6f),
        new("Clothes","Put on work suit",new(22.9f,2.3f,8.17f),2.65f),
        new("Fridge","Open fridge and take eggs",new(9.72f,2.08f,2.97f),4.25f),
        new("Pan","Take frying pan",new(9.52f,1.56f,10.18f),3.7f),
        new("Cook","Fry eggs",new(9.19f,1.87f,8.49f),6.4f),
        new("Eat","Sit down and eat",new(13.23f,1.87f,9.24f),6.6f),
        new("Keys","Take car keys",new(13.31f,1.88f,8.74f),1.6f)
    };
    public bool Busy {get;private set;}
    public string Current => index>=0 && index<route.Length ? route[index].id : "";
    int index=-1;
    public bool Carrying => index>=3 && index<=5;
    Transform jacket,peg;
    readonly Transform[] grips=new Transform[2];
    readonly float[] pressure=new float[2];
    void Wardrobe()
    {
        peg=kit.Group("Coat rail",new(23.05f,2.77f,8.17f));
        peg.rotation=Quaternion.Euler(0,-90,0);
        kit.Box(peg,"Rail",new(0,.096f,-.265f),new(1.34f,.134f,.055f),kit.steel);
        for(int i=-1;i<=1;i++)
            kit.Rod(peg,"Hook",new(i*.55f,.08f,-.25f),new(i*.55f,.08f,.013f),.032f,kit.steel);
        kit.Rod(peg,"Hanger",new(0,.08f,0),Vector3.zero,.018f,kit.steel);
        jacket=avatar.HangingJacket(peg);
        jacket.localScale=Vector3.one*1.35f;
        jacket.localPosition=Vector3.down*.704f;
        for(int i=0;i<2;i++)grips[i]=kit.Group("Finger contact",Vector3.zero);
    }
    void Change(float t,float w)
    {
        float reach=Window(t,.09f,.34f,.63f,.83f);
        float pull=S(.37f,.64f,t);
        Look(new(21.86f+.38f*reach,2.47f,8.17f),
            new(22.94f,2.31f-pull*1.1f,8.17f),w);
        jacket.localPosition=new(0,-.704f-.46f*pull,.31f*pull);
        for(int i=0;i<2;i++)
        {
            var hold=peg.TransformPoint(new((1-2*i)*.142f,-.377f-.46f*pull,.166f+.31f*pull));
            var chest=eye.TransformPoint(new((2*i-1)*.124f,-.159f,.285f));
            Palm(i,Vector3.Lerp(hold,chest,S(.47f,.67f,t)),reach,.18f+.53f*pull);
        }
        if(t>=.61f && !dressed)Dress(true);
    }
    Movement actor;
    FieldBody avatar;
    PropHandling handling;
    MissionManager manager;
    Rigidbody body;
    RigidbodyConstraints constraints;
    Transform eye;
    Vector3 startPosition;
    Quaternion startRotation;
    float elapsed,wet;
    bool available,dressed;
    ShipStorySet kit;
    MorningArt art;
    AudioSource faucet;
    Texture2D bead;
    readonly List<Object> owned=new();
    readonly Vector3[] palms=new Vector3[2];
    readonly float[] curl=new float[2],amount=new float[2];

    void Start()
    {
        actor=FindFirstObjectByType<Movement>();
        manager=MissionManager.Instance;
        art=Resources.Load<MorningArt>("MorningArt");
        if(!actor || !manager || !art){enabled=false;return;}
        eye=actor.View.transform;
        avatar=GetComponent<FieldBody>();
        body=actor.GetComponent<Rigidbody>();
        kit=new ShipStorySet(transform,Resources.Load<CampaignArt>("CampaignArt").bulkheadSteel,null);
        Wardrobe();
        BuildKitchen();
        BuildWater();
        eye.GetComponent<FieldHands>().Morning=this;
        foreach(var old in FindObjectsByType<InteractorForMissions>(FindObjectsSortMode.None))
            if(old.gameObject.scene==gameObject.scene && (old.name=="Washing" || old.name=="Clothes" ||
               old.name=="Fridge" || old.name=="Oven"))old.enabled=false;
        manager.OnMissionChanged+=Restore;
        Restore(manager.GetCurrentMission());
    }

    void Restore(MissionData mission)
    {
        if(Busy)Release();
        index=mission ? System.Array.FindIndex(route,s=>s.id==mission.targetID) : -1;
        if(mission && mission.targetID=="Out")index=route.Length;
        Dress(index>=2);
        ResetKitchen(index);
    }

    void Dress(bool value)
    {
        dressed=value;
        jacket.gameObject.SetActive(!value);
        if(!value)jacket.localPosition=Vector3.down*.704f;
        avatar.Dress(value);
    }

    void Update()
    {
        available=false;
        if(!handling && eye)handling=eye.GetComponent<PropHandling>();
        if(Time.timeScale<=0 || Busy || !actor || !actor.OnFoot || !actor.View.isActiveAndEnabled || Current=="" ||
            (handling && handling.Held) || body.isKinematic)return;
        Vector3 d=route[index].focus-eye.position;
        if(d.sqrMagnitude>6.76f || Vector3.Dot(d.normalized,eye.forward)<.52f)return;
        if(Physics.Raycast(eye.position,d,out var wall,d.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            && wall.distance<d.magnitude-.78f && !wall.transform.IsChildOf(actor.transform))return;
        available=true;
        Transform target=Current switch{
            "Clothes"=>jacket,"Fridge"=>handle,"Pan"=>drawer,"Cook"=>pan,"Eat"=>plate,"Keys"=>keys,_=>null
        };
        if(!target && Physics.Raycast(eye.position,d,out var fixture,d.magnitude+.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            target=fixture.transform;
        FocusLine.Offer(target,3);
        if(Keyboard.current==null || !Keyboard.current.eKey.wasPressedThisFrame)return;
        available=false;
        actor.ResetMotion();
        constraints=body.constraints;
        body.linearVelocity=Vector3.zero;
        body.constraints=RigidbodyConstraints.FreezeAll;
        actor.MorningBusy=Busy=true;
        startPosition=eye.position;
        startRotation=eye.rotation;
        elapsed=0;
    }

    void Release()
    {
        Busy=false;
        if(actor)actor.MorningBusy=false;
        if(avatar)avatar.Seated=0;
        if(body)body.constraints=constraints;
        if(eye)eye.SetPositionAndRotation(startPosition,startRotation);
        if(faucet)faucet.Stop();
        if(stream)stream.gameObject.SetActive(false);
    }

    static float S(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static float Window(float t,float a,float b,float c,float d)=>S(a,b,t)*(1-S(c,d,t));
    void Look(Vector3 position,Vector3 focus,float w)
    {
        eye.SetPositionAndRotation(Vector3.Lerp(startPosition,position,w),
            Quaternion.Slerp(startRotation,Quaternion.LookRotation(focus-position),w));
    }
    void Palm(int i,Vector3 point,float weight,float grip)
    {
        palms[i]=point;amount[i]=weight;curl[i]=grip;
    }

    void LateUpdate()
    {
        wet=Mathf.Max(0,wet-Time.deltaTime*.49f);
        CarryMotion();
        if(!Busy)
        {
            if(Carrying && actor.OnFoot)Carry();
            return;
        }
        pressure[0]=pressure[1]=0;
        float last=elapsed/route[index].duration;
        elapsed+=Time.deltaTime;
        float t=Mathf.Clamp01(elapsed/route[index].duration);
        float w=Window(t,0,.17f,.84f,1);
        amount[0]=amount[1]=0;
        switch(Current)
        {
            case "Wash":Wash(t,last,w);break;
            case "Clothes":
                Change(t,w);
                break;
            default: Kitchen(t,w);break;
        }
        if(t<1)return;
        string done=Current;
        Release();
        if(manager.CheckTarget(done))manager.AddProgress(done);
    }

    void AnimateHand(FirstPersonArm arm,int hand)
    {
        float t=Busy ? Mathf.Clamp01(elapsed/route[index].duration) : 0;
        float weight=amount[hand];
        MorningArt.Gesture clip;
        switch(Current)
        {
            case "Wash":clip=MorningArt.Gesture.Wash;break;
            case "Pan":clip=hand==1 && t>.28f ? MorningArt.Gesture.Pan : MorningArt.Gesture.Plate;break;
            case "Cook":
                clip=t>.77f ? MorningArt.Gesture.Plate : MorningArt.Gesture.Pan;
                if(t>.77f)t=Mathf.InverseLerp(.77f,1,t);
                else t/=.77f;
                break;
            case "Eat":
                clip=hand==1 && t>.19f ? MorningArt.Gesture.Fork : MorningArt.Gesture.Plate;
                if(clip==MorningArt.Gesture.Fork)t=Mathf.Repeat((t-.22f)*3.62f,1);
                break;
            case "Fridge":clip=MorningArt.Gesture.Plate;break;
            default:return;
        }
        arm.gesture=art.Sample(clip,hand,t);
        arm.gestureWeight=weight;
    }

    internal void Pose(FirstPersonArm[] arms)
    {
        for(int i=0;i<2;i++)
        {
            float side=2*i-1;
            var shoulder=eye.TransformPoint(new Vector3(side*.2f,-.21f,-.14f));
            arms[i].breakfast=true;
            AnimateHand(arms[i],i);
            var rest=eye.TransformPoint(new Vector3(side*.216f,-.24f+.004f*Mathf.Sin(2.4f*Time.time+i),.344f)
                +carrySway*side);
            var wrist=palms[i]-(palms[i]-shoulder).normalized*.097f+eye.right*(side*.023f);
            float grip=Mathf.Lerp(.16f,curl[i],amount[i]);
            var delta=wrist-shoulder;
            shoulder+=delta.normalized*Mathf.Clamp(delta.magnitude-.585f,0,.24f)*amount[i];
            arms[i].Pose(eye,shoulder,Vector3.Lerp(rest,wrist,amount[i]),side,
                grip>.48f,false,grip>.48f,amount[i],grip,true,0,
                pressure[i]>0 ? grips[i] : null,pressure[i],true,Current=="Wash" ? amount[i] : 0);
        }
    }

    Transform stream;
    readonly Transform[] spray=new Transform[25];
    void BuildWater()
    {
        stream=kit.Group("Tap flow",new(19.29f,2.196f,2.36f));
        faucet=stream.gameObject.AddComponent<AudioSource>();
        faucet.clip=art.water;faucet.loop=true;faucet.playOnAwake=false;faucet.volume=.24f;
        faucet.spatialBlend=.65f;
        AcousticPath.Bind(faucet);
        var water=Finish("Water",new Color(.57f,.78f,.85f),.95f);
        kit.Rod(stream,"Stream",Vector3.zero,Vector3.down*.57f,.015f,water);
        var highlight=Finish("Water reflection",new Color(.83f,.93f,.98f),1);
        highlight.EnableKeyword("_EMISSION");
        highlight.SetColor("_EmissionColor",new Color(.058f,.094f,.12f));
        kit.Rod(stream,"Highlight",new(.004f,0,.005f),new(.004f,-.57f,.005f),.004f,highlight);
        for(int i=0;i<spray.Length;i++)
            spray[i]=kit.Oval(stream,"Splash",Vector3.zero,new(.01f,.018f,.01f),water);
        stream.gameObject.SetActive(false);
        bead=new Texture2D(64,64,TextureFormat.RGBA32,false);
        owned.Add(bead);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++)
        {
            float u=(x-31.5f)/32,v=(y-31.5f)/32,r=Mathf.Sqrt(u*u+v*v);
            float glint=Mathf.Clamp01(1-10*((u+.36f)*(u+.36f)+(v-.56f)*(v-.56f)));
            float alpha=(.05f+.3f*Mathf.Pow(r,6)+glint*.49f)*(1-S(.85f,1,r));
            bead.SetPixel(x,y,new Color(.79f+glint,.94f,1,alpha));
        }
        bead.Apply();
    }
    void Wash(float t,float last,float w)
    {
        float splash=Window(t,.41f,.59f,.69f,.84f);
        Look(new(19.29f,2.39f+.14f*splash,2.94f),new(19.29f,1.92f,2.36f),w);
        bool flowing=t>.16f && t<.82f;
        if(flowing!=stream.gameObject.activeSelf)
        {
            stream.gameObject.SetActive(flowing);
            if(flowing)faucet.Play();
        }
        if(t>=.57f && last<.57f){wet=1.42f;if(art.splash)faucet.PlayOneShot(art.splash,.91f);}
        float scoop=Window(t,.19f,.32f,.46f,.58f);
        for(int i=0;i<spray.Length;i++)
        {
            float f=Mathf.Repeat(elapsed*3.3f+i*.331f,1),a=i*2.4f;
            spray[i].localPosition=new Vector3(.134f*f*Mathf.Sin(a),-.56f+.31f*scoop+
                .59f*f*(1-f),.112f*f*Mathf.Cos(a));
        }
        for(int i=0;i<2;i++)
        {
            float side=i*2-1;
            float ripple=Mathf.Sin(t*24f+side*.52f);
            var cup=new Vector3(19.29f-side*(.068f-.021f*scoop),1.916f+.051f*art.wash.Evaluate(t)
                +ripple*.014f,2.39f+side*.021f*ripple);
            var cheek=eye.TransformPoint(new Vector3(side*.081f,-.086f,.266f));
            Palm(i,Vector3.Lerp(cup,cheek,splash),Window(t,.075f,.3f,.73f,.92f),.31f+.07f*splash);
        }
    }

    void OnGUI()
    {
        if(Time.timeScale<=0)return;
        if(wet>0)
        {
            Color previous=GUI.color;
            GUI.color=new Color(1,1,1,Mathf.Min(1,wet)*.82f);
            for(int i=0;i<34;i++)
            {
                float size=Screen.height*(.012f+.027f*Mathf.Repeat(i*.377f,1));
                GUI.DrawTexture(new Rect(Screen.width*Mathf.Repeat(.04f+i*.618f,1),Screen.height*
                    (Mathf.Repeat(.42f+i*.413f,1)+.08f*(1.42f-wet)),size,size*1.25f),bead);
            }
            GUI.color=previous;
        }
        if(!available || Current=="")return;
        float h=Mathf.Clamp(Screen.height*.051f,30,54);
        var rect=new Rect(Screen.width*.5f-h*4.85f,Screen.height*.68f,h*9.7f,h);
        HorrorUI.DrawFrame(rect);
        CampaignText.Label(rect,"[E]   "+route[index].prompt,new GUIStyle(GUI.skin.label)
            {alignment=TextAnchor.MiddleCenter,fontSize=(int)(h*.42f),normal={textColor=Color.white}});
    }
    void OnDisable(){if(Busy)Release();}
    void OnDestroy()
    {
        if(manager)manager.OnMissionChanged-=Restore;
        kit?.Dispose();
        foreach(var obj in owned)if(obj)Destroy(obj);
    }
}
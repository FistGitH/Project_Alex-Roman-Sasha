using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed partial class ShipChapter : MonoBehaviour
{
    [SerializeField] Movement player;
    [SerializeField] ShipBossCall boss;
    [SerializeField] Transform ventNetwork, legacyLights, poweredLights;
    [SerializeField] GameObject barrelPrefab, lockerPrefab, torchPrefab, controlPrefab, motorPrefab, tablePrefab;
    [SerializeField] Material metal, glass;
    [SerializeField] Texture2D gearIcons;
    [SerializeField] AudioClip nasaVoice, ring;
    enum Beat { Boss, Inspect, Nasa, Parts, Install, Pressure, Test, Failure, Recover, Components, Arm, Board, Ending }
    enum Use { Panel, Workbench, Valve, Test, Emergency, Release, Board, Hide, Pickup, Note }
    enum Gear { Wire, Clips, Jumper, Plate, Case, Block, Torch, Cell }
    sealed class Target
    {
        public Use use; public Transform t; public Vector3 local; public string label; public item pickup;
        public SphereCollider pickupRange;
        public Vector3 Position => t.TransformPoint(local);
    }
    readonly List<Target> points=new List<Target>();
    readonly Dictionary<Gear,itemdata> catalog=new Dictionary<Gear,itemdata>();
    readonly List<Object> assets=new List<Object>();
    readonly string[] names={"Cable spool","Terminal clamps","Power jumper","Contact plate","Insulator case","Contact block","Flashlight","Battery"};
    ShipStorySet art;
    ShipStalker stalker;
    inventory bag;
    Camera eyes;
    Rigidbody body;
    CapsuleCollider playerCapsule;
    Light torch;
    AudioSource radio,effects;
    AudioClip knock,hum,hiss;
    Beat beat;
    Target focus,shelter;
    Vector3 outside;
    bool busy,hidden,showBearing=true,seenValve,wasKinematic,hadContacts;
    int wounds;
    float battery=55,noticeUntil,hurtUntil,pull,nextKnock;
    string notice,dialog;
    bool Has(Gear g)=>FindGear(g)!=null;
    item FindGear(Gear g)
    {
        foreach(var slot in bag.inv)if(slot&&slot.data==catalog[g])return slot;
        return null;
    }
    void Start()
    {
        bag=FindFirstObjectByType<inventory>();
        LayoutHotbar();
        eyes=player.GetComponentInChildren<Camera>();
        if(!eyes)eyes=Camera.main;
        body=player.GetComponent<Rigidbody>();
        playerCapsule=player.GetComponent<CapsuleCollider>();
        art=new ShipStorySet(transform,metal,glass);
        // Use the same item type, slot UI, stack and drop operations as other acts.
        for(int i=0;i<names.Length;i++)
        {
            var data=ScriptableObject.CreateInstance<itemdata>();
            data.name=names[i];
            data.pic=Sprite.Create(gearIcons,new Rect(i*64,0,64,64),new Vector2(.5f,.5f));
            catalog.Add((Gear)i,data);assets.Add(data);assets.Add(data.pic);
        }
        BuildShip();
        stalker=art.Group("Stalker",Vector3.zero).gameObject.AddComponent<ShipStalker>();
        stalker.Prepare(art,player,ventNetwork);stalker.OnHit=Hit;
        torch=new GameObject("Hand torch").AddComponent<Light>();
        torch.transform.SetParent(eyes.transform,false);torch.transform.localPosition=new Vector3(.12f,-.16f,.15f);
        torch.type=LightType.Spot;torch.range=17;torch.spotAngle=60;torch.intensity=5;torch.shadows=LightShadows.Hard;torch.enabled=false;
        radio=gameObject.AddComponent<AudioSource>();effects=gameObject.AddComponent<AudioSource>();
        radio.playOnAwake=effects.playOnAwake=false;radio.priority=12;
        knock=Sound("Hull knock",.24f,91,.75f);hum=Sound("Load relay",.78f,64,.15f);
        hiss=Sound("Pressure bleed",.75f,420,.95f);
        nextKnock=Time.time+15;
        if(resumeAfterDeath!=null)
        {
            blackoutSave=resumeAfterDeath;
            resumeAfterDeath=null;
            StartCoroutine(RestoreBlackout());
        }
    }
    AudioClip Sound(string label,float length,float pitch,float noise)
    {
        const int rate=22050;var samples=new float[(int)(rate*length)];var rand=new System.Random(71);
        float filtered=0;
        for(int i=0;i<samples.Length;i++){float t=i/(float)rate;
            filtered=Mathf.Lerp(filtered,(float)rand.NextDouble()*2-1,.19f);
            samples[i]=.7f*Mathf.Min(1,t*240)*Mathf.Exp(-t*4/length)*(Mathf.Sin(2*Mathf.PI*pitch*t)*(1-noise)+filtered*noise);}
        var clip=AudioClip.Create(label,samples.Length,1,rate,false);clip.SetData(samples,0);assets.Add(clip);return clip;
    }
    void Add(Use use,string label,Transform t,Vector3 local)
    { if(t)points.Add(new Target{use=use,t=t,local=local,label=label}); }
    item SpawnItem(Gear g,Vector3 at)
    {
        var t=MakeGear(g,at);
        var it=t.gameObject.AddComponent<item>();
        it.enabled=false;it.theinv=bag;it.data=catalog[g];it.amount=1;
        var meshes=t.GetComponentsInChildren<Renderer>();
        var bounds=meshes[0].bounds;
        foreach(var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        var range=t.gameObject.AddComponent<SphereCollider>();
        range.isTrigger=true;
        range.center=t.InverseTransformPoint(bounds.center);
        float worldRadius=Mathf.Clamp(1.1f+bounds.extents.magnitude*3f,1.2f,3f);
        var scale=t.lossyScale;
        range.radius=worldRadius/Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z));
        points.Add(new Target{use=Use.Pickup,t=t,pickup=it,pickupRange=range,local=range.center,label="Take "+it.data.name});
        return it;
    }
    bool Store(item it)
    {
        if(System.Array.IndexOf(bag.inv,null)<0){Say("Inventory full. Drop a spare item first.");return false;}
        bag.it_add(it);it.gameObject.SetActive(false);return true;
    }
    void Consume(Gear g)
    {
        var it=FindGear(g);
        bag.it_remove(it);
        it.gameObject.SetActive(false);
        Destroy(it.gameObject);
    }
    void Craft(Gear a,Gear b,Gear output)
    {
        Consume(a);Consume(b);
        Store(SpawnItem(output,player.transform.position));
        effects.PlayOneShot(hum);
    }
    void Update()
    {
        if(!artReady || Time.timeScale==0 || Keyboard.current==null)return;
        var keys=Keyboard.current;
        if(beat==Beat.Boss){if(boss.Completed)beat=Beat.Inspect;else return;}
        if(keys.tabKey.wasPressedThisFrame)showBearing=!showBearing;
        if(Has(Gear.Torch)&&keys.fKey.wasPressedThisFrame&&battery>0)torch.enabled=!torch.enabled;
        if(!Has(Gear.Torch))torch.enabled=false;
        if(torch.enabled){battery-=Time.deltaTime;if(battery<=0){torch.enabled=false;Say("Flashlight empty. Press R with a spare battery.");}}
        if(keys.rKey.wasPressedThisFrame&&Has(Gear.Cell)&&Has(Gear.Torch)){Consume(Gear.Cell);battery=150;Say("Fresh battery fitted.");}
        if(busy)return;
        if(hidden){LookFromCover();if(keys.eKey.wasPressedThisFrame)StartCoroutine(MoveThroughCover(shelter,false));return;}
        if(beat==Beat.Nasa){if(keys.eKey.wasPressedThisFrame)StartCoroutine(NasaCall());return;}
        if(beat==Beat.Inspect&&Time.time>=nextKnock){nextKnock=Time.time+28;StartCoroutine(Knocks());}
        focus=Closest();
        if(beat==Beat.Board&&focus!=null&&focus.use==Use.Release&&keys.eKey.isPressed)
        {
            pull+=Time.deltaTime;if(pull>=3.5f)StartCoroutine(Ending(true));return;
        }
        pull=0;
        if(focus!=null&&keys.eKey.wasPressedThisFrame)Interact(focus);
        if(!busy && beat==Beat.Board)
        {
            // Boarding intentionally starts the bad ending. Walking up to the creature is lethal.
            Vector3 inPod=capsule.InverseTransformPoint(player.transform.position);
            if(Mathf.Abs(inPod.x)<1.1f && inPod.z<.05f && inPod.z>-1.7f)
                StartCoroutine(Death(true));
        }
    }
    bool artReady=>art!=null&&stalker&&bag;
    bool Available(Target p)
    {
        if(!p.t||!p.t.gameObject.activeInHierarchy)return false;
        switch(p.use)
        {
            case Use.Release:case Use.Board:return beat==Beat.Board;
            case Use.Emergency:return beat==Beat.Arm;
            case Use.Valve:return beat==Beat.Pressure;
            case Use.Test:return beat==Beat.Test;
            case Use.Workbench:return beat==Beat.Parts||beat==Beat.Components;
            case Use.Pickup:
                if(p.pickup.data==catalog[Gear.Plate]||p.pickup.data==catalog[Gear.Case])return beat>=Beat.Components;
                return true;
            default:return true;
        }
    }
    Target Closest()
    {
        Target best=null;float bestScore=float.MinValue;
        Target nearbyItem=null;float itemScore=float.MinValue;
        foreach(var p in points)
        {
            if(!Available(p))continue;
            Vector3 ray=p.Position-eyes.transform.position;
            if(p.use==Use.Pickup)
            {
                if(Physics.ComputePenetration(p.pickupRange,p.t.position,p.t.rotation,
                    playerCapsule,player.transform.position,player.transform.rotation,out _,out _))
                {
                    float priority=Vector3.Dot(eyes.transform.forward,ray.normalized)-ray.magnitude*.5f;
                    if(priority>itemScore){nearbyItem=p;itemScore=priority;}
                }
                continue;
            }
            if(ray.magnitude>2.85f)continue;
            float dot=Vector3.Dot(eyes.transform.forward,ray.normalized);
            if(dot<.42f)continue;
            if(Physics.Raycast(eyes.transform.position,ray.normalized,out var hit,Mathf.Max(0,ray.magnitude-.32f),~0,QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(p.t) && hit.transform!=p.t && !p.t.IsChildOf(hit.transform)
                && hit.rigidbody!=body)continue;
            float score=dot*3-ray.magnitude*.35f;
            if(score>bestScore){best=p;bestScore=score;}
        }
        return nearbyItem??best;
    }
    void Interact(Target p)
    {
        switch(p.use)
        {
            case Use.Pickup:
                if(Store(p.pickup))Say(p.pickup.data.name+" stowed."+(p.pickup.data==catalog[Gear.Torch]?"  F  ·  Flashlight":""));
                break;
            case Use.Hide:
                StartCoroutine(MoveThroughCover(p,true));
                break;
            case Use.Note:Say("BOTH ZONES VENT TOGETHER. Manual purge requires the operator to hold the release in the airlock.",7);break;
            case Use.Panel:
                if(beat==Beat.Inspect){beat=Beat.Nasa;radio.clip=ring;radio.loop=true;radio.Play();}
                else if(beat==Beat.Install&&Has(Gear.Jumper)){Consume(Gear.Jumper);StartCoroutine(FirstRepair());}
                else if(beat==Beat.Recover){var j=SpawnItem(Gear.Jumper,p.Position);if(Store(j)){beat=Beat.Components;LampState(indicatorPower,false);}else{points.RemoveAll(t=>t.pickup==j);Destroy(j.gameObject);}}
                else Say(beat==Beat.Board?"CABIN OCCUPIED  ·  Manual purge available.":"Airlock interlock engaged. "+Objective(),4);
                break;
            case Use.Workbench:
                if(beat==Beat.Parts&&Has(Gear.Wire)&&Has(Gear.Clips)){Craft(Gear.Wire,Gear.Clips,Gear.Jumper);beat=Beat.Install;Say("Power jumper assembled.");}
                else if(beat==Beat.Components&&Has(Gear.Plate)&&Has(Gear.Case)){Craft(Gear.Plate,Gear.Case,Gear.Block);beat=Beat.Arm;stalker.Noise(p.Position,16);Say("Contact block live. The test buzzer is carrying down the corridor.",6);}
                else Say(Objective());
                break;
            case Use.Valve:StartCoroutine(Equalize());break;
            case Use.Test:StartCoroutine(Failure());break;
            case Use.Emergency:
                if(Has(Gear.Jumper)&&Has(Gear.Block)){Consume(Gear.Jumper);Consume(Gear.Block);StartCoroutine(OpenPod());}
                else Say("Bring the jumper and the contact block.");
                break;
            case Use.Board:StartCoroutine(Ending(false));break;
        }
    }
    void LockPlayer()
    {
        player.enabled=false;wasKinematic=body.isKinematic;
        if(!body.isKinematic)body.linearVelocity=Vector3.zero;
        body.isKinematic=true;
    }
    void UnlockPlayer(Vector3 pos)
    {
        body.position=pos;body.isKinematic=wasKinematic;player.enabled=true;
    }
    Vector3 outsideEye;
    Quaternion outsideLook;
    Vector2 coverLook;
    bool inDrum, inventoryWasEnabled;

    void LookFromCover()
    {
        if(Mouse.current == null) return;
        Vector2 delta = Mouse.current.delta.ReadValue() * (player.mouseSensitivity * .1f);
        float limit = inDrum ? 145 : 55;
        coverLook.x = Mathf.Clamp(coverLook.x + delta.x, -limit, limit);
        coverLook.y = Mathf.Clamp(coverLook.y - delta.y, -40, inDrum ? 16 : 30);
        eyes.transform.rotation = shelter.t.rotation * Quaternion.Euler(coverLook.y, coverLook.x, 0);
    }

    IEnumerator MoveThroughCover(Target target, bool entering)
    {
        busy = true;
        var seat = target.t;
        if(entering)
        {
            shelter = target;
            inDrum = seat.GetComponent<CapsuleCollider>() != null;
            outside = body.position;
            outsideEye = eyes.transform.position;
            outsideLook = eyes.transform.rotation;
            coverLook = new Vector2(inDrum ? 0 : 35,0);
            LockPlayer();
            hadContacts = body.detectCollisions;
            body.detectCollisions = false;
            inventoryWasEnabled = bag.enabled;
            bag.enabled = false;
            hidden = stalker.Hidden = true;
        }
        Transform door = null;
        if(!inDrum)
            foreach(var node in seat.GetComponentsInChildren<Transform>())
                if(node.name == "door"){door = node; break;}
        Vector3 innerEye = seat.TransformPoint(new Vector3(inDrum ? 0 : .32f, inDrum ? 1.60f : 1.65f, inDrum ? 0 : .31f));
        Vector3 entryEye = seat.TransformPoint(new Vector3(.24f,1.52f,.95f));
        Vector3 startEye = eyes.transform.position;
        Quaternion startLook = eyes.transform.rotation;
        float duration = inDrum ? .95f : .85f;
        for(float elapsed = 0; ; elapsed += Time.deltaTime)
        {
            float phase = Mathf.Clamp01(elapsed / duration);
            float path = entering ? phase : 1 - phase;
            float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.16f,.83f,path));
            float arc = Mathf.Sin(Mathf.PI * travel);
            if(door)
            {
                float angle = path < .42f ? Mathf.Lerp(0,-100,Mathf.SmoothStep(0,1,path/.42f))
                    : Mathf.Lerp(-100,-29,Mathf.SmoothStep(0,1,(path-.42f)/.58f));
                door.localRotation = Quaternion.Euler(0,angle,0);
            }
            player.transform.position = Vector3.Lerp(outside,seat.position,travel);
            float blend = entering ? travel : 1-travel;
            Vector3 eyePath = inDrum
                ? Vector3.Lerp(startEye,entering ? innerEye : outsideEye,blend) + Vector3.up*arc*.64f
                : travel < .5f ? Vector3.Lerp(outsideEye,entryEye,travel*2)
                               : Vector3.Lerp(entryEye,innerEye,(travel-.5f)*2);
            eyes.transform.SetPositionAndRotation(eyePath,
                Quaternion.Slerp(startLook,entering ? seat.rotation * Quaternion.Euler(0,coverLook.x,0) : outsideLook,blend));
            if(phase >= 1) break;
            yield return null;
        }
        if(!entering)
        {
            UnlockPlayer(outside);
            body.detectCollisions = hadContacts;
            bag.enabled = inventoryWasEnabled;
            hidden = stalker.Hidden = false;
            shelter = focus = null;
        }
        busy = false;
    }
    void Hit()
    {
        if(busy||hidden)return;
        bool lethal=++wounds>=3;
        stalker.Strike(lethal);
        hurtUntil=Time.time+.55f;
        effects.PlayOneShot(knock);
        if(lethal){StartCoroutine(Death(false));return;}
        Say(wounds==1?"Suit torn. Two hits remaining.":"Critical breach. One more hit will kill you.");
    }

    sealed class Blackout
    {
        public Vector3 position, insulation;
        public float charge;
        public bool lightOn;
        public readonly List<Gear> inventory=new List<Gear>();
        public readonly Dictionary<Gear,Vector3> loose=new Dictionary<Gear,Vector3>();
    }
    Blackout blackoutSave;
    static Blackout resumeAfterDeath;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetResume(){resumeAfterDeath=null;}

    void SaveBlackout(Vector3 position)
    {
        blackoutSave=new Blackout{position=position,insulation=strip.position,charge=battery,lightOn=torch.enabled};
        foreach(var slot in bag.inv)
            if(slot) foreach(var pair in catalog)
                if(slot.data==pair.Value) blackoutSave.inventory.Add(pair.Key);
        foreach(var target in points)
            if(target.pickup && target.t.gameObject.activeSelf)
                foreach(var pair in catalog)
                    if(target.pickup.data==pair.Value) blackoutSave.loose[pair.Key]=target.t.position;
    }

    IEnumerator RestoreBlackout()
    {
        busy=true;beat=Beat.Recover;boss.enabled=false;
        LockPlayer();bag.enabled=false;
        body.position=blackoutSave.position;
        cable.gameObject.SetActive(false);jam.gameObject.SetActive(false);
        valve.localRotation=Quaternion.Euler(0,0,270);
        LampState(indicatorPressure,true);
        strip.position=blackoutSave.insulation;strip.gameObject.SetActive(true);
        foreach(var lamp in legacyLights.GetComponentsInChildren<Light>(true))
            if(lamp.name!="Window daylight") lamp.enabled=false;
        DarkenShip();
        foreach(var target in points)
        {
            if(!target.pickup) continue;
            foreach(var pair in catalog)
            {
                if(pair.Value!=target.pickup.data) continue;
                bool loose=blackoutSave.loose.TryGetValue(pair.Key,out var at);
                target.t.gameObject.SetActive(loose);
                if(loose)target.t.position=at;
            }
        }
        foreach(var gear in blackoutSave.inventory)
        {
            var target=points.Find(p=>p.pickup && p.pickup.data==catalog[gear]);
            if(target!=null)Store(target.pickup);
        }
        battery=blackoutSave.charge;torch.enabled=blackoutSave.lightOn;
        while(!stalker.GridReady)yield return null;
        UnlockPlayer(blackoutSave.position);bag.enabled=true;
        stalker.Hunt(rotor.parent.position+new Vector3(-4,0,1.5f));busy=false;
        Say("Checkpoint restored. Recover the jumper from the airlock.",5);
    }

    float blackoutFade;
    IEnumerator AttackView(bool bite)
    {
        stalker.StopHunt();
        var monster=stalker.transform;
        var creature=stalker.Adult;
        creature.LookAround(0);
        var camera=eyes.transform;
        var start=camera.position;
        var rotation=camera.rotation;
        var toward=Vector3.ProjectOnPlane(start-monster.position,Vector3.up);
        if(toward.sqrMagnitude>.001f)monster.forward=toward.normalized;
        var origin=monster.position;
        // The suit lamp briefly illuminates the attacker even on the unpowered deck.
        var flash=camera.gameObject.AddComponent<Light>();
        flash.type=LightType.Point;flash.range=3;flash.intensity=2.1f;
        flash.color=new Color(1,.71f,.61f);
        float duration=bite?1.65f:1.25f;
        for(float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
        {
            float t=elapsed/duration;
            float strike=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,.83f,t));
            Vector3 front=monster.forward;
            if(bite)
            {
                float opening=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.09f,.94f,t));
                creature.Pose(opening,0);
                monster.position=origin+front*(strike*.55f);
            }
            else creature.Pose(0,Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.18f,.82f,t)));
            Vector3 target=bite?creature.Mouth:creature.Face;
            Vector3 view=bite?Vector3.Lerp(start,target+front*.07f,strike):
                start + Vector3.down*(strike*.75f)+monster.right*(strike*.24f);
            Vector3 sight=target-view;
            Quaternion aim=sight.sqrMagnitude>.00001f?Quaternion.LookRotation(sight):camera.rotation;
            camera.SetPositionAndRotation(view,Quaternion.Slerp(rotation,aim,Mathf.Clamp01(t*4))
                *Quaternion.Euler(0,0,bite?0:strike*28));
            blackoutFade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(bite?.76f:.68f,.92f,t));
            yield return null;
        }
        creature.Pose(0,0);Destroy(flash);blackoutFade=1;
    }

    IEnumerator Death(bool bite)
    {
        busy=true;dialog=null;focus=null;bag.enabled=false;LockPlayer();
        yield return AttackView(bite);
        yield return new WaitForSeconds(.6f);
        resumeAfterDeath=blackoutSave;
        yield return SceneManager.LoadSceneAsync(gameObject.scene.path);
    }
    void LampState(Transform t,bool lit)=>t.GetComponent<Renderer>().sharedMaterial=lit?art.green:art.red;
    void Say(string text,float seconds=3.5f){notice=text;noticeUntil=Time.time+seconds;}
    void OnDestroy(){if(art!=null)art.Dispose();foreach(var a in assets)if(a)Destroy(a);}
}

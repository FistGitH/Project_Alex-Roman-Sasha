using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public sealed class CarDynamics : MonoBehaviour
{
    Car car;
    Rigidbody body;
    Camera view;
    Vector2 orbit;
    float boost=1, brake;
    readonly Light[] front=new Light[2];
    readonly Light[] rear=new Light[2];
    readonly TrailRenderer[] tracks=new TrailRenderer[2];
    readonly ParticleSystem[] smoke=new ParticleSystem[2];
    Material rubber, vapour;

    void Start()
    {
        car=GetComponent<Car>();
        body=GetComponent<Rigidbody>();
        view=GetComponentInChildren<Camera>(true);
        rubber=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        rubber.SetColor("_BaseColor",new Color(.06f,.055f,.05f));
        vapour=new Material(Shader.Find("Sprites/Default"));
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var beam=front[i]=new GameObject("Low beam").AddComponent<Light>();
            beam.transform.SetParent(transform,false);
            beam.transform.localPosition=new Vector3(side*1.16f,-.04f,3.8f);
            beam.transform.localRotation=Quaternion.Euler(6,side*5,0);
            beam.type=LightType.Spot;
            beam.color=new Color(1,.95f,.84f);
            beam.range=48;beam.spotAngle=51;beam.innerSpotAngle=24;
            beam.intensity=0;
            var t=new GameObject("Brake lamp").transform;
            t.SetParent(transform,false);
            t.localPosition=new Vector3(side*1.14f,.02f,-3.78f);
            var lamp=rear[i]=t.gameObject.AddComponent<Light>();
            lamp.color=Color.red;lamp.range=2.2f;
            var strip=new GameObject("Tyre rubber").AddComponent<TrailRenderer>();
            strip.transform.SetParent(transform,false);
            strip.transform.localPosition=new Vector3(side*1.43f,-1.23f,-2.27f);
            strip.time=300;strip.widthMultiplier=.265f;strip.minVertexDistance=.24f;
            strip.alignment=LineAlignment.TransformZ;strip.transform.localRotation=Quaternion.Euler(-90,0,0);
            strip.sharedMaterial=rubber;strip.emitting=false;strip.shadowCastingMode=ShadowCastingMode.Off;
            tracks[i]=strip;
            var puff=smoke[i]=new GameObject("Road mist").AddComponent<ParticleSystem>();
            puff.transform.SetParent(transform,false);
            puff.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=puff.main;main.startLifetime=.58f;main.startSpeed=.68f;main.startSize=.32f;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=new Color(.8f,.86f,.91f,.08f);
            var emission=puff.emission;emission.enabled=false;
            var shape=puff.shape;shape.enabled=false;
            puff.GetComponent<ParticleSystemRenderer>().sharedMaterial=vapour;
        }
    }

    void FixedUpdate()
    {
        if(!car.HasDriver||body.isKinematic||Keyboard.current==null)return;
        var k=Keyboard.current;
        bool stop=k.spaceKey.isPressed;
        bool nitro=!stop && k.shiftKey.isPressed && k.wKey.isPressed && boost>0;
        boost=Mathf.Clamp01(boost+Time.fixedDeltaTime*(nitro?-.33f:k.shiftKey.isPressed?0:.1f));
        var flat=Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up);
        if(stop)body.AddForce(-Vector3.ClampMagnitude(flat/Time.fixedDeltaTime,13f),ForceMode.Acceleration);
        else if(nitro)body.AddForce(transform.forward*8,ForceMode.Acceleration);
        brake=stop||k.sKey.isPressed||flat.magnitude<.15f?1:0;
        for(int i=0;i<2;i++){
            bool skid=stop && flat.magnitude>4;
            if(skid && Physics.Raycast(tracks[i].transform.position+Vector3.up*.25f,Vector3.down,out var hit,.7f,~0,QueryTriggerInteraction.Ignore))
                tracks[i].transform.position=hit.point+Vector3.up*.018f;
            tracks[i].emitting=skid;
            if(skid||nitro){
                smoke[i].transform.localPosition=skid?new Vector3((i*2-1)*1.43f,-1.12f,-2.4f):new Vector3((i*2-1)*.86f,-.79f,-3.9f);
                smoke[i].transform.rotation=Quaternion.LookRotation(Vector3.up-transform.forward);
                smoke[i].Emit(1);
            }
        }
    }

    int signal;
    float startHeading,started;
    bool blink,radio=true;
    AudioSource relay;

    void Signals()
    {
        var keys=Keyboard.current;
        if(!car.HasDriver || body.isKinematic){signal=0;blink=false;return;}
        if(keys==null || CampaignPause.Open)return;
        if(keys.mKey.wasPressedThisFrame){
            var menu=FindFirstObjectByType<CampaignPause>();
            if(menu)radio=menu.ToggleRadio();
        }
        int request=keys.zKey.wasPressedThisFrame?-1:keys.xKey.wasPressedThisFrame?1:keys.hKey.wasPressedThisFrame?2:0;
        if(request!=0){
            signal=request==signal?0:request;
            startHeading=transform.eulerAngles.y;
            started=Time.time;
        }
        if(signal!=2 && (signal*Mathf.DeltaAngle(startHeading,transform.eulerAngles.y)>68 || Time.time-started>20))signal=0;
        bool on=signal!=0 && (Time.time-started)%.74f<.37f;
        if(on && !blink){
            if(!relay){
                relay=gameObject.AddComponent<AudioSource>();
                relay.playOnAwake=false;
                relay.clip=Resources.Load<CampaignArt>("CampaignArt").relaySound;
            }
            if(relay.clip)relay.PlayOneShot(relay.clip,.14f);
        }
        blink=on;
    }

    void LateUpdate()
    {
        if(!view)return;
        Signals();
        for(int i=0;i<2;i++){
            front[i].intensity=car.HasDriver?CoastalSkyLighting.Dusk*135:0;
            bool lit=blink && (signal==2 || signal==2*i-1);
            rear[i].color=lit?new Color(1,.38f,.016f):Color.red;
            rear[i].intensity=lit?6:car.HasDriver?brake*4.5f:0;
            if(!car.HasDriver||body.isKinematic)tracks[i].emitting=false;
        }
        if(!car.HasDriver||car.Cockpit||body.isKinematic||Time.timeScale<=0){orbit=Vector2.zero;return;}
        var m=Mouse.current;
        if(m!=null && m.rightButton.isPressed){
            orbit+=Vector2.Scale(m.delta.ReadValue(),new Vector2(.16f,-.14f));
            orbit.y=Mathf.Clamp(orbit.y,-9,45);
        }else orbit=Vector2.Lerp(orbit,Vector2.zero,1-Mathf.Exp(-7*Time.deltaTime));
        var focus=transform.position+transform.up*.8f;
        Vector3 arm=Quaternion.Euler(orbit.y+14,transform.eulerAngles.y+orbit.x,0)*Vector3.back;
        float range=8.7f;
        if(Physics.SphereCast(focus,.2f,arm,out var hit,range,~0,QueryTriggerInteraction.Ignore)&&hit.rigidbody!=body)
            range=Mathf.Max(1,hit.distance-.12f);
        view.transform.SetPositionAndRotation(focus+arm*range,Quaternion.LookRotation(-arm));
    }

    void OnGUI(){
        if(CampaignPause.Open)return;
        if(!car || !car.HasDriver || body.isKinematic)return;
        float x=car.Cockpit?Screen.width*.5f-72:Screen.width-165;
        var old=GUI.color;
        if(blink)GUI.color=new Color(1,.65f,.14f);
        string indicator=signal==2?"<   >":signal<0?"<":signal>0?">":"Z / X / H";
        CampaignText.Box(new Rect(x,Screen.height-120,144,26),indicator+"    M "+(radio?"ON":"OFF"));
        GUI.color=old;
        if(car.SpeedKmh>80)GUI.color=new Color(1,.38f,.25f);
        CampaignText.Box(new Rect(x,Screen.height-93,144,61),$"{car.SpeedKmh:0} km/h   /   80\nNITRO   {boost:P0}\nSHIFT   +   W");
        GUI.color=old;
    }
    void OnDestroy(){if(rubber)Destroy(rubber);if(vapour)Destroy(vapour);}
}
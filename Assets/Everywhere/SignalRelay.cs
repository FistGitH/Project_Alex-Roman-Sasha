using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// A side channel, independent of mission gates and the player's inventory.
public sealed class SignalRelay : MonoBehaviour
{
#if ABYSS_DEMO
    const string KeyName="Demo.ReturnSignal";
#else
    static string KeyName=>CampaignSave.Key("Campaign.ReturnSignal");
#endif
    public static void ResetRun()=>PlayerPrefs.DeleteKey(KeyName);
    int flags,stage;
    Movement actor;
    CampaignScene scene;
    ShipStalker hunter;
    ShipChapter chapter;
    PropHandling props;
    readonly List<Renderer> sites=new();
    Renderer focus;
    float progress,nextUse,receiptUntil,armedUntil;
    string receipt;
    bool latched;
    ParticleSystem sparks;
    Material sparkFinish;
    AudioSource arc;
    Light breakerLight;
    float arcTime,scheduled;
    readonly List<Light> serviceLights=new();
    readonly List<float> watts=new();
    void OnDestroy(){
        if(sparkFinish)Destroy(sparkFinish);
    }

    void InstallBreaker(){
        if(sites.Count==0)return;
        var art=Resources.Load<CampaignArt>("CampaignArt");
        var node=new GameObject("Damaged relay");
        node.transform.SetParent(transform,false);
        node.transform.position=sites[0].bounds.center;
        sparks=node.AddComponent<ParticleSystem>();
        sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=sparks.main;
        main.startSize=new ParticleSystem.MinMaxCurve(.014f,.038f);
        main.startLifetime=new ParticleSystem.MinMaxCurve(.12f,.46f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.75f,2.4f);
        main.gravityModifier=.82f;
        main.startColor=new Color(1,.66f,.29f,.95f);
        var shape=sparks.shape;
        shape.shapeType=ParticleSystemShapeType.Sphere;
        shape.radius=.085f;
        var emission=sparks.emission;emission.rateOverTime=0;
        var r=sparks.GetComponent<ParticleSystemRenderer>();
        sparkFinish=new Material(Resources.Load<Shader>("AtmosphereMotes")){mainTexture=art.airborne};
        r.sharedMaterial=sparkFinish;
        r.renderMode=ParticleSystemRenderMode.Stretch;
        r.velocityScale=.025f;
        r.lengthScale=1.8f;
        sparks.Play();
        arc=node.AddComponent<AudioSource>();
        arc.clip=art.relaySound;
        arc.spatialBlend=1;arc.minDistance=1;arc.maxDistance=10;
        arc.rolloffMode=AudioRolloffMode.Linear;
        arc.volume=.24f;AcousticPath.Bind(arc);
        breakerLight=node.AddComponent<Light>();
        breakerLight.color=new Color(.39f,.68f,1);
        breakerLight.range=2.6f;
        breakerLight.intensity=0;
        breakerLight.shadows=LightShadows.None;
        foreach(var lamp in GetComponentsInChildren<Light>())
            if(lamp.name=="Service downlight" && (lamp.transform.position-node.transform.position).sqrMagnitude<100){
                serviceLights.Add(lamp);watts.Add(lamp.intensity);
            }
        scheduled=Time.time+3;
        arcTime=-10;
    }

    void Breaker(){
        if(!breakerLight)return;
        if(Time.time>=scheduled && (flags&2)==0 &&
            Vector3.Distance(actor.transform.position,breakerLight.transform.position)<10){
            arcTime=Time.time;
            scheduled=arcTime+Random.Range(10f,19f);
            CampaignPause.Describe("Electrical arcing",breakerLight.transform.position,10);
            arc.Play();
            sparks.Emit(16);
        }
        float envelope=Mathf.Clamp01(1-(Time.time-arcTime)/.74f);
        breakerLight.intensity=CampaignPause.Sway ? envelope*envelope*2.7f:0;
        for(int i=0;i<serviceLights.Count;i++)
            if(serviceLights[i])serviceLights[i].intensity=watts[i]*(1-.48f*envelope);
    }
    AudioSource playback;
    GUIStyle text;
    public int SiteCount=>sites.Count;

    IEnumerator Start(){
        scene=GetComponent<CampaignScene>();
        actor=FindFirstObjectByType<Movement>();
        flags=PlayerPrefs.GetInt(KeyName,0)&3;
        stage=gameObject.scene.name switch {"Office_Scene"=>1,"UnderWaterBase_Scene"=>2,_=>3};
        yield return null;
        yield return null;
        if(!actor || !actor.View)yield break;
        props=actor.View.GetComponent<PropHandling>();
        if(stage==1){
            foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if(t.name=="new_monitor(Clone)")AddSite(t);
        }else if(stage==2){
            foreach(string name in new[]{"Panel","Switchboard"}){
                var root=transform.Find(name);
                if(root)AddSite(root);
            }
        }else{
            chapter=FindFirstObjectByType<ShipChapter>();
            hunter=FindFirstObjectByType<ShipStalker>();
            if(!chapter)yield break;
            foreach(var r in chapter.GetComponentsInChildren<MeshRenderer>())
                foreach(var m in r.sharedMaterials)
                    if(m && m.name.Contains("MONITORSCREEN")){sites.Add(r);break;}
        }
        if(stage==2)InstallBreaker();
        playback=new GameObject("Signal relay speaker").AddComponent<AudioSource>();
        playback.transform.SetParent(transform,false);
        playback.playOnAwake=false;
        playback.spatialBlend=1;
        playback.minDistance=2;
        playback.maxDistance=28;
        playback.dopplerLevel=0;
        playback.rolloffMode=AudioRolloffMode.Linear;
        playback.volume=.71f;AcousticPath.Bind(playback);
        playback.outputAudioMixerGroup=Resources.Load<CampaignArt>("CampaignArt").phoneBus;
    }

    void AddSite(Transform root){
        Renderer best=null;
        foreach(var part in root.GetComponentsInChildren<MeshRenderer>())
            if(!best || part.bounds.size.sqrMagnitude>best.bounds.size.sqrMagnitude)best=part;
        if(best)sites.Add(best);
    }

    Renderer Target(){
        var view=actor.View.transform;
        Renderer best=null;
        float score=.926f;
        foreach(var r in sites){
            if(!r || !r.enabled || !r.gameObject.activeInHierarchy)continue;
            var ray=r.bounds.center-view.position;
            if(ray.sqrMagnitude>9)continue;
            float dot=Vector3.Dot(ray.normalized,view.forward);
            if(dot<=score)continue;
            if(Physics.Raycast(view.position,ray.normalized,out var wall,ray.magnitude-.1f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                !wall.transform.IsChildOf(r.transform) && !r.transform.IsChildOf(wall.transform) &&
                r.bounds.SqrDistance(wall.point)>.028f)continue;
            best=r;score=dot;
        }
        return best;
    }

    void Update(){
        if(!playback || !actor || Time.timeScale<=0)return;
        if(stage==2)Breaker();
        if(armedUntil>0 && Time.time>=armedUntil){
            armedUntil=0;
            if(hunter && hunter.Hunting){
                playback.Play();
                hunter.InvestigatePlayback(playback.transform.position,flags==3?7:4);
            }
        }
        bool held=Keyboard.current?.bKey.isPressed==true || Gamepad.current?.rightShoulder.isPressed==true;
        if(!held)latched=false;
        bool free=actor.OnFoot && !actor.MorningBusy && !ScenePassage.Busy && (!props || !props.Held) &&
            (!chapter || chapter.CanInspect) && Time.time>=receiptUntil;
        var target=free?Target():null;
        if(focus!=target){focus=target;progress=0;}
        if(!focus)return;
        FocusLine.Offer(focus.transform,2);
        if(latched || Time.time<nextUse || (stage==3 && (!hunter || !hunter.Hunting)))return;
        progress=Mathf.MoveTowards(progress,held?1:0,Time.deltaTime*(held?.76f:2));
        if(progress<1)return;
        latched=true;
        progress=0;
        Activate(focus.bounds.center);
    }

    void Activate(Vector3 point){
        receiptUntil=Time.time+4;
        if(stage==3){
            playback.transform.position=point;
            playback.clip=CampaignVoice.Clip("lure");
            playback.pitch=1.05f;
            armedUntil=Time.time+4;
            nextUse=Time.time+(flags==3?28:46);
            receipt="Relay armed. Move away.";
            return;
        }
        if(Vector3.Distance(actor.View.transform.position,point)<1.6f)
            FieldHands.Reach(point,.55f,true);
        flags|=stage;
        PlayerPrefs.SetInt(KeyName,flags);
        PlayerPrefs.Save();
        scene.Pulse(stage==1?1:.76f,.19f);
        receipt=stage==1?"Three pulses. Compare with a station panel.":
            flags==3?"Signal matched. Extended decoy unlocked.":"Signal copied. Missing office sample.";
    }

    void OnGUI(){
        if(Time.timeScale<=0 || !actor || ScenePassage.Busy)return;
        bool message=Time.time<receiptUntil;
        if(!message && !focus)return;
        string hint=message?receipt:Time.time<nextUse?"Relay cooling down":
            stage==3 && (!hunter || !hunter.Hunting)?"Receiver offline":
            stage==3?"Hold B to arm a delayed decoy":stage==1?"Hold B to sample the sonar":"Hold B to read the relay";
        if(text==null)text=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,normal={textColor=HorrorUI.Paper}};
        text.fontSize=Mathf.Clamp(Screen.height/46,12,24);
        string label=CampaignText.T(hint);
        if(Gamepad.current!=null && Keyboard.current==null)label=label.Replace(" B "," RB ");
        if(!message && Time.time<nextUse)label+="   "+Mathf.CeilToInt(nextUse-Time.time)+" s";
        if(armedUntil>Time.time)label+="   "+Mathf.CeilToInt(armedUntil-Time.time)+" s";
        var content=new GUIContent(label);
        while(text.fontSize>10 && text.CalcSize(content).x>Screen.width*.8f)text.fontSize--;
        float width=Mathf.Min(Screen.width*.92f,Mathf.Max(260,text.CalcSize(content).x+54));
        var panel=new Rect((Screen.width-width)*.5f,Screen.height*.595f,width,text.fontSize+44);
        HorrorUI.DrawFrame(panel);
        GUI.Label(new Rect(panel.x,panel.y+4,width,panel.height-22),content,text);
        var old=GUI.color;
        for(int i=0;i<48;i++){
            float phase=(i+.5f)/48;
            float h=(phase<.13f || phase>.19f && phase<.32f || phase>.42f && phase<.9f)?
                4+8*Mathf.Abs(Mathf.Sin(i*.78f+Time.time*4)):2;
            GUI.color=message || phase<=progress?HorrorUI.Signal:new Color(.24f,.37f,.41f);
            GUI.DrawTexture(new Rect(panel.x+18+i*(width-36)/48,panel.yMax-14-h*.5f,(width-36)/48*.58f,h),Texture2D.whiteTexture);
        }
        GUI.color=old;
    }
}

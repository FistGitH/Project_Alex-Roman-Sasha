using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class ShipChapter
{
    [SerializeField] Shader marksShader;
    [SerializeField] GameObject armsModel,medicalModel,toolsModel;
    [SerializeField] Texture2D armAlbedo,handAlbedo,bandageMap,kitMap,bloodMask,prints,smears;
    [SerializeField] Texture2D[] toolMaps;
    [SerializeField] AudioClip heartSound,hurtA,hurtB,lastBreath,lockerSound,heavyStep,clothSound,relaySound;
    AudioSource pulse;
    AudioLowPassFilter low;
    AudioHighPassFilter high;
    Vector3 normalSpeed;
    float bloodTime, inputLock;
    bool lampSwitch;
    const float MaxCharge=150;
    readonly HashSet<Transform> openedDrums=new HashSet<Transform>();
    readonly Dictionary<Texture2D,Material> finishes=new Dictionary<Texture2D,Material>();

    Material Finish(Texture2D tex)
    {
        if(!tex)return art.steel;
        if(finishes.TryGetValue(tex,out var mat))return mat;
        mat=new Material(art.steel);
        mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",tex);
        finishes.Add(tex,mat);assets.Add(mat);return mat;
    }
    static Transform Child(GameObject source,string name)
    {
        foreach(var node in source.GetComponentsInChildren<Transform>(true))
            if(node.name==name)return node;
        return null;
    }
    Transform Prop(Transform parent,GameObject source,string part,Texture2D tex,float length,Vector3 foot)
    {
        if(!source)return null;
        var shape=Child(source,part);
        if(!shape)return null;
        var copy=art.FitModel(parent,shape.gameObject,Vector3.one*length,foot,true);
        foreach(var renderer in copy.GetComponentsInChildren<Renderer>())
        {
            var slots=renderer.sharedMaterials;
            for(int i=0;i<slots.Length;i++)slots[i]=Finish(tex);
            renderer.sharedMaterials=slots;
        }
        return copy;
    }
    void DressStation(Transform station,string room,float top)
    {
        if(room=="MEDBAY" || room=="SECURITY" || room=="LIFE SUPPORT")
        {
            // Reserve a separate top surface on the existing cabinet or desk.
            var kit=Prop(station,medicalModel,"First_Aid_Kit",kitMap,.48f,new Vector3(-.25f,top,0));
            var pos=station.TransformPoint(new Vector3(.26f,top+.025f,0));
            SpawnItem(Gear.Bandage,pos);
            if(room=="MEDBAY" && kit)
                SpawnItem(Gear.Bandage,pos+station.forward*.18f);
        }
        if((room=="WORKSHOP" || room=="ENGINE" || room=="PARTS STORAGE") && toolMaps!=null)
        {
            int index=0;
            foreach(var map in toolMaps)
            {
                if(!map)continue;
                int group=index++%3;
                if(group!=(room=="WORKSHOP"?0:room=="ENGINE"?1:2))continue;
                string part=map.name.Replace("_LOD3_albedo","_lod3");
                Prop(station,toolsModel,part,map,.24f,new Vector3((index/3-1)*.31f,top,.26f));
            }
        }
    }
    bool Selected(Gear gear)=>bag && bag.SelectedItem && bag.SelectedItem.data==catalog[gear];
    void TaskLight(Vector3 worktop,Color tint)
    {
        // Attach the fitting to its own circuit: the housing, lens and light go dark together.
        float ceiling=3.0f;
        if(Physics.Raycast(worktop+Vector3.up*.25f,Vector3.up,out var roof,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            ceiling=roof.point.y-.06f;
        var unit=art.Group("Workstation downlight",Vector3.zero,poweredLights);
        unit.position=new Vector3(worktop.x,Mathf.Max(worktop.y+1.15f,ceiling),worktop.z);
        art.Box(unit,"Housing",Vector3.zero,new Vector3(.38f,.06f,.18f),art.rubber);
        var lens=new Material(art.ivory);
        lens.EnableKeyword("_EMISSION");lens.SetColor("_EmissionColor",tint*1.35f);assets.Add(lens);
        art.Box(unit,"Diffuser",Vector3.down*.038f,new Vector3(.31f,.02f,.13f),lens);
        var bulb=art.Group("Task beam",Vector3.down*.065f,unit);
        bulb.rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
        var lamp=bulb.gameObject.AddComponent<Light>();
        lamp.type=LightType.Spot;lamp.innerSpotAngle=45;lamp.spotAngle=85;lamp.range=4.2f;
        lamp.intensity=2.15f;lamp.color=tint;lamp.shadows=LightShadows.Soft;lamp.shadowStrength=.72f;
    }
    void Mark(Transform parent,Vector3 position,Vector2 size,Texture2D mask)
    {
        if(!marksShader || !mask)return;
        var mat=new Material(marksShader);mat.SetTexture("_Mask",mask);assets.Add(mat);
        art.Part(parent,"Contact marks",PrimitiveType.Quad,position,new Vector3(size.x,size.y,1),mat);
    }
    void InitSurvival()
    {
        normalSpeed=new Vector3(player.walkSpeed,player.runSpeed,player.crouchSpeed);
        var listener=eyes.GetComponentInChildren<AudioListener>()??FindFirstObjectByType<AudioListener>();
        if(listener){
            low=listener.gameObject.AddComponent<AudioLowPassFilter>();
            high=listener.gameObject.AddComponent<AudioHighPassFilter>();
            low.cutoffFrequency=2550;high.cutoffFrequency=320;low.enabled=high.enabled=false;
        }
        pulse=gameObject.AddComponent<AudioSource>();pulse.clip=heartSound;pulse.loop=true;
        pulse.bypassListenerEffects=true;pulse.volume=.55f;pulse.playOnAwake=false;
        torch.innerSpotAngle=27;torch.spotAngle=54;torch.range=22;torch.color=new Color(1,.94f,.83f);
        torch.shadowBias=.025f;torch.shadowNormalBias=.15f;
        foreach(var light in poweredLights.GetComponentsInChildren<Light>(true))
        {
            if(light.type!=LightType.Point && light.type!=LightType.Spot)continue;
            if(light.color.maxColorComponent-Mathf.Min(light.color.r,light.color.g,light.color.b)>.38f)continue;
            light.color=Color.Lerp(light.color,light.transform.position.z>0?new Color(.82f,.90f,1):new Color(1,.89f,.76f),.42f);
            if(light.type==LightType.Spot){light.shadows=LightShadows.Soft;light.shadowStrength=.8f;}
        }
        var kit = GameObject.Find("Crew equipment table");
        if(kit)TaskLight(kit.transform.position+Vector3.up*.92f,new Color(.72f,.89f,1));
        TaskLight(benchPosition,new Color(1,.86f,.69f));
        TaskLight(rotor.position,new Color(.83f,.90f,1));
        var medbay=transform.Find("MEDBAY | fittings");
        if(medbay)TaskLight(medbay.position+Vector3.up,new Color(.86f,.96f,1));
        Mark(airPanel,new Vector3(.13f,1.28f,.294f),new Vector2(.42f,.23f),prints);
        Mark(hatch,new Vector3(-.44f,1.35f,.078f),new Vector2(.62f,.72f),smears);
        stalker.SetFootsteps(heavyStep);
        BuildHands();
        InitOperations();InitAtmosphere();
    }
    void SuitUpdate()
    {
        bool full=System.Array.IndexOf(bag.inv,null)<0;
        float speed=(full?.89f:1)*Mathf.Max(.60f,1-wounds*.16f);
        player.walkSpeed=normalSpeed.x*speed;player.runSpeed=normalSpeed.y*speed;player.crouchSpeed=normalSpeed.z*speed;
        bool critical=wounds>=2 && wounds<3 && blackoutFade<.9f;
        if(low){low.enabled=high.enabled=critical;}
        if(critical && !pulse.isPlaying && heartSound)pulse.Play();
        if(!critical && pulse.isPlaying)pulse.Stop();
        bool equipped=Selected(Gear.Torch)||LeftTorch;
        if(LeftTorch && !busy && !hidden && Mouse.current!=null && Mouse.current.rightButton.wasPressedThisFrame && battery>0)lampSwitch=!lampSwitch;
        if(!equipped)lampSwitch=false;
        bool click=!busy && !hidden && Time.time>=inputLock && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame;
        if(click)UseSelectedItem();
        if(equipped && !busy && Keyboard.current.rKey.wasPressedThisFrame && Has(Gear.Cell) && battery<MaxCharge){
            Consume(Gear.Cell);battery=MaxCharge;Say("Fresh battery fitted.");
        }
        if(lampSwitch){
            battery=Mathf.Max(0,battery-Time.deltaTime);
            if(battery<=0){lampSwitch=false;Say("Flashlight empty. Select it and press R with a spare battery.");}
        }
        torch.enabled=lampSwitch;
        torch.intensity=battery<MaxCharge*.15f && Mathf.PerlinNoise(Time.time*11,1.3f)>.56f?1.1f:5.5f;
    }
    void UseSelectedItem()
    {
        if(Selected(Gear.Torch) && battery>0){lampSwitch=!lampSwitch;effects.PlayOneShot(relaySound,.18f);}
        else if(Selected(Gear.Bandage) && wounds>0)StartCoroutine(DressWound());
    }
    System.Collections.IEnumerator DressWound()
    {
        inputLock=Time.time+1.35f;
        var roll=bag.SelectedItem;
        Reach(eyes.transform.TransformPoint(new Vector3(-.06f,-.21f,.31f)),1.1f,true);
        effects.PlayOneShot(clothSound,.55f);
        yield return new WaitForSeconds(.85f);
        if(!roll || !Selected(Gear.Bandage) || busy || wounds==0)yield break;
        bag.it_remove(roll,1);
        wounds--;bleedingUntil=0;bloodTime=Time.time-2;Say("Bandage applied.");
    }
    void DrawInjury(float w,float h)
    {
        float blood=Mathf.Max(wounds>=2?.40f:0,Mathf.Clamp01(1-(Time.time-bloodTime)/4f)*.78f);
        if(blood>0 && bloodMask){
            Color old=GUI.color;GUI.color=new Color(.55f,.08f,.055f,blood);
            GUI.DrawTexture(new Rect(-w*.17f,h*.27f,w*.40f,h*.85f),bloodMask);
            GUI.DrawTexture(new Rect(w*1.12f,-h*.16f,-w*.31f,h*.83f),bloodMask);
            GUI.color=old;
        }
        if(Selected(Gear.Torch)||LeftTorch)InstrumentPanel(new Rect(w-274,h-67,254,46),"FLASHLIGHT   "+Mathf.CeilToInt(100*battery/MaxCharge)+(LeftTorch?"%   [RMB]":"%   [LMB]"));
        else if(Selected(Gear.Bandage))InstrumentPanel(new Rect(w-274,h-67,254,46),"BANDAGE   [LMB] Apply");
    }
}

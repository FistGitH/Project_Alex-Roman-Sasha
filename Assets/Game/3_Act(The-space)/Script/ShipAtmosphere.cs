using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class ShipChapter
{
    [SerializeField] GameObject corridorDoor;
    [SerializeField] Material tableTop,trimMaterial,exteriorGlass;
    [SerializeField] Texture2D lunarSurface;
    readonly RaycastHit[] glareHits = new RaycastHit[48];
    sealed class Hatch
    {
        public Transform root;public Animator animator;public GameObject bolt;public bool open;
    }
    readonly List<Hatch> hatches=new List<Hatch>();
    readonly List<Transform> strands=new List<Transform>();
    readonly List<Quaternion> wireRest=new List<Quaternion>();
    readonly List<Vector3> strandCenters=new List<Vector3>();
    readonly List<Vector2> swayState=new List<Vector2>();
    SpriteRenderer condensation;
    float nextExhale, fogAge;
    void BreathOnGlass(float t){
        if(condensation && condensation.enabled){
            fogAge+=Time.deltaTime;
            float amount=Mathf.SmoothStep(0,1,fogAge/.52f)*(1-Mathf.SmoothStep(0,1,(fogAge-.55f)/2.3f));
            condensation.color=new Color(.69f,.82f,.89f,amount*.28f);
            condensation.transform.localScale=Vector3.one*(.19f+.095f*Mathf.Min(1,fogAge));
            if(fogAge>2.85f)condensation.enabled=false;
        }
        if(t<nextExhale || hidden || busy)return;
        nextExhale=t+.15f;
        var view=eyes.transform;
        var origin=view.position-view.up*.073f;
        if(!Physics.Raycast(origin,view.forward,out var hit,.59f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || Vector3.Dot(view.forward,hit.normal)>-.69f)return;
        var surface=hit.collider.GetComponent<Renderer>();
        if(!surface || surface.sharedMaterial!=exteriorGlass)return;
        var bounds=surface.bounds;
        var tangent=Vector3.Cross(Vector3.up,hit.normal).normalized;
        if(Mathf.Abs(hit.normal.y)>.05f || !bounds.Contains(hit.point-hit.normal*.005f+tangent*.15f+Vector3.up*.14f)
            || !bounds.Contains(hit.point-hit.normal*.005f-tangent*.15f-Vector3.up*.14f))return;
        if(!condensation){
            var texture=new Texture2D(96,96,TextureFormat.RGBA32,true);
            var pixels=new Color32[96*96];
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){
                float u=(x-48)/46f,v=(y-48)/38f;
                float density=Mathf.PerlinNoise(x*.065f,y*.065f);
                float edge=1-Mathf.SmoothStep(0,1,u*u+v*v+.26f*(density-.5f));
                pixels[y*96+x]=new Color(1,1,1,edge*(.23f+.58f*density+.19f*Mathf.PerlinNoise(x*.43f,y*.43f)));
            }
            texture.SetPixels32(pixels);texture.Apply(true,true);assets.Add(texture);
            var sprite=Sprite.Create(texture,new Rect(0,0,96,96),Vector2.one*.5f,96,0,SpriteMeshType.FullRect);
            assets.Add(sprite);
            condensation=new GameObject("Breath on observation window").AddComponent<SpriteRenderer>();
            condensation.sprite=sprite;
            var film=new Material(Shader.Find("Sprites/Default")){renderQueue=3010};
            assets.Add(film);condensation.sharedMaterial=film;
            condensation.color=Color.clear;
        }
        condensation.transform.SetPositionAndRotation(hit.point+hit.normal*.004f,Quaternion.LookRotation(-hit.normal,Vector3.up));
        condensation.enabled=true;
        fogAge=0;
        nextExhale=t+3.1f;
    }

    readonly List<Light> lamps=new List<Light>();
    readonly List<Light> flicker=new List<Light>();
    readonly List<float> watts=new List<float>();
    readonly List<Light> shadowCandidates=new List<Light>();
    readonly List<Light> nearestShadows=new List<Light>(4);
    float shadowReview;
    Transform solar,luna,earth;
    Light sunlight,glint;
    Vector3 solarStart;float elapsedSky,scanAt,glowAlpha;
    Vector2 glowPosition;
    Texture2D halo;
    string doorHint;
    void InitAtmosphere(){
        foreach(var t in transform.GetComponentsInChildren<Transform>(true)){
            if(t.name.StartsWith("wires",System.StringComparison.OrdinalIgnoreCase)){
                strands.Add(t);wireRest.Add(t.localRotation);
                var mesh=t.GetComponentInChildren<Renderer>();
                strandCenters.Add(mesh?mesh.bounds.center:t.position);
                swayState.Add(Vector2.zero);
            }
        }
        foreach(var l in transform.GetComponentsInChildren<Light>(true)){
            if(l.type==LightType.Directional)continue;
            if(!l.transform.IsChildOf(player.transform)){
                bool white=l.color.g>l.color.r*.66f && l.color.b>l.color.r*.50f;
                if(white){l.color=Color.Lerp(l.color,new Color(.68f,.80f,.99f),.50f);l.intensity*=.66f;}
            }
            if(l.name.Contains("fill")){l.intensity*=.77f;l.shadows=LightShadows.None;continue;}
            if(l.shadows!=LightShadows.None){
                shadowCandidates.Add(l);l.shadows=LightShadows.None;l.shadowStrength=0;l.shadowBias=.035f;
            }
            if(l.type==LightType.Spot || l.name.Contains("lamp")||l.name.Contains("ceiling light")||l.name.Contains("guide light")){
                lamps.Add(l);
                if(lamps.Count%13==3){flicker.Add(l);watts.Add(l.intensity);}
            }
        }
        var found=GameObject.Find("Sun");if(found)solar=found.transform;
        sunlight=RenderSettings.sun;
        if(!sunlight)foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(l.type==LightType.Directional){sunlight=l;break;}
        if(solar)solarStart=solar.position;
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
            var mat=r.sharedMaterial;
            if(mat && (mat.name.Contains("EarthGround")||mat.name.StartsWith("surface_earth"))){earth=r.transform;break;}
        }
        var regolith=new Material(art.steel.shader){name="Lunar regolith"};
        regolith.SetTexture("_BaseMap",lunarSurface);regolith.SetFloat("_Smoothness",.06f);assets.Add(regolith);
        luna=art.Oval(transform,"Moon",Vector3.zero,Vector3.one*17,regolith);
        halo=new Texture2D(96,96,TextureFormat.RGBA32,false);
        var pixels=new Color[96*96];
        for(int y=0;y<96;y++)for(int x=0;x<96;x++){
            float r=new Vector2((x-47.5f)/47.5f,(y-47.5f)/47.5f).magnitude;
            pixels[y*96+x]=new Color(1,.89f,.69f,Mathf.Pow(Mathf.Max(0,1-r),4));
        }
        halo.SetPixels(pixels);halo.Apply();assets.Add(halo);
        CreateSunCorona();SetDeckExposure();DriftingDust();SpatializeTelevisions();
        DressPassages();FinishHull();
        if(solar)eyes.farClipPlane=Mathf.Max(eyes.farClipPlane,solar.position.magnitude+350);
        PlaceHatch(new Vector3(48,0,18),0);PlaceHatch(new Vector3(16,0,-18),0);
        PlaceHatch(new Vector3(-48,0,18),0);PlaceHatch(new Vector3(-32,0,-36),90);
        PlaceHatch(new Vector3(32,0,0),90);PlaceHatch(new Vector3(-64,0,0),90);
    }
    void PlaceHatch(Vector3 floor,float yaw){
        var go=Instantiate(corridorDoor,transform);go.name="Passage hatch";
        go.transform.SetPositionAndRotation(floor,Quaternion.Euler(0,yaw,0));go.transform.localScale=Vector3.one*.2f;
        var script=go.GetComponent<OpenDoor>();if(script)script.enabled=false;
        var bolt=go.transform.Find("Locker");
        if(!bolt)foreach(var t in go.GetComponentsInChildren<Transform>())if(t.name=="Locker"){bolt=t;break;}
        if(bolt){
            var bounds=bolt.GetComponent<BoxCollider>().bounds;
            go.transform.position+=floor-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        }
        foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
        foreach(var l in go.GetComponentsInChildren<Light>()){l.shadows=LightShadows.None;l.range=Mathf.Min(l.range,2.4f);}
        hatches.Add(new Hatch{root=go.transform,bolt=bolt?bolt.gameObject:null,animator=go.GetComponentInChildren<Animator>()});
    }
    void SpatializeTelevisions(){
        AudioSource original=null;
        foreach(var source in GetComponentsInChildren<AudioSource>(true))
            if(source.clip && source.clip.name.Contains("tv-static")){original=source;break;}
        if(!original)return;
        var positions=new List<Vector3>{original.transform.position};
        foreach(var screen in GetComponentsInChildren<MeshRenderer>(true)){
            bool television=false;
            foreach(var material in screen.sharedMaterials)
                if(material && material.name.Contains("MONITORSCREEN")){television=true;break;}
            if(!television)continue;
            Vector3 position=screen.bounds.center;
            if(positions.Exists(v=>(v-position).sqrMagnitude<4))continue;
            var speaker=art.Group("CRT speaker",position).gameObject.AddComponent<AudioSource>();
            speaker.clip=original.clip;speaker.outputAudioMixerGroup=original.outputAudioMixerGroup;
            speaker.spatialBlend=1;speaker.loop=true;speaker.dopplerLevel=0;speaker.priority=190;
            speaker.rolloffMode=AudioRolloffMode.Linear;speaker.minDistance=.65f;speaker.maxDistance=7;
            AcousticPath.Bind(speaker);
            speaker.volume=original.volume*.72f;speaker.Play();positions.Add(position);
        }
    }
    void DressPassages(){
        var panels=transform.GetComponentsInChildren<MeshRenderer>();
        foreach(var r in panels){
            Bounds b=r.bounds;bool alongX=b.size.x>b.size.z;
            float length=Mathf.Max(b.size.x,b.size.z);
            if(r.name.EndsWith(" | bulkhead") && length>5){
                bool exterior=r.name.StartsWith("Port observation gallery") &&
                    (alongX?b.center.z < -55:b.center.x < -138);
                Vector3 side=alongX?Vector3.right:Vector3.forward;
                if(exterior){
                    r.gameObject.SetActive(false);
                    var root=art.Group("Exterior observation bay",b.center);
                    Vector3 size=b.size;
                    float low=.85f,high=.70f;
                    art.Box(root,"Sill",Vector3.up*(-size.y/2+low/2),new Vector3(size.x,low,size.z),trimMaterial,true);
                    art.Box(root,"Header",Vector3.up*(size.y/2-high/2),new Vector3(size.x,high,size.z),trimMaterial,true);
                    art.Box(root,"Glazing",Vector3.up*((low-high)/2),new Vector3(size.x,size.y-low-high,size.z),exteriorGlass,true);
                    for(float u=-length/2;u<=length/2;u+=2.6f)
                        art.Box(root,"Mullion",side*u,new Vector3(alongX?.10f:size.x+.03f,size.y,alongX?size.z+.03f:.10f),trimMaterial);
                }else if(!r.name.Contains("manifold")){
                    for(float u=-length*.5f+1;u<length*.5f;u+=4){
                        var t=art.Box(transform,"Chamfered frame",b.center+side*u+Vector3.up*.90f,
                            new Vector3(alongX?.26f:b.size.x+.22f,1.14f,alongX?b.size.z+.22f:.26f),trimMaterial);
                        t.Rotate(side,12,Space.World);
                    }
                }
            }
            if(r.name.EndsWith(" | overhead") && length>5 && !r.name.Contains("manifold")){
                Vector3 axis=alongX?Vector3.right:Vector3.forward;Vector3 across=alongX?Vector3.forward:Vector3.right;
                Vector3 c=b.center-Vector3.up*(b.extents.y+.09f);
                for(int j=0;j<2;j++){
                    var off=across*(.52f+.18f*j);
                    art.Rod(transform,"Conduit",c+off-axis*(length*.49f),c+off+axis*(length*.49f),.085f,trimMaterial);
                }
            }
            if(r.name.EndsWith("pressure glazing") && r.name.StartsWith("PARTS STORAGE"))
                r.sharedMaterial=trimMaterial;
        }
    }
    void UpdateAtmosphere(){
        float t=Time.time;doorHint=null;
        if(airborneDust){
            bool interior=console!=ConsoleMode.EVA;
            if(interior && torch && torch.isActiveAndEnabled && torch.intensity>.01f){
                var pos=torch.transform.position;
                var dir=torch.transform.forward;
                float radius=Mathf.Max(.1f,torch.range);
                dustFinish.SetVector("_BeamSource",new Vector4(pos.x,pos.y,pos.z,1/(radius*radius)));
                dustFinish.SetVector("_BeamAxis",new Vector4(dir.x,dir.y,dir.z,Mathf.Cos(torch.spotAngle*.5f*Mathf.Deg2Rad)));
            }else dustFinish.SetVector("_BeamSource",Vector4.zero);
            if(interior!=airborneDust.gameObject.activeSelf)airborneDust.gameObject.SetActive(interior);
        }
        if(t>=shadowReview){
            shadowReview=t+.45f;nearestShadows.Clear();
            foreach(var lamp in shadowCandidates){
                if(!lamp.isActiveAndEnabled)continue;
                float distance=(lamp.transform.position-eyes.transform.position).sqrMagnitude;
                if(distance>Mathf.Pow(lamp.range+5,2))continue;
                int index=0;
                while(index<nearestShadows.Count && (nearestShadows[index].transform.position-eyes.transform.position).sqrMagnitude<distance)index++;
                if(index>=4)continue;
                nearestShadows.Insert(index,lamp);if(nearestShadows.Count>4)nearestShadows.RemoveAt(4);
            }
        }
        foreach(var lamp in shadowCandidates){
            float target=nearestShadows.Contains(lamp)?.70f:0;
            lamp.shadowStrength=Mathf.MoveTowards(lamp.shadowStrength,target,Time.deltaTime*1.6f);
            lamp.shadows=lamp.shadowStrength>.015f?LightShadows.Soft:LightShadows.None;
        }
        foreach(var d in hatches){
            bool playerNear=Vector3.Distance(body.position,d.root.position)<4.0f;
            bool visitor=stalker.Hunting && Vector3.Distance(stalker.transform.position,d.root.position)<4.7f;
            bool open=visitor || (playerNear && (d.open || (!busy && !hidden && Keyboard.current.eKey.wasPressedThisFrame)));
            if(playerNear && !d.open && !busy)doorHint="[E] Open passage hatch";
            if(open==d.open)continue;
            if(open && !visitor && stalker.Hunting && Vector3.Distance(stalker.transform.position,d.root.position)<15)
                stalker.Noise(d.root.position,2.4f);
            AcousticPath.Door(d.root,open,true);
            d.open=open;if(d.bolt)d.bolt.SetActive(!open);if(d.animator)d.animator.SetBool("EnterTrigger",open);
        }
        BreathOnGlass(t);
        float dt=Mathf.Min(.04f,Time.deltaTime);
        for(int i=0;i<strands.Count;i++){
            var wire=strands[i];
            if(!wire)continue;
            var delta=strandCenters[i]-eyes.transform.position;
            var swing=swayState[i];
            if(delta.sqrMagnitude>900 && swing.sqrMagnitude<.0001f)continue;
            float wake=Mathf.Clamp01(1-delta.sqrMagnitude/10);
            float push=Vector3.Dot(body.linearVelocity,wire.right)*wake;
            swing.y+=(Mathf.Clamp(push,-6,6)*17-23*swing.x-3.1f*swing.y)*dt;
            swing.x+=swing.y*dt;
            swayState[i]=swing;
            wire.localRotation=wireRest[i]*Quaternion.Euler(0,0,.32f*Mathf.Sin(t*.83f+i*.71f)+Mathf.Clamp(swing.x,-3,3));
        }
        for(int i=0;i<flicker.Count;i++){
            float phase=Mathf.Repeat(t+i*7.31f,18+i%7);
            flicker[i].intensity=watts[i]*(phase<.66f && Mathf.Sin(phase*47+i)>.1f?.24f:1);
        }
        elapsedSky+=Time.deltaTime;
        var orbit=Quaternion.Euler(0,elapsedSky*.14f,0);
        if(solar){solar.position=orbit*solarStart;if(sunlight)sunlight.transform.rotation=Quaternion.LookRotation(-solar.position.normalized);}
        if(sunCorona){
            Vector3 outward=(eyes.transform.position-solar.position).normalized;
            sunCorona.transform.SetPositionAndRotation(solar.position+outward*52f,Quaternion.LookRotation(-outward));
        }
        if(earth)earth.Rotate(Vector3.up,Time.deltaTime*.11f,Space.World);
        luna.position=Quaternion.Euler(0,elapsedSky*.20f,0)*new Vector3(-220,95,250);
        if(t>=scanAt){
            scanAt=t+.15f;glint=null;float best=.89f;
            foreach(var l in lamps){
                if(!l || !l.isActiveAndEnabled || l.intensity<.2f)continue;
                var delta=l.transform.position-eyes.transform.position;float dot=Vector3.Dot(eyes.transform.forward,delta.normalized);
                if(delta.sqrMagnitude>110 || dot<=best)continue;
                if(Physics.Raycast(eyes.transform.position,delta.normalized,Mathf.Max(0,delta.magnitude-.28f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                glint=l;best=dot;
            }
        }
    }
    bool BlocksGlare(Vector3 delta,float distance){
        int count=Physics.RaycastNonAlloc(eyes.transform.position,delta.normalized,glareHits,distance,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++){
            var hit=glareHits[i].collider;
            if(hit.transform.IsChildOf(player.transform))continue;
            var surface=hit.GetComponent<Renderer>();
            if(surface && surface.sharedMaterial && (surface.sharedMaterial==exteriorGlass ||
                surface.sharedMaterial.GetTag("RenderType",false)=="Transparent"))continue;
            return true;
        }
        return count==glareHits.Length;
    }
    SpriteRenderer sunCorona;
    void CreateSunCorona(){
        if(!solar)return;
        var sprite=Sprite.Create(halo,new Rect(0,0,halo.width,halo.height),Vector2.one*.5f,halo.width);
        assets.Add(sprite);sunCorona=new GameObject("Solar corona").AddComponent<SpriteRenderer>();
        sunCorona.transform.SetParent(transform,false);sunCorona.sprite=sprite;
        sunCorona.color=new Color(1,.82f,.42f,.76f);sunCorona.transform.localScale=Vector3.one*245;
    }
    void SetDeckExposure(){
        var cameraData=eyes.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if(!cameraData)cameraData=eyes.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        cameraData.renderPostProcessing=true;
        // CampaignScene selects AA for all playable cameras, including the ship.

        var v=gameObject.AddComponent<UnityEngine.Rendering.Volume>();
        v.isGlobal=true;v.priority=80;
        var profile=v.profile;
        var tone=profile.Add<UnityEngine.Rendering.Universal.Tonemapping>();
        tone.mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.ACES);
        var bloom=profile.Add<UnityEngine.Rendering.Universal.Bloom>();
        bloom.intensity.Override(.13f);bloom.threshold.Override(1.3f);bloom.clamp.Override(3.2f);
        var grading=profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>();
        grading.postExposure.Override(-.13f + (SettingsManager.Instance ? SettingsManager.Instance.brightness : 0f));
        var sceneGrade=FindFirstObjectByType<CampaignScene>();
        if(sceneGrade){
            sceneGrade.BindDeck(grading);
            var film=profile.Add<UnityEngine.Rendering.Universal.FilmGrain>();
            film.intensity.Override(.035f);
            sceneGrade.PictureProfile(bloom,film);
        }
        if(sunlight){sunlight.intensity*=.62f;sunlight.color=Color.Lerp(sunlight.color,new Color(.83f,.89f,1),.3f);}
    }
    Material dustFinish;
    ParticleSystem airborneDust;
    void DriftingDust(){
        var node=new GameObject("Airborne dust");node.transform.SetParent(eyes.transform,false);
        node.transform.localPosition=Vector3.forward*1.6f;
        var ps=airborneDust=node.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=55;
        main.startSpeed=.028f;main.startLifetime=6f;main.startSize=new ParticleSystem.MinMaxCurve(.006f,.015f);
        main.startColor=new Color(.67f,.75f,.81f,.15f);
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(3.6f,1.9f,3.8f);
        var emission=ps.emission;emission.rateOverTime=7;
        var fade=ps.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.22f),new GradientAlphaKey(.75f,.65f),new GradientAlphaKey(0,1)});
        fade.color=gradient;
        var mat=dustFinish=new Material(Resources.Load<Shader>("AtmosphereMotes"));
        var pack=Resources.Load<CampaignArt>("CampaignArt");
        mat.mainTexture=pack && pack.airborne ? pack.airborne : halo;
        assets.Add(mat);
        var r=node.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }
    void DrawGlare(float w,float h){
        if(console!=ConsoleMode.Deck || blackoutFade>.1f)return;
        if(solar)DrawEmitter(w,h,solar.position,true);
        if(glint)DrawEmitter(w,h,glint.transform.position,false);
    }
    void DrawEmitter(float w,float h,Vector3 dst,bool sun){
        var p=eyes.WorldToViewportPoint(dst);var d=dst-eyes.transform.position;
        if(p.z<=0 || p.x<0||p.x>1||p.y<0||p.y>1)return;
        if(sun && BlocksGlare(d,Mathf.Min(d.magnitude,200)))return;
        float size=sun?230:Mathf.Clamp(340/d.magnitude,65,125);var old=GUI.color;
        var center=new Vector2(w*p.x,h*(1-p.y));
        GUI.color=sun?new Color(1,.91f,.68f,.65f):new Color(.72f,.88f,1,.6f);
        GUI.DrawTexture(new Rect(center.x-size*.82f,center.y-size*.055f,size*1.64f,size*.11f),halo);
        GUI.DrawTexture(new Rect(w*p.x-size/2,h*(1-p.y)-size/2,size,size),halo);GUI.color=old;
    }
}

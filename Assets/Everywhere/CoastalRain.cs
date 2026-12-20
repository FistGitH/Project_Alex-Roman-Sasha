using UnityEngine;
using UnityEngine.UI;

public sealed partial class CampaignScene
{
    Material rainMaterial,roadFinish,glassFilm;
    ParticleSystem shower,spray;
    Color dryTint;
    float spatter;
    RawImage windscreen;
    float rain,wetness,checkRoof;
    bool covered;
    void SetupWeather()
    {
        var kit=Resources.Load<CampaignArt>("CampaignArt");
        var node=new GameObject("Coastal showers");
        node.transform.SetParent(transform,false);
        shower=node.AddComponent<ParticleSystem>();
        shower.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=shower.main;
        main.maxParticles=4900;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startLifetime=.85f;
        main.startSpeed=0;
        main.startSize=new ParticleSystem.MinMaxCurve(.012f,.026f);
        main.startColor=new Color(.74f,.85f,.96f,.34f);
        var collision=shower.collision;
        collision.enabled=true;collision.type=ParticleSystemCollisionType.World;
        collision.quality=ParticleSystemCollisionQuality.Low;
        collision.lifetimeLoss=1;collision.sendCollisionMessages=false;
        collision.enableDynamicColliders=false;
        var area=shower.shape;
        area.enabled=true;area.shapeType=ParticleSystemShapeType.Box;area.scale=new Vector3(23,1,23);
        var wind=shower.velocityOverLifetime;
        wind.enabled=true;wind.space=ParticleSystemSimulationSpace.World;
        wind.x=1.6f;wind.y=-16;wind.z=-1.1f;
        rainMaterial=new Material(Resources.Load<Shader>("AtmosphereMotes")){mainTexture=Texture2D.whiteTexture};
        var drops=shower.GetComponent<ParticleSystemRenderer>();
        drops.sharedMaterial=rainMaterial;
        drops.renderMode=ParticleSystemRenderMode.Stretch;
        drops.lengthScale=2;
        drops.velocityScale=.021f;
        drops.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var emission=shower.emission;
        emission.rateOverTime=0;
        shower.Play();
        spray=new GameObject("Rain splashes").AddComponent<ParticleSystem>();
        spray.transform.SetParent(transform,false);
        spray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var splash=spray.main;
        splash.startLifetime=.16f;
        splash.startSize=new ParticleSystem.MinMaxCurve(.014f,.039f);
        splash.startColor=new Color(.74f,.84f,.96f,.6f);
        splash.simulationSpace=ParticleSystemSimulationSpace.World;
        splash.gravityModifier=1;
        var stream=spray.emission;
        stream.enabled=false;
        spray.GetComponent<ParticleSystemRenderer>().sharedMaterial=rainMaterial;
        spray.Play();
        if(!vehicle)return;
        var pavement=GameObject.Find("Junction0 Asphalt");
        if(pavement){
            var surface=pavement.GetComponent<MeshRenderer>();
            if(surface && surface.sharedMaterial && surface.sharedMaterial.HasProperty("_Smoothness")){
                roadFinish=surface.material;
                dryFinish=roadFinish.GetFloat("_Smoothness");
                dryTint=roadFinish.color;
                roadFinish.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                roadFinish.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
        }
        var shader=Resources.Load<Shader>("Windscreen");
        if(!shader || !shader.isSupported)return;
        var pane=new GameObject("Rain on glass",typeof(RectTransform),typeof(Canvas));
        pane.transform.SetParent(transform,false);
        var canvas=pane.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=-100;
        windscreen=new GameObject("Wiper",typeof(RawImage)).GetComponent<RawImage>();
        windscreen.transform.SetParent(pane.transform,false);
        windscreen.rectTransform.anchorMin=Vector2.zero;windscreen.rectTransform.anchorMax=Vector2.one;
        windscreen.rectTransform.sizeDelta=Vector2.zero;
        windscreen.raycastTarget=false;
        glassFilm=new Material(shader);
        glassFilm.SetTexture("_MainTex",kit.condensation);
        windscreen.texture=kit.condensation;
        windscreen.material=glassFilm;
        windscreen.enabled=false;
    }
    float dryFinish;
    void Weather(Transform eye)
    {
        if(!shower)return;
        if(Time.time>=checkRoof){
            checkRoof=Time.time+.35f;
            covered=Physics.Raycast(eye.position+Vector3.up*(vehicle && vehicle.HasDriver?1.6f:.15f),
                Vector3.up,14,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        float weather=Shader.GetGlobalVector("_CoastalSkyWeather").z;
        float front=Mathf.Sin(Time.timeSinceLevelLoad*.049f-.38f)+weather*.65f;
        float intensity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,1.1f,front));
        Rainfall=intensity;
        // Mist builds after the first drops and clears as the road dries.
        float haze=Mathf.SmoothStep(0,1,wetness)*.36f+intensity*.64f;
        RenderSettings.fogDensity=Mathf.Lerp(vehicle?.0052f:.0082f,vehicle?.0102f:.012f,haze);
        rain=Mathf.MoveTowards(rain,covered?0:intensity,Time.deltaTime*(covered?4:.36f));
        wetness=Mathf.MoveTowards(wetness,intensity,Time.deltaTime*(intensity>wetness?.12f:.019f));
        if(roadFinish){
            roadFinish.SetFloat("_Smoothness",Mathf.Lerp(dryFinish,.78f,wetness));
            roadFinish.SetFloat("_BumpScale",Mathf.Lerp(.46f,.23f,wetness));
            roadFinish.color=Color.Lerp(dryTint,new Color(dryTint.r*.76f,dryTint.g*.79f,dryTint.b*.84f,dryTint.a),wetness);
        }
        var forward=Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized;
        var ahead=eye.position+forward*(vehicle && vehicle.HasDriver?8:5);
        shower.transform.position=ahead+Vector3.up*6.7f;
        spray.transform.position=ahead;
        if(!covered && rain>.05f){
            spatter=Mathf.Min(12,spatter+rain*Time.deltaTime*120);
            while(spatter>=1){
                spatter--;
                var disk=Random.insideUnitCircle*7;
                var point=ahead+new Vector3(disk.x,3,disk.y);
                if(!Physics.Raycast(point,Vector3.down,out var hit,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    || hit.normal.y<.8f || hit.rigidbody)continue;
                for(int k=0;k<4;k++){
                    var drift=Random.insideUnitCircle*.52f;
                    spray.Emit(new ParticleSystem.EmitParams{
                        position=hit.point+Vector3.up*.015f,
                        velocity=new Vector3(drift.x,Random.Range(.32f,.92f),drift.y)},1);
                }
            }
        }
        var emission=shower.emission;
        emission.rateOverTime=rain*(SettingsManager.Instance && SettingsManager.Instance.Preset<2?1900:5500);
        if(!windscreen)return;
        windscreen.enabled=vehicle && vehicle.HasDriver && vehicle.Cockpit && rain>.025f;
        if(windscreen.enabled)glassFilm.SetFloat("_Rain",rain);
    }
}


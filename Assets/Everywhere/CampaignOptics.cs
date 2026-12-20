using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class CampaignScene
{
    bool opticsReady,deckDark,exterior,ownsReflections;
    Transform viewpoint;
    Car vehicle;
    Light cabinBounce;
    Light[] emitters;
    float nextMeter,offset,desired,nextCapture;
    float glareUntil,glareCooldown,previousGlare;
    ShipChapter deck;
    internal void MeterGlare(float direct){
        if(previousGlare<.42f && direct>=.42f && Time.time>=glareCooldown){
            glareUntil=Time.time+.82f;
            glareCooldown=Time.time+4.5f;
        }
        previousGlare=direct;
    }
    ReflectionProbe surroundings;
    float capturedWetness=-1;
    int capture=-1;
    public void BindDeck(ColorAdjustments adjustments)
    {
        tone=adjustments;
        DeckAmbient(!deckDark);
        exposure=-.13f;
    }
    static void DeckAmbient(bool powered)
    {
        float gain=powered?1.48f:.10f;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.18f,.217f,.275f)*gain;
        RenderSettings.ambientEquatorColor=new Color(.118f,.148f,.176f)*gain;
        RenderSettings.ambientGroundColor=new Color(.067f,.077f,.086f)*gain;
    }
    public void PowerLost()
    {
        if(!deckDark)Pulse(.61f,.22f,.65f);
        deckDark=true;
        if(cabinBounce)cabinBounce.enabled=false;
        DeckAmbient(false);
        if(surroundings)surroundings.enabled=false;
    }

    IEnumerator PrepareOptics(string stage)
    {
        yield return null;
        yield return null;
        yield return null;
        var player=FindFirstObjectByType<Movement>();
        var lens=player?player.View:Camera.main;
        if(lens)viewpoint=lens.transform;
        if(stage=="SpaceShipHorrorStart_Scene")deck=FindFirstObjectByType<ShipChapter>();
        exterior=stage=="RideToWork" || stage=="Pier_Scene";
        if(stage=="RideToWork")vehicle=FindFirstObjectByType<Car>();
        if(exterior)SetupWeather();
        InstallGlass(stage);
        if(stage=="SpaceShipHorrorStart_Scene" && !deckDark && viewpoint){
            var bounced=new GameObject("Crew cabin reflected light");
            bounced.transform.SetParent(transform,false);
            bounced.transform.position=viewpoint.position+Vector3.up*.83f+viewpoint.forward*1.35f;
            cabinBounce=bounced.AddComponent<Light>();
            cabinBounce.type=LightType.Point;
            cabinBounce.range=6.5f;
            cabinBounce.intensity=2.15f;
            cabinBounce.color=new Color(.64f,.8f,1);
        }
        emitters=FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        opticsReady=true;
        if(!Playable(stage) || stage=="SeaDiving_Scene" || deckDark ||
           (SettingsManager.Instance && SettingsManager.Instance.Preset<2))yield break;
        // A single, low frequency local probe. Keep authored probes at higher priority.
        if(!QualitySettings.realtimeReflectionProbes){
            QualitySettings.realtimeReflectionProbes=true;
            ownsReflections=true;
        }
        var anchor=new GameObject("Local reflections");
        anchor.transform.SetParent(transform,false);
        surroundings=anchor.AddComponent<ReflectionProbe>();
        surroundings.mode=ReflectionProbeMode.Realtime;
        surroundings.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
        surroundings.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
        surroundings.resolution=128;
        surroundings.hdr=true;
        surroundings.renderDynamicObjects=false;
        surroundings.nearClipPlane=1.1f;
        surroundings.farClipPlane=exterior?95:32;
        surroundings.size=exterior?new Vector3(75,27,75):new Vector3(17,6,17);
        surroundings.boxProjection=!exterior;
        surroundings.intensity=exterior?.56f:.35f;
        surroundings.blendDistance=exterior?6:1.75f;
        surroundings.shadowDistance=12;
        surroundings.importance=0;
        surroundings.cullingMask=~((1<<5)|(1<<2));
    }

    void UpdateOptics()
    {
        Transform eye=vehicle && vehicle.HasDriver?vehicle.DriverView:viewpoint;
        if(!eye || !eye.gameObject.activeInHierarchy){
            var cam=Camera.main;
            if(!cam)return;
            eye=viewpoint=cam.transform;
        }
        if(exterior)Weather(eye);
        UpdateEnvironment(eye);
        GlassResponse();
        if(Time.time>=nextMeter){
            nextMeter=Time.time+.16f;
            float energy=0,direct=0;
            Vector3 at=eye.position;
            foreach(var lamp in emitters){
                if(!lamp || !lamp.isActiveAndEnabled || lamp.intensity<=0)continue;
                bool sun=lamp.type==LightType.Directional;
                Vector3 ray=sun?-lamp.transform.forward:lamp.transform.position-at;
                float distance=sun?80:ray.magnitude;
                if(!sun && (distance>lamp.range || distance<.65f))continue;
                Vector3 axis=ray.normalized;
                float facing=Vector3.Dot(eye.forward,axis);
                if(facing<-.25f)continue;
                if(lamp.type==LightType.Spot && Vector3.Dot(-axis,lamp.transform.forward)<
                    Mathf.Cos(lamp.spotAngle*.5f*Mathf.Deg2Rad))continue;
                float value=lamp.intensity*(sun?.38f:1/(1+distance*distance))*
                    Mathf.SmoothStep(0,1,(facing+.25f)*.85f);
                if(value<.02f || Physics.Raycast(at,axis,distance-.32f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                if(facing>.956f && (sun || distance>1.1f) && !lamp.transform.IsChildOf(eye))
                    direct=Mathf.Max(direct,value*(sun?1.55f:1)*Mathf.InverseLerp(.956f,.992f,facing));
                energy+=value;
                if(energy>2 && direct>.42f)break;
            }
            MeterGlare(direct);
            if(dustMaterial && !submarine)
                dustMaterial.SetFloat("_AmbientLoss",Mathf.Lerp(.69f,.04f,Mathf.Clamp01(energy*1.6f)));
            desired=Mathf.Clamp((deckDark?.035f:exterior?.12f:.22f)-energy*.45f,-.46f,.22f);
        }
        if(walker){
            bool respond=CampaignPause.Sway && walker.OnFoot && !walker.MorningBusy && (!deck || deck.CanInspect)
                && Time.time<glareUntil && previousGlare>.12f;
            walker.ShadeEyes=Mathf.MoveTowards(walker.ShadeEyes,respond?1:0,Time.deltaTime*(respond?3.9f:2.5f));
        }
        offset=Mathf.Lerp(offset,desired,1-Mathf.Exp(-Time.deltaTime*(desired<offset?4.5f:.78f)));
        if(tone)tone.postExposure.Override(exposure+offset+CampaignPause.Exposure);
        if(!surroundings || !surroundings.enabled || deckDark || Time.time<nextCapture)return;
        if(capture>=0 && !surroundings.IsFinishedRendering(capture))return;
        Vector3 position=vehicle && vehicle.HasDriver?vehicle.transform.position+Vector3.up*2:eye.position;
        if(capture>=0 && Mathf.Abs(wetness-capturedWetness)<.18f &&
            (position-surroundings.transform.position).sqrMagnitude<(exterior?169:16))return;
        capturedWetness=wetness;
        surroundings.transform.position=position;
        capture=surroundings.RenderProbe();
        nextCapture=Time.time+(exterior?1.8f:3);
    }

    void ReleaseOptics()
    {
        if(ownsReflections)QualitySettings.realtimeReflectionProbes=false;
        if(rainMaterial)Destroy(rainMaterial);
        if(roadFinish)Destroy(roadFinish);
        if(glassFilm)Destroy(glassFilm);
    }
}


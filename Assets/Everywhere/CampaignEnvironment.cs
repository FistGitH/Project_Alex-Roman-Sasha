using System.Collections.Generic;
using UnityEngine;

public sealed partial class CampaignScene
{
    Movement walker;
    FieldBody avatar;
    Rigidbody submarine;
    AudioSource atmosphere, outside, reflection;
    AudioLowPassFilter shelterFilter;
    ParticleSystem plankton;
    float nextAcoustic, enclosure, roomTarget, nearestWall;
    Vector3 bouncePoint;

    readonly RaycastHit[] roomHits = new RaycastHit[12];
    static readonly Vector3[] directions = { Vector3.right,Vector3.left,Vector3.forward,Vector3.back,Vector3.up };
    static readonly float[] soleEnds={-.14f,.14f};
    MaterialPropertyBlock stamp;
    readonly MeshRenderer[] prints = new MeshRenderer[24];
    readonly float[] printed = new float[24];
    Material wetRubber;
    Mesh sole;
    int printIndex;
    float soaked, lastContact,stain;
    readonly bool[] traces=new bool[24];
    readonly List<DrinkSpill> spills=new();
    public void AddSpill(DrinkSpill pool)=>spills.Add(pool);

    // Perception uses the print on the floor, never the player's current position.
    internal bool VisibleTrail(Vector3 eye,Vector3 forward,float after,out Vector3 next,out float when){
        next=default;
        when=Mathf.Max(after,Time.time-12);
        bool found=false;
        for(int i=0;i<prints.Length;i++){
            if(!traces[i] || !prints[i] || !prints[i].enabled || printed[i]<=when)continue;
            var point=prints[i].transform.position;
            Vector3 delta=point-eye;
            if(delta.sqrMagnitude>49 || (delta.sqrMagnitude>4 && Vector3.Dot(delta.normalized,forward)<.3f))continue;
            if(Physics.Linecast(eye,point+Vector3.up*.07f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            found=true;
            next=point;
            when=printed[i];
        }
        return found;
    }
    public float Rainfall {get;private set;}
    bool leftStep;

    AudioSource RoomLoop(AudioClip clip)
    {
        foreach(var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if(source.gameObject.scene==gameObject.scene && source.loop && source.clip==clip && source.enabled){
                source.volume=.065f;
                return source;
            }
        return Loop(clip,.065f);
    }

    void EnvironmentFor(string stage)
    {
        var kit=Resources.Load<CampaignArt>("CampaignArt");
        if(stage=="SeaDiving_Scene"){
            atmosphere=Loop(kit.submerged,.08f);
            return;
        }
        if(stage=="Office_Scene" || stage=="TheLand_Scene"){
            atmosphere=RoomLoop(kit.roomTone);
            outside=Loop(stage=="Office_Scene"?kit.surf:kit.wind,0);
        }
        if(stage=="SpaceShipHorrorStart_Scene" || stage=="RocketLaunching_Scene" || stage=="OpeningCutScene")
            atmosphere=RoomLoop(kit.ventilation);
        if(outside)shelterFilter=outside.gameObject.AddComponent<AudioLowPassFilter>();
        walker=FindFirstObjectByType<Movement>();
        if(!walker)return;
        walker.Footfall+=ContactAt;
        reflection=new GameObject("Early wall reflection").AddComponent<AudioSource>();
        reflection.transform.SetParent(transform,false);
        reflection.playOnAwake=false;
        reflection.bypassReverbZones=true;
        reflection.spatialBlend=1;
        reflection.minDistance=2;
        reflection.maxDistance=18;
        reflection.dopplerLevel=0;
        reflection.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency=2400;
        if(!Playable(stage))return;
        wetRubber=new Material(Resources.Load<Shader>("SolePrint")){mainTexture=kit.condensation};
        stamp=new MaterialPropertyBlock();
        sole=new Mesh{name="Wet boot print"};
        sole.vertices=new[]{new Vector3(-.057f,0,-.145f),new Vector3(-.057f,0,.145f),
            new Vector3(.057f,0,.145f),new Vector3(.057f,0,-.145f)};
        sole.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        sole.triangles=new[]{0,1,2,0,2,3};
    }

    void ProbeRoom(Vector3 origin)
    {
        float total=0;
        nearestWall=13;
        foreach(var dir in directions){
            float distance=12;
            int n=Physics.RaycastNonAlloc(origin,dir,roomHits,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++){
                var hit=roomHits[i];
                if(hit.distance<.12f || hit.distance>=distance || hit.collider.attachedRigidbody ||
                    (walker && hit.transform.IsChildOf(walker.transform)))continue;
                distance=hit.distance;
            }
            total+=1-distance/12;
            if(distance<nearestWall && distance<12){
                nearestWall=distance;
                bouncePoint=origin+dir*(distance-.1f);
            }
        }
        roomTarget=Mathf.Clamp01(total*.28f);
    }

    void UpdateEnvironment(Transform eye)
    {
        if(Time.time>=nextAcoustic && !submarine){
            nextAcoustic=Time.time+.23f;
            ProbeRoom(eye.position);
        }
        enclosure=Mathf.Lerp(enclosure,roomTarget,1-Mathf.Exp(-3*Time.deltaTime));
        if(outside){
            float cabin=vehicle && vehicle.HasDriver && vehicle.Cockpit ? 1:0;
            float barrier=Mathf.Max(enclosure,cabin*.86f);
            shelterFilter.cutoffFrequency=Mathf.Lerp(12000,680,barrier);
            outside.volume=(exterior?.085f+rain*.085f:.062f)*(1-.83f*barrier);
        }
        if(submarine){
            float speed=Mathf.Clamp01(submarine.linearVelocity.magnitude/9);
            float depth=Mathf.InverseLerp(140,244,244-submarine.position.y);
            atmosphere.pitch=1-.23f*depth;
            atmosphere.volume=.08f+.09f*speed+.06f*depth;
            var emission=plankton.emission;
            emission.rateOverTime=speed*(16+74*depth);
        }else if(atmosphere){
            atmosphere.volume=deckDark?.009f:.04f+.065f*enclosure;
        }
        if(avatar)avatar.Weathering(covered?0:rain,Mathf.Max(covered?0:wetness,soaked));
        if(!wetRubber)return;
        soaked=Mathf.Max(0,soaked-Time.deltaTime*.023f);
        for(int i=0;i<prints.Length;i++)
            if(prints[i] && prints[i].enabled && Time.time-printed[i]>19)prints[i].enabled=false;
    }

    void ContactAt(Vector3 pos,float radius)
    {
        if(!walker || (vehicle && vehicle.HasDriver))return;
        if(reflection && nearestWall<12 && enclosure>.14f && walker.LastContact){
            reflection.transform.position=bouncePoint;
            reflection.clip=walker.LastContact;
            reflection.pitch=.87f;
            reflection.volume=walker.ContactGain*.29f*enclosure;
            reflection.PlayDelayed(.017f+nearestWall*2/343);
        }
        if(!wetRubber || Time.time-lastContact<.14f)return;
        lastContact=Time.time;
        leftStep=!leftStep;
        var foot=pos+walker.transform.right*(leftStep?-.102f:.102f);
        if(!Physics.Raycast(foot+Vector3.up*.34f,Vector3.down,out var hit,1.65f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.normal.y<.92f || hit.rigidbody)return;
        if(!covered)soaked=Mathf.Max(soaked,wetness);

        bool injured=deck && deck.LeavingTrail;
        if(injured)soaked=1;
        if(soaked>.7f)stain=0;
        for(int k=spills.Count-1;k>=0;k--){
            var spill=spills[k];
            if(!spill){spills.RemoveAt(k);continue;}
            if(!spill.Touches(hit.point))continue;
            if(spill.IsWater){
                soaked=1;
                stain=0;
                spill.Step(Mathf.Clamp01(radius/16));
            }else{
                soaked=.69f;
                stain=1;
            }
        }
        if(soaked<.09f)return;
        var dir=Vector3.ProjectOnPlane(walker.transform.forward,hit.normal).normalized;
        if(dir.sqrMagnitude<.5f)return;
        // Skip tread edges and gaps instead of leaving floating marks.
        foreach(float end in soleEnds){
            var tip=hit.point+dir*end+hit.normal*.035f;
            if(!Physics.Raycast(tip,-hit.normal,out var edge,.05f,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || Mathf.Abs(edge.distance-.035f)>.005f)return;
        }
        int i=printIndex++%prints.Length;
        if(!prints[i]){
            var obj=new GameObject("Damp tread");
            obj.transform.SetParent(transform,false);
            obj.AddComponent<MeshFilter>().sharedMesh=sole;
            prints[i]=obj.AddComponent<MeshRenderer>();
            prints[i].sharedMaterial=wetRubber;
            prints[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        prints[i].transform.SetPositionAndRotation(hit.point+hit.normal*.003f,Quaternion.LookRotation(dir,hit.normal));
        traces[i]=injured;
        stamp.SetVector("_Stamp",new Vector4(Time.time,soaked,leftStep?-1:1,injured?2:stain));
        prints[i].SetPropertyBlock(stamp);
        prints[i].enabled=true;
        printed[i]=Time.time;
        soaked*=.83f;
    }

    void Wake(Rigidbody sub)
    {
        submarine=sub;
        plankton=new GameObject("Disturbed plankton").AddComponent<ParticleSystem>();
        plankton.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        plankton.transform.SetParent(sub.transform,false);
        plankton.transform.localPosition=Vector3.back*2.35f;
        plankton.transform.localRotation=Quaternion.Euler(0,180,0);
        var main=plankton.main;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startSize=new ParticleSystem.MinMaxCurve(.045f,.21f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.25f,1.5f);
        main.startLifetime=new ParticleSystem.MinMaxCurve(.6f,2.1f);
        main.startColor=new Color(.14f,1.55f,1.95f,.77f);
        main.maxParticles=180;
        var shape=plankton.shape;
        shape.shapeType=ParticleSystemShapeType.Cone;
        shape.radius=.64f;
        shape.angle=43;
        var fade=plankton.colorOverLifetime;
        fade.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.cyan,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(0,1)});
        fade.color=gradient;
        plankton.GetComponent<ParticleSystemRenderer>().sharedMaterial=dustMaterial;
        plankton.Play();
    }
}

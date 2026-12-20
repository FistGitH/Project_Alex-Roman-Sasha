using UnityEngine;

// Only lightweight, non-mission dressing opts in. Rigidbody stays dynamic while carried.
[RequireComponent(typeof(Rigidbody))]
public sealed class HandlingProp : MonoBehaviour
{
    public Rigidbody Body { get; private set; }
    public string Label { get; private set; }
    public float Radius { get; private set; }
    public Vector3 Size { get; private set; }
    public bool Round => Label=="Mug" || Label=="Glass";
    public Vector3 AxisOffset { get; private set; }
    public Vector3 GripCenter => transform.TransformPoint(AxisOffset);
    public float EdgeDistance(Vector3 direction)
    {
        var local=transform.InverseTransformDirection(direction);
        float extent=Mathf.Min(Size.z*.5f/Mathf.Max(.001f,Mathf.Abs(local.z)),
            Size.x*.5f/Mathf.Max(.001f,Mathf.Abs(local.x)));
        return Mathf.Clamp(extent,.035f,.19f);
    }

    public bool Held { get; private set; }
    Vector3 home;
    Quaternion initial;
    AudioSource sound;
    ShipStalker hunter;
    float nextImpact;
    public void Setup(string label, float mass, Vector3 size, AudioClip clip, ShipStalker stalker)
    {
        Label = label;
        Body = GetComponent<Rigidbody>();
        home = Body.position;
        initial = Body.rotation;
        hunter = stalker;
        Body.mass = mass;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        Body.maxDepenetrationVelocity = 3;
        Size=size;
        Radius = size.magnitude * .5f;
        // The imported cup origin lies on the centre of its base. The box also
        // includes the handle, so the box centre is not the axis of the cup.
        if (Round)
        {
            var mesh=GetComponentInChildren<MeshFilter>();
            AxisOffset=Vector3.ProjectOnPlane(transform.InverseTransformPoint(mesh.transform.position),Vector3.up);
        }
        if(Label=="Mug")Fill(new Color(.15f,.055f,.018f));
        sound = gameObject.AddComponent<AudioSource>();
        sound.spatialBlend = 1;
        sound.minDistance = .7f;
        sound.maxDistance = 11;
        sound.playOnAwake = false;
        AcousticPath.Bind(sound);
        sound.clip = label=="Folder"||label=="Journal"?clip:ContactSound;
        nextImpact = Time.time + 1;
    }

    public float Level {get; private set;}
    Transform liquid;
    Color drinkTint;
    Material steamMaterial;
    void OnDestroy(){if(steamMaterial)Destroy(steamMaterial);}
    void HotDrink()
    {
        var shader=Resources.Load<Shader>("AtmosphereMotes");
        var art=Resources.Load<CampaignArt>("CampaignArt");
        if(!shader || !art)return;
        var steam=new GameObject("Cup vapour").AddComponent<ParticleSystem>();
        steam.transform.SetParent(liquid,false);
        steam.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=steam.main;
        main.scalingMode=ParticleSystemScalingMode.Shape;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.duration=95;main.loop=false;main.playOnAwake=false;
        main.startSize=.026f;main.startLifetime=.85f;main.startSpeed=0;
        main.startColor=new Color(.94f,.95f,1,.054f);
        var shape=steam.shape;shape.enabled=false;
        var drift=steam.velocityOverLifetime;
        drift.enabled=true;drift.space=ParticleSystemSimulationSpace.World;
        drift.y=.105f;drift.x=.011f;
        var fade=steam.colorOverLifetime;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.24f),new GradientAlphaKey(0,1)});
        fade.enabled=true;fade.color=gradient;
        steamMaterial=new Material(shader){mainTexture=art.airborne};
        steam.GetComponent<ParticleSystemRenderer>().sharedMaterial=steamMaterial;
        steam.Play();
    }
    bool released,broken;
    public void Fill(Color tint)
    {
        if(!Round)return;
        if(!liquid){
            liquid=GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            liquid.name="Drink";
            liquid.GetComponent<Collider>().enabled=false;
            liquid.SetParent(transform,false);
            liquid.localScale=new Vector3(Size.z*.79f,.001f,Size.z*.79f);
            HotDrink();
        }
        drinkTint=tint;
        var paint=new MaterialPropertyBlock();
        paint.SetColor("_BaseColor",tint);
        paint.SetColor("_Color",tint);
        liquid.GetComponent<Renderer>().SetPropertyBlock(paint);
        SetLevel(1);
    }
    public void SetLevel(float amount)
    {
        Level=Mathf.Clamp01(amount);
        if(!liquid)return;
        liquid.gameObject.SetActive(Level>0);
        liquid.localPosition=AxisOffset+Vector3.up*(Size.y*Mathf.Lerp(-.39f,.32f,Level));
    }

    FieldStation owner;
    string stableId;
    Vector3 resting;
    Quaternion restingRotation;
    public bool Broken=>broken;

    public void Register(FieldStation station,CampaignSave.Dressing[] saved){
        owner=station;
        resting=home;
        restingRotation=initial;
        stableId=Label+"/"+Mathf.RoundToInt(home.x*100)+"/"+Mathf.RoundToInt(home.y*100)+"/"+Mathf.RoundToInt(home.z*100);
        if(saved==null)return;
        foreach(var entry in saved){
            if(entry==null || entry.id!=stableId)continue;
            if(entry.broken){
                broken=true;
                owner.Broken(entry);
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            if(liquid && float.IsFinite(entry.fill))SetLevel(entry.fill);
            float norm=Quaternion.Dot(entry.rotation,entry.rotation);
            if(!(norm>.99f && norm<1.01f && (entry.position-home).sqrMagnitude<900 && entry.position.y>=home.y-7))return;
            Body.position=resting=entry.position;
            Body.rotation=restingRotation=entry.rotation.normalized;
            return;
        }
    }

    public CampaignSave.Dressing Snapshot(){
        return new CampaignSave.Dressing{id=stableId,broken=broken,position=resting,rotation=restingRotation,fill=Level};
    }

    static Mesh shard;
    static AudioClip crack;
    static void PrepareShards()
    {
        if(!shard){
            shard=new Mesh{name="Chipped stoneware"};
            shard.vertices=new Vector3[]{new(-.5f,-.5f,-.5f),new(.5f,-.5f,-.3f),new(.12f,-.5f,.5f),
                new(-.5f,.5f,-.5f),new(.5f,.5f,-.3f),new(.12f,.5f,.5f)};
            shard.triangles=new[]{0,1,2,3,5,4,0,3,1,1,3,4,1,4,2,2,4,5,2,5,0,0,5,3};
            shard.RecalculateNormals();
        }
        if(crack)return;
        // A sharp initial impact followed by lighter, scattered fragment strikes.
        const int rate=44100;
        var samples=new float[rate/2];
        var random=new System.Random(27);
        for(int i=0;i<13;i++){
            int start=i==0?0:(int)(rate*(.018+random.NextDouble()*.29));
            float frequency=2*Mathf.PI*random.Next(1200,5300);
            for(int j=0;j<rate/6;j++){
                float t=j/(float)rate;
                float noise=(float)random.NextDouble()*2-1;
                samples[start+j]+=(i==0?.73f:.115f)*(noise*Mathf.Exp(-160*t)+
                    .43f*Mathf.Sin(t*frequency)*Mathf.Exp(-42*t));
            }
        }
        crack=AudioClip.Create("Ceramic fracture",samples.Length,1,rate,false);
        crack.SetData(samples,0);
    }

    void Shatter(Vector3 normal)
    {
        broken=true;
        if(owner)owner.Broken(Snapshot());
        PrepareShards();
        var finish=GetComponentInChildren<MeshRenderer>().sharedMaterial;
        for(int i=0;i<11;i++){
            var chip=new GameObject("Shard",typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));
            chip.GetComponent<MeshFilter>().sharedMesh=shard;
            chip.name="Ceramic fragment";
            chip.transform.SetPositionAndRotation(GripCenter+normal*.028f+Random.insideUnitSphere*.024f,Random.rotation);
            chip.transform.localScale=new Vector3(.012f+Random.value*.021f,.005f,.017f+Random.value*.019f);
            chip.GetComponent<Renderer>().sharedMaterial=finish;
            chip.layer=2;
            var rb=chip.AddComponent<Rigidbody>();
            rb.mass=.012f;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            rb.linearVelocity=normal*Random.Range(.7f,1.8f)+Random.insideUnitSphere*1.35f;
            rb.angularVelocity=Random.insideUnitSphere*7;
            Destroy(chip,Random.Range(4f,7f));
        }
        foreach(var r in GetComponentsInChildren<Renderer>())r.enabled=false;
        Body.detectCollisions=false;
        Body.isKinematic=true;
        sound.pitch=Label=="Glass"?1.24f:1;
        CampaignPause.Describe("Breaking crockery",transform.position,11);
        sound.PlayOneShot(crack,.95f);
        Destroy(gameObject,.5f);
    }

    static AudioClip contact;
    public static AudioClip ContactSound
    {
        get
        {
            if(contact)return contact;
            const int rate=44100;
            var samples=new float[rate/3];
            var noise=new System.Random(144);
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                float ring=Mathf.Sin(t*5620)*Mathf.Exp(-26*t)+.43f*Mathf.Sin(t*13711)*Mathf.Exp(-52*t);
                samples[i]=.32f*ring+.37f*((float)noise.NextDouble()-.5f)*Mathf.Exp(-165*t);
            }
            contact=AudioClip.Create("Ceramic tap",samples.Length,1,rate,false);
            contact.SetData(samples,0);
            return contact;
        }
    }

    public void Grab(bool hold)
    {
        Held = hold;
        released=!hold;
        Body.useGravity = !hold;
        Body.angularDamping = hold ? 5 : .12f;
        Body.WakeUp();
    }

    void FixedUpdate()
    {
        if (broken || Held || !Body) return;
        if(Body.IsSleeping()){
            resting=Body.position;
            restingRotation=Body.rotation;
            return;
        }
        if (Body.position.y < home.y - 7 || (Body.position-home).sqrMagnitude > 900)
        {
            Body.position = home;
            Body.rotation = initial;
            Body.linearVelocity = Body.angularVelocity = Vector3.zero;
        }
    }

    void OnCollisionEnter(Collision hit)
    {
        float speed = hit.relativeVelocity.magnitude;
        if(broken)return;
        bool smash=Round && released && !Held && speed>=3.1f && hit.contactCount>0;
        if (!smash && (speed < 1.1f || Time.time < nextImpact)) return;
        nextImpact = Time.time + .21f;
        sound.pitch = Mathf.Clamp(1.38f-Body.mass*.55f,.72f,1.3f) + Random.Range(-.08f,.08f);
        if(sound.clip) sound.PlayOneShot(sound.clip,Mathf.Clamp01(speed*.09f));
        if (!Held && hunter && hunter.Hunting && speed > 2.8f &&
            Vector3.Distance(hunter.transform.position, Body.position) < Mathf.Min(14,speed*2))
            hunter.Noise(Body.position,2.1f);
        if(smash){
            var impact=hit.GetContact(0);
            Body.detectCollisions=false;
            if(Level>0 && liquid){
                var art=Resources.Load<CampaignArt>("CampaignArt");
                if(art && art.splash)sound.PlayOneShot(art.splash,.21f*Level);
                DrinkSpill.Pour(impact,GripCenter,hit.relativeVelocity,Level,drinkTint,liquid.GetComponent<Renderer>().sharedMaterial);
                SetLevel(0);
            }
            Shatter(impact.normal);
        }
    }
}

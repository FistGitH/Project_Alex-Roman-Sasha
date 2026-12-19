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
        sound = gameObject.AddComponent<AudioSource>();
        sound.spatialBlend = 1;
        sound.minDistance = .7f;
        sound.maxDistance = 11;
        sound.playOnAwake = false;
        sound.clip = label=="Folder"||label=="Journal"?clip:ContactSound;
        nextImpact = Time.time + 1;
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
        Body.useGravity = !hold;
        Body.angularDamping = hold ? 5 : .12f;
        Body.WakeUp();
    }

    void FixedUpdate()
    {
        if (Held || !Body || Body.IsSleeping()) return;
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
        if (speed < 1.1f || Time.time < nextImpact) return;
        nextImpact = Time.time + .21f;
        sound.pitch = Mathf.Clamp(1.38f-Body.mass*.55f,.72f,1.3f) + Random.Range(-.08f,.08f);
        if(sound.clip) sound.PlayOneShot(sound.clip,Mathf.Clamp01(speed*.09f));
        if (!Held && hunter && hunter.Hunting && speed > 2.8f &&
            Vector3.Distance(hunter.transform.position, Body.position) < Mathf.Min(14,speed*2))
            hunter.Noise(Body.position,2.1f);
    }
}

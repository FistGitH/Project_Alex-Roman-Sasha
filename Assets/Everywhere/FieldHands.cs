using UnityEngine;
using UnityEngine.Rendering;

// Evaluate after both the walking camera and the submarine suspension.
[DefaultExecutionOrder(110)]
public sealed class FieldHands : MonoBehaviour
{
    readonly FirstPersonArm[] arms = new FirstPersonArm[2];
    Rigidbody body;
    Movement walker;
    inventory bag;
    Transform rig;
    Material sleeve, skin, rubber;
    AudioSource rustle;
    float phase, gait, lift, reach, reachSeconds, airborne;
    Vector3 previousAim,handLag;
    Vector3 reachPoint;
    bool pointing;
    Transform doorLeaf,rail;
    float latchSide;
    Vector3 latch;
    public static void Pull(Transform pivot)
    {
        if(!pivot)return;
        var hands=FindFirstObjectByType<FieldHands>();
        if(!hands || hands.atHelm)return;
        // The imported leaf pivots about the positive Z jamb. Its handle is
        // part of the same mesh, 107.36 / 241.97 above the foot of the panel.
        if(!pivot.parent || !pivot.parent.name.StartsWith("Door_5Prefab"))
        {
            Reach(pivot.position+Vector3.up);
            return;
        }
        var root=pivot.parent;
        float face=Mathf.Sign(Vector3.Dot(root.right,hands.transform.position-root.position));
        // The two reverse copies of the imported mesh have different origins.
        float barCenter=face>0 ? .422f : -.862f;
        var target=root.TransformPoint(new Vector3(barCenter,5.368f,-face*.68f));
        Reach(target,.63f);
        hands.doorLeaf=pivot;
        hands.latchSide=face;
        if(!hands.rail)
        {
            hands.rail=new GameObject("Latch grip").transform;
            hands.rail.SetParent(hands.transform,false);
        }
        hands.rail.localScale=Vector3.one*(.128f*Mathf.Abs(root.lossyScale.y));
        hands.latch=pivot.InverseTransformPoint(target);
    }
    Transform pickup;
    Quaternion initialRotation;
    float pickupScale;
    item shown;
    MeshFilter prop;
    MeshRenderer propSurface;
    bool relayGrip;
    bool atHelm;
    ShipStorySet console;
    Car driver;
    Transform wheel;
    float turn;
    Transform binnacle;
    readonly Transform[] levers = new Transform[2], contacts = new Transform[2], needles = new Transform[2];

    void Gauge(int index,Vector3 position,float radius)
    {
        var dial=console.Group(index==0 ? "Speed" : driver ? "Steering angle" : "Vertical rate",position,binnacle);
        dial.localScale=Vector3.one*radius;
        console.Rod(dial,"Bezel",Vector3.back*.05f,Vector3.forward*.28f,2,console.steel);
        console.Rod(dial,"Face",Vector3.back*.065f,Vector3.zero,1.83f,console.rubber);
        for(int tick=0;tick<=24;tick++)
        {
            var v=Quaternion.Euler(0,0,120-tick*10)*Vector3.up;
            var mark=console.Box(dial,"Scale",v*.764f+Vector3.back*.077f,
                new Vector3(.026f,tick%4==0?.21f:.095f,.016f),tick>20 && index==0 ? console.red : console.green);
            mark.localRotation=Quaternion.Euler(0,0,120-tick*10);
        }
        var pivot=needles[index]=console.Group("Pointer",Vector3.back*.099f,dial);
        console.Box(pivot,"Needle",Vector3.up*.29f,new Vector3(.039f,.83f,.025f),console.amber);
        console.Rod(pivot,"Pin",Vector3.back*.09f,Vector3.zero,.18f,console.steel);
    }

    public void ShowCockpit(bool active)
    {
        rig.gameObject.SetActive(active);
        foreach (var arm in arms) arm.cuff.gameObject.SetActive(active);
        binnacle.gameObject.SetActive(active);
        enabled = active;
    }

    void SteeringWheel(CampaignArt art)
    {
        console = new ShipStorySet(transform, art.bulkheadSteel, null);
        binnacle = console.Group("Dashboard", Vector3.zero);
        console.Box(binnacle, "Dash", new Vector3(0,-.335f,.66f), new Vector3(1.7f,.28f,.23f), console.rubber);
        console.Box(binnacle, "Instrument cluster", new Vector3(0,-.207f,.61f),
            new Vector3(.35f,.085f,.19f), art.bulkheadSteel);
        Gauge(0,new Vector3(-.052f,-.187f,.506f),.037f);
        Gauge(1,new Vector3(.052f,-.187f,.506f),.037f);
        foreach (int side in new[]{-1,1})
            console.Rod(binnacle, "Windscreen pillar", new Vector3(.63f*side,-.26f,.71f),
                new Vector3(.67f*side,.44f,.56f), .061f,console.rubber);
        wheel = console.Group("Steering wheel", new Vector3(0,-.243f,.427f),binnacle);
        for(int i=0;i<2;i++)
        {
            float side=2*i-1;
            var axis=contacts[i]=console.Group("Wheel grip",new Vector3(side*.156f,.068f,0),wheel);
            axis.localRotation=Quaternion.Euler(0,0,side*23.6f);
            axis.localScale=Vector3.one*.035f;
        }
        for (int i=0; i<36; i++)
        {
            var a = Quaternion.Euler(0,0,i*10) * Vector3.up;
            var b = Quaternion.Euler(0,0,(i+1)*10) * Vector3.up;
            console.Rod(wheel,"Wheel rim",a*.17f,b*.17f,.035f,(i==0 || i==35)?console.amber:console.rubber);
        }
        console.Box(wheel,"Crossbar",Vector3.zero,new Vector3(.326f,.028f,.039f),console.steel);
        console.Oval(wheel,"Hub",Vector3.zero,new Vector3(.132f,.12f,.079f),console.rubber);
        console.Oval(wheel,"Horn",Vector3.back*.035f,new Vector3(.053f,.053f,.015f),art.bulkheadSteel);
        foreach (var mesh in binnacle.GetComponentsInChildren<Renderer>()) mesh.shadowCastingMode = ShadowCastingMode.Off;
    }

    void InstrumentPanel(CampaignArt art)
    {
        console = new ShipStorySet(transform, art.bulkheadSteel, null);
        binnacle = console.Group("Pilot station", Vector3.zero);
        var dash = console.Box(binnacle, "Instrument hood", new Vector3(0,-.339f,.525f),
            new Vector3(.9f,.12f,.29f), console.rubber);
        dash.localRotation = Quaternion.Euler(-14, 0, 0);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1 : 1;
            var grip = levers[i] = console.Group("Control column", Vector3.zero, binnacle);
            contacts[i]=console.Group("Lever grip",Vector3.zero,grip);
            contacts[i].localScale=Vector3.one*.045f;
            Gauge(i,new Vector3(side*.043f,-.219f,.53f),.037f);
            console.Box(binnacle,"Gauge housing",new Vector3(side*.043f,-.244f,.558f),
                new Vector3(.085f,.133f,.051f),console.rubber);
            for(int j=0;j<4;j++)
            {
                float y=.051f+.005f*j;
                console.Rod(grip,"Grip ridge",Vector3.up*y,Vector3.up*(y+.0025f),.047f,console.steel);
            }
            console.Rod(grip, "Stem", Vector3.down*.24f, Vector3.zero, .026f, console.steel);
            console.Rod(grip, "Knurled grip", Vector3.down*.072f, Vector3.up*.069f, .045f, console.rubber);
            console.Rod(grip, "Cap", Vector3.up*.069f, Vector3.up*.078f, .042f, console.amber);
            for (int j = 0; j < 5; j++)
            {
                var point = new Vector3(side*(.057f+.014f*j),-.267f,.54f);
                console.Box(binnacle, "Trim indicator", point, new Vector3(.01f,.009f,.025f),
                    j == 4 ? console.amber : console.green);
            }
            console.Rod(binnacle, "Canopy strut", new Vector3(.44f*side,-.33f,.6f),
                new Vector3(.84f*side,.44f,.67f), .047f, console.steel);
        }
        foreach (var mesh in binnacle.GetComponentsInChildren<Renderer>())
            mesh.shadowCastingMode = ShadowCastingMode.Off;
    }

    public void Setup(Rigidbody actor, Movement player, inventory slots)
    {
        // The base player prefab has a nonuniform scale. Cancel it before the look rotation
        // so pitching the camera never stretches the skinned mesh or a held object.
        if (player && transform.parent == actor.transform && actor.transform.lossyScale != Vector3.one)
        {
            var pivot = new GameObject("View origin").transform;
            pivot.SetParent(actor.transform, false);
            var scale = actor.transform.lossyScale;
            pivot.localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
            transform.SetParent(pivot, true);
            transform.localScale = Vector3.one;
        }
        body = actor;
        walker = player;
        atHelm = !player;
        bag = slots;
        var art = Resources.Load<CampaignArt>("CampaignArt");
        sleeve = Fabric(art, art.armAlbedo);
        skin = Fabric(art, art.handAlbedo);
        rubber = Fabric(art, null);
        rubber.color = new Color(.06f,.085f,.10f);
        rig = FirstPersonArm.Bind(art.armsModel, transform, arms, sleeve, skin, rubber);
        var camera = GetComponent<Camera>();
        camera.nearClipPlane = Mathf.Min(.045f, camera.nearClipPlane);
        rustle = gameObject.AddComponent<AudioSource>();
        rustle.playOnAwake = false;
        rustle.clip = art.clothSound;
        rustle.volume = .18f;
        driver = actor.GetComponent<Car>();
        if (driver) SteeringWheel(art);
        else if (atHelm) InstrumentPanel(art);
        if (atHelm || bag)
        {
            foreach (var m in new[]{ sleeve, skin })
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
                m.SetColor("_EmissionColor", new Color(.05f,.077f,.094f));
            }
        }
        if (bag)
        {
            var model = new GameObject("Held component", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(transform, false);
            prop = model.GetComponent<MeshFilter>();
            propSurface = model.GetComponent<MeshRenderer>();
            propSurface.shadowCastingMode = ShadowCastingMode.Off;
            model.SetActive(false);
        }
    }

    static Material Fabric(CampaignArt art, Texture2D texture)
    {
        var material = new Material(art.bulkheadSteel.shader);
        material.SetTexture("_BaseMap", texture);
        material.SetFloat("_Smoothness", .29f);
        return material;
    }

    // Copy only the visible geometry. Inventory already owns the real item and
    // its behaviour, including audio and collision, throughout the handoff.
    public static void Take(GameObject source)
    {
        var hands=FindFirstObjectByType<FieldHands>();
        if(!hands || hands.atHelm || !source)return;
        var meshes=source.GetComponentsInChildren<MeshFilter>(true);
        Bounds bounds=default;
        bool found=false;
        foreach(var mesh in meshes)
        {
            if(!mesh.sharedMesh || !mesh.TryGetComponent<MeshRenderer>(out var surface))continue;
            if(!found)bounds=surface.bounds;
            else bounds.Encapsulate(surface.bounds);
            found=true;
        }
        Reach(found ? bounds.center : source.transform.position,.72f);
        if(!found)return;
        var carried=hands.pickup=new GameObject("Pickup in transit").transform;
        carried.position=bounds.center;
        carried.SetParent(hands.transform,true);
        hands.initialRotation=carried.rotation;
        hands.pickupScale=Mathf.Min(1,.205f/Mathf.Max(.001f,bounds.size.magnitude));
        CopyGeometry(meshes,carried);
    }

    internal static void CopyGeometry(MeshFilter[] meshes,Transform carried)
    {
        foreach(var mesh in meshes)
        {
            if(!mesh.sharedMesh || !mesh.TryGetComponent<MeshRenderer>(out var surface))continue;
            var model=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            model.transform.SetPositionAndRotation(mesh.transform.position,mesh.transform.rotation);
            model.transform.localScale=mesh.transform.lossyScale;
            model.transform.SetParent(carried,true);
            model.GetComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            var r=model.GetComponent<MeshRenderer>();
            r.sharedMaterials=surface.sharedMaterials;
            r.shadowCastingMode=ShadowCastingMode.Off;
        }
    }

    public static void Reach(Vector3 point, float seconds = .55f,bool pointFinger=false)
    {
        var hands = FindFirstObjectByType<FieldHands>();
        if (!hands || hands.atHelm) return;
        if(hands.pickup)Destroy(hands.pickup.gameObject);
        hands.pickup=null;
        hands.doorLeaf=null;
        hands.pointing=pointFinger;
        hands.reachPoint = point;
        hands.reachSeconds = seconds;
        hands.reach = 1;
        if (hands.rustle.clip) hands.rustle.Play();
    }

    void ShowSelection()
    {
        if (!bag || !prop) return;
        var selected = bag.SelectedItem;
        if (shown == selected && prop.gameObject.activeSelf == (bool)selected) return;
        foreach(Transform child in prop.transform){
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        shown = selected;
        prop.gameObject.SetActive(false);
        if (!selected) return;
        MeshFilter mesh=null;
        float largest=0;
        foreach(var part in selected.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!part.sharedMesh || !part.GetComponent<MeshRenderer>())continue;
            float size=Vector3.Scale(part.sharedMesh.bounds.size,part.transform.lossyScale).sqrMagnitude;
            if(size>largest){mesh=part;largest=size;}
        }
        if(!mesh)return;
        prop.sharedMesh = mesh.sharedMesh;
        propSurface.sharedMaterials = mesh.GetComponent<MeshRenderer>().sharedMaterials;
        var scale = mesh.transform.lossyScale;
        float length = Vector3.Scale(mesh.sharedMesh.bounds.size, scale).magnitude;
        prop.transform.localScale = scale * (.18f / Mathf.Max(length, .001f));
        propSurface.enabled=true;
        if(selected.transform.Find("Service fitting"))
        {
            relayGrip=selected.transform.Find("Service fitting/Relay chassis")!=null;
            // Centre the grip on the body while keeping the valve and terminals visible.
            propSurface.enabled=false;
            var holder=new GameObject("Assembly").transform;
            holder.position=mesh.transform.TransformPoint(mesh.sharedMesh.bounds.center);
            CopyGeometry(selected.GetComponentsInChildren<MeshFilter>(true),holder);
            prop.transform.localScale=Vector3.one;
            holder.SetParent(prop.transform,false);
            holder.localPosition=Vector3.zero;
            holder.localScale=Vector3.one*(.21f/Mathf.Max(length,.001f));
        }
        prop.gameObject.SetActive(true);
    }

    readonly Transform[] bareWrists=new Transform[2];
    public MorningRoutine Morning {get;set;}
    Material bareHand;
    Mesh wristBridge;
    // Local Y follows the bisector of the palm and forearm. Narrow the joint
    // towards the wrist and tuck both ends under the imported skin.
    static Mesh WristBridge()
    {
        const int steps=32;
        var rings=new Vector3[]{
            new(.022f,-.083f,.028f), new(.030f,-.060f,.039f),
            new(.031f,-.040f,.042f), new(.031f,-.020f,.042f),
            new(.030f,.002f,.041f), new(.029f,.020f,.040f),
            new(.026f,.036f,.036f), new(.016f,.052f,.023f)
        };
        var points=new Vector3[steps*rings.Length];
        var uv=new Vector2[points.Length];
        var triangles=new int[6*steps*(rings.Length-1)];
        int t=0;
        for(int row=0;row<rings.Length;row++){
            var r=rings[row];
            for(int i=0;i<steps;i++){
                float angle=i*(2*Mathf.PI/steps);
                int n=row*steps+i;
                points[n]=new Vector3(Mathf.Cos(angle)*r.x,r.y,Mathf.Sin(angle)*r.z);
                uv[n]=new Vector2(.5f+.18f*Mathf.Cos(angle),.5f+r.y*3);
                if(row==0)continue;
                int next=row*steps+(i+1)%steps;
                triangles[t++]=n-steps; triangles[t++]=n; triangles[t++]=next-steps;
                triangles[t++]=next-steps; triangles[t++]=n; triangles[t++]=next;
            }
        }
        var result=new Mesh{name="Wrist contour",vertices=points,uv=uv,triangles=triangles};
        result.RecalculateNormals();
        result.RecalculateTangents();
        result.RecalculateBounds();
        return result;
    }
    public void Dress(bool dressed)
    {
        if(!rig)return;
        if(!bareHand)
        {
            // The hand atlas includes the glove. Use a central skin patch from the forearm instead.
            bareHand=new Material(sleeve){name="Bare palms"};
            bareHand.SetTextureScale("_BaseMap",new Vector2(.42f,.42f));
            bareHand.SetTextureOffset("_BaseMap",new Vector2(.29f,.29f));
            bareHand.SetFloat("_BumpScale",.38f);
        }
        for(int i=0;i<2;i++)
        {
            var cuff=arms[i].cuff;
            foreach(var r in cuff.GetComponentsInChildren<Renderer>(true))
                if(r.transform!=bareWrists[i])r.enabled=false;
            if(!bareWrists[i])
            {
                if(!wristBridge)wristBridge=WristBridge();
                var joint=new GameObject("Wrist",typeof(MeshFilter),typeof(MeshRenderer));
                joint.GetComponent<MeshFilter>().sharedMesh=wristBridge;
                var surface=joint.GetComponent<Renderer>();
                surface.sharedMaterial=bareHand;
                surface.shadowCastingMode=ShadowCastingMode.Off;
                bareWrists[i]=joint.transform;
                joint.transform.SetParent(cuff,false);
                joint.transform.localScale=Vector3.one;
            }
            bareWrists[i].gameObject.SetActive(!dressed);
        }
        foreach(var mesh in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var slots=mesh.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
                if(slots[i]==skin || slots[i]==bareHand)slots[i]=dressed ? skin : bareHand;
            mesh.sharedMaterials=slots;
        }
    }

    readonly float[] fingerClosure=new float[2];
    void LateUpdate()
    {
        if (!rig || !body) return;
        if(walker && walker.OnFoot)
        {
            var movement=transform.InverseTransformDirection(previousAim-transform.forward);
            previousAim=transform.forward;
            var lag=Vector3.ClampMagnitude(new Vector3(movement.x,movement.y,0)*
                (.012f/Mathf.Max(Time.deltaTime,.003f)),.024f);
            handLag=Vector3.Lerp(handLag,lag,1-Mathf.Exp(-11*Time.deltaTime));
        }
        if(Morning && (Morning.Busy || Morning.Carrying))
        {
            if(prop)prop.gameObject.SetActive(false);
            Morning.Pose(arms);
            return;
        }
        if(pickup && reach<=0)
        {
            Destroy(pickup.gameObject);
            pickup=null;
        }
        if(pickup && prop)prop.gameObject.SetActive(false);
        else ShowSelection();
        var speed = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude;
        float pace = walker ? Mathf.Clamp01(speed / Mathf.Max(1, walker.runSpeed)) : 0;
        airborne = Mathf.MoveTowards(airborne, walker && walker.Airborne ? 1f : 0f, Time.deltaTime * 6f);
        gait = Mathf.MoveTowards(gait, pace * (1-airborne), 4 * Time.deltaTime);
        phase = walker ? walker.StridePhase + Mathf.PI*.5f : 0;
        lift = Mathf.Lerp(lift, Mathf.Clamp(body.linearVelocity.y * -.007f, -.04f, .04f), Time.deltaTime * 9);
        if (reach > 0) reach = Mathf.Max(0, reach - Time.deltaTime / reachSeconds);
        if(reach<=0)doorLeaf=null;
        if(doorLeaf)
        {
            reachPoint=doorLeaf.TransformPoint(latch);
            Vector3 normal=-latchSide*doorLeaf.right;
            rail.SetPositionAndRotation(reachPoint,Quaternion.LookRotation(normal,Vector3.Cross(normal,Vector3.up)));
        }
        var extension = Mathf.Sin(reach * Mathf.PI);
        if(doorLeaf || pointing)
            extension=Mathf.SmoothStep(0,1,Mathf.Min(reach,1-reach)/.4f);
        if(doorLeaf && walker && walker.isActiveAndEnabled && Time.timeScale>0
            && Vector3.Dot(transform.forward,rail.forward)>.3f)
        {
            // Lean the upper body over the latch. Movement supplies the unoffset
            // eye position each frame, so this never moves the capsule or accumulates.
            var toward=rail.position-transform.position;
            var lean=Vector3.ClampMagnitude(toward-rail.forward*.49f+Vector3.up*.25f-transform.right*.17f,.52f);
            lean*=extension*(1-Mathf.SmoothStep(0,1,(toward.magnitude-1.28f)/.35f));
            if(Physics.SphereCast(transform.position,.11f,lean.normalized,out var wall,lean.magnitude,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                lean=Vector3.ClampMagnitude(lean,Mathf.Max(0,wall.distance-.03f));
            var anchor=rail.position;
            transform.position+=lean;
            rail.position=anchor;
        }
        var steering = transform.InverseTransformDirection(body.linearVelocity);
        if (driver)
        {
            turn = Mathf.MoveTowards(turn, driver.Steering * -33f, Time.deltaTime * 110f);
            wheel.localRotation = Quaternion.Euler(-14, 0, turn);
        }
        if(atHelm)
        {
            float gaugeSpeed=Mathf.Clamp01(body.linearVelocity.magnitude/(driver?36f:12f));
            float input=driver ? driver.Steering : Mathf.Clamp(body.linearVelocity.y/5,-1,1);
            needles[0].localRotation=Quaternion.Euler(0,0,120-240*gaugeSpeed);
            needles[1].localRotation=Quaternion.Euler(0,0,-input*116);
        }
        for (int i = 0; i < arms.Length; i++)
        {
            float side = i == 0 ? -1 : 1;
            var arm = arms[i];
            bool holding = i == 1 && shown && !pickup;
            float swing=Mathf.Sin(phase)*gait*side;
            float counterSwing=Mathf.Cos(phase)*gait*side;
            var shoulder = transform.TransformPoint(new Vector3(side * .205f, -.235f + counterSwing*.009f, -.105f + swing*.026f));
            var rest = new Vector3(side * .213f + swing * .016f, -.235f + swing * .037f + gait * .022f + lift, .352f + swing * .068f);
            if (holding) rest = new Vector3(.18f, -.184f + swing * .01f, .34f);
            else if (!atHelm && !driver)
                shoulder+=transform.right*(side*.011f*counterSwing);
            if (!atHelm && !driver)
            {
                float sprint = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,.93f,gait));
                var relaxed = new Vector3(side*.247f, -.32f + .038f*swing, .285f);
                var running = new Vector3(side*(.21f-.058f*swing), -.31f+.108f*swing, .235f+.14f*swing);
                var leap = new Vector3(side*.256f, -.218f + side*.034f, .29f);
                if (!holding)
                {
                    float direction = Mathf.Clamp(Vector3.Dot(body.linearVelocity,Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized)/2,-1,1);
                    relaxed.z+=swing*.105f*direction;
                    rest = Vector3.Lerp(Vector3.Lerp(relaxed,running,sprint),leap,airborne);
                }
                else rest += new Vector3(.012f*counterSwing,.032f*swing+.04f*airborne,.038f*swing);
            }
            if (!atHelm && !driver) rest+=handLag*(holding?.42f:1f);
            if (driver)
            {
                var point = wheel.TransformPoint(new Vector3(side * .156f,.068f,0));
                rest = transform.InverseTransformPoint(point) + new Vector3(side*.04f,-.024f,-.079f);
            }
            else if (atHelm)
                rest = new Vector3(.195f * side + steering.x * .002f, -.166f, .352f + steering.z * .002f);
            rest.y += .005f * Mathf.Sin(Time.time * 2 + i * .35f);
            float action = i == 1 ? extension : 0;
            Vector3 localGoal = transform.InverseTransformPoint(reachPoint);
            if(doorLeaf || pointing)
            {
                // Reach from the shoulder to the surface, allowing for the
                // distance from wrist to either the curled palm or index tip.
                var start=transform.InverseTransformPoint(shoulder);
                var axis=(localGoal-start).normalized;
                localGoal-=axis*(pointing?.178f:.108f);
                localGoal+=new Vector3(pointing?.015f:.035f,pointing?-.022f:0,0);
                localGoal.z=Mathf.Clamp(localGoal.z,.19f,.55f);
                shoulder+=transform.forward*(action*.1f);
            }
            else localGoal.z=.47f;
            localGoal.x=Mathf.Clamp(localGoal.x,-.21f,.40f);
            localGoal.y=Mathf.Clamp(localGoal.y,-.46f,.14f);
            Vector3 target = transform.TransformPoint(Vector3.Lerp(rest, localGoal, action));
            bool taking=i==1 && pickup;
            bool grip = holding || atHelm || (taking && reach<.53f) || (doorLeaf && action>.77f);
            bool pull=i==1 && doorLeaf && Vector3.Dot(transform.forward,rail.forward)>.18f
                && Vector3.Distance(rail.position,transform.position)<.86f;
            if (atHelm && !driver)
                levers[i].localPosition = rest + new Vector3(-side*.045f,.021f,.086f);
            fingerClosure[i]=Mathf.MoveTowards(fingerClosure[i],grip?1:0,Time.deltaTime*(grip?8:6));
            arm.Pose(transform, shoulder, target, side, grip, false, grip, action,
                Mathf.Lerp(.14f + gait*.19f + counterSwing*.055f + action*.24f,.62f,fingerClosure[i]), atHelm || pull, pointing ? action : 0,
                atHelm ? contacts[i] : pull ? rail : null, atHelm ? 1 : pull ? action : 0, pull);
            if(taking)
            {
                float approach=Mathf.SmoothStep(0,1,(.82f-reach)/.37f);
                float stow=Mathf.SmoothStep(0,1,(.24f-reach)/.24f);
                var palm=arm.middleKnuckle.position-transform.right*.029f+transform.forward*.023f;
                pickup.position=Vector3.Lerp(reachPoint,palm,approach)-transform.up*(stow*.31f);
                pickup.rotation=Quaternion.Slerp(initialRotation,transform.rotation*Quaternion.Euler(12,24,0),approach);
                pickup.localScale=Vector3.one*Mathf.Lerp(1,pickupScale,approach);
            }
            if (holding && prop && prop.sharedMesh)
            {
                prop.transform.SetPositionAndRotation(arm.middleKnuckle.position-transform.right*.029f+transform.forward*.023f,
                    transform.rotation * Quaternion.Euler(12, 24, 0));
                if(!propSurface.enabled)
                {
                    prop.transform.position+=transform.up*.047f-transform.right*.012f;
                    if(relayGrip)prop.transform.position+=transform.forward*.027f+transform.right*.019f;
                }
                else prop.transform.position -= prop.transform.TransformVector(prop.sharedMesh.bounds.center);
            }
        }
    }

    void OnDestroy()
    {
        console?.Dispose();
        Destroy(wristBridge);
        Destroy(bareHand);
        Destroy(sleeve);
        Destroy(skin);
        Destroy(rubber);
    }
}

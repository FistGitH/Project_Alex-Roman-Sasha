using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A separate visual skeleton keeps the first-person body independent of the
// non-uniform player collider. All articulation is in metres before scene scaling.
[DefaultExecutionOrder(135)]
public sealed class FieldBody : MonoBehaviour
{
    readonly Transform[] thigh=new Transform[2], shin=new Transform[2], boot=new Transform[2];
    readonly float[] floorOffset=new float[2];
    readonly List<Object> owned=new List<Object>();
    readonly RaycastHit[] hits=new RaycastHit[12];
    Movement walker;
    readonly Vector3[] soleNormal={Vector3.up,Vector3.up};
    float clothWater, leatherWater;
    int clothStep,leatherStep;
    readonly Color dryCloth=new(.33f,.395f,.414f), dryLeather=new(.285f,.213f,.15f);
    internal void Weathering(float rainfall,float ground)
    {
        float rain=walker && walker.OnFoot ? rainfall : 0;
        float contact=walker && walker.OnFoot && !walker.Airborne ? ground : 0;
        clothWater=Mathf.MoveTowards(clothWater,rain,Time.deltaTime*(rain>clothWater?.085f:.012f));
        float bootTarget=Mathf.Max(contact,rain);
        leatherWater=Mathf.MoveTowards(leatherWater,bootTarget,Time.deltaTime*(bootTarget>leatherWater?.65f:.025f));
        // These instances belong to this player. Never change the source fabric.
        int next=Mathf.RoundToInt(clothWater*64);
        if(next!=clothStep){
            clothStep=next;
            WetFinish(canvas,dryCloth,next/64f,.21f,.45f);
            WetFinish(trim,new Color(.189f,.222f,.249f),next/64f,.26f,.48f);
        }
        next=Mathf.RoundToInt(leatherWater*64);
        if(next!=leatherStep){
            leatherStep=next;
            WetFinish(hide,dryLeather,next/64f,.42f,.74f);
        }
    }

    static void WetFinish(Material surface,Color dry,float amount,float matte,float glossy)
    {
        var tint=dry*(1-.29f*amount);
        tint.a=dry.a;
        surface.SetColor("_BaseColor",tint);
        surface.SetFloat("_Smoothness",Mathf.Lerp(matte,glossy,amount));
        surface.SetColor("_EmissionColor",tint.linear*.092f);
    }
    float jumpPose;
    Camera eyes;
    Rigidbody body;
    Transform rig,torso;
    ShipStorySet kit;
    Material canvas,trim,sole,hide,thread;
    float phase,pace,scale;
    public float Seated {get;set;}
    Vector3 travel;

    public void Bind(Movement player)
    {
        walker=player;
        eyes=walker.View;
        body=player.GetComponent<Rigidbody>();
        scale=walker.standCameraHeight/1.74f;
        rig=new GameObject("First person | field uniform").transform;
        rig.SetParent(transform,false);
        rig.localScale=Vector3.one*scale;
        var art=Resources.Load<CampaignArt>("CampaignArt");
        kit=new ShipStorySet(rig,art.bulkheadSteel,null);
        Material Finish(string label,Color tint,float gloss,bool fabric=false)
        {
            var m=new Material(art.bulkheadSteel.shader){name=label};
            m.SetColor("_BaseColor",tint);
            m.SetFloat("_Smoothness",gloss);
            if(fabric && art.canvasFabric)
            {
                m.SetTexture("_BumpMap",art.canvasFabric.GetTexture("_BumpMap"));
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale",.43f);
                m.SetTextureScale("_BaseMap",new Vector2(1.7f,1.9f));
            }
            // Very weak skylight floor for dark, indirect-lit passages.
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",tint.linear*.092f);
            owned.Add(m);
            return m;
        }
        canvas=Finish("Storm twill",dryCloth,.21f,true);
        trim=Finish("Cordura",new Color(.189f,.222f,.249f),.26f,true);
        sole=Finish("Rubber tread",new Color(.047f,.055f,.061f),.2f);
        hide=Finish("Work boot leather",dryLeather,.42f,true);
        thread=Finish("Waxed cord",new Color(.58f,.52f,.40f),.3f);
        torso=kit.Group("Jacket",Vector3.zero);
        Loft(torso,"Field jacket",canvas,.006f,
            new(-.124f,.162f,.088f,-.015f),new(-.08f,.184f,.115f,0),new(.04f,.19f,.126f,0),
            new(.115f,.174f,.112f,0),new(.165f,.177f,.123f,0),new(.19f,.169f,.118f,0),
            new(.25f,.178f,.123f,0),new(.34f,.18f,.128f,0),new(.43f,.208f,.133f,-.012f),
            new(.50f,.216f,.127f,-.024f),new(.555f,.15f,.085f,-.044f),new(.58f,.081f,.055f,-.056f));
        Loft(torso,"Duty belt",sole,0,new(.05f,.193f,.133f,0),new(.106f,.19f,.13f,0));
        kit.Box(torso,"Clasp",new Vector3(0,.08f,.137f),new Vector3(.076f,.051f,.015f),kit.steel);
        kit.Box(torso,"Inset",new Vector3(0,.08f,.148f),new Vector3(.053f,.031f,.009f),sole);
        kit.Rod(torso,"Zip",new Vector3(0,.119f,.123f),new Vector3(0,.465f,.121f),.012f,trim);
        for(int s=-1;s<=1;s+=2)
        {
            var pocket=kit.Group("Chest panel",new Vector3(s*.105f,.317f,.10f),torso);
            pocket.localRotation=Quaternion.Euler(0,s*26,0);
            kit.Box(pocket,"Map pocket",Vector3.zero,new Vector3(.116f,.147f,.025f),trim);
            kit.Box(pocket,"Flap",new Vector3(0,.049f,.016f),new Vector3(.12f,.048f,.012f),canvas);
            kit.Box(pocket,"Webbing",new Vector3(0,.012f,.02f),new Vector3(.024f,.062f,.01f),sole);
            kit.Oval(pocket,"Snap",new Vector3(0,.002f,.025f),new Vector3(.013f,.013f,.005f),kit.steel);
            for(int j=0;j<10;j++)
                kit.Box(pocket,"Hem",new Vector3(-.052f+j*.0115f,.031f,.0225f),new Vector3(.007f,.0015f,.001f),thread);
            kit.Box(torso,"Belt loop",new Vector3(s*.083f,.076f,.117f),new Vector3(.021f,.086f,.021f),trim);
        }
        kit.Box(torso,"Slider",new Vector3(0,.354f,.132f),new Vector3(.013f,.019f,.009f),kit.steel);
        kit.Rod(torso,"Zip pull",new Vector3(0,.355f,.141f),new Vector3(.007f,.323f,.146f),.006f,kit.steel);
        for(int i=0;i<2;i++)MakeLeg(i,i*2-1);
        if(gameObject.scene.name=="TheLand_Scene")
        {
            uniform=rig.GetComponentsInChildren<Renderer>(true);
            skin=Finish("Morning skin",new Color(.74f,.535f,.414f),.26f);
            var shorts=Finish("Cotton",new Color(.122f,.161f,.215f),.15f,true);
            Loft(torso,"Torso",skin,0,new(.022f,.16f,.11f,0),new(.16f,.166f,.106f,0),
                new(.28f,.17f,.11f,0),new(.408f,.208f,.133f,-.015f),new(.5f,.21f,.126f,-.025f),
                new(.56f,.141f,.092f,-.046f),new(.59f,.08f,.055f,-.056f));
            Loft(torso,"Boxers",shorts,.001f,new(-.14f,.155f,.098f,0),new(-.06f,.19f,.126f,0),
                new(.027f,.18f,.124f,0),new(.09f,.173f,.115f,0));
            Loft(torso,"Waistband",trim,0,new(.062f,.181f,.122f,0),new(.098f,.175f,.117f,0));
            for(int i=0;i<2;i++)
            {
                Loft(thigh[i],"Shorts",shorts,.002f,new(-.213f,.093f,.105f,0),new(-.09f,.102f,.114f,0),new(.012f,.094f,.101f,0));
                Loft(thigh[i],"Thigh",skin,0,new(-.46f,.063f,.067f,0),new(-.36f,.076f,.079f,0),new(-.15f,.087f,.10f,0));
                kit.Oval(shin[i],"Kneecap",Vector3.zero,new(.135f,.14f,.148f),skin);
                Loft(shin[i],"Calf",skin,0,new(-.49f,.039f,.044f,0),new(-.35f,.042f,.047f,-.004f),
                    new(-.155f,.065f,.071f,-.014f),new(-.07f,.059f,.061f,-.005f),new(0,.061f,.063f,0));
                kit.Oval(boot[i],"Heel",new(0,.064f,0),new(.094f,.121f,.137f),skin);
                kit.Oval(boot[i],"Foot",new(0,.046f,.081f),new(.113f,.088f,.211f),skin);
                for(int j=0;j<5;j++)kit.Oval(boot[i],"Toe",new((2*i-1)*(-.039f+j*.021f),.028f,.184f-j*.006f),
                    new(.026f-j*.0017f,.042f-j*.003f,.066f-j*.005f),skin);
            }
            foreach(var r in rig.GetComponentsInChildren<Renderer>(true))
                if(System.Array.IndexOf(uniform,r)<0)home.Add(r);
            Dress(false);
        }
    }

    // Use the very same jacket mesh and fasteners on the peg and on the player.
    public Transform HangingJacket(Transform hook)
    {
        var coat=Instantiate(torso,hook,false);
        coat.localPosition=new(0,-.55f,0);
        foreach(var r in coat.GetComponentsInChildren<Renderer>(true))
            r.enabled=r.name!="Torso" && r.name!="Boxers" && r.name!="Waistband";
        for(int i=-1;i<=1;i+=2)
        {
            var sleeve=kit.Group("Sleeve",new Vector3(i*.187f,.474f,0),coat);
            sleeve.localRotation=Quaternion.Euler(-6,0,i*7);
            Loft(sleeve,"Twill",canvas,.004f,new(-.57f,.05f,.06f,0),new(-.53f,.07f,.065f,0),
                new(-.326f,.075f,.071f,0),new(-.264f,.071f,.072f,0),new(-.045f,.084f,.08f,0),
                new(.023f,.067f,.068f,0),new(.057f,.02f,.026f,0));
            Loft(sleeve,"Binding",trim,.001f,new(-.591f,.057f,.056f,0),new(-.544f,.067f,.067f,0));
        }
        return coat;
    }

    Renderer[] uniform;
    readonly List<Renderer> home=new();
    Material skin;
    public void Dress(bool dressed)
    {
        if(uniform==null)return;
        foreach(var r in uniform)r.enabled=dressed;
        foreach(var r in home)r.enabled=!dressed;
        eyes.GetComponent<FieldHands>()?.Dress(dressed);
    }

    // Each section stores height, half-width, depth and forward offset.
    void Loft(Transform parent,string label,Material surface,float fold,params Vector4[] profile)
    {
        const int steps=48;
        int n=(steps+1)*profile.Length;
        var points=new Vector3[n];
        var uv=new Vector2[n];
        var tris=new int[(profile.Length-1)*steps*6];
        int t=0;
        for(int row=0;row<profile.Length;row++)
        for(int j=0;j<=steps;j++)
        {
            var p=profile[row];
            float u=(float)j/steps,a=u*2*Mathf.PI;
            float wrinkle=fold*(Mathf.Sin(a*7+p.x*29)+.5f*Mathf.Cos(a*11-p.x*51));
            int k=row*(steps+1)+j;
            points[k]=new Vector3((p.y+wrinkle)*Mathf.Cos(a),p.x,(p.z+wrinkle)*Mathf.Sin(a)+p.w);
            uv[k]=new Vector2(u,p.x*2);
            if(row==profile.Length-1 || j==steps)continue;
            int b=k+steps+1;
            tris[t++]=k;tris[t++]=b;tris[t++]=k+1;
            tris[t++]=b;tris[t++]=b+1;tris[t++]=k+1;
        }
        var mesh=new Mesh{name=label,vertices=points,uv=uv,triangles=tris};
        mesh.RecalculateNormals();
        var normals=mesh.normals;
        for(int i=0;i<n;i+=steps+1)normals[i]=normals[i+steps]=(normals[i]+normals[i+steps]).normalized;
        mesh.normals=normals;
        mesh.RecalculateTangents();
        owned.Add(mesh);
        var part=kit.Group(label,Vector3.zero,parent).gameObject;
        part.AddComponent<MeshFilter>().sharedMesh=mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial=surface;
    }

    void MakeLeg(int index,int side)
    {
        var upper=thigh[index]=kit.Group("Trouser leg "+side,Vector3.zero);
        var lower=shin[index]=kit.Group("Gaiter "+side,Vector3.zero);
        var foot=boot[index]=kit.Group("Boot "+side,Vector3.zero);
        Loft(upper,"Cargo trousers",canvas,.003f,
            new(-.49f,.048f,.05f,0),new(-.45f,.066f,.065f,0),new(-.405f,.086f,.083f,0),
            new(-.38f,.076f,.079f,0),new(-.35f,.085f,.088f,0),new(-.30f,.082f,.09f,0),
            new(-.185f,.095f,.106f,0),new(-.114f,.101f,.116f,0),new(-.04f,.104f,.105f,0),new(.045f,.084f,.09f,0));
        Loft(lower,"Reinforced shin",trim,.003f,new(-.41f,.054f,.062f,0),new(-.33f,.068f,.062f,0),
            new(-.308f,.062f,.059f,0),new(-.28f,.073f,.076f,-.005f),new(-.24f,.069f,.074f,0),
            new(-.155f,.078f,.081f,-.009f),new(-.058f,.07f,.076f,0),new(.032f,.069f,.072f,0));
        kit.Oval(lower,"Knee",Vector3.zero,new Vector3(.166f,.18f,.18f),trim);
        kit.Oval(lower,"Knee patch",new Vector3(0,0,.057f),new Vector3(.147f,.169f,.087f),canvas);
        var pouch=kit.Group("Utility pocket",new Vector3(.079f*side,-.223f,.044f),upper);
        pouch.localRotation=Quaternion.Euler(0,side*52,0);
        kit.Box(pouch,"Bellows",Vector3.zero,new Vector3(.113f,.147f,.046f),trim);
        kit.Box(pouch,"Flap",new Vector3(0,.052f,.025f),new Vector3(.124f,.05f,.013f),canvas);
        kit.Oval(pouch,"Stud",new Vector3(0,.042f,.033f),new Vector3(.014f,.014f,.005f),kit.steel);
        kit.Rod(upper,"Piped seam",new Vector3(side*.054f,-.322f,.067f),new Vector3(side*.059f,-.095f,.092f),.004f,trim);
        Loft(foot,"Tread",sole,0,new(0,.064f,.144f,.062f),new(.006f,.072f,.154f,.062f),
            new(.029f,.075f,.155f,.062f),new(.035f,.073f,.153f,.062f),new(.041f,.069f,.151f,.062f));
        Loft(foot,"Leather upper",hide,.0008f,new(.035f,.07f,.152f,.062f),new(.063f,.072f,.151f,.063f),
            new(.08f,.068f,.146f,.061f),new(.096f,.065f,.13f,.049f),new(.107f,.062f,.10f,.025f),
            new(.134f,.06f,.078f,.005f),new(.174f,.059f,.07f,0),new(.19f,.063f,.074f,0));
        Loft(foot,"Padded collar",sole,0,new(.173f,.065f,.075f,0),new(.194f,.068f,.078f,0),new(.202f,.061f,.071f,0));
        for(int row=0;row<5;row++)
        {
            float y=.105f+row*.014f,z=.114f-row*.012f;
            for(int s=-1;s<=1;s+=2)
            {
                var tie=new Vector3(s*.033f,y,z);
                kit.Oval(foot,"Eyelet",tie,new Vector3(.011f,.01f,.009f),kit.steel);
                kit.Rod(foot,"Lace",tie,new Vector3(-tie.x,y+.014f,z-.012f),.0045f,thread);
            }
        }
    }

    float Ground(Vector3 foot,int index)
    {
        int count=Physics.RaycastNonAlloc(rig.TransformPoint(foot+Vector3.up*.39f),Vector3.down,hits,.86f*scale,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float distance=float.MaxValue,y=0;
        Vector3 normal=Vector3.up;
        for(int j=0;j<count;j++)
        {
            var hit=hits[j];
            if(hit.rigidbody==body || hit.normal.y<.5f || hit.distance>=distance)continue;
            distance=hit.distance;
            var point=hit.point;
            normal=rig.InverseTransformDirection(hit.normal);
            if(uniform!=null && hit.collider.name=="Steel stairs")
            {
                point.y=ApartmentStairs.TreadHeight(point);
                normal=Vector3.up;
            }
            y=rig.InverseTransformPoint(point).y;
        }
        normal=Vector3.RotateTowards(Vector3.up,normal,.4f,0);
        soleNormal[index]=Vector3.Slerp(soleNormal[index],normal,1-Mathf.Exp(-18*Time.deltaTime));
        return floorOffset[index]=Mathf.MoveTowards(floorOffset[index],Mathf.Clamp(y,-.21f,.26f),Time.deltaTime*4);
    }

    // Only the walking camera should see a partial avatar. No global
    // layer changes, and no overhead on frames without a second camera.
    readonly List<Renderer> firstPerson = new();
    readonly List<Renderer> suppressed = new();
    void Start()
    {
        if(!eyes || !rig)return;
        firstPerson.AddRange(rig.GetComponentsInChildren<Renderer>(true));
        foreach(var mesh in eyes.GetComponentsInChildren<Renderer>(true))
            if(mesh is MeshRenderer || mesh is SkinnedMeshRenderer)firstPerson.Add(mesh);
        RenderPipelineManager.beginCameraRendering+=BeforeView;
        RenderPipelineManager.endCameraRendering+=AfterView;
    }

    void BeforeView(ScriptableRenderContext context,Camera camera)
    {
        if(camera==eyes || !eyes)return;
        foreach(var mesh in firstPerson)
        {
            if(!mesh || mesh.forceRenderingOff)continue;
            suppressed.Add(mesh);
            mesh.forceRenderingOff=true;
        }
    }

    void AfterView(ScriptableRenderContext context,Camera camera)
    {
        foreach(var mesh in suppressed)if(mesh)mesh.forceRenderingOff=false;
        suppressed.Clear();
    }

    void LateUpdate()
    {
        if(!walker || !eyes)return;
        var visible=walker.OnFoot && eyes.isActiveAndEnabled && !body.isKinematic
            && (eyes.transform.position-walker.transform.position).sqrMagnitude<10;
        if(rig.gameObject.activeSelf!=visible)rig.gameObject.SetActive(visible);
        if(!visible)return;
        var heading=Quaternion.Euler(0,eyes.transform.eulerAngles.y,0);
        Vector3 stand=walker.transform.position;
        if(walker.MorningBusy)
        {
            stand=eyes.transform.position-heading*Vector3.forward*.18f;
            stand.y=walker.transform.position.y;
        }
        rig.SetPositionAndRotation(stand,heading);
        var velocity=Quaternion.Inverse(heading)*Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up)/scale;
        float speed=velocity.magnitude;
        float blend=1-Mathf.Exp(-14*Time.deltaTime);
        travel=Vector3.Lerp(travel,Vector3.ClampMagnitude(velocity*.094f,.35f),blend);
        pace=Mathf.Lerp(pace,Mathf.Clamp01(speed*.58f),blend);
        bool climbing=walker.OnSteps;
        phase=walker.StridePhase;
        jumpPose=Mathf.MoveTowards(jumpPose,walker.Airborne?1:0,6f*Time.deltaTime);
        float height=(eyes.transform.position.y-rig.position.y)/scale;
        float crouch=Mathf.Clamp01((1.72f-height)/.78f);
        var pelvis=new Vector3(.021f*pace*Mathf.Sin(phase), .985f-.416f*crouch+.013f*pace*Mathf.Cos(2*phase),-.182f-crouch*.11f);
        pelvis=Vector3.Lerp(pelvis,new Vector3(0,.87f,-.067f),Seated);
        pelvis.y-=Mathf.Max(0,walker.Landing)*.14f*(1-Seated);
        torso.localPosition=pelvis;
        torso.localRotation=Quaternion.Euler(1-4*crouch+3*pace,Mathf.Sin(phase)*4*pace,0);
        torso.localScale=new Vector3(1,1-crouch*.5f,1);
        for(int i=0;i<2;i++)
        {
            float side=i*2-1, swing=phase+i*Mathf.PI;
            var foot=new Vector3(side*(.117f+.045f*crouch),0, .033f+.043f*side)+travel*Mathf.Cos(swing);
            if(climbing)foot.z*=.65f;
            float lift=climbing ? .205f*Mathf.Clamp01(speed*2) : (.064f+.036f*pace)*pace;
            foot.y=Ground(foot,i)+Mathf.Max(0,-Mathf.Sin(swing))*lift;

            foot=Vector3.Lerp(foot,new Vector3(side*.125f,.15f+side*.055f,.1f+side*.12f),jumpPose);
            foot=Vector3.Lerp(foot,new Vector3(side*.176f,.196f,.309f),Seated);
            boot[i].localPosition=foot;
            var tilt=Quaternion.FromToRotation(Vector3.up,soleNormal[i]);
            boot[i].localRotation=Quaternion.Slerp(tilt,Quaternion.identity,Mathf.Max(jumpPose,Seated))*Quaternion.Euler(8*pace*Mathf.Max(0,Mathf.Sin(swing)),side*7,0);
            var hip=pelvis+Vector3.right*(side*.092f);
            var ankle=foot+Vector3.up*.104f;
            var down=(ankle-hip).normalized;
            var bend=Vector3.ProjectOnPlane(new Vector3(side*(.03f+.255f*crouch),0,1),down).normalized;
            float length=Vector3.Distance(hip,ankle);
            float outwards=Mathf.Sqrt(Mathf.Max(.0003f,.45f*.45f-length*length*.25f));
            var knee=(hip+ankle)*.5f+bend*outwards;
            knee=Vector3.Lerp(knee,new Vector3(side*.168f,.756f,.357f),Seated);
            Place(thigh[i],hip,knee);
            Place(shin[i],knee,ankle);
        }
    }

    static void Place(Transform bone,Vector3 start,Vector3 end)
    {
        bone.localPosition=start;
        bone.localRotation=Quaternion.FromToRotation(Vector3.down,end-start);
        bone.localScale=new Vector3(1,Vector3.Distance(start,end)/.45f,1);
    }

    void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering-=BeforeView;
        RenderPipelineManager.endCameraRendering-=AfterView;
        AfterView(default,null);
        kit?.Dispose();
        foreach(var value in owned)if(value)Destroy(value);
    }
}

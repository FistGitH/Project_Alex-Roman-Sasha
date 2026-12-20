using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Composition uses measured renderer bounds in world units. The new meshes do
// not change mission targets, trigger layers or the dimensions of old furniture.
public sealed class CampaignInteriors : MonoBehaviour
{
    enum Part { Pallet,BoxA,BoxB,BoxC,BoxD,Case,Nitrogen,Drum,Oil,Freight,Board,Gas,
        Notes,Pen,Phone,Forms,Stapler,Pencils,Page,Tape,Keyboard,Mouse,Monitor,Printer,Folder,Microwave,Projector,Desk,Cabinet,Espresso,Lamp,Books,StreetClock,Binder }
    readonly Dictionary<Material,Material> finishes=new();
    CampaignArt art;
    Transform root;
    ShipStorySet kit;
    readonly List<(Transform hand,float rate)> clocks=new();
    Material vapor;
    int count,stations;
    public int Pieces=>count;

    IEnumerator Start()
    {
        yield return null;
        yield return null;
        art=Resources.Load<CampaignArt>("CampaignArt");
        root=new GameObject("Environmental detail").transform;
        root.SetParent(transform,false);
        kit=new ShipStorySet(root,art.bulkheadSteel,null);
        Physics.SyncTransforms();
        switch(gameObject.scene.name)
        {
            case "TheLand_Scene": Apartment(); break;
            case "RideToWork":
                CoffeeHouse();
                foreach(float x in new[]{-87f,-58f,-27f,5f,89f,129f,285f,404f,670f})
                    StreetClock(new Vector3(x,4.378f,4.92f));
                Place(new(-95,4.378f,5.17f),1,0);
                Place(new(-90,4.378f,5.17f),0,8);
                Place(new(-48,4.378f,5.17f),1,0);
                break;
            case "Office_Scene":
                Waterfront();
                break;
            case "Pier_Scene":
                CargoLane();
                foreach(var dock in new[]{new Vector3(-9,-.7f,-16),new(-21,-.7f,-24),
                    new(-37,-.7f,-12),new(-52,-.7f,4),new(-68,-.7f,12),new(-77,-.7f,27),
                    new(-90,-.7f,36),new(-102,-.7f,30)})
                {
                    Place(dock,stations%4,stations%2==0?4:-11);
                    Place(dock+Vector3.right*1.65f,(stations+2)%4,15);
                }
                break;
            case "UnderWaterBase_Scene": Base();break;
            case "SpaceShipHorrorStart_Scene":
                var chapter=FindFirstObjectByType<ShipChapter>();
                if(chapter)chapter.StockRooms(this);
                break;
        }
        Debug.Log($"INTERIOR {gameObject.scene.name} pieces={count} groups={stations}");
    }

    Material Surface(Material source)
    {
        if(!source)return kit.steel;
        if(source.shader && source.shader.isSupported && source.shader.name.StartsWith("Universal Render Pipeline/"))return source;
        if(finishes.TryGetValue(source,out var copy))return copy;
        copy=new Material(art.bulkheadSteel.shader){name=source.name+" / detail"};
        if(source.HasProperty("_MainTex"))copy.SetTexture("_BaseMap",source.GetTexture("_MainTex"));
        if(source.HasProperty("_Color"))copy.SetColor("_BaseColor",source.GetColor("_Color"));
        copy.SetFloat("_Smoothness",.34f);
        finishes[source]=copy;
        return copy;
    }

    Bounds Model(Part id,Vector3 foot,float length,float yaw=0,bool solid=false,Vector3? fit=null,Transform follow=null)
    {
        var prefab=art.equipment[(int)id];
        var holder=kit.Group(id.ToString(),Vector3.zero);
        holder.position=Vector3.zero;
        var model=Instantiate(prefab,holder,false);
        foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
        var renderers=model.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds=renderers[0].bounds;
        foreach(var mesh in renderers)
        {
            var slots=mesh.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
                slots[i]=id==Part.Desk && mesh.name=="Drawer" ? art.bulkheadSteel : Surface(slots[i]);
            mesh.sharedMaterials=slots;
            bounds.Encapsulate(mesh.bounds);
        }
        model.transform.position-=bounds.center-Vector3.up*bounds.extents.y;
        if(solid)
        {
            var box=holder.gameObject.AddComponent<BoxCollider>();
            box.center=Vector3.up*bounds.extents.y;
            box.size=bounds.size;
        }
        holder.localScale=Vector3.one*(length/Mathf.Max(.001f,bounds.size.x,bounds.size.y,bounds.size.z));
        if(fit is Vector3 target)
            holder.localScale=new Vector3(target.x/bounds.size.x,target.y/bounds.size.y,target.z/bounds.size.z);
        holder.SetPositionAndRotation(foot,Quaternion.Euler(0,yaw,0));
        if(follow)holder.SetParent(follow,true);
        bounds=renderers[0].bounds;
        foreach(var mesh in renderers)bounds.Encapsulate(mesh.bounds);
        foreach(var light in model.GetComponentsInChildren<Light>(true))
        {
            light.shadows=LightShadows.None;
            light.range=1.65f;
            light.color=new Color(1,.73f,.47f);
            light.intensity=id==Part.Lamp?.32f:.10f;
        }
        if(id==Part.StreetClock)
        {
            foreach(var t in model.GetComponentsInChildren<Transform>())
            {
                float rate=t.name switch
                {
                    "HourNeedle" or "HourBack"=>1f/120,
                    "MinuteNeedle" or "MinuteBack"=>.1f,
                    "SecondNeedle"=>6f,
                    _=>0
                };
                if(rate>0)clocks.Add((t,rate));
            }
            var post=kit.Group("Clock pedestal",Vector3.zero);
            post.position=foot;
            var pole=post.gameObject.AddComponent<CapsuleCollider>();
            pole.center=Vector3.up*1.12f;
            pole.radius=.113f;
            pole.height=2.24f;
        }
        count++;
        return bounds;
    }

    void StreetClock(Vector3 foot)
    {
        if(!Physics.Raycast(foot+Vector3.up*.42f,Vector3.down,out var hit,.8f,~0,QueryTriggerInteraction.Ignore)
            || hit.normal.y<.96f || Mathf.Abs(hit.point.y-foot.y)>.12f)return;
        if(Physics.CheckBox(hit.point+Vector3.up*1.91f,new Vector3(.38f,1.84f,.72f),
            Quaternion.identity,~0,QueryTriggerInteraction.Ignore))return;
        Model(Part.StreetClock,hit.point,3.54f,90);
    }

    void Update()
    {
        float seconds=7*3600+42*60+Time.timeSinceLevelLoad;
        foreach(var (hand,rate) in clocks)
            hand.localRotation=Quaternion.Euler(0,hand.name.EndsWith("Back")?180:0,-seconds*rate%360);
    }

    void OnTop(Part part,float x,float y,float z,float width,float yaw)
    {
        var at=new Vector3(x,y,z);
        if(!Physics.Raycast(at+Vector3.up*.085f,Vector3.down,out var hit,.16f,~0,QueryTriggerInteraction.Ignore) ||
            hit.normal.y<.92f)return;
        Model(part,hit.point+Vector3.up*.002f,width,yaw);
    }
    void Apartment()
    {
        OnTop(Part.Notes,22.58f,1.20f,11.56f,.31f,-17);
        OnTop(Part.Pen,22.61f,1.20f,12.12f,.18f,65);
        OnTop(Part.Lamp,15.46f,.96f,13.50f,.47f,0);
        OnTop(Part.Books,15.43f,.96f,12.95f,.30f,-24);
        OnTop(Part.Phone,15.71f,.96f,13.21f,.31f,-58);
        OnTop(Part.Forms,13.43f,.79f,15.43f,.38f,8);
        OnTop(Part.Page,13.53f,.79f,16.05f,.32f,-17);
        OnTop(Part.Espresso,12.23f,1.84f,8.48f,.41f,90);
        OnTop(Part.Pencils,12.2f,1.84f,9.34f,.23f,15);
        OnTop(Part.Folder,12.68f,1.84f,8.35f,.4f,-14);
        OnTop(Part.Pen,13.15f,1.84f,8.34f,.18f,11);
        OnTop(Part.BoxC,8.6f,2.8f,6,.29f,0);
        OnTop(Part.BoxA,8.57f,3.29f,6,.31f,-7);
        OnTop(Part.Tape,17.92f,3.35f,9.21f,.165f,0);
        OnTop(Part.BoxB,17.91f,3.35f,8.86f,.29f,0);
        OnTop(Part.Printer,8.76f,1.30f,15.18f,.48f,90);
        OnTop(Part.Forms,8.67f,1.30f,15.83f,.32f,80);
    }

    void Condensation(Vector3 outlet)
    {
        if(!vapor)vapor=new Material(Resources.Load<Shader>("AtmosphereMotes")){mainTexture=art.condensation};
        var vent=kit.Group("Cold air",Vector3.zero);
        vent.position=outlet;
        var mist=vent.gameObject.AddComponent<ParticleSystem>();
        mist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=mist.main;
        main.maxParticles=12;
        main.startSize=new ParticleSystem.MinMaxCurve(.57f,.9f);
        main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
        main.startLifetime=3.4f;
        main.startSpeed=0;
        main.startColor=new Color(.65f,.82f,.91f,.185f);
        var velocity=mist.velocityOverLifetime;
        velocity.enabled=true;
        velocity.y=-.23f;
        velocity.x=.095f;
        var emission=mist.emission;
        emission.rateOverTime=2.8f;
        var shape=mist.shape;
        shape.shapeType=ParticleSystemShapeType.Sphere;
        shape.radius=.15f;
        var fade=mist.colorOverLifetime;
        var envelope=new Gradient();
        envelope.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.25f),new GradientAlphaKey(0,1)});
        fade.enabled=true;
        fade.color=envelope;
        var renderer=mist.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=vapor;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        mist.Play();
    }

    void Waterfront()
    {
        var quay=kit.Group("Harbour overlook",new Vector3(-26,-4.5f,18));
        kit.Box(quay,"Wharf",new Vector3(0,-1.7f,0),new Vector3(82,3.4f,17),art.asphalt);
        for(int i=-5;i<=5;i++)
        {
            float x=i*7;
            kit.Rod(quay,"Fender",new Vector3(x,-2,8.65f),new Vector3(x,.3f,8.65f),.42f,kit.rubber);
            if(i%3==0)continue;
            var at=quay.position+Vector3.right*x;
            var bottom=Model(Part.Freight,at,6,0,false,new Vector3(5.9f,2.38f,2.52f));
            if(i%2==0)Model(Part.Freight,at+Vector3.up*bottom.size.y,6,180,false,new Vector3(5.9f,2.38f,2.52f));
        }
        foreach(float x in new[]{-25f,22f})
        {
            var crane=kit.Group("Quayside crane",new Vector3(x,0,4),quay);
            kit.Box(crane,"Tower",Vector3.up*6,new Vector3(.9f,12,.9f),kit.amber);
            kit.Box(crane,"Boom",new Vector3(0,10,5),new Vector3(.81f,.7f,21),kit.amber);
            kit.Rod(crane,"Stay",Vector3.up*12,new Vector3(0,10,15),.12f,kit.steel);
            kit.Rod(crane,"Cable",new Vector3(0,10,12),new Vector3(0,5,12),.068f,kit.rubber);
            kit.Box(crane,"Grab",new Vector3(0,5,12),new Vector3(3,.38f,1),kit.amber);
        }
    }

    void CargoLane()
    {
        foreach(float x in new[]{-27f,-47,-76,-55})
        foreach(float z in new[]{-7f,-27,9,29,53})
        {
            var origin=new Vector3(x,-.7f,z);
            if(Physics.CheckBox(origin+Vector3.up*2,new Vector3(1.6f,1.9f,7),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))continue;
            var cab=kit.Group("Cargo shuttle",origin);
            var body=cab.gameObject.AddComponent<Rigidbody>();
            body.isKinematic=true;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            kit.Box(cab,"Chassis",new Vector3(0,.54f,0),new Vector3(1.4f,.56f,2.2f),kit.amber,true);
            kit.Box(cab,"Counterweight",new Vector3(0,1,-.82f),new Vector3(1.39f,.6f,.68f),kit.steel,true);
            kit.Box(cab,"Roof",new Vector3(0,2.25f,0),new Vector3(1.53f,.12f,1.78f),kit.amber,true);
            foreach(float side in new[]{-1f,1})
            {
                foreach(float end in new[]{-1f,1})
                {
                    kit.Rod(cab,"Tyre",new Vector3(.56f*side,.36f,end*.74f),new Vector3(.86f*side,.36f,end*.74f),.71f,kit.rubber);
                    kit.Box(cab,"Upright",new Vector3(side*.63f,1.53f,end*.78f),new Vector3(.07f,1.45f,.07f),kit.steel);
                }
                kit.Box(cab,"Guide",new Vector3(side*.53f,1.42f,1.14f),new Vector3(.13f,2.75f,.15f),kit.steel,true);
            }
            var carriage=kit.Group("Fork",new Vector3(0,.18f,1.96f),cab);
            kit.Box(carriage,"Lift",Vector3.zero,new Vector3(1.43f,.12f,1.52f),kit.steel,true);
            Model(Part.Freight,carriage.position+Vector3.up*.06f,1.34f,0,true);
            root.GetChild(root.childCount-1).SetParent(carriage,true);
            var operatorRig=GetComponent<StreetLife>();
            if(operatorRig)operatorRig.SeatDriver(cab);
            StartCoroutine(Shuttle(body,carriage,origin));
            return;
        }
    }

    IEnumerator Shuttle(Rigidbody rb,Transform carriage,Vector3 start)
    {
        var player=FindFirstObjectByType<Movement>();
        var interval=new WaitForFixedUpdate();
        float seconds=0;
        while(rb)
        {
            yield return interval;
            if(!rb)yield break;
            if(player && (player.transform.position-rb.position).sqrMagnitude<17)continue;
            seconds+=Time.fixedDeltaTime;
            float t=Mathf.PingPong(seconds,12);
            rb.MovePosition(start+Vector3.forward*Mathf.SmoothStep(-4,3.5f,(t-2)/6));
            carriage.localPosition=new Vector3(0,.18f+Mathf.SmoothStep(0,.47f,t/2)+Mathf.SmoothStep(0,1.17f,(t-8)/3),1.96f);
        }
    }

    void CoffeeHouse()
    {
        Transform room=kit.Group("Harbour Coffee",new Vector3(123,4.17f,74.6f));
        void Wall(float x,float z,float w,float d) =>
            kit.Box(room,"Timber partition",new Vector3(x,1.8f,z),new Vector3(w,3.6f,d),art.bulkheadSteel,true);
        Wall(0,3.35f,11,.16f);
        foreach(int side in new[]{-1,1})
        {
            Wall(5.5f*side,0,.18f,6.8f);
            Wall(3.47f*side,-3.35f,4,.16f);
            kit.Box(room,"Menu frame",new Vector3(3.48f*side,1.67f,-3.47f),new Vector3(2.2f,1.44f,.13f),kit.rubber);
            Sign(room,new Vector3(3.48f*side,1.67f,-3.55f),side<0?"HOUSE BLEND\nEspresso  /  Filter":"LOOSE LEAF\nBlack tea",.032f);
            var desk=Model(Part.Desk,room.position+new Vector3(3.72f*side,0,0),1.8f,0,true);
            Model(Part.Books,desk.center+Vector3.up*desk.extents.y,.37f);
        }
        kit.Box(room,"Ceiling",new Vector3(0,3.65f,0),new Vector3(11.5f,.19f,7.6f),kit.rubber,true);
        kit.Box(room,"Fascia",new Vector3(0,3.29f,-3.54f),new Vector3(11.3f,.76f,.24f),kit.steel);
        Sign(room,new Vector3(0,3.28f,-3.7f),"H A R B O U R    /    C O F F E E",.058f);
        var bar=Model(Part.Cabinet,room.position+Vector3.forward*.62f,1,0,true,new Vector3(4.5f,1.04f,.78f));
        Model(Part.Espresso,bar.center+Vector3.up*bar.extents.y+Vector3.right*1.36f,.61f,180);
        Model(Part.Forms,bar.center+Vector3.up*bar.extents.y-Vector3.right*1.43f,.29f);
        var lamp=kit.Group("Warm pendant",new Vector3(0,3,0),room).gameObject.AddComponent<Light>();
        lamp.range=6;lamp.color=new Color(1,.73f,.5f);lamp.intensity=8;
        room.gameObject.AddComponent<CafeOrder>();
    }

    static void Sign(Transform room,Vector3 position,string label,float size)
    {
        var sign=new GameObject("Lettering").AddComponent<TextMesh>();
        sign.transform.SetParent(room,false);
        sign.transform.localPosition=position;
        sign.anchor=TextAnchor.MiddleCenter;
        sign.alignment=TextAlignment.Center;
        sign.fontSize=64;
        sign.characterSize=size;
        sign.color=new Color(1,.87f,.62f);
        sign.text=label;
    }

    void Base()
    {
        // Extend the landing volume downward only. Moving shelves keep their original pivots.
        foreach(var tile in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            var parent=tile.transform.parent;
            if(!parent || !parent.name.Contains("parcur_tile") || !tile.name.StartsWith("Floor_"))continue;
            if(!tile.TryGetComponent<BoxCollider>(out var box))continue;
            var t=tile.transform;
            // Imported floors use local Z for thickness and two pieces are tilted.
            // Project the mesh into the upright footprint of its parent.
            var yaw=parent.eulerAngles.y;
            var upright=Quaternion.Euler(0,yaw,0);
            var inverse=Quaternion.Inverse(upright);
            var mesh=tile.localBounds;
            var projected=new Bounds(Vector3.zero,Vector3.zero);
            for(int i=0;i<8;i++){
                var corner=new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                projected.Encapsulate(inverse*t.TransformVector(Vector3.Scale(corner,mesh.extents)));
            }
            var centre=t.TransformPoint(mesh.center);
            float top=centre.y;
            bool moving=parent.name.StartsWith("moovable");
            float height=moving?.46f:Mathf.Max(.42f,top-15.46f);
            var foot=new Vector3(centre.x,top-height,centre.z);
            var target=new Vector3(projected.size.x,height,projected.size.z);
            if(target.x<.3f || target.z<.3f)continue;
            Model(moving?Part.Case:height>1.55f?Part.Cabinet:height>1?Part.BoxC:Part.BoxB,
                foot,1,yaw,solid:true,fit:target,follow:moving?parent:null);
            tile.enabled=false;
            box.enabled=false;
        }
        // Preserve the six original landing colliders, including their top heights.
        int crate=0;
        foreach(var step in FindObjectsByType<BoxCollider>(FindObjectsSortMode.InstanceID))
        {
            var bounds=step.bounds;
            if(!step.name.StartsWith("cube") || bounds.center.y>14 || bounds.center.y<12 ||
                bounds.center.z<29 || bounds.center.z>32 || bounds.center.x< -23 || bounds.center.x> -17)continue;
            var foot=bounds.center-Vector3.up*bounds.extents.y;
            Model(crate++%2==0?Part.BoxB:Part.BoxC,foot,1,fit:bounds.size);
            if(step.TryGetComponent(out MeshRenderer original))original.enabled=false;
        }
        // Find the solid wall of each fan bay. Reject doors, centre aisles and
        // unsupported sites instead of assuming every module has the same yaw.
        var fans=new List<Transform>();
        foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if(t.name.StartsWith("Fan_Wings_01"))fans.Add(t);
        fans.Sort((a,b)=>a.position.x.CompareTo(b.position.x));
        int[] workBays={4,2,7,9,1,6,5,2,3};
        int files=0;
        foreach(var fan in fans)
        {
            var center=fan.position;center.y=16.23f;
            for(int i=0;i<8;i++)
            {
                var dir=Quaternion.Euler(0,7+i*45,0)*Vector3.forward;
                if(!Physics.Raycast(center,dir,out var wall,7,~0,QueryTriggerInteraction.Ignore) ||
                    wall.distance<2.8f || Mathf.Abs(wall.normal.y)>.15f || wall.collider.GetComponentInParent<OpenDoor>())continue;
                var point=wall.point+wall.normal*.98f;point.y=15.47f;
                if(!Place(point,workBays[stations%workBays.Length],Quaternion.LookRotation(wall.normal).eulerAngles.y))continue;
                if(stations%2==1 && files<3)
                {
                    wall.point+=Vector3.up*.71f;
                    StationRecord.Mount(++files,wall);
                }
                else if(stations%4==0)
                    FindFirstObjectByType<CampaignScene>().Leak(point+wall.normal*.94f+Vector3.up*2.7f);
                break;
            }
        }
    }

    bool Place(Vector3 point,int kind,float yaw)
    {
        if(!Physics.Raycast(point+Vector3.up*.42f,Vector3.down,out var hit,.8f,~0,QueryTriggerInteraction.Ignore)
            || hit.normal.y<.96f || Mathf.Abs(point.y-hit.point.y)>.19f)return false;
        point=hit.point;
        if(Physics.CheckBox(point+Vector3.up*.91f,new Vector3(.74f,.85f,.74f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))return false;
        foreach(float side in new[]{-.54f,.54f})
        foreach(float end in new[]{-.54f,.54f})
            if(!Physics.Raycast(point+new Vector3(side,.15f,end),Vector3.down,.23f,~0,QueryTriggerInteraction.Ignore))return false;
        Stock(point,kind,yaw);
        return true;
    }

    public void Stock(Vector3 point,int kind,float yaw)
    {
        stations++;
        var left=Quaternion.Euler(0,yaw,0)*Vector3.left;
        var back=Quaternion.Euler(0,yaw,0)*Vector3.back;
        switch(kind)
        {
            case 0:
                Model(Part.Freight,point,1.18f,yaw,true);
                return;
            case 1:
                Model(Part.Oil,point+left*.30f,.93f,yaw+12,true);
                Model(Part.Drum,point-left*.29f+back*.11f,.86f,yaw-41,true);
                return;
            case 2:
                if(gameObject.scene.name!="Pier_Scene" && gameObject.scene.name!="RideToWork")
                    Condensation(point-left*.24f+Vector3.up*1.28f-back*.14f);
                Model(Part.Nitrogen,point-left*.24f,1.34f,yaw-23,true);
                Model(Part.Nitrogen,point+left*.24f,1.34f,yaw+16,true);
                return;
            case 3:
                var pallet=Model(Part.Pallet,point,1.18f,yaw,true);
                var deck=point+Vector3.up*pallet.size.y;
                Model(Part.BoxC,deck+left*.245f,.43f,yaw-5,true);
                Model(Part.BoxB,deck-left*.226f,.39f,yaw+6,true);
                return;
        }
        // The shipping cases in the FPS kit have no lid. Use a solid desktop
        // or a drawer unit, and seat every accessory at its measured top.
        bool desk=kind==4 || kind==6 || kind==7 || kind==10;
        var support=Model(desk?Part.Desk:Part.Cabinet,point,desk?1.32f:.95f,yaw,true);
        var shelf=point+Vector3.up*(support.size.y+.001f);
        float offset=Mathf.Min(.245f,Mathf.Min(support.extents.x,support.extents.z)*.65f);
        if(desk)offset=.242f;
        if(kind==4)
        {
            Model(Part.Monitor,shelf+left*.105f+back*.106f,.389f,yaw);
            Model(Part.Keyboard,shelf+left*.105f-back*.175f,.356f,yaw);
            Model(Part.Mouse,shelf-left*.219f-back*.155f,.107f,yaw-8);
            return;
        }
        var main=kind switch{5=>Part.Printer,6=>Part.Phone,7=>Part.Projector,
            8=>Part.Microwave,9=>Part.BoxD,10=>Part.Books,_=>Part.Binder};
        var extra=kind switch{5=>Part.Forms,6=>Part.Notes,7=>Part.Tape,
            8=>Part.BoxA,9=>Part.Tape,10=>Part.Pencils,_=>Part.Stapler};
        Model(main,shelf+left*offset,Mathf.Min(support.size.z*.85f,offset*1.85f),yaw);
        Model(extra,shelf-left*offset,Mathf.Min(offset*1.31f,extra==Part.Tape?.132f:.229f),yaw-12);
        if(kind==10)Model(Part.Pen,shelf-back*.16f,.165f,yaw+28);
    }

    void OnDestroy()
    {
        foreach(var m in finishes.Values)Destroy(m);
        if(vapor)Destroy(vapor);
        kit?.Dispose();
    }
}

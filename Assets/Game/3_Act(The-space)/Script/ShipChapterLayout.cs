using UnityEngine;

public sealed partial class ShipChapter
{
    Transform capsule,hatch,lever,valve,jam,rotor,cable,strip,chair,indicatorPower,indicatorPressure,indicatorReady;
    Transform airPanel,secondary,reactorPanel;
    Light cabinLight;
    [System.Serializable]
    sealed class RoomFitting
    {
        public string room;
        public GameObject prefab;
        public bool onCounter;
        public float length;
    }
    [SerializeField] RoomFitting[] roomFittings;
    Transform pressureNeedle;
    Light workLight;

    void FitPressureWheel(Transform pipe)
    {
        var alloy=Resources.Load<CampaignArt>("CampaignArt").bulkheadSteel;
        var enamel=new Material(alloy){name="Oxide red / cast iron"};
        assets.Add(enamel);
        enamel.SetColor("_BaseColor",new Color(.83f,.115f,.047f));
        enamel.SetFloat("_Smoothness",.48f);
        enamel.SetTextureScale("_BaseMap",new Vector2(3,.34f));
        var hub=art.Group("Bearing",valve.localPosition,pipe);
        void Disc(Transform root,string label,float from,float to,float diameter,Material m)
            =>art.Rod(root,label,Vector3.forward*from,Vector3.forward*to,diameter,m);
        Disc(hub,"Coupling",-.23f,-.076f,.19f,alloy);
        Disc(hub,"Seat",-.112f,-.086f,.26f,art.steel);
        Disc(hub,"Seal",-.086f,-.052f,.17f,art.rubber);
        Disc(valve,"Drive",-.059f,.033f,.20f,enamel);
        Disc(valve,"Bearing cap",.033f,.044f,.179f,alloy);
        for(int i=0;i<8;i++)
        {
            float a=45*i;
            var arm=art.Group("Casting",Vector3.zero,valve);
            arm.localRotation=Quaternion.AngleAxis(a,Vector3.forward);
            if(i%2==0)
            {
                art.Rod(arm,"Spoke",Vector3.right*.07f,Vector3.right*.32f,.042f,enamel);
                art.Rod(arm,"Socket",Vector3.right*.085f,Vector3.right*.145f,.061f,enamel);
                art.Rod(arm,"Collar",Vector3.right*.135f,Vector3.right*.147f,.064f,alloy);
                art.Oval(arm,"Cast joint",Vector3.right*.307f,new Vector3(.057f,.069f,.059f),enamel);
            }
            var stud=art.Group("Stud",new Vector3(.077f,0,.044f),arm);
            Disc(stud,"Washer",0,.004f,.018f,art.rubber);
            Disc(stud,"Bolt",.004f,.011f,.013f,art.steel);
            art.Box(stud,"Slot",Vector3.forward*.011f,new Vector3(.009f,.0016f,.001f),art.rubber);
            var grip=rimSegments[i]=art.Group("Palm anchor",Vector3.zero,valve);
            grip.localRotation=Quaternion.AngleAxis(a+22.5f,Vector3.forward);
            grip.localPosition=grip.localRotation*Vector3.right*.324f;
            grip.localScale=Vector3.one*.065f;
        }
        // A continuous swept tube, with shallow scallops on the inside of the casting.
        const int rows=192,cols=32;
        var points=new Vector3[(rows+1)*(cols+1)];
        var normals=new Vector3[points.Length];
        var uv=new Vector2[points.Length];
        var triangles=new int[rows*cols*6];
        int n=0;
        for(int i=0;i<=rows;i++)
        {
            float u=(float)i/rows;
            var direction=Quaternion.AngleAxis(u*360,Vector3.forward)*Vector3.right;
            for(int j=0;j<=cols;j++)
            {
                int k=i*(cols+1)+j;
                float v=(float)j/cols;
                float radial=Mathf.Cos(v*2*Mathf.PI);
                normals[k]=direction*radial+Vector3.forward*Mathf.Sin(v*2*Mathf.PI);
                points[k]=direction*.324f+normals[k]*(.0325f+.0013f*Mathf.Min(0,radial)*Mathf.Sin(u*64*Mathf.PI));
                uv[k]=new Vector2(u,v);
                if(i==rows || j==cols)continue;
                int b=k+cols+1;
                triangles[n++]=k;triangles[n++]=b;triangles[n++]=k+1;
                triangles[n++]=k+1;triangles[n++]=b;triangles[n++]=b+1;
            }
        }
        var casting=new Mesh{name="Hydroponics handwheel",vertices=points,normals=normals,uv=uv,triangles=triangles};
        casting.RecalculateTangents();
        assets.Add(casting);
        var rim=art.Group("Continuous rim",Vector3.zero,valve).gameObject;
        rim.AddComponent<MeshFilter>().sharedMesh=casting;
        rim.AddComponent<MeshRenderer>().sharedMaterial=enamel;

        // The dial is fixed to the pipe spindle, independent of the rotating wheel.
        Disc(hub,"Pressure bezel",.044f,.06f,.132f,art.steel);
        Disc(hub,"Dial seal",.06f,.063f,.123f,art.rubber);
        Disc(hub,"Scale",.063f,.064f,.112f,art.ivory);
        for(int i=0;i<=28;i++)
        {
            var tick=art.Group("Division",Vector3.forward*.065f,hub);
            tick.localRotation=Quaternion.AngleAxis(-120+i*240/28f,Vector3.forward);
            art.Box(tick,"Mark",Vector3.up*.046f,new Vector3(i%4==0?.003f:.0015f,i%4==0?.016f:.008f,.0015f),
                i<6 ? art.red : i>21 ? art.green : art.rubber);
        }
        pressureNeedle=art.Group("Pressure",Vector3.forward*.067f,hub);
        art.Box(pressureNeedle,"Pointer",Vector3.up*.014f,new Vector3(.0035f,.054f,.002f),art.rubber);
        Disc(hub,"Pin",.067f,.071f,.011f,art.red);
        workLight=art.Group("Scale light",new Vector3(-.25f,.40f,.42f),hub).gameObject.AddComponent<Light>();
        workLight.enabled=false;
        workLight.type=LightType.Spot;
        workLight.transform.LookAt(hub.position);
        workLight.spotAngle=92;
        workLight.innerSpotAngle=45;
        workLight.color=new Color(.69f,.84f,1);
        workLight.range=1.18f;
        workLight.intensity=.42f;
        SetPressure(0);
    }

    void SetPressure(float angle)
    {
        valve.localRotation=Quaternion.AngleAxis(angle,Vector3.forward);
        pressureNeedle.localRotation=Quaternion.AngleAxis(Mathf.Lerp(-108,92,angle/270),Vector3.forward);
    }

    Vector3 benchPosition;
    readonly System.Collections.Generic.Dictionary<Gear,Transform> gearLocations = new System.Collections.Generic.Dictionary<Gear,Transform>();
    Vector3 ItemGoal(Gear gear)
    {
        if(gearLocations.TryGetValue(gear,out var location) && location)return location.position;
        return benchPosition;
    }

    // Reserve both doorway axes. Fit the footprint and a standing approach on solid deck.
    bool RoomSlot(Vector3 center,Vector3 preferred,Vector3 size,out Vector3 best)
    {
        Physics.SyncTransforms();
        float score=float.PositiveInfinity;
        best=preferred;
        for(int x=-8;x<=8;x++)
        for(int z=-8;z<=8;z++)
        {
            Vector3 offset=new Vector3(x*.5f,0,z*.5f);
            if(Mathf.Abs(offset.x)<1.05f+size.x*.5f || Mathf.Abs(offset.z)<1.05f+size.z*.5f)continue;
            Vector3 foot=center+offset;
            float distance=(foot-preferred).sqrMagnitude;
            if(distance>=score)continue;
            if(!Physics.Raycast(foot+Vector3.up*.45f,Vector3.down,out var hit,.8f,~0,QueryTriggerInteraction.Ignore)||hit.normal.y<.8f)continue;
            foot.y=hit.point.y;
            if(Physics.CheckBox(foot+Vector3.up*(size.y*.5f+.06f),size*.5f,Quaternion.identity,~0,QueryTriggerInteraction.Ignore))continue;
            var approach=Vector3.MoveTowards(foot,center,1.35f);
            if(Physics.CheckCapsule(approach+Vector3.up*.48f,approach+Vector3.up*1.45f,.34f,~0,QueryTriggerInteraction.Ignore))continue;
            score=distance;best=foot;
        }
        return !float.IsPositiveInfinity(score);
    }
    void BuildShip()
    {
        capsule=art.Capsule(new Vector3(-113,0,-39),out hatch);
        chair=capsule.Find("Seat");
        cabinLight=new GameObject("Cabin service light").AddComponent<Light>();
        cabinLight.transform.SetParent(capsule,false);
        cabinLight.transform.localPosition=new Vector3(0,1.99f,.6f);
        cabinLight.color=new Color(1,.85f,.60f);cabinLight.range=4;cabinLight.intensity=2.8f;cabinLight.enabled=false;
        airPanel=art.Panel(new Vector3(-115,0,-36.8f));
        indicatorPower=Lamp(airPanel,-.30f);indicatorPressure=Lamp(airPanel,0);indicatorReady=Lamp(airPanel,.30f);
        lever=art.Rod(airPanel,"Manual release",new Vector3(-.66f,.72f,.23f),new Vector3(-.66f,1.22f,.38f),.10f,art.amber);
        Add(Use.Panel,"Airlock controls",airPanel,new Vector3(0,1.34f,.3f));
        Add(Use.Release,"Manual release",lever,Vector3.zero);
        Add(Use.Board,"Pilot seat",chair,Vector3.up*.5f);
        secondary=art.Panel(new Vector3(-110,0,-36.9f));
        art.Box(secondary,"Emergency socket",new Vector3(0,1.25f,.30f),new Vector3(.39f,.24f,.14f),art.amber);
        Add(Use.Emergency,"Emergency bus",secondary,new Vector3(0,1.25f,.4f));
        var bench = MakeTable("Fabrication bench", 44.6f, -32.3f);
        benchPosition=bench.bounds.center;
        Add(Use.Workbench,"Fabrication bench",bench.transform,bench.transform.InverseTransformPoint(bench.bounds.center + Vector3.up*bench.bounds.extents.y));
        var pipe=art.Group("Hydroponics pressure line",new Vector3(48,0,73));
        art.Rod(pipe,"Riser",new Vector3(0,0,-.2f),new Vector3(0,2.4f,-.2f),.26f,art.steel);
        valve=art.Group("Equalization wheel",new Vector3(0,1.12f,0),pipe);
        FitPressureWheel(pipe);
        Add(Use.Valve,"Equalization valve",valve,Vector3.zero);
        jam=art.Box(art.root,"Hydroponics fire door",new Vector3(48,1.6f,59.42f),new Vector3(5.4f,3.2f,.25f),art.steel,true);
        jam.gameObject.SetActive(false);
        reactorPanel=art.Group("Load test console",new Vector3(84.5f,0,-3));
        art.FitModel(reactorPanel,controlPrefab,new Vector3(1.2f,1.55f,.6f),Vector3.zero);
        Add(Use.Test,"Launch load test",reactorPanel,new Vector3(0,1.3f,.32f));
        var gen=art.Group("Auxiliary generator",new Vector3(88,0,-4.3f));
        art.Box(gen,"Bed",new Vector3(0,.22f,0),new Vector3(2.75f,.44f,1.58f),art.steel,true);
        rotor=art.Group("Generator motor",new Vector3(0,.45f,0),gen);
        art.FitModel(rotor,motorPrefab,new Vector3(2.25f,1.2f,1.28f),Vector3.zero,true);
        cable=art.Rod(gen,"Generator feed",new Vector3(-1.25f,.42f,.12f),new Vector3(-1.97f,.15f,1.03f),.14f,art.amber);
        strip=art.Box(art.root,"Loose insulation",new Vector3(-115.4f,.12f,-36.05f),new Vector3(.65f,.08f,.12f),art.amber);
        strip.gameObject.SetActive(false);
        PlaceOnTable(Gear.Wire, MakeTable("Cargo sorting table",19,-39));
        PlaceOnTable(Gear.Clips, MakeTable("Materials storage table",51.4f,-39.7f));
        PlaceOnTable(Gear.Plate, MakeTable("Laboratory sample table",-19,-39.8f));
        PlaceOnTable(Gear.Case, MakeTable("Workshop salvage table",51.4f,-32.3f));
        var kitTable = MakeTable("Crew equipment table",51.5f,66.8f);
        PlaceOnTable(Gear.Torch,kitTable,-.42f);
        PlaceOnTable(Gear.Cell,kitTable,.42f);
        Physics.SyncTransforms();
        AddShelter(new Vector3(45,0,-39),false);AddShelter(new Vector3(19,0,-34),true);
        AddShelter(new Vector3(-19,0,-34),false);AddShelter(new Vector3(-50,0,-33),true);
        AddShelter(new Vector3(-82,0,-38),false);AddShelter(new Vector3(-108,0,-32),true);
        AddShelter(new Vector3(44,0,3),false);AddShelter(new Vector3(19,0,2),true);
        AddShelter(new Vector3(-18,0,3),false);AddShelter(new Vector3(45,0,38),true);
        AddShelter(new Vector3(13,0,39),false);AddShelter(new Vector3(-51,0,38),true);
        var note=art.Box(art.root,"Pressure schematic",new Vector3(-114.8f,1.56f,-36.45f),new Vector3(.36f,.25f,.014f),art.ivory);
        Add(Use.Note,"Read pressure schematic",note,Vector3.zero);
        FurnishCompartments();
    }
    public void StockRooms(CampaignInteriors stock)
    {
        foreach(var fitting in roomFittings)
        {
            var marker=GameObject.Find("PATROL | "+fitting.room);
            Vector3 center;
            if(marker)center=marker.transform.position;
            else if(fitting.room=="AIRLOCK")center=new Vector3(-112,0,-36);
            else if(fitting.room=="CRYO STORAGE")center=new Vector3(-112,0,36);
            else if(fitting.room=="ENGINE")center=new Vector3(88,0,0);
            else continue;
            center.y=0;
            int kind=fitting.room switch
            {
                "CARGO BAY" or "STORAGE"=>0,
                "ENGINE" or "WORKSHOP"=>1,
                "LIFE SUPPORT" or "CRYO STORAGE" or "AIRLOCK"=>2,
                "PARTS STORAGE" or "ARMORY"=>3,
                "SECURITY" or "SERVER"=>4,
                "LABORATORY" or "MEDBAY"=>5,
                "COMMS" or "CREW A"=>6,
                "BRIDGE" or "NAVIGATION"=>7,
                "MESS HALL" or "GALLEY"=>8,
                "QUARANTINE" or "SHOWERS" or "HYDROPONICS"=>9,
                "CREW B" or "CAPTAIN"=>10,
                _=>11
            };
            var size=new Vector3(1.48f,1.55f,1.48f);
            if(!RoomSlot(center,center+new Vector3(3.2f,0,-3.2f),size,out var point))
            {
                if(!RoomSlot(center,center+new Vector3(3.2f,0,-3.2f),Vector3.one*1.04f,out point))
                {
                    Debug.Log("No clear equipment bay in "+fitting.room);
                    continue;
                }
                kind=11;
            }
            stock.Stock(point,kind,point.z<center.z ? 0 : 180);
        }
    }

    void FurnishCompartments()
    {
        foreach(var fitting in roomFittings)
        {
            var marker=GameObject.Find("PATROL | "+fitting.room);
            Vector3 center;
            if(marker)center=marker.transform.position;
            else if(fitting.room=="AIRLOCK")center=new Vector3(-112,0,-36);
            else if(fitting.room=="CRYO STORAGE")center=new Vector3(-112,0,36);
            else if(fitting.room=="ENGINE")center=new Vector3(88,0,0);
            else continue;
            center.y=0;
            Vector3 size=fitting.onCounter?new Vector3(1.45f,1.6f,.85f):new Vector3(1.65f,1.8f,1.1f);
            if(!RoomSlot(center,center+new Vector3(-3.3f,0,3.2f),size,out var foot))
            {
                var oldCabinet=GameObject.Find(fitting.room+" | storage cabinet");
                if(!oldCabinet)continue;
                foot=oldCabinet.transform.position;
                oldCabinet.SetActive(false);
            }
            var station=art.Group(fitting.room+" | fittings",foot);
            float shelfHeight=0;
            if(fitting.onCounter)
            {
                var desk=art.FitModel(station,tablePrefab,new Vector3(1.4f,.84f,.78f),Vector3.zero);
                foreach(var renderer in desk.GetComponentsInChildren<MeshRenderer>())renderer.sharedMaterial=tableTop;
                shelfHeight=.84f;
            }
            var furnishing=art.FitModel(station,fitting.prefab,Vector3.one*fitting.length,Vector3.up*shelfHeight,true);
            foreach(var renderer in furnishing.GetComponentsInChildren<MeshRenderer>())
            {
                var slots=renderer.sharedMaterials;
                for(int j=0;j<slots.Length;j++)
                    if(slots[j] && slots[j].shader.name=="Standard")slots[j]=ShipFinish(slots[j]);
                renderer.sharedMaterials=slots;
            }
            var box=station.gameObject.AddComponent<BoxCollider>();
            var b=furnishing.GetComponentInChildren<Renderer>().bounds;
            foreach(var renderer in station.GetComponentsInChildren<Renderer>())b.Encapsulate(renderer.bounds);
            box.center=station.InverseTransformPoint(b.center);
            box.size=b.size;
            DressStation(station,fitting.room,fitting.onCounter?shelfHeight:b.max.y-foot.y);
        }
    }
    MeshCollider MakeTable(string label,float x,float z)
    {
        Vector3 wanted=new Vector3(x,0,z);
        var center=new Vector3(Mathf.Round((x-16)/32)*32+16,0,z>60?69.80319f:-36);
        if(!RoomSlot(center,wanted,new Vector3(1.95f,.95f,1),out var foot))
        {
            // Some corners already contain the map author'pickupsound cabinet. Use its floor bay.
            string room=z>60?"HYDROPONICS":x<0?"LABORATORY":x<30?"CARGO BAY":"WORKSHOP";
            var cabinet=GameObject.Find(room+" | storage cabinet");
            if(cabinet)
            {
                foot=cabinet.transform.position;
                cabinet.SetActive(false);
            }
        }
        var stand = art.Group(label,foot);
        var model = art.FitModel(stand,tablePrefab,new Vector3(1.9f,.92f,.92f),Vector3.zero);
        var mesh = model.GetComponentInChildren<MeshRenderer>();
        mesh.sharedMaterial = tableTop;
        var surface = mesh.GetComponent<MeshCollider>();
        surface.enabled = true;
        Physics.SyncTransforms();
        return surface;
    }
    readonly System.Collections.Generic.Dictionary<Material,Material> fittingFinishes =
        new System.Collections.Generic.Dictionary<Material,Material>();

    Material ShipFinish(Material original)
    {
        if(fittingFinishes.TryGetValue(original,out var existing))return existing;
        var finish=new Material(tableTop.shader){name=original.name+" (ship)"};
        finish.SetColor("_BaseColor",original.color);
        finish.SetTexture("_BaseMap",original.mainTexture);
        finish.SetTextureScale("_BaseMap",original.mainTextureScale);
        finish.SetTextureOffset("_BaseMap",original.mainTextureOffset);
        finish.SetFloat("_Smoothness",original.GetFloat("_Glossiness"));
        finish.SetFloat("_Metallic",original.GetFloat("_Metallic"));
        if(original.GetTexture("_BumpMap")){
            finish.SetTexture("_BumpMap",original.GetTexture("_BumpMap"));
            finish.SetFloat("_BumpScale",original.GetFloat("_BumpScale"));finish.EnableKeyword("_NORMALMAP");
        }
        if(original.GetTexture("_MetallicGlossMap")){
            finish.SetTexture("_MetallicGlossMap",original.GetTexture("_MetallicGlossMap"));finish.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if(original.GetTexture("_OcclusionMap")){
            finish.SetTexture("_OcclusionMap",original.GetTexture("_OcclusionMap"));finish.EnableKeyword("_OCCLUSIONMAP");
        }
        fittingFinishes.Add(original,finish);assets.Add(finish);return finish;
    }

    void PlaceOnTable(Gear gear,Collider table,float offsetX=0)
    {
        var top = table.bounds.center + Vector3.up*table.bounds.extents.y + Vector3.right*offsetX;
        if(table.Raycast(new Ray(top+Vector3.up*.1f,Vector3.down),out var hit,.5f))
            top = hit.point;
        var gearObject = SpawnItem(gear,top).transform;
        gearLocations[gear]=gearObject;
        float bottom = float.PositiveInfinity;
        foreach(var mesh in gearObject.GetComponentsInChildren<Renderer>())
            bottom = Mathf.Min(bottom,mesh.bounds.min.y);
        gearObject.position += Vector3.up*(top.y-bottom);
    }
    Transform Lamp(Transform p,float x)=>art.Oval(p,"Indicator",new Vector3(x,1.42f,.303f),new Vector3(.13f,.13f,.035f),art.red);
    static readonly Vector3[] ShelterDirections = {Vector3.forward, Vector3.right, Vector3.back, Vector3.left};
    void AddShelter(Vector3 pos,bool drum)
    {
        var center = new Vector3(Mathf.Round((pos.x-16)/32)*32+16, pos.y, Mathf.Round(pos.z/36)*36);
        Vector3 bestFoot = pos;
        Vector3 bestFacing = (center-pos).normalized;
        float bestScore = float.NegativeInfinity;
        var halfSize = drum ? new Vector3(.75f,.70f,.75f) : new Vector3(.64f,1.05f,.55f);
        for(int x=-4;x<=4;x++)
        for(int z=-4;z<=4;z++)
        {
            Vector3 foot = pos + new Vector3(x*.7f,0,z*.7f);
            if(Mathf.Abs(foot.x-center.x)<1.65f || Mathf.Abs(foot.z-center.z)<1.65f)continue;
            if(Mathf.Abs(foot.x-center.x)>4.5f || Mathf.Abs(foot.z-center.z)>4.5f) continue;
            if(!Physics.Raycast(foot+Vector3.up*.55f,Vector3.down,out var floor,.95f,~0,QueryTriggerInteraction.Ignore)
                || floor.normal.y<.75f) continue;
            foot.y=floor.point.y;
            foreach(var direction in ShelterDirections)
            {
                var facing=Quaternion.LookRotation(direction);
                float score=Vector3.Dot(direction,(center-foot).normalized)-(foot-pos).sqrMagnitude;
                if(score<=bestScore) continue;
                if(Physics.CheckBox(foot+Vector3.up*(halfSize.y+.075f),halfSize,facing,~0,QueryTriggerInteraction.Ignore)) continue;
                if(Physics.CheckBox(foot+direction*1.18f+Vector3.up*.96f,new Vector3(.48f,.86f,.58f),facing,~0,QueryTriggerInteraction.Ignore)) continue;
                bestScore=score;bestFoot=foot;bestFacing=direction;
            }
        }
        if(float.IsNegativeInfinity(bestScore))return;
        var t=drum?art.Barrel(bestFoot,barrelPrefab):art.Locker(bestFoot,lockerPrefab);
        t.forward=bestFacing;
        Add(Use.Hide,drum?"Hide in drum":"Hide in locker",t,new Vector3(0,1.04f,drum?.76f:.63f));
    }
    Transform MakeGear(Gear type,Vector3 position)
    {
        var t=art.Group(type.ToString(),position);
        switch(type)
        {
            case Gear.Bandage:
                Prop(t,medicalModel,"Bandage",bandageMap,.17f,Vector3.zero);break;
            case Gear.Wire: case Gear.Jumper:
                for(int i=0;i<8;i++){
                    float a=i*Mathf.PI/4,b=(i+1)*Mathf.PI/4;
                    art.Rod(t,"Cable",new Vector3(Mathf.Cos(a)*.20f,0,Mathf.Sin(a)*.15f),new Vector3(Mathf.Cos(b)*.20f,0,Mathf.Sin(b)*.15f),.045f,art.amber);}
                if(type==Gear.Jumper)art.Box(t,"Clamped ends",Vector3.right*.19f,new Vector3(.1f,.07f,.21f),art.steel);
                break;
            case Gear.Clips:
                for(int i=-1;i<=1;i+=2)art.Box(t,"Jaw",new Vector3(i*.085f,0,0),new Vector3(.095f,.09f,.32f),i<0?art.red:art.steel);
                break;
            case Gear.Torch:
                art.FitModel(t,torchPrefab,new Vector3(.32f,.10f,.10f),Vector3.down*.05f,true);
                break;
            case Gear.Cell:
                art.Rod(t,"Body",Vector3.left*.17f,Vector3.right*.17f,.12f,type==Gear.Torch?art.rubber:art.amber);
                art.Rod(t,"Cap",Vector3.right*.14f,Vector3.right*.20f,type==Gear.Torch?.18f:.09f,art.ivory);break;
            default:
                art.Box(t,"Contact housing",Vector3.zero,new Vector3(.34f,type==Gear.Plate?.04f:.16f,.24f),type==Gear.Plate?art.amber:art.steel);
                for(int i=0;i<3;i++)art.Box(t,"Terminal",new Vector3(-.1f+i*.1f,.075f,.11f),new Vector3(.055f,.065f,.12f),art.amber);
                break;
        }
        return t;
    }
}

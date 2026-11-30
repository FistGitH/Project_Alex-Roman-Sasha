using UnityEngine;

public sealed partial class ShipChapter
{
    Transform capsule,hatch,lever,valve,jam,rotor,cable,strip,chair,indicatorPower,indicatorPressure,indicatorReady;
    Transform airPanel,secondary,reactorPanel;
    Light cabinLight;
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
        Add(Use.Workbench,"Fabrication bench",bench.transform,bench.transform.InverseTransformPoint(bench.bounds.center + Vector3.up*bench.bounds.extents.y));
        var pipe=art.Group("Hydroponics pressure line",new Vector3(48,0,73));
        art.Rod(pipe,"Riser",new Vector3(0,0,-.2f),new Vector3(0,2.4f,-.2f),.26f,art.steel);
        valve=art.Group("Equalization wheel",new Vector3(0,1.12f,0),pipe);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4,b=(i+1)*Mathf.PI/4;
            var u=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*.35f;
            var v=new Vector3(Mathf.Cos(b),Mathf.Sin(b),0)*.35f;
            art.Rod(valve,"Wheel rim",u,v,.065f,art.red);
            if(i%2==0)art.Rod(valve,"Spoke",Vector3.zero,u,.042f,art.steel);
        }
        Add(Use.Valve,"Equalization valve",valve,Vector3.zero);
        jam=art.Box(art.root,"Hydroponics fire door",new Vector3(48,1.6f,59.42f),new Vector3(5.4f,3.2f,.25f),art.steel,true);
        jam.gameObject.SetActive(false);
        reactorPanel=art.Group("Load test console",new Vector3(48,0,1.7f));
        art.FitModel(reactorPanel,controlPrefab,new Vector3(1.2f,1.55f,.6f),Vector3.zero);
        Add(Use.Test,"Launch load test",reactorPanel,new Vector3(0,1.3f,.32f));
        var gen=art.Group("Auxiliary generator",new Vector3(48,0,-1.5f));
        art.Box(gen,"Bed",new Vector3(0,.22f,0),new Vector3(2.75f,.44f,1.58f),art.steel,true);
        rotor=art.Group("Generator motor",new Vector3(0,.45f,0),gen);
        art.FitModel(rotor,motorPrefab,new Vector3(2.25f,1.2f,1.28f),Vector3.zero);
        cable=art.Rod(gen,"Generator feed",new Vector3(-1.25f,.42f,.12f),new Vector3(-1.97f,.15f,1.03f),.14f,art.amber);
        art.Box(gen,"Inspection glass",new Vector3(0,1.22f,1.04f),new Vector3(2.7f,2.44f,.08f),art.darkGlass,true);
        strip=art.Box(art.root,"Loose insulation",new Vector3(-115.4f,.12f,-36.05f),new Vector3(.65f,.08f,.12f),art.amber);
        strip.gameObject.SetActive(false);
        PlaceOnTable(Gear.Wire, MakeTable("Cargo sorting table",15,-31.7f));
        PlaceOnTable(Gear.Clips, MakeTable("Materials storage table",51.4f,-39.7f));
        PlaceOnTable(Gear.Plate, MakeTable("Laboratory sample table",-16,-38.5f));
        PlaceOnTable(Gear.Case, MakeTable("Workshop salvage table",51.4f,-32.3f));
        var kitTable = MakeTable("Crew equipment table",49,68);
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
    }
    MeshCollider MakeTable(string label,float x,float z)
    {
        var stand = art.Group(label,new Vector3(x,0,z));
        var model = art.FitModel(stand,tablePrefab,new Vector3(1.9f,.92f,.92f),Vector3.zero);
        var mesh = model.GetComponentInChildren<MeshRenderer>();
        if(!tableFinish)
        {
            tableFinish = new Material(art.steel) { name="Ship table finish" };
            tableFinish.SetTexture("_BaseMap",mesh.sharedMaterial.GetTexture("_MainTex"));
            tableFinish.SetColor("_BaseColor",Color.white);
            assets.Add(tableFinish);
        }
        mesh.sharedMaterial = tableFinish;
        var surface = mesh.GetComponent<MeshCollider>();
        surface.enabled = true;
        Physics.SyncTransforms();
        return surface;
    }
    Material tableFinish;

    void PlaceOnTable(Gear gear,Collider table,float offsetX=0)
    {
        var top = table.bounds.center + Vector3.up*table.bounds.extents.y + Vector3.right*offsetX;
        if(table.Raycast(new Ray(top+Vector3.up*.1f,Vector3.down),out var hit,.5f))
            top = hit.point;
        var gearObject = SpawnItem(gear,top).transform;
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
        var t=drum?art.Barrel(bestFoot,barrelPrefab):art.Locker(bestFoot,lockerPrefab);
        t.forward=bestFacing;
        Add(Use.Hide,drum?"Hide in drum":"Hide in locker",t,new Vector3(0,1.04f,drum?.76f:.63f));
    }
    Transform MakeGear(Gear type,Vector3 position)
    {
        var t=art.Group(type.ToString(),position);
        switch(type)
        {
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
                art.FitModel(t,torchPrefab,new Vector3(.32f,.10f,.10f),Vector3.down*.05f);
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

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PierRepair : MonoBehaviour
{
    [System.Serializable]
    private class Supply
    {
        public string part;
        public string location;
        public GameObject model;
        public Material finish;
        public Vector3 position;
        [System.NonSerialized] public GameObject pickup;
        [System.NonSerialized] public item cargo;
        [System.NonSerialized] public float floorOffset;
    }

    [SerializeField] private Transform player;
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject crate;
    [SerializeField] private GameObject drum;
    [SerializeField] private Supply[] supplies;
    [SerializeField] private Material crateFinish, drumFinish;
    [SerializeField] private Renderer[] deckSurfaces;
    private TMP_Text hud;
    private inventory bag;

    void SaveSupplies()
    {
        int mask=repaired?8:0;
        for(int i=0;i<supplies.Length;i++)
            if(!supplies[i].pickup.activeSelf)mask|=1<<i;
        CampaignSave.Data.pier=mask;
        CampaignSave.Write();
    }
    void DropPart(item selected)
    {
        if (!selected || repaired || repairTime>0) return;
        foreach(var supply in supplies)
        {
            if (supply.cargo!=selected) continue;
            var point=OnDeck(player.position+player.forward*1.35f);
            point.x=Mathf.Clamp(point.x,-104,12);
            point.z=Mathf.Clamp(point.z,-87,82);
            bag.it_remove(selected);
            supply.pickup.transform.position=point+Vector3.up*supply.floorOffset;
            supply.position=point;
            supply.pickup.SetActive(true);
            collected--;SaveSupplies();
            FieldHands.Reach(point,.42f);
            return;
        }
    }

    static Sprite PartIcon(int index)
    {
        var tex=new Texture2D(48,48,TextureFormat.RGBA32,false);
        for(int x=0;x<48;x++)for(int y=0;y<48;y++)
        {
            float r=Vector2.Distance(new Vector2(x,y),new Vector2(24,24));
            bool ink=index==0 ? (x>8&&x<40&&y>10&&y<37&&(x<14||y<16||y>30||x>34||x%8<3)) :
                index==1 ? r<18&&(r>14||Mathf.Abs(x-24)<2||Mathf.Abs(y-24)<2) :
                (x>9&&x<20&&y>10&&y<40)||(x>9&&x<40&&y>10&&y<21);
            tex.SetPixel(x,y,ink?new Color(.72f,.94f,1):Color.clear);
        }
        tex.Apply();
        return Sprite.Create(tex,new Rect(0,0,48,48),Vector2.one*.5f);
    }
    private int collected;
    private float repairTime;
    private bool repaired;

    private Material pavement;
    private AudioClip relay;
    private Vector3 hatch;
    private ShipStorySet fittings;

    private void Start()
    {
        // The serialized box used to extend 2.3 m above the visual quay.
        float level = deckSurfaces[0].bounds.max.y;
        var floorBox = GameObject.Find("Ground").GetComponent<BoxCollider>();
        floorBox.center += floorBox.transform.InverseTransformVector(Vector3.up * (level - floorBox.bounds.max.y));
        var art = Resources.Load<CampaignArt>("CampaignArt");
        hatch = FindFirstObjectByType<GoInSubmarine>().GetComponent<Collider>().bounds.center;
        relay = art.relaySound;
        pavement = new Material(art.asphalt);
        pavement.mainTextureScale = Vector2.one * 16;
        pavement.SetFloat("_Smoothness", .43f);
        foreach (var slab in deckSurfaces) slab.sharedMaterial = pavement;
        fittings = new ShipStorySet(new GameObject("Quay equipment").transform, art.bulkheadSteel, null);
        var root = fittings.root;
        for (int i = 0; i < 2; i++)
        {
            var post = new Vector3(-105.4f, level, 33.25f + (i == 0 ? 1.65f : -1.65f));
            fittings.Rod(root, "Bollard", post, post + Vector3.up*1.17f, .17f, fittings.steel);
            fittings.Rod(root, "Reflective cap", post + Vector3.up*1.06f, post + Vector3.up*1.2f, .18f, fittings.amber);
        }
        bag=FindFirstObjectByType<inventory>();
        if(bag)bag.dropHandler=DropPart;
        int partIndex=0;
        foreach (Supply supply in supplies)
        {
            Vector3 floor = OnDeck(supply.position);
            var bench = Place(crate, crateFinish, floor, 1.5f, out var surface);
            bench.name = supply.location;
            supply.pickup = Place(supply.model, supply.finish, new Vector3(floor.x, surface.max.y, floor.z), .85f, out var dimensions);
            Equip(supply.pickup.transform,dimensions,partIndex);
            supply.pickup.name = supply.part;
            supply.floorOffset=supply.pickup.transform.position.y-surface.max.y;
            var cargo=supply.cargo=supply.pickup.AddComponent<item>();
            cargo.enabled=false;
            cargo.theinv=bag;
            cargo.data=ScriptableObject.CreateInstance<itemdata>();
            cargo.data.name=supply.part;
            cargo.data.pic=PartIcon(partIndex++);
            cargo.amount=1;
            cargo.interact=false;
            supply.position = surface.center + Vector3.up * surface.extents.y;
            Vector3 back = floor + Vector3.forward * 1.75f;
            Place(drum, drumFinish, OnDeck(back), 1.05f, out _);
            var stack = Place(crate, crateFinish, OnDeck(back + Vector3.right * 1.4f), 1.3f, out var lower);
            stack.name = "Spare stores";
            Place(crate, crateFinish, new Vector3(lower.center.x, lower.max.y, lower.center.z), .92f, out _);
        }
        if(CampaignSave.Continuing && bag){
            int mask=CampaignSave.Data.pier;
            repaired=(mask&8)!=0;
            for(int i=0;i<supplies.Length;i++){
                if(!repaired && ((mask&(1<<i))==0 || !bag.TryAdd(supplies[i].cargo)))continue;
                supplies[i].pickup.SetActive(false);
                collected++;
            }
        }
        hud = HorrorUI.Objective(canvas, "Pier work order");
    }

    // The quay uses flat concrete slabs and a separate oversized player collider.
    // Align props to the visible slab under each footprint.
    private Vector3 OnDeck(Vector3 point)
    {
        float nearest = float.PositiveInfinity;
        foreach (var surface in deckSurfaces)
        {
            Bounds slab = surface.bounds;
            Vector3 sample = new Vector3(point.x, slab.center.y, point.z);
            float distance = slab.SqrDistance(sample);
            if (distance >= nearest) continue;
            nearest = distance;
            point.y = slab.max.y;
        }
        return point;
    }

    void Equip(Transform part,Bounds bounds,int index)
    {
        var mount=new GameObject("Service fitting").transform;
        mount.position=bounds.center+Vector3.up*bounds.extents.y;
        mount.SetParent(part,true);
        Vector3 u=Vector3.up;
        if(index==0){
            float height=Mathf.Max(.55f,bounds.size.y);
            var centre=-u*(height*.5f);
            fittings.Box(mount,"Relay chassis",centre,new Vector3(.43f,height,.29f),fittings.steel);
            fittings.Box(mount,"Cover",centre-Vector3.forward*.15f,new Vector3(.39f,height*.92f,.015f),fittings.rubber);
            for(int i=0;i<4;i++)
                fittings.Box(mount,"Cooling slit",centre+u*(height*.33f-.05f*i)-Vector3.forward*.16f,new Vector3(.27f,.019f,.012f),i==0?fittings.amber:fittings.steel);
            fittings.Box(mount,"Insulator",Vector3.zero,new Vector3(.38f,.085f,.21f),fittings.rubber);
            for(int i=-1;i<=1;i++){
                var pin=Vector3.right*i*.12f;
                fittings.Rod(mount,"Terminal",pin,pin+u*.14f,.065f,fittings.amber);
            }
        }else if(index==1){
            fittings.Rod(mount,"Stem",-u*.06f,u*.095f,.08f,fittings.steel);
            Vector3 Rim(int i)=>Quaternion.AngleAxis(i*22.5f,Vector3.up)*Vector3.right*.23f+u*.09f;
            for(int i=0;i<16;i++){
                fittings.Rod(mount,"Handwheel",Rim(i),Rim(i+1),.044f,fittings.amber);
                if(i%4==0)fittings.Rod(mount,"Spoke",u*.09f,Rim(i),.03f,fittings.steel);
            }
        }else{
            fittings.Rod(mount,"Coupling",-u*.27f,u*.065f,.29f,fittings.steel);
            fittings.Rod(mount,"Gasket",u*.045f,u*.074f,.31f,fittings.amber);
            fittings.Rod(mount,"Port",u*.07f,u*.08f,.22f,fittings.rubber);
        }
    }

    private static GameObject Place(GameObject prefab, Material finish, Vector3 basePoint, float size, out Bounds bounds)
    {
        var prop = Instantiate(prefab, basePoint, prefab.transform.rotation);
        var meshes = prop.GetComponentsInChildren<Renderer>();
        foreach (var mesh in meshes) mesh.sharedMaterial = finish;
        bounds = meshes[0].bounds;
        foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        float factor = size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        prop.transform.localScale *= factor;
        bounds = meshes[0].bounds;
        foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        Vector3 shift = basePoint - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        prop.transform.position += shift;
        bounds.center += shift;
        return prop;
    }

    private void OnDestroy()
    {
        if(bag)bag.dropHandler=null;
        foreach(var supply in supplies)
            if(supply.cargo && supply.cargo.data)
            {
                var icon=supply.cargo.data.pic;
                if(icon){Destroy(icon.texture);Destroy(icon);}
                Destroy(supply.cargo.data);
            }
        fittings?.Dispose();
        if (pavement) Destroy(pavement);
    }

    private string Bearing(Vector3 destination)
    {
        float angle = Vector3.SignedAngle(player.forward, Vector3.ProjectOnPlane(destination - player.position, Vector3.up), Vector3.up);
        return Mathf.Abs(angle) < 18 ? "ahead" : Mathf.Abs(angle) > 155 ? "behind" : angle < 0 ? "left" : "right";
    }

    // Called by the boarding trigger so a single press can perform only one action.
    public bool Tick(bool atHatch)
    {
        if (!hud || Time.timeScale <= 0) return false;
        var key = Keyboard.current?.eKey;
        if (collected < supplies.Length)
        {
            Supply closest = null;
            float distance = float.MaxValue;
            foreach (var supply in supplies)
            {
                if (!supply.pickup.activeSelf) continue;
                Vector3 offset = player.position - supply.position;
                float range = new Vector2(offset.x, offset.z).magnitude;
                if (range < distance) { closest = supply; distance = range; }
            }
            bool near = distance <= 3.5f && Mathf.Abs(player.position.y - closest.position.y) < 3f;
            if(near)FocusLine.Offer(closest.pickup.transform,3);
            string hint = near ? "[E] Take " + closest.part :
                $"{closest.location} - {closest.part} ({Mathf.RoundToInt(distance)} m)    /    {Bearing(closest.position)}";
            hud.text = $"Submarine repairs   {collected}/{supplies.Length}\n<size=75%>{hint}</size>";
            if (near && key != null && key.wasPressedThisFrame)
            {
                if (bag && !bag.TryAdd(closest.cargo)) return false;
                FieldHands.Take(closest.pickup.gameObject);
                closest.pickup.SetActive(false);
                collected++;SaveSupplies();
            }
            return false;
        }
        if (!repaired)
        {
            if (atHatch && key != null && key.wasPressedThisFrame) FieldHands.Reach(hatch, .82f);
            float previous = repairTime;
            repairTime = atHatch && key != null && key.isPressed ? repairTime + Time.deltaTime : 0f;
            if (repairTime >= 2.5f || (int)(previous / .85f) < (int)(repairTime / .85f))
            {
                if (relay) AudioSource.PlayClipAtPoint(relay, hatch, .6f);
                FieldHands.Reach(hatch, .76f);
            }
            string step = repairTime < .85f ? "Connect power relay" : repairTime < 1.7f ? "Fit ballast valve" : "Seal coolant line";
            hud.text = atHatch ? $"Hold [E] - {step}   {Mathf.Min(100, (int)(repairTime * 40))}%" :
                $"All parts collected\n<size=75%>Submarine hatch    {Mathf.RoundToInt(Vector3.Distance(player.position, hatch))} m    /    {Bearing(hatch)}</size>";
            repaired = repairTime >= 2.5f;
            if(repaired)SaveSupplies();
            if(repaired && bag)
                foreach(var supply in supplies)bag.it_remove(supply.cargo);
            return false;
        }
        hud.text = "Submarine ready\n<size=75%>Press [E] at the hatch to cast off.</size>";
        if (!atHatch || key == null || !key.wasPressedThisFrame) return false;
        hud.transform.parent.gameObject.SetActive(false);
        return true;
    }
}

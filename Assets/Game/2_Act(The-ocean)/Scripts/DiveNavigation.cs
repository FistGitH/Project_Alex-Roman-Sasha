using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Camera))]
public sealed class DiveNavigation : MonoBehaviour
{
    [SerializeField] private BoxCollider[] entrances;
    [SerializeField] private Transform submarine;
    private Camera cockpit;
    private BoxCollider dock;
    private RectTransform screen, marker;
    private TMP_Text readout;
    private Image tip;
    private float nextReadout;
    private static readonly Color Signal = HorrorUI.Signal;
    private SubmarineController pilot;
    // The central ridge reaches above the original bay. Follow the open channel on its east side.
    private readonly Vector3[] channel =
    {
        new Vector3(28,60,-98), new Vector3(80,54,-202), new Vector3(116,74,-291),
        new Vector3(116,71,-396), new Vector3(104,68,-438)
    };
    private int leg;
    private ShipStorySet beacon;

    private void Start()
    {
        cockpit = GetComponent<Camera>();
        pilot = submarine.GetComponentInParent<SubmarineController>();
        new GameObject("Reef vegetation").AddComponent<ReefKelp>().Plant(channel);
        InstallMooring();
        gameObject.AddComponent<RouteDisplay>().Dive(pilot.transform,channel[channel.Length-1]);
        if(CampaignSave.Continuing){
            leg=Mathf.Clamp(CampaignSave.Data.beacon,0,channel.Length-1);
            if(leg>0)pilot.GetComponent<Rigidbody>().position=channel[leg-1];
        }
        lastHull = pilot.HitsRemaining;
        impact = gameObject.AddComponent<AudioSource>();
        impact.playOnAwake = false;
        impact.pitch = .52f;
        impact.clip = Resources.Load<CampaignArt>("CampaignArt").relaySound;
        pilot.FaceDock(channel[leg]);
        var panel = new GameObject("Dock navigation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        panel.transform.SetParent(transform, false);
        var canvas = panel.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 8;
        var scaler = panel.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        screen = (RectTransform)panel.transform;

        readout = HorrorUI.Objective(canvas, "Docking instructions");
        MakePressurePanel();

        marker = new GameObject("Dock bearing", typeof(RectTransform)).GetComponent<RectTransform>();
        marker.SetParent(screen, false);
        Shape(marker, "Left arm", new Vector2(4, 15), Signal).rectTransform.SetLocalPositionAndRotation(
            new Vector3(-4, 0), Quaternion.Euler(0, 0, -38));
        Shape(marker, "Right arm", new Vector2(4, 15), Signal).rectTransform.SetLocalPositionAndRotation(
            new Vector3(4, 0), Quaternion.Euler(0, 0, 38));
        tip = Shape(marker, "Contact", new Vector2(5, 5), Color.white);
        tip.rectTransform.anchoredPosition = new Vector2(0, 11);
    }

    void InstallMooring()
    {
        // Keep both original bays functional. A high transfer collar clears the surrounding rock.
        var root = new GameObject("Base transfer lock").transform;
        root.position = channel[channel.Length - 1];
        var art = Resources.Load<CampaignArt>("CampaignArt");
        beacon = new ShipStorySet(root, art.bulkheadSteel, null);
        dock = root.gameObject.AddComponent<BoxCollider>();
        dock.isTrigger = true;
        dock.size = new Vector3(20,18,18);
        root.gameObject.AddComponent<GoInBase>();
        var ring = beacon.Group("Pressure seal", new Vector3(0,0,-6));
        for (int i = 0; i < 16; i++)
        {
            var a = Quaternion.Euler(0,0,i*22.5f) * Vector3.up;
            var b = Quaternion.Euler(0,0,(i+1)*22.5f) * Vector3.up;
            beacon.Rod(ring,"Collar",a*9,b*9,1.8f,art.bulkheadSteel);
            beacon.Rod(ring,"Approach strip",a*8.15f+Vector3.forward*.65f,b*8.15f+Vector3.forward*.65f,.32f,
                i % 4 == 0 ? beacon.amber : beacon.green);
        }
        beacon.Rod(ring,"Transfer shaft",Vector3.back*2, Vector3.back*17,18,beacon.steel);
        beacon.Rod(ring,"Pressure line",Vector3.back*12, Vector3.back*12+Vector3.down*38,9,art.bulkheadSteel);
        var glow = ring.gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = Signal;
        glow.range = 21;
        glow.intensity = 48;
    }

    private void OnDestroy() => beacon?.Dispose();

    private float Range(Collider entrance) =>
        Vector3.Distance(submarine.position, entrance.ClosestPoint(submarine.position));

    private static Image Shape(RectTransform parent, string name, Vector2 size, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.rectTransform.sizeDelta = size;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    Transform sea;
    float nextStress,nextGauge;
    AudioSource hull;
    TMP_Text gauge;
    Image depthBar;
    CanvasGroup fractureLayer;
    public float Depth=>Mathf.Max(0,(sea ? sea.position.y : 244f)-submarine.position.y);
    public float PressureBar=>1.013f+Depth*.10055f;

    void MakePressurePanel(){
        var system=GameObject.Find("CompleteWaterSystem");
        if(system)sea=system.transform;
        var panel=new GameObject("Depth gauge",typeof(RectTransform)).GetComponent<RectTransform>();
        panel.SetParent(screen,false);
        panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.zero;
        panel.sizeDelta=new Vector2(280,68);
        panel.anchoredPosition=new Vector2(19,24);
        HorrorUI.Panel(panel);
        gauge=new GameObject("Hydrostatic pressure",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        gauge.transform.SetParent(panel,false);
        gauge.rectTransform.sizeDelta=new Vector2(250,40);
        gauge.rectTransform.anchoredPosition=Vector2.up*6;
        gauge.fontSize=17;
        gauge.alignment=TextAlignmentOptions.MidlineLeft;
        gauge.raycastTarget=false;
        CampaignText.Register(gauge);
        var track=Shape(panel,"Depth scale",new Vector2(242,3),new Color(.14f,.28f,.33f));
        track.rectTransform.anchoredPosition=Vector2.down*17;
        depthBar=Shape(track.rectTransform,"Pressure",new Vector2(1,3),HorrorUI.Signal);
        depthBar.rectTransform.anchorMin=depthBar.rectTransform.anchorMax=depthBar.rectTransform.pivot=new Vector2(0,.5f);
        depthBar.rectTransform.anchoredPosition=Vector2.zero;
        fractureLayer=new GameObject("Cabin damage",typeof(RectTransform),typeof(CanvasGroup)).GetComponent<CanvasGroup>();
        var area=(RectTransform)fractureLayer.transform;
        area.SetParent(screen,false);
        area.SetAsFirstSibling();
        area.anchorMin=Vector2.zero;area.anchorMax=Vector2.one;area.sizeDelta=Vector2.zero;
        fractureLayer.blocksRaycasts=false;
        hull=gameObject.AddComponent<AudioSource>();
        hull.playOnAwake=false;
        hull.clip=Resources.Load<CampaignArt>("CampaignArt").hullKnock;
        nextStress=Time.time+8;
    }

    void PressureResponse(){
        fractureLayer.alpha=pilot.InsideCabin?1:0;
        if(Time.time<nextGauge)return;
        nextGauge=Time.time+.16f;
        float depth=Depth;
        float load=Mathf.InverseLerp(155,242,depth);
        bool warning=depth>=205;
        depthBar.color=warning?HorrorUI.Alert:HorrorUI.Signal;
        gauge.color=warning?HorrorUI.Alert:HorrorUI.Paper;
        depthBar.rectTransform.sizeDelta=new Vector2(242*Mathf.Clamp01(depth/300),3);
        gauge.text=$"Depth   {depth:F0} m     /     {PressureBar:F1} bar";
        if(Time.time<nextStress || !pilot.InsideCabin || !hull.clip)return;
        float strain=Mathf.Clamp01(load+.09f*(5-pilot.HitsRemaining));
        nextStress=Time.time+Mathf.Lerp(29,8,strain);
        hull.panStereo=.51f*Mathf.Sin(Time.time);
        hull.pitch=Mathf.Lerp(.54f,.34f,strain);
        hull.PlayOneShot(hull.clip,.035f+.13f*strain);
    }

    int lastHull, strikes;
    AudioSource impact;

    void Fracture(int index)
    {
        // Keep cracks away from the sight line and sonar.
        var origin = new Vector2(index%2==0?0:1, new[]{.38f,.76f,.72f,.46f}[index%4]);
        var random = new System.Random(101+index);
        for(int branch=0;branch<5;branch++){
            Vector2 start=Vector2.zero;
            float angle=(branch-2)*.52f;
            for(int n=0;n<6;n++){
                float heading=angle+((float)random.NextDouble()-.5f)*.86f;
                Vector2 delta=new Vector2((origin.x==0?1:-1)*Mathf.Cos(heading),Mathf.Sin(heading))*random.Next(9,29);
                var edge=Shape((RectTransform)fractureLayer.transform,"Stress fracture",new Vector2(delta.magnitude+1,1.8f-.18f*n),
                    new Color(.74f,.91f,1,.6f-.08f*n)).rectTransform;
                edge.anchorMin=edge.anchorMax=origin;
                edge.anchoredPosition=start+.5f*delta;
                edge.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                edge.SetAsFirstSibling();
                start+=delta;
            }
        }
    }

    private void LateUpdate()
    {
        if(pilot)PressureResponse();
        if(pilot && pilot.HitsRemaining<lastHull){
            if(pilot.HitsRemaining==1)CampaignVoice.Alert("critical");
            if(impact.clip)impact.PlayOneShot(impact.clip,.72f);
            while(lastHull>pilot.HitsRemaining){Fracture(strikes++);lastHull--;}
        }
        while (leg < channel.Length - 1 && (Vector3.Distance(submarine.position,channel[leg]) < 22f ||
            submarine.position.z < channel[leg].z - 10)) leg++;
        if(leg>CampaignSave.Data.beacon){
            FindFirstObjectByType<CampaignScene>()?.Pulse(.92f,.085f+.034f*leg);
            CampaignSave.Data.beacon=leg;
            CampaignSave.Write();
        }
        bool final = leg == channel.Length - 1;
        Vector3 target = channel[leg];
        Vector3 view = cockpit.WorldToViewportPoint(target);
        Vector2 half = screen.rect.size * .5f;
        Vector2 limit = Vector2.Max(half - new Vector2(32, 32), Vector2.one);
        Vector2 point = Vector2.Scale(new Vector2(view.x - .5f, view.y - .5f), screen.rect.size);
        bool visible = view.z > 0 && Mathf.Abs(point.x) <= limit.x && Mathf.Abs(point.y) <= limit.y;
        if (!visible)
        {
            Vector3 local = cockpit.transform.InverseTransformDirection(target - cockpit.transform.position);
            point = new Vector2(local.x, local.y);
            if (point.sqrMagnitude < .0001f) point = Vector2.right;
            point /= Mathf.Max(Mathf.Abs(point.x) / limit.x, Mathf.Abs(point.y) / limit.y);
        }
        if (point.x < 538 - half.x && point.y > half.y - 115)
            point.y = half.y - 115;
        marker.anchoredPosition = point;
        marker.localRotation = visible ? Quaternion.identity :
            Quaternion.Euler(0, 0, Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg - 90);
        tip.enabled = visible;

        if (Time.unscaledTime < nextReadout) return;
        nextReadout = Time.unscaledTime + .15f;
        float distance = final ? Range(dock) : Vector3.Distance(submarine.position, target);
        float depth = target.y - submarine.position.y;
        string hint = final && distance < 30f ? "Enter the marked docking zone" :
            Mathf.Abs(depth) < 4f ? "Hold depth" :
            $"{(depth < 0 ? "Descend" : "Ascend")} {Mathf.RoundToInt(Mathf.Abs(depth))} m";
        if (view.z < 0) hint = "Beacon behind you - turn with Q / E";
        string hull = pilot ? $"     /     Hull   {pilot.HitsRemaining}" : "";
        hint += "    /    [C] View   [L] Lights";
        readout.color = pilot && pilot.HitsRemaining == 1 ? HorrorUI.Alert : HorrorUI.Paper;
        string destination = final ? "BASE DOCK" : $"BEACON  {leg+1} / {channel.Length-1}";
        readout.text = $"{destination}   {Mathf.CeilToInt(distance)} m{hull}\n<size=76%>{hint}</size>";
    }
}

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

    private void LateUpdate()
    {
        while (leg < channel.Length - 1 && (Vector3.Distance(submarine.position,channel[leg]) < 22f ||
            submarine.position.z < channel[leg].z - 10)) leg++;
        if(leg>CampaignSave.Data.beacon){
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

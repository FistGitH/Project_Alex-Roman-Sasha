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
    private static readonly Color Signal = new Color(.43f, 1f, .88f);

    private void Start()
    {
        cockpit = GetComponent<Camera>();
        foreach (var entrance in entrances)
        {
            if (dock == null || Range(entrance) < Range(dock)) dock = entrance;
        }

        var panel = new GameObject("Dock navigation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        panel.transform.SetParent(transform, false);
        var canvas = panel.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 8;
        var scaler = panel.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        screen = (RectTransform)panel.transform;

        var backing = Shape(screen, "Receiver", new Vector2(374, 72), new Color(.015f, .065f, .09f, .84f));
        var box = backing.rectTransform;
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0, 1);
        box.anchoredPosition = new Vector2(18, -18);
        var label = new GameObject("Docking instructions", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(box, false);
        readout = label.GetComponent<TextMeshProUGUI>();
        var rect = readout.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(14, 4);
        rect.offsetMax = new Vector2(-6, -4);
        readout.fontSize = 21;
        readout.verticalAlignment = VerticalAlignmentOptions.Middle;
        readout.color = Signal;
        readout.raycastTarget = false;

        marker = new GameObject("Dock bearing", typeof(RectTransform)).GetComponent<RectTransform>();
        marker.SetParent(screen, false);
        Shape(marker, "Left arm", new Vector2(4, 15), Signal).rectTransform.SetLocalPositionAndRotation(
            new Vector3(-4, 0), Quaternion.Euler(0, 0, -38));
        Shape(marker, "Right arm", new Vector2(4, 15), Signal).rectTransform.SetLocalPositionAndRotation(
            new Vector3(4, 0), Quaternion.Euler(0, 0, 38));
        tip = Shape(marker, "Contact", new Vector2(5, 5), Color.white);
        tip.rectTransform.anchoredPosition = new Vector2(0, 11);
    }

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
        Vector3 target = dock.transform.TransformPoint(dock.center);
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
        marker.anchoredPosition = point;
        marker.localRotation = visible ? Quaternion.identity :
            Quaternion.Euler(0, 0, Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg - 90);
        tip.enabled = visible;

        if (Time.unscaledTime < nextReadout) return;
        nextReadout = Time.unscaledTime + .15f;
        float distance = Range(dock);
        float depth = target.y - submarine.position.y;
        string hint = distance < 30f ? "Enter the marked docking zone" :
            Mathf.Abs(depth) < 4f ? "Hold depth" :
            $"{(depth < 0 ? "Descend" : "Ascend")} {Mathf.RoundToInt(Mathf.Abs(depth))} m";
        if (view.z < 0) hint = "Beacon behind you - turn with Q / E";
        readout.text = $"BASE DOCK   {Mathf.CeilToInt(distance)} m\n<size=76%>{hint}</size>";
    }
}

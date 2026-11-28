using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class traficlight : MonoBehaviour
{
    [SerializeField] private GameObject rlight, ylight, glight;
    [SerializeField, Min(0.1f)] private float changeTime = 2f;
    [SerializeField, Min(0.1f)] private float greenSeconds = 13f;
    [SerializeField, Min(0.1f)] private float redSeconds = 10f;
    [SerializeField] private float phaseOffset;
    [SerializeField] private bool routeSignal;

    [SerializeField] private Material marking;
    private BoxCollider crossing;

    private void Start()
    {
        if (!routeSignal || marking == null) return;
        if (!Physics.Raycast(StopLine + Vector3.up * 4f, Vector3.down, out var road, 22f, ~0, QueryTriggerInteraction.Ignore)) return;
        var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stripe.name = "Stop line";
        stripe.GetComponent<Collider>().enabled = false;
        stripe.transform.SetPositionAndRotation(road.point + road.normal * .018f,
            Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, road.normal), road.normal));
        stripe.transform.localScale = new Vector3(crossing.size.x * Mathf.Abs(transform.lossyScale.x) * .88f, .018f, .34f);
        stripe.transform.SetParent(transform, true);
        stripe.GetComponent<Renderer>().sharedMaterial = marking;
    }
    private float started;
    private int phase = -1;
    public bool RequiresStop => phase >= 2;

    private void Awake()
    {
        crossing = GetComponent<BoxCollider>();
        started = Time.fixedTime;
        UpdateLights();
    }

    private void FixedUpdate() => UpdateLights();

    private void UpdateLights()
    {
        const float prepareSeconds = 1f;
        float green = routeSignal ? greenSeconds : changeTime;
        float red = routeSignal ? redSeconds : changeTime;
        float prepare = routeSignal ? prepareSeconds : changeTime;
        float time = Mathf.Repeat(Time.fixedTime - started + phaseOffset, green + changeTime + red + prepare);
        int next = time < green ? 0 : time < green + changeTime ? 1 : time < green + changeTime + red ? 2 : 3;
        if (next == phase) return;
        phase = next;
        rlight.SetActive(phase == 2 || (routeSignal && phase == 3));
        ylight.SetActive(phase == 1 || phase == 3);
        glight.SetActive(phase == 0);
    }

    public Vector3 StopLine => transform.TransformPoint(crossing.center);

    // Intersect the swept bumper segment with the finite line across this carriageway.
    public bool Crossed(Vector3 from, Vector3 to)
    {
        Vector3 a = transform.InverseTransformPoint(from) - crossing.center;
        Vector3 b = transform.InverseTransformPoint(to) - crossing.center;
        if (a.z >= 0f || b.z < 0f) return false;
        Vector3 point = Vector3.Lerp(a, b, -a.z / (b.z - a.z));
        return Mathf.Abs(point.x) <= crossing.size.x * 0.5f &&
               Mathf.Abs(point.y) <= crossing.size.y * 0.5f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (routeSignal || phase != 2) return;
        var car = other.GetComponentInParent<Car>();
        if (car != null) car.breakroadrules();
    }
}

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
    }

    [SerializeField] private Transform player;
    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject crate;
    [SerializeField] private GameObject drum;
    [SerializeField] private Supply[] supplies;
    [SerializeField] private Material crateFinish, drumFinish;
    [SerializeField] private Renderer[] deckSurfaces;
    private TMP_Text hud;
    private int collected;
    private float repairTime;
    private bool repaired;

    private void Start()
    {
        foreach (Supply supply in supplies)
        {
            Vector3 floor = OnDeck(supply.position);
            var bench = Place(crate, crateFinish, floor, 1.5f, out var surface);
            bench.name = supply.location;
            supply.pickup = Place(supply.model, supply.finish, new Vector3(floor.x, surface.max.y, floor.z), .85f, out _);
            supply.pickup.name = supply.part;
            supply.position = surface.center + Vector3.up * surface.extents.y;
            Vector3 back = floor + Vector3.forward * 1.75f;
            Place(drum, drumFinish, OnDeck(back), 1.05f, out _);
            var stack = Place(crate, crateFinish, OnDeck(back + Vector3.right * 1.4f), 1.3f, out var lower);
            stack.name = "Spare stores";
            Place(crate, crateFinish, new Vector3(lower.center.x, lower.max.y, lower.center.z), .92f, out _);
        }
        var label = new GameObject("Pier work order", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(canvas.transform, false);
        hud = label.GetComponent<TextMeshProUGUI>();
        hud.rectTransform.anchorMin = hud.rectTransform.anchorMax = new Vector2(0, 1);
        hud.rectTransform.pivot = new Vector2(0, 1);
        hud.rectTransform.anchoredPosition = new Vector2(22, -18);
        hud.rectTransform.sizeDelta = new Vector2(510, 108);
        hud.fontSize = 23;
        hud.outlineWidth = .24f;
        hud.raycastTarget = false;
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
            bool near = distance <= 3.5f;
            string hint = near ? "[E] Take " + closest.part :
                $"{closest.location} - {closest.part} ({Mathf.RoundToInt(distance)} m)";
            hud.text = $"Submarine repairs   {collected}/{supplies.Length}\n<size=75%>{hint}</size>";
            if (near && key != null && key.wasPressedThisFrame)
            {
                closest.pickup.SetActive(false);
                collected++;
            }
            return false;
        }
        if (!repaired)
        {
            repairTime = atHatch && key != null && key.isPressed ? repairTime + Time.deltaTime : 0f;
            string step = repairTime < .85f ? "Connect power relay" : repairTime < 1.7f ? "Fit ballast valve" : "Seal coolant line";
            hud.text = atHatch ? $"Hold [E] - {step}   {Mathf.Min(100, (int)(repairTime * 40))}%" :
                "All parts collected\n<size=75%>Return to the submarine hatch for repairs.</size>";
            repaired = repairTime >= 2.5f;
            return false;
        }
        hud.text = "Submarine ready\n<size=75%>Press [E] at the hatch to cast off.</size>";
        if (!atHatch || key == null || !key.wasPressedThisFrame) return false;
        hud.gameObject.SetActive(false);
        return true;
    }
}

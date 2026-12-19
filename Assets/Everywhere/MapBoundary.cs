using UnityEngine;

// The envelope includes the full playable route, including the lower landing,
// the boarding pontoon, the recessed station vault and the ventilation runs.
[DefaultExecutionOrder(180)]
public sealed class MapBoundary : MonoBehaviour
{
    Rigidbody body;
    Movement walker;
    Car car;
    Bounds limits;
    Vector3 safePosition;
    Quaternion safeRotation;
    float nextSample;
    bool diving;
    bool pier;

    public static void Install(Rigidbody actor)
    {
        Vector3 low, high;
        string scene = actor.gameObject.scene.name;
        switch (scene)
        {
            case "Office_Scene":
                low=new Vector3(-46.6f,-.5f,-35.4f);
                high=new Vector3(-4.4f,5,-5.7f);
                break;
            case "TheLand_Scene":
                low = new Vector3(5.8f,-18.1f,-17.5f);
                high = new Vector3(25.8f,9f,22.4f);
                break;
            case "RideToWork":
                low = new Vector3(-104,1,-13);
                high = new Vector3(784,15,79);
                break;
            case "Pier_Scene":
                low = new Vector3(-129,-1.35f,-94);
                high = new Vector3(20,14,95);
                break;
            case "SeaDiving_Scene":
                low = new Vector3(-370,-56,-1970);
                high = new Vector3(1210,225,1115);
                break;
            case "UnderWaterBase_Scene":
                low = new Vector3(-123,10,-26);
                high = new Vector3(27,20.8f,43);
                break;
            case "SpaceShipHorrorStart_Scene":
                low = new Vector3(-149,-1.45f,-113);
                high = new Vector3(113,3.8f,112);
                break;
            default: return;
        }
        var guard = actor.gameObject.AddComponent<MapBoundary>();
        guard.body = actor;
        guard.walker = actor.GetComponent<Movement>();
        guard.car = actor.GetComponent<Car>();
        guard.diving = scene == "SeaDiving_Scene";
        guard.pier = scene == "Pier_Scene";
        guard.limits.SetMinMax(low, high);
        guard.SavePosition();
        if (guard.walker)
        {
            if (scene == "RideToWork") guard.RoadRails();
            actor.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }

    void RoadRails()
    {
        var rails = new GameObject("Carriageway limits");
        foreach(var segment in new[]{(-104f,47.6f),(63.6f,249.7f),(265.7f,784f)})
        {
            var wall=rails.AddComponent<BoxCollider>();
            wall.center=new Vector3((segment.Item1+segment.Item2)*.5f,7,30);
            wall.size=new Vector3(segment.Item2-segment.Item1,16,42);
        }
        var size = limits.size;
        var center = limits.center;
        foreach (int side in new[] {-1, 1})
        {
            var edge = rails.AddComponent<BoxCollider>();
            edge.center = center + Vector3.forward * (side * (size.z + 1) * .5f);
            edge.size = new Vector3(size.x + 2, size.y, 1);
            var end = rails.AddComponent<BoxCollider>();
            end.center = center + Vector3.right * (side * (size.x + 1) * .5f);
            end.size = new Vector3(1, size.y, size.z);
        }
    }

    void SavePosition()
    {
        safePosition = body.position;
        safeRotation = body.rotation;
    }

    void FixedUpdate()
    {
        // Vehicle boarding, cover, EVA and story cameras own the actor while kinematic.
        if (body.isKinematic || (walker && !walker.enabled)) return;
        Vector3 point = body.position;
        if (!limits.Contains(point) || (car && Vector3.Dot(transform.up, Vector3.up) < .35f))
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = safePosition;
            body.rotation = safeRotation;
            if (walker) walker.ResetMotion();
            return;
        }
        if (Time.fixedTime < nextSample) return;
        nextSample = Time.fixedTime + .25f;
        Vector3 margin = limits.extents - new Vector3(1, .2f, 1);
        Vector3 offset = point - limits.center;
        if (Mathf.Abs(offset.x) > margin.x || Mathf.Abs(offset.z) > margin.z || Mathf.Abs(offset.y) > margin.y) return;
        if (diving)
        {
            if (point.y > -45 && point.y < 215) SavePosition();
            return;
        }
        if (Mathf.Abs(body.linearVelocity.y) > .3f || (pier && point.y < -1f)) return;
        if (Physics.Raycast(point + Vector3.up * .25f, Vector3.down, out var floor, car ? 2f : .52f,
            ~0, QueryTriggerInteraction.Ignore) && floor.normal.y > .72f && !floor.rigidbody)
            SavePosition();
    }
}

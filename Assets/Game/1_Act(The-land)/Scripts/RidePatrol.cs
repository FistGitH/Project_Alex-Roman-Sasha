using System.Collections;
using UnityEngine;

public class RidePatrol : MonoBehaviour
{
    private Bounds body;
    private Light red, blue;
    private Renderer redLens, blueLens;
    private float roadClearance;

    public void Equip(Material paint, AudioClip siren)
    {
        // Measure the visual model before turning it onto the street.
        transform.rotation = Quaternion.identity;
        var meshes = GetComponentsInChildren<MeshRenderer>();
        body = meshes[0].bounds;
        var colors = new MaterialPropertyBlock();
        foreach (var mesh in meshes)
        {
            body.Encapsulate(mesh.bounds);
            if (mesh.sharedMaterial != paint) continue;
            bool white = mesh.name.Contains("HOOD") || mesh.name.Contains("REAR");
            colors.SetColor("_BaseColor", white ? Color.white : new Color(.035f,.065f,.12f));
            colors.SetFloat("_Smoothness", .77f);
            mesh.SetPropertyBlock(colors);
        }
        roadClearance = transform.position.y - body.min.y;
        red = Beacon(-1, Color.red, paint);
        blue = Beacon(1, new Color(.05f,.3f,1), paint);
        var audio = gameObject.AddComponent<AudioSource>();
        audio.clip = siren;
        audio.loop = true;
        audio.volume = .55f;
        audio.spatialBlend = .85f;
        audio.minDistance = 9f;
        audio.Play();
    }

    private Light Beacon(int side, Color color, Material paint)
    {
        var lens = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lens.GetComponent<Collider>().enabled = false;
        lens.name = side < 0 ? "Red beacon" : "Blue beacon";
        lens.transform.position = new Vector3(body.center.x + side * body.size.x * .14f, body.max.y + .08f, body.center.z);
        lens.transform.localScale = new Vector3(body.size.x * .26f,.16f,.35f);
        lens.transform.SetParent(transform, true);
        var renderer = lens.GetComponent<Renderer>();
        renderer.sharedMaterial = paint;
        if (side < 0) redLens = renderer; else blueLens = renderer;
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        renderer.SetPropertyBlock(block);
        var light = lens.AddComponent<Light>();
        light.color = color;
        light.range = 9f;
        return light;
    }

    private void Update()
    {
        bool pulse = Mathf.Repeat(Time.time, .7f) < .35f;
        redLens.enabled = pulse;
        blueLens.enabled = !pulse;
        red.intensity = pulse ? 9f : .1f;
        blue.intensity = pulse ? .1f : 9f;
    }

    public IEnumerator PullUp(Vector3 stop, Vector3 forward)
    {
        transform.rotation = Quaternion.LookRotation(forward);
        Vector3 start = transform.position;
        for (float t = 0; t < 1; t += Time.deltaTime / 3.4f)
        {
            Vector3 point = Vector3.Lerp(start, stop, 1f - (1f-t)*(1f-t));
            if (Physics.Raycast(point + Vector3.up * 4f, Vector3.down, out var hit, 18f, ~0, QueryTriggerInteraction.Ignore))
                point.y = hit.point.y + roadClearance;
            transform.position = point;
            yield return null;
        }
    }
}

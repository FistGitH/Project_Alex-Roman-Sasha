using System.Collections.Generic;
using UnityEngine;

// The fittings are local to the ship. Dimensions are in metres, with the deck at y = 0.
public sealed class ShipStorySet
{
    public readonly Transform root;
    public readonly Material steel, rubber, ivory, amber, red, green, darkGlass, slime;
    readonly Material source;
    readonly List<Mesh> ownedMeshes=new List<Mesh>();
    readonly List<Material> owned = new List<Material>();
    public ShipStorySet(Transform owner, Material metal, Material glass)
    {
        root = owner;
        source = metal;
        steel = Finish("Painted steel", new Color(.32f,.40f,.43f));
        rubber = Finish("Rubber", new Color(.09f,.10f,.11f));
        ivory = Finish("Porcelain", new Color(.78f,.80f,.73f));
        amber = Finish("Safety yellow", new Color(1f,.64f,.11f), .25f);
        red = Finish("Fault", new Color(.95f,.12f,.055f), .6f);
        green = Finish("Ready", new Color(.20f,.90f,.57f), .8f);
        slime = Finish("Black seepage", new Color(.035f,.028f,.044f));
        slime.SetFloat("_Smoothness",.94f);
        darkGlass = glass;
    }
    Material Finish(string label, Color color, float emission = 0)
    {
        var m = new Material(source.shader) { name = label };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", .38f);
        if (emission > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", color * emission); }
        owned.Add(m);
        return m;
    }
    public void Dispose() { foreach (var m in owned) Object.Destroy(m); foreach(var mesh in ownedMeshes)Object.Destroy(mesh); }
    public Transform Group(string label, Vector3 position, Transform parent = null)
    {
        var t = new GameObject(label).transform;
        t.SetParent(parent ? parent : root, false);
        t.localPosition = position;
        return t;
    }
    public Transform Part(Transform parent, string label, PrimitiveType type, Vector3 pos, Vector3 size, Material mat, bool solid = false)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = label;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) { var c = obj.GetComponent<Collider>(); c.enabled = false; Object.Destroy(c); }
        return obj.transform;
    }
    public Transform Box(Transform p,string n,Vector3 pos,Vector3 size,Material m,bool solid=false)
        => Part(p,n,PrimitiveType.Cube,pos,size,m,solid);
    public Transform Oval(Transform p,string n,Vector3 pos,Vector3 size,Material m)
        => Part(p,n,PrimitiveType.Sphere,pos,size,m);
    public Transform Rod(Transform p,string n,Vector3 a,Vector3 b,float width,Material m)
    {
        var t = Part(p,n,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(width,(a-b).magnitude*.5f,width),m);
        t.up = p.TransformDirection((b-a).normalized);
        return t;
    }
    public Transform Panel(Vector3 foot)
    {
        var t=Group("Airlock controls",foot);
        Box(t,"Pedestal",new Vector3(0,.72f,0),new Vector3(.90f,1.44f,.4f),steel,true);
        Box(t,"Instrument bezel",new Vector3(0,1.34f,.04f),new Vector3(1.05f,.58f,.5f),rubber);
        return t;
    }
    public Transform Capsule(Vector3 foot,out Transform hatch)
    {
        var t=Group("Lifeboat 01",foot);
        foreach(int side in new[]{-1,1})
        {
            var wall=Box(t,"Hull rib",new Vector3(side*1.19f,1.2f,0),new Vector3(.20f,2.4f,3.65f),ivory,true);
            Box(t,"Hull stripe",wall.localPosition+Vector3.up*.17f,new Vector3(.22f,.19f,3.65f),amber);
        }
        Box(t,"Overhead",new Vector3(0,2.44f,0),new Vector3(2.55f,.2f,3.8f),steel,true);
        Box(t,"Aft pressure wall",new Vector3(0,1.17f,-1.8f),new Vector3(2.5f,2.34f,.2f),steel,true);
        Box(t,"Seat",new Vector3(0,.52f,-.62f),new Vector3(.85f,.25f,.85f),rubber,true);
        Box(t,"Headrest",new Vector3(0,1.03f,-1.02f),new Vector3(.88f,1.18f,.2f),rubber);
        hatch=Group("Sliding hatch",new Vector3(0,0,1.79f),t);
        Box(hatch,"Armoured glass",new Vector3(0,1.14f,0),new Vector3(2.25f,2.28f,.14f),darkGlass,true);
        Box(hatch,"Kick plate",new Vector3(0,.27f,0),new Vector3(2.25f,.54f,.16f),steel);
        return t;
    }
    public Transform FitModel(Transform parent, GameObject prefab, Vector3 dimensions, Vector3 foot, bool uniform=false)
    {
        var model = Group(prefab.name, Vector3.zero, parent);
        var skin = Object.Instantiate(prefab,model).transform;
        skin.localPosition = Vector3.zero;
        var meshes = model.GetComponentsInChildren<Renderer>();
        var bounds = meshes[0].bounds;
        foreach(var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        if(uniform) model.localScale=Vector3.one*(Mathf.Max(dimensions.x,dimensions.y,dimensions.z)/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z));
        else model.localScale = Vector3.Scale(model.localScale,new Vector3(dimensions.x/bounds.size.x,
            dimensions.y/bounds.size.y, dimensions.z/bounds.size.z));
        bounds = meshes[0].bounds;
        foreach(var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        model.position += parent.TransformPoint(foot) - new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        foreach(var collider in model.GetComponentsInChildren<Collider>()) collider.enabled=false;
        return model;
    }
    public Transform Locker(Vector3 pos, GameObject prefab)
    {
        var t=Group("Maintenance locker",pos);
        FitModel(t,prefab,new Vector3(1.24f,2.26f,1.05f),Vector3.zero);
        var box=t.gameObject.AddComponent<BoxCollider>();
        box.size=new Vector3(1.24f,2.26f,1.05f);
        box.center=Vector3.up*1.13f;
        return t;
    }
    void OpenRim(Transform drum)
    {
        var filter=drum.GetComponentInChildren<MeshFilter>();
        if(!filter || !filter.sharedMesh.isReadable)return;
        var mesh=Object.Instantiate(filter.sharedMesh);
        var vertices=mesh.vertices;
        var local=new Vector3[vertices.Length];
        for(int i=0;i<local.Length;i++)local[i]=drum.InverseTransformPoint(filter.transform.TransformPoint(vertices[i]));
        for(int sub=0;sub<mesh.subMeshCount;sub++)
        {
            var indices=mesh.GetTriangles(sub);
            var shell=new List<int>(indices.Length);
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=local[indices[i]];var b=local[indices[i+1]];var c=local[indices[i+2]];
                if(Mathf.Min(a.y,b.y,c.y)>1.39f && Mathf.Abs(Vector3.Cross(b-a,c-a).normalized.y)>.65f)continue;
                shell.Add(indices[i]);shell.Add(indices[i+1]);shell.Add(indices[i+2]);
                // Inner face of the steel wall is visible from cover.
                shell.Add(indices[i+2]);shell.Add(indices[i+1]);shell.Add(indices[i]);
            }
            mesh.SetTriangles(shell,sub,false);
        }
        filter.sharedMesh=mesh;ownedMeshes.Add(mesh);
    }
    public Transform Barrel(Vector3 pos, GameObject prefab)
    {
        var t=Group("Salvage drum",pos);
        FitModel(t,prefab,new Vector3(1.48f,1.52f,1.48f),Vector3.zero);
        OpenRim(t);
        var hinge=Group("Lid hinge",new Vector3(0,1.51f,-.64f),t);
        Part(hinge,"Pressed steel lid",PrimitiveType.Cylinder,new Vector3(0,.015f,.64f),new Vector3(1.40f,.025f,1.40f),steel);
        Rod(hinge,"Pull handle",new Vector3(-.10f,.075f,1.13f),new Vector3(.10f,.075f,1.13f),.034f,rubber);
        var body=t.gameObject.AddComponent<CapsuleCollider>();
        body.radius=.71f; body.height=1.52f; body.center=Vector3.up*.76f;
        return t;
    }
}

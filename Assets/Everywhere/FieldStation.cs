using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Build from the original mesh bounds, leaving the imported prefabs/materials intact.
public sealed class FieldStation : MonoBehaviour
{
    Material palette,glaze,stripe,lining;
    Mesh stoneware;
    CampaignArt art;
    Movement actor;
    ShipStalker stalker;
    VolumeProfile localGrade;
    enum Prop { Desk, Mug, Glass, Journal, Tray, Keyboard, Folder, Panel, Locker, Switchboard, Riser, Crate }

    static FieldStation current;
    readonly System.Collections.Generic.List<HandlingProp> loose=new();
    bool placed;

    internal static void Capture(CampaignSave.Slot slot)
    {
        if(!current || !current.placed || current.gameObject.scene.name!=slot.scene)return;
        var states=new System.Collections.Generic.List<CampaignSave.Dressing>();
        foreach(var item in current.loose){
            if(item && !item.Broken){
                states.Add(item.Snapshot());
            }
        }
        states.AddRange(current.shattered);
        slot.dressing=states.ToArray();
    }
    readonly System.Collections.Generic.List<CampaignSave.Dressing> shattered=new();
    public void Broken(CampaignSave.Dressing item){shattered.Add(item);}

    IEnumerator Start()
    {
        yield return null;
        actor = FindFirstObjectByType<Movement>();
        if (!actor || !actor.View) yield break;
        art = Resources.Load<CampaignArt>("CampaignArt");
        stalker = FindFirstObjectByType<ShipStalker>();
        actor.View.gameObject.AddComponent<PropHandling>().Setup(actor);
        Physics.SyncTransforms();
        switch (gameObject.scene.name)
        {
            case "TheLand_Scene":
                // Nightstand beside the lamp and the two existing lounge side tables.
                Shelf(new Vector3(22.82f,1.20f,15.89f),.46f,.44f);
                Put(Prop.Mug,new Vector3(22.54f,1.21f,16.14f),-33);
                Shelf(new Vector3(15.61f,.96f,18.23f),.39f,.39f);
                Put(Prop.Journal,new Vector3(15.55f,.97f,18.21f),12);
                Put(Prop.Glass,new Vector3(15.87f,.97f,18.07f),0);
                Grade(new Vector3(21,1.6f,15.4f),9);
                break;
            case "RideToWork":
                // RideToWork now has solid pavements in the scene.
                foreach (float x in new[] {-92.4f,-88.6f,-85.5f})
                    if (Desk(new Vector3(x,4.378f,5.30f),180,Prop.Tray,Prop.Mug,Prop.Folder)) break;
                break;
            case "Pier_Scene":
                Fixture(Prop.Crate,new Vector3(-3.62f,-.7f,-18.95f),9);
                Fixture(Prop.Crate,new Vector3(-4.52f,-.7f,-18.74f),-5);
                Fixture(Prop.Crate,new Vector3(-12.2f,-.7f,-14.5f),12);
                Fixture(Prop.Crate,new Vector3(-13.23f,-.7f,-14.5f),-11);
                Desk(new Vector3(-3.65f,-.7f,-20.4f),90,Prop.Tray,Prop.Glass,Prop.Folder);
                break;
            case "UnderWaterBase_Scene":
                Desk(new Vector3(-120.91f,15.47f,.15f),-83,Prop.Keyboard,Prop.Mug,Prop.Journal);
                // Service runs follow the seven-degree rotation of the base walls.
                for (int i=0;i<3;i++)
                    Fixture(Prop.Locker,new Vector3(-112.35f+.78f*i,15.47f,-8.87f+.094f*i),173);
                Fixture(Prop.Panel,new Vector3(-113.93f,16.17f,-9.41f),173);
                Fixture(Prop.Riser,new Vector3(-115.24f,15.47f,-9.41f),173);
                Fixture(Prop.Switchboard,new Vector3(-120.86f,16.06f,-3.3f),-83);
                Fixture(Prop.Crate,new Vector3(-110.56f,15.47f,-7.72f),-12);
                Fixture(Prop.Crate,new Vector3(-111.58f,15.47f,-7.85f),4);
                var inspection=new GameObject("Maintenance bay / inspection beam").AddComponent<Light>();
                inspection.transform.SetParent(transform);
                inspection.transform.position=new Vector3(-113.4f,18.16f,-6.7f);
                inspection.transform.LookAt(new Vector3(-112.9f,16.5f,-8.6f));
                inspection.type=LightType.Spot;
                inspection.spotAngle=108;
                inspection.innerSpotAngle=64;
                inspection.range=5;
                inspection.color=new Color(.91f,.86f,.76f);
                inspection.intensity=4.5f;
                inspection.shadows=LightShadows.Soft;
                Grade(new Vector3(-118,17,1),-17);
                break;
            case "SpaceShipHorrorStart_Scene":
                foreach (var label in new[] {"Crew equipment table","Laboratory sample table","Cargo sorting table","Materials storage table","Workshop salvage table"})
                {
                    var table = GameObject.Find(label);
                    if (!table) continue;
                    var surface = table.GetComponentInChildren<MeshCollider>();
                    if (!surface) continue;
                    var b = surface.bounds;
                    var offset = new Vector3(label.StartsWith("Crew") ? 0 : b.extents.x*.73f,0,b.extents.z*.54f);
                    var ray = new Ray(b.center + offset + Vector3.up*(b.extents.y+.3f),Vector3.down);
                    if (surface.Raycast(ray,out var hit,.47f) && hit.normal.y>.7f)
                        Put(label.StartsWith("Crew") ? Prop.Mug : Prop.Glass, hit.point+Vector3.up*.015f,31);
                }
                break;
        }
        current=this;
        placed=true;
    }

    void Grade(Vector3 point,float temperature)
    {
        var zone = new GameObject("Local light adaptation");
        zone.transform.SetParent(transform);
        zone.transform.position = point;
        var bounds = zone.AddComponent<SphereCollider>();
        bounds.radius=1.6f;
        bounds.isTrigger=true;
        var v = zone.AddComponent<Volume>();
        v.priority=14; v.isGlobal=false; v.blendDistance=2.8f;
        localGrade=ScriptableObject.CreateInstance<VolumeProfile>();
        v.sharedProfile=localGrade;
        localGrade.Add<WhiteBalance>().temperature.Override(temperature);
        localGrade.Add<ColorAdjustments>().saturation.Override(-15);
    }

    void Fixture(Prop kind,Vector3 foot,float yaw)
    {
        var root=new GameObject(kind.ToString());
        root.transform.SetParent(transform,false);
        var model=Instantiate(art.props[(int)kind],root.transform,false);
        var parts=model.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds=parts[0].bounds;
        foreach(var part in parts)bounds.Encapsulate(part.bounds);
        model.transform.position-=bounds.center;
        foreach(var c in model.GetComponentsInChildren<Collider>()) c.enabled=false;
        var point=foot+Vector3.up*bounds.extents.y;
        var rotation=Quaternion.Euler(0,yaw,0);
        if(Physics.CheckBox(point,bounds.extents*.91f,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            Destroy(root);
            return;
        }
        root.transform.SetPositionAndRotation(point,rotation);
        root.AddComponent<BoxCollider>().size=bounds.size;
    }

    void Shelf(Vector3 p,float x,float z)
    {
        if (Physics.Raycast(p+Vector3.up*.06f,Vector3.down,.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return;
        var top = new GameObject("Table contact surface").AddComponent<BoxCollider>();
        top.transform.SetParent(transform);
        top.transform.position = p - Vector3.up*.03f;
        top.size = new Vector3(x*2,.06f,z*2);
    }

    bool Desk(Vector3 at,float yaw,Prop left,Prop center,Prop right)
    {
        if (!Physics.Raycast(at+Vector3.up*.45f,Vector3.down,out var hit,.95f,Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore) || hit.normal.y < .97f) return false;
        var rotation=Quaternion.Euler(0,yaw,0);
        if (Physics.CheckBox(hit.point+Vector3.up*.51f,new Vector3(.74f,.46f,.37f),rotation,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return false;
        var desk = Put(Prop.Desk,hit.point,yaw);
        var top = hit.point+Vector3.up*(desk.y+.014f);
        Put(left,top+rotation*new Vector3(-.397f,0,-.045f),yaw+5);
        Put(center,top+rotation*new Vector3(.017f,0,.129f),yaw-29);
        Put(right,top+rotation*new Vector3(.39f,0,-.095f),yaw-8);
        return true;
    }

    public HandlingProp Serve(Vector3 counter)
    {
        Put(Prop.Mug,counter,0);
        return transform.GetChild(transform.childCount-1).GetComponent<HandlingProp>();
    }

    Vector3 Put(Prop kind,Vector3 foot,float yaw)
    {
        var root=new GameObject(kind.ToString());
        root.transform.SetParent(transform,false);
        var model=Instantiate(art.props[(int)kind],root.transform,false);
        if (kind==Prop.Folder || kind==Prop.Journal) model.transform.localRotation=Quaternion.Euler(0,0,90);
        var renderers=model.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds=renderers[0].bounds;
        foreach(var r in renderers)
        {
            bounds.Encapsulate(r.bounds);
            if(!palette)
            {
                var old=r.sharedMaterial;
                palette=new Material(art.bulkheadSteel.shader){name="Office finishes / URP"};
                palette.SetTexture("_BaseMap",old.mainTexture);
                palette.SetColor("_BaseColor",old.color);
                palette.SetFloat("_Smoothness",.32f);
                palette.enableInstancing=true;
            }
            r.sharedMaterial=palette;
        }
        model.transform.position-=bounds.center;
        if(kind==Prop.Mug)
        {
            if(!glaze)
            {
                glaze=new Material(palette){name="Glazed stoneware"};
                glaze.SetTexture("_BaseMap",null);
                glaze.SetColor("_BaseColor",new Color(.83f,.825f,.76f));
                glaze.SetFloat("_Smoothness",.68f);
                stripe=new Material(glaze){name="Cobalt edge"};
                stripe.SetColor("_BaseColor",new Color(.095f,.23f,.32f));
                lining=new Material(glaze){name="Recessed glaze"};
                lining.SetColor("_BaseColor",new Color(.54f,.50f,.42f));
                stoneware=Stoneware.Create(bounds.size);
            }
            model.SetActive(false);
            var detailed=new GameObject("Ceramic shell",typeof(MeshFilter),typeof(MeshRenderer));
            detailed.transform.SetParent(root.transform,false);
            detailed.transform.localPosition=Vector3.right*((bounds.size.x-bounds.size.z)*.5f);
            detailed.GetComponent<MeshFilter>().sharedMesh=stoneware;
            detailed.GetComponent<MeshRenderer>().sharedMaterials=new[]{glaze,stripe,lining};
        }
        root.transform.SetPositionAndRotation(foot+Vector3.up*bounds.extents.y,Quaternion.Euler(0,yaw,0));
        if(kind==Prop.Desk) return bounds.size;
        foreach(var c in model.GetComponentsInChildren<Collider>()) c.enabled=false;
        var box=root.AddComponent<BoxCollider>();
        box.size=bounds.size;
        foreach(var c in actor.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c,box);
        var prop=root.AddComponent<HandlingProp>();
        prop.Setup(kind.ToString(),kind==Prop.Keyboard?.78f:kind==Prop.Glass?.15f:.34f,
            bounds.size,kind==Prop.Folder || kind==Prop.Journal ? art.clothSound : art.relaySound,stalker);
        // Cafe orders are fresh servings, even at the same counter position.
        if(!placed){
            loose.Add(prop);
            prop.Register(this,CampaignSave.Continuing?CampaignSave.Data.dressing:null);
        }
        return bounds.size;
    }

    void OnDestroy()
    {
        if(current==this)current=null;
        if(palette)Destroy(palette);
        if(glaze)Destroy(glaze);
        if(stripe)Destroy(stripe);
        if(lining)Destroy(lining);
        if(stoneware)Destroy(stoneware);
        if(!localGrade)return;
        foreach(var c in localGrade.components)Destroy(c);
        Destroy(localGrade);
    }
}

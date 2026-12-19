using UnityEngine;

// The apartment uses three copies of a dog-leg staircase. Heights are the actual
// mesh landing heights, including the small offsets between storeys.
public sealed class ApartmentStairs : MonoBehaviour
{
    static readonly float[] levels={.44f,-2.39f,-5.13f,-7.96f,-10.63f,-13.46f,-16.42f};
    PhysicsMaterial surface;
    ShipStorySet fixtures;

    public static float TreadHeight(Vector3 p)
    {
        if(p.x<16.15f || p.x>19.11f || p.z> -8.55f)return p.y;
        for(int i=0;i<levels.Length-1;i++)
        {
            if(p.y>levels[i]+.01f || p.y<levels[i+1]-.01f)continue;
            float step=(i%2==0? p.x-16.38f : 18.945f-p.x)/.315f;
            return Mathf.Max(levels[i+1],levels[i]-.315f*(1+Mathf.Round(step)));
        }
        return p.y;
    }

    void Start()
    {
        var art=Resources.Load<CampaignArt>("CampaignArt");
        if(!art || !art.bulkheadSteel)return;
        fixtures=new ShipStorySet(transform,art.bulkheadSteel,null);
        fixtures.ivory.EnableKeyword("_EMISSION");
        fixtures.ivory.SetColor("_EmissionColor",new Color(1.75f,2.1f,2.5f));
        // The visible lining sits in front of the structural wall collider.
        float face=21.62f;
        foreach(var wall in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            var b=wall.bounds;
            if(b.min.x>20.7f && b.min.x<face && b.size.y>18 && b.min.z< -11 && b.max.z> -10)
                face=b.min.x;
        }
        for(int i=1;i<levels.Length;i+=2)
        {
            var fitting=fixtures.Group("Landing light "+i,new Vector3(face-.04f,levels[i]+2.88f,-10.38f));
            fixtures.Box(fitting,"Backplate",Vector3.zero,new Vector3(.085f,.31f,.68f),fixtures.rubber);
            fixtures.Box(fitting,"Housing",Vector3.left*.043f,new Vector3(.095f,.27f,.615f),art.bulkheadSteel);
            fixtures.Oval(fitting,"Frosted glass",Vector3.left*.088f,new Vector3(.17f,.22f,.54f),fixtures.ivory);
            for(int j=-2;j<=2;j++)
            {
                var a=new Vector3(-.085f,.123f,j*.106f);
                var b=a+new Vector3(-.097f,-.044f,0);
                var c=b-Vector3.up*.158f;
                fixtures.Rod(fitting,"Guard",a,b,.012f,fixtures.steel);
                fixtures.Rod(fitting,"Guard",b,c,.012f,fixtures.steel);
                fixtures.Rod(fitting,"Guard",c,a-Vector3.up*.246f,.012f,fixtures.steel);
            }
            var spill=fixtures.Group("Diffuser",Vector3.left*.25f,fitting).gameObject.AddComponent<Light>();
            spill.type=LightType.Spot;
            spill.transform.rotation=Quaternion.LookRotation(Vector3.left+Vector3.down*.86f);
            spill.color=new Color(.69f,.82f,1f);
            spill.range=6.4f;
            spill.intensity=4.2f;
            spill.innerSpotAngle=64;
            spill.spotAngle=132;
        }
    }

    public void Install()
    {
        foreach(var part in GameObject.FindGameObjectsWithTag("Ladder"))
        {
            if(part.scene!=gameObject.scene || !part.TryGetComponent<Collider>(out var c)) continue;
            if(part.name.StartsWith("ladtrigger") || part.name.StartsWith("Plane")) c.enabled=false;
        }
        surface = new PhysicsMaterial("Steel stair nosings")
        {
            dynamicFriction=0,staticFriction=0,frictionCombine=PhysicsMaterialCombine.Minimum,
            bounciness=0
        };
        for(int i=0;i<levels.Length-1;i++)
        {
            bool outbound=i%2==0;
            float z=outbound?-9.34f:-11.43f;
            float from=outbound?16.10f:19.11f, to=outbound?19.11f:16.10f;
            Span(new Vector3(from,levels[i],z),new Vector3(to,levels[i+1],z),1.81f);
            if(!outbound)continue;
            // Continuous support across the seams between imported landing meshes.
            Span(new Vector3(19.09f,levels[i+1],-10.39f),new Vector3(20.64f,levels[i+1],-10.39f),3.76f);
            Span(new Vector3(13.23f,levels[i],-10.39f),new Vector3(16.12f,levels[i],-10.39f),3.76f);
            Span(new Vector3(14.67f,levels[i]-.57f,-7.02f),new Vector3(14.67f,levels[i],-8.67f),2.85f);
        }
        // Keep the side of the open flight behind the guardrail.
        var rail=new GameObject("Stair guard").AddComponent<BoxCollider>();
        rail.transform.SetParent(transform,false);
        rail.center=new Vector3(18.45f,-7.5f,-8.51f);
        rail.size=new Vector3(4.62f,21,.11f);
    }

    void Span(Vector3 from,Vector3 to,float width)
    {
        var col=new GameObject("Steel stairs").AddComponent<BoxCollider>();
        col.transform.SetParent(transform,false);
        col.transform.SetPositionAndRotation((from+to)*.5f,Quaternion.LookRotation(to-from,Vector3.up));
        col.center=Vector3.down*.035f;
        col.size=new Vector3(width,.07f,(to-from).magnitude+.012f);
        col.sharedMaterial=surface;
    }

    public bool Support(Rigidbody body, CapsuleCollider capsule, out Vector3 normal)
    {
        normal=Vector3.up;
        Vector3 p=body.position;
        if(p.z > -6.8f || p.z < -12.7f || p.x<13 || p.x>21) return false;
        float radius=capsule.radius;
        if(!Physics.SphereCast(p+Vector3.up*(radius+.12f),radius-.025f,Vector3.down,
            out var hit,.33f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.normal.y<.56f)
            return false;
        normal=hit.normal;
        return true;
    }

    void OnDestroy(){fixtures?.Dispose();if(surface)Destroy(surface);}
}

using UnityEngine;
using UnityEngine.Rendering;

public sealed class DrinkSpill : MonoBehaviour
{
    Material glaze;
    Mesh pool;
    Vector3[] rim;
    internal bool IsWater {get; private set;}
    AudioSource splash;
    float nextSplash;

    internal static void PipeLeak(Transform anchor,RaycastHit hit,CampaignArt art)
    {
        if(!art || !art.bulkheadSteel || hit.normal.y<.98f || hit.rigidbody)return;
        var water=new GameObject("Service bay puddle").AddComponent<DrinkSpill>();
        water.transform.SetParent(anchor,false);
        water.transform.SetPositionAndRotation(hit.point+hit.normal*.0016f,
            Quaternion.FromToRotation(Vector3.up,hit.normal));
        water.IsWater=true;
        water.Form(.74f,new Color(.19f,.29f,.34f,.45f),art.bulkheadSteel);
        var film=water.glaze;
        film.SetFloat("_Surface",1);
        film.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        film.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        film.SetFloat("_ZWrite",0);
        film.SetFloat("_Metallic",.05f);
        film.SetOverrideTag("RenderType","Transparent");
        film.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        film.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        film.DisableKeyword("_EMISSION");
        film.renderQueue=(int)RenderQueue.Transparent;
        film.SetShaderPassEnabled("ShadowCaster",false);
        film.SetShaderPassEnabled("DepthOnly",false);
        film.SetShaderPassEnabled("DepthNormals",false);
        film.SetTexture("_BaseMap",art.condensation);
        if(art.splash){
            water.splash=water.gameObject.AddComponent<AudioSource>();
            water.splash.clip=art.splash;
            water.splash.playOnAwake=false;
            water.splash.volume=.12f;
            water.splash.spatialBlend=1;
            water.splash.maxDistance=5;
            water.splash.rolloffMode=AudioRolloffMode.Linear;
        }
    }

    internal void Step(float force)
    {
        if(!splash || Time.time<nextSplash)return;
        nextSplash=Time.time+.22f;
        splash.pitch=1.18f-.26f*force;
        splash.volume=.07f+.13f*force;
        splash.Play();
    }
    internal bool Touches(Vector3 point){
        var local=transform.InverseTransformPoint(point);
        if(Mathf.Abs(local.y*transform.localScale.y)>.035f)return false;
        int slice=Mathf.RoundToInt(Mathf.Atan2(local.z/1.14f,local.x/.81f)*24/Mathf.PI);
        float extent=rim[1+(slice+48)%48].magnitude;
        return extent>.001f && local.sqrMagnitude<(extent+.04f)*(extent+.04f);
    }

    public static void Pour(ContactPoint hit,Vector3 centre,Vector3 velocity,float amount,Color tint,Material source)
    {
        if(amount<=0 || !source)return;
        // A cup can hit a wall before the drink reaches the ground.
        Vector3 origin=hit.normal.y>.84f?hit.point+Vector3.up*.04f:centre+hit.normal*.035f;
        if(!Physics.Raycast(origin,Vector3.down,out var floor,5,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
           || floor.normal.y<.84f)return;
        var spill=new GameObject("Spilled drink").AddComponent<DrinkSpill>();
        spill.transform.position=floor.point+floor.normal*.0025f;
        var axis=Vector3.ProjectOnPlane(velocity,floor.normal);
        if(axis.sqrMagnitude<.01f)axis=Vector3.ProjectOnPlane(Vector3.forward,floor.normal);
        spill.transform.rotation=Quaternion.LookRotation(axis,floor.normal);
        spill.Form(Mathf.Sqrt(amount)*.205f,tint,source);
    }

    void Form(float radius,Color tint,Material source)
    {
        const int steps=48;
        var points=new Vector3[steps+1];
        var tris=new int[steps*3];
        for(int i=0;i<steps;i++){
            float a=2*Mathf.PI*i/steps;
            float reach=radius*(1+.1f*Mathf.Sin(3*a)+.06f*Mathf.Sin(7*a)+.04f*Mathf.Cos(11*a));
            var end=new Vector3(.81f*Mathf.Cos(a),0,1.14f*Mathf.Sin(a))*reach;
            // Keep the rim on the same plane even at the edge of a desk.
            for(int j=1;j<=10;j++){
                var test=end*(j*.1f);
                var pos=transform.TransformPoint(test);
                if(!Physics.Raycast(pos+Vector3.up*.025f,Vector3.down,out var support,.04f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                    Mathf.Abs(support.point.y-pos.y)>.005f)break;
                points[i+1]=test;
            }
            tris[i*3+1]=(i+1)%steps+1;
            tris[i*3+2]=i+1;
        }
        rim=points;
        FindFirstObjectByType<CampaignScene>()?.AddSpill(this);
        pool=new Mesh{name="Drink meniscus",vertices=points,triangles=tris};
        var uv=new Vector2[points.Length];
        for(int i=0;i<points.Length;i++)uv[i]=Vector2.one*.5f+new Vector2(points[i].x,points[i].z)/Mathf.Max(.001f,2.8f*radius);
        pool.uv=uv;
        pool.RecalculateNormals();
        pool.RecalculateTangents();
        gameObject.AddComponent<MeshFilter>().sharedMesh=pool;
        glaze=new Material(source);
        glaze.color=tint;
        if(glaze.HasProperty("_Smoothness"))glaze.SetFloat("_Smoothness",.94f);
        var surface=gameObject.AddComponent<MeshRenderer>();
        surface.sharedMaterial=glaze;
        surface.shadowCastingMode=ShadowCastingMode.Off;
        if(IsWater){
            transform.localScale=Vector3.one;
            enabled=false;
            return;
        }
        transform.localScale=Vector3.one*.08f;
        Destroy(gameObject,150);
    }

    void Update(){
        float size=Mathf.MoveTowards(transform.localScale.x,1,Time.deltaTime*(.32f+3.8f*(1-transform.localScale.x)));
        transform.localScale=Vector3.one*size;
        if(size>=1)enabled=false;
    }

    void OnDestroy(){
        if(pool)Destroy(pool);
        if(glaze)Destroy(glaze);
    }
}

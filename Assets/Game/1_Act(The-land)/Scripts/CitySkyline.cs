using UnityEngine;

public sealed class CitySkyline : MonoBehaviour
{
    Material hull, red, mist;
    Transform plane, beacon;
    float pass;
    Vector3 start;
    void Start()
    {
        mist=new Material(Resources.Load<Shader>("AtmosphereMotes"));
        mist.mainTexture=Resources.Load<CampaignArt>("CampaignArt").airborne;
        int roof=0;
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(!r.name.ToLowerInvariant().Contains("roof") || r.bounds.center.y<14 ||
                r.bounds.size.x<5 || roof++%6!=0)continue;
            var smoke=new GameObject("Heating vent").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(transform,false);
            smoke.transform.position=new Vector3(r.bounds.center.x,r.bounds.max.y,r.bounds.center.z);
            smoke.transform.rotation=Quaternion.LookRotation(Vector3.up+Vector3.right*.52f);
            smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=smoke.main;
            main.startSize=2.2f; main.startLifetime=6;
            main.startSpeed=1.7f; main.startColor=new Color(.65f,.7f,.76f,.19f);
            var shape=smoke.shape;shape.angle=9;shape.radius=.28f;
            var emission=smoke.emission;emission.rateOverTime=4;
            var grow=smoke.sizeOverLifetime;grow.enabled=true;
            grow.size=new ParticleSystem.MinMaxCurve(2.4f,AnimationCurve.Linear(0,.15f,1,1));
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial=mist;
            smoke.Play();
        }
        hull=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        hull.SetColor("_BaseColor",new Color(.14f,.155f,.18f));
        red=new Material(hull);
        red.EnableKeyword("_EMISSION");red.SetColor("_EmissionColor",Color.red*6);
        plane=new GameObject("Passing flight").transform;
        plane.SetParent(transform,false);
        Transform Piece(Vector3 pos,Vector3 scale,float yaw,Material m)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.GetComponent<Collider>().enabled=false;
            part.transform.SetParent(plane,false);
            part.transform.localPosition=pos;
            part.transform.localScale=scale;
            part.transform.localRotation=Quaternion.Euler(0,yaw,0);
            part.GetComponent<Renderer>().sharedMaterial=m;
            return part.transform;
        }
        Piece(Vector3.zero,new Vector3(15,1.3f,1.5f),0,hull);
        for(int i=-1;i<=1;i+=2)
            Piece(new Vector3(-1,0,i*3.1f),new Vector3(2,.32f,7.6f),-i*24,hull);
        Piece(new Vector3(-6,0,0),new Vector3(1.7f,.4f,5),0,hull);
        Piece(new Vector3(-6,1,0),new Vector3(1.55f,2.4f,.24f),0,hull);
        beacon=Piece(Vector3.down,new Vector3(.66f,.66f,.66f),0,red);
        pass=Time.time+3;
        plane.gameObject.SetActive(false);
    }
    void Update()
    {
        float t=Time.time-pass;
        if(t<0)return;
        if(t>26){plane.gameObject.SetActive(false);pass=Time.time+Random.Range(35,81);return;}
        if(!plane.gameObject.activeSelf)
        {
            var cam=Camera.main;
            if(!cam)return;
            start=cam.transform.position+new Vector3(-260,103,43);
            plane.gameObject.SetActive(true);
        }
        plane.position=start+Vector3.right*(t*20);
        beacon.gameObject.SetActive(CoastalSkyLighting.Dusk>.4f && t%1.25f<.18f);
    }
    void OnDestroy(){if(hull)Destroy(hull);if(red)Destroy(red);if(mist)Destroy(mist);}
}
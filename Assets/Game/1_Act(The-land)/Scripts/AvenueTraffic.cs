using System.Collections.Generic;
using UnityEngine;

public sealed class AvenueTraffic : MonoBehaviour
{
    readonly List<Motorist> traffic=new();
    readonly List<Light> lamps=new();
    readonly RaycastHit[] hits=new RaycastHit[16];

    Material stripe, rim;

    sealed class Motorist
    {
        public Rigidbody body;
        public Vector3 origin;
        public float exit, waited, until, offset;
        public bool turned;
    }

    public void Build(traficlight[] signals)
    {

        var road=GameObject.Find("Road surface").GetComponent<BoxCollider>();
        road.size=new Vector3(1050,1,168);
        var second=signals[1];
        second.transform.position+=new Vector3(232,second.StopLine.y,60)-second.StopLine;
        gameObject.AddComponent<CitySkyline>();
        var district=GameObject.Find("Hudson district");
        DressDiversion(district.transform);
        var parked=new List<Transform>();
        foreach(var t in district.GetComponentsInChildren<Transform>())
        {
            if(t.name=="Parked coupe")
            {
                if(t.position.x<270 && t.position.z>5)t.position=new Vector3(t.position.x<160?61.5f:251.2f,t.position.y,32);
                parked.Add(t);
                t.localScale=Vector3.one*108;
                var box=t.GetComponent<BoxCollider>();
                var bounds=t.GetComponentsInChildren<Renderer>();
                var b=bounds[0].bounds;
                foreach(var r in bounds)b.Encapsulate(r.bounds);
                t.position+=Vector3.up*(4.17f-b.min.y);
                box.center=t.InverseTransformPoint(b.center+Vector3.up*(4.17f-b.min.y));
                box.size=new Vector3(b.size.x*.94f,b.size.y*.91f,b.size.z*.97f)/108f;
            }
            if(t.name=="SM_StreetLight_Modern_01" && t.GetComponent<BoxCollider>())
            {
                var lamp=new GameObject("Street lamp").AddComponent<Light>();
                lamp.transform.SetParent(t,false);
                lamp.transform.position=t.position+Vector3.up*4.1f;
                lamp.range=12;lamp.color=new Color(1,.77f,.48f);lamp.enabled=false;
                lamps.Add(lamp);
            }
        }
        stripe=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        stripe.SetColor("_BaseColor",new Color(.97f,.6f,.06f));
        void Mark(float x,float z,float width,float depth)
        {
            var line=GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name="Diversion marking";
            line.transform.SetParent(transform,false);
            line.transform.position=new Vector3(x,4.181f,z);
            line.transform.localScale=new Vector3(width,.015f,depth);
            Destroy(line.GetComponent<Collider>());
            line.GetComponent<Renderer>().sharedMaterial=stripe;
        }
        Mark(156.7f,59.86f,185,.11f);
        Mark(156.7f,60.18f,185,.11f);
        foreach(float x in new[]{55.43f,257.53f})Mark(x,28,.11f,47);
        var paint=GameObject.Find("Block1N Paint").GetComponent<Renderer>().sharedMaterial;
        void Stroke(Vector3 from,Vector3 to,float width)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.GetComponent<Collider>().enabled=false;
            obj.name="Turn guidance";obj.transform.SetParent(transform,false);
            obj.transform.SetPositionAndRotation((from+to)/2,Quaternion.LookRotation(to-from));
            obj.transform.localScale=new Vector3(width,.008f,Vector3.Distance(from,to));
            obj.GetComponent<Renderer>().sharedMaterial=paint;
        }
        foreach(float z in new[]{56.7f,63.4f})
            for(float x=67;x<248;x+=7)Stroke(new Vector3(x,4.186f,z),new Vector3(x+3,4.186f,z),.11f);
        foreach(float x in new[]{52.2f,59,254.2f,261})
            for(float z=8;z<52;z+=7)Stroke(new Vector3(x,4.186f,z),new Vector3(x,4.186f,z+3),.11f);
        // Short painted arcs join the lane guides through each intersection.
        var bends=new[]{new Vector3(52,4.195f,2),new Vector3(52,4.195f,64),
            new Vector3(261,4.195f,64),new Vector3(261,4.195f,2)};
        var vectors=new[]{Vector3.right,Vector3.forward,Vector3.right,Vector3.back,Vector3.right};
        for(int i=0;i<bends.Length;i++){
            Vector3 a=vectors[i],b=vectors[i+1];
            Vector3 pivot=bends[i]-a*9+b*9;
            Vector3 Arc(float angle)=>pivot+9*(a*Mathf.Sin(angle)-b*Mathf.Cos(angle));
            for(int j=0;j<6;j++)Stroke(Arc(j*Mathf.PI/12),Arc((j+.56f)*Mathf.PI/12),.14f);
        }
        foreach(float x in new[]{55.6f,257.7f}){
            foreach(float z in new[]{6.25f,51.25f}){
                for(int j=-7;j<=7;j++){
                    var mid=new Vector3(x+j*.88f,4.198f,z);
                    Stroke(mid-Vector3.forward*.95f,mid+Vector3.forward*.95f,.41f);
                }
            }
        }
        void Arrow(Vector3 at,Vector3 incoming,Vector3 outgoing)
        {
            at.y=4.202f;
            var tip=at+outgoing*1.17f;
            Stroke(at-incoming*3,at,.31f);
            Stroke(at-incoming*.1f,tip,.31f);
            foreach(int side in new[]{-1,1})Stroke(tip,tip-outgoing*.65f+incoming*.5f*side,.23f);
        }
        Arrow(new Vector3(34,0,1.9f),Vector3.right,Vector3.forward);
        Arrow(new Vector3(50.5f,0,46),Vector3.forward,Vector3.right);
        Arrow(new Vector3(225,0,65),Vector3.right,Vector3.back);
        Arrow(new Vector3(262.7f,0,16),Vector3.back,Vector3.right);
        rim=new Material(stripe);
        rim.SetColor("_BaseColor",new Color(.83f,.023f,.015f));
        foreach(float x in new[]{-62f,13,170,353,520,708}){
            var post=new GameObject("80 km/h");
            post.transform.SetParent(transform,false);
            post.transform.position=new Vector3(x,7,x==170?69:-10.65f);
            post.transform.rotation=Quaternion.Euler(0,90,0);
            var text=post.AddComponent<TextMesh>();text.text="80";text.characterSize=.098f;text.fontSize=72;
            text.anchor=TextAnchor.MiddleCenter;text.color=Color.black;
            var panel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Destroy(panel.GetComponent<Collider>());
            panel.transform.SetParent(post.transform,false);panel.transform.localPosition=Vector3.forward*.07f;
            panel.transform.localRotation=Quaternion.Euler(90,0,0);panel.transform.localScale=new Vector3(1.34f,.045f,1.34f);

            var edge=Instantiate(panel,post.transform);
            edge.GetComponent<Collider>().enabled=false;
            edge.transform.localPosition=Vector3.forward*.12f;
            edge.transform.localScale=new Vector3(1.63f,.038f,1.63f);
            edge.GetComponent<Renderer>().sharedMaterial=rim;
            var pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);pole.transform.SetParent(post.transform,false);
            pole.transform.localPosition=new Vector3(0,-1.34f,.13f);pole.transform.localScale=new Vector3(.075f,1.32f,.075f);
        }
        int trafficIndex=0;
        foreach(float exit in new[]{55.6f,257.7f,385.6f,590.6f,750.6f}){
            var t=Instantiate(parked[trafficIndex++%parked.Count],transform);
            t.name="City traffic";var rb=t.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic=true;rb.interpolation=RigidbodyInterpolation.Interpolate;
            var origin=new Vector3(exit+96,t.position.y,-6.3f);
            rb.position=origin;rb.rotation=Quaternion.Euler(0,90,0);
            traffic.Add(new Motorist{body=rb,origin=origin,exit=exit,until=Time.time+trafficIndex*2});
        }
    }

    void DressDiversion(Transform district)
    {
        var block=GameObject.Find("Block 2 north").transform;
        var pavement=GameObject.Find("Block1N Flagstone").GetComponent<Renderer>().sharedMaterial;
        var trees=block.Find("Tree");
        var light=block.Find("SM_StreetLight_Modern_01");
        var bench=block.Find("SM_Park_Bench_01") ?? block.Find("SM_Park_Bench_02");
        var litter=block.Find("SM_TrashCan_01") ?? block.Find("SM_TrashCan_02");
        Transform Clone(Transform source,float x,float z,float yaw=0)
        {
            if(!source)return null;
            var copy=Instantiate(source,district);
            copy.name=source.name;
            copy.position=new Vector3(x,source.position.y,z);
            copy.Rotate(Vector3.up,yaw,Space.World);
            return copy;
        }
        for(int i=0;i<2;i++)
        {
            int side=i==0?1:-1;
            var curb=GameObject.CreatePrimitive(PrimitiveType.Cube);
            curb.name="Bypass pavement";
            curb.transform.SetParent(district,false);
            curb.transform.position=new Vector3(156.65f,4.269f,side>0?69.17f:50.4f);
            curb.transform.localScale=new Vector3(185,.21f,side>0?4.05f:4.9f);
            curb.GetComponent<Renderer>().sharedMaterial=pavement;
            for(float x=72+i*8;x<249;x+=25){
                if(side>0 && Mathf.Abs(x-123)<13)continue;
                Clone(light,x,60+side*7.85f,180*i);
                Clone(trees,x+4,60+side*10.93f);
                Clone(bench,x+9,60+side*10.99f,180*i);
                Clone(litter,x+11.5f,60+side*10.91f);
            }
        }
        foreach(float x in new[]{55.6f,257.7f,385.6f,590.6f,750.6f}){
            foreach(int side in new[]{-1,1}){
                float edge=x+side*8.15f;
                foreach(int direction in new[]{-1,1}){
                    float start=direction==1?10f:-16.25f;
                    float end=direction==1?47.8f:-58;
                    var curb=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    curb.name="Cross street pavement";
                    curb.transform.SetParent(district,false);
                    curb.transform.position=new Vector3(edge,4.269f,(start+end)/2);
                    curb.transform.localScale=new Vector3(2.15f,.21f,Mathf.Abs(end-start));
                    curb.GetComponent<Renderer>().sharedMaterial=pavement;
                    float yaw=side==1?90:-90;
                    Clone(light,edge,start+direction*3,yaw);
                    Clone(light,edge,end-direction*4,yaw);
                    Clone(trees,edge,start+direction*11);
                    Clone(bench,edge,start+direction*16,yaw);
                    Clone(litter,edge,start+direction*18,yaw);
                    Clone(trees,edge,start+direction*26);
                }
            }
        }
    }

    void FixedUpdate()
    {
        foreach(var ai in traffic){
            if(Time.time<ai.until)continue;
            var rb=ai.body;
            var p=rb.position;
            if(p.z < -55){
                rb.position=ai.origin;rb.rotation=Quaternion.Euler(0,90,0);
                ai.turned=false;ai.until=Time.time+8;ai.offset=0;continue;
            }
            if(p.x<ai.exit+7)ai.turned=true;
            Vector3 delta=ai.turned?new Vector3(ai.exit, p.y,-60)-p:Vector3.left;
            var dir=ai.turned?Vector3.RotateTowards(-rb.transform.forward,delta.normalized,1.25f*Time.fixedDeltaTime,0):Vector3.left;
            bool blocked=false;
            int count=Physics.SphereCastNonAlloc(p,1.06f,dir,hits,9,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){
                var other=hits[i].rigidbody;
                if(other && other!=rb && (other.GetComponent<Movement>()||other.GetComponent<Car>()))blocked=true;
            }
            if(blocked){
                ai.waited+=Time.fixedDeltaTime;
                if(ai.waited<1.6f || ai.turned)continue;
            }else if(ai.waited>0)ai.waited=Mathf.Max(0,ai.waited-Time.fixedDeltaTime*.45f);
            float offset=Mathf.MoveTowards(ai.offset,ai.waited>0 && !ai.turned?-2.1f:0,Time.fixedDeltaTime*2);
            rb.MovePosition(p+dir*(Time.fixedDeltaTime*(blocked?1.4f:ai.turned?6:9))+Vector3.forward*(offset-ai.offset));
            ai.offset=offset;rb.MoveRotation(Quaternion.LookRotation(-dir));
        }
    }
    void Update()
    {
        float dusk=CoastalSkyLighting.Dusk;
        Shader.SetGlobalFloat("_DistrictNight",dusk);
        foreach(var lamp in lamps){lamp.enabled=dusk>.02f;lamp.intensity=8*dusk;}
    }
    void OnDestroy(){if(rim)Destroy(rim);if(stripe)Destroy(stripe);Shader.SetGlobalFloat("_DistrictNight",0);}
}
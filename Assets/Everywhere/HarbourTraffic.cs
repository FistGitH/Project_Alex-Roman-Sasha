using UnityEngine;

// Keep the moving vessels in open water beyond the western edge of the quay.
public sealed class HarbourTraffic : MonoBehaviour
{
    readonly Transform[] hulls=new Transform[2];
    void Start()
    {
        int i=0;
        foreach(string model in new[]{"S7","S4"})
        {
            var template=GameObject.Find(model);
            if(!template)continue;
            var pivot=new GameObject("Harbour service "+model).transform;
            pivot.SetParent(transform,false);
            var vessel=Instantiate(template,pivot,false);
            foreach(var c in vessel.GetComponentsInChildren<Collider>()) c.enabled=false;
            foreach(var r in vessel.GetComponentsInChildren<Rigidbody>())r.isKinematic=true;
            foreach(var t in vessel.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
            var renderers=vessel.GetComponentsInChildren<MeshRenderer>();
            if(renderers.Length==0){Destroy(pivot.gameObject);continue;}
            var bounds=renderers[0].bounds;
            foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            vessel.transform.position-=bounds.center;
            if(bounds.size.x>bounds.size.z)vessel.transform.RotateAround(pivot.position,Vector3.up,-90);
            pivot.localScale=Vector3.one*(i==0?25:34)/Mathf.Max(1,bounds.size.x,bounds.size.z);
            pivot.position=new Vector3(-165-i*48,-1.8f+bounds.extents.y*pivot.localScale.x*.76f,0);
            hulls[i++]=pivot;
        }
    }

    void Update()
    {
        for(int i=0;i<hulls.Length;i++)
        {
            var p=hulls[i];if(!p)continue;
            float a=Time.time*(i==0?.052f:.044f)+i*2.7f;
            float x=-168-i*54+18*Mathf.Cos(a);
            float z=110*Mathf.Sin(a);
            float heading=Mathf.Atan2(-18*Mathf.Sin(a),110*Mathf.Cos(a))*Mathf.Rad2Deg;
            p.SetPositionAndRotation(new Vector3(x,p.position.y,z),Quaternion.Euler(0,heading,Mathf.Sin(Time.time+i)*1.45f));
        }
    }
}
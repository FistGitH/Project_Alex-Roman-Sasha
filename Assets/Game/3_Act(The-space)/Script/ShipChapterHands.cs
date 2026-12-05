using UnityEngine;
using System.Collections.Generic;

public sealed partial class ShipChapter
{
    sealed class Arm
    {
        public Transform upper,elbow,wrist;
        public readonly List<Transform> fingers=new List<Transform>();
        public readonly List<Quaternion> open=new List<Quaternion>();
        public float upperLength,lowerLength;
        public Quaternion wristBind;
        public Transform middleKnuckle;
    }
    readonly Arm[] arms=new Arm[2];
    Transform handRig,heldTorch,heldRoll;
    float reachStart,reachLength,coverGrip;
    bool useBoth;
    Vector3 reachPoint,coverPoint;

    void BuildHands()
    {
        if(!armsModel)return;
        handRig=Instantiate(armsModel,eyes.transform).transform;
        handRig.localPosition=Vector3.zero;handRig.localRotation=Quaternion.identity;
        var animator=handRig.GetComponent<Animator>();if(animator)animator.enabled=false;
        for(int i=0;i<2;i++){
            string side=i==0?".L":".R";
            var a=arms[i]=new Arm();
            a.upper=Child(handRig.gameObject,"Arm_1"+side);
            a.elbow=Child(handRig.gameObject,"Arm_2"+side);
            a.wrist=Child(handRig.gameObject,"Hand_1"+side);
            if(!a.upper || !a.elbow || !a.wrist){handRig.gameObject.SetActive(false);return;}
            a.wristBind=a.wrist.localRotation;
            a.middleKnuckle=Child(handRig.gameObject,"Finger_3_1"+side);
            if(i==0){
                float span=Vector3.Distance(a.upper.position,a.elbow.position)+Vector3.Distance(a.elbow.position,a.wrist.position);
                handRig.localScale*=.62f/Mathf.Max(span,.001f);
            }
            a.upperLength=Vector3.Distance(a.upper.position,a.elbow.position);
            a.lowerLength=Vector3.Distance(a.elbow.position,a.wrist.position);
            foreach(var finger in a.wrist.GetComponentsInChildren<Transform>())
                if(finger.name.StartsWith("Finger_") && finger.name.EndsWith(side)){
                    a.fingers.Add(finger);a.open.Add(finger.localRotation);
                }
        }
        foreach(var skin in handRig.GetComponentsInChildren<SkinnedMeshRenderer>()){
            skin.updateWhenOffscreen=true;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var mats=skin.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
                mats[i]=Finish(mats[i] && mats[i].name.StartsWith("Hand")?handAlbedo:armAlbedo);
            skin.sharedMaterials=mats;
        }
        heldTorch=art.Group("Flashlight grip",Vector3.zero,eyes.transform);
        var model=art.FitModel(heldTorch,torchPrefab,Vector3.one*.30f,Vector3.zero,true);
        var filter=model.GetComponentInChildren<MeshFilter>();
        var bounds=filter.sharedMesh.bounds;
        var axis=bounds.size.x>bounds.size.y && bounds.size.x>bounds.size.z?Vector3.right:
            bounds.size.y>bounds.size.z?Vector3.up:Vector3.forward;
        var direction=heldTorch.InverseTransformDirection(filter.transform.TransformDirection(axis));
        model.localRotation=Quaternion.FromToRotation(direction,Vector3.forward)*model.localRotation;
        var meshCenter=filter.transform.TransformPoint(bounds.center);
        model.position+=heldTorch.position-meshCenter;
        heldTorch.gameObject.SetActive(false);
        heldRoll=art.Group("Dressing in hand",Vector3.zero,eyes.transform);
        Prop(heldRoll,medicalModel,"Bandage",bandageMap,.105f,Vector3.zero);
        heldRoll.gameObject.SetActive(false);
    }
    void Reach(Vector3 point,float duration,bool both=false)
    {reachStart=Time.time;reachLength=duration;reachPoint=point;useBoth=both;}
    void LateUpdate()
    {
        if(!eyes || !bag || !artReady)return;
        if(wounds==2 && !busy && !hidden)
            eyes.transform.rotation*=Quaternion.Euler(.42f*Mathf.Sin(Time.time*1.35f),0,.85f*Mathf.Sin(Time.time*.93f));
        if(!handRig || !handRig.gameObject.activeSelf || !heldTorch)return;
        bool torchInHand=Selected(Gear.Torch) && !hidden && !busy;
        heldTorch.gameObject.SetActive(torchInHand);
        float time=reachLength>0?(Time.time-reachStart)/reachLength:2;
        bool dressing=useBoth && time>=0 && time<1 && !busy;
        heldRoll.gameObject.SetActive(dressing);
        float reach=time>=0 && time<1?Mathf.Sin(time*Mathf.PI):0;
        var eye=eyes.transform;
        for(int i=0;i<2;i++)
        {
            var a=arms[i];float side=i==0?-1:1;
            Vector3 shoulder=eye.TransformPoint(new Vector3(side*.225f,-.27f,-.17f));
            Vector3 rest=new Vector3(side*.24f,-.38f,.21f);
            if(torchInHand && i==1)rest=new Vector3(.20f,-.20f,.34f);
            rest.y+=.007f*Mathf.Sin(Time.time*2+i);
            Vector3 wrist=eye.TransformPoint(rest);
            float extension=i==1 || useBoth?reach:0;
            wrist=Vector3.Lerp(wrist,reachPoint,extension);
            wrist=Vector3.Lerp(wrist,coverPoint,coverGrip*(i==1?1:.65f));
            if(dressing){
                Vector3 center=new Vector3(-.055f,-.21f,.31f);
                float turn=time*Mathf.PI*3;
                Vector3 action=i==0?center+new Vector3(.04f,0,.065f):
                    center+new Vector3(.068f*Mathf.Cos(turn),.040f*Mathf.Sin(turn),-.06f);
                wrist=Vector3.Lerp(wrist,eye.TransformPoint(action),Mathf.Clamp01(reach*2.5f));
            }
            var dir=(wrist-shoulder).normalized;
            float distance=Mathf.Clamp(Vector3.Distance(wrist,shoulder),.09f,a.upperLength+a.lowerLength-.001f);
            float along=(a.upperLength*a.upperLength-a.lowerLength*a.lowerLength+distance*distance)/(2*distance);
            var pole=Vector3.ProjectOnPlane(eye.right*side-eye.up,dir).normalized;
            var elbow=shoulder+dir*along+pole*Mathf.Sqrt(Mathf.Max(0,a.upperLength*a.upperLength-along*along));
            a.upper.position=shoulder;
            a.upper.rotation=Quaternion.FromToRotation(a.elbow.position-shoulder,elbow-shoulder)*a.upper.rotation;
            a.elbow.rotation=Quaternion.FromToRotation(a.wrist.position-a.elbow.position,shoulder+dir*distance-a.elbow.position)*a.elbow.rotation;
            a.wrist.localRotation=a.wristBind;
            if(a.middleKnuckle){
                var aim=torchInHand && i==1?(-eye.right*.74f+eye.forward*.40f-eye.up*.25f):
                    Vector3.Lerp(eye.forward-eye.up*.25f,dir,Mathf.Max(extension,coverGrip));
                a.wrist.rotation=Quaternion.FromToRotation(a.middleKnuckle.position-a.wrist.position,aim)*a.wrist.rotation;
            }
            float curl=torchInHand && i==1?.72f:Mathf.Clamp01(.20f+extension*.55f+coverGrip*.62f);
            for(int j=0;j<a.fingers.Count;j++)
                a.fingers[j].localRotation=a.open[j]*Quaternion.Euler(0,0,side*curl*32);
            if(i==1 && dressing)heldRoll.SetPositionAndRotation(a.wrist.position+eye.forward*.05f,eye.rotation*Quaternion.Euler(0,0,time*280));
            if(i==1 && torchInHand)
            {
                heldTorch.SetPositionAndRotation(a.wrist.position-eye.right*.065f+eye.up*.024f+eye.forward*.075f,eye.rotation);
                torch.transform.SetPositionAndRotation(heldTorch.position+eye.forward*.165f,
                    Quaternion.LookRotation(eye.position+eye.forward*7-heldTorch.position,eye.up));
            }
        }
    }
    void Dust(Transform seat)
    {
        var obj=new GameObject("Dust released by the seal");
        obj.transform.SetPositionAndRotation(seat.TransformPoint(new Vector3(0,1.52f,.40f)),Quaternion.LookRotation(Vector3.up));
        var ps=obj.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.loop=false;main.startLifetime=new ParticleSystem.MinMaxCurve(.35f,.7f);
        main.startSpeed=.34f;main.startSize=new ParticleSystem.MinMaxCurve(.018f,.06f);
        main.startColor=new Color(.62f,.57f,.50f,.35f);
        var emission=ps.emission;emission.rateOverTime=0;
        var shape=ps.shape;shape.radius=.15f;shape.angle=36;
        var renderer=obj.GetComponent<ParticleSystemRenderer>();
        var mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")??art.rubber.shader);
        mat.SetFloat("_Surface",1);mat.SetFloat("_SrcBlend",5);mat.SetFloat("_DstBlend",10);
        mat.SetFloat("_ZWrite",0);mat.renderQueue=3000;
        renderer.sharedMaterial=mat;ps.Play();ps.Emit(16);Destroy(obj,1.4f);Destroy(mat,1.5f);
    }
}

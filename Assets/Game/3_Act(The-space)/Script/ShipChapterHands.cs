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
        public Quaternion wristBind,upperBind,elbowBind;
        public Transform middleKnuckle,indexKnuckle,pinkyKnuckle,cuff;
        public float brace;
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
            a.wristBind=a.wrist.localRotation;a.upperBind=a.upper.localRotation;a.elbowBind=a.elbow.localRotation;
            a.middleKnuckle=Child(handRig.gameObject,"Finger_3_1"+side);
            a.indexKnuckle=Child(handRig.gameObject,"Finger_2_1"+side);
            a.pinkyKnuckle=Child(handRig.gameObject,"Finger_5_1"+side);
            if(i==0){
                float span=Vector3.Distance(a.upper.position,a.elbow.position)+Vector3.Distance(a.elbow.position,a.wrist.position);
                handRig.localScale*=.62f/Mathf.Max(span,.001f);
            }
            a.upperLength=Vector3.Distance(a.upper.position,a.elbow.position);
            a.lowerLength=Vector3.Distance(a.elbow.position,a.wrist.position);
            a.cuff=art.Rod(eyes.transform,"Suit wrist seal",Vector3.zero,Vector3.up*.067f,.107f,art.rubber);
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
    readonly Transform[] props=new Transform[2];
    readonly itemdata[] shown=new itemdata[2];
    bool LeftTorch=>offHand && offHand.data==catalog[Gear.Torch] && System.Array.IndexOf(bag.inv,offHand)>=0;
    void DisplayProp(int side,item it){
        var data=it?it.data:null;
        if(data==shown[side])return;
        if(props[side])Destroy(props[side].gameObject);
        props[side]=null;shown[side]=data;
        if(!data || data==catalog[Gear.Torch])return;
        foreach(var pair in catalog)if(pair.Value==data){
            var prop=MakeGear(pair.Key,Vector3.zero);prop.SetParent(eyes.transform,false);
            prop.localScale*=.72f;props[side]=prop;break;
        }
    }
    float stride, gait;
    void LateUpdate()
    {
        if(!eyes || !bag || !artReady)return;
        if(wounds==2 && !busy && !hidden)
            eyes.transform.rotation*=Quaternion.Euler(.42f*Mathf.Sin(Time.time*1.35f),0,.85f*Mathf.Sin(Time.time*.93f));
        if(!handRig || !handRig.gameObject.activeSelf || !heldTorch)return;
        if(offHand && System.Array.IndexOf(bag.inv,offHand)<0)offHand=null;
        bool crawling=!hidden && !busy && stalker.InDuct(body.position) && eyes.transform.position.y-body.position.y<1.38f;
        bool carrying=!hidden && !busy && !packOpen && !crawling;
        if(crawling){
            torch.transform.localPosition=new Vector3(.10f,-.05f,.12f);
            torch.transform.localRotation=Quaternion.identity;
        }
        bool torchInHand=(Selected(Gear.Torch)||LeftTorch) && carrying;
        int torchSide=LeftTorch?0:1;
        heldTorch.gameObject.SetActive(torchInHand);
        float time=reachLength>0?(Time.time-reachStart)/reachLength:2;
        bool dressing=useBoth && time>=0 && time<1 && !busy;
        heldRoll.gameObject.SetActive(dressing);
        float reach=time>=0 && time<1?Mathf.Sin(time*Mathf.PI):0;
        float pace=busy||hidden?0:Mathf.Min(1,Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up).magnitude/7);
        gait=Mathf.MoveTowards(gait,pace,Time.deltaTime*4);stride+=Time.deltaTime*(5+gait*7);
        var eye=eyes.transform;
        for(int i=0;i<2;i++)
        {
            var a=arms[i];float side=i==0?-1:1;
            item held=carrying?(i==0?offHand:(offHand!=bag.SelectedItem?bag.SelectedItem:null)):null;
            DisplayProp(i,held);
            a.upper.localRotation=a.upperBind;a.elbow.localRotation=a.elbowBind;
            Vector3 shoulder=eye.TransformPoint(new Vector3(side*.205f,-.235f,-.105f));
            Vector3 rest=held?new Vector3(side*.18f,-.15f,.34f):new Vector3(side*.225f,-.225f,.32f);
            float swing=Mathf.Sin(stride+i*Mathf.PI)*gait;
            rest+=held?new Vector3(0,.006f*swing,.008f*swing):
                new Vector3(.022f*swing,.045f*swing+.027f*gait,.103f*swing);
            rest.y+=.007f*Mathf.Sin(Time.time*2+i);
            Vector3 wrist=eye.TransformPoint(rest);
            var lateral=Vector3.ProjectOnPlane(eye.right,Vector3.up).normalized*side;
            var probe=eye.position+Vector3.up*(-.12f+.025f*swing)+Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized*(.28f+.07f*swing);
            RaycastHit contact=default;
            bool touches=crawling && Physics.Raycast(probe,lateral,out contact,.65f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                && Mathf.Abs(contact.normal.y)<.45f;
            a.brace=Mathf.MoveTowards(a.brace,crawling?1f:0f,Time.deltaTime*6);
            var crawlWrist=touches?contact.point+contact.normal*.07f-eye.forward*.04f:probe+lateral*.28f;
            wrist=Vector3.Lerp(wrist,crawlWrist,a.brace);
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
                var forearm=(a.wrist.position-a.elbow.position).normalized;
                bool grip=torchInHand && i==torchSide;
                if(a.indexKnuckle && a.pinkyKnuckle){
                    var thumb=Vector3.ProjectOnPlane(a.indexKnuckle.position-a.pinkyKnuckle.position,forearm);
                    var desired=Vector3.ProjectOnPlane(Vector3.Lerp(-eye.right*side+eye.up*.35f,eye.up,grip?1:a.brace),forearm);
                    float roll=Vector3.SignedAngle(thumb,desired,forearm);
                    a.elbow.rotation=Quaternion.AngleAxis(Mathf.Clamp(roll,-55,55),forearm)*a.elbow.rotation;
                }
                var aim=crawling?eye.forward+eye.up*.28f:grip?eye.forward-eye.right*side*.32f:Vector3.Lerp(eye.forward-eye.up*.17f,dir,Mathf.Max(extension,coverGrip));
                var aligned=Quaternion.FromToRotation(a.middleKnuckle.position-a.wrist.position,aim)*a.wrist.rotation;
                a.wrist.rotation=Quaternion.RotateTowards(a.wrist.rotation,aligned,grip?24:18);
            }
            var wristAxis=(a.wrist.position-a.elbow.position).normalized;
            a.cuff.SetPositionAndRotation(a.wrist.position-wristAxis*.018f,Quaternion.FromToRotation(Vector3.up,wristAxis));
            float curl=torchInHand && i==torchSide?.72f:Mathf.Clamp01(.15f+(time>.48f?extension*.31f:0)+coverGrip*.52f);
            curl=Mathf.Lerp(curl,0,a.brace);
            for(int j=0;j<a.fingers.Count;j++)
                a.fingers[j].localRotation=a.open[j]*Quaternion.Euler(0,0,side*curl*16);
            // The imported fingers are already curled. Straighten along the back of the hand
            // when unoccupied, keeping the thumb on its own anatomical axis.
            if(a.middleKnuckle && (!held || crawling)){
                var alongHand=(a.middleKnuckle.position-a.wrist.position).normalized;
                foreach(var finger in a.fingers){
                    if(finger.name.StartsWith("Finger_1_") || finger.childCount==0)continue;
                    var child=finger.GetChild(0);
                    var current=child.position-finger.position;
                    if(current.sqrMagnitude<.000001f)continue;
                    var target=Quaternion.FromToRotation(current,alongHand)*finger.rotation;
                    finger.rotation=Quaternion.RotateTowards(finger.rotation,target,crawling?50f:28f);
                }
            }
            if(props[i])props[i].SetPositionAndRotation(a.wrist.position+eye.forward*.082f+eye.up*.028f,eye.rotation*Quaternion.Euler(12,side*18,0));
            if(i==1 && dressing)heldRoll.SetPositionAndRotation(a.wrist.position+eye.forward*.05f,eye.rotation*Quaternion.Euler(0,0,time*280));
            if(i==torchSide && torchInHand)
            {
                Vector3 gripCenter=a.middleKnuckle?a.middleKnuckle.position:a.wrist.position+eye.forward*.07f;
                heldTorch.SetPositionAndRotation(gripCenter-eye.right*side*.022f+eye.up*.018f+eye.forward*.045f,eye.rotation);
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

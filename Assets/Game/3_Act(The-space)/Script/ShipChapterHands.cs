using UnityEngine;
using System.Collections.Generic;

public sealed partial class ShipChapter
{
    readonly FirstPersonArm[] arms = new FirstPersonArm[2];
    Transform handRig,heldTorch,heldRoll;
    readonly Transform[] rimSegments=new Transform[8];
    readonly Transform[] wheelGrips=new Transform[2];
    float wheelWeight,wheelApproach;
    float reachStart,reachLength,coverGrip;
    bool useBoth;
    Light ductBounce;
    Vector3 reachPoint,coverPoint;

    void BuildHands()
    {
        if(!armsModel)return;
        handRig = FirstPersonArm.Bind(armsModel, eyes.transform, arms, Finish(armAlbedo), Finish(handAlbedo), art.rubber);
        if (!handRig) return;
        ductBounce = new GameObject("Reflected torch light").AddComponent<Light>();
        ductBounce.transform.SetParent(eyes.transform,false);
        ductBounce.transform.localPosition=new Vector3(0,.068f,.08f);
        ductBounce.type=LightType.Point;
        ductBounce.range=.79f;
        ductBounce.color=new Color(.94f,.78f,.66f);
        ductBounce.shadows=LightShadows.None;
        ductBounce.enabled=false;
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
    float stride, gait, stress, breathPhase;
    void LateUpdate()
    {
        if(!eyes || !bag || !artReady)return;
        if(wounds==2 && !busy && !hidden)
            eyes.transform.rotation*=Quaternion.Euler(.42f*Mathf.Sin(Time.time*1.35f),0,.85f*Mathf.Sin(Time.time*.93f));
        if(ductBounce)ductBounce.enabled=false;
        if(!handRig || !handRig.gameObject.activeSelf || !heldTorch)return;
        if(offHand && System.Array.IndexOf(bag.inv,offHand)<0)offHand=null;
        bool crawling=!hidden && !busy && stalker.InDuct(body.position) && eyes.transform.position.y-body.position.y<1.38f;
        bool carrying=!hidden && !busy && !packOpen && !crawling;
        if(crawling){
            ductBounce.enabled=torch.enabled;
            ductBounce.intensity=torch.intensity*.012f;
            // Mount the beam above the hands while crawling. Retract before a closed grille.
            var origin = eyes.transform.position + eyes.transform.up*.055f;
            float depth = Physics.Raycast(origin,eyes.transform.forward,out var grille,.42f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ? Mathf.Max(.02f,grille.distance-.055f) : .42f;
            torch.transform.position=origin+eyes.transform.forward*depth;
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
        gait=Mathf.MoveTowards(gait,pace,Time.deltaTime*4);stride=player.StridePhase-Mathf.PI*.5f;
        var eye=eyes.transform;
        float proximity=stalker.Hunting ? Mathf.InverseLerp(15,2,Vector3.Distance(stalker.transform.position,body.position)) : 0;
        float fear=CampaignPause.Sway && carrying ? Mathf.Max(.21f*wounds,proximity*stalker.Danger) : 0;
        stress=Mathf.MoveTowards(stress,fear,Time.deltaTime*(fear>stress?1.8f:.34f));
        breathPhase+=Time.deltaTime*(2+stress*3.4f+gait*1.6f);
        for(int i=0;i<2;i++)
        {
            var a=arms[i];float side=i==0?-1:1;
            item held=carrying?(i==0?offHand:(offHand!=bag.SelectedItem?bag.SelectedItem:null)):null;
            DisplayProp(i,held);
            Vector3 shoulder=eye.TransformPoint(new Vector3(side*.205f,-.235f,-.105f));
            Vector3 rest=held?new Vector3(side*.18f,-.15f,.34f):new Vector3(side*.213f,-.235f,.352f);
            float swing=Mathf.Sin(stride+i*Mathf.PI)*gait;
            rest+=held?new Vector3(0,.006f*swing,.008f*swing):
                new Vector3(.016f*swing,.037f*swing+.022f*gait,.068f*swing);
            rest.y+=(.005f+.006f*stress)*Mathf.Sin(breathPhase+i*.23f);
            float tremor=stress*(held?.0038f:.0056f);
            float cycle=Time.time*49+i*1.73f;
            rest.x+=tremor*(Mathf.Sin(cycle)+.43f*Mathf.Sin(cycle*1.42f));
            rest.y+=tremor*Mathf.Cos(cycle*.88f);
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
            if(wheelGrips[i])
            {
                // In between strokes the palms skim above the rim instead of
                // dropping all the way back to their walking pose.
                var hover=valve.position+eye.right*side*.407f+valve.forward*.159f;
                wrist=Vector3.Lerp(wrist,hover,wheelApproach);
            }
            bool grip = held || (torchInHand && i == torchSide);
            float curl = grip ? .72f : Mathf.Clamp01(.15f + gait*.19f + swing*.055f + (time > .48f ? extension * .51f : 0) + coverGrip * .52f);
            a.Pose(eye, shoulder, wrist, side, grip, crawling, held, Mathf.Max(extension, coverGrip), curl,
                anchored:wheelGrips[i],rim:wheelGrips[i],pressure:wheelWeight);
            if(props[i])props[i].SetPositionAndRotation(a.middleKnuckle.position-eye.right*side*.029f+eye.forward*.023f,eye.rotation*Quaternion.Euler(12,side*18,0));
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

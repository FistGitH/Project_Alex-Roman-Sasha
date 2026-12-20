using UnityEngine;

// Mesh deltas are authored for the campaign scientist in its original bind pose.
public sealed class SpeakingFace : MonoBehaviour
{
    SkinnedMeshRenderer skin;
    Transform head;
    Material eyes;
    float nextBlink,blinkAge=2,nextLook;
    Vector2 aim,look,focus;
    float nextFocus;
    Camera viewer;

    void TrackGaze(bool talking){
        if(!head || Time.time<nextFocus)return;
        nextFocus=Time.time+.09f;
        focus=Vector2.zero;
        if(!viewer || !viewer.isActiveAndEnabled)viewer=Camera.main;
        if(!viewer)return;
        var delta=viewer.transform.position-head.position;
        if(delta.sqrMagnitude>(talking?36:10))return;
        Vector3 local=transform.InverseTransformDirection(delta.normalized);
        if(local.z<.52f)return;
        if(Physics.Linecast(head.position+transform.forward*.19f,viewer.transform.position,out var hit,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
            !hit.transform.IsChildOf(transform.parent) && !hit.collider.GetComponentInParent<Movement>())return;
        focus=Vector2.ClampMagnitude(new Vector2(local.x,local.y)*.86f,.49f);
    }
    void OnDestroy(){if(eyes)Destroy(eyes);}
    AudioSource voice;
    AudioClip phrase;
    float open,round,smile,alert,concern,phase;
    Vector3 emotion;
    readonly float[] samples=new float[512];

    public static SpeakingFace Fit(Animator rig,int index){
        var face=Resources.Load<Mesh>("CrewFace");
        var mesh=rig.GetComponentInChildren<SkinnedMeshRenderer>();
        if(!face || !mesh || !mesh.sharedMesh || mesh.sharedMesh.name!="Scientist Male 2" ||
            face.vertexCount!=mesh.sharedMesh.vertexCount || face.blendShapeCount<5)return null;
        mesh.sharedMesh=face;
        var driver=rig.gameObject.AddComponent<SpeakingFace>();
        driver.skin=mesh;
        if(face.blendShapeCount>=6){
            var slots=mesh.sharedMaterials;
            System.Array.Resize(ref slots,face.subMeshCount);
            driver.eyes=new Material(Resources.Load<Shader>("CrewIris"));
            driver.eyes.SetColor("_Iris",index%3==0?new Color(.25f,.31f,.32f):new Color(.32f,.21f,.134f));
            slots[slots.Length-1]=driver.eyes;
            mesh.sharedMaterials=slots;
            driver.nextBlink=Time.time+1.25f+index%6*.54f;
        }
        driver.head=rig.GetBoneTransform(HumanBodyBones.Head);
        driver.phase=index*1.94f;
        return driver;
    }

    public void End(){voice=null;phrase=null;}
    public void Begin(AudioSource source,string line){
        voice=source;phrase=source.clip;
        emotion=line switch{
            "watch" or "alarm"=>new Vector3(0,95,0),
            "easy"=>new Vector3(0,0,85),
            "desk" or "hello" or "coffee" or "tea"=>new Vector3(36,20,0),
            "ocean" or "signal" or "mission"=>new Vector3(0,0,56),
            _=>new Vector3(15,35,0)
        };
    }

    void LateUpdate(){
        if(Time.timeScale==0 || !skin)return;
        bool talking=voice && voice.isPlaying && voice.clip==phrase;
        float energy=0,brightness=0;
        if(talking && phrase.loadState==AudioDataLoadState.Loaded && phrase.GetData(samples,voice.timeSamples)){
            float sum=0,diff=0;
            for(int i=1;i<samples.Length;i++){
                float d=samples[i]-samples[i-1];
                sum+=samples[i]*samples[i];diff+=d*d;
            }
            energy=Mathf.Clamp01((Mathf.Sqrt(sum/samples.Length)-.006f)*8.5f);
            brightness=Mathf.Clamp01(diff/(sum+.0001f)*7);
        }
        float dt=Time.deltaTime;
        open=Mathf.Lerp(open,energy*(95-65*brightness),1-Mathf.Exp(-29*dt));
        round=Mathf.Lerp(round,energy*(1-brightness)*66,1-Mathf.Exp(-20*dt));
        float ease=1-Mathf.Exp(-7*dt);
        smile=Mathf.Lerp(smile,talking?emotion.x:0,ease);
        alert=Mathf.Lerp(alert,talking?emotion.y:0,ease);
        concern=Mathf.Lerp(concern,talking?emotion.z:0,ease);
        skin.SetBlendShapeWeight(0,open);
        skin.SetBlendShapeWeight(1,round);
        skin.SetBlendShapeWeight(2,smile);
        skin.SetBlendShapeWeight(3,alert);
        skin.SetBlendShapeWeight(4,concern);
        if(eyes){
            if(Time.time>=nextBlink){blinkAge=0;nextBlink=Time.time+3.1f+Mathf.Sin(Time.time+phase)*1.3f;}
            blinkAge+=dt;
            skin.SetBlendShapeWeight(5,100*Mathf.Clamp01(1-Mathf.Abs(blinkAge-.085f)/.085f));
            if(Time.time>=nextLook){
                nextLook=Time.time+1.2f+.58f*Mathf.Cos(phase+Time.time);
                aim=new Vector2(Mathf.Sin(Time.time*1.72f+phase),Mathf.Cos(Time.time+phase)*.55f)*(talking?.09f:.21f);
            }
            TrackGaze(talking);
            look=Vector2.Lerp(look,focus+aim*(focus.sqrMagnitude>.001f?.24f:1),1-Mathf.Exp(-23*dt));
            eyes.SetVector("_Look",new Vector4(look.x,look.y,0,0));
        }
        if(talking && head)head.localRotation*=Quaternion.Euler(open*.023f,0,Mathf.Sin(Time.time*3+phase)*1.8f);
    }
}

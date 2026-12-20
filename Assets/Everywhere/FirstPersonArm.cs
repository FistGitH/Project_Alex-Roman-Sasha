using UnityEngine;

// The same imported skeleton is used on foot, at the helm and on the ship.
internal sealed class FirstPersonArm
{
    public Transform upper,elbow,wrist;
    FingerPose pose;
    // Applied for one evaluation only. Never carry the previous interaction
    // into the free hand, a steering pose, or a later scene.
    public MorningArt.HandFrame gesture;
    public float gestureWeight;
    public bool breakfast;
    float hold;
    Vector3 recoil;
    // Keep an inspected prop bound to the fingers. Only free movement can be interrupted.
    Vector3 AvoidSurface(Transform eye,Vector3 target,float side,bool carrying)
    {
        float effort=actor.Fatigue;
        float breath=Mathf.Sin(Time.time*(2+effort*1.6f)+side*.09f);
        target+=eye.up*(breath*(.003f+.008f*effort)-actor.Landing*.104f);
        Vector3 delta=target-eye.position;
        Vector3 retreat=Vector3.zero;
        float margin=carrying?.22f:.135f;
        if(Physics.SphereCast(eye.position,.047f,delta.normalized,out var wall,delta.magnitude+margin,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
           !wall.transform.IsChildOf(actor.transform)){
            float overlap=Mathf.Clamp(delta.magnitude+margin-wall.distance,0,.26f);
            retreat=wall.normal*overlap-eye.up*(overlap*.22f);
        }
        recoil=Vector3.Lerp(recoil,retreat,1-Mathf.Exp(-Time.deltaTime*(retreat.sqrMagnitude>recoil.sqrMagnitude?32:10)));
        return target+recoil;
    }
    Vector3 previousWrist;
    Quaternion previousFrame;
    public float upperLength,lowerLength;
    public Quaternion wristBind,upperBind,elbowBind;
    public Transform middleKnuckle,indexKnuckle,pinkyKnuckle,cuff;
    public float brace;
    Camera viewer;
    Movement actor;
    PropHandling inspect;
    bool lookedUp;

    // Project the wrist into the safe part of the view, even on the backward swing
    // of a sprint. Do not disturb world-space contact poses (steering, vents, cover).
    Vector3 VisibleWrist(Transform eye, Vector3 target)
    {
        if (!viewer) return target;
        var local = eye.InverseTransformPoint(target);
        // Open the field of view over the belt and boots as the gaze drops.
        float down=Mathf.SmoothStep(0,1,(-eye.forward.y-.54f)/.43f);
        local.x+=Mathf.Sign(local.x)*down*.061f;
        float squat=actor ? Mathf.InverseLerp(actor.standCameraHeight,actor.crouchCameraHeight,
            eye.position.y-actor.transform.position.y) : 0;
        // Bring the forearms forward above the knees on a deep squat.
        float braceWeight=down*squat;
        local.y=Mathf.Lerp(local.y+down*.032f,.012f,braceWeight);
        local.z=Mathf.Lerp(Mathf.Max(local.z,.265f),.222f,braceWeight);
        float halfHeight = local.z * Mathf.Tan(viewer.fieldOfView * Mathf.Deg2Rad * .5f);
        float edge = halfHeight * viewer.aspect * .82f;
        local.x = Mathf.Clamp(local.x, -edge, edge);
        float lower = -.79f * halfHeight;
        float offset = local.y - lower;
        // Smooth limit to avoid a sudden stop at the edge.
        local.y = lower + .5f * (offset + Mathf.Sqrt(offset * offset + .0009f));
        return eye.TransformPoint(local);
    }

    static Transform Child(GameObject source, string name)
    {
        foreach (var bone in source.GetComponentsInChildren<Transform>(true))
            if (bone.name == name) return bone;
        return null;
    }

    public static Transform Bind(GameObject armsModel, Transform eye, FirstPersonArm[] arms,
        Material sleeve, Material hand, Material rubber)
    {
        var handRig=Object.Instantiate(armsModel,eye).transform;
        handRig.localPosition=Vector3.zero;handRig.localRotation=Quaternion.identity;
        var finishes=handRig.gameObject.AddComponent<ArmSurfaces>();
        finishes.Setup(sleeve,hand);
        var animator=handRig.GetComponent<Animator>();if(animator)animator.enabled=false;
        for(int i=0;i<2;i++){
            string side=i==0?".L":".R";
            var a=arms[i]=new FirstPersonArm { viewer=eye.GetComponent<Camera>(), actor=eye.GetComponentInParent<Movement>() };
            a.upper=Child(handRig.gameObject,"Arm_1"+side);
            a.elbow=Child(handRig.gameObject,"Arm_2"+side);
            a.wrist=Child(handRig.gameObject,"Hand_1"+side);
            if(!a.upper || !a.elbow || !a.wrist){Object.Destroy(handRig.gameObject); return null;}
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
            a.cuff = finishes.Strap(eye);
            a.cuff.GetComponent<Renderer>().enabled=false;
            a.pose = new FingerPose(a.wrist);
        }
        foreach(var skin in handRig.GetComponentsInChildren<SkinnedMeshRenderer>()){
            skin.updateWhenOffscreen=true;
            skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var mats=skin.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
            {
                // Both "Hand" and "FPS Hand" occur in imports of this rig.
                // Keep the 2K hand UV atlas separate from the forearm atlas.
                bool palm=mats[i] && mats[i].name.IndexOf("Hand",System.StringComparison.OrdinalIgnoreCase)>=0;
                mats[i]=palm ? hand : sleeve;
            }
            skin.sharedMaterials=mats;
        }
        return handRig;
    }

    public void Pose(Transform eye, Vector3 shoulder, Vector3 wristTarget, float side, bool grip,
        bool crawling, bool held, float extension, float curl, bool anchored=false,float point=0, Transform rim=null, float pressure=0, bool horizontal=false,float scoop=0)
    {
        if (!lookedUp && side<0 && !anchored) { inspect=eye.GetComponent<PropHandling>(); lookedUp=inspect; }
        var prop=!rim && inspect && !held && !crawling ? inspect.Held : null;
        if(!anchored && !crawling && !held && !breakfast)
            wristTarget=Vector3.Lerp(VisibleWrist(eye,wristTarget),wristTarget,Mathf.SmoothStep(0,1,extension));
        hold=prop ? inspect.GripWeight : Mathf.MoveTowards(hold,0,Time.deltaTime*6);
        if(prop)
        {
            Vector3 center=prop.GripCenter;
            Vector3 axis=prop.transform.up;
            if(!horizontal && Vector3.Dot(axis,eye.up)<0)axis=-axis;
            var forward=Vector3.ProjectOnPlane(Quaternion.AngleAxis((prop.Round?-10:0)+inspect.Roll,eye.up)*eye.forward,axis);
            if(forward.sqrMagnitude<.12f)forward=Vector3.ProjectOnPlane(-eye.up,axis);
            forward.Normalize();
            Vector3 wanted;
            Quaternion frame;
            if(prop.Round)
            {
                frame=Quaternion.LookRotation(forward,axis);
                var palmNormal=frame*Vector3.right;
                wanted=center-forward*.075f-palmNormal*(prop.Size.z*.5f+.018f)+axis*.009f;
            }
            else
            {
                // A book rests across the palm, pinched between thumb and fingers.
                // Choose the closest edge as it turns, keeping the wrist under the book.
                float support=prop.EdgeDistance(forward);
                frame=Quaternion.LookRotation(forward,Vector3.Cross(forward,axis));
                wanted=center-forward*(support+.063f)-axis*(prop.Size.y*.5f+.021f);
            }
            previousWrist=Vector3.ClampMagnitude(eye.InverseTransformPoint(wanted),.495f);
            previousFrame=Quaternion.Inverse(eye.rotation)*frame;
        }
        if(hold>0)
            wristTarget=Vector3.Lerp(wristTarget,eye.TransformPoint(previousWrist),hold);
        Quaternion rimFrame=Quaternion.identity;
        if(rim)
        {
            var axis=rim.up;
            if(!horizontal && Vector3.Dot(axis,eye.up)<0)axis=-axis;
            var forward=horizontal ? rim.forward : Vector3.ProjectOnPlane(eye.forward,axis).normalized;
            rimFrame=Quaternion.LookRotation(forward,axis);
            if(breakfast)
            {
                // Reach from the shoulder first. A handle pointing towards the
                // camera must not force a right angle through the wrist.
                var reachDirection=(rim.position-shoulder).normalized;
                forward=Vector3.RotateTowards(reachDirection,forward,.32f,0);
                var thumbAxis=Vector3.ProjectOnPlane(axis,forward);
                if(thumbAxis.sqrMagnitude>.0001f)rimFrame=Quaternion.LookRotation(forward,thumbAxis);
            }
            var gripPoint=rim.position-forward*.092f+rimFrame*Vector3.right*(side*(rim.lossyScale.x*.5f+.017f));
            wristTarget=Vector3.Lerp(wristTarget,gripPoint,pressure);
            if(!horizontal)shoulder+=eye.up*(.08f*pressure);
        }
        // Keep the elbow behind the hand throughout the swing.
        if(!anchored && !crawling)
        {
            shoulder-=eye.forward*.115f;
            shoulder+=eye.up*.078f;
            if(hold>0)shoulder+=eye.forward*(hold*.065f);
        }
        upper.localRotation = upperBind;
        elbow.localRotation = elbowBind;
        if(actor && actor.OnFoot && !actor.MorningBusy && !rim && !anchored && !crawling &&
           !breakfast && extension<.02f && hold<.01f && pressure<.01f)
            wristTarget=AvoidSurface(eye,wristTarget,side,held);
        else recoil=Vector3.zero;
        float shielding=actor && side<0 && !prop && !held && !grip && !anchored &&
            !breakfast && !rim && !crawling && hold<.01f ? actor.ShadeEyes*(1-Mathf.Clamp01(extension*4)) : 0;
        if(shielding>0){
            float lift=Mathf.SmoothStep(0,1,shielding);
            var guard=eye.TransformPoint(new Vector3(-.136f,.072f,.266f));
            wristTarget=Vector3.Lerp(wristTarget,guard,lift)-eye.right*(.06f*Mathf.Sin(lift*Mathf.PI));
            curl=Mathf.Lerp(curl,.105f,lift);
        }
        var dir=(wristTarget-shoulder).normalized;
        // Solve after the handle offset. Pull the shoulder back out of view
        // on close reaches instead of folding the elbow across the camera.
        if(breakfast && rim && scoop<=0){
            float span=upperLength+lowerLength;
            float reach=Vector3.Distance(wristTarget,shoulder);
            float target=Mathf.Clamp(reach,span*.935f,span*.982f);
            shoulder+=dir*((reach-target)*pressure);
        }
        float distance=Mathf.Clamp(Vector3.Distance(wristTarget,shoulder),.09f,upperLength+lowerLength-.001f);
        float along=(upperLength*upperLength-lowerLength*lowerLength+distance*distance)/(2*distance);
        var pole=Vector3.ProjectOnPlane(eye.right*(side*.63f)-eye.up,dir).normalized;
        var elbowTarget=shoulder+dir*along+pole*Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
        upper.position=shoulder;
        upper.rotation=Quaternion.FromToRotation(elbow.position-shoulder,elbowTarget-shoulder)*upper.rotation;
        elbow.rotation=Quaternion.FromToRotation(wrist.position-elbow.position,shoulder+dir*distance-elbow.position)*elbow.rotation;
        wrist.localRotation=wristBind;
        Quaternion frameTarget=eye.rotation;
        if(middleKnuckle && indexKnuckle && pinkyKnuckle)
        {
            var forearm=(wrist.position-elbow.position).normalized;
            var relaxed=Vector3.Lerp(eye.forward-eye.up*.22f-eye.right*side*.17f,dir,extension);
            var aim=crawling ? eye.forward+eye.up*.28f : grip ? eye.forward-eye.right*side*.28f :
                Vector3.RotateTowards(forearm,relaxed.normalized,Mathf.Deg2Rad*14,0);
            var across=Vector3.Lerp(-eye.right*side+eye.up*.85f,eye.up,grip?1:brace);
            frameTarget=Quaternion.LookRotation(aim,across);
            if(shielding>0)
                frameTarget=Quaternion.Slerp(frameTarget,Quaternion.LookRotation(eye.right*.81f+eye.forward*.41f+eye.up*.35f,
                    -eye.up+eye.forward*.33f),Mathf.SmoothStep(0,1,shielding));
            if(scoop>0)
            {
                var cupped=Quaternion.LookRotation(eye.forward+eye.up*.18f-eye.right*side*.17f,
                    eye.right*side+eye.up*.27f);
                frameTarget=Quaternion.Slerp(frameTarget,cupped,scoop);
            }
            if(gestureWeight>0)
            {
                float strength=gestureWeight*(1-.82f*pressure);
                frameTarget*=Quaternion.Euler(-gesture.wrist.x*13*strength,
                    gesture.wrist.y*side*6*strength,gesture.wrist.y*side*8*strength);
            }
            if(hold>0)frameTarget=Quaternion.Slerp(frameTarget,eye.rotation*previousFrame,hold);
            if(rim)frameTarget=Quaternion.Slerp(frameTarget,rimFrame,pressure);
            if(breakfast || (!anchored && !crawling && !prop && shielding<=0))
            {
                var wanted=frameTarget*Vector3.forward;
                var limited=Vector3.RotateTowards(forearm,wanted,scoop>0?.82f:breakfast?.33f:grip?.42f:.24f,0);
                frameTarget=Quaternion.FromToRotation(wanted,limited)*frameTarget;
            }
            var thumb=Vector3.ProjectOnPlane(indexKnuckle.position-pinkyKnuckle.position,forearm);
            var desired=Vector3.ProjectOnPlane(frameTarget*Vector3.up,forearm);
            float roll=Vector3.SignedAngle(thumb,desired,forearm);
            elbow.rotation=Quaternion.AngleAxis(roll,forearm)*elbow.rotation;
            var palm=Quaternion.LookRotation(middleKnuckle.position-wrist.position,indexKnuckle.position-pinkyKnuckle.position);
            wrist.rotation=frameTarget*Quaternion.Inverse(palm)*wrist.rotation;
        }
        var wristAxis=(wrist.position-elbow.position).normalized;
        // Bridge the actual skin seam, including wrist flexion during a handoff.
        var palmAxis=middleKnuckle ? (middleKnuckle.position-wrist.position).normalized : wristAxis;
        var sealAxis=Vector3.Slerp(wristAxis,palmAxis,.4f);
        cuff.SetPositionAndRotation(wrist.position-sealAxis*.003f,Quaternion.LookRotation(Vector3.ProjectOnPlane(frameTarget*Vector3.up,sealAxis),sealAxis));
        pose.Apply(wrist,frameTarget,side,grip,crawling,curl,extension,prop,
            prop ? inspect.Closing : pressure,prop ? inspect.TurnSpeed : 0,point,rim,gesture,gestureWeight);
        gestureWeight=0;
        breakfast=false;
    }
}

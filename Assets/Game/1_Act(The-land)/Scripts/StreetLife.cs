using UnityEngine;
using System.Collections.Generic;

// Animated pedestrians use a kinematic capsule so contact does not knock the rig over.
public sealed class StreetLife : MonoBehaviour
{
    readonly List<Walker> walkers=new();
    readonly List<Material> owned=new();
    readonly Dictionary<Material,Material> converted=new();
    ShipStorySet kit;
    MorningArt art;

    sealed class Garment
    {
        public SkinnedMeshRenderer skin;
        public int slot;
        public MaterialPropertyBlock block;
        public Color dry;
        public float finish, moisture;
    }
    readonly List<Garment> clothing=new();
    CampaignScene weather;
    float nextSoak;

    void WetFabric()
    {
        if(!weather || Time.time<nextSoak)return;
        nextSoak=Time.time+.36f;
        foreach(var part in clothing){
            if(!part.skin || (part.moisture==0 && weather.Rainfall==0))continue;
            var bounds=part.skin.bounds;
            var top=bounds.center+Vector3.up*(bounds.extents.y+.08f);
            float target=weather.Rainfall;
            if(target>0 && Physics.Raycast(top,Vector3.up,16,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                target=0;
            float amount=Mathf.MoveTowards(part.moisture,target,target>part.moisture?.049f:.008f);
            if(amount==part.moisture)continue;
            part.moisture=amount;
            Color tint=Color.Lerp(part.dry,part.dry*.62f,amount);
            tint.a=part.dry.a;
            part.block.SetColor("_BaseColor",tint);
            part.block.SetFloat("_Smoothness",Mathf.Lerp(part.finish,Mathf.Max(part.finish,.54f),amount));
            part.skin.SetPropertyBlock(part.block,part.slot);
        }
    }

    Material Paint(Color tint)
    {
        var m=new Material(kit.steel.shader);
        m.SetColor("_BaseColor",tint);
        m.SetFloat("_Smoothness",.21f);
        owned.Add(m);
        return m;
    }

    void Start()
    {
        if(gameObject.scene.name=="RideToWork" || gameObject.scene.name=="Pier_Scene")
            weather=GetComponent<CampaignScene>();
        hero=FindFirstObjectByType<Movement>();
        car=FindFirstObjectByType<Car>();
        art=Resources.Load<MorningArt>("MorningArt");
        if(!art)return;
        kit=new ShipStorySet(transform,Resources.Load<CampaignArt>("CampaignArt").bulkheadSteel,null);
        if(gameObject.scene.name=="Office_Scene")
        {
            Add(OfficeVisit.Reception,0);
            Add(OfficeVisit.Boss,0);
            Add(new(-40,0,-13),6);
            Add(new(-38,0,-7.8f),0);
            Add(new(-22,0,-9),3);
            Add(new(-36,0,-28.3f),6);
            Add(new(-24,0,-33),4);
            Add(new(-8.6f,0,-23.4f),0);
            Add(new(-33,0,-18.4f),6);
        }
        else if(gameObject.scene.name=="Pier_Scene")
        {
            foreach(var pos in new[]{new Vector3(-83,-.59f,25),new Vector3(-62,-.59f,43),new Vector3(-36,-.59f,18),new Vector3(-102,-.59f,40)}) Add(pos,10);
        }
        else if(gameObject.scene.name=="TheLand_Scene")Block();
        else
        {
            // Keep the pedestrian lane between the kerb furniture and the storefronts.
            Add(new Vector3(123,4.17f,76.4f),0);
            for(int i=0;i<6;i++) Add(new Vector3(69+i*29,4.378f,69.3f),27);
            foreach (var segment in new (float left, float right)[] {
                (-83,-51), (-34,14), (22,40), (69,109), (119,165), (180,234),
                (271,315), (323,369), (399,446), (459,505), (512,571),
                (604,655), (663,701), (706,731) })
            {
                Add(new(segment.left,4.378f,6.12f),segment.right-segment.left);
                Add(new(segment.left,4.378f,-12.1f),segment.right-segment.left);
                if(segment.right-segment.left>29) Add(new(segment.left,4.378f,6.95f),segment.right-segment.left);
            }
        }
    }

    void Block()
    {
        gameObject.AddComponent<CitySkyline>();
        Vector3 origin=new(14,-16.42f,33);
        var city=Instantiate(art.street,origin,Quaternion.identity,transform);
        var asphalt=Paint(new(.195f,.204f,.22f));
        var pavement=Paint(new(.47f,.46f,.443f));
        var markings=Paint(new(.86f,.83f,.73f));
        kit.Box(transform,"City ground",new(14,-16.62f,48),new(245,.36f,166),asphalt);
        foreach(var r in city.GetComponentsInChildren<MeshRenderer>())
        {
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
            {
                var old=slots[i];
                if(!old){slots[i]=pavement;continue;}
                if(old.shader && old.shader.isSupported && old.shader.name.StartsWith("Universal Render Pipeline/"))continue;
                if(!converted.TryGetValue(old,out var lit))
                {
                    lit=Paint(old.HasProperty("_Color")?old.GetColor("_Color"):Color.white);
                    if(old.HasProperty("_MainTex"))
                    {
                        lit.SetTexture("_BaseMap",old.GetTexture("_MainTex"));
                        lit.SetTextureScale("_BaseMap",old.GetTextureScale("_MainTex"));
                        lit.SetTextureOffset("_BaseMap",old.GetTextureOffset("_MainTex"));
                    }
                    converted.Add(old,lit);
                }
                slots[i]=lit;
            }
            r.sharedMaterials=slots;
        }
        for(int i=-18;i<=18;i++)
            kit.Box(transform,"Lane stripe",origin+new Vector3(i*5,0,0),new(2.42f,.014f,.128f),markings);
        kit.Box(transform,"Near pavement",origin+new Vector3(0,.077f,-10.51f),new(200,.19f,7.02f),pavement);
        kit.Box(transform,"Far pavement",origin+new Vector3(0,.077f,8.52f),new(200,.19f,3.01f),pavement);
        for(int i=0;i<3;i++)
        {
            Add(origin+new Vector3(-42+26*i,.172f,-8.22f),25);
            Add(origin+new Vector3(-34+26*i,.172f,-9.6f),24);
            Add(origin+new Vector3(-49+32*i,.209f,8.39f),30);
        }
    }


    // The Act 1 scientist is imported in a T pose. Solve each limb in the
    // character's own frame so a shorter commuter still plants shoes on the kerb.
    sealed class Walker
    {
        readonly Transform root,hips,chest,head;
        readonly Transform[] legs=new Transform[2], knees=new Transform[2], feet=new Transform[2],
            arms=new Transform[2], elbows=new Transform[2];
        readonly Quaternion[] legBind=new Quaternion[2], kneeBind=new Quaternion[2],
            shoeBind=new Quaternion[2], armBind=new Quaternion[2], elbowBind=new Quaternion[2];
        readonly Quaternion hipBind,chestBind,headBind;
        readonly Vector3 start,hipOrigin;
        readonly float speed,span,offset,scale,cycle,travel;
        const float TurnSeconds=1.46f, Ramp=.68f;
        float sidestep, sidestepRate,passSide,attentionWeight,faceOffset;

        public Walker(Animator rig,Transform parent,Vector3 start,float span,int n)
        {
            root=parent;
            this.start=start;
            this.span=span;
            var headBone=rig.GetBoneTransform(HumanBodyBones.Head);
            float measured=Mathf.Max(.5f,headBone.position.y-parent.position.y);
            scale=(1.74f+.027f*(n%4))/measured*(parent.gameObject.scene.name=="TheLand_Scene"?1.38f:1);
            speed=1.08f+((n*13)%7)*.069f;
            travel=span/speed+Ramp;
            offset=(n*12.47f+7.61f)%(2*(travel+TurnSeconds));
            cycle=1.23f+.037f*(n%4);
            Transform Bone(HumanBodyBones id)=>rig.GetBoneTransform(id);
            hips=Bone(HumanBodyBones.Hips);
            chest=Bone(HumanBodyBones.Chest);
            head=Bone(HumanBodyBones.Head);
            hipOrigin=hips.localPosition;
            hipBind=hips.localRotation;
            chestBind=chest.localRotation;
            headBind=head.localRotation;
            for(int i=0;i<2;i++)
            {
                legs[i]=Bone(i==0?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
                knees[i]=Bone(i==0?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
                feet[i]=Bone(i==0?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
                arms[i]=Bone(i==0?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
                elbows[i]=Bone(i==0?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
                var hand=Bone(i==0?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                var arm=arms[i];
                float side=i*2-1;
                // Rotate around Z rather than twisting a T-pose forearm around its own axis.
                arm.rotation=Quaternion.AngleAxis(-side*83,Vector3.forward)*arm.rotation;
                var wrist=hand.position-elbows[i].position;
                elbows[i].rotation=Quaternion.FromToRotation(wrist,new Vector3(-side*.04f,-1,.21f))*elbows[i].rotation;
                legBind[i]=legs[i].localRotation;
                kneeBind[i]=knees[i].localRotation;
                shoeBind[i]=feet[i].rotation;
                armBind[i]=arm.localRotation;
                elbowBind[i]=elbows[i].localRotation;
                foreach(Transform digit in hand)
                {
                    if(digit.name.Contains("Thumb"))continue;
                    var joint=digit;
                    for(int j=0;j<3 && joint.childCount>0;j++,joint=joint.GetChild(0))
                        joint.rotation=Quaternion.AngleAxis(-side*(j==1?23:12),Vector3.forward)*joint.rotation;
                }
            }
            root.localScale=Vector3.one*scale;
        }

        public Vector3 Position => root.position;
        public Vector3 Mouth => head.position+root.forward*.11f;
        public SpeakingFace face;
        float clockTime, panic, cooldown;
        public bool Evade(Vector3 vehicle, float speed)
        {
            float radius=Mathf.Lerp(1.65f,3.15f,Mathf.InverseLerp(4,65,speed));
            if(span<1 || cooldown>0 || speed<1 || (vehicle-root.position).sqrMagnitude>radius*radius) return false;
            float trip=travel+TurnSeconds;
            float clock=Mathf.Repeat(clockTime+offset,2*trip);
            if((clock>=trip)!=(vehicle.x>root.position.x))
                clockTime+=2*(travel-clock)+TurnSeconds;
            panic=1.6f;
            cooldown=6;
            return true;
        }

        float gaze;
        public void Step(float time,Transform viewer,bool speaking)
        {
            float trip=travel+TurnSeconds;
            cooldown=Mathf.Max(0,cooldown-Time.deltaTime);
            panic=Mathf.Max(0,panic-Time.deltaTime);
            bool engaged=speaking && panic<=0 && viewer && (viewer.position-root.position).sqrMagnitude<25;
            attentionWeight=Mathf.MoveTowards(attentionWeight,engaged?1:0,Time.deltaTime*(engaged?4:2.4f));
            float pace=panic>0?3.5f:1-attentionWeight;
            clockTime+=Time.deltaTime*pace;
            float clock=Mathf.Repeat(clockTime+offset,2*trip);
            bool back=clock>=trip;
            float t=back ? clock-trip : clock;
            float turn=Mathf.SmoothStep(0,1,(t-travel-.16f)/(TurnSeconds-.28f));
            float yaw=(back?270:90)+180*turn;
            float u=Mathf.Clamp(t,0,travel);
            float progress=u<Ramp ? .5f*u*u/Ramp :
                u>travel-Ramp ? travel-Ramp-.5f*(travel-u)*(travel-u)/Ramp : u-Ramp*.5f;
            float distance=speed*progress;
            float moving=Mathf.Clamp01(Mathf.Min(u,travel-u)/Ramp);
            var path=start+Vector3.right*(back ? span-distance : distance);
            if(root.gameObject.scene.name=="RideToWork" && start.z>5 && start.z<7 &&
                (start.x==69 || start.x==271 || start.x==399))
            {
                float x=path.x-start.x;
                const float arc=3.141593f;
                if(x<9)
                {
                    float a=Mathf.Clamp01((x-9+arc)/arc)*Mathf.PI*.5f;
                    path.x=start.x-2+2*(1-Mathf.Cos(a));
                    path.z+=2*(1-Mathf.Sin(a))+Mathf.Max(0,9-arc-x);
                    yaw+=90-a*Mathf.Rad2Deg;
                }
                else path.x-=9;
            }
            // Give the player space on the pavement and ease back into the lane
            // after passing. Keep the chosen side until the player has gone by.
            moving*=Mathf.Min(1,pace);
            var heading=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            var across=Vector3.Cross(heading,Vector3.up)*(back?-1:1);
            float clearance=0;
            if(viewer && Mathf.Abs(viewer.position.y-path.y)<3.3f)
            {
                var delta=viewer.position-path;
                float ahead=Vector3.Dot(delta,heading);
                float lateral=Vector3.Dot(delta,across);
                if(ahead>-.85f && ahead<3.6f && Mathf.Abs(lateral)<.88f)
                {
                    if(passSide==0)passSide=lateral<-.12f?1:-1;
                    float enter=Mathf.SmoothStep(0,1,(3.6f-ahead)/2.1f);
                    clearance=passSide*(passSide>0?.46f:.82f)*enter;
                }
            }
            clearance=Mathf.Lerp(clearance,sidestep,attentionWeight);
            if(panic>0)clearance=Mathf.Sign(start.z)*1.24f;
            if(clearance==0 && Mathf.Abs(sidestep)<.06f)passSide=0;
            sidestep=Mathf.SmoothDamp(sidestep,clearance,ref sidestepRate,.32f,1.22f);
            if(span==0)
            {
                moving=0;
                sidestep=0;
                yaw=viewer?Quaternion.LookRotation(Vector3.ProjectOnPlane(viewer.position-path,Vector3.up)).eulerAngles.y:180;
            }
            float desiredTurn=0;
            if(engaged && span>0){
                Vector3 toward=Vector3.ProjectOnPlane(viewer.position-path,Vector3.up);
                desiredTurn=Mathf.Clamp(Vector3.SignedAngle(heading,toward,Vector3.up),-135,135);
            }
            faceOffset=Mathf.MoveTowards(faceOffset,desiredTurn,Time.deltaTime*240);
            root.SetPositionAndRotation(path+across*sidestep,
                Quaternion.Euler(0,yaw+faceOffset+(back?1:-1)*sidestepRate*16,0));
            float phase=distance/(scale*cycle);
            float sway=Mathf.Sin(phase*Mathf.PI*2);
            float swing=Mathf.Cos(phase*Mathf.PI*2);
            float breath=Mathf.Sin((time+offset)*1.84f);
            hips.localPosition=hipOrigin+new Vector3(-.022f*sway*moving,
                -.018f-(.033f+.022f*swing*swing)*moving+.003f*breath,0);
            hips.localRotation=Quaternion.Euler(0,6*swing*moving,2*sway*moving)*hipBind;
            chest.localRotation=Quaternion.Euler(2+moving*2+.65f*breath,-11*swing*moving,2*sway*moving)*chestBind;
            float glance=13*Mathf.Sin(.84f*(time+offset))+Mathf.Sin(turn*Mathf.PI)*28;
            if(viewer)
            {
                var toPlayer=root.InverseTransformPoint(viewer.position);
                float attention=Mathf.Clamp01((5.5f-toPlayer.magnitude)/3)*Mathf.Clamp01(toPlayer.z+1);
                glance=Mathf.Lerp(glance,Mathf.Clamp(Mathf.Atan2(toPlayer.x,toPlayer.z)*Mathf.Rad2Deg,-46,46),attention);
            }
            gaze=Mathf.LerpAngle(gaze,glance,1-Mathf.Exp(-8*Time.deltaTime));
            float nod=attentionWeight*(2.1f*Mathf.Sin(time*6+offset)+1.4f*Mathf.Sin(time*9.2f));
            head.localRotation=Quaternion.Euler(-2+breath*2+nod,gaze+4*swing*moving,-2*sway*moving)*headBind;
            for(int i=0;i<2;i++)
            {
                float side=i*2-1;
                float armSwing=-side*swing*moving;
                arms[i].localRotation=armBind[i];
                elbows[i].localRotation=elbowBind[i];
                arms[i].rotation=Quaternion.AngleAxis(19*armSwing+breath*.8f,root.right)*arms[i].rotation;
                float gesture=i==1 ? attentionWeight*(33+9*Mathf.Sin(4.2f*time+offset)) : 0;
                elbows[i].rotation=Quaternion.AngleAxis(-5+armSwing*5-gesture,root.right)*elbows[i].rotation;
                PlaceFoot(i,Mathf.Repeat(phase+i*.5f,1),moving,turn);
            }
        }

        void PlaceFoot(int i,float phase,float weight,float turn)
        {
            // The stance foot travels backwards exactly as fast as the pelvis
            // advances. The other foot rolls off the toe, then lands heel first.
            float swing=Mathf.InverseLerp(.56f,1,phase);
            float flight=Mathf.Sin(Mathf.PI*swing);
            float z=cycle*(.28f-phase+Mathf.SmoothStep(0,1,swing));
            float pivot=Mathf.Max(0,Mathf.Sin((turn*2-i)*Mathf.PI));
            var target=root.TransformPoint(new Vector3((2*i-1)*.093f,
                .091f+.128f*flight*weight+.06f*pivot,-.028f+z*weight));
            var thigh=legs[i];var knee=knees[i];var ankle=feet[i];
            thigh.localRotation=legBind[i];knee.localRotation=kneeBind[i];
            float a=(thigh.position-knee.position).magnitude,b=(knee.position-ankle.position).magnitude;
            var direction=(target-thigh.position).normalized;
            float reach=Mathf.Clamp((target-thigh.position).magnitude,.1f,a+b-.0002f);
            float along=(a*a+reach*reach-b*b)/(2*reach);
            var pole=Vector3.ProjectOnPlane(root.forward,direction).normalized;
            var bend=direction*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            thigh.rotation=Quaternion.FromToRotation(knee.position-thigh.position,bend)*thigh.rotation;
            knee.rotation=Quaternion.FromToRotation(ankle.position-knee.position,target-knee.position)*knee.rotation;
            float roll=flight*(30-41*swing)*weight;
            ankle.rotation=root.rotation*Quaternion.Euler(roll,0,0)*shoeBind[i];
        }
    }

    Transform observer;
    Car car;
    Movement hero;
    float messageUntil;
    string message;
    AudioSource speech;
    AudioLowPassFilter voiceFilter;
    float nextAcousticCheck,voiceCutoff=20000;
    Walker speaker;
    public bool Speaking=>speech && speech.isPlaying;
    public void Say(string line,Vector3 position,float pitch=1,int actor=-1)
    {
        if(!speech)
        {
            speech=new GameObject("Local voice").AddComponent<AudioSource>();
            speech.transform.SetParent(transform,false);
            speech.spatialBlend=1;
            speech.dopplerLevel=0;
            voiceFilter=speech.gameObject.AddComponent<AudioLowPassFilter>();
            speech.minDistance=2;
            speech.maxDistance=14;
            speech.rolloffMode=AudioRolloffMode.Linear;
            speech.playOnAwake=false;
        }
        if(speaker!=null && speaker.face)speaker.face.End();
        speech.Stop();
        speech.transform.position=position+Vector3.up*1.6f;
        if(line=="desk")actor=0;
        if(line=="signal" || line=="ocean" || line=="mission")actor=1;
        speaker=actor>=0 && actor<walkers.Count?walkers[actor]:null;
        string variant=line is "alarm" or "watch" or "easy" or "tools" or "hello" or "drive"
            ? (actor%4 is 0 or 3?"F":"M"):"";
        speech.clip=CampaignVoice.Clip(line+variant);
        if(speech.clip)pitch=variant==""?1:.975f+.018f*(actor%4);
        else speech.clip=Resources.Load<AudioClip>("StreetAudio/"+line);
        speech.pitch=pitch;
        nextAcousticCheck=0;
        voiceFilter.cutoffFrequency=voiceCutoff=20000;
        if(speech.clip){
            speech.Play();
            if(speaker!=null && speaker.face)speaker.face.Begin(speech,line);
        }
    }
    void OnGUI()
    {
        if(CampaignPause.Open)return;
        if (Time.time<messageUntil && !string.IsNullOrEmpty(message))
            {
                var style=new GUIStyle(GUI.skin.box){fontSize=CampaignPause.CaptionSize,fontStyle=CampaignPause.Bold?FontStyle.Bold:FontStyle.Normal,wordWrap=true,alignment=TextAnchor.MiddleCenter};
                float width=Mathf.Min(Screen.width*.84f,560);
                float height=style.CalcHeight(new GUIContent(CampaignText.T(message)),width)+10;
                GUI.Box(new Rect((Screen.width-width)*.5f,Screen.height*.72f,width,height),CampaignText.T(message),style);
            }
    }
    static readonly Color[] Fabric={new(.2f,.34f,.48f),new(.47f,.3f,.21f),
        new(.23f,.32f,.22f),new(.61f,.59f,.54f),new(.33f,.21f,.31f),new(.25f,.243f,.23f)};
    public void SeatDriver(Transform cab)
    {
        var operatorModel=Instantiate(art.pedestrian,cab,false);
        var rig=operatorModel.GetComponent<Animator>();
        if(!rig || !rig.isHuman){Destroy(operatorModel);return;}
        rig.Rebind();
        rig.enabled=false;
        var hips=rig.GetBoneTransform(HumanBodyBones.Hips);
        var head=rig.GetBoneTransform(HumanBodyBones.Head);
        operatorModel.transform.localScale*=.77f/Mathf.Max(.1f,head.position.y-hips.position.y);
        operatorModel.transform.position+=cab.TransformPoint(0,1.01f,-.21f)-hips.position;
        foreach(var joint in new[]{HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg})
        {
            var thigh=rig.GetBoneTransform(joint);
            var knee=rig.GetBoneTransform(joint==HumanBodyBones.LeftUpperLeg?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
            thigh.Rotate(cab.right,-86,Space.World);
            knee.Rotate(cab.right,79,Space.World);
        }
        foreach(bool left in new[]{true,false})
        {
            var arm=rig.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var elbow=rig.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            arm.rotation=Quaternion.FromToRotation(elbow.position-arm.position,cab.forward-cab.up)*arm.rotation;
            elbow.Rotate(cab.right,-38,Space.World);
        }
    }

    void Add(Vector3 start,float span)
    {
        int n=walkers.Count;
        var pivot=kit.Group("Commuter "+n,start);
        var model=Instantiate(art.pedestrian,pivot,false);
        var animator=model.GetComponent<Animator>();
        if(!animator || !animator.isHuman){Destroy(pivot.gameObject);return;}
        animator.Rebind();
        animator.enabled=false;
        foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            r.updateWhenOffscreen=false;
            var slots=r.sharedMaterials;
            for(int j=0;j<slots.Length;j++)
            {
                var m=slots[j];
                if(!m || !m.HasProperty("_BaseColor"))continue;
                Color tint;
                if(m.name.Contains("Top"))tint=Fabric[n%Fabric.Length];
                else if(m.name.Contains("Bottom"))tint=Color.Lerp(Color.gray,Fabric[(n+3)%Fabric.Length],.65f);
                else if(m.name.Contains("Hair"))tint=n%3==0 ? Color.gray : Color.white;
                else continue;
                var block=new MaterialPropertyBlock();
                block.SetColor("_BaseColor",m.GetColor("_BaseColor")*tint);
                r.SetPropertyBlock(block,j);
                if(weather && !m.name.Contains("Hair") && m.HasProperty("_Smoothness"))
                    clothing.Add(new Garment {skin=r,slot=j,block=block,dry=m.GetColor("_BaseColor")*tint,finish=m.GetFloat("_Smoothness")});
            }
        }
        var walker=new Walker(animator,pivot,start,span,n);
        var hit=pivot.gameObject.AddComponent<CapsuleCollider>();
        hit.height=(gameObject.scene.name=="TheLand_Scene"?2.65f:1.93f)/pivot.localScale.x;
        hit.radius=.32f/pivot.localScale.x;
        hit.center=Vector3.up*hit.height*.5f;
        var body=pivot.gameObject.AddComponent<Rigidbody>();
        body.isKinematic=true;
        body.useGravity=false;
        walker.face=SpeakingFace.Fit(animator,n);
        walkers.Add(walker);
        walker.Step(Time.time,observer,false);
    }
    void Update()
    {
        if(Time.timeScale<=0)return;
        WetFabric();
        if(!observer || !observer.gameObject.activeInHierarchy)
        {
            var cam=Camera.main;
            observer=cam ? cam.transform : null;
        }
        if(Speaking && speaker!=null)speech.transform.position=speaker.Mouth;
        if(observer && speech && speech.isPlaying){
            if(Time.time>=nextAcousticCheck){
                nextAcousticCheck=Time.time+.12f;
                Vector3 ray=speech.transform.position-observer.position;
                voiceCutoff=ray.magnitude>1.3f && Physics.Raycast(observer.position+ray.normalized*.45f,
                    ray.normalized,ray.magnitude-1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?1600:20000;
            }
            voiceFilter.cutoffFrequency=Mathf.Lerp(voiceFilter.cutoffFrequency,voiceCutoff,1-Mathf.Exp(-14*Time.deltaTime));
        }
        float closest=2.65f;
        int near=-1;
        for(int i=0;i<walkers.Count;i++)
        {
            var w=walkers[i];
            w.Step(Time.time,observer,w==speaker && Speaking);
            if(car && car.HasDriver && w.Evade(car.FrontBumper,car.SpeedKmh))
            {
                if(Time.time>=messageUntil)Say(i%2==0?"watch":"alarm",w.Position,i%2==0?.86f:1.04f,i);
                message=i%2==0?"Hey! Watch the pavement!":"What are you doing?!";
                messageUntil=Time.time+2;
            }
            if(!hero || !hero.OnFoot || gameObject.scene.name=="Office_Scene" || w.Position.z>75)continue;
            float d=Vector3.Distance(hero.transform.position,w.Position);
            if(d<closest){near=i;closest=d;}
        }
        if(near>=0 && Time.time>=messageUntil)
        {
            bool pier=gameObject.scene.name=="Pier_Scene";
            bool bump=closest<1.1f && hero.GetComponent<Rigidbody>().linearVelocity.magnitude>3;
            bool talk=UnityEngine.InputSystem.Keyboard.current?.fKey.wasPressedThisFrame==true ||
                UnityEngine.InputSystem.Gamepad.current?.buttonWest.wasPressedThisFrame==true;
            if(bump||talk)Say(bump?"easy":pier?"tools":near%2==0?"hello":"drive",walkers[near].Position,.84f+.055f*(near%5),near);
            message=bump?"Hey, easy!":talk?(pier?"Check the cargo crates. The sub needs three parts.":near%2==0?"Morning. Heading down to the docks?":"Mind the lights. Patrols are out early."):"[F] Talk";
            messageUntil=Time.time+(talk||bump?Mathf.Max(2.8f,Speaking?speech.clip.length/speech.pitch:0):.001f);
        }
    }
    void OnDestroy()
    {
        kit?.Dispose();
        foreach(var m in owned)if(m)Destroy(m);
    }
}
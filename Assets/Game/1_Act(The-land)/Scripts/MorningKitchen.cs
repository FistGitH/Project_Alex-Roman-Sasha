using UnityEngine;

public sealed partial class MorningRoutine
{
    Transform fridgeDoor,handle,drawer,tray,pan,meal,plate,keys,fork,bite,heat;
    readonly Transform[] eggs=new Transform[2],fried=new Transform[2];
    readonly Vector3 shelf=new(9.335f,2.025f,2.92f), cabinet=new(9.51f,1.61f,10.184f),
        burner=new(9.18f,1.885f,8.48f), place=new(13.23f,1.853f,9.24f), keySpot=new(13.31f,1.88f,8.74f);
    Material steel,white,food,china;
    AudioSource fry;

    Material Finish(string label,Color c,float gloss,Texture texture=null)
    {
        var m=new Material(kit.steel.shader){name=label};
        m.SetColor("_BaseColor",c);
        m.SetFloat("_Smoothness",gloss);
        if(texture)m.SetTexture("_BaseMap",texture);
        owned.Add(m);
        return m;
    }

    void Model(GameObject prefab,Transform parent,Vector3 foot,float size,Material finish)
    {
        var model=Instantiate(prefab,parent,false);
        foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
        var parts=model.GetComponentsInChildren<Renderer>();
        if(parts.Length==0)return;
        var b=parts[0].bounds;
        foreach(var r in parts)
        {
            b.Encapsulate(r.bounds);
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++)mats[i]=finish;
            r.sharedMaterials=mats;
        }
        var tr=model.transform;
        var bottom=tr.InverseTransformPoint(new(b.center.x,b.min.y,b.center.z));
        tr.localScale*=size/Mathf.Max(.001f,b.size.x,b.size.y,b.size.z);
        tr.position+=parent.TransformPoint(foot)-tr.TransformPoint(bottom);
    }

    void BuildKitchen()
    {
        steel=Finish("Brushed aluminium",new Color(.57f,.607f,.63f),.49f);
        steel.SetFloat("_Metallic",.58f);
        food=Finish("Pantry",Color.white,.33f,art.foodMap);
        china=Finish("Glazed porcelain",Color.white,.56f,art.ceramic);
        china.SetTexture("_BumpMap",art.normal);
        china.EnableKeyword("_NORMALMAP");
        white=Finish("Albumen",new Color(.98f,.95f,.84f),.48f);
        BuildFridge();
        BuildDrawer();
        var taskLight=kit.Group("Counter light",new(9.68f,3.04f,8.82f)).gameObject.AddComponent<Light>();
        taskLight.color=new Color(1,.857f,.705f);
        taskLight.intensity=1.38f; taskLight.range=3.3f;
        var yolk=Finish("Yolk",new Color(1,.58f,.045f),.52f);
        meal=kit.Group("Sunny side up",Vector3.zero);
        for(int i=0;i<2;i++)
        {
            var portion=fried[i]=kit.Group("Fried egg",new(0,0,(2*i-1)*.085f),meal);
            kit.Oval(portion,"White",Vector3.zero,new(.247f,.018f,.172f),white);
            kit.Oval(portion,"White",new(.058f,0,.019f),new(.156f,.016f,.141f),white);
            kit.Oval(portion,"Yolk",new(-.013f,.012f,0),new(.093f,.055f,.092f),yolk);
        }
        plate=kit.Group("Breakfast setting",place);
        Model(art.plate,plate,Vector3.zero,.49f,china);
        Model(art.food[5],transform,place+new Vector3(-.34f,0,.15f),.24f,food);
        fork=kit.Group("Fork",Vector3.zero);
        kit.Rod(fork,"Handle",new(.14f,0,0),new(-.12f,0,0),.014f,steel);
        kit.Box(fork,"Shoulder",new(-.12f,0,0),new(.03f,.008f,.041f),steel);
        for(int j=0;j<4;j++)kit.Box(fork,"Tine",new(-.16f,0,(j-1.5f)*.012f),new(.055f,.006f,.005f),steel);
        bite=kit.Oval(fork,"Mouthful",new(-.15f,-.005f,0),new(.081f,.036f,.059f),white);
        keys=kit.Group("Car keys",keySpot);
        kit.Box(keys,"Remote",Vector3.zero,new(.135f,.039f,.074f),kit.rubber);
        kit.Box(keys,"Unlock",new(.022f,.021f,0),new(.04f,.007f,.041f),steel);
        kit.Box(keys,"Lock",new(-.025f,.021f,0),new(.04f,.007f,.041f),kit.steel);
        kit.Box(keys,"Key",new(-.107f,0,0),new(.123f,.011f,.027f),steel);
        for(int j=0;j<4;j++)kit.Box(keys,"Cut",new(-.1f-j*.017f,0,.015f),new(.009f,.01f,.009f),steel);
        Vector3 Ring(int j)=>new(.093f+.04f*Mathf.Cos(j*Mathf.PI/12),0,.04f*Mathf.Sin(j*Mathf.PI/12));
        for(int j=0;j<24;j++)kit.Rod(keys,"Ring",Ring(j),Ring(j+1),.005f,steel);
        heat=kit.Group("Hot ring",burner-Vector3.up*.015f);
        kit.Rod(heat,"Coil",Vector3.down*.007f,Vector3.zero,.405f,kit.red);
        fry=heat.gameObject.AddComponent<AudioSource>();
        var clip=AudioClip.Create("Frying",44100,1,44100,false);
        var samples=new float[44100];
        var random=new System.Random(96);
        float energy=0;
        for(int k=0;k<samples.Length;k++)
        {
            if(random.Next(560)==0)energy=.6f;
            samples[k]=((float)random.NextDouble()-.5f)*(.083f+energy);
            energy*=.955f;
        }
        clip.SetData(samples,0);owned.Add(clip);fry.clip=clip;fry.loop=true;fry.volume=.21f;
    }

    void BuildFridge()
    {
        var original=GameObject.Find("InteractableThings/Fridge/VCBF36L Bo (1)");
        if(original && original.TryGetComponent<MeshRenderer>(out var shell))shell.enabled=false;
        var fridge=kit.Group("Cold storage",new(8.26f,.044f,1.96f));
        kit.Box(fridge,"Liner",new(.07f,1.75f,.882f),new(.14f,3.5f,1.764f),kit.ivory);
        kit.Box(fridge,"Freezer",new(.73f,.515f,.882f),new(1.46f,1.03f,1.764f),steel);
        kit.Box(fridge,"Freezer grip",new(1.51f,.864f,.88f),new(.08f,.062f,1.18f),kit.steel);
        foreach(float z in new[]{.042f,1.722f})
            kit.Box(fridge,"Insulation",new(.674f,2.262f,z),new(1.348f,2.476f,.084f),steel);
        kit.Box(fridge,"Top",new(.674f,3.45f,.882f),new(1.348f,.1f,1.764f),steel);
        for(int i=0;i<4;i++)
            kit.Box(fridge,"Shelf",new(.67f,1.063f+.45f*i,.88f),new(1.32f,.036f,1.594f),kit.ivory);
        Model(art.food[2],fridge,new(.83f,1.081f,.65f),.67f,food);
        Model(art.food[4],fridge,new(.92f,1.531f,1),.51f,food);
        Model(art.food[1],fridge,new(.86f,2.431f,.71f),.47f,food);
        fridgeDoor=kit.Group("Hinge",new(1.36f,1.053f,0),fridge);
        kit.Box(fridgeDoor,"Seal",new(0,1.22f,.882f),new(.026f,2.44f,1.764f),kit.rubber);
        kit.Box(fridgeDoor,"Door",new(.065f,1.22f,.882f),new(.108f,2.44f,1.764f),steel);
        for(int i=0;i<2;i++)kit.Box(fridgeDoor,"Bracket",new(.167f,.63f+i*.79f,1.56f),new(.109f,.05f,.05f),kit.steel);
        handle=kit.Rod(fridgeDoor,"Handle",new(.217f,.58f,1.56f),new(.217f,1.47f,1.56f),.054f,kit.steel);
        tray=kit.Group("Egg carton",shelf);
        var carton=Finish("Pressed fibre",new Color(.48f,.44f,.327f),.15f);
        kit.Box(tray,"Carton",new(0,.026f,0),new(.187f,.049f,.345f),carton);
        for(int i=0;i<2;i++)
        {
            kit.Rod(tray,"Nest",new(0,.028f,(2*i-1)*.078f),new(0,.076f,(2*i-1)*.078f),.15f,carton);
            eggs[i]=kit.Oval(tray,"Egg",new(0,.119f,(2*i-1)*.078f),new(.064f,.086f,.064f),white);
        }
        var lamp=kit.Group("Cold light",new(1.09f,2.82f,.9f),fridge).gameObject.AddComponent<Light>();
        lamp.range=2.15f;lamp.intensity=1.4f;lamp.color=new(.78f,.91f,1);
        lamp.shadows=LightShadows.None;
        fridgeLight=lamp;
    }
    Light fridgeLight;

    void BuildDrawer()
    {
        var front=GameObject.Find("Building/Apartement/1A Model/Bar Pull 4");
        if(front && front.TryGetComponent<MeshRenderer>(out var pull))pull.enabled=false;
        drawer=kit.Group("Sliding utensil shelf",cabinet);
        kit.Box(drawer,"Fascia",Vector3.zero,new(.051f,.285f,1.38f),kit.steel);
        kit.Rod(drawer,"Pull",new(.079f,.008f,-.233f),new(.079f,.008f,.233f),.038f,steel);
        foreach(float s in new[]{-1f,1f})
        {
            kit.Box(drawer,"Mount",new(.049f,0,s*.196f),new(.074f,.036f,.038f),steel);
            kit.Box(drawer,"Slide",new(-.495f,0,s*.63f),new(.99f,.223f,.03f),steel);
        }
        kit.Box(drawer,"Shelf",new(-.495f,-.109f,0),new(.99f,.047f,1.26f),kit.rubber);
        pan=kit.Group("Frying pan",Vector3.zero);
        kit.Rod(pan,"Base",Vector3.zero,Vector3.up*.041f,.437f,kit.rubber);
        Vector3 Rim(int i)=>new(.218f*Mathf.Cos(i*Mathf.PI/24),.068f,.218f*Mathf.Sin(i*Mathf.PI/24));
        for(int i=0;i<48;i++)
        {
            var a=Rim(i);var b=Rim(i+1);
            var edge=kit.Box(pan,"Skirt",(a+b)*.5f,new(.031f,.094f,.016f),kit.rubber);
            edge.rotation=Quaternion.LookRotation((a+b).normalized,Vector3.up);
            kit.Rod(pan,"Lip",a+Vector3.up*.045f,b+Vector3.up*.045f,.012f,steel);
        }
        kit.Rod(pan,"Shank",new(.2f,.068f,0),new(.35f,.111f,0),.037f,steel);
        kit.Rod(pan,"Grip",new(.312f,.099f,0),new(.599f,.15f,0),.063f,kit.rubber);
    }

    Vector3 CartonOnCounter=>new(9.17f,1.858f,7.91f);
    Vector3 DrawerPan=>drawer.position+new Vector3(-.36f,-.084f,-.15f);
    Vector3 AtPlate=>place+Vector3.up*.031f;
    Vector3 carrySway;
    float stride;
    void CarryMotion()
    {
        float speed=Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up).magnitude;
        float pace=Carrying && !Busy ? Mathf.Clamp01(speed/actor.walkSpeed) : 0;
        stride+=speed*2.6f*Time.deltaTime;
        var step=new Vector3(.017f*Mathf.Sin(stride),-.013f*Mathf.Cos(2*stride),
            .012f*Mathf.Cos(stride))*pace;
        carrySway=Vector3.Lerp(carrySway,step,1-Mathf.Exp(-11*Time.deltaTime));
    }
    Vector3 HeldTray=>eye.TransformPoint(new Vector3(.198f,-.243f,.479f)+carrySway);
    Vector3 HeldPan=>eye.TransformPoint(new Vector3(-.035f,-.205f,.74f)+carrySway);
    Vector3 HeldPlate=>eye.TransformPoint(new Vector3(0,-.214f,.59f)+carrySway*.58f);
    Quaternion Level=>eye.rotation*Quaternion.Euler(-14+carrySway.z*61,0,carrySway.x*72);
    Quaternion PanAngle=>Level*Quaternion.Euler(0,54,0);
    Quaternion TrayAngle=>Level*Quaternion.Euler(0,90,0);

    void Carry()
    {
        pressure[0]=pressure[1]=amount[0]=amount[1]=0;
        if(index==3)
        {
            tray.SetPositionAndRotation(HeldTray,TrayAngle);
            Palm(1,tray.TransformPoint(new(-.055f,.025f,.124f)),1,.53f);
        }
        else if(index==4)
        {
            pan.SetPositionAndRotation(HeldPan,PanAngle);
            GripPan(1);
        }
        else if(index==5)Serve(1);
    }

    void Grasp(int hand,Vector3 centre,Vector3 axis,Vector3 approach,float width,float contact)
    {
        var direction=Vector3.ProjectOnPlane(approach,axis);
        if(direction.sqrMagnitude<.00001f)return;
        var rotation=Quaternion.LookRotation(direction,axis);
        grips[hand].SetPositionAndRotation(centre,rotation);
        grips[hand].localScale=Vector3.one*width;
        pressure[hand]=Mathf.Clamp01(contact);
    }

    void GripPan(float weight)
    {
        var centre=pan.TransformPoint(new(.444f,.124f,0));
        Palm(1,centre,weight,.68f);
        var axis=pan.TransformDirection(new Vector3(1,.18f,0).normalized);
        Grasp(1,centre,-axis,-pan.up-pan.forward*.57f,.063f,weight);
    }
    void Serve(float weight)
    {
        plate.SetPositionAndRotation(Vector3.Lerp(place,HeldPlate,weight),
            Quaternion.Slerp(Quaternion.identity,Level,weight));
        meal.SetPositionAndRotation(plate.position+plate.up*.031f,plate.rotation);
        for(int i=0;i<2;i++)
            Palm(i,plate.position+plate.rotation*Vector3.right*((i*2-1)*.202f),weight,.35f);
    }
    Vector3 ForkSpot=>place+new Vector3(-.045f,.017f,.298f);
    void ResetKitchen(int step)
    {
        fridgeDoor.localRotation=Quaternion.identity;
        fridgeLight.enabled=false;
        drawer.position=cabinet;
        plate.SetPositionAndRotation(step<=4 ? burner+new Vector3(0,.001f,-1.146f) : place,Quaternion.identity);
        tray.SetPositionAndRotation(step>=3 ? CartonOnCounter : shelf,Quaternion.identity);
        tray.gameObject.SetActive(step<=4);
        pan.position=step>=4 ? burner : DrawerPan;
        pan.rotation=Quaternion.Euler(0,step>=4?-24:-73,0);
        meal.SetPositionAndRotation(AtPlate,Quaternion.identity);
        meal.gameObject.SetActive(step==5);
        fork.position=ForkSpot;
        fork.rotation=Quaternion.identity;
        bite.gameObject.SetActive(false);
        keys.SetPositionAndRotation(keySpot,Quaternion.identity);
        keys.gameObject.SetActive(step<7);
        heat.gameObject.SetActive(false);
        for(int i=0;i<2;i++)
        {
            pressure[i]=0;
            eggs[i].gameObject.SetActive(true);
            eggs[i].localRotation=Quaternion.identity;
            eggs[i].localPosition=new(0,.119f,(2*i-1)*.078f);
            fried[i].localScale=Vector3.one;
        }
    }

    void Kitchen(float t,float w)
    {
        switch(Current)
        {
            case "Fridge":
                float open=Window(t,.18f,.41f,.71f,.89f);
                fridgeDoor.localRotation=Quaternion.Euler(0,97*open,0);
                fridgeLight.enabled=open>.06f;
                float reach=Window(t,.33f,.49f,.65f,.78f);
                Vector3 p=Vector3.Lerp(new(10.49f,2.52f,3.54f),new(10.01f,2.42f,2.94f),reach);
                Look(p,Vector3.Lerp(handle.position,shelf,open),w);
                float carry=S(.48f,.73f,t);
                tray.position=Vector3.Lerp(shelf,new(10.26f,2.05f,3.53f),carry)
                    +Vector3.up*(.14f*Mathf.Sin(carry*Mathf.PI)-.58f*S(.76f,.93f,t));
                // Let go as the hinge travels outside arm's reach, then catch
                // the near edge on the return instead of pulling through the door.
                float doorGrip=Window(t,.06f,.175f,.236f,.328f)+Window(t,.771f,.847f,.888f,.97f);
                Palm(0,handle.position,doorGrip,.68f);
                Grasp(0,handle.position,handle.up,handle.position-eye.position,.054f,doorGrip);
                float stow=S(.59f,.79f,t);
                tray.SetPositionAndRotation(Vector3.Lerp(tray.position,HeldTray,stow),
                    Quaternion.Slerp(Quaternion.identity,TrayAngle,stow));
                Palm(1,tray.TransformPoint(Vector3.Lerp(new(.075f,.036f,.056f),new(-.055f,.025f,.124f),stow)),S(.34f,.48f,t),.53f);
                break;
            case "Pan":
                float pull=Window(t,.17f,.41f,.73f,.895f);
                drawer.position=cabinet+Vector3.right*(.81f*pull);
                float lift=S(.48f,.68f,t),turn=S(.61f,.84f,t);
                Look(new(10.25f+.49f*pull,2.31f,10.22f-.56f*turn),Vector3.Lerp(drawer.position,pan.position,lift),w);
                pan.position=Vector3.Lerp(DrawerPan,new(10.31f,2.066f,10.05f),lift)+
                    new Vector3(-.52f,-.12f,-1.03f)*turn;
                pan.rotation=Quaternion.Euler(0,Mathf.Lerp(-73,-24,lift),0);
                Vector3 bar=drawer.position+new Vector3(.079f,.008f,-.14f);
                float pulling=Window(t,.07f,.17f,.77f,.935f);
                Palm(0,bar,pulling,.66f);
                Grasp(0,bar,Vector3.back,Vector3.left+Vector3.down*.68f,.038f,pulling);
                float take=S(.63f,.88f,t);
                pan.SetPositionAndRotation(Vector3.Lerp(pan.position,HeldPan,take),
                    Quaternion.Slerp(pan.rotation,PanAngle,take));
                GripPan(S(.32f,.48f,t));
                float park=S(0,.27f,t);
                tray.SetPositionAndRotation(Vector3.Lerp(HeldTray,CartonOnCounter,park),
                    Quaternion.Slerp(TrayAngle,Quaternion.identity,park));
                if(park<1)Palm(1,tray.position,1-park,.53f);
                break;
            case "Cook": Cook(t,w);break;
            case "Eat": Eat(t,w);break;
            case "Keys":
                Look(new(13.85f,2.35f,8.75f),keySpot,w);
                keys.position=Vector3.Lerp(keySpot,eye.TransformPoint(new(.105f,-.076f,.356f)),S(.38f,.71f,t))
                    -eye.up*(.36f*S(.73f,1,t));
                float latch=S(.29f,.45f,t);
                keys.rotation=Quaternion.Euler(0,9*latch,22*latch);
                Palm(1,keys.position,Window(t,.04f,.36f,.91f,1),.18f+.53f*latch);
                Grasp(1,keys.position,-keys.right,Vector3.down,.053f,latch*(1-S(.91f,1,t)));
                break;
        }
    }

    void Cook(float t,float w)
    {
        float motion=art.cook.Evaluate(t), flip=Window(t,.65f,.76f,.78f,.87f);
        Vector3 aim=burner+Vector3.up*.093f;
        Look(new(9.69f,2.515f+.04f*motion,8.39f+.17f*flip),aim,w);
        heat.gameObject.SetActive(t>.15f && t<.821f);
        tray.gameObject.SetActive(true);
        meal.gameObject.SetActive(true);
        pan.position=burner+new Vector3(.092f,.105f,.026f)*flip;
        pan.rotation=Quaternion.Euler(0,-24+3*motion,9*flip);
        meal.position=pan.position+Vector3.up*(.054f+.092f*Mathf.Sin(flip*Mathf.PI));
        for(int i=0;i<2;i++)
        {
            float u=Mathf.Clamp01((t-.085f-.252f*i)/.254f);
            var egg=eggs[i];
            Vector3 from=CartonOnCounter+new Vector3(0,.119f,(2*i-1)*.078f);
            var crack=burner+new Vector3(.04f,.294f,(2*i-1)*.081f);
            egg.position=Vector3.Lerp(from,crack,S(.2f,.64f,u))+Vector3.up*(.074f*Mathf.Sin(u*Mathf.PI));
            egg.gameObject.SetActive(u<.71f);
            if(u>0 && u<1)
            {
                float grasp=Window(u,0,.2f,.74f,1);
                egg.rotation=Quaternion.AngleAxis(-32*S(.42f,.69f,u),Vector3.forward);
                Palm(0,egg.position,grasp,.69f);
                Grasp(0,egg.position,Vector3.up,Vector3.left,.061f,grasp);
            }
            float run=S(.67f,.98f,u);
            fried[i].localScale=new(run,Mathf.Sqrt(run),run);
            fried[i].localPosition=new(0,(1-run)*.211f,(2*i-1)*.085f);
        }
        float set=S(0,.164f,t);
        pan.SetPositionAndRotation(Vector3.Lerp(HeldPan,pan.position,set),
            Quaternion.Slerp(PanAngle,pan.rotation,set));
        GripPan(1-S(.79f,.89f,t));
        // Slide the eggs onto a plate, then carry it to the dining stool.
        var serving=burner+new Vector3(0,.135f,-.506f);
        tray.position=CartonOnCounter+new Vector3(-.52f,0,-.12f)*S(.57f,.74f,t);
        float serve=S(.799f,.91f,t),bring=S(.9f,1,t);
        if(t>.745f)
        {
            plate.SetPositionAndRotation(Vector3.Lerp(serving-Vector3.up*(.134f*(1-S(.745f,.83f,t))),
                HeldPlate,bring),Quaternion.Slerp(Quaternion.identity,Level,bring));
            pan.rotation*=Quaternion.Euler(22*Window(t,.795f,.854f,.893f,.978f),0,0);
            meal.position=Vector3.Lerp(meal.position,plate.position+plate.up*.031f,serve)
                +Vector3.up*(.117f*Mathf.Sin(serve*Mathf.PI));
            meal.rotation=plate.rotation;
            Palm(0,plate.position+new Vector3(.09f,0,-.153f),S(.72f,.814f,t),.31f);
            if(bring>0)Palm(1,plate.position+plate.right*.202f,bring,.35f);
        }
        else plate.position=Vector3.Lerp(serving-Vector3.up*.134f+Vector3.back*.64f,serving-Vector3.up*.134f,S(.59f,.745f,t));
    }

    void Eat(float t,float w)
    {
        float sit=Window(t,0,.23f,.78f,1);
        avatar.Seated=sit;
        Vector3 view=new(13.86f+.22f*(1-sit),2.34f+.59f*(1-sit),9.24f);
        Look(view,AtPlate,sit);
        float bites=Mathf.Clamp((t-.22f)*3.62f,0,2);
        int j=Mathf.Min(1,(int)bites);
        float u=bites-j;
        float raise=Window(u,.22f,.58f,.65f,.96f);
        float grasp=Window(t,.135f,.239f,.737f,.84f);
        var stab=AtPlate+new Vector3(.154f,.038f+.032f*art.eat.Evaluate(t),(j*2-1)*.085f);
        var mouth=eye.TransformPoint(new Vector3(.026f,-.118f,.15f))+Vector3.right*.13f;
        fork.position=Vector3.Lerp(ForkSpot,Vector3.Lerp(stab,mouth,raise),grasp);
        fork.rotation=Quaternion.Euler(0,-8*raise,grasp*(21-14*raise));
        bite.gameObject.SetActive(u>.22f && u<.61f);
        for(int i=0;i<2;i++)fried[i].localScale=Vector3.one*(1-S(.23f,.54f,bites-i));
        var forkHandle=fork.position+fork.right*.063f;
        Palm(1,forkHandle,grasp,.62f);
        Grasp(1,forkHandle,-fork.right,Vector3.down+Vector3.back*.64f,.018f,grasp*.76f);
        Palm(0,place+new Vector3(.166f,.054f,-.24f),sit,.18f);
        if(t<.183f)Serve(1-S(.03f,.183f,t));
        else {plate.SetPositionAndRotation(place,Quaternion.identity);meal.SetPositionAndRotation(AtPlate,Quaternion.identity);}
    }
}
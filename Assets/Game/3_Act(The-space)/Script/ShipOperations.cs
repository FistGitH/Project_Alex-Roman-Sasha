using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed partial class ShipChapter
{
    enum Fault { None, Meteors, Coolant, Radio, Isolation, Bus, Leak }
    enum ConsoleMode { Deck, Radar, Cameras, Tune, EVA, Pulse }
    Fault fault;
    ConsoleMode console;
    public bool WearingHelmet=>console==ConsoleMode.EVA;
    readonly List<Fault> incidents=new List<Fault>();
    readonly Dictionary<Fault,Transform> workstations=new Dictionary<Fault,Transform>();
    readonly List<Transform> videoViews=new List<Transform>();
    Transform securityDesk,airlockDesk,outerPipe;
    Camera surveillance;
    RenderTexture feed;
    float nextVideo,watchTime=300,oxygen=110,suitAir,repair,radarTime,radioDial;
    int channel,sequence,passes;
    Vector2 craft;
    readonly List<Vector2> rocks=new List<Vector2>();
    float nextRock,pulseTime,pulseDuration,pulseWait;
    float rightDelay,rightDuration;
    bool caughtLeft,caughtRight;
    Texture2D heartGlyph;
    Vector3 consoleReturn,consoleEye;
    Quaternion consoleLook;
    readonly Vector3 tether=new Vector3(-148.8f,1.45f,-45.5f);
    bool previousGravity,previousContacts,consoleBag;
    float impactTime=-10f;
    string alert,incidentBearing;
    Transform Station(string title,Vector3 foot)
    {
        Vector3 center=new Vector3(Mathf.Round((foot.x-16)/32)*32+16,0,Mathf.Round(foot.z/36)*36);
        if(title.StartsWith("Flight"))center=new Vector3(-84.69f,0,0);
        if(title.StartsWith("Coolant"))center=new Vector3(88,0,0);
        if(title.StartsWith("Long range"))center=new Vector3(-48,0,65.18f);
        if(title.StartsWith("Contamination"))center=new Vector3(-16,0,-66.64f);
        RoomSlot(center,foot,new Vector3(1.12f,1.58f,.64f),out var bay);
        var t=art.Panel(bay);t.name=title;
        var toward=Vector3.ProjectOnPlane(center-bay,Vector3.up);if(toward.sqrMagnitude>.01f)t.forward=toward.normalized;
        art.Box(t,"Keypad",new Vector3(0,1.35f,.295f),new Vector3(.65f,.28f,.024f),art.green);
        return t;
    }
    void InitOperations()
    {
        heartGlyph=new Texture2D(48,48,TextureFormat.RGBA32,false);
        var heartPixels=new Color[48*48];
        for(int y=0;y<48;y++)for(int x=0;x<48;x++){
            float u=(x-23.5f)/19f,v=(y-22)/19f,q=u*u+v*v-1;
            heartPixels[y*48+x]=new Color(1,1,1,q*q*q-u*u*v*v*v<=0?1:0);
        }
        heartGlyph.SetPixels(heartPixels);heartGlyph.Apply();assets.Add(heartGlyph);
        workstations[Fault.Meteors]=Station("Flight control | manual helm",new Vector3(-87,0,-3.8f));
        securityDesk=Station("Security | surveillance",new Vector3(-51,0,3.8f));
        airlockDesk=Station("EVA | suit lock",new Vector3(-115,0,-33.5f));
        outerPipe=art.Group("External air supply",tether+new Vector3(.41f,0,4.2f));
        art.Box(transform,"Outer airlock collar",tether+Vector3.right*.58f,new Vector3(.28f,2.3f,1.45f),trimMaterial);
        art.Box(transform,"Outer hatch leaf",tether+Vector3.right*.40f,new Vector3(.11f,1.92f,1.14f),art.steel);
        for(int i=-1;i<=1;i+=2)
            art.Rod(outerPipe,"Hull connection",Vector3.up*i,Vector3.up*i+Vector3.right*.55f,.29f,art.steel);
        art.Rod(outerPipe,"Feed",Vector3.down,Vector3.up*1.2f,.32f,art.steel);
        art.Rod(outerPipe,"Coupling",Vector3.down*.14f,Vector3.up*.14f,.48f,art.amber);
        workstations[Fault.Coolant]=Station("Coolant manifold",new Vector3(85,0,3.4f));
        workstations[Fault.Radio]=Station("Long range radio",new Vector3(-45,0,63));
        workstations[Fault.Isolation]=Station("Contamination control",new Vector3(-13.5f,0,-64));
        workstations[Fault.Bus]=Station("Auxiliary breakers",new Vector3(51,0,-3.6f));
        foreach(var fitting in roomFittings){
            var marker=GameObject.Find("PATROL | "+fitting.room);
            var center=marker?marker.transform.position:fitting.room=="ENGINE"?new Vector3(88,0,0):
                fitting.room=="AIRLOCK"?new Vector3(-112,0,-36):new Vector3(-112,0,36);
            AddView(fitting.room,center);
        }
        AddView("FORWARD PASSAGE",new Vector3(48,0,17));AddView("TRANSFER DECK",new Vector3(0,0,-18));
        surveillance=new GameObject("Security video head").AddComponent<Camera>();
        surveillance.transform.SetParent(transform,false);surveillance.enabled=false;surveillance.fieldOfView=80;
        surveillance.nearClipPlane=.08f;surveillance.farClipPlane=65;
        feed=new RenderTexture(640,360,16);surveillance.targetTexture=feed;
    }
    void AddView(string label,Vector3 center){
        var offset=new Vector3(2.2f,2.55f,2.2f);
        if(Physics.Linecast(center+Vector3.up*1.8f,center+offset,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            offset=hit.point-center-(offset-Vector3.up*1.8f).normalized*.22f;
        var t=art.Group(label+" CCTV",center+offset);
        t.LookAt(center+Vector3.up*.95f);videoViews.Add(t);
    }
    void NextFault(){
        if(incidents.Count==0){
            incidents.AddRange(new[]{Fault.Meteors,Fault.Coolant,Fault.Radio,Fault.Isolation,Fault.Bus});
            for(int i=incidents.Count-1;i>0;i--){int j=Random.Range(0,i+1);var swap=incidents[i];incidents[i]=incidents[j];incidents[j]=swap;}
        }
        fault=incidents[0];incidents.RemoveAt(0);repair=0;sequence=0;
        effects.PlayOneShot(relaySound,.65f);
    }
    string IncidentText(){
        switch(fault){
            case Fault.Meteors:return "Meteor shower • Take the helm on the bridge";
            case Fault.Leak:return "Hull breach • Collect suit at port airlock • O₂ "+Mathf.CeilToInt(oxygen)+" s";
            case Fault.Coolant:return "Engine room • Release E at operating pressure";
            case Fault.Radio:return "Carrier lost • Retune the receiver in Comms";
            case Fault.Isolation:return "Quarantine seal fault • Cycle the isolation valve";
            case Fault.Bus:return "Power Control • Reset breakers 2 → 1 → 3";
            default:return null;
        }
    }
    void EnterConsole(ConsoleMode mode){
        consoleReturn=body.position;consoleEye=eyes.transform.position;consoleLook=eyes.transform.rotation;consoleBag=bag.enabled;bag.enabled=false;LockPlayer();console=mode;focus=null;busy=true;
    }
    void LeaveConsole(){
        if(console==ConsoleMode.EVA){body.useGravity=previousGravity;body.detectCollisions=previousContacts;}
        console=ConsoleMode.Deck;busy=false;bag.enabled=consoleBag;UnlockPlayer(consoleReturn);player.transform.position=consoleReturn;eyes.transform.SetPositionAndRotation(consoleEye,consoleLook);alert=null;
    }
    bool NearConsole(Transform t){
        if(!t)return false;
        Vector3 pos=t.position+Vector3.up*1.3f,delta=pos-eyes.transform.position;
        return delta.magnitude<2.8f && Vector3.Dot(delta.normalized,eyes.transform.forward)>.3f &&
            (!Physics.Linecast(eyes.transform.position,pos,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
            hit.transform.IsChildOf(t) || hit.transform==player.transform);
    }
    void FixedIncident(){fault=Fault.None;repair=0;Say("Ship systems nominal.",3);}
    bool OperationsUpdate(){
        var k=Keyboard.current;float dt=Time.deltaTime;alert=null;
        if(console==ConsoleMode.Pulse){HeartbeatUpdate(dt);return true;}
        if(fault==Fault.Leak && (!busy || console!=ConsoleMode.Deck)){
            oxygen-=dt;if(oxygen<=0){StartCoroutine(OxygenDeath());return true;}
        }
        if(console!=ConsoleMode.Deck){
            if(console!=ConsoleMode.EVA && stalker.Hunting && Vector3.Distance(stalker.transform.position,body.position)<3.2f){
                LeaveConsole();return false;
            }
            if(console!=ConsoleMode.EVA && k.backspaceKey.wasPressedThisFrame){LeaveConsole();return true;}
            if(console==ConsoleMode.Cameras){
                if(k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)channel=(channel+1)%videoViews.Count;
                if(k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)channel=(channel+videoViews.Count-1)%videoViews.Count;
                surveillance.transform.SetPositionAndRotation(videoViews[channel].position,videoViews[channel].rotation);
                if(Time.time>=nextVideo){nextVideo=Time.time+.10f;surveillance.Render();}
            }else if(console==ConsoleMode.Radar)RadarStep(dt);
            else if(console==ConsoleMode.EVA)Spacewalk(dt);
            else if(console==ConsoleMode.Tune){
                radioDial=Mathf.Clamp01(radioDial+((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0))*dt*.30f);
                if(k.eKey.wasPressedThisFrame)ConfirmFrequency();
            }
            return true;
        }
        if(busy || hidden || beat==Beat.Boss || beat==Beat.Ending)return false;
        watchTime-=dt;
        if(watchTime<=0 && fault==Fault.None){watchTime=300;NextFault();}
        Transform target=fault==Fault.None?null:fault==Fault.Leak?airlockDesk:workstations[fault];
        if(target){
            var bearing=eyes.transform.InverseTransformPoint(target.position+Vector3.up);
            var side=bearing.z<0?"behind":Mathf.Abs(bearing.x)<1.5f?"ahead":bearing.x<0?"left":"right";
            incidentBearing="   /   "+Mathf.RoundToInt(bearing.magnitude)+" m "+side;
        }
        if(NearConsole(target)){
                int key=k.digit1Key.wasPressedThisFrame?1:k.digit2Key.wasPressedThisFrame?2:k.digit3Key.wasPressedThisFrame?3:0;
            UseWorkstation(target,dt,k.eKey.isPressed,k.eKey.wasPressedThisFrame,k.eKey.wasReleasedThisFrame,key);
            return true;
        }
        repair=0;
        if(NearConsole(securityDesk)){focus=null;alert="[E] Security camera network";if(k.eKey.wasPressedThisFrame)EnterConsole(ConsoleMode.Cameras);return true;}
        return false;
    }
    void UseWorkstation(Transform target,float dt,bool held,bool pressed,bool released,int key){
        focus=null;
        bool hold=fault==Fault.Coolant || fault==Fault.Isolation;
        alert=hold?"Hold E • "+target.name:"[E] "+target.name;
        if(fault==Fault.Coolant){
            if(held)repair+=dt;
            float pressure=Mathf.PingPong(repair*.38f,1);
            alert="Hold E to prime • Release at 65–83%     "+Mathf.RoundToInt(pressure*100)+"%";
            if(released){if(pressure>=.65f && pressure<=.83f)FixedIncident();repair=0;}
        }else if(hold){
            repair=held?repair+dt:0;
            alert="Hold E • Purge isolation chamber   "+Mathf.Min(100,(int)(repair/2.4f*100))+"%";
            if(repair>=2.4f)FixedIncident();
        }else if(fault==Fault.Bus){
            alert="Press breaker keys   2 → 1 → 3       "+sequence+" / 3";
            if(key!=0){int expected=sequence==0?2:sequence==1?1:3;sequence=key==expected?sequence+1:0;
                effects.PlayOneShot(relaySound);if(sequence==3)FixedIncident();}
        }else if(pressed){
            if(fault==Fault.Meteors){EnterConsole(ConsoleMode.Radar);radarTime=0;nextRock=.4f;craft=new Vector2(.5f,.84f);rocks.Clear();}
            if(fault==Fault.Radio){EnterConsole(ConsoleMode.Tune);radioDial=.16f;}
            if(fault==Fault.Leak){EnterConsole(ConsoleMode.EVA);previousGravity=body.useGravity;previousContacts=body.detectCollisions;body.useGravity=false;body.detectCollisions=false;
                body.position=tether;player.transform.position=tether;eyes.transform.SetPositionAndRotation(tether,Quaternion.LookRotation(outerPipe.position-tether));suitAir=42;repair=0;}
        }
    }
    void ConfirmFrequency(){
        if(Mathf.Abs(radioDial-.73f)<.045f){LeaveConsole();FixedIncident();}
    }
    void RadarStep(float dt){
        var k=Keyboard.current;
        craft.x=Mathf.Clamp(craft.x+((k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0))*.64f*dt,.035f,.965f);
        radarTime+=dt;nextRock-=dt;
        if(nextRock<=0){rocks.Add(new Vector2(Random.Range(.04f,.96f),0));nextRock=Random.Range(.45f,.85f);}
        for(int i=rocks.Count-1;i>=0;i--){
            Vector2 rock=rocks[i]+Vector2.up*(.30f*dt);rocks[i]=rock;
            if(Vector2.Distance(rock,craft)<.055f){LeaveConsole();fault=Fault.Leak;impactTime=Time.time;oxygen=110;effects.PlayOneShot(knock);return;}
            if(rock.y>1)rocks.RemoveAt(i);
        }
        if(radarTime>=20){LeaveConsole();FixedIncident();}
    }
    void Spacewalk(float dt){
        var k=Keyboard.current;var eye=eyes.transform;
        var mouse=Mouse.current!=null?Mouse.current.delta.ReadValue()*.10f:Vector2.zero;
        eye.rotation=Quaternion.AngleAxis(mouse.x,Vector3.up)*eye.rotation*Quaternion.Euler(-mouse.y,0,0);
        Vector3 dir=eye.forward*((k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0))+eye.right*((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0))+
            Vector3.up*((k.spaceKey.isPressed?1:0)-(k.leftCtrlKey.isPressed?1:0));
        Vector3 pos=tether+Vector3.ClampMagnitude(eye.position+dir.normalized*dt*2.7f-tether,10);
        pos.x=Mathf.Min(pos.x,tether.x);player.transform.position=pos;eye.position=pos;
        suitAir-=dt;
        if(suitAir<=0){StartCoroutine(OxygenDeath());return;}
        if(Vector3.Distance(pos,outerPipe.position)<1.9f && fault==Fault.Leak){
            alert="Hold E • Seal air coupling";repair=k.eKey.isPressed?repair+dt:0;if(repair>=2.2f)FixedIncident();
        }else repair=0;
        if(Vector3.Distance(pos,tether)<1.3f){alert="[E] Return through suit lock";if(k.eKey.wasPressedThisFrame)LeaveConsole();}
    }
    IEnumerator OxygenDeath(){
        if(console!=ConsoleMode.Deck)LeaveConsole();
        busy=true;fault=Fault.None;LockPlayer();effects.PlayOneShot(lastBreath);dialog="SUIT PRESSURE LOST";
        for(float t=0;t<1;t+=Time.deltaTime){blackoutFade=t;yield return null;}
        resumeAfterDeath=blackoutSave;yield return SceneManager.LoadSceneAsync(gameObject.scene.path);
    }
    void BeginPulse(){console=ConsoleMode.Pulse;passes=0;NextPulse();}
    void NextPulse(){
        pulseTime=0;pulseDuration=Random.Range(.9f,1.28f);rightDuration=Random.Range(.9f,1.28f);
        pulseWait=Random.Range(.12f,.4f);rightDelay=pulseWait+Random.Range(.42f,.75f);
        if(Random.value<.5f){float swap=pulseWait;pulseWait=rightDelay;rightDelay=swap;}
        caughtLeft=caughtRight=false;
    }
    void HeartbeatUpdate(float dt){
        var m=Mouse.current;
        JudgePulse(dt,m!=null && m.leftButton.wasPressedThisFrame,m!=null && m.rightButton.wasPressedThisFrame);
    }
    void JudgePulse(float dt,bool leftPressed,bool rightPressed){
        pulseTime+=dt*CampaignPause.Challenge;
        float left=(pulseTime-pulseWait)/pulseDuration,right=(pulseTime-rightDelay)/rightDuration;
        bool miss=false;
        if(!caughtLeft && leftPressed){caughtLeft=Mathf.Abs(left-1)<.22f;miss=!caughtLeft;}
        if(!caughtRight && rightPressed){caughtRight=Mathf.Abs(right-1)<.22f;miss|=!caughtRight;}
        if(miss || (!caughtLeft && left>1.22f) || (!caughtRight && right>1.22f)){
            console=ConsoleMode.Deck;hidden=stalker.Hidden=false;body.detectCollisions=hadContacts;
            stalker.Show(outside,4);StartCoroutine(Death(true));return;
        }
        if(caughtLeft && caughtRight){
            if(++passes>=3){console=ConsoleMode.Deck;stalker.Noise(outside+Vector3.forward*9,2);Say("It passed.");}
            else NextPulse();
        }
    }
}

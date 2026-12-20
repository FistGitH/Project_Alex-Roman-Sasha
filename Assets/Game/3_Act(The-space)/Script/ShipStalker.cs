using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The hunting quadruped can traverse the low ducts. The final form stays in the pod.
public sealed class ShipStalker : MonoBehaviour
{
    const int Left=-151, Width=266;
    int bottom=-85, height;
    bool[] walk;
    int[] previous;
    readonly Queue<int> frontier=new Queue<int>();
    readonly Stack<int> route=new Stack<int>();
    readonly List<Bounds> ducts=new List<Bounds>();
    bool windingUp;
    float impactAt;
    readonly Vector3[] patrol={ new Vector3(48,0,0), new Vector3(48,0,-36), new Vector3(16,0,-36),
        new Vector3(-16,0,-36), new Vector3(-48,0,-36), new Vector3(-80,0,-36),new Vector3(-112,0,-36) };
    Transform model;
    CapsuleCollider hull;
    Rigidbody playerBody;
    AudioSource footsteps;
    AudioLowPassFilter footFilter;
    float nextListen, nextSearch, searchUntil;
    Vector3 lastSignal;
    float nextMimic;
    struct Shelter
    {
        public Vector3 place;
        public float seenAt, retry;
        public int visits;
    }
    readonly Shelter[] observed = new Shelter[5];
    AudioSource mimic;
    public Light Beam { get; set; }
    public float Danger { get; private set; }

    public void ObserveCover(Vector3 place,bool witnessed)
    {
        if(!witnessed)return;
        int slot=0;
        for(int i=0;i<observed.Length;i++){
            var entry=observed[i];
            if(entry.visits>0 && (entry.place-place).sqrMagnitude<3){
                int repeat=Time.time-entry.seenAt<150?entry.visits:0;
                observed[i]=new Shelter{place=place,seenAt=Time.time,visits=Mathf.Min(4,repeat+1)};
                return;
            }
            if(entry.visits==0 || entry.seenAt<observed[slot].seenAt)slot=i;
        }
        observed[slot]=new Shelter{place=place,seenAt=Time.time,visits=1};
    }

    bool CheckRememberedShelter()
    {
        int best=-1;
        float chance=0;
        for(int i=0;i<observed.Length;i++){
            var entry=observed[i];
            if(entry.visits==0 || Time.time<entry.retry)continue;
            float age=Time.time-entry.seenAt;
            if(age>150 || (entry.place-lastSignal).sqrMagnitude>144)continue;
            float score=Mathf.Min(.68f,.18f*entry.visits)*Mathf.Clamp01((150-age)/90);
            if(score>chance){best=i;chance=score;}
        }
        if(best<0 || Random.value>=chance*CampaignPause.Challenge)return false;
        int cell=Near(observed[best].place,4);
        observed[best].retry=Time.time+12;
        if(cell<0)return false;
        interest=Point(cell);
        nextSearch=Time.time+2.6f;
        return true;
    }

    void Lure()
    {
        if(Time.time<nextMimic || Hidden || Random.value>.42f)return;
        nextMimic=Time.time+Random.Range(32f,58f);
        if(!mimic){
            mimic=gameObject.AddComponent<AudioSource>();
            mimic.spatialBlend=1;mimic.minDistance=2;mimic.maxDistance=20;
            mimic.rolloffMode=AudioRolloffMode.Linear;mimic.dopplerLevel=0;
            mimic.clip=CampaignVoice.Clip("lure") ?? Resources.Load<AudioClip>("StreetAudio/hello");
            mimic.outputAudioMixerGroup=Resources.Load<CampaignArt>("CampaignArt").monsterBus;
            mimic.volume=.36f;
        }
        mimic.pitch=Random.Range(.95f,1.02f);
        if(mimic.clip)mimic.Play();
    }
    bool searching, retreating;
    float ambushUntil, nextAmbush, lastSeen=-100, aggression;

    void OnDestroy(){
        if(player)player.Footfall-=Listen;
    }

    void Listen(Vector3 at,float radius){
        if(!Hunting || !GridReady || Hidden || Time.time<nextListen || Time.time-lastSeen<.35f)return;
        Vector3 from=transform.position;
        if((at-from).sqrMagnitude>radius*radius)return;
        Vector3 ear=from+Vector3.up*(InDuct(from)?.42f:.84f);
        bool muffled=Physics.Linecast(ear,at+Vector3.up*.34f,out var obstruction,ObstacleMask,
            QueryTriggerInteraction.Ignore) && obstruction.collider.attachedRigidbody!=playerBody;
        if(muffled && Vector3.Distance(from,at)>radius*.43f)return;
        nextListen=Time.time+.31f;
        var error=Random.insideUnitCircle*(muffled?2.3f:.42f);
        Noise(at+new Vector3(error.x,0,error.y),2.3f);
    }

    // Break line of sight from the last contact, never from the player's hidden position.
    bool TryRetreat(){
        if(Time.time<nextAmbush || Time.time-lastSeen>10 || CampaignPause.Challenge<.9f)return false;
        nextAmbush=Time.time+18;
        if(Random.value>.37f+.32f*aggression)return false;
        for(int i=0;i<16;i++){
            Vector2 dir=Random.insideUnitCircle.normalized*Random.Range(4f,8f);
            int cell=Near(lastSignal+new Vector3(dir.x,0,dir.y),1);
            if(cell<0 || InDuct(Point(cell)))continue;
            Vector3 spot=Point(cell);
            if(!Physics.Linecast(spot+Vector3.up*.8f,lastSignal+Vector3.up*.8f,out var wall,
                ObstacleMask,QueryTriggerInteraction.Ignore) || wall.collider.attachedRigidbody==playerBody)continue;
            Plan(spot);
            if(route.Count<2 || route.Count>10)continue;
            retreating=true;
            interest=spot;
            nextSearch=searchUntil=Time.time+8;
            return true;
        }
        route.Clear();
        return false;
    }

    public void SetFootsteps(AudioClip clip){footsteps=gameObject.AddComponent<AudioSource>();footsteps.clip=clip;footsteps.loop=true;footsteps.spatialBlend=1;footsteps.minDistance=2;footsteps.maxDistance=23;footsteps.volume=.60f;footFilter=gameObject.AddComponent<AudioLowPassFilter>();footFilter.cutoffFrequency=18000;}
    float nextCaption;
    void Steps(bool moving){
        if(moving && footsteps && footsteps.clip && Time.time>=nextCaption){
            CampaignPause.Describe("Heavy footsteps",transform.position,16,2);
            nextCaption=Time.time+1.6f;
        }
        if(!footsteps || !footsteps.clip)return;footsteps.pitch=attraction?1.52f:.76f;if(moving && !footsteps.isPlaying)footsteps.Play();else if(!moving && footsteps.isPlaying)footsteps.Stop();}
    const int ObstacleMask=Physics.DefaultRaycastLayers;

    ShipCreature predator, deer;
    public ShipCreature Adult => stage==5 ? deer : predator;
    int stage;
    float attackUntil, restUntil;
    bool lastRestSleeping;
    public void StopHunt(){Danger=0;retreating=false;ambushUntil=0;lastSeen=-100;aggression=0;if(mimic)mimic.Stop();Hunting=false; Steps(false); if(hull)hull.enabled=false; windingUp=false; route.Clear();}
    public void Strike(bool lethal)
    {
        attackUntil=Time.time+(lethal?1.3f:.8f);
        Adult.LookAround(0);
        if(lethal || !Hunting) Adult.Play(lethal?"powerfull_attack":"attack",false);
    }
    Movement player;
    public bool Hunting {get; private set;}
    public bool Hidden {get;set;}
    public bool GridReady {get;private set;}
    public System.Action OnHit;
    float clock,nextPlan,nextHit,memory;
    int patrolIndex;
    Vector3 interest;
    bool attraction;
    Vector3 Point(int i)=>new Vector3(Left+i%Width,0,bottom+i/Width);

    public void Prepare(ShipStorySet art, Movement actor,Transform ventilation)
    {
        player=actor;
        player.Footfall+=Listen;
        playerBody=actor.GetComponent<Rigidbody>();
        var solid=new GameObject("Predator body");
        solid.layer=2;
        solid.transform.SetParent(transform,false);
        hull=solid.AddComponent<CapsuleCollider>();
        hull.radius=.68f;hull.height=1.6f;hull.center=new Vector3(0,.8f,.3f);hull.enabled=false;
        var rigid=solid.AddComponent<Rigidbody>();rigid.isKinematic=true;rigid.useGravity=false;

        foreach(var r in ventilation.GetComponentsInChildren<Renderer>())
            if(r.name.EndsWith("| floor") || r.name=="Vent junction floor" || r.name.EndsWith("| deck"))
                ducts.Add(r.bounds);
        int top=84;
        foreach(var duct in ducts)
        {
            bottom=Mathf.Min(bottom,Mathf.FloorToInt(duct.min.z));
            top=Mathf.Max(top,Mathf.CeilToInt(duct.max.z));
        }
        height=top-bottom+1;
        walk=new bool[Width*height];
        previous=new int[walk.Length];
        model=art.Group("Black seepage",Vector3.zero,transform);
        art.Oval(model,"Pool",new Vector3(0,.045f,0),new Vector3(.87f,.1f,1.42f),art.slime);
        for(int i=0;i<6;i++)
        {
            float angle=i*2.4f;
            art.Oval(model,"Droplet",new Vector3(.38f*Mathf.Cos(angle),.035f,.64f*Mathf.Sin(angle)),
                new Vector3(.22f+i*.027f,.08f,.32f),art.slime);
        }
        predator=ShipCreature.Create(transform,"Four Legged Predator",false);
        deer=ShipCreature.Create(transform,"deer_monster_sketchfab_03",true);
        Stage(1);model.gameObject.SetActive(false);
        StartCoroutine(Survey());
    }
    public void Stage(int value)
    {
        stage=value;
        model.gameObject.SetActive(stage<4);
        model.localScale=Vector3.one*(stage==1?.55f:stage==2?.82f:1.15f);
        predator.gameObject.SetActive(stage==4);
        deer.gameObject.SetActive(stage==5);
        if(stage==4) predator.Play("idle");
        if(stage==5){deer.Play("take 001");deer.LookAround(8);}
    }
    public void Show(Vector3 position,int value)
    {
        StopHunt();transform.position=position;Stage(value);
    }
    public void Vanish()
    {
        StopHunt();stage=0;
        model.gameObject.SetActive(false);
        predator.gameObject.SetActive(false);
        deer.gameObject.SetActive(false);
    }
    public bool InDuct(Vector3 p)
    {
        foreach(var b in ducts) if(p.x>=b.min.x-.05f && p.x<=b.max.x+.05f && p.z>=b.min.z-.05f && p.z<=b.max.z+.05f)return true;
        return false;
    }
    IEnumerator Survey()
    {
        yield return null;
        Physics.SyncTransforms();
        for(int z=0;z<height;z++)
        {
            for(int x=0;x<Width;x++)
            {
                int i=z*Width+x;Vector3 p=Point(i);
                if(!Physics.Raycast(p+Vector3.up*.46f,Vector3.down,out var floor,.74f,ObstacleMask,QueryTriggerInteraction.Ignore)
                    || floor.normal.y<.65f)continue;
                walk[i]=!Physics.CheckCapsule(p+Vector3.up*.46f,p+Vector3.up*(InDuct(p)?.54f:1.65f),.35f,ObstacleMask,QueryTriggerInteraction.Ignore);
            }
            if(z%3==0)yield return null;
        }
        GridReady=true;
    }
    int Near(Vector3 p,int radius)
    {
        int cx=Mathf.RoundToInt(p.x)-Left,cz=Mathf.RoundToInt(p.z)-bottom,best=-1;
        float dist=float.PositiveInfinity;
        for(int z=Mathf.Max(0,cz-radius);z<=Mathf.Min(height-1,cz+radius);z++)
            for(int x=Mathf.Max(0,cx-radius);x<=Mathf.Min(Width-1,cx+radius);x++)
            {
                int i=x+z*Width;if(!walk[i])continue;
                float d=(Point(i)-p).sqrMagnitude;if(d<dist){best=i;dist=d;}
            }
        return best;
    }
    public void Hunt(Vector3 p)
    {
        int i=Near(p,7);if(i<0)return;
        Show(Point(i),4);Hunting=true;hull.enabled=true;nextHit=Time.time+4;searching=false;searchUntil=memory=0;nextPlan=0;restUntil=0;attraction=false;
    }
    public bool InvestigatePlayback(Vector3 at,float duration){
        if(!Hunting || !GridReady || Time.time-lastSeen<.45f || (transform.position-at).sqrMagnitude>28*28)return false;
        int cell=Near(at,4);
        if(cell<0)return false;
        Noise(Point(cell),duration);
        return true;
    }
    public void Noise(Vector3 at,float duration)
    {
        retreating=false;
        ambushUntil=0;
        interest=lastSignal=at;
        memory=Time.time+duration;
        nextSearch=memory;
        searchUntil=memory+5;
        searching=false;
        attraction=true;
        nextPlan=0;
    }

    CampaignScene evidence;
    float inspected;
    bool FollowTrail(){
        if(CampaignPause.Challenge<.9f || Time.time<ambushUntil || retreating)return false;
        if(!evidence)evidence=FindFirstObjectByType<CampaignScene>();
        var eye=transform.position+Vector3.up*.72f;
        if(!evidence || !evidence.VisibleTrail(eye,transform.forward,inspected,out var point,out float time))return false;
        inspected=time;
        int cell=Near(point,2);
        if(cell<0)return false;
        interest=lastSignal=Point(cell);
        searching=true;
        searchUntil=Time.time+4;
        nextSearch=Time.time+1.4f;
        return true;
    }
    void Search()
    {
        if(Time.time<=memory) return;
        attraction=false;
        searching=Time.time<searchUntil;
        if(Time.time<nextSearch)return;
        if(FollowTrail() || !searching)return;
        // Revisit only a shelter seen before losing sight. No access to hidden positions.
        if(CheckRememberedShelter())return;
        if(TryRetreat())return;
        Lure();
        var offset=Random.insideUnitCircle*4.5f;
        int cell=Near(lastSignal+new Vector3(offset.x,0,offset.y),3);
        if(cell>=0) interest=Point(cell);
        nextSearch=Time.time+1.6f;
    }
    void Plan(Vector3 destination)
    {
        int start=Near(transform.position,2),goal=Near(destination,3);
        if(start<0||goal<0)return;
        System.Array.Fill(previous,-1);frontier.Clear();route.Clear();
        frontier.Enqueue(start);previous[start]=start;
        int closest=start;float best=(Point(start)-destination).sqrMagnitude;
        while(frontier.Count>0)
        {
            int n=frontier.Dequeue();float d=(Point(n)-destination).sqrMagnitude;
            if(d<best){closest=n;best=d;}
            if(n==goal){closest=n;break;}
            if(n%Width>0)Visit(n,n-1);
            if(n%Width<Width-1)Visit(n,n+1);
            Visit(n,n-Width);Visit(n,n+Width);
        }
        for(int i=closest;i!=start;i=previous[i])route.Push(i);
    }
    void Visit(int from,int to)
    {
        if(to<0||to>=walk.Length||!walk[to]||previous[to]>=0)return;
        previous[to]=from;frontier.Enqueue(to);
    }
    void Update()
    {
        if(!model||stage==0||Time.deltaTime<=0)return;
        clock+=Time.deltaTime*(Hunting?8:5);
        if(stage<4)
        {
            float size=stage==1?.55f:stage==2?.82f:1.15f;
            model.localScale=new Vector3(size*(1+.05f*Mathf.Sin(clock)),size,size*(1-.05f*Mathf.Sin(clock)));
        }
        if(!Hunting||!GridReady||Time.time<attackUntil)return;
        Vector3 p=player.transform.position,eye=transform.position+Vector3.up*.88f;
        if(InDuct(transform.position))eye.y=transform.position.y+.45f;
        float distance=Vector3.Distance(p,transform.position);
        bool protectedPlayer=Hidden || (stage==5 && InDuct(p));
        bool clear=distance<24 && (!Physics.Linecast(eye,p+Vector3.up*(InDuct(p)?.4f:.78f),
            out var hit,ObstacleMask,QueryTriggerInteraction.Ignore)||hit.collider.attachedRigidbody==playerBody);
        bool inView=distance<2.6f || Vector3.Dot(transform.forward,(p-transform.position).normalized)>.26f;
        bool lit=Beam && Beam.isActiveAndEnabled && Beam.intensity>2 && distance<Beam.range &&
            Vector3.Dot(Beam.transform.forward,(eye-Beam.transform.position).normalized)>
                Mathf.Cos(Beam.spotAngle*.5f*Mathf.Deg2Rad);
        bool sight=!protectedPlayer && clear && ((distance<19 && inView) || lit);
        if(sight){
            lastSeen=Time.time;
            retreating=false;
            ambushUntil=0;
        }
        aggression=Mathf.MoveTowards(aggression,sight?1:0,Time.deltaTime*(sight?.12f:.045f));
        float alarm=sight?1:protectedPlayer?0:attraction?.7f:searching?.38f:0;
        Danger=Mathf.MoveTowards(Danger,alarm,Time.deltaTime*(alarm>Danger?2:.38f));
        if(footFilter) footFilter.cutoffFrequency=Mathf.Lerp(footFilter.cutoffFrequency,
            clear ? 18000 : 1150,1-Mathf.Exp(-11*Time.deltaTime));
        Vector3 target=p+Vector3.up*(InDuct(p)?.4f:.8f);
        bool inReach=sight && distance<2.45f && (distance<1.6f || Vector3.Distance(predator.Face,target)<2.65f) &&
            (!Physics.Linecast(predator.Face,target,out var obstruction,ObstacleMask,QueryTriggerInteraction.Ignore)
             || obstruction.collider.transform.IsChildOf(player.transform));
        if(windingUp || inReach)Steps(false);
        if(windingUp)
        {
            if(Time.time<impactAt)return;
            windingUp=false;
            if(inReach) OnHit?.Invoke();
            return;
        }
        if(inReach && Time.time<nextHit){predator.Play("idle");return;}
        if(inReach && Time.time>=nextHit)
        {
            windingUp=true;impactAt=Time.time+.45f;nextHit=Time.time+2.2f;
            predator.Play("attack",false);
            return;
        }
        if(sight)
        {
            interest=lastSignal=p;
            // Lead only visible runners. Never project through walls or into a vent.
            if(distance>4 && playerBody){
                var lead=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(playerBody.linearVelocity,Vector3.up)*.32f,1.8f);
                if(lead.sqrMagnitude>.25f && !InDuct(p+lead) &&
                   !Physics.Raycast(target,lead.normalized,lead.magnitude,ObstacleMask,QueryTriggerInteraction.Ignore))
                    interest=p+lead;
            }
            memory=Time.time+(3+aggression*1.6f)*CampaignPause.Challenge;
            nextSearch=memory;
            searchUntil=memory+5;
            searching=false;
            attraction=true;
        }
        else if(retreating && ((interest-transform.position).sqrMagnitude<1 || Time.time>=searchUntil)){
            retreating=false;
            ambushUntil=Time.time+Random.Range(1.7f,3.4f);
            searchUntil=ambushUntil+2;
            nextSearch=nextPlan=ambushUntil;
            route.Clear();
        }
        if(!sight && Time.time<ambushUntil){
            Steps(false);
            predator.Play("idle");
            predator.LookAround(6);
            var toward=Vector3.ProjectOnPlane(lastSignal-transform.position,Vector3.up);
            if(toward.sqrMagnitude>.04f)
                transform.forward=Vector3.Slerp(transform.forward,toward.normalized,Time.deltaTime*6);
            return;
        }
        if(!sight && attraction)interest=lastSignal;
        if(attraction)restUntil=0;
        if(!attraction && Time.time<restUntil)
        {
            Steps(false);
            predator.Play(lastRestSleeping ? "sleeping" : "idle");
            predator.LookAround(lastRestSleeping ? 0 : 12);
            return;
        }
        predator.LookAround(0);
        if(Time.time>=nextPlan)
        {
            Search();
            if(!attraction&&!searching&&(route.Count==0||Vector3.Distance(transform.position,patrol[patrolIndex])<2))
            {
                patrolIndex=(patrolIndex+Random.Range(1,patrol.Length))%patrol.Length;
                lastRestSleeping=Random.value<.17f;
                restUntil=Time.time+(lastRestSleeping?Random.Range(2.4f,3.8f):Random.Range(.45f,1.9f));
            }
            Plan(attraction||searching?interest:patrol[patrolIndex]);nextPlan=Time.time+(attraction?.28f:.85f);
        }
        Steps(route.Count>0);
        predator.Play(route.Count==0 ? "idle" : attraction ? "run" : "walk");
        if(route.Count>0)
        {
            Vector3 next=Point(route.Peek()),delta=next-transform.position;
            if(delta.sqrMagnitude<.025f)route.Pop();
            else
            {
                float step=(attraction?(7.6f+.66f*aggression)*CampaignPause.Challenge:1.55f)*Time.deltaTime;
                if(Physics.SphereCast(eye,.32f,delta.normalized,out var block,Mathf.Min(delta.magnitude,step+.03f),ObstacleMask,QueryTriggerInteraction.Ignore)
                    && block.collider.attachedRigidbody!=playerBody){route.Clear();nextPlan=Time.time+.17f;}
                else{transform.forward=Vector3.Slerp(transform.forward,delta.normalized,Time.deltaTime*9);
                    transform.position=Vector3.MoveTowards(transform.position,next,step);}
            }
        }
    }
}

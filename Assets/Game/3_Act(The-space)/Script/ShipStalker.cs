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
    readonly List<Transform> legs=new List<Transform>();
    readonly List<Quaternion> rest=new List<Quaternion>();
    readonly Vector3[] patrol={ new Vector3(48,0,0), new Vector3(48,0,-36), new Vector3(16,0,-36),
        new Vector3(-16,0,-36), new Vector3(-48,0,-36), new Vector3(-80,0,-36),new Vector3(-112,0,-36) };
    Transform model;
    ShipCreature predator, deer;
    public ShipCreature Adult => stage==5 ? deer : predator;
    int stage;
    float attackUntil, restUntil;
    bool lastRestSleeping;
    public void StopHunt(){Hunting=false; route.Clear();}
    public void Strike(bool lethal)
    {
        attackUntil=Time.time+(lethal?1.3f:.8f);
        Adult.LookAround(0);
        Adult.Play(lethal?"powerfull_attack":"attack",false);
    }
    Movement player;
    public bool Hunting {get; private set;}
    public bool Hidden {get;set;}
    public bool GridReady {get;private set;}
    public System.Action OnHit;
    float clock,nextPlan,nextHit,memory;
    int patrolIndex;
    Vector3 interest,lastPlayer;
    bool attraction;
    Vector3 Point(int i)=>new Vector3(Left+i%Width,0,bottom+i/Width);

    public void Prepare(ShipStorySet art, Movement actor,Transform ventilation)
    {
        player=actor;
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
        model=art.Group("Specimen",Vector3.zero,transform);
        art.Oval(model,"Thorax",new Vector3(0,.75f,0),new Vector3(.67f,.68f,1.25f),art.hide);
        art.Oval(model,"Head",new Vector3(0,.81f,.72f),new Vector3(.47f,.37f,.56f),art.rubber);
        for(int side=-1;side<=1;side+=2)
        {
            art.Oval(model,"Eye",new Vector3(side*.13f,.89f,.945f),Vector3.one*.07f,art.amber);
            art.Rod(model,"Mandible",new Vector3(side*.15f,.74f,.9f),new Vector3(side*.08f,.58f,1.09f),.065f,art.ivory);
            for(int j=0;j<3;j++)
            {
                var joint=art.Group("Joint",new Vector3(side*.20f,.71f,(j-1)*.4f),model);
                Vector3 knee=new Vector3(side*.31f,.08f,(j-1)*.13f);
                art.Rod(joint,"Femur",Vector3.zero,knee,.11f,art.hide);
                art.Rod(joint,"Tibia",knee,new Vector3(side*.53f,-.66f,(j-1)*.25f),.07f,art.rubber);
                legs.Add(joint); rest.Add(joint.localRotation);
            }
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
        model.localScale=Vector3.one*(stage==1?.2f:stage==2?.34f:.67f);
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
                if(!Physics.Raycast(p+Vector3.up*.46f,Vector3.down,out var floor,.74f,~0,QueryTriggerInteraction.Ignore)
                    || floor.normal.y<.65f)continue;
                walk[i]=!Physics.CheckCapsule(p+Vector3.up*.46f,p+Vector3.up*(InDuct(p)?.54f:1.65f),.35f,~0,QueryTriggerInteraction.Ignore);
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
        Show(Point(i),4);Hunting=true;nextHit=Time.time+4;lastPlayer=player.transform.position;nextPlan=0;restUntil=0;attraction=false;
    }
    public void Noise(Vector3 at,float duration){interest=at;memory=Time.time+duration;attraction=true;nextPlan=0;}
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
        if(stage<4) for(int i=0;i<legs.Count;i++)legs[i].localRotation=rest[i]*Quaternion.Euler(0,Mathf.Sin(clock+i*Mathf.PI*.75f)*14,0);
        if(!Hunting||!GridReady||Time.time<attackUntil)return;
        Vector3 p=player.transform.position,eye=transform.position+Vector3.up*.88f;
        if(InDuct(transform.position))eye.y=transform.position.y+.45f;
        float distance=Vector3.Distance(p,transform.position);
        bool protectedPlayer=Hidden || (stage==5 && InDuct(p));
        bool sight=!protectedPlayer && distance<13 &&
            (!Physics.Linecast(eye,p+Vector3.up*.78f,out var hit,~0,QueryTriggerInteraction.Ignore)||hit.collider.attachedRigidbody==player.GetComponent<Rigidbody>());
        float speed=Vector3.Distance(p,lastPlayer)/Mathf.Max(Time.deltaTime,.001f);lastPlayer=p;
        if(!protectedPlayer&&(sight||(speed>4.2f&&distance<20))) {interest=p;memory=Time.time+4;attraction=true;}
        if(attraction)restUntil=0;
        if(!attraction && Time.time<restUntil)
        {
            predator.Play(lastRestSleeping ? "sleeping" : "idle");
            predator.LookAround(lastRestSleeping ? 0 : 12);
            return;
        }
        predator.LookAround(0);
        if(Time.time>=nextPlan)
        {
            if(Time.time>memory)attraction=false;
            if(!attraction&&(route.Count==0||Vector3.Distance(transform.position,patrol[patrolIndex])<2))
            {
                patrolIndex=(patrolIndex+1)%patrol.Length;
                lastRestSleeping=patrolIndex%4==0;
                restUntil=Time.time+(lastRestSleeping?2.8f:1.3f);
            }
            Plan(attraction?interest:patrol[patrolIndex]);nextPlan=Time.time+.85f;
        }
        predator.Play(route.Count==0 ? "idle" : attraction ? "run" : "walk");
        if(route.Count>0)
        {
            Vector3 next=Point(route.Peek()),delta=next-transform.position;
            if(delta.sqrMagnitude<.025f)route.Pop();
            else
            {
                float step=(attraction?3.65f:2.25f)*Time.deltaTime;
                if(Physics.SphereCast(eye,.32f,delta.normalized,out var block,Mathf.Min(delta.magnitude,step+.03f),~0,QueryTriggerInteraction.Ignore)
                    && block.collider.attachedRigidbody!=player.GetComponent<Rigidbody>()){route.Clear();nextPlan=Time.time;}
                else{transform.forward=Vector3.Slerp(transform.forward,delta.normalized,Time.deltaTime*9);
                    transform.position=Vector3.MoveTowards(transform.position,next,step);}
            }
        }
        if(sight&&distance<1.75f&&Time.time>=nextHit){nextHit=Time.time+2.2f;OnHit?.Invoke();}
    }
}

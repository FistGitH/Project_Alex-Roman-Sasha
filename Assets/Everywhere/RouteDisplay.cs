using UnityEngine;

// The radar and the street map use the same local heading convention.
public sealed class RouteDisplay : MonoBehaviour
{
    FinishCarMission mission;
    Car car;
    Transform sub;
    Vector3 dock;
    Shark[] sharks;
    GUIStyle text;
    readonly Color aqua=new(.36f,.93f,.89f), dim=new(.57f,.69f,.73f), gold=new(1,.74f,.33f);
    readonly Color panel=new(.023f,.067f,.086f,.94f);
    readonly Vector3[] path={new(-103,5,2),new(52,5,2),new(52,5,64),new(261,5,64),new(261,5,2),new(746,5,2)};
    readonly string[] instructions={"LEFT","RIGHT","RIGHT","LEFT"};
    public void Setup(FinishCarMission drive,Car player){mission=drive;car=player;}
    public void Dive(Transform pilot,Vector3 destination)
    {
        sub=pilot;dock=destination;
        sharks=FindObjectsByType<Shark>(FindObjectsSortMode.None);
    }

    Vector3 Target => mission.Corner<4?path[mission.Corner+1]:path[5];
    float Distance => Vector3.ProjectOnPlane(Target-car.transform.position,Vector3.up).magnitude;
    void FixedUpdate()
    {
        if(!mission || !mission.Driving || !car.HasDriver)return;
        // Approach assistance preserves steering and only trims excess forward speed.
        float limit=21.8f;
        if(mission.Corner<4)limit=Mathf.Min(limit,Mathf.Sqrt(36+7*Mathf.Max(0,Distance-10)));
        int next=mission.SignalIndex;
        if(next<mission.Signals.Length)
        {
            var light=mission.Signals[next];
            var difference=light.StopLine-car.FrontBumper;
            float remaining=Vector3.Dot(light.transform.forward,difference);
            if(light.RequiresStop && remaining>0 && remaining<43 && Mathf.Abs(difference.z)<9 &&
                Vector3.Dot(car.transform.forward,light.transform.forward)>.68f)
                limit=Mathf.Min(limit,Mathf.Sqrt(14*Mathf.Max(0,remaining-2.4f)));
        }
        var body=car.GetComponent<Rigidbody>();
        float speed=Vector3.Dot(body.linearVelocity,car.transform.forward);
        if(speed>limit)body.AddForce(-car.transform.forward*Mathf.Min(12,(speed-limit)/Time.fixedDeltaTime+4),ForceMode.Acceleration);
    }

    static void Fill(Rect area,Color color)
    {
        GUI.color=color;GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    static void Line(Vector2 a,Vector2 b,float width,Color color)
    {
        var old=GUI.matrix;var d=b-a;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
        Fill(new Rect(a.x,a.y-width*.5f,d.magnitude,width),color);GUI.matrix=old;
    }
    void Label(Rect rect,string caption,int size,Color color)
    {
        text.fontSize=size;text.normal.textColor=color;CampaignText.Label(rect,caption,text);
    }
    Vector2 Relative(Transform actor,Vector3 p)
    {
        var local=Quaternion.Euler(0,-actor.eulerAngles.y,0)*(p-actor.position);
        return new Vector2(local.x,-local.z);
    }
    void OnGUI()
    {
        if(Time.timeScale<=0 || (!sub && (!mission || !mission.Driving || !car.HasDriver)))return;
        text??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,padding=new RectOffset()};
        var old=GUI.matrix;var color=GUI.color;
        float scale=Mathf.Min(Screen.width/1120f,Screen.height/643f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        if(sub)Sonar(w-211,h-232);else Street(w,h);
        GUI.color=color;GUI.matrix=old;
    }
    void Street(float w,float h)
    {
        float x=17,y=h-232;
        Fill(new Rect(x,y,222,215),panel);Fill(new Rect(x,y,222,2),aqua);
        var center=new Vector2(111,107);
        GUI.BeginGroup(new Rect(x+3,y+30,216,157));
        Vector2 At(Vector3 p)=>center+Relative(car.transform,p)*1.23f;
        for(int i=0;i<7;i++)
        {
            Line(new Vector2(i*36,0),new Vector2(i*36,157),1,new Color(.2f,.37f,.4f,.24f));
            Line(new Vector2(0,i*36),new Vector2(216,i*36),1,new Color(.2f,.37f,.4f,.24f));
        }
        for(int i=1;i<path.Length;i++)Line(At(path[i-1]),At(path[i]),16,new Color(.18f,.26f,.3f));
        for(int i=mission.Corner+1;i<path.Length;i++)Line(i==mission.Corner+1?center:At(path[i-1]),At(path[i]),4,aqua);
        foreach(var light in mission.Signals)
        {
            Vector2 p=At(light.StopLine);
            Fill(new Rect(p.x-5,p.y-5,10,10),light.RequiresStop?new Color(1,.19f,.15f):new Color(.44f,1,.45f));
        }
        Line(center+new Vector2(-7,6),center-Vector2.up*9,4,Color.white);
        Line(center+new Vector2(7,6),center-Vector2.up*9,4,Color.white);
        GUI.EndGroup();
        int n=mission.Corner;
        string action=n<4?instructions[n]:"PARK";
        string cue=action+"   /   "+Mathf.RoundToInt(Distance)+" m";
        Label(new Rect(x,y+3,222,25),cue,16,aqua);
        Label(new Rect(x,y+185,222,26),"80 MAX    /    BRAKE ASSIST",12,gold);
        if(n<4 && Distance<65)
        {
            Fill(new Rect(w*.5f-112,65,224,38),panel);
            Label(new Rect(w*.5f-112,65,224,38),Distance<16?"TURN "+action+" NOW":cue,19,gold);
        }
        Fill(new Rect(w-288,16,272,69),panel);
        Label(new Rect(w-285,20,266,25),"80 km/h   /   STOP ON RED",15,gold);
        Label(new Rect(w-285,45,266,30),"Stay inside solid lines",14,dim);
        if(mission.Warning!=null)
        {
            Fill(new Rect(w*.5f-212,h-135,424,32),panel);
            Label(new Rect(w*.5f-212,h-135,424,32),mission.Warning,14,gold);
        }
    }
    void Sonar(float x,float y)
    {
        Fill(new Rect(x,y,194,215),panel);
        var c=new Vector2(x+97,y+103);
        for(int r=38;r<=76;r+=38)
        for(int i=0;i<48;i++)
        {
            Vector2 Ray(float a)=>new(Mathf.Cos(a)*r,Mathf.Sin(a)*r);
            Line(c+Ray(i*Mathf.PI/24),c+Ray((i+1)*Mathf.PI/24),1,new Color(.18f,.42f,.43f));
        }
        Line(c,c+new Vector2(Mathf.Sin(Time.time*1.6f),Mathf.Cos(Time.time*1.6f))*76,1,aqua);
        Label(new Rect(x,y,194,24),"SONAR    /    150 m",13,aqua);
        Label(new Rect(c.x-8,c.y-10,16,20),"^",19,Color.white);
        foreach(var shark in sharks)
        {
            if(!shark || !shark.isActiveAndEnabled)continue;
            var p=Relative(sub,shark.transform.position);
            var point=c+Vector2.ClampMagnitude(p*.5f,75);
            Fill(new Rect(point.x-3,point.y-3,6,6),p.magnitude>150?new Color(1,.43f,.28f,.47f):new Color(1,.29f,.22f));
        }
        var d=c+Vector2.ClampMagnitude(Relative(sub,dock)*.5f,75);
        Label(new Rect(d.x-9,d.y-11,18,22),"B",16,aqua);
        Label(new Rect(x,y+185,194,23),$"BASE  {Vector3.Distance(sub.position,dock):0} m   /   RED: SHARK",11,dim);
    }
}
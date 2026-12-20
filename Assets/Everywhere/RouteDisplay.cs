using UnityEngine;

// The radar and the street map use the same local heading convention.
public sealed class RouteDisplay : MonoBehaviour
{
    FinishCarMission mission;
    Car car;
    Transform sub;
    Vector3 dock;
    Shark[] sharks;
    SubmarineController pilot;
    CampaignScene soundscape;
    float nextPing,pingStart=-10;
    Vector3 origin;
    bool[] reached;
    int repelled;
    public float ChargeTime=>Mathf.Max(0,nextPing-Time.time);
    public int Deflected=>repelled;

    public bool Ping(){
        if(!pilot || pilot.IsDead || Time.timeScale<=0 || ChargeTime>0 || ScenePassage.Busy)return false;
        origin=sub.position;
        pingStart=Time.time;
        nextPing=Time.time+14*CampaignPause.Challenge;
        repelled=0;
        System.Array.Clear(reached,0,reached.Length);
        if(soundscape)soundscape.Pulse(1.34f,.23f);
        return true;
    }
    void Update(){
        if(!sub || !pilot || Time.timeScale<=0)return;
        if(UnityEngine.InputSystem.Keyboard.current?.bKey.wasPressedThisFrame==true ||
           UnityEngine.InputSystem.Gamepad.current?.rightShoulder.wasPressedThisFrame==true)Ping();
        float age=Time.time-pingStart;
        if(age>1 || pilot.IsDead)return;
        float range=Mathf.Min(32,age*84);
        for(int i=0;i<sharks.Length;i++){
            var shark=sharks[i];
            if(reached[i] || !shark || (shark.transform.position-origin).sqrMagnitude>range*range)continue;
            reached[i]=true;
            if(shark.Repel(pilot))repelled++;
        }
    }
    GUIStyle text;
    readonly Color aqua=new(.36f,.93f,.89f), dim=new(.57f,.69f,.73f), gold=new(1,.74f,.33f);
    readonly Color panel=new(.023f,.067f,.086f,.94f);
    readonly Vector3[] path={new(-103,5,2),new(52,5,2),new(52,5,64),new(261,5,64),new(261,5,2),new(746,5,2)};
    readonly string[] instructions={"LEFT","RIGHT","RIGHT","LEFT"};
    public void Setup(FinishCarMission drive,Car player){
        mission=drive;car=player;
        for(int i=0;i<drive.Turns.Length;i++)path[i+1]=drive.Turns[i];
        path[5]=drive.transform.position;
    }
    public void Dive(Transform pilot,Vector3 destination)
    {
        sub=pilot;dock=destination;
        sharks=FindObjectsByType<Shark>(FindObjectsSortMode.None);
        reached=new bool[sharks.Length];
        this.pilot=pilot.GetComponentInParent<SubmarineController>();
        soundscape=FindFirstObjectByType<CampaignScene>();
    }

    Vector3 Target => mission.Corner<4?path[mission.Corner+1]:path[5];
    float Distance => Vector3.ProjectOnPlane(Target-car.transform.position,Vector3.up).magnitude;
    void FixedUpdate()
    {
        if(!mission || !mission.Driving || !car.HasDriver)return;
        // Approach assistance preserves steering and only trims excess forward speed.
        float limit=21.8f;
        if(mission.Corner<4)limit=Mathf.Min(limit,Mathf.Sqrt(36+7*Mathf.Max(0,Distance-10))*CampaignPause.Challenge);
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
        GUI.matrix=old*Matrix4x4.TRS(new Vector3(a.x,a.y,0),
            Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
        Fill(new Rect(-.5f,-width*.5f,d.magnitude+1,width),color);
        GUI.matrix=old;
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
    Texture2D pointer;
    Texture2D Pointer()
    {
        if(pointer)return pointer;
        pointer=new Texture2D(84,84,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<84;y++)for(int x=0;x<84;x++){
            float side=Mathf.Abs(x-41.5f);
            float edge=Mathf.Min((80-y)*.46f-side,y+side*.62f-29);
            pointer.SetPixel(x,y,edge>=3?Color.white:edge>=-2?panel:Color.clear);
        }
        pointer.Apply(false,true);
        return pointer;
    }
    Texture2D streets;
    const int Width=216,Height=157;
    readonly Color32[] pixels=new Color32[Width*Height];
    void OnDestroy(){if(pointer)Destroy(pointer);if(streets)Destroy(streets);}
    public Texture2D RoadImage(Transform actor)
    {
        var center=new Vector2(108,107);
        if(!streets)streets=new Texture2D(Width,Height,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        Vector2 At(Vector3 p)=>center+Relative(actor,p)*1.23f;
        // Rasterize in map coordinates. Rotated GUI matrices inside a scaled clip group
        // used to move the strokes away from their end points.
        void Stroke(Vector2 start,Vector2 end,float size,Color32 colour){
            Vector2 d=end-start;
            float radius=size*.5f,denom=Mathf.Max(.0001f,d.sqrMagnitude);
            int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(start.x,end.x)-radius));
            int x1=Mathf.Min(Width-1,Mathf.CeilToInt(Mathf.Max(start.x,end.x)+radius));
            int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(start.y,end.y)-radius));
            int y1=Mathf.Min(Height-1,Mathf.CeilToInt(Mathf.Max(start.y,end.y)+radius));
            for(int v=y0;v<=y1;v++)for(int u=x0;u<=x1;u++){
                var rel=new Vector2(u,v)-start;
                if((rel-d*Mathf.Clamp01(Vector2.Dot(rel,d)/denom)).sqrMagnitude<=radius*radius)
                    pixels[(Height-1-v)*Width+u]=colour;
            }
        }
        {
            System.Array.Clear(pixels,0,pixels.Length);
            Color32 grid=new Color32(48,89,98,68);
            for(int j=0;j<Width;j+=36){
                Stroke(new(j,0),new(j,Height),1,grid);
                Stroke(new(0,j),new(Width,j),1,grid);
            }
            Color32 asphalt=new Color32(51,77,91,255);
            Stroke(At(path[0]),At(new Vector3(path[5].x,5,path[0].z)),16,asphalt);
            for(int i=1;i<path.Length;i++)Stroke(At(path[i-1]),At(path[i]),16,asphalt);
            for(int i=mission.Corner+1;i<path.Length;i++){
                var start=i==mission.Corner+1?center:At(path[i-1]);
                Stroke(start,At(path[i]),5,aqua);
            }
            foreach(var light in mission.Signals){
                if(!light)continue;
                var p=At(light.StopLine);
                Stroke(p,p,10,light.RequiresStop?new Color(1,.19f,.15f):new Color(.44f,1,.45f));
            }
            streets.SetPixels32(pixels);streets.Apply(false,false);
        }
        return streets;
    }
    void Street(float w,float h)
    {
        float x=17,y=h-232;
        Fill(new Rect(x,y,222,215),panel);Fill(new Rect(x,y,222,2),aqua);
        var center=new Vector2(108,107);
        if(Event.current.type==EventType.Repaint)RoadImage(car.transform);
        if(!streets)return;
        GUI.DrawTexture(new Rect(x+3,y+30,Width,Height),streets);
        GUI.DrawTexture(new Rect(x+3+center.x-15,y+30+center.y-15,30,30),Pointer());
        int n=mission.Corner;
        string action=n<4?instructions[n]:"PARK";
        string cue=action+"   /   "+Mathf.RoundToInt(Distance)+" m";
        Label(new Rect(x,y+3,222,25),cue,16,aqua);
        Label(new Rect(x,y+185,222,26),"80 MAX    /    BRAKE ASSIST",12,gold);
        if(n<4 && Distance<65)
        {
            Fill(new Rect(w*.5f-112,65,224,38),panel);
            Label(new Rect(w*.5f-112,65,224,38),Distance<16?"TURN "+action+" NOW":cue,16,gold);
        }
        Fill(new Rect(w-288,16,272,69),panel);
        Label(new Rect(w-285,20,266,25),"80 km/h   /   STOP ON RED",13,gold);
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
        float age=Time.time-pingStart;
        if(age<1){
            float radius=Mathf.Min(16,age*42);
            var centre=c+Relative(sub,origin)*.5f;
            for(int j=0;j<24;j++){
                Vector2 Ring(float a)=>centre+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*radius;
                Line(Ring(j*Mathf.PI/12),Ring((j+1)*Mathf.PI/12),2,new Color(.4f,1,1,1-age));
            }
        }
        bool imminent=false;
        foreach(var shark in sharks)
            if(shark && shark.Charging && (shark.transform.position-sub.position).sqrMagnitude<=32*32)imminent=true;
        var cue=age<2 && repelled>0?"Attack repelled":ChargeTime>0?"Recharge   "+Mathf.CeilToInt(ChargeTime)+" s":
            imminent?"[B / RB]  Repel now":"[B / RB]  Pulse   32 m";
        Fill(new Rect(x,y-27,194,27),panel);
        Label(new Rect(x,y-27,194,24),"SONAR    /    150 m",13,aqua);
        Label(new Rect(x,y,194,24),cue,12,imminent?gold:aqua);
        Label(new Rect(c.x-8,c.y-10,16,20),"^",19,Color.white);
        foreach(var shark in sharks)
        {
            if(!shark || !shark.isActiveAndEnabled)continue;
            var p=Relative(sub,shark.transform.position);
            var point=c+Vector2.ClampMagnitude(p*.5f,75);
            if(shark.Charging){
                float side=9+Mathf.Sin(Time.time*11)*2;
                Fill(new Rect(point.x-side*.5f,point.y-side*.5f,side,side),gold);
            }
            Fill(new Rect(point.x-3,point.y-3,6,6),p.magnitude>150?new Color(1,.43f,.28f,.47f):new Color(1,.29f,.22f));
        }
        var d=c+Vector2.ClampMagnitude(Relative(sub,dock)*.5f,75);
        Label(new Rect(d.x-9,d.y-11,18,22),"B",16,aqua);
        Label(new Rect(x,y+185,194,23),$"BASE  {Vector3.Distance(sub.position,dock):0} m   /   RED: SHARK",11,dim);
    }
}
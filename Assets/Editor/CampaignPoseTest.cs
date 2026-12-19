using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Batch Play Mode only. Run on a disposable project copy with separate player preferences.
[InitializeOnLoad]
public static class CampaignPoseTest
{
    const string State = "Campaign.Pose";
    const int Apartment = 2;
    static Keyboard keyboard;
    static int failures;
    static bool busy;
    static double deadline;
    static CampaignPoseTest() { if (Application.isBatchMode) EditorApplication.update += Tick; }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new System.InvalidOperationException("Batch mode only");
        EditorSceneManager.OpenScene(EditorBuildSettings.scenes[Apartment].path);
        SessionState.SetBool(State,true);
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!SessionState.GetBool(State,false) || !EditorApplication.isPlaying || Time.frameCount < 4) return;
        if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 240;
        if (EditorApplication.timeSinceStartup > deadline) { Debug.LogError("Motion timeout"); EditorApplication.Exit(2); return; }
        if (busy || SceneManager.GetActiveScene().buildIndex != Apartment) return;
        var actor = Object.FindFirstObjectByType<Movement>();
        if (!actor || !actor.View) return;
        busy = true;
        actor.StartCoroutine(Measure(actor));
    }

    static IEnumerator Measure(Movement actor)
    {
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard ??= InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        yield return new WaitForSeconds(.65f);
        var cam = actor.View;
        Time.captureDeltaTime=1f/60;
        var body=actor.GetComponent<Rigidbody>();
        var all=cam.GetComponentsInChildren<Transform>();
        var left=all.First(t=>t.name=="Hand_1.L");
        var phalanges=left.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Finger_") && t.childCount>0).ToArray();
        var mug=Object.FindObjectsByType<HandlingProp>(FindObjectsSortMode.None).First(p=>p.name=="Mug");
        void Aim(float pitch,float yaw)
        {
            foreach(var axis in new[]{"rotX","rotY"})
                typeof(Movement).GetField(axis,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(actor,axis=="rotX"?pitch:yaw);
        }
        void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        void Capture(string name)
        {
            var surface=RenderTexture.GetTemporary(1280,720,24);
            var active=RenderTexture.active;
            cam.targetTexture=surface;cam.Render();cam.targetTexture=null;
            RenderTexture.active=surface;
            var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
            frame.ReadPixels(new Rect(0,0,1280,720),0,0);
            frame.Apply();
            System.IO.File.WriteAllBytes("Library/"+name+".png",frame.EncodeToPNG());
            RenderTexture.active=active;
            Object.Destroy(frame);
            RenderTexture.ReleaseTemporary(surface);
        }
        Debug.Log("HEIGHT "+(cam.transform.position.y-body.position.y)+" spawn "+body.position+" cup "+mug.transform.position);
        var angles=Quaternion.LookRotation(mug.transform.position-cam.transform.position).eulerAngles;
        Aim(angles.x,angles.y);
        yield return null;yield return null;
        var open=phalanges.Select(t=>t.localRotation).ToArray();
        float height=cam.transform.position.y-body.position.y;
        if(height<2.35f || height>2.65f)failures++;
        Keys(Key.G);yield return null;Keys();
        yield return new WaitForSeconds(.85f);
        Debug.Log("GRIP "+mug.Held+" center "+cam.transform.InverseTransformPoint(mug.transform.position)+" wrist "+cam.transform.InverseTransformPoint(left.position));
        if(!mug.Held) failures++;
        var moved=phalanges.Where((t,i)=>Quaternion.Angle(open[i],t.localRotation)>8).Count();
        Debug.Log("JOINTS moved "+moved+" of "+phalanges.Length);
        if(moved<5)failures++;
        void Contact(){
            var radial=left.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(".L_end")).Select(t=>Mathf.RoundToInt((Vector3.ProjectOnPlane(t.position-mug.GripCenter,mug.transform.up).magnitude-mug.Size.z*.5f)*1000)).ToArray();
            if(radial.Length!=5 || radial.Any(mm=>mm<0 || mm>20))failures++;
            // Test the deformed vertices near the five fingertips, not just the skeleton.
            var tips=left.GetComponentsInChildren<Transform>().Where(t=>t.name.EndsWith(".L_end")).ToArray();
            var nearest=Enumerable.Repeat(float.PositiveInfinity,tips.Length).ToArray();
            var skin=new Mesh();
            foreach(var renderer in cam.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(!renderer.enabled)continue;
                renderer.BakeMesh(skin);
                var origin=renderer.transform;
                foreach(var vertex in skin.vertices)
                {
                    Vector3 world=origin.position+origin.rotation*vertex;
                    var rel=world-mug.GripCenter;
                    if(Mathf.Abs(Vector3.Dot(rel,mug.transform.up))>mug.Size.y*.45f)continue;
                    float gap=Vector3.ProjectOnPlane(rel,mug.transform.up).magnitude-mug.Size.z*.5f;
                    for(int i=0;i<tips.Length;i++)
                        if((world-tips[i].position).sqrMagnitude<.019f*.019f)nearest[i]=Mathf.Min(nearest[i],gap);
                }
            }
            Object.Destroy(skin);
            if(nearest.Any(gap=>Mathf.Abs(gap)>.005f))failures++;
            Debug.Log("SKIN nearest mm "+string.Join(",",nearest.Select(n=>n<1 ? Mathf.RoundToInt(n*1000):999)));
            Debug.Log("CONTACT finger pads mm "+string.Join(",",radial)+" size "+mug.Size.ToString("F4")+" axis offset "+mug.AxisOffset.ToString("F4"));
        }
        Contact();
        Capture("CupGrip");
        var before=mug.transform.rotation;
        Keys(Key.X);yield return new WaitForSeconds(.52f);Keys();
        yield return new WaitForSeconds(.3f);
        if(Quaternion.Angle(before,mug.transform.rotation)<22)failures++;
        before=mug.transform.rotation;
        Contact();Capture("CupTurn");
        Keys(Key.V);yield return new WaitForSeconds(.47f);Keys();
        yield return new WaitForSeconds(.22f);Contact();
        if(Quaternion.Angle(before,mug.transform.rotation)<12)failures++;
        Capture("CupTilt");
        Keys(Key.G);yield return null;Keys();yield return null;
        if(mug.Held || !mug.Body.useGravity)failures++;
        body.position=new Vector3(14.55f,.05f,-5.84f);body.linearVelocity=Vector3.zero;
        Aim(28,90);
        yield return new WaitForSeconds(.42f);

        var path=new[]{new Vector3(14.65f,.44f,-9.34f),new Vector3(19.88f,-2.39f,-9.34f),new Vector3(19.88f,-2.39f,-11.43f),
          new Vector3(14.8f,-5.13f,-11.43f),new Vector3(14.8f,-5.13f,-9.34f),
          new Vector3(19.88f,-7.96f,-9.34f),new Vector3(19.88f,-7.96f,-11.43f),
          new Vector3(14.8f,-10.63f,-11.43f),new Vector3(14.8f,-10.63f,-9.34f),
          new Vector3(19.88f,-13.46f,-9.34f),new Vector3(19.88f,-13.46f,-11.43f),
          new Vector3(14.8f,-16.42f,-11.43f)};
        var route=path.Concat(path.Reverse().Skip(1)).Append(new Vector3(14.65f,-.13f,-5.84f));
        int leg=0;
        foreach(var goal in route)
        {
            float until=Time.time+4;
            int frames=0;
            while(Time.time<until)
            {
                var delta=Vector3.ProjectOnPlane(goal-body.position,Vector3.up);
                if(delta.magnitude<.38f) break;
                Aim(leg<12?25:-19,Quaternion.LookRotation(delta).eulerAngles.y);
                Keys(Key.W);
                yield return null;
                if(++frames==36 && leg==1) Capture("OnStairs");
            }
            Keys();
            yield return new WaitForSeconds(.35f);
            Debug.Log("STAIR "+leg+" goal "+goal+" reached "+body.position+" height "+(cam.transform.position.y-body.position.y));
            if(Vector3.Distance(body.position,goal)>.66f){failures++;break;}
            if(leg==0){Aim(36,90);yield return null;yield return null;Capture("TopStairs");}
            leg++;
        }
        Capture("StairEnd");
        // Verify a live hinge with the real input path and the moving latch.
        var door=Object.FindObjectsByType<OpenDoor>(FindObjectsSortMode.None)
            .OrderBy(t=>Vector3.Distance(t.transform.position,new Vector3(17,.11f,11.56f))).First();
        body.position=door.transform.position+Vector3.right*.84f+Vector3.up*.03f;
        body.linearVelocity=Vector3.zero;
        var latch=door.transform.TransformPoint(new Vector3(.422f,5.368f,-.68f));
        yield return new WaitForSeconds(.45f);
        angles=Quaternion.LookRotation(latch-cam.transform.position).eulerAngles;
        Aim(angles.x,angles.y);
        yield return new WaitForSeconds(.25f);
        var finger=all.First(t=>t.name=="Finger_3_1.R");
        Vector3 idle=cam.transform.InverseTransformPoint(finger.position);
        Keys(Key.E);
        yield return new WaitForSeconds(.28f);
        Keys();
        float advance=Vector3.Distance(idle,cam.transform.InverseTransformPoint(finger.position));
        Debug.Log("DOOR "+door.name+" opened "+door.IsOpen+" reach "+advance+" latch "+latch+" hand "+finger.position);
        var rail=cam.transform.Find("Latch grip");
        if(rail)Debug.Log("LATCH "+rail.position+" axis "+rail.up+" gap "+Vector3.Distance(finger.position,rail.position));
        if(!door.IsOpen || !rail || advance<.045f || Vector3.Distance(finger.position,rail.position)>.09f)failures++;
        bool touchesBar=false;
        foreach(var f in door.GetComponentInChildren<Animator>().GetComponentsInChildren<MeshFilter>())
        {
            using var geometry=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(f.sharedMesh);
            using var points=new Unity.Collections.NativeArray<Vector3>(geometry[0].vertexCount,Unity.Collections.Allocator.Temp);
            geometry[0].GetVertices(points);
            var gripSamples=points.ToArray().Select(v=>door.transform.InverseTransformPoint(f.transform.TransformPoint(v))).Where(v=>v.y>5.29f && v.y<5.44f).ToArray();
            if(gripSamples.Length==0 || !rail)continue;
            var center=door.transform.InverseTransformPoint(rail.position);
            var outer=gripSamples.Max(p=>p.x);
            var error=Mathf.Abs(outer-center.x-.064f);
            if(error<.012f)touchesBar=true;
            Debug.Log("BAR "+f.name+" expected outside "+(center.x+.064f)+" mesh outside "+outer);
        }
        if(!touchesBar)failures++;
        Capture("DoorReach");
        yield return new WaitForSeconds(.65f);
        var hinge=door.GetComponentInChildren<Animator>();
        if(hinge.speed<=0 || Quaternion.Angle(Quaternion.identity,hinge.transform.localRotation)<10)failures++;
        Debug.Log("DOOR ROTATION "+hinge.transform.localEulerAngles);
        Debug.Log("POSE END "+failures);
        SessionState.SetBool(State,false);
        EditorApplication.Exit(failures==0 ? 0 : 1);
    }
}

using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;

// Batch Play Mode only. Run on a disposable project copy with separate player preferences.
[InitializeOnLoad]
public static class CampaignMotionTest
{
    const string State = "Campaign.Motion";
    static readonly int[] Levels = {2,3,4,6,8,11};
    static Keyboard keyboard;
    static int index, failures;
    static bool busy;
    static double deadline;
    static CampaignMotionTest() { if (Application.isBatchMode) EditorApplication.update += Tick; }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new System.InvalidOperationException("Batch mode only");
        foreach(var path in new[]{"WaterWorks/Shaders/Volumetric_Water","GI/Resources/Shaders/Apply/ProbesIntegrate",
            "GI/Resources/Shaders/Apply/ProbesDeferred","GI/Resources/Shaders/Apply/ProbesForward",
            "GI/Resources/Shaders/Universal/LitGI","Everywhere/Resources/AtmosphereMotes"})
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/"+path+".shader");
            if(!shader || ShaderUtil.ShaderHasError(shader))throw new System.Exception("Import failed for "+path);
            Debug.Log("CHECKED shader "+path);
        }
        EditorSceneManager.OpenScene(EditorBuildSettings.scenes[Levels[0]].path);
        SessionState.SetBool(State,true);
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!SessionState.GetBool(State,false) || !EditorApplication.isPlaying || Time.frameCount < 4) return;
        if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 240;
        if (EditorApplication.timeSinceStartup > deadline) { Debug.LogError("Motion timeout"); EditorApplication.Exit(2); return; }
        if (busy || SceneManager.GetActiveScene().buildIndex != Levels[index]) return;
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
        var joints = cam.GetComponentsInChildren<Transform>().Where(t=>t.name=="Finger_3_1.L" || t.name=="Finger_3_1.R").ToArray();
        var meshes = cam.GetComponentsInChildren<SkinnedMeshRenderer>();
        var timer = System.Diagnostics.Stopwatch.StartNew();
        var surface = RenderTexture.GetTemporary(1280,720,24);
        var renderTime = new System.Diagnostics.Stopwatch();
        var old = cam.targetTexture;
        Time.captureDeltaTime=1f/60f;
        int outside = 0, moving = 0;
        float minY=1, maxSpeed=0;
        float startStride=actor.StridePhase;
        int contacts=0;
        void CountStride(Vector3 point,float radius){contacts++;}
        actor.Footfall+=CountStride;
        var rb = actor.GetComponent<Rigidbody>();
        for(int i=0;i<60;i++)
        {
            if(i%20==0) InputSystem.QueueStateEvent(keyboard, i==0 ? new KeyboardState(Key.W) :
                i==20 ? new KeyboardState(Key.S, Key.LeftShift) : new KeyboardState(Key.W,Key.LeftCtrl));
            yield return null;
            var speed=Vector3.ProjectOnPlane(rb.linearVelocity,Vector3.up).magnitude;
            maxSpeed = Mathf.Max(maxSpeed,speed);
            if(speed>.1f) moving++;
            bool visible = joints.Length==2 && meshes.Any(r=>r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff);
            foreach (var joint in joints)
            {
                var p = cam.WorldToViewportPoint(joint.position);
                minY = Mathf.Min(p.y,minY);
                visible &= joint.gameObject.activeInHierarchy && p.x>.01f && p.x<.99f && p.y>.01f && p.y<.99f && p.z>cam.nearClipPlane;
            }
            if(!visible) outside++;
            if (i%10 == 9)
            {
                cam.targetTexture = surface;
                renderTime.Start();
                cam.Render();
                renderTime.Stop();
                cam.targetTexture = old;
                if(i==39)
                {
                    var previous=RenderTexture.active;
                    RenderTexture.active=surface;
                    var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
                    frame.ReadPixels(new Rect(0,0,1280,720),0,0);
                    frame.Apply();
                    System.IO.File.WriteAllBytes("Library/Stride-"+actor.gameObject.scene.name+".png",frame.EncodeToPNG());
                    RenderTexture.active=previous;
                    Object.Destroy(frame);
                }
            }
        }
        timer.Stop();
        actor.Footfall-=CountStride;
        if(!float.IsFinite(actor.StridePhase) || (moving>30 && actor.StridePhase==startStride)){
            Debug.LogError("No gait progression in "+actor.gameObject.scene.name);
            failures++;
        }
        Debug.Log($"GAIT {actor.gameObject.scene.name} contacts={contacts} phase={actor.StridePhase:F2}");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        var pitch=typeof(Movement).GetField("rotX",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        pitch.SetValue(actor,79f);
        yield return new WaitForSeconds(.72f);
        var uniform=Object.FindFirstObjectByType<FieldBody>();
        var art=Resources.Load<CampaignArt>("CampaignArt");
        Texture[] HandMaps()=>meshes.SelectMany(m=>m.sharedMaterials)
            .Where(m=>m && m.HasProperty("_BaseMap")).Select(m=>m.GetTexture("_BaseMap")).ToArray();
        if(uniform && actor.gameObject.scene.name=="TheLand_Scene"){
            uniform.Dress(false);
            var bare=HandMaps();
            if(bare.Count(m=>m==art.armAlbedo)<2 || bare.Contains(art.handAlbedo)){
                Debug.LogError("Missing bare skin or glove visible before dressing");
                failures++;
            }
            uniform.Dress(true);
        }
        var maps=HandMaps();
        Debug.Log("HAND MAPS "+string.Join(", ",maps.Select(m=>m ? m.name : "-")));
        if(!maps.Contains(art.handAlbedo) || !maps.Contains(art.armAlbedo))failures++;
        if(uniform && actor.gameObject.scene.name=="TheLand_Scene")uniform.Dress(false);
        var room=Object.FindFirstObjectByType<CampaignInteriors>();
        if(!uniform || !room || room.Pieces==0 || !art.airborne || !art.condensation || art.equipment.Any(t=>!t))failures++;
        var boots=uniform.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Boot ")).ToArray();
        if(boots.Length!=2)failures++;
        var details=room.transform.Find("Environmental detail");
        var invalid=details.GetComponentsInChildren<MeshRenderer>().Count(r=>r.sharedMaterials.Any(m=>!m || !m.shader.isSupported || m.shader.name.Contains("Error") || m.shader.name=="Standard"));
        Debug.Log($"BODY {actor.gameObject.scene.name} boots={boots.Length} pieces={room.Pieces} invalid={invalid} camera={cam.transform.position} feet={rb.position}");
        if(invalid>0)failures++;
        var survey=new GameObject("Detail inspection").AddComponent<Camera>();
        survey.CopyFrom(cam);
        survey.enabled=false;
        for(int pose=0;pose<(details.childCount>0?4:3);pose++)
        {
            if(pose==1 || pose==2)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(pose==1?Key.W:Key.LeftCtrl));
                yield return new WaitForSeconds(pose==1?.25f:.58f);
            }
            var lens=cam;
            if(pose==3)
            {
                lens=survey;
                var target=details.GetChild(0);
                if(index==0)target=details.Find("Phone") ?? target;
                if(index==1)target=details.Find("StreetClock") ?? target;
                if(index==4)target=details.Find("Monitor") ?? target;
                var bounds=target.GetComponentInChildren<MeshRenderer>().bounds;
                foreach(var renderer in target.GetComponentsInChildren<MeshRenderer>())bounds.Encapsulate(renderer.bounds);
                var center=bounds.center;
                float distance=index==1?4.7f:Mathf.Clamp(bounds.size.magnitude*1.35f,1.27f,2.25f);
                for(int attempt=0;attempt<8;attempt++)
                {
                    var offset=Quaternion.Euler(0,(index==1?-119:index==4?target.eulerAngles.y:0)+attempt*45,0)*new Vector3(.26f,index==0?.73f:index==1?0:.36f,1f)*distance;
                    if(Physics.Linecast(center,center+offset,~0,QueryTriggerInteraction.Ignore))continue;
                    survey.transform.position=center+offset;
                    break;
                }
                survey.transform.LookAt(center);
            }
            else if(pose==0 && boots.Any(t=>cam.WorldToViewportPoint(t.position+t.forward*.16f).z<=0))failures++;
            lens.targetTexture=surface;lens.Render();lens.targetTexture=old;
            var active=RenderTexture.active;
            RenderTexture.active=surface;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,720),0,0);
            image.Apply();
            System.IO.File.WriteAllBytes("Library/Body"+pose+"-"+actor.gameObject.scene.name+".png",image.EncodeToPNG());
            RenderTexture.active=active;
            Object.Destroy(image);
        }
        Object.Destroy(survey.gameObject);
        Time.captureDeltaTime=0;
        RenderTexture.ReleaseTemporary(surface);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        Debug.Log($"MOTION {actor.gameObject.scene.name} joints={joints.Length} outside={outside}/60 minY={minY:F3} moving={moving} topSpeed={maxSpeed:F2} renderMs={renderTime.Elapsed.TotalMilliseconds/6:F2} meanMs={timer.Elapsed.TotalMilliseconds/60:F2} allocatedMiB={Profiler.GetTotalAllocatedMemoryLong()/1048576}");
        if(outside>0 || moving<5) failures++;
        yield return null;
        if(++index==Levels.Length)
        {
            SessionState.SetBool(State,false);
            EditorApplication.Exit(failures==0 ? 0 : 1);
            yield break;
        }
        SceneManager.LoadSceneAsync(Levels[index]);
        busy=false;
    }
}

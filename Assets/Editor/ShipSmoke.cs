using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.Reflection;
using System.Collections;
using System.Linq;
[InitializeOnLoad]
public static class ShipSmoke
{
 const string Scene="Assets/Game/3_Act(The-space)/Scenes/SpaceShipHorrorStart_Scene.unity";
 const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static FieldInfo Field(string name)=>typeof(ShipChapter).GetField(name,Flags);
 static object Read(ShipChapter c,string name)=>Field(name).GetValue(c);
 static object Invoke(ShipChapter c,string method,params object[] args)=>typeof(ShipChapter).GetMethod(method,Flags).Invoke(c,args);
 static ShipSmoke(){if(!Application.isBatchMode)return;Application.logMessageReceived+=(m,t,l)=>{if(SessionState.GetInt("shipSmoke",0)>0 && l==LogType.Exception){System.IO.File.WriteAllText("Library/ship-exception.txt",m+"\n"+t);SessionState.SetInt("shipSmoke",0);EditorApplication.Exit(2);}};EditorApplication.update+=Tick;}
 public static void Run(){
 if(!Application.isBatchMode)throw new System.InvalidOperationException("For isolated batch tests only.");
 // Test with the campaign scene list.
 EditorSceneManager.OpenScene(Scene);
 SessionState.SetInt("shipSmoke",1);EditorApplication.isPlaying=true;
 }
 static void Require(bool condition,string why){if(!condition)throw new Exception(why);}
 static void Shot(ShipChapter chapter,Vector3 position,Vector3 aim,string file){
 var src=(Camera)Read(chapter,"eyes");
 var cam=new GameObject("QA camera").AddComponent<Camera>();
 cam.CopyFrom(src);cam.enabled=false;
 var settings=src.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
 if(settings)EditorUtility.CopySerialized(settings,cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>());
 cam.transform.SetPositionAndRotation(position,Quaternion.LookRotation(aim-position));
 var rt=RenderTexture.GetTemporary(1280,720,24);
 var old=RenderTexture.active;cam.targetTexture=rt;cam.Render();
 RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
 tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
 System.IO.File.WriteAllBytes("Library/"+file+".png",tex.EncodeToPNG());
 if(file=="equipped-arms"){
 var method=typeof(HandleUtility).GetMethod("IntersectRayMesh",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
 foreach(var uv in new[]{new Vector2(.86f,.5f),new Vector2(.25f,.18f),new Vector2(.86f,.18f),new Vector2(.12f,.36f)}){
 var ray=cam.ViewportPointToRay(uv);float best=500;string message="sky";
 foreach(var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)){
 var rr=mf.GetComponent<Renderer>();if(!rr||!rr.enabled||rr.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly||!rr.bounds.IntersectRay(ray)||!mf.sharedMesh)continue;
 object[] args={ray,mf.sharedMesh,mf.transform.localToWorldMatrix,new RaycastHit()};if(!(bool)method.Invoke(null,args))continue;var h=(RaycastHit)args[3];if(h.distance>=best)continue;best=h.distance;message=mf.name+" / "+string.Join(",",rr.sharedMaterials.Select(m=>m?m.name+"="+m.shader.name:"NULL"));
 }Debug.Log("SHIP PIXEL "+uv+" "+message);}
 }
 cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
 UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(cam.gameObject);
 }
 static void InventoryArt(ShipChapter c){
 var gear=typeof(ShipChapter).GetNestedType("Gear",BindingFlags.NonPublic);
 var atlas=new Texture2D(576,64,TextureFormat.RGBA32,false);
 var rt=RenderTexture.GetTemporary(64,64,24,RenderTextureFormat.ARGB32);
 var head=new GameObject("Icon studio").AddComponent<Camera>();head.enabled=false;head.orthographic=true;
 head.clearFlags=CameraClearFlags.SolidColor;head.backgroundColor=Color.clear;head.cullingMask=1<<30;head.targetTexture=rt;
 var lamp=new GameObject("Softbox").AddComponent<Light>();lamp.type=LightType.Directional;lamp.intensity=2;lamp.cullingMask=1<<30;lamp.transform.rotation=Quaternion.Euler(38,-32,0);
 var old=RenderTexture.active;
 for(int i=0;i<9;i++){
 var t=(Transform)Invoke(c,"MakeGear",Enum.ToObject(gear,i),new Vector3(30000,200,0));
 foreach(var node in t.GetComponentsInChildren<Transform>())node.gameObject.layer=30;
 var meshes=t.GetComponentsInChildren<Renderer>();var b=meshes[0].bounds;foreach(var r in meshes)b.Encapsulate(r.bounds);
 head.transform.position=b.center+new Vector3(.65f,.85f,.95f);head.transform.LookAt(b.center);
 head.orthographicSize=Mathf.Max(b.size.x,b.size.y,b.size.z)*.67f;
 head.Render();RenderTexture.active=rt;atlas.ReadPixels(new Rect(0,0,64,64),64*i,0);t.gameObject.SetActive(false);UnityEngine.Object.Destroy(t.gameObject);
 }
 atlas.Apply();System.IO.File.WriteAllBytes("Library/ship-inventory.png",atlas.EncodeToPNG());RenderTexture.active=old;head.targetTexture=null;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(head.gameObject);UnityEngine.Object.Destroy(lamp.gameObject);
 }
 static void RepairChecks(ShipChapter c){
 var eye=((Camera)Read(c,"eyes")).transform;var pos=eye.position;var rot=eye.rotation;
 var stations=(IDictionary)Read(c,"workstations");
 foreach(var id in new[]{"Coolant","Isolation","Bus","Radio"}){
 var fault=Enum.Parse(Field("fault").FieldType,id);Field("fault").SetValue(c,fault);
 var station=(Transform)stations[fault];var center=station.position+Vector3.up*1.3f;
 eye.SetPositionAndRotation(center+station.forward*.85f,Quaternion.LookRotation(-station.forward));
 Require((bool)Invoke(c,"NearConsole",station),"unreachable station "+id);
 if(id=="Coolant"){Invoke(c,"UseWorkstation",station,2f,true,true,false,0);Invoke(c,"UseWorkstation",station,.02f,false,false,true,0);}
 if(id=="Isolation")Invoke(c,"UseWorkstation",station,2.41f,true,true,false,0);
 if(id=="Bus")foreach(int key in new[]{2,1,3})Invoke(c,"UseWorkstation",station,.02f,false,false,false,key);
 if(id=="Radio"){Invoke(c,"UseWorkstation",station,.02f,true,true,false,0);Field("radioDial").SetValue(c,.73f);Invoke(c,"ConfirmFrequency");}
 Require(Read(c,"fault").ToString()=="None","station unfinished "+id);
 }
 eye.SetPositionAndRotation(pos,rot);Debug.Log("SHIP OPS: four station interactions completed");
 }
 static IEnumerator Interactions(ShipChapter c,item torch,item[] meds){
 var bag=(inventory)Read(c,"bag");
 var keys=typeof(inventory).GetField("cci",Flags|BindingFlags.Public);
 var eye=(Camera)Read(c,"eyes");
 var actor=(Movement)Read(c,"player");
 var stalk=(ShipStalker)Read(c,"stalker");
 stalk.Show(new Vector3(88,0,-4),4);
 var paw=stalk.Adult.GetComponentsInChildren<Transform>().First(t=>t.name=="DEF-foot.L");
 foreach(var action in new[]{"walk","run"}){
 stalk.Adult.Play(action);yield return new WaitForSeconds(.25f);
 var last=paw.position;float motion=0;
 for(int k=0;k<8;k++){yield return null;motion+=Vector3.Distance(last,paw.position);last=paw.position;}
 Require(motion>.015f,"static legs during "+action);Debug.Log("SHIP TEST "+action+" foot travelled "+motion);
 }
 stalk.Vanish();
 Require(((Texture2D)Read(c,"gearIcons")).width==576,"atlas width");
 var errors=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.enabled && r.sharedMaterials.Any(m=>!m||!m.shader||!m.shader.isSupported||m.shader.name.Contains("Error"))).GroupBy(r=>r.name).Select(g=>g.Key+" x"+g.Count());
 Debug.Log("SHIP MATERIALS "+string.Join(", ",errors));
 Require(((IList)Read(c,"videoViews")).Count==28,"CCTV coverage");
 Require(((IList)Read(c,"hatches")).Count==6,"corridor doors");
 var faults=new System.Collections.Generic.HashSet<string>();
 for(int i=0;i<5;i++){Invoke(c,"NextFault");faults.Add(Read(c,"fault").ToString());}
 Require(faults.Count==5,"incident shuffle");Invoke(c,"FixedIncident");
 var mode=Field("console").FieldType;
 Invoke(c,"EnterConsole",Enum.Parse(mode,"Radar"));
 Field("craft").SetValue(c,new Vector2(.5f,.5f));
 ((IList)Read(c,"rocks")).Add(new Vector2(.5f,.5f));
 Invoke(c,"RadarStep",0f);Require(Read(c,"fault").ToString()=="Leak","meteor impact did not cause breach");
 Invoke(c,"EnterConsole",Enum.Parse(mode,"EVA"));Field("previousGravity").SetValue(c,true);Field("previousContacts").SetValue(c,true);
 Field("suitAir").SetValue(c,42f);var anchor=(Vector3)Read(c,"tether");
 eye.transform.position=anchor+Vector3.left*35;Invoke(c,"Spacewalk",.1f);
 Require(Vector3.Distance(anchor,eye.transform.position)<=10.001f,"tether exceeded ten metres");Invoke(c,"LeaveConsole");Invoke(c,"FixedIncident");
 Invoke(c,"EnterConsole",Enum.Parse(mode,"Cameras"));Invoke(c,"OperationsUpdate");Invoke(c,"LeaveConsole");
 Invoke(c,"BeginPulse");
 for(int n=0;n<3;n++){
 float left=(float)Read(c,"pulseWait")+(float)Read(c,"pulseDuration"),right=(float)Read(c,"rightDelay")+(float)Read(c,"rightDuration");
 Invoke(c,"JudgePulse",Math.Min(left,right),left<=right,right<=left);
 if(left!=right)Invoke(c,"JudgePulse",Math.Abs(left-right),left>right,right>left);
 }
 Require(Read(c,"console").ToString()=="Deck","heartbeat completion");
 Debug.Log("SHIP OPS: meteor breach, CCTV connection, tether and return tested");
 Debug.Log("SHIP OPS: doors, 28 cameras and five faults loaded");
 RepairChecks(c);
 var oldPosition=actor.transform.position;
 var oldView=eye.transform.rotation;
 var oldEye=eye.transform.position;
 var wheel=(Transform)Read(c,"valve");
 var startRotation=wheel.localRotation;
 Field("busy").SetValue(c,true);
 Invoke(c,"LockPlayer");
 eye.transform.position=wheel.position+Vector3.forward*1.1f;
 eye.transform.LookAt(wheel);
 var sequence=(IEnumerator)Invoke(c,"TurnPressureWheel");
 int captured=0;
 while(sequence.MoveNext()){
     yield return null;
     if((float)Read(c,"wheelWeight")<.99f)continue;
     var grips=(Transform[])Read(c,"wheelGrips");
     for(int h=0;h<2;h++){
         string bone=h==0?"Finger_3_1.L":"Finger_3_1.R";
         var knuckle=eye.GetComponentsInChildren<Transform>().First(t=>t.name==bone);
         Require(Vector3.Distance(knuckle.position,grips[h].position)<.092f,"valve out of reach "+bone);
     }
     if(++captured==6)Shot(c,eye.transform.position,wheel.position,"PressureGrip");
 }
 Require(captured>0 && Quaternion.Angle(wheel.localRotation,Quaternion.Euler(0,0,270))<.1f,"wheel stroke");
 Invoke(c,"SetPressure",startRotation.eulerAngles.z);
 eye.transform.SetPositionAndRotation(oldEye,oldView);
 Invoke(c,"UnlockPlayer",oldPosition);
 Field("busy").SetValue(c,false);
 Debug.Log("SHIP WHEEL: two hands and six strokes passed");
 var baseline=actor.walkSpeed;
 var script=Field("beat");script.SetValue(c,Enum.Parse(script.FieldType,"Parts"));
 Invoke(c,"Store",torch);
 var st=(item[])Read(c,"storage");Require(st.Length==7,"seven pack slots");
 int from=bag.ininv(torch);Invoke(c,"Transfer",from,bag.inv.Length+6);Require(st[6]==torch && bag.ininv(torch)<0,"stash");
 Invoke(c,"Transfer",bag.inv.Length+6,from);Require(bag.inv[from]==torch && !st[6],"retrieve");
 Invoke(c,"DropGear",torch);Require(torch.gameObject.activeSelf && bag.ininv(torch)<0,"drop to deck");
 Invoke(c,"Store",torch);
 Field("ownsPack").SetValue(c,true);Invoke(c,"TogglePack",true);Require((bool)Read(c,"packOpen"),"open backpack");Invoke(c,"TogglePack",false);
 Field("offHand").SetValue(c,torch);Invoke(c,"LateUpdate");Require(((Transform)Read(c,"heldTorch")).gameObject.activeSelf,"left hand flashlight");Field("offHand").SetValue(c,null);
 Debug.Log("SHIP PACK: seventh slot, drop, re-equip, open and close, left hand passed");

 Invoke(c,"UseSelectedItem");Invoke(c,"SuitUpdate");
 Require(((Light)Read(c,"torch")).enabled,"selected flashlight did not switch on");
 Invoke(c,"LateUpdate");Shot(c,eye.transform.position,eye.transform.position+eye.transform.forward,"equipped-arms");
 Shot(c,new Vector3(48,1.55f,-18),new Vector3(48,1.55f,28),"plated-corridor");
 var ventRoot=(Transform)Read(c,"ventNetwork");
 var duct=ventRoot.GetComponentsInChildren<Renderer>().First(r=>r.name.EndsWith("| floor") && r.bounds.size.z>8 && r.bounds.size.x<6);
 var physicsBody=actor.GetComponent<Rigidbody>();var originalBody=physicsBody.position;var ep=eye.transform.position;var er=eye.transform.rotation;
 var ductPos=duct.bounds.center+Vector3.right*(duct.bounds.extents.x-.48f);ductPos.y=duct.bounds.max.y+.05f;
 physicsBody.position=ductPos;actor.transform.position=ductPos;eye.transform.SetPositionAndRotation(ductPos+Vector3.up*.85f,Quaternion.identity);
 for(int warm=0;warm<100;warm++)Invoke(c,"LateUpdate");
 var rigs=(Array)Read(c,"arms");var arm=rigs.GetValue(1);
 Require((float)arm.GetType().GetField("brace").GetValue(arm)>.9f,"crawl pose");
 Shot(c,eye.transform.position,eye.transform.position+eye.transform.forward,"duct-hands");
 physicsBody.position=originalBody;actor.transform.position=originalBody;eye.transform.SetPositionAndRotation(ep,er);
 Debug.Log("SHIP CRAWL: duct brace active");
 Debug.Log("DECK CHECK "+UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Count(m=>m.name.StartsWith("Deck ")&&m.sharedMesh && m.sharedMesh.name.StartsWith("Deck ")));
 Invoke(c,"Store",meds[0]);Invoke(c,"Store",meds[1]);keys.SetValue(bag,1);
 yield return null;
 Require(!((Light)Read(c,"torch")).enabled,"unequipped flashlight stayed on");
 Invoke(c,"Hit");Invoke(c,"Hit");
 yield return null;
 Require(((AudioLowPassFilter)Read(c,"low")).enabled && actor.walkSpeed<baseline,"critical effects");
 yield return (IEnumerator)Invoke(c,"DressWound");yield return null;
 Require((int)Read(c,"wounds")==1 && bag.SelectedItem.amount==1 && !((AudioLowPassFilter)Read(c,"low")).enabled,"bandage stack and audio recovery");
 var points=(IEnumerable)Read(c,"points");
 foreach(bool drum in new[]{true,false}){
 var hide=points.Cast<object>().First(x=>x.GetType().GetField("use").GetValue(x).ToString()=="Hide" &&
 (((Transform)x.GetType().GetField("t").GetValue(x)).GetComponent<CapsuleCollider>()!=null)==drum);
 var t=(Transform)hide.GetType().GetField("t").GetValue(hide);
 actor.transform.position=t.position+t.forward*1.25f;actor.transform.rotation=Quaternion.LookRotation(-t.forward);
 yield return null;
 yield return (IEnumerator)Invoke(c,"MoveThroughCover",hide,true);
 Require((bool)Read(c,"hidden"),"cover entry");
 if(drum)Require(t.Find("Lid hinge") && ((System.Collections.Generic.HashSet<Transform>)Read(c,"openedDrums")).Count==1,"first barrel seal");
 yield return (IEnumerator)Invoke(c,"MoveThroughCover",hide,false);
 Require(!(bool)Read(c,"hidden") && actor.enabled,"cover exit");
 }
 Debug.Log("SHIP TEST flashlight, hands, stacked bandages, critical effects and both covers passed");
 Field("wounds").SetValue(c,0);
 c.StartCoroutine((IEnumerator)Invoke(c,"Failure"));SessionState.SetInt("shipSmoke",2);
 }
 static void Tick()
 {
 int phase=SessionState.GetInt("shipSmoke",0);
 if(phase==0 || !EditorApplication.isPlaying || !Application.isPlaying)return;
 try{
 var chapter=UnityEngine.Object.FindFirstObjectByType<ShipChapter>();
 if(!chapter || Read(chapter,"effects")==null)return;
 var monster=(ShipStalker)Read(chapter,"stalker");
 if(!monster.GridReady)return;
 var beat=Read(chapter,"beat").ToString();bool busy=(bool)Read(chapter,"busy");
 Time.timeScale=5;
 if(phase==1){
 if(UnityEngine.InputSystem.Keyboard.current==null)UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
 foreach(var t in chapter.GetComponentsInChildren<Transform>())if(t.name.EndsWith(" | fittings") || t.name.EndsWith("table") || t.name=="Fabrication bench")Debug.Log("LAYOUT "+t.name+" "+t.position);
 Require(chapter.GetComponentsInChildren<Transform>().Count(t=>t.name.EndsWith(" | fittings"))==26,"missing room fittings");
 monster.transform.position=new Vector3(-112,0,-36);
 var plan=typeof(ShipStalker).GetMethod("Plan",Flags);
 var near=typeof(ShipStalker).GetMethod("Near",Flags);
 var previous=(int[])typeof(ShipStalker).GetField("previous",Flags).GetValue(monster);
 foreach(object target in (IEnumerable)Read(chapter,"points")){
 var ty=target.GetType();
 string use=ty.GetField("use").GetValue(target).ToString();
 if(use!="Pickup" && use!="Test" && use!="Workbench")continue;
 var pos=(Vector3)ty.GetProperty("Position").GetValue(target);
 plan.Invoke(monster,new object[]{pos});
 int cell=(int)near.Invoke(monster,new object[]{pos,3});
 Debug.Log("ROUTE "+ty.GetField("label").GetValue(target)+" "+(cell>=0 && previous[cell]>=0));
 }
 foreach(int stage in new[]{4,5}){
 monster.Show(new Vector3(88,0,-4),stage);
 var model=monster.Adult.GetComponentInChildren<Animation>();
 Debug.Log("CREATURE "+stage+" scale "+model.transform.localScale+" face "+(monster.Adult.Face-monster.transform.position));
 }
 monster.Vanish();
 foreach(var field in new[]{"armsModel","medicalModel","toolsModel","heartSound","lockerSound","heldTorch","bloodMask"})
 Require((UnityEngine.Object)Read(chapter,field),"MISSING "+field);
 var bandages=UnityEngine.Object.FindObjectsByType<item>(FindObjectsSortMode.None).Where(it=>it.data && it.data.name=="Bandage").ToArray();
 Require(bandages.Length==4,"medical supplies count "+bandages.Length);
 Debug.Log("SHIP TEST loaded");chapter.GetComponentInChildren<AudioSource>();
 ((ShipBossCall)Read(chapter,"boss")).enabled=false;
 var bag=(inventory)Read(chapter,"bag");
 var torch=UnityEngine.Object.FindObjectsByType<item>(FindObjectsSortMode.None).First(it=>it.data && it.data.name=="Flashlight");

 SessionState.SetInt("shipSmoke",7);chapter.StartCoroutine(Interactions(chapter,torch,bandages));
 }else if(phase==2 && beat=="Recover" && !busy){
 Require(monster.Hunting,"no hunt");SessionState.SetInt("oldShip",chapter.GetInstanceID());
 var actor=(Movement)Read(chapter,"player");
 var rb=actor.GetComponent<Rigidbody>();
 actor.enabled=false;rb.isKinematic=true;rb.position=new Vector3(48,1,-12);Physics.SyncTransforms();
 monster.Hunt(new Vector3(48,0,-10));monster.transform.forward=Vector3.back;

 SessionState.SetFloat("deadline",Time.realtimeSinceStartup+15);
 SessionState.SetInt("shipSmoke",6);
 }else if(phase==6){
 Require(Time.realtimeSinceStartup<SessionState.GetFloat("deadline",0),"hunt failed to land three strikes: wounds="+Read(chapter,"wounds")+" p="+((Movement)Read(chapter,"player")).transform.position+" creature="+monster.transform.position+" head="+monster.Adult.Face);
 if(!(bool)Read(chapter,"busy"))return;
 Require((int)Read(chapter,"wounds")==3,"hunt damage count");
 Debug.Log("SHIP TEST active hunter delivered three hits");
 SessionState.SetInt("shipSmoke",3);
 }else if(phase==3 && chapter.GetInstanceID()!=SessionState.GetInt("oldShip",0) && !busy){
 Require(beat=="Recover" && (int)Read(chapter,"wounds")==0,"checkpoint stage/health");
 Require(((inventory)Read(chapter,"bag")).inv.Any(it=>it && it.data.name=="Flashlight"),"checkpoint inventory");
 Require(!((Transform)Read(chapter,"poweredLights")).gameObject.activeInHierarchy,"power restored incorrectly");
 Debug.Log("SHIP TEST claw and blackout checkpoint passed");
 chapter.StartCoroutine((IEnumerator)Invoke(chapter,"OpenPod"));SessionState.SetInt("shipSmoke",4);
 }else if(phase==4 && beat=="Board" && !busy){
 var capsule=(Transform)Read(chapter,"capsule");
 var body=(Rigidbody)Read(chapter,"body");body.position=capsule.TransformPoint(new Vector3(.4f,.2f,-.5f));
 SessionState.SetInt("oldShip",chapter.GetInstanceID());SessionState.SetInt("shipSmoke",5);
 }else if(phase==5 && chapter.GetInstanceID()!=SessionState.GetInt("oldShip",0) && !busy){
 Require(beat=="Recover","checkpoint after bite");Debug.Log("SHIP TEST PASS: both deaths, two scene reloads");SessionState.SetInt("shipSmoke",0);EditorApplication.Exit(0);
 }
 }catch(Exception ex){Debug.LogException(ex);SessionState.SetInt("shipSmoke",0);EditorApplication.Exit(2);}
 }
}
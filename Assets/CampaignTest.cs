#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.IO;
using TMPro;
using UnityEngine.UI;

public class CampaignTest : MonoBehaviour
{
 int errors;
 void Check(bool ok,string msg){if(!ok)Debug.LogError("FAIL "+msg);}
 void Awake(){if(!Application.isBatchMode){enabled=false;return;}DontDestroyOnLoad(gameObject); Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Exception||t==LogType.Error)errors++;};}
 void Shot(string filename, Camera cam)
 {
  if(!cam)return;
  var rt=RenderTexture.GetTemporary(1280,720,24);
  var old=RenderTexture.active;
  var canvases=FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
  cam.targetTexture=rt;
  foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=cam;c.planeDistance=cam.nearClipPlane+.01f;}
  Canvas.ForceUpdateCanvases();
  cam.Render();
  RenderTexture.active=rt;
  var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
  tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
  File.WriteAllBytes("Library/"+filename+".png",tex.EncodeToPNG());
  foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}
  cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Destroy(tex);
 }
 IEnumerator Press(){
  var keys=Keyboard.current??InputSystem.AddDevice<Keyboard>();
  InputSystem.QueueStateEvent(keys,new KeyboardState(Key.E));
  yield return null;
  Debug.Log("PRESS "+keys.enabled+" active "+keys.eKey.wasPressedThisFrame+" held "+keys.eKey.isPressed+" "+string.Join(" ", FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t=>t.name=="Readout"||t.name=="InteractionText").Select(t=>t.text)));
  InputSystem.QueueStateEvent(keys,new KeyboardState());
  yield return null;
 }
 IEnumerator Start(){
  Application.runInBackground=true;
  InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
  InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
  var simulated=InputSystem.AddDevice<Keyboard>();
  simulated.MakeCurrent();
  IEnumerator Tap(Key key)
  {
   simulated.MakeCurrent();
   InputSystem.QueueStateEvent(simulated,new KeyboardState(key));yield return null;
   InputSystem.QueueStateEvent(simulated,new KeyboardState());yield return null;
  }
  Debug.Log("PROBE BEGIN");
  bool revisiting=false;
  foreach(int i in new[]{0,2,3,11,4,5,6,8,7,9,10,0,1}){
   if(SceneManager.GetActiveScene().buildIndex!=i)yield return SceneManager.LoadSceneAsync(i);
   for(int f=0;f<10;f++)yield return null;
   string scene=SceneManager.GetActiveScene().name;
   var player=FindFirstObjectByType<Movement>();
   var cam=player?player.View:Camera.allCameras.FirstOrDefault();
   if (i>=2 && i<=6) yield return new WaitForSeconds(.9f);
   Debug.Log("PROBE "+i+" "+scene+" camera "+cam+" player "+(player?player.transform.position.ToString():"none")+" HUD "+string.Join(" | ",FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(l=>l.name=="Readout").Select(l=>l.text)));
   Check(FindFirstObjectByType<CampaignScene>(),"bootstrap "+scene);
   Check(cam && cam.isActiveAndEnabled,"camera "+scene);
   if(i!=0 && i!=9 && i!=10)
   {
    yield return Tap(Key.Escape);
    Check(CampaignPause.Open && Time.timeScale==0 && AudioListener.pause,"pause "+scene);
    if(i==3){
     yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     Shot("Mix",cam);
     yield return Tap(Key.Escape);
     yield return Tap(Key.DownArrow);yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     Shot("Records",cam);yield return Tap(Key.Escape);
    }
    yield return Tap(Key.Escape);
    Check(!CampaignPause.Open && Time.timeScale>0 && !AudioListener.pause,"resume "+scene);
    if(CampaignPause.Open){Debug.LogError("FAIL blocked pause");EditorApplication.Exit(3);yield break;}
   }
   var hand=FindFirstObjectByType<FieldHands>();
   if(cam)Debug.Log("DIAG "+scene+" camera "+cam.transform.lossyScale+" pov "+cam.transform.position+" parent "+cam.transform.parent+" dir "+cam.transform.forward);
   if(player)Debug.Log("DIAG feet "+player.GetComponent<CapsuleCollider>().bounds+" scale "+player.transform.lossyScale);
   if(i==5){
    Check(GameObject.Find("Reef vegetation")?.GetComponent<MeshFilter>(),"reef fronds");
    var sub=FindFirstObjectByType<SubmarineController>();
    foreach(var r in sub.GetComponentsInChildren<MeshRenderer>())Debug.Log("DIAG Hull "+r+" "+r.bounds);
   }
   if(i>=2 && i<=6)Check(hand && hand.GetComponentsInChildren<SkinnedMeshRenderer>().Length>0,"arms "+scene);
   Shot(scene,cam);
   if(i==6){
    int shadowCost=FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.shadows!=LightShadows.None && l.type!=LightType.Directional).Sum(l=>l.type==LightType.Point?6:1);
    Debug.Log("PROBE BASE SHADOW VIEWS "+shadowCost);
    Check(shadowCost<=4,"station shadow budget");
    Debug.Log("PROPS fixtures "+string.Join(",",FindFirstObjectByType<FieldStation>().GetComponentsInChildren<Transform>().Where(t=>t.parent && t.parent.GetComponent<FieldStation>()).Select(t=>t.name)));
    var q=cam.transform.rotation;
    cam.transform.LookAt(new Vector3(-112.5f,16.7f,-8.6f));Shot("ServiceBay",cam);
    cam.transform.rotation=q;
   }
   if(i==0){
    var menu=FindFirstObjectByType<CanvasManager>();
    menu.OpenSettings();yield return null;Shot("Settings",cam);var quality = FindFirstObjectByType<SettingsUI>(FindObjectsInactive.Include).qualityDropdown;
    Check(quality && SettingsManager.Instance,"settings bindings");
    if(quality && SettingsManager.Instance)foreach(int q in new[]{3,0,1,2}){quality.value=q;yield return null; Check(SettingsManager.Instance.Preset==q,"quality "+q);}
    menu.CloseSettings();
    if(revisiting){
      var resume=menu.EveryButton.transform.Find("Continue_button").GetComponentInChildren<Button>(true);
      Check(PlayerPrefs.GetString("CampaignScene")=="SpaceShipHorrorStart_Scene" && resume.interactable,"saved campaign");
      resume.onClick.Invoke();
      float deadline=Time.realtimeSinceStartup+30;
      while(SceneManager.GetActiveScene().buildIndex==0 && Time.realtimeSinceStartup<deadline)yield return null;
      Check(SceneManager.GetActiveScene().buildIndex==8,"resume campaign");
      Debug.Log("PROBE RESUME "+SceneManager.GetActiveScene().name);
      yield return null;
    }
    revisiting=true;
   }
   if(player){
    var props=FindObjectsByType<HandlingProp>(FindObjectsSortMode.None);
    Debug.Log("PROPS "+scene+" "+props.Length+"   "+string.Join(" ",props.Select(p=>p.name+p.transform.position)));
    if(i==11)Check(FindFirstObjectByType<OfficeVisit>() && GameObject.Find("Harbour overlook"),"office briefing");
    else Check(props.Length>=1,"no props "+scene);
    if(i==4)Check(GameObject.Find("Cargo shuttle"),"pier forklift lane");
    if(i==6)Check(FindObjectsByType<StationRecord>(FindObjectsSortMode.None).Length+
        Enumerable.Range(1,3).Count(x=>StationRecord.Collected(x))==3,"station records");
    if(i==2 && props.Length>0){
     yield return new WaitForSeconds(2.8f);
     var mug=props.First(p=>p.name=="Mug");
     var handling=cam.GetComponent<PropHandling>();
     var initial=cam.transform.rotation;
     cam.transform.LookAt(mug.GetComponent<Collider>().bounds.center);
     void Look(Vector3 angles){
      foreach(string name in new[]{"rotX","rotY"})typeof(Movement).GetField(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(player,name=="rotX"?angles.x:angles.y);
     }
     Look(cam.transform.eulerAngles); yield return null;
     if(Physics.Raycast(cam.transform.position,cam.transform.forward,out var obstruction,2.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) Debug.Log("PROPS target "+obstruction.collider);
     Shot("Bedside",cam);
     simulated.MakeCurrent();
     yield return null;
     InputSystem.QueueStateEvent(simulated,new KeyboardState(Key.G));
     yield return null;
     Check(handling.Held,"grip "+mug.transform.position+" eye "+cam.transform.position);
     InputSystem.QueueStateEvent(simulated,new KeyboardState(Key.X));
     yield return new WaitForSeconds(.65f);
     Shot("Inspect",cam);
     Debug.Log("PROP GRIP "+handling.Held+" distance "+Vector3.Distance(cam.transform.position,mug.transform.position));
     Check(handling.Held && Vector3.Distance(cam.transform.position,mug.transform.position)<.68f,"carry");
     InputSystem.QueueStateEvent(simulated,new KeyboardState(Key.T));yield return null;
     Check(!handling.Held && mug.Body.useGravity,"throw");
     InputSystem.QueueStateEvent(simulated,new KeyboardState());yield return null;
     Look(initial.eulerAngles);cam.transform.rotation=initial;
    }
   }
   if(player||i==5){
    var rb=player?player.GetComponent<Rigidbody>():FindFirstObjectByType<SubmarineController>().GetComponent<Rigidbody>();
    var start=rb.position;
    rb.position=Vector3.one*9999;
    yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
    Check(Vector3.Distance(rb.position,start)<12,"recovery "+scene+" "+rb.position);
    Debug.Log("PROBE RETURN "+rb.position);
   }
   if(i==2){
    var m=MissionManager.Instance;
    var door=FindFirstObjectByType<DoorSceneLoader>();
    Check(!door.CanOpen,"exit locked");
    var exitBody=player.GetComponent<Rigidbody>();
    var groundDoor=door.GetComponent<OpenDoor>();
    exitBody.position=new Vector3(13.06f,-16.37f,.32f);
    exitBody.linearVelocity=Vector3.zero;
    yield return new WaitForSeconds(.4f);
    yield return Press();
    Check(!groundDoor.IsOpen,"street door rejects early entry");
    var morning=FindFirstObjectByType<MorningRoutine>();
    Check(morning,"apartment routine");
    var stations=new Vector3[]{new(19.29f,.08f,3.98f),new(21.3f,.08f,8.17f),new(10.98f,.08f,2.88f),
        new(10.87f,.08f,10.18f),new(10.9f,.08f,8.49f),new(14.98f,.08f,9.24f),new(14.92f,.08f,8.74f)};
    var sequence=new[]{"Wash","Clothes","Fridge","Pan","Cook","Eat","Keys"};
    var previous=Time.captureDeltaTime;
    Time.captureDeltaTime=1f/15;
    for(int k=0;morning && k<stations.Length;k++){
     Check(!door.CanOpen && morning.Current==sequence[k],"before "+sequence[k]);
     var rb=player.GetComponent<Rigidbody>();
     rb.position=stations[k];rb.linearVelocity=Vector3.zero;
     foreach(var axis in new[]{"rotX","rotY"})
      typeof(Movement).GetField(axis,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
       .SetValue(player,axis=="rotX"?22f:k==0?180f:k==1?90f:-90f);
     yield return new WaitForSeconds(.4f);
     var constraints=rb.constraints;
     yield return Press();
     Check(morning.Busy && player.MorningBusy,"started "+sequence[k]);
     for(int frame=0;morning.Busy && frame<140;frame++)yield return null;
     Check(!player.MorningBusy && rb.constraints==constraints && !m.CheckTarget(sequence[k]),"finished "+sequence[k]);
    }
    Time.captureDeltaTime=previous;
    Check(door.CanOpen,"exit unlocked after mission chain");
    Check(door.GetComponents<BoxCollider>().Any(b=>b.isTrigger &&
        b.bounds.Contains(new Vector3(13.06f,-15f,.32f))),"exit reachable from stair lobby");
    m.ResetProgress();
   }
   if(i==3){
    var street=FindFirstObjectByType<StreetLife>();
    Check(street,"street life");
    if(street){
     var pedestrians=street.GetComponentsInChildren<Animator>().Where(a=>a.isHuman).ToArray();
     Check(pedestrians.Length>0,"commuter rigs");
     var initial=pedestrians.Select(a=>a.transform.position).ToArray();
     yield return new WaitForSeconds(.45f);
     Check(pedestrians.Where((a,j)=>Vector3.Distance(initial[j],a.transform.position)>.12f).Any(),"moving pedestrians");
    }
   }
   if(i==4){
    foreach(var pos in new[]{new Vector3(-15,3,14),new Vector3(-44,3,-34),new Vector3(-71,3,31)}){
     player.GetComponent<Rigidbody>().position=new Vector3(pos.x+.95f,-.65f,pos.z);
     yield return new WaitForFixedUpdate(); yield return null;
     yield return Press();
     yield return new WaitForSeconds(.32f);
     Check(cam.transform.Find("Pickup in transit")!=null,"missing animated pier part");
     yield return new WaitForSeconds(.48f);
     Check(cam.transform.Find("Pickup in transit")==null,"orphaned pickup");
    }
    var cargo=FindFirstObjectByType<inventory>();
    Check(cargo && cargo.inv.Count(x=>x)==3,"three physical parts");
    if(cargo){
     for(int slot=0;slot<3;slot++){
      yield return Tap(Key.Digit1+slot);
      var model=cam.transform.Find("Held component");
      Check(cargo.cci==slot && model && model.gameObject.activeInHierarchy && model.GetComponent<MeshFilter>().sharedMesh,"visible pier cargo "+slot);
      Shot("Cargo"+slot,cam);
     }
    }
    if(cargo && cargo.inv.Any(x=>x)){
     cargo.cci=System.Array.FindIndex(cargo.inv,x=>x);
     InputSystem.QueueStateEvent(simulated,new KeyboardState(Key.Q));
     yield return null;
     InputSystem.QueueStateEvent(simulated,new KeyboardState());
     yield return null;
     Check(cargo.inv.Count(x=>x)==2,"dropped part");
     yield return Press();
     yield return new WaitForSeconds(.85f);
     Check(cargo.inv.Count(x=>x)==3,"recovered part");
    }
    var repair=FindFirstObjectByType<PierRepair>();
    int picked=(int)typeof(PierRepair).GetField("collected",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(repair);
    Check(picked==3,"pier pickups "+picked);
    player.GetComponent<Rigidbody>().position=new Vector3(-119.66f,-.61f,33.05f);
    yield return new WaitForFixedUpdate();yield return new WaitForSeconds(.25f);
    var kb=Keyboard.current;
    InputSystem.QueueStateEvent(kb,new KeyboardState(Key.E));yield return new WaitForSeconds(2.85f);
    InputSystem.QueueStateEvent(kb,new KeyboardState());yield return null;
    Check((bool)typeof(PierRepair).GetField("repaired",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(repair),"hatch repair "+player.transform.position);
   }
   if(i==5){
    var sub=FindFirstObjectByType<SubmarineController>();
    var path=(Vector3[])typeof(DiveNavigation).GetField("channel",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(FindFirstObjectByType<DiveNavigation>());
    var begin=sub.transform.position;
    foreach(var pt in path){
     var hits=Physics.SphereCastAll(begin,3.8f,(pt-begin).normalized,Vector3.Distance(begin,pt),~0,QueryTriggerInteraction.Ignore);
     foreach(var hit in hits)if(!hit.collider.transform.IsChildOf(sub.transform))Check(false,"Reef "+hit.collider+" at "+hit.point);
     begin=pt;
    }
    var method=typeof(SubmarineController).GetMethod("SetView",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    method.Invoke(sub,new object[]{false});yield return null;Shot("Chase",cam);
    method.Invoke(sub,new object[]{true});yield return null;
    sub.GetComponent<Rigidbody>().position=path.Last();yield return new WaitForFixedUpdate(); yield return null;
    Check(ScenePassage.Busy,"base dock contact");
    yield return new WaitForSeconds(2.4f);
   }
   if(i==3){
    var car=FindFirstObjectByType<Car>();
    car.EnterCar(player.gameObject);yield return null;
    Check(car.HasDriver && !player.View.gameObject.activeSelf,"car entry");
    var drive=Camera.allCameras.First(c=>c.name=="CarCamera");
    Shot("Driver",drive);
    car.SendMessage("SwitchView");yield return null;
    Shot("CarChase",drive);
    car.ExitCar();yield return null;
    Check(!car.HasDriver && player.View.gameObject.activeSelf,"car exit "+car.transform.position);
    var cafe=FindFirstObjectByType<CafeOrder>();
    Check(cafe,"cafe");
    var customer=player.GetComponent<Rigidbody>();
    customer.position=new Vector3(123,4.2f,73.85f);
    customer.linearVelocity=Vector3.zero;
    yield return new WaitForSeconds(.4f);
    simulated.MakeCurrent();
    InputSystem.QueueStateEvent(simulated,new KeyboardState(Key.Digit2));
    yield return null;
    InputSystem.QueueStateEvent(simulated,new KeyboardState());
    yield return new WaitForSeconds(2.6f);
    var order=player.View.GetComponent<PropHandling>();
    Check(order.Held && order.Held.Round,"tea served "+customer.position);
    for(int k=1;k<=32;k++)
    {
     customer.position=new Vector3(123,4.2f,73.85f-.10f*k);
     yield return new WaitForFixedUpdate();
    }
    yield return new WaitForSeconds(.84f);
    Check(order.Held && order.Held.Round,"tea carried outside");
    Shot("Coffee",player.View);
   }
   if(i==6){
    var bag=FindFirstObjectByType<inventory>();
    Debug.Log("PROBE inventory canvas "+bag.GetComponentInParent<Canvas>());
    var tiles=FindObjectsByType<item>(FindObjectsSortMode.None);
    foreach(var t in tiles) Debug.Log("CHECK part "+t.name+" "+t.data.name+" "+t.transform.position+" button "+(t is fixbutton tool?tool.Target:null));
    foreach(var part in tiles)Check(part.TryPickup(),"pickup "+part.name);
    yield return null;
    Check(bag.inv.Count(x=>x)==5,"base occupied slots");
    var stack=bag.inv.FirstOrDefault(x=>x&&x.data.name=="generator_tile");
    Check(stack && stack.amount==4,"tile stack");
    yield return new WaitForSeconds(.69f);
    Debug.Log("DIAG slots "+bag.transform.parent+" "+bag.transform.localPosition+" pic "+bag.slotpics[0].sprite+" "+string.Join(",",bag.inv.Select(it=>it.data.pic?it.data.pic.name:"none")));
    Shot("Tools",cam);
    var first=bag.SelectedItem;
    bag.SendMessage("DropOnFloor"); yield return new WaitForFixedUpdate();yield return null;
    Check(!bag.SelectedItem && first.interact && first.mr.enabled,"drop");
    Check(first.TryPickup(),"recover dropped item");
    var extra=new GameObject("Overflow").AddComponent<item>();
    extra.data=ScriptableObject.CreateInstance<itemdata>();extra.theinv=bag;extra.amount=1;
    Check(!extra.TryPickup() && extra.interact,"full bag");
    foreach(var it in bag.inv.OfType<fixbutton>().ToArray()){
     var b=it.Target;bag.cci=it.invslot;
     player.GetComponent<Rigidbody>().position=new Vector3(b.transform.position.x,16.3f,b.transform.position.z-1);
     yield return new WaitForFixedUpdate();yield return null;
     b.playernear=true;yield return Press();
     Check(b.openable,"unlock "+b);
     b.playernear=true;yield return Press();
     Check(!b.gameObject.activeSelf,"activated "+b);
    }
    var gate=FindFirstObjectByType<GoInRocket>();
    player.GetComponent<Rigidbody>().position=new Vector3(25.22f,15.6f,3.4f);
    yield return new WaitForFixedUpdate();yield return null;
    for(int j=0;j<4;j++)yield return Press();
    Check(ScenePassage.Busy,"all four plates installed");
    if(ScenePassage.Busy)yield return new WaitForSeconds(2.3f);
   }
  }
  Debug.Log("PROBE END "+errors);
  EditorApplication.Exit(errors==0?0:2);
 }
}
#endif

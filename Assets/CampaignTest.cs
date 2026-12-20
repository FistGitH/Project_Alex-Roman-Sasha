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
  if(CampaignScene.Playable(filename) || filename=="Bedside" || filename=="Inspect" || filename=="Rain2"){
   int white=0;
   for(int x=8;x<1280;x+=16)for(int y=8;y<720;y+=16){
    var pixel=tex.GetPixel(x,y);
    if(Mathf.Min(pixel.r,Mathf.Min(pixel.g,pixel.b))>.975f)white++;
   }
   Check(white<2880,"white frame "+filename);
   Debug.Log("PROBE FRAME "+filename+" white "+white+" / 3600");
  }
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
  string copy=Path.Combine("Library","CheckpointQA.json");
  var sample=new CampaignSave.Slot{scene="Office_Scene",office=2};
  Check(CampaignSave.Commit(sample,copy,false),"legacy slot");
  sample.office=3;
  Check(CampaignSave.Commit(sample,copy,true),"rotate slot");
  File.WriteAllText(copy,"{}");
  var recovered=CampaignSave.LoadBest(copy,out bool restored);
  Check(restored && recovered.office==2,"read backup");
  Check(CampaignSave.Commit(recovered,copy,false) && CampaignSave.ReadFile(copy+".bak")?.office==2,"preserve backup");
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
   if(i==2){
    var kit=Resources.Load<CampaignArt>("CampaignArt");
    Check(kit && kit.roomTone && kit.submerged,"environment clips");
    Check(kit.latch && kit.pneumatic && kit.splash,"mechanism recordings");
    var wall=new GameObject("Acoustic test wall").AddComponent<BoxCollider>();
    var ear=new Vector3(700,300,700);
    wall.transform.position=ear+Vector3.forward*3;
    wall.size=new Vector3(2,2,.15f);
    Physics.SyncTransforms();
    Check(AcousticPath.Cutoff(ear,ear+Vector3.forward*6,Vector3.right)<1000,"closed partition");
    wall.enabled=false;
    Check(AcousticPath.Cutoff(ear,ear+Vector3.forward*6,Vector3.right)>19000,"open partition");
    Destroy(wall.gameObject);
    var shader=Resources.Load<Shader>("SolePrint");
    Check(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"wet print shader");
   }
   if(i==11 || i==6 || i==8){
    var relay=FindFirstObjectByType<SignalRelay>();
    Check(relay && relay.SiteCount>0,"signal terminals "+scene);
    if(i==6)Check(GameObject.Find("Damaged relay")?.GetComponent<AudioSource>().clip,"breaker audio");
    if(relay && relay.SiteCount>0){
     const System.Reflection.BindingFlags lookupRelay=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
     var sites=(System.Collections.Generic.List<Renderer>)typeof(SignalRelay).GetField("sites",lookupRelay).GetValue(relay);
     var aim=typeof(SignalRelay).GetMethod("Target",lookupRelay);
     var here=cam.transform.position;
     var facing=cam.transform.rotation;
     int matches=0;
     foreach(var site in sites){
      for(int yaw=0;yaw<360;yaw+=45){
       cam.transform.position=site.bounds.center+Quaternion.Euler(0,yaw,0)*new Vector3(0,.39f,-1.25f);
       cam.transform.LookAt(site.bounds.center);
       if(aim.Invoke(relay,null)!=null){matches++;break;}
      }
     }
     cam.transform.SetPositionAndRotation(here,facing);
     Check(matches>0,"signal aim "+scene);
    }
    Debug.Log("PROBE RELAY "+scene+" "+relay?.SiteCount);
   }
   if(i==5)Check(GameObject.Find("Disturbed plankton")?.GetComponent<ParticleSystem>(),"plankton trail");
   if(i!=0 && i!=9 && i!=10)
   {
    yield return Tap(Key.Escape);
    Check(CampaignPause.Open && Time.timeScale==0 && AudioListener.pause,"pause "+scene);
    if(i==3){
     yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     Shot("Categories",cam);
     yield return Tap(Key.Enter); Shot("Mix",cam);yield return Tap(Key.Escape);
     yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);Shot("CameraOptions",cam);yield return Tap(Key.Escape);
     yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     int oldLanguage=CampaignText.Language;
     yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     Check(CampaignText.Language==(oldLanguage+1)%3,"language change");
     yield return Tap(Key.Escape);
     yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     bool bold=CampaignPause.Bold;
     yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     Check(CampaignPause.Bold!=bold,"subtitle weight");
     Shot("CaptionOptions",cam);
     bool wasOn=PlayerPrefs.GetInt("Abyss.SoundCues")==1;yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     Check(PlayerPrefs.GetInt("Abyss.SoundCues")!= (wasOn?1:0),"sound cue toggle");
     yield return Tap(Key.Enter);yield return Tap(Key.UpArrow);
     yield return Tap(Key.Enter);yield return Tap(Key.Escape);
     CampaignText.Choose(oldLanguage);
     yield return Tap(Key.DownArrow);
     yield return Tap(Key.Enter);
     float old=CampaignPause.Challenge;
     yield return Tap(Key.RightArrow);
     Check(old!=CampaignPause.Challenge,"difficulty change");
     Shot("Challenge",cam);
     yield return Tap(Key.LeftArrow);
     Check(old==CampaignPause.Challenge,"difficulty restored");
     yield return Tap(Key.Escape);
     yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     int preset=CampaignPause.PictureQuality;
     yield return Tap(Key.RightArrow);
     Check(preset!=CampaignPause.PictureQuality,"pause graphics preset");
     yield return Tap(Key.LeftArrow);
     Check(preset==CampaignPause.PictureQuality,"restore graphics preset");
     yield return Tap(Key.DownArrow);
     float ev=CampaignPause.Exposure;
     yield return Tap(ev>=1.9f?Key.LeftArrow:Key.RightArrow);
     Check(Mathf.Abs(ev-CampaignPause.Exposure)>.045f,"pause brightness");
     yield return Tap(ev>=1.9f?Key.RightArrow:Key.LeftArrow);
     foreach(string setting in new[]{"Abyss.Bloom","Abyss.Grain"}){
         yield return Tap(Key.DownArrow);
         int original=PlayerPrefs.GetInt(setting,1);
         yield return Tap(Key.Enter);
         Check(PlayerPrefs.GetInt(setting,1)!=original,"toggle "+setting);
         yield return Tap(Key.Enter);
         Check(PlayerPrefs.GetInt(setting,1)==original,"restore "+setting);
     }
     Shot("PictureOptions",cam);
     yield return Tap(Key.Escape);
     yield return Tap(Key.Escape);
     yield return Tap(Key.DownArrow);yield return Tap(Key.DownArrow);yield return Tap(Key.Enter);
     Shot("Records",cam);
     bool hadPage=StationRecord.Collected(1);
     PlayerPrefs.SetInt(CampaignSave.Key("Abyss.Note.1"),1);
     yield return null;
     yield return Tap(Key.Enter);
     var recorder=GameObject.Find("Journal audio")?.GetComponent<AudioSource>();
     Check(recorder && recorder.clip && recorder.clip.name=="log0" && recorder.ignoreListenerPause,"journal playback");
     for(int page=0;page<5;page++)Check(CampaignVoice.Clip("log"+page)?.length>1,"voice log "+page);
     yield return new WaitForSecondsRealtime(.42f);
     Shot("RecordedPage",cam);
     yield return Tap(Key.DownArrow);
     Check(recorder && !recorder.isPlaying,"stop on page change");
     if(!hadPage)PlayerPrefs.DeleteKey(CampaignSave.Key("Abyss.Note.1"));
     yield return Tap(Key.Escape);
    }
    yield return Tap(Key.Escape);
    Check(!CampaignPause.Open && Time.timeScale>0 && !AudioListener.pause,"resume "+scene);
    if(CampaignPause.Open){Debug.LogError("FAIL blocked pause");EditorApplication.Exit(3);yield break;}
   }
   var hand=FindFirstObjectByType<FieldHands>();
   if(cam)Debug.Log("DIAG "+scene+" camera "+cam.transform.lossyScale+" pov "+cam.transform.position+" parent "+cam.transform.parent+" dir "+cam.transform.forward);
   if(player)Debug.Log("DIAG feet "+player.GetComponent<CapsuleCollider>().bounds+" scale "+player.transform.lossyScale);
   if(player && (i==2 || i==4 || i==6 || i==8 || i==11)){
    const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
    var step=typeof(Movement).GetMethod("PlayStepSound",flags);
    if(i==4){
     var environment=FindFirstObjectByType<CampaignScene>();
     typeof(CampaignScene).GetField("soaked",flags).SetValue(environment,1f);
     typeof(CampaignScene).GetField("lastContact",flags).SetValue(environment,-1f);
    }
    float radius=0;
    void Heard(Vector3 pos,float range){radius=range;}
    player.Footfall+=Heard;
    step.Invoke(player,new object[]{0f});
    float walking=radius;
    Check(player.LastContact && player.ContactGain>=0 && GameObject.Find("Early wall reflection"),"reflection source "+scene);
    step.Invoke(player,new object[]{1f});
    player.Footfall-=Heard;
    if(i==4)Check(GameObject.Find("Damp tread")?.GetComponent<MeshRenderer>(),"pier wet footprint");
    Check(walking>0 && radius>walking,"footfall strength "+scene);
    var contacts=(AudioClip[])typeof(Movement).GetField("contactSounds",flags).GetValue(player);
    Check(contacts.Any(clip=>clip && clip.samples==6000),"contact audio "+scene);
    Debug.Log("PROBE CONTACT "+scene+" "+string.Join(",",contacts.Where(clip=>clip).Select(clip=>clip.name))+" "+walking+" / "+radius);
   }
   if(i==6){
    var pools=FindObjectsByType<DrinkSpill>(FindObjectsSortMode.None).Where(s=>s.IsWater).ToArray();
    var drips=FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Count(p=>p.name=="Seepage");
    Debug.Log("PROBE WATER pools="+pools.Length+" drips="+drips);
    Check(pools.Length>0 && pools.Length==drips,"floor contact below each leak");
    foreach(var puddle in pools){
        Check(puddle.Touches(puddle.transform.position) && !puddle.Touches(puddle.transform.position+Vector3.right*1.1f),"puddle rim");
        Check(puddle.GetComponent<MeshRenderer>().sharedMaterial.shader.isSupported,"puddle shader");
    }
   }
   if(i==5){
    Check(GameObject.Find("Reef vegetation")?.GetComponent<MeshFilter>(),"reef fronds");
    var sub=FindFirstObjectByType<SubmarineController>();
    foreach(var r in sub.GetComponentsInChildren<MeshRenderer>())Debug.Log("DIAG Hull "+r+" "+r.bounds);
   }
   if(i>=2 && i<=6)Check(hand && hand.GetComponentsInChildren<SkinnedMeshRenderer>().Length>0,"arms "+scene);
   Shot(scene,cam);
   if(i==8 && player){
    for(int f=0;f<80 && string.IsNullOrEmpty(CampaignSave.Data.photo);f++)yield return null;
    Check(!CampaignSave.Failed && !string.IsNullOrEmpty(CampaignSave.Data.photo),"checkpoint JPEG");
    Check(CampaignSave.Commit(CampaignSave.Data,copy,false),"copy current checkpoint");
    var snapshot=CampaignSave.ReadFile(copy);
    Check(snapshot!=null && snapshot.photo==CampaignSave.Data.photo,"preview roundtrip");
    if(snapshot!=null){
     snapshot.notes^=2;
     File.WriteAllText(copy,JsonUtility.ToJson(snapshot));
     Check(CampaignSave.ReadFile(copy)==null,"reject changed progress");
    }
    var hunter=FindFirstObjectByType<ShipStalker>();
    for(int f=0;f<150 && hunter && !hunter.GridReady;f++)yield return null;
    Check(hunter && hunter.GridReady,"hunt navigation ready");
    if(hunter && hunter.GridReady){
     var start=player.transform.position;
     hunter.Hunt(start+Vector3.forward*3);
     Check(hunter.Hunting,"start acoustics test");
     const System.Reflection.BindingFlags lookup=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
     var alert=typeof(ShipStalker).GetField("attraction",lookup);
     var footstep=typeof(Movement).GetMethod("PlayStepSound",lookup);
     Check(!hunter.InvestigatePlayback(start+Vector3.right*80,4),"decoy range");
     Check(hunter.InvestigatePlayback(start,4),"decoy accepted");
     hunter.Hunt(start+Vector3.forward*3);
     hunter.Hidden=true;
     footstep.Invoke(player,new object[]{1f});
     Check(!(bool)alert.GetValue(hunter),"ignore hidden actor");
     hunter.Hidden=false;
     footstep.Invoke(player,new object[]{1f});
     Check((bool)alert.GetValue(hunter),"hunter heard landing");
     hunter.Vanish();
     var episode=FindFirstObjectByType<ShipChapter>();
     var sceneArt=FindFirstObjectByType<CampaignScene>();
     typeof(ShipChapter).GetField("wounds",lookup).SetValue(episode,1);
     typeof(ShipChapter).GetField("bleedingUntil",lookup).SetValue(episode,Time.time+5);
     typeof(CampaignScene).GetField("lastContact",lookup).SetValue(sceneArt,0f);
     bool busy=(bool)typeof(ShipChapter).GetField("busy",lookup).GetValue(episode);
     typeof(ShipChapter).GetField("busy",lookup).SetValue(episode,false);
     typeof(CampaignScene).GetMethod("ContactAt",lookup).Invoke(sceneArt,new object[]{start,2f});
     bool marked=sceneArt.VisibleTrail(start+Vector3.up*.42f,Vector3.forward,0,out var spot,out float printedAt);
     Check(marked && !sceneArt.VisibleTrail(start+Vector3.right*12,Vector3.left,0,out _,out _),"visible fresh trail only");
     Debug.Log("PROBE TRAIL "+marked+" "+spot);
     typeof(ShipChapter).GetField("busy",lookup).SetValue(episode,busy);
     typeof(ShipChapter).GetField("wounds",lookup).SetValue(episode,0);
     typeof(ShipChapter).GetMethod("ArcAt",lookup).Invoke(episode,new object[]{start+Vector3.up+cam.transform.forward*2});
     Check(GameObject.Find("Generator cable rupture")?.GetComponent<ParticleSystem>().particleCount>0,"generator spark burst");
     Check(GameObject.Find("Insulation smoke")?.GetComponent<ParticleSystem>().particleCount>0,"generator smoke");
     Check(!hunter.Hunting && hunter.Danger==0,"reset predator");
     Debug.Log("PROBE HUNT hearing and concealment");
    }
   }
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
    if(revisiting){
     var image=GameObject.Find("Camera frame");
     Check(image && image.GetComponent<RawImage>().texture.width==448,"resume preview");
     Shot("CheckpointLobby",cam);
    }
    var menu=FindFirstObjectByType<CanvasManager>();
#if !ABYSS_DEMO
    if(revisiting){
        var main=FindFirstObjectByType<MainMenu>();
        var previousSlot=CampaignSave.Data;
        main.LoadGame();
        yield return null;
        Check(ReferenceEquals(previousSlot,CampaignSave.Data),"overwrite confirmation preserves progress");
        Shot("ConfirmProfile",cam);
        yield return Tap(Key.Escape);
    }
    if(!revisiting){
        int originalProfile=CampaignSave.Profile;
        string originalKey=CampaignSave.Key("Abyss.Note.1");
        var prior=CampaignSave.Data.scene;
        foreach(int slot in new[]{2,3,1,originalProfile}){
            var select=GameObject.Find("Profile "+slot);
            Check(select,"save selector "+slot);
            if(select)select.GetComponent<Button>().onClick.Invoke();
            yield return null;
            Check(CampaignSave.Profile==slot,"switch save slot "+slot);
            Check((originalKey==CampaignSave.Key("Abyss.Note.1"))==(slot==originalProfile),"journal isolation");
        }
        Check(CampaignSave.Data.scene==prior,"restore prior checkpoint");
    }
#endif
    menu.OpenSettings();yield return null;Shot("Settings",cam);var quality = FindFirstObjectByType<SettingsUI>(FindObjectsInactive.Include).qualityDropdown;
    Check(quality && SettingsManager.Instance,"settings bindings");
    if(quality && SettingsManager.Instance)foreach(int q in new[]{3,0,1,2}){
     quality.value=q;yield return null;
     Check(SettingsManager.Instance.Preset==q,"quality "+q);
     var pipe=QualitySettings.renderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
     Check(pipe && pipe.name=="Campaign rendering","runtime asset");
     if(pipe){
      bool fsr=q<2 && UnityEngine.Rendering.FSRUtils.IsSupported();
      Check(Mathf.Abs(pipe.renderScale-(fsr?(q==0?.75f:.86f):1))<.001f,"render scale "+q);
      var aa=cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
      Check(q!=3 || aa.antialiasing==UnityEngine.Rendering.Universal.AntialiasingMode.TemporalAntiAliasing,"cinematic smoothing");
      Debug.Log("PROBE GRAPHICS "+q+" "+pipe.renderScale+" "+pipe.upscalingFilter+" "+aa.antialiasing);
     }
    }
    menu.CloseSettings();
    if(revisiting){
      var resume=menu.EveryButton.transform.Find("Continue_button").GetComponentInChildren<Button>(true);
      Check(PlayerPrefs.GetString(CampaignSave.Key("CampaignScene"))=="SpaceShipHorrorStart_Scene" && resume.interactable,"saved campaign");
      resume.onClick.Invoke();
      float deadline=Time.realtimeSinceStartup+30;
      while(SceneManager.GetActiveScene().buildIndex==0 && Time.realtimeSinceStartup<deadline)yield return null;
      Check(SceneManager.GetActiveScene().buildIndex==8,"resume campaign");
      Debug.Log("PROBE RESUME "+SceneManager.GetActiveScene().name);
      yield return null;
    }
    revisiting=true;
   }
   if(i==11){
    var cast=FindObjectsByType<SpeakingFace>(FindObjectsSortMode.None);
    Debug.Log("CAST "+cast.Length);
    Check(cast.Length==9,"office crowd");
    var kit=Resources.Load<CampaignArt>("CampaignArt");
    Check(kit.phoneBus && kit.monsterBus,"voice routing");
    Check(CampaignVoice.Sequence("boss",5)!=null && CampaignVoice.Sequence("flight",6)!=null,"calls");
    var people=FindFirstObjectByType<StreetLife>();
    people.Say("desk",OfficeVisit.Reception);
    var face=GameObject.Find("Commuter 0")?.GetComponentInChildren<SkinnedMeshRenderer>();
    float peak=0;
    for(int k=0;k<25;k++){
     yield return null;
     if(face && face.sharedMesh.blendShapeCount>0)peak=Mathf.Max(peak,face.GetBlendShapeWeight(0));
    }
    Debug.Log("TALK "+peak+" "+people.Speaking);
    Shot("LobbyStaff",cam);
    var desks=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.name.StartsWith("desk_") && r.name.EndsWith("(Clone)")).ToArray();
    var covers=desks.Select(r=>{var mc=r.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;return mc;}).ToArray();
    Physics.SyncTransforms();
    foreach(var thing in FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(r=>r.name=="pile_of_books(Clone)" || r.name=="new_monitor(Clone)")){
        var bounds=thing.GetComponentsInChildren<MeshRenderer>().First().bounds;
        foreach(var r in thing.GetComponentsInChildren<MeshRenderer>())bounds.Encapsulate(r.bounds);
        var ray=new Ray(bounds.center+Vector3.up,Vector3.down);
        Check(covers.Any(mc=>mc.Raycast(ray,out var point,2.4f)&& Mathf.Abs(point.point.y-bounds.min.y)<.035f),"floating "+thing+" "+bounds);
    }
    Check(desks.Length==8,"office workstations");
    var cornerDesk=desks.First(r=>r.name=="desk_3_modern(Clone)");
    cam.transform.position=cornerDesk.bounds.center+new Vector3(0,1.42f,-2.1f);
    cam.transform.LookAt(cornerDesk.bounds.center+new Vector3(0,.64f,1.13f));
    Shot("CornerTable",cam);
    foreach(var mc in covers)Destroy(mc);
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
     Check(mug.GetComponentInChildren<ParticleSystem>(),"hot drink");
     var handling=cam.GetComponent<PropHandling>();
     var initial=cam.transform.rotation;
     cam.transform.LookAt(mug.GetComponent<Collider>().bounds.center);
     void Look(Vector3 angles){
      foreach(string name in new[]{"rotX","rotY"})typeof(Movement).GetField(name,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(player,name=="rotX"?angles.x:angles.y);
     }
     Look(cam.transform.eulerAngles); yield return null;
     if(Physics.Raycast(cam.transform.position,cam.transform.forward,out var obstruction,2.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) Debug.Log("PROPS target "+obstruction.collider);
     cam.transform.LookAt(mug.GetComponent<Collider>().bounds.center);
     FocusLine.Offer(mug.transform,10);
     cam.GetComponent<FocusLine>().SendMessage("LateUpdate");
     Check(GameObject.Find("Gold edge")?.GetComponent<RawImage>()?.enabled==true,"cup outline");
     Check(GameObject.Find("Gold edge").GetComponent<RawImage>().material.passCount==1,"outline contains no solid pass");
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
     yield return new WaitForSeconds(1.4f);
     Check(GameObject.Find("Spilled drink") && GameObject.Find("Ceramic fragment"),"broken cup with spill");
     CampaignSave.Write();
     var state=CampaignSave.Data;
     Check(state.dressing.Any(item=>item.id.StartsWith("Mug/") && item.broken),"remember shattered mug");
     Check(CampaignSave.Commit(state,copy,false) && CampaignSave.ReadFile(copy).dressing.Any(item=>item.broken),"dressing roundtrip");
     var spill=FindFirstObjectByType<DrinkSpill>();
     Check(spill && spill.Touches(spill.transform.position) && !spill.Touches(spill.transform.position+Vector3.up),"drink footprint contact");
     Debug.Log("PROBE PROPS "+state.dressing.Length);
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
    CampaignSave.Write();
    CampaignSave.Resume("TheLand_Scene");
    yield return SceneManager.LoadSceneAsync(i);
    for(int f=0;f<12;f++)yield return null;
    Check(CampaignSave.Continuing && !FindObjectsByType<HandlingProp>(FindObjectsSortMode.None).Any(p=>p.Label=="Mug") &&
        FindObjectsByType<HandlingProp>(FindObjectsSortMode.None).Any(p=>p.Label=="Journal"),"restore apartment objects");
    Debug.Log("PROBE RESTORE props "+FindObjectsByType<HandlingProp>(FindObjectsSortMode.None).Length);
    MissionManager.Instance.ResetProgress();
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
    yield return Tap(Key.Escape);
    yield return Tap(Key.UpArrow);
    yield return Tap(Key.Enter);
    yield return null;
    Check(GameObject.Find("Inspection camera"),"inspect opens");
    var preview=GameObject.Find("Inspection camera");
    if(preview)preview.GetComponent<Camera>().Render();
    Shot("Inspection",cam);
    yield return Tap(Key.RightArrow);yield return null;
    yield return Tap(Key.Escape);
    yield return Tap(Key.Escape);
    yield return null;
    Check(!CampaignPause.Open && cargo.inv.Count(x=>x)==3 && !GameObject.Find("Inspection camera"),"inspect cleanup");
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
    sub.TakeSharkHit();yield return null;yield return null;
    Check(GameObject.Find("Stress fracture"),"hull fracture");
    var begin=sub.transform.position;
    foreach(var pt in path){
     var hits=Physics.SphereCastAll(begin,3.8f,(pt-begin).normalized,Vector3.Distance(begin,pt),~0,QueryTriggerInteraction.Ignore);
     foreach(var hit in hits)if(!hit.collider.transform.IsChildOf(sub.transform))Check(false,"Reef "+hit.collider+" at "+hit.point);
     begin=pt;
    }
    var method=typeof(SubmarineController).GetMethod("SetView",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    var glass=GameObject.Find("Inner surface")?.GetComponent<RawImage>();
    Check(glass && glass.texture && glass.enabled && glass.material.shader.isSupported,"cabin fingerprints");
    method.Invoke(sub,new object[]{false});yield return null;yield return null;
    Check(glass && !glass.enabled,"no external visor");
    Check(GameObject.Find("Cabin damage").GetComponent<CanvasGroup>().alpha==0,"cracks restricted to cabin");
    var depthMeter=FindFirstObjectByType<DiveNavigation>();
    Check(depthMeter.Depth>170 && depthMeter.Depth<188 && depthMeter.PressureBar>18 && depthMeter.PressureBar<21,"depth and pressure");
    Debug.Log("PROBE DEPTH "+depthMeter.Depth+" bar "+depthMeter.PressureBar);
    Shot("Chase",cam);
    method.Invoke(sub,new object[]{true});yield return null;yield return null;
    Check(glass && glass.enabled,"restore cabin visor");
    var sonar=FindFirstObjectByType<RouteDisplay>();
    var attacker=FindFirstObjectByType<Shark>();
    Check(sonar && attacker,"shark sonar targets");
    if(attacker && sonar){
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var state=typeof(Shark).GetField("state",flags);
        state.SetValue(attacker,System.Enum.Parse(state.FieldType,"Attack"));
        typeof(Shark).GetField("victim",flags).SetValue(attacker,sub);
        typeof(Shark).GetField("stateUntil",flags).SetValue(attacker,Time.time+5);
        var sharkBody=attacker.GetComponent<Rigidbody>();
        sharkBody.position=sub.transform.position+Vector3.forward*20;
        sharkBody.rotation=Quaternion.LookRotation(Vector3.back);
        yield return new WaitForFixedUpdate();
        yield return Tap(Key.B);
        yield return new WaitForSeconds(.5f);
        Check(sonar.Deflected>0 && !attacker.Charging && !sonar.Ping(),"deflect attack and prevent repeat");
        Debug.Log("PROBE SONAR "+sonar.Deflected+" cooldown "+sonar.ChargeTime);
    }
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
    var map=FindFirstObjectByType<RouteDisplay>();
    var scratch=new GameObject("Map observer");
    scratch.transform.SetPositionAndRotation(new Vector3(40,5,2),Quaternion.Euler(0,90,0));
    var image=map.RoadImage(scratch.transform);
    File.WriteAllBytes("Library/Turn.png",image.EncodeToPNG());
    Check(image.GetPixels32().Count(v=>v.g>190)>300,"route visible");
    foreach(float angle in new[]{45f,89f,180f,270f}){
        scratch.transform.rotation=Quaternion.Euler(0,angle,0);
        Check(map.RoadImage(scratch.transform).GetPixels32().Count(v=>v.g>190)>180,"route rotated "+angle);
    }
    Destroy(scratch);
    yield return Tap(Key.M);
    var score=(AudioSource)typeof(CampaignPause).GetField("score",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(FindFirstObjectByType<CampaignPause>());
    Check(score.mute,"radio off");
    yield return Tap(Key.M);
    Check(!score.mute,"radio on");
    yield return Tap(Key.H);
    Check(GameObject.Find("Brake lamp").GetComponent<Light>().color.g>0,"hazard lamps");
    yield return Tap(Key.H);
    var rain=FindFirstObjectByType<CampaignScene>();
    var street=FindFirstObjectByType<StreetLife>();
    const System.Reflection.BindingFlags indoorFlags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
    var clothing=(IList)typeof(StreetLife).GetField("clothing",indoorFlags).GetValue(street);
    Check(clothing.Count>0,"NPC fabric bindings");
    float Moisture(){
     float value=0;
     foreach(var part in clothing)value+= (float)part.GetType().GetField("moisture").GetValue(part);
     return value;
    }
    void SetWeather(float amount){
     typeof(CampaignScene).GetProperty("Rainfall").SetValue(rain,amount);
     typeof(StreetLife).GetField("nextSoak",indoorFlags).SetValue(street,0f);
     street.SendMessage("WetFabric");
    }
    SetWeather(1);
    var wet=Moisture();
    SetWeather(0);
    Check(wet>0 && Moisture()<wet,"NPC coats drying");
    Debug.Log("PROBE CLOTH "+clothing.Count+" wet "+wet+" dry "+Moisture());
    var field=typeof(CampaignScene).GetField("rain",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    var wetness=typeof(CampaignScene).GetField("wetness",indoorFlags);
    wetness.SetValue(rain,1f);
    float downpour=Time.time+1.1f;
    while(Time.time<downpour){field.SetValue(rain,1f);yield return null;}
    var showers=GameObject.Find("Coastal showers").GetComponent<ParticleSystem>();
    Check(showers.particleCount>0,"physical rain");
    Debug.Log("PROBE RAIN "+showers.particleCount+" drops");
    var asphalt=GameObject.Find("Junction0 Asphalt").GetComponent<Renderer>().sharedMaterial;
    Check(asphalt.GetTexture("_BumpMap") && asphalt.IsKeywordEnabled("_NORMALMAP") && asphalt.GetFloat("_Smoothness")>.65f,"wet asphalt");
    Shot("Rain2",drive);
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

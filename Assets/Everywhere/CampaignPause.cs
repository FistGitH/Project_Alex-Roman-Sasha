using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Uses a dedicated overlay and unscaled input, even during animated sequences
// with no player, EventSystem or active gameplay camera.
[DefaultExecutionOrder(-900)]
public sealed partial class CampaignPause : MonoBehaviour
{
    enum Tab { Main, Settings, Audio, Camera, Languages, Subtitles, Controls, Journal, Inspect, Graphics }
    public static bool Invert {get;private set;}
    public static bool Sway {get;private set;}=true;
    public static int CaptionSize {get;private set;}=19;
    static int Fov,difficulty;
    public static float Challenge=>difficulty==0?.79f:difficulty==2?1.13f:1;
    static readonly string[] modes={"Story","Standard","Survival"};
    ShipStalker threat;
    float tension;
    Car commute;
    Shark[] reef;
    float nextScan, charge;
    void UpdateScore()
    {
        if(!score || Time.timeScale<=0)return;
        if(!threat && !commute && reef==null)return;
        float target=0;
        if(threat)target=threat.Danger;
        else if(commute)target=commute.HasDriver?Mathf.InverseLerp(12,75,commute.SpeedKmh):0;
        else if(reef!=null){
            if(Time.time>=nextScan){
                nextScan=Time.time+.2f;
                charge=0;
                foreach(var shark in reef)
                    if(shark && shark.isActiveAndEnabled && shark.Charging){charge=1;break;}
            }
            target=charge;
        }
        tension=Mathf.MoveTowards(tension,target,Time.deltaTime*(target>tension?.58f:.21f));
        score.pitch=threat?.97f+.07f*tension:1+.018f*tension;
        MixScore();
    }
    void MixScore()
    {
        // Leave space for the hydrophone warning and dialogue during attacks.
        float level=threat?.61f+.39f*tension:commute?.78f+.22f*tension:reef!=null?1-.36f*tension:1;
        score.volume=gain*levels[0]*levels[1]*level;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Preferences(){
        Bold=PlayerPrefs.GetInt("Abyss.Bold")==1;
        difficulty=Mathf.Clamp(PlayerPrefs.GetInt("Abyss.Challenge",1),0,2);
        Fov=Mathf.Clamp(PlayerPrefs.GetInt("Abyss.Fov",75),60,100);
        Invert=PlayerPrefs.GetInt("Abyss.Invert")==1;
        Sway=PlayerPrefs.GetInt("Abyss.Sway",1)==1;
        CaptionSize=Mathf.Clamp(PlayerPrefs.GetInt("Abyss.Caption",19),15,25);
    }
    public static void ApplyView(Movement player){
        player.normalFOV=Fov;player.runFOV=Fov+10;
    }
    public static bool Bold {get;private set;}
    static readonly string[] categories={"Audio","Camera","Language","Subtitles","Difficulty","Graphics"};
    static readonly Tab[] pagesByCategory={Tab.Audio,Tab.Camera,Tab.Languages,Tab.Subtitles,Tab.Controls,Tab.Graphics};
    static float Sensitivity=>Mathf.Clamp(SettingsManager.Instance?SettingsManager.Instance.mouseSensitivity:PlayerPrefs.GetFloat("MouseSensitivity",1),.1f,5);
    int Category=>System.Array.IndexOf(pagesByCategory,tab);
    int Count=>tab switch{
        Tab.Main=>HasBag?5:4,Tab.Audio or Tab.Languages=>3,Tab.Camera=>4,
        Tab.Subtitles=>3,Tab.Controls=>1,Tab.Graphics=>4,Tab.Settings=>categories.Length,_=>5};
    static readonly string[] presets={"Low","Medium","High","Cinematic"};
    internal static int PictureQuality=>SettingsManager.Instance?SettingsManager.Instance.Preset:Mathf.Clamp(PlayerPrefs.GetInt("GraphicsPreset",2),0,3);
    internal static float Exposure=>SettingsManager.Instance?SettingsManager.Instance.brightness:PlayerPrefs.GetFloat("Brightness",0);
    static string GraphicLabel(int row)=>row switch{
        0=>"Quality     "+presets[PictureQuality],
        1=>"Brightness     "+Exposure.ToString("+0.0;-0.0;0.0"),
        2=>"Light bloom     "+(PlayerPrefs.GetInt("Abyss.Bloom",1)==1?"On":"Off"),
        _=>"Film grain     "+(PlayerPrefs.GetInt("Abyss.Grain",1)==1?"On":"Off")
    };
    void Picture(int direction)
    {
        if(index==0){
            int quality=(PictureQuality+direction+4)%4;
            if(SettingsManager.Instance)SettingsManager.Instance.SetQuality(quality);
            else{
                PlayerPrefs.SetInt("GraphicsPreset",quality);
                CampaignScene.UpdateCameras(gameObject.scene,quality);
            }
        }else if(index==1){
            float next=Mathf.Clamp(Mathf.Round(Exposure*10+direction)/10,-2,2);
            if(SettingsManager.Instance)SettingsManager.Instance.SetBrightness(next);
            else{
                PlayerPrefs.SetFloat("Brightness",next);
                CampaignScene.SetBrightness(next);
            }
        }else{
            string key=index==2?"Abyss.Bloom":"Abyss.Grain";
            PlayerPrefs.SetInt(key,PlayerPrefs.GetInt(key,1)==1?0:1);
        }
        GetComponent<CampaignScene>()?.ApplyPicture();
    }
    void Adjust(int direction)
    {
        if(tab==Tab.Settings){
            tab=pagesByCategory[index];
            index=tab==Tab.Languages?CampaignText.Language:0;
        }else if(tab==Tab.Graphics)Picture(direction);
        else if(tab==Tab.Audio)SetLevel(index,levels[index]+direction*.05f);
        else if(tab==Tab.Languages)CampaignText.Choose(index);
        else if(tab==Tab.Camera){
            if(index==3){
                float old=Sensitivity;
                float next=Mathf.Clamp(old+direction*.1f,.1f,5);
                var actor=FindFirstObjectByType<Movement>(FindObjectsInactive.Include);
                if(actor)actor.mouseSensitivity*=next/old;
                if(SettingsManager.Instance)SettingsManager.Instance.SetMouseSensitivity(next);
                else PlayerPrefs.SetFloat("MouseSensitivity",next);
                return;
            }
            if(index==0){
                Fov=Mathf.Clamp(Fov+direction*5,60,100);
                PlayerPrefs.SetInt("Abyss.Fov",Fov);
                var player=FindFirstObjectByType<Movement>(FindObjectsInactive.Include);
                if(player)ApplyView(player);
            }else if(index==1){
                Invert=!Invert;PlayerPrefs.SetInt("Abyss.Invert",Invert?1:0);
            }else if(index==2){
                Sway=!Sway;PlayerPrefs.SetInt("Abyss.Sway",Sway?1:0);
            }
        }else if(tab==Tab.Subtitles){
            if(index==2){
                cues=!cues;
                PlayerPrefs.SetInt("Abyss.SoundCues",cues?1:0);
                cueUntil=0;
                return;
            }
            if(index==0){
                CaptionSize=Mathf.Clamp(CaptionSize+direction*2,15,25);
                PlayerPrefs.SetInt("Abyss.Caption",CaptionSize);
            }else{
                Bold=!Bold;PlayerPrefs.SetInt("Abyss.Bold",Bold?1:0);
            }
        }else if(tab==Tab.Controls){
            difficulty=(difficulty+direction+3)%3;
            PlayerPrefs.SetInt("Abyss.Challenge",difficulty);
        }
    }
    string Summary()=>index switch{
        0=>$"{audioLabels[0]}    {levels[0]:P0}\n{audioLabels[1]}    {levels[1]:P0}\n{audioLabels[2]}    {levels[2]:P0}",
        1=>$"Field of view    {Fov}\u00b0\nLook sensitivity    {Sensitivity:0.0}",
        2=>CampaignText.Names[CampaignText.Language],
        3=>"Subtitle size    "+CaptionSize+"\nBold subtitles    "+(Bold?"On":"Off"),
        5=>GraphicLabel(0)+"\n"+GraphicLabel(1),
        _=>modes[difficulty]
    };
    string Option(int i){
        if(tab==Tab.Graphics)return GraphicLabel(i);
        if(tab==Tab.Settings)return categories[i]+"   >";
        if(tab==Tab.Languages)return (CampaignText.Language==i?"[x]    ":"[ ]    ")+CampaignText.Names[i];
        if(tab==Tab.Camera)return i switch{
            0=>"Field of view     "+Fov+"\u00b0",1=>"Invert mouse     "+(Invert?"On":"Off"),
            2=>"Camera sway     "+(Sway?"On":"Off"),_=>"Look sensitivity     "+Sensitivity.ToString("0.0")};
        if(tab==Tab.Subtitles)return i==2?"Sound cues     "+(cues?"On":"Off"):i==0?"Subtitle size     "+CaptionSize:"Bold subtitles     "+(Bold?"On":"Off");
        if(tab==Tab.Controls)return "Difficulty     "+modes[difficulty];
        return $"{audioLabels[i]}     {Mathf.RoundToInt(levels[i]*100)}%";
    }
    Tab tab;
    public static bool Open {get;private set;}
    bool owner,back,oldVisible,oldMuted;
    CursorLockMode oldLock;
    float previous;
    RectTransform panel;
    GameObject overlay;
    TMP_Text title,footer,article,heading;
    readonly TMP_Text[] labels=new TMP_Text[categories.Length];
    readonly Image[] rows=new Image[categories.Length],bars=new Image[3];
    readonly float[] levels=new float[3];
    static readonly string[] keys={"Volume","Abyss.Music","Abyss.Effects"};
    static readonly string[] audioLabels={"MASTER","MUSIC","SOUND EFFECTS"};
    static readonly string[] menu={"Resume","Settings","Field journal","Return to lobby","Inventory"};
    static readonly string[] entries={"The signal","Pressure test","Transfer order","Cargo manifest","Cabin recording"};
    static readonly string[] pages={
        "We shut down the sonar. The pulse came back anyway, in groups of three. It was coming from inside the intake.",
        "The sample survived decompression. When the technician spoke, the membrane moved to the rhythm of her voice.",
        "The director ordered us to seal the specimen in a ballast cartridge. It leaves for orbit with the next supply flight.",
        "One unlisted cartridge, loaded at the deep station. Somewhere between the airlock and the cargo bay, the seal went missing.",
        "The recorder caught the director asking to come in. We had already left Earth. The voice came from the other side of the vent."};
    static readonly Color mint=new(.39f,.94f,.87f),ink=new(.028f,.063f,.081f),muted=new(.58f,.7f,.73f);
    bool confirmUnsavedExit;
    int index,drag=-1;
    AudioSource score;
    float gain;
    public static float Music => PlayerPrefs.GetFloat(keys[0],1)*PlayerPrefs.GetFloat(keys[1],1);
    float elapsed,receipt;
    TMP_Text transmission;

    void Start()
    {
        captions=this;
        cues=PlayerPrefs.GetInt("Abyss.SoundCues",0)==1;
        for(int i=0;i<3;i++)levels[i]=Mathf.Clamp01(PlayerPrefs.GetFloat(keys[i],1));
        string scene=gameObject.scene.name;
        if(scene=="RocketLaunching_Scene")
            transmission=Text(CanvasRoot("Flight recorder",280).transform,"",new Vector2(0,-195),new Vector2(620,54),17,mint);
        if(scene!="RocketLaunching_Scene"){
            string clip=scene switch {
                "SeaDiving_Scene"=>"Soundings","UnderWaterBase_Scene"=>"Bulkheads",
                "OpeningCutScene" or "SpaceShipHorrorStart_Scene"=>"ColdOrbit",_=>"WindowSeat"};
            if(scene=="RideToWork")commute=FindFirstObjectByType<Car>();
            if(scene=="SeaDiving_Scene")reef=FindObjectsByType<Shark>(FindObjectsSortMode.None);
            gain=clip=="ColdOrbit"?.2f:clip=="Bulkheads"?.105f:.14f;
            score=gameObject.AddComponent<AudioSource>();
            score.bypassReverbZones=true;score.ignoreListenerVolume=true;score.playOnAwake=false;score.loop=true;
            score.clip=Resources.Load<AudioClip>("StreetAudio/"+clip);
            foreach(var s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if(!s.clip || s==score)continue;
                if(s.clip.name.Contains("quietphase-slow-ambient") || s.clip.name=="CarMusik")
                {s.Stop();s.mute=true;}
                if(s.clip.name.Contains("submarine-33709"))s.volume=.21f;
            }
        }
        ApplyVolume();
        if(score && score.clip)score.Play();
    }

    public bool ToggleRadio()
    {
        if(!score)return false;
        score.mute=!score.mute;
        return !score.mute;
    }

    public void Track(ShipStalker enemy){threat=enemy;}
    void ApplyVolume()
    {
        AudioListener.volume=levels[0]*levels[2];
        if(score)MixScore();
    }
    static Canvas CanvasRoot(string name,int order)
    {
        var c=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=order;
        var scaler=c.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1120,650);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        return c;
    }
    static T Part<T>(Transform parent,string name,Vector2 point,Vector2 size,Color color) where T:Graphic
    {
        var g=new GameObject(name,typeof(RectTransform),typeof(T)).GetComponent<T>();
        g.transform.SetParent(parent,false);g.rectTransform.anchoredPosition=point;
        g.rectTransform.sizeDelta=size;g.color=color;g.raycastTarget=false;return g;
    }
    static TMP_Text Text(Transform parent,string caption,Vector2 pos,Vector2 size,int px,Color color)
    {
        var t=Part<TextMeshProUGUI>(parent,"Caption",pos,size,color);
        CampaignText.Register(t);t.fontSize=px;t.text=caption;t.alignment=TextAlignmentOptions.Left;
        return t;
    }
    RawImage edge;
    AudioSource archive;
    int loadedPage=-1;
    RectTransform tape;
    TMP_Text transport;
    readonly Image[] peaks=new Image[46];

    void PrepareTape(){
        var strip=Part<Image>(panel,"Journal audio",new Vector2(193,-148),new Vector2(316,55),ink);
        tape=strip.rectTransform;
        transport=Text(tape,"",new Vector2(0,11),new Vector2(294,23),14,mint);
        for(int i=0;i<peaks.Length;i++)
            peaks[i]=Part<Image>(tape,"Sample",new Vector2(i*6.4f-144,-11),new Vector2(4,3),muted);
        archive=tape.gameObject.AddComponent<AudioSource>();
        archive.playOnAwake=false;
        archive.spatialBlend=0;
        archive.ignoreListenerPause=true;
        archive.bypassReverbZones=true;
        archive.priority=14;
        archive.volume=.78f;
        tape.gameObject.SetActive(false);
    }

    void JournalAudio(bool play){
        bool readable=tab==Tab.Journal && StationRecord.Collected(index+1);
        if(!readable){
            if(tape.gameObject.activeSelf){archive.Stop();tape.gameObject.SetActive(false);}
            return;
        }
        tape.gameObject.SetActive(true);
        if(loadedPage!=index){
            archive.Stop();
            loadedPage=index;
            archive.clip=CampaignVoice.Clip("log"+index);
            if(archive.clip){
                int segment=Mathf.Max(1,archive.clip.samples/peaks.Length);
                var pcm=new float[segment*archive.clip.channels];
                for(int i=0;i<peaks.Length;i++){
                    float strength=0;
                    if(archive.clip.GetData(pcm,segment*i))
                        foreach(float v in pcm)strength+=v*v;
                    peaks[i].rectTransform.sizeDelta=new Vector2(4,Mathf.Clamp(135*Mathf.Sqrt(strength/pcm.Length),2,20));
                }
            }
        }
        if(!archive.clip){tape.gameObject.SetActive(false);return;}
        if(play){
            if(archive.isPlaying)archive.Stop();
            else archive.Play();
        }
        bool running=archive.isPlaying;
        float progress=running?archive.time/Mathf.Max(.01f,archive.clip.length):0;
        for(int i=0;i<peaks.Length;i++)
            peaks[i].color=i<progress*peaks.Length?mint:new Color(.24f,.39f,.42f);
        transport.text=(running?"[Enter]  Stop recording":"[Enter]  Play recording")+"     "+
            (running?Mathf.FloorToInt(archive.time):0)+" / "+Mathf.CeilToInt(archive.clip.length)+" s";
    }
    Texture2D paper;
    void MakeEdge()
    {
        paper=new Texture2D(72,512,TextureFormat.RGBA32,false);
        paper.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<512;y++){
            float cut=19+28*Mathf.PerlinNoise(.5f,y*.018f)+15*Mathf.PerlinNoise(.2f,y*.24f);
            for(int x=0;x<72;x++){
                float shade=.68f+.24f*Mathf.PerlinNoise(x*.33f,y*.51f);
                if(cut-x<4)shade=1;
                paper.SetPixel(x,y,new Color(shade,shade,shade,x<cut && (x-12)*(x-12)+(y%85-42)*(y%85-42)>33?1:0));
            }
        }
        paper.Apply(false,true);
        edge=Part<RawImage>(panel,"Torn binding",new Vector2(11,-16),new Vector2(34,264),new Color(.72f,.68f,.55f));
        edge.texture=paper;
    }
    void Build()
    {
        overlay=CanvasRoot("Pause",32760).gameObject;
        var shade=Part<Image>(overlay.transform,"Shade",Vector2.zero,Vector2.zero,new Color(.005f,.016f,.022f,.85f));
        shade.raycastTarget=true;shade.rectTransform.anchorMin=Vector2.zero;shade.rectTransform.anchorMax=Vector2.one;
        panel=Part<Image>(overlay.transform,"Console",Vector2.zero,new Vector2(814,494),ink).rectTransform;
        Part<Image>(panel,"Rule",new Vector2(0,246),new Vector2(814,2),mint);
        title=Text(panel,"",new Vector2(0,177),new Vector2(726,66),34,Color.white);
        footer=Text(panel,"",new Vector2(0,-201),new Vector2(726,32),14,muted);
        for(int i=0;i<rows.Length;i++){
            rows[i]=Part<Image>(panel,"Option",new Vector2(-188,103-50*i),new Vector2(350,46),ink);
            labels[i]=Text(rows[i].transform,"",Vector2.zero,new Vector2(312,44),18,Color.white);
            if(i<3){
                var track=Part<Image>(rows[i].transform,"Level",new Vector2(0,-20),new Vector2(350,3),ink);
                bars[i]=Part<Image>(track.transform,"Value",Vector2.zero,new Vector2(350,3),mint);
                bars[i].rectTransform.pivot=new Vector2(0,.5f);bars[i].rectTransform.anchoredPosition=new Vector2(-175,0);
            }
        }
        heading=Text(panel,"",new Vector2(193,91),new Vector2(316,55),19,mint);
        article=Text(panel,"",new Vector2(193,-36),new Vector2(316,192),17,muted);
        MakeEdge();
        PrepareTape();
        article.alignment=TextAlignmentOptions.TopLeft;
    }
    void Pause()
    {
        if(ScenePassage.Busy || Time.timeScale<=0)return;
        if(!overlay)Build();
        bag=FindFirstObjectByType<inventory>();
        overlay.SetActive(true);owner=Open=true;
        oldLock=Cursor.lockState;oldVisible=Cursor.visible;oldMuted=AudioListener.pause;
        previous=Time.timeScale;Time.timeScale=0;AudioListener.pause=true;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        tab=Tab.Main;index=0;drag=-1;Draw();
    }
    void Close()
    {
        if(!owner)return;
        FinishView();
        if(archive)archive.Stop();
        confirmUnsavedExit=false;
        owner=Open=false;
        if(overlay)overlay.SetActive(false);
        Time.timeScale=previous;AudioListener.pause=oldMuted;
        Cursor.lockState=oldLock;Cursor.visible=oldVisible;
        PlayerPrefs.Save();
    }
    void OnDestroy()
    {
        Close();
        if(overlay)Destroy(overlay);
        if(paper)Destroy(paper);
    }
    void Back()
    {
        if(tab==Tab.Main){back=true;return;}
        if(tab==Tab.Inspect)FinishView();
        PlayerPrefs.Save();int category=Category;drag=-1;index=category<0?0:category;tab=category<0?Tab.Main:Tab.Settings;
    }
    void LateUpdate()
    {
        if(cueGroup)cueGroup.alpha=Open || !cues || ScenePassage.Busy?0:Mathf.Clamp01((cueUntil-Time.time)*4);
        if(!owner)return;
        if(back){back=false;Close();return;}
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    void Update()
    {
        var k=Keyboard.current;var m=Mouse.current;
        var pad=Gamepad.current;
        UpdateScore();
        bool escape=(k!=null && k.escapeKey.wasPressedThisFrame) ||
            (pad!=null && (pad.startButton.wasPressedThisFrame || (owner && pad.buttonEast.wasPressedThisFrame)));
        if(!owner)
        {
            if(escape){Pause();return;}
            if(transmission){
                elapsed+=Time.deltaTime;
                int id=elapsed>10 && !StationRecord.Collected(5)?5:4;
                if(elapsed>1 && elapsed>=receipt && !StationRecord.Collected(id) && k!=null && k.fKey.wasPressedThisFrame){
                    PlayerPrefs.SetInt(CampaignSave.Key("Abyss.Note."+id),1);PlayerPrefs.Save();CampaignSave.Write();receipt=elapsed+1.6f;
                }
                transmission.text=elapsed<receipt?"RECORD SAVED    /    ESC   Field journal":
                    elapsed<=1 || StationRecord.Collected(id)?"":"[F]    Recover flight record    /    "+entries[id-1];
            }
            return;
        }
        if(escape){Back();Draw();return;}
        if(tab==Tab.Inspect){InspectInput(k,m,pad);return;}
        int count=Count;
        if(pad!=null){
            if(pad.dpad.up.wasPressedThisFrame)index=(index+count-1)%count;
            if(pad.dpad.down.wasPressedThisFrame)index=(index+1)%count;
        }
        if(k!=null){
            if(k.upArrowKey.wasPressedThisFrame)index=(index+count-1)%count;
            if(k.downArrowKey.wasPressedThisFrame)index=(index+1)%count;
        }
        bool choose=(k!=null && k.enterKey.wasPressedThisFrame) || (pad!=null && pad.buttonSouth.wasPressedThisFrame);
        if(m!=null)
        {
            var p=m.position.ReadValue();
            if(!m.leftButton.isPressed)drag=-1;
            if(drag<0 && (m.delta.ReadValue().sqrMagnitude>0 || m.leftButton.wasPressedThisFrame)){
                for(int i=0;i<count;i++)if(RectTransformUtility.RectangleContainsScreenPoint(rows[i].rectTransform,p)){
                    index=i;
                    if(m.leftButton.wasPressedThisFrame){
                        if(tab==Tab.Audio && i<3)drag=i;else choose=true;
                    }
                }
                if(m.leftButton.wasPressedThisFrame && RectTransformUtility.RectangleContainsScreenPoint(footer.rectTransform,p)){
                    Back();Draw();return;
                }
            }
            if(drag>=0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(rows[drag].rectTransform,p,null,out var pos))
                SetLevel(drag,.5f+pos.x/350);
        }
        if(tab==Tab.Journal){
            bool pressed=m!=null && m.leftButton.wasPressedThisFrame &&
                RectTransformUtility.RectangleContainsScreenPoint(tape,m.position.ReadValue());
            if(pressed || choose)JournalAudio(true);
        }
        if(tab==Tab.Settings || Category>=0){
            if((k!=null && k.leftArrowKey.wasPressedThisFrame) || (pad!=null && pad.dpad.left.wasPressedThisFrame))Adjust(-1);
            else if(choose || (k!=null && k.rightArrowKey.wasPressedThisFrame) || (pad!=null && pad.dpad.right.wasPressedThisFrame))Adjust(1);
            choose=false;
        }
        if(choose && tab==Tab.Main)
        {
            if(index==0){back=true;return;}
            if(index==4 && HasBag){tab=Tab.Inspect;slot=Mathf.Clamp(bag.cci,0,bag.inv.Length-1);ViewItem(0);return;}
            if(index==3){
                CampaignSave.Write();
                if(CampaignSave.Failed && !confirmUnsavedExit){
                    confirmUnsavedExit=true;
                    Draw();
                    return;
                }
                Close();Time.timeScale=1;AudioListener.pause=false;SceneManager.LoadScene("Lobby_Scene");return;}
            tab=index==1?Tab.Settings:Tab.Journal;index=0;
        }
        Draw();
    }
    void SetLevel(int i,float value)
    {
        levels[i]=Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(keys[i],levels[i]);
        if(i==0 && SettingsManager.Instance)SettingsManager.Instance.volume=levels[0];
        ApplyVolume();
    }
    void Draw()
    {
        int found=0;
        for(int i=1;i<=5;i++)if(StationRecord.Collected(i))found++;
        JournalAudio(false);
        bool book=tab==Tab.Journal, audio=tab==Tab.Settings || Category>=0;
        title.text=book?$"Field journal    /    {found} of 5":Category>=0?categories[Category]:audio?"Settings":"Paused";
        footer.text=tab==Tab.Main?"[ESC]  Resume       /       Arrow keys + Enter":"[ESC]  Back";
        for(int i=0;i<rows.Length;i++){
            bool active=i<Count;
            rows[i].gameObject.SetActive(active);
            if(!active)continue;
            rows[i].color=index==i?new Color(.095f,.258f,.27f):new Color(.053f,.108f,.13f);
            labels[i].color=index==i?mint:Color.white;
            labels[i].text=book?$"0{i+1}     "+(StationRecord.Collected(i+1)?entries[i]:"- -  page torn out  - -"):
                audio?Option(i):menu[i];
            if(i<3){
                bars[i].transform.parent.gameObject.SetActive(tab==Tab.Audio);
                bars[i].rectTransform.sizeDelta=new Vector2(levels[i]*350,3);
            }
        }
        edge.gameObject.SetActive(book && !StationRecord.Collected(index+1));
        heading.text=book?(found==5?"JOURNAL RESTORED":index<3?"DEEP STATION":"LAUNCH ARCHIVE"):tab==Tab.Audio?"SOUND MIX":audio?categories[tab==Tab.Settings?index:Category]:"FIELD LOG";
        article.fontSize=tab==Tab.Subtitles?CaptionSize:17;
        article.fontStyle=tab==Tab.Subtitles && Bold?FontStyles.Bold:FontStyles.Normal;
        article.text=book?(StationRecord.Collected(index+1)?pages[index]:"Only the torn edge remains.\n\n"+(index<3?"Search the service bays for a survey record.":"Press F during the launch sequence to save the recording.")):
            tab==Tab.Graphics?"Use Left and Right to adjust the image.":tab==Tab.Controls?"Affects driving assistance, shark attacks and the ship hunt.":tab==Tab.Settings?Summary()+"\n\n[Enter]":tab==Tab.Languages?CampaignText.Names[index]+"\n\n[Enter]":tab==Tab.Subtitles && index==2?"Behind   /   Heavy footsteps":tab==Tab.Subtitles?"Three pulses. Compare with a station panel.":tab==Tab.Camera?"[<]  [>]    /    Enter\n\nWASD    /    Shift    /    Ctrl\nE   /   F   /   Q   /   Space":
            audio?"Drag a level or use Left and Right.\n\nMaster affects the entire game. Music and effects are adjusted separately.":
            CampaignSave.Failed ? (confirmUnsavedExit?"Could not save. Select Lobby again to leave without saving.":"Could not save. Check free disk space.") :
            $"Recovered pages    {found} / 5\n\nThe game is paused. Returning to the lobby ends this scene. Collected records are saved.";
    }
}
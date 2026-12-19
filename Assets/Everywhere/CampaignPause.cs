using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Uses a dedicated overlay and unscaled input, even during animated sequences
// with no player, EventSystem or active gameplay camera.
[DefaultExecutionOrder(-900)]
public sealed class CampaignPause : MonoBehaviour
{
    enum Tab { Main, Audio, Journal, Controls }
    public static bool Invert {get;private set;}
    public static bool Sway {get;private set;}=true;
    public static int CaptionSize {get;private set;}=19;
    static int Fov;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Preferences(){
        Fov=Mathf.Clamp(PlayerPrefs.GetInt("Abyss.Fov",75),60,100);
        Invert=PlayerPrefs.GetInt("Abyss.Invert")==1;
        Sway=PlayerPrefs.GetInt("Abyss.Sway",1)==1;
        CaptionSize=Mathf.Clamp(PlayerPrefs.GetInt("Abyss.Caption",19),15,25);
    }
    public static void ApplyView(Movement player){
        player.normalFOV=Fov;player.runFOV=Fov+10;
    }
    void Adjust(int direction)
    {
        if(tab==Tab.Audio){
            if(index<3)SetLevel(index,levels[index]+direction*.05f);
            else if(index==3)CampaignText.Choose((CampaignText.Language+direction+3)%3);
            else {tab=Tab.Controls;index=0;}
        }else if(tab==Tab.Controls){
            if(index==0){
                Fov=Mathf.Clamp(Fov+direction*5,60,100);
                PlayerPrefs.SetInt("Abyss.Fov",Fov);
                var player=FindFirstObjectByType<Movement>(FindObjectsInactive.Include);
                if(player)ApplyView(player);
            }else if(index==1){
                Invert=!Invert;PlayerPrefs.SetInt("Abyss.Invert",Invert?1:0);
            }else if(index==2){
                Sway=!Sway;PlayerPrefs.SetInt("Abyss.Sway",Sway?1:0);
            }else if(index==3){
                CaptionSize=Mathf.Clamp(CaptionSize+direction*2,15,25);
                PlayerPrefs.SetInt("Abyss.Caption",CaptionSize);
            }else Back();
        }
    }
    string Option(int i){
        if(tab==Tab.Controls)return i switch{
            0=>"Field of view     "+Fov+"°",1=>"Invert mouse     "+(Invert?"On":"Off"),
            2=>"Camera sway     "+(Sway?"On":"Off"),3=>"Subtitle size     "+CaptionSize,_=>"[ESC]  Audio settings"};
        if(i<3)return $"{audioLabels[i]}     {Mathf.RoundToInt(levels[i]*100)}%";
        return i==3?"Language     "+CampaignText.Names[CampaignText.Language]:"Controls   >";
    }
    Tab tab;
    public static bool Open {get;private set;}
    bool owner,back,oldVisible,oldMuted;
    CursorLockMode oldLock;
    float previous;
    RectTransform panel;
    GameObject overlay;
    TMP_Text title,footer,article,heading;
    readonly TMP_Text[] labels=new TMP_Text[5];
    readonly Image[] rows=new Image[5],bars=new Image[3];
    readonly float[] levels=new float[3];
    static readonly string[] keys={"Volume","Abyss.Music","Abyss.Effects"};
    static readonly string[] audioLabels={"MASTER","MUSIC","SOUND EFFECTS"};
    static readonly string[] menu={"Resume","Audio settings","Field journal","Return to lobby"};
    static readonly string[] entries={"The signal","Pressure test","Transfer order","Cargo manifest","Cabin recording"};
    static readonly string[] pages={
        "We shut down the sonar. The pulse came back anyway, in groups of three. It was coming from inside the intake.",
        "The sample survived decompression. When the technician spoke, the membrane moved to the rhythm of her voice.",
        "The director ordered us to seal the specimen in a ballast cartridge. It leaves for orbit with the next supply flight.",
        "One unlisted cartridge, loaded at the deep station. Somewhere between the airlock and the cargo bay, the seal went missing.",
        "The recorder caught the director asking to come in. We had already left Earth. The voice came from the other side of the vent."};
    static readonly Color mint=new(.39f,.94f,.87f),ink=new(.028f,.063f,.081f),muted=new(.58f,.7f,.73f);
    int index,drag=-1;
    AudioSource score;
    float gain;
    public static float Music => PlayerPrefs.GetFloat(keys[0],1)*PlayerPrefs.GetFloat(keys[1],1);
    float elapsed,receipt;
    TMP_Text transmission;

    void Start()
    {
        for(int i=0;i<3;i++)levels[i]=Mathf.Clamp01(PlayerPrefs.GetFloat(keys[i],1));
        string scene=gameObject.scene.name;
        if(scene=="RocketLaunching_Scene")
            transmission=Text(CanvasRoot("Flight recorder",280).transform,"",new Vector2(0,-195),new Vector2(620,54),17,mint);
        if(scene!="RocketLaunching_Scene"){
            string clip=scene switch {
                "SeaDiving_Scene"=>"Soundings","UnderWaterBase_Scene"=>"Bulkheads",
                "SpaceShipHorrorStart_Scene"=>"ColdOrbit",_=>"WindowSeat"};
            gain=clip=="ColdOrbit"?.2f:clip=="Bulkheads"?.105f:.14f;
            score=gameObject.AddComponent<AudioSource>();
            score.ignoreListenerVolume=true;score.playOnAwake=false;score.loop=true;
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

    void ApplyVolume()
    {
        AudioListener.volume=levels[0]*levels[2];
        if(score)score.volume=gain*levels[0]*levels[1];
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
        for(int i=0;i<5;i++){
            rows[i]=Part<Image>(panel,"Option",new Vector2(-188,94-55*i),new Vector2(350,48),ink);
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
        article.alignment=TextAlignmentOptions.TopLeft;
    }
    void Pause()
    {
        if(ScenePassage.Busy || Time.timeScale<=0)return;
        if(!overlay)Build();
        overlay.SetActive(true);owner=Open=true;
        oldLock=Cursor.lockState;oldVisible=Cursor.visible;oldMuted=AudioListener.pause;
        previous=Time.timeScale;Time.timeScale=0;AudioListener.pause=true;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        tab=Tab.Main;index=0;drag=-1;Draw();
    }
    void Close()
    {
        if(!owner)return;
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
        PlayerPrefs.Save();index=0;drag=-1;tab=tab==Tab.Controls?Tab.Audio:Tab.Main;
    }
    void LateUpdate()
    {
        if(!owner)return;
        if(back){back=false;Close();return;}
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    void Update()
    {
        var k=Keyboard.current;var m=Mouse.current;
        bool escape=k!=null && k.escapeKey.wasPressedThisFrame;
        if(!owner)
        {
            if(escape){Pause();return;}
            if(transmission){
                elapsed+=Time.deltaTime;
                int id=elapsed>10 && !StationRecord.Collected(5)?5:4;
                if(elapsed>1 && elapsed>=receipt && !StationRecord.Collected(id) && k!=null && k.fKey.wasPressedThisFrame){
                    PlayerPrefs.SetInt("Abyss.Note."+id,1);PlayerPrefs.Save();CampaignSave.Write();receipt=elapsed+1.6f;
                }
                transmission.text=elapsed<receipt?"RECORD SAVED    /    ESC   Field journal":
                    elapsed<=1 || StationRecord.Collected(id)?"":"[F]    Recover flight record    /    "+entries[id-1];
            }
            return;
        }
        if(escape){Back();Draw();return;}
        int count=tab==Tab.Main?4:5;
        if(k!=null){
            if(k.upArrowKey.wasPressedThisFrame)index=(index+count-1)%count;
            if(k.downArrowKey.wasPressedThisFrame)index=(index+1)%count;
        }
        bool choose=k!=null && k.enterKey.wasPressedThisFrame;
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
        if(tab==Tab.Audio || tab==Tab.Controls){
            if(k!=null && k.leftArrowKey.wasPressedThisFrame)Adjust(-1);
            else if(choose || (k!=null && k.rightArrowKey.wasPressedThisFrame))Adjust(1);
            choose=false;
        }
        if(choose && tab==Tab.Main)
        {
            if(index==0){back=true;return;}
            if(index==3){CampaignSave.Write();Close();Time.timeScale=1;AudioListener.pause=false;SceneManager.LoadScene("Lobby_Scene");return;}
            tab=index==1?Tab.Audio:Tab.Journal;index=0;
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
        bool book=tab==Tab.Journal, audio=tab==Tab.Audio || tab==Tab.Controls;
        title.text=book?$"Field journal    /    {found} of 5":tab==Tab.Controls?"Controls":audio?"Audio settings":"Paused";
        footer.text=tab==Tab.Main?"[ESC]  Resume       /       Arrow keys + Enter":"[ESC]  Back to pause menu";
        for(int i=0;i<5;i++){
            bool active=book || audio || i<4;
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
        heading.text=book?(found==5?"JOURNAL RESTORED":index<3?"DEEP STATION":"LAUNCH ARCHIVE"):tab==Tab.Controls?"Accessibility":audio?"SOUND MIX":"FIELD LOG";
        article.text=book?(StationRecord.Collected(index+1)?pages[index]:"Only the torn edge remains.\n\n"+(index<3?"Search the service bays for a survey record.":"Press F during the launch sequence to save the recording.")):
            tab==Tab.Controls?"[<]  [>]    /    Enter\n\nWASD    /    Shift    /    Ctrl\nE   /   F   /   Q   /   Space":
            audio?"Drag a level or use Left and Right.\n\nMaster affects the entire game. Music and effects are adjusted separately.":
            $"Recovered pages    {found} / 5\n\nThe game is paused. Returning to the lobby ends this scene. Collected records are saved.";
    }
}
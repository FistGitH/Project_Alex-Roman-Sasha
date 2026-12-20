using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ShipBossCall : MonoBehaviour
{
    [SerializeField] private Texture2D handset;
    [SerializeField] private AudioClip ringtone;
    [SerializeField] private AudioClip transmission;

    private enum Phase { Waiting, Ringing, Talking, Disconnected, Finished }
    private Phase phase;
    public bool Completed => phase == Phase.Finished;
    private AudioSource phone;
    private float elapsed;
    private AudioClip[] phrases;
    private int line;
    static readonly string[] captions={
        "What the hell are you doing in SPACE?!","All right. Forget it.",
        "We got you a line to the people at NASA.","Relax. They will tell you what to do.","Uh... probably."
    };
    private GUIStyle heading;
    private GUIStyle body;

    private void Awake()
    {
        phone = gameObject.AddComponent<AudioSource>();
        phone.playOnAwake = false;
        phone.spatialBlend = 0f;
        phone.priority = 16;
    }

    private void Update()
    {
        if (Time.timeScale == 0f || AudioListener.pause)
            return;

        elapsed += Time.deltaTime;
        switch (phase)
        {
            case Phase.Waiting when elapsed >= 2f:
                phase = Phase.Ringing;
                phone.clip = ringtone;
                phone.volume = 0.55f;
                phone.loop = true;
                phone.Play();
                break;
            case Phase.Ringing when Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame:
                phase = Phase.Talking;
                phone.Stop();
                phone.loop = false;
                phrases=CampaignVoice.Sequence("boss",captions.Length);
                if(phrases!=null)phone.outputAudioMixerGroup=Resources.Load<CampaignArt>("CampaignArt").phoneBus;
                phone.clip = phrases==null?transmission:phrases[0];
                phone.volume = 0.92f;
                phone.Play();
                break;
            case Phase.Talking when !phone.isPlaying:
                if(phrases!=null && line+1<phrases.Length){
                    phone.clip=phrases[++line];
                    phone.Play();
                    break;
                }
                phase = Phase.Disconnected;
                elapsed = 0f;
                break;
            case Phase.Disconnected when elapsed >= 2.2f:
                phase = Phase.Finished;
                enabled = false;
                break;
        }
    }

    // Cue times follow the edited voice track, including the pause before "probably".
    private static string Subtitle(float seconds)
    {
        if (seconds < 2.144f) return "What the hell are you doing in SPACE?!";
        if (seconds < 4.582f) return "All right. Forget it.";
        if (seconds < 6.955f) return "We got you a line to the people at NASA.";
        if (seconds < 10.516f) return "Relax. They will tell you what to do.";
        return "Uh... probably.";
    }

    private void OnGUI()
    {
        if(CampaignPause.Open)return;
        if (phase == Phase.Waiting || phase == Phase.Finished) return;
        if (heading == null)
        {
            heading = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            heading.normal.textColor = HorrorUI.Signal;
            body = new GUIStyle(GUI.skin.label) { fontSize = 24, wordWrap = true };
            body.normal.textColor = Color.white;
        }

        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        Matrix4x4 matrix = GUI.matrix;
        Color color = GUI.color;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        bool incoming = phase == Phase.Ringing;
        Rect panel = incoming ? new Rect(width - 324, 38, 290, 86)
                              : new Rect((width - 720) / 2, height - 186, 720, 94);
        HorrorUI.DrawFrame(panel);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(panel.x + 16, panel.y + 22, 42, 42), handset, ScaleMode.ScaleToFit);
        CampaignText.Label(new Rect(panel.x + 76, panel.y + 8, panel.width - 84, 25),
            incoming ? "INCOMING CALL  /  BOSS" : "BOSS  /  COMMS", heading);
        string message = incoming ? "[E]  Answer" :
            phase == Phase.Disconnected ? "Connection lost." : phrases!=null?captions[line]:Subtitle(phone.time);
        body.fontStyle=CampaignPause.Bold?FontStyle.Bold:FontStyle.Normal;
        body.fontSize=Mathf.Min(25,CampaignPause.CaptionSize+2);
        CampaignText.Label(new Rect(panel.x + 76, panel.y + 34, panel.width - 90, 56), message, body);
        GUI.matrix = matrix;
        GUI.color = color;
    }
}

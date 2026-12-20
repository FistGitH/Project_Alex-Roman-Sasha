using System;
using System.IO;
using UnityEngine;

// One portable campaign slot. Scene transitions and completed objectives are
// safe restore points. Never serialize physics bodies or half-played animations.
public static class CampaignSave
{
    [Serializable] public sealed class Slot
    {
        public int version=1;
        public string scene,mission,ship;
        public int amount,completed,notes,pier,beacon,office;
        public string[] switches=Array.Empty<string>(),repairs=Array.Empty<string>(),keys=Array.Empty<string>(),tools=Array.Empty<string>();
        public int installed,carried;
        public long savedUtc;
        public string photo;
        public string check;
        public Dressing[] dressing=Array.Empty<Dressing>();
    }

    [Serializable] public sealed class Dressing
    {
        public string id;
        public bool broken;
        public Vector3 position;
        public Quaternion rotation;
        public float fill;
    }
    // Slot one keeps the original file and preference keys.
#if ABYSS_DEMO
    public static int Profile=>1;
    public static string Key(string key)=>"Demo."+key;
    static string FileName=>Path.Combine(Application.persistentDataPath,"demo-v1.json");
#else
    static int profile;
    public static int Profile=>profile>0?profile:(profile=Mathf.Clamp(PlayerPrefs.GetInt("Abyss.ActiveProfile",1),1,3));
    public static string Key(string key)=>Profile==1?key:"Campaign."+Profile+"."+key;
    static string FileName=>Path.Combine(Application.persistentDataPath,Profile==1?"campaign-v1.json":$"campaign-{Profile}-v1.json");
    internal static bool SelectProfile(int number)
    {
        if(number<1 || number>3 || number==Profile || ScenePassage.Busy ||
           UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Lobby_Scene")return false;
        profile=number;
        slot=null;
        requested=lastProgress=null;
        Failed=Recovered=Continuing=false;
        Revision++;
        PlayerPrefs.SetInt("Abyss.ActiveProfile",profile);
        PlayerPrefs.Save();
        if(MissionManager.Instance)MissionManager.Instance.ReloadProfile();
        return true;
    }
#endif
    static Slot slot;
    static string requested,lastProgress;
    public static Slot Data=>slot??=Read();
    public static bool Continuing {get;private set;}
    public static bool Recovered {get;private set;}
    public static bool Failed {get;private set;}
    public static int Revision {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){
#if !ABYSS_DEMO
        profile=0;
#endif
        slot=null;requested=lastProgress=null;Continuing=Recovered=Failed=false;Revision=0;
    }

    // Only the gameplay fields decide whether to rotate backups or retake a picture.
    static string Progress(Slot value){
        var photo=value.photo;var check=value.check;long stamp=value.savedUtc;
        value.photo=value.check="";value.savedUtc=0;
        try{
            string payload=JsonUtility.ToJson(value);
            // Empty extension retains the exact original v1 checkpoint layout.
            if(value.dressing==null || value.dressing.Length==0){
                int suffix=payload.LastIndexOf(",\"dressing\":",StringComparison.Ordinal);
                if(suffix>=0)return payload.Substring(0,suffix)+"}";
            }
            return payload;
        }
        finally{value.photo=photo;value.check=check;value.savedUtc=stamp;}
    }
    static string Checksum(string content){
        uint value=2166136261;
        foreach(char ch in content)value=unchecked((value^ch)*16777619);
        return value.ToString("X8");
    }

    internal static Slot ReadFile(string path){
        if(!File.Exists(path) || new FileInfo(path).Length>4194304)return null;
        var raw=File.ReadAllText(path);
        if(!raw.Contains("\"version\"") || !raw.Contains("\"scene\""))return null;
        var saved=JsonUtility.FromJson<Slot>(raw);
        if(saved==null || saved.version!=1 || (!string.IsNullOrEmpty(saved.scene) && !CampaignScene.Playable(saved.scene)))return null;
        if(saved.savedUtc!=0 || !string.IsNullOrEmpty(saved.check)){
            if(saved.savedUtc<=0 || saved.savedUtc>DateTime.MaxValue.Ticks ||
                Checksum(Progress(saved)+"|"+saved.savedUtc)!=saved.check)return null;
        }
        saved.dressing??=Array.Empty<Dressing>();
        if(saved.dressing.Length>64)return null;
        saved.switches??=Array.Empty<string>();saved.repairs??=Array.Empty<string>();
        saved.keys??=Array.Empty<string>();saved.tools??=Array.Empty<string>();
        return saved;
    }

    internal static Slot LoadBest(string path,out bool restored){
        restored=false;
        foreach(string candidate in new[]{path,path+".bak"}){
            try{
                var saved=ReadFile(candidate);
                if(saved==null)continue;
                restored=candidate!=path;
                return saved;
            }catch(Exception ex){Debug.LogWarning("Cannot read checkpoint: "+ex.Message);}
        }
        return new Slot();
    }

    static Slot Read(){
        var saved=LoadBest(FileName,out bool restored);
        bool imported = false;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        // Unity uses the product name for its save directory. Leave the old files intact.
        if (!File.Exists(FileName) && !File.Exists(FileName + ".bak"))
        {
            var parent = Directory.GetParent(Application.persistentDataPath);
            if (parent != null)
            {
                var oldPath = Path.Combine(parent.FullName, "Project_Alex-Roman-Sasha", Path.GetFileName(FileName));
                saved = LoadBest(oldPath, out restored);
                // Force the next checkpoint to be written in the new directory.
                imported = true;
            }
        }
#endif
        Recovered=restored;
        if(!imported && !restored && saved.savedUtc>0)lastProgress=Progress(saved);
        for(int i=1;i<=5;i++)if((saved.notes&(1<<i))!=0)PlayerPrefs.SetInt(CampaignSave.Key("Abyss.Note."+i),1);
        return saved;
    }

    public static void Begin(){
        SignalRelay.ResetRun();
        slot=new Slot();requested=lastProgress=null;Continuing=false;
        Write();
    }
    public static void Resume(string scene){
        requested=scene;
        if(scene=="TheLand_Scene" && !string.IsNullOrEmpty(Data.mission)){
            PlayerPrefs.SetString(CampaignSave.Key("CurrentMissionID"),Data.mission);
            PlayerPrefs.SetInt(CampaignSave.Key("CurrentMissionAmount"),Data.amount);
            PlayerPrefs.SetInt(CampaignSave.Key("CurrentMissionCompleted"),Data.completed);
        }
    }
    public static void Enter(string scene){
        Continuing=requested==scene && Data.scene==scene;
        requested=null;
        if(!CampaignScene.Playable(scene))return;
        if(Data.scene!=scene)slot=new Slot{scene=scene};
        Write();
    }
    public static void Write(){
        var s=Data;
        FieldStation.Capture(s);
        s.mission=PlayerPrefs.GetString(CampaignSave.Key("CurrentMissionID"),"");
        s.amount=PlayerPrefs.GetInt(CampaignSave.Key("CurrentMissionAmount"));
        s.completed=PlayerPrefs.GetInt(CampaignSave.Key("CurrentMissionCompleted"));
        s.notes=0;
        for(int i=1;i<=5;i++)if(StationRecord.Collected(i))s.notes|=1<<i;
        var progress=Progress(s);
        if(lastProgress==progress && !Failed)return;
        long before=s.savedUtc;
        var previous=s.check;
        s.savedUtc=DateTime.UtcNow.Ticks;
        s.check=Checksum(progress+"|"+s.savedUtc);
        if(!Commit(s,FileName,!Recovered)){
            s.savedUtc=before;s.check=previous;Failed=true;return;
        }
        lastProgress=progress;
        Failed=Recovered=false;
        Revision++;
    }

    internal static bool Commit(Slot value,string path,bool rotate){
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(value));
            if(ReadFile(path+".tmp")==null)throw new IOException("Invalid checkpoint");
            // A recovered backup must survive replacement of a damaged primary.
            if(File.Exists(path)){
                for(int attempt=0;;attempt++){
                    try{
                        File.Replace(path+".tmp",path,rotate?path+".bak":null);
                        break;
                    }catch(IOException) when(attempt<2 && File.Exists(path+".tmp") && File.Exists(path)){
                        // Brief file locks can coincide with a scanner reading the previous slot.
                        System.Threading.Thread.Sleep(8*(attempt+1));
                    }
                }
            }
            else File.Move(path+".tmp",path);
            return true;
        }catch(Exception ex){
            Debug.LogWarning("Checkpoint could not be written: "+ex.Message);
            return false;
        }
    }

    public static void AttachPhoto(int revision,byte[] jpg){
        if(Failed || revision!=Revision || jpg==null || jpg.Length>180000)return;
        var s=Data;
        var old=s.photo;
        s.photo=Convert.ToBase64String(jpg);
        if(!Commit(s,FileName,false))s.photo=old;
    }
}

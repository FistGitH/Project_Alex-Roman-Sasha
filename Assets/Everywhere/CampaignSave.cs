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
    }
    #if ABYSS_DEMO
    static string FileName=>Path.Combine(Application.persistentDataPath,"demo-v1.json");
#else
    static string FileName=>Path.Combine(Application.persistentDataPath,"campaign-v1.json");
#endif
    static Slot slot;
    public static Slot Data=>slot??=Read();
    public static bool Continuing {get;private set;}
    static string requested;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){slot=null;requested=null;Continuing=false;}

    static Slot Read(){
        foreach(var path in new[]{FileName,FileName+".bak"}){
            if(!File.Exists(path))continue;
            try{
                var saved=JsonUtility.FromJson<Slot>(File.ReadAllText(path));
                if(saved==null || saved.version!=1 || (!string.IsNullOrEmpty(saved.scene) && !CampaignScene.Playable(saved.scene)))continue;
                for(int i=1;i<=5;i++)if((saved.notes&(1<<i))!=0)PlayerPrefs.SetInt("Abyss.Note."+i,1);
                return saved;
            }catch(Exception ex){Debug.LogWarning("Cannot read checkpoint: "+ex.Message);}
        }
        return new Slot();
    }

    public static void Begin(){
        slot=new Slot();requested=null;Continuing=false;
        Write();
    }
    public static void Resume(string scene){
        requested=scene;
        if(scene=="TheLand_Scene" && !string.IsNullOrEmpty(Data.mission)){
            PlayerPrefs.SetString("CurrentMissionID",Data.mission);
            PlayerPrefs.SetInt("CurrentMissionAmount",Data.amount);
            PlayerPrefs.SetInt("CurrentMissionCompleted",Data.completed);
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
        s.mission=PlayerPrefs.GetString("CurrentMissionID","");
        s.amount=PlayerPrefs.GetInt("CurrentMissionAmount");
        s.completed=PlayerPrefs.GetInt("CurrentMissionCompleted");
        s.notes=0;
        for(int i=1;i<=5;i++)if(StationRecord.Collected(i))s.notes|=1<<i;
        try{
            var path=FileName;
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(s));
            if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");
            else File.Move(path+".tmp",path);
        }catch(Exception ex){Debug.LogWarning("Checkpoint could not be written: "+ex.Message);}
    }
}


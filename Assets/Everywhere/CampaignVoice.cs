using UnityEngine;

public static class CampaignVoice
{
    public static AudioClip Clip(string key)=>Resources.Load<AudioClip>("CampaignVoices/"+key);
    public static AudioClip[] Sequence(string prefix,int count)
    {
        var clips=new AudioClip[count];
        for(int i=0;i<count;i++){
            clips[i]=Clip(prefix+i);
            if(!clips[i])return null;
        }
        return clips;
    }
    public static void Alert(string key)
    {
        var clip=Clip(key);
        if(!clip)return;
        var source=new GameObject("Crew intercom").AddComponent<AudioSource>();
        source.clip=clip;
        source.volume=.67f;
        source.priority=18;
        source.Play();
        Object.Destroy(source.gameObject,clip.length+.2f);
    }
}

using UnityEngine;

// Only dedicated positional effects opt in. Dialogue, listener filters and music
// already have their own mix and must never be affected by this emitter.
[DisallowMultipleComponent]
public sealed class AcousticPath : MonoBehaviour
{
    AudioSource source;
    AudioLowPassFilter filter;
    float nextProbe,target=20000;
    bool audible;
    static AudioListener ear;

    public static void Bind(AudioSource sound){
        if(!sound || sound.spatialBlend<.5f || sound.GetComponent<AudioLowPassFilter>() ||
            sound.GetComponent<AudioListener>() || sound.GetComponents<AudioSource>().Length!=1)return;
        var path=sound.gameObject.AddComponent<AcousticPath>();
        path.source=sound;
        path.filter=sound.gameObject.AddComponent<AudioLowPassFilter>();
        path.filter.cutoffFrequency=20000;
    }

    internal static float Cutoff(Vector3 from,Vector3 to,Vector3 right){
        var delta=to-from;
        float range=delta.magnitude;
        if(range<1.15f)return 20000;
        var inset=delta.normalized*.32f;
        int blocked=0;
        for(int i=-1;i<=1;i++){
            Vector3 offset=right*(i*.23f);
            if(Physics.Linecast(from+inset+offset,to-inset+offset,out var hit,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                !hit.collider.GetComponentInParent<Movement>())blocked++;
        }
        return blocked switch{3=>960,2=>2900,1=>8400,_=>20000};
    }

    void Update(){
        if(Time.timeScale<=0 || !source || !filter)return;
        if(!source.isPlaying){audible=false;return;}
        if(!audible || Time.time>=nextProbe){
            nextProbe=Time.time+.13f;
            if(!ear || !ear.isActiveAndEnabled)ear=FindFirstObjectByType<AudioListener>();
            if(!ear)return;
            var listener=ear.transform;
            float limit=Mathf.Min(38,source.maxDistance);
            target=(listener.position-transform.position).sqrMagnitude>limit*limit?20000:
                Cutoff(listener.position,transform.position,listener.right);
            if(!audible)filter.cutoffFrequency=target;
            audible=true;
        }
        filter.cutoffFrequency=Mathf.Lerp(filter.cutoffFrequency,target,1-Mathf.Exp(-16*Time.deltaTime));
    }

    public static void Door(Transform door,bool opening,bool pressure){
        var kit=Resources.Load<CampaignArt>("CampaignArt");
        if(!kit || !kit.latch)return;
        var node=new GameObject("Door mechanism");
        node.transform.SetParent(door,false);
        node.transform.position=door.position+Vector3.up;
        var sound=node.AddComponent<AudioSource>();
        sound.spatialBlend=1;
        sound.dopplerLevel=0;
        sound.rolloffMode=AudioRolloffMode.Linear;
        sound.maxDistance=pressure?13:7;
        sound.pitch=opening?.89f:.74f;
        Bind(sound);
        CampaignPause.Describe(opening?"Door opening":"Door closing",node.transform.position,sound.maxDistance);
        sound.PlayOneShot(kit.latch,.32f);
        if(pressure && kit.pneumatic)sound.PlayOneShot(kit.pneumatic,.19f);
        Destroy(node,3);
    }
}

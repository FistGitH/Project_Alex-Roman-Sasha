using System.Collections.Generic;
using UnityEngine;

// The imported skeleton stays below the navigation root, so clips never move the AI.
public sealed class ShipCreature : MonoBehaviour
{
    readonly Dictionary<string,AnimationState> states = new Dictionary<string,AnimationState>();
    Animation motion;
    Transform head, jaw, jawTip, foreleg;
    Quaternion restJaw, restLeg, restHead;
    float jawOpening, swipe, scan;
    string current;
    public Vector3 Mouth => jawTip ? jawTip.position : head.position;
    public Vector3 Face => head.position;

    public static ShipCreature Create(Transform parent,string resource,bool deer)
    {
        var mount = new GameObject(resource).transform;
        mount.SetParent(parent,false);
        var creature = mount.gameObject.AddComponent<ShipCreature>();
        var model = Instantiate(Resources.Load<GameObject>(resource),mount);
        var nodes = model.GetComponentsInChildren<Transform>(true);
        Transform Bone(string name) => System.Array.Find(nodes,t => t.name == name);
        creature.head = deer ? Bone("C_Head_J") : Bone("DEF-spine.006");
        var hip = deer ? Bone("C_Hip_J") : Bone("DEF-spine");
        creature.jaw = Bone("C_jaw__J");
        creature.jawTip = Bone("C_jaw_tip_J");
        creature.foreleg = Bone("DEF-upper_arm.L");
        if(creature.head && hip)
        {
            var forward = Vector3.ProjectOnPlane(creature.head.position-hip.position,Vector3.up);
            if(forward.sqrMagnitude>.000001f)
                mount.Rotate(Vector3.up,Vector3.SignedAngle(forward,Vector3.forward,Vector3.up),Space.World);
        }
        model.transform.localScale = Vector3.one * (deer ? .3f : 1f);
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            skin.updateWhenOffscreen = true;
        // The deer's authored rig is ten times the deck unit at the requested prefab scale.
        // Convert units on the mount so the imported transform and all its clips keep 0.3.
        if(deer)
        {
            mount.localScale=Vector3.one*.1f;
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();
            var bounds=skins[0].bounds;
            foreach(var skin in skins)bounds.Encapsulate(skin.bounds);
            mount.position+=parent.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        }
        // The predator is authored with its origin on the deck between its feet.
        var rim = new GameObject("Creature silhouette").transform;
        rim.SetParent(parent,false);
        rim.localPosition = new Vector3(.65f,1.85f,1f);
        rim.SetParent(mount,true);
        var lamp = rim.gameObject.AddComponent<Light>();
        lamp.range = deer ? 5 : 3.8f;
        lamp.intensity = 1.4f;
        lamp.color = new Color(.70f,.77f,.87f);
        if(!creature.head) creature.head = mount;
        creature.restHead = creature.head.localRotation;
        if(creature.jaw) creature.restJaw = creature.jaw.localRotation;
        if(creature.foreleg) creature.restLeg = creature.foreleg.localRotation;
        creature.motion = model.GetComponent<Animation>() ?? model.AddComponent<Animation>();
        creature.motion.playAutomatically = false;
        creature.motion.cullingType = AnimationCullingType.AlwaysAnimate;
        creature.motion.Stop();
        foreach(var clip in Resources.LoadAll<AnimationClip>(resource))
        {
            if(clip.name.StartsWith("__preview__")) continue;
            string key = clip.name.Substring(clip.name.LastIndexOf('|')+1).ToLowerInvariant();
            creature.motion.AddClip(clip,key);
            creature.states[key] = creature.motion[key];
        }
        return creature;
    }
    public void Play(string key,bool loop=true)
    {
        if(!states.TryGetValue(key,out var state)) return;
        if(loop && current==key && motion.IsPlaying(key)) return;
        current=key;
        state.wrapMode=loop ? WrapMode.Loop : WrapMode.ClampForever;
        state.time=0;
        motion.CrossFade(key,.12f);
    }
    public void Pose(float opening,float claw)
    {
        jawOpening=opening;
        swipe=claw;
    }
    public void LookAround(float amount) {scan=amount;}
    void LateUpdate()
    {
        if(scan!=0 && head!=transform)
            head.rotation=Quaternion.AngleAxis(scan*Mathf.Sin(Time.time*1.8f),transform.up)*(head.parent.rotation*restHead);
        if(jaw && jawOpening>0)
            jaw.rotation=Quaternion.AngleAxis(jawOpening*56,transform.right)*(jaw.parent.rotation*restJaw);
        if(foreleg && swipe>0)
            foreleg.rotation=Quaternion.AngleAxis(-80*swipe,transform.right)*(foreleg.parent.rotation*restLeg);
    }
}

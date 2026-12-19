using UnityEngine;

public sealed class MorningArt : ScriptableObject
{
    public GameObject plate, pedestrian, street;
    public GameObject[] food;
    public Texture2D ceramic, normal, foodMap;
    public AnimationCurve wash, cook, eat;
    public AudioClip water, splash;

    // EEJANAI humanoid muscle tracks sampled for the first-person rig.
    // The source FBX and the walking camera use unrelated bone names.
    public enum Gesture { Wash, Pan, Plate, Fork }
    [System.Serializable]
    public struct HandFrame
    {
        public Vector2 wrist;
        public float thumb;
        public Vector4 fingers;
        public float Curl(int digit)=>digit==0 ? thumb : fingers[digit-1];
    }
    const int Samples=33;
    [SerializeField,HideInInspector] HandFrame[] frames;
    public HandFrame Sample(Gesture motion,int hand,float time)
    {
        if(frames==null || frames.Length<8*Samples)return default;
        float key=Mathf.Clamp01(time)*(Samples-1);
        int start=Mathf.Min((int)key,Samples-2);
        int k=((int)motion*2+hand)*Samples+start;
        float f=key-start;
        var a=frames[k];var b=frames[k+1];
        return new HandFrame{ wrist=Vector2.Lerp(a.wrist,b.wrist,f),
            thumb=Mathf.Lerp(a.thumb,b.thumb,f),fingers=Vector4.Lerp(a.fingers,b.fingers,f) };
    }

#if UNITY_EDITOR
    [ContextMenu("Resample Act 1 hand motions")]
    public void BakeGestures()
    {
        string[] names={"Washing vegetables (loop)","cook using pan","Plating Food (serving)","Eat (hand bowl) loop"};
        var data=new HandFrame[names.Length*2*Samples];
        for(int clipIndex=0;clipIndex<names.Length;clipIndex++)
        {
            string path=System.Array.Find(UnityEditor.AssetDatabase.GetAllAssetPaths(),
                p=>p.StartsWith("Assets/Game/1_Act(The-land)/EEJANAI_Team/") && p.EndsWith("/"+names[clipIndex]+".anim"));
            var clip=UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(!clip)throw new System.InvalidOperationException(names[clipIndex]);
            var curves=new System.Collections.Generic.Dictionary<string,AnimationCurve>();
            foreach(var binding in UnityEditor.AnimationUtility.GetCurveBindings(clip))
                if(binding.propertyName.Contains("Hand"))
                    curves[binding.propertyName]=UnityEditor.AnimationUtility.GetEditorCurve(clip,binding);
            for(int hand=0;hand<2;hand++)
            for(int j=0;j<Samples;j++)
            {
                string side=hand==0?"Left":"Right";
                float time=j*clip.length/(Samples-1);
                float Value(string suffix)=>curves[side+suffix].Evaluate(time);
                float Bend(string finger)
                {
                    string track="Hand."+finger+".";
                    float open=.4f*Value(track+"1 Stretched")+.4f*Value(track+"2 Stretched")+.2f*Value(track+"3 Stretched");
                    return Mathf.Clamp01(.46f-.5f*open);
                }
                data[(clipIndex*2+hand)*Samples+j]=new HandFrame{
                    wrist=new Vector2(Value(" Hand Down-Up"),Value(" Hand In-Out")),
                    thumb=Bend("Thumb"), fingers=new Vector4(Bend("Index"),Bend("Middle"),Bend("Ring"),Bend("Little")) };
            }
        }
        frames=data;
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
    }
#endif
}
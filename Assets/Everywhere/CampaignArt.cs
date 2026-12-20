using UnityEngine;

public sealed class CampaignArt : ScriptableObject
{
    public UnityEngine.Audio.AudioMixerGroup phoneBus, monsterBus;
    public GameObject armsModel;
    public GameObject[] props;
    public GameObject[] equipment;
    public Material canvasFabric;
    public Texture2D airborne, condensation, fingerprints;
    public AudioClip roadWind, reverseGear, submerged, roomTone, hullKnock;
    public Font displayFont;
    public Texture2D armAlbedo, handAlbedo, armNormal, handNormal, armRoughness, handRoughness;
    public Material bulkheadSteel, asphalt;
    public AudioClip latch, pneumatic, splash;
    public AudioClip clothSound, relaySound, wind, surf, ventilation;
}

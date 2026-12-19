using UnityEngine;

public sealed class CampaignArt : ScriptableObject
{
    public GameObject armsModel;
    public GameObject[] props;
    public GameObject[] equipment;
    public Material canvasFabric;
    public Texture2D airborne, condensation;
    public AudioClip roadWind, reverseGear;
    public Font displayFont;
    public Texture2D armAlbedo, handAlbedo, armNormal, handNormal, armRoughness, handRoughness;
    public Material bulkheadSteel, asphalt;
    public AudioClip clothSound, relaySound, wind, surf, ventilation;
}

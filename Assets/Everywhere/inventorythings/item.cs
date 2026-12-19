using UnityEngine;
using UnityEngine.InputSystem;

public class item : MonoBehaviour
{
    [SerializeField] public inventory theinv;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip pickupsound;
    public string pltag;

    [Header ("Inventory")]
    [SerializeField] public itemdata data;
    [SerializeField] public int amount;

    public int invslot = 10;

    public MeshRenderer mr;
    public bool interact = true;
    private Rigidbody carriedBody;
    private bool wasKinematic;

    public void RestorePhysics()
    {
        if (!carriedBody) return;
        carriedBody.position = transform.position;
        carriedBody.isKinematic = wasKinematic;
    }


    protected void Awake()
    {
        mr = GetComponent<MeshRenderer>();
        if (!source) source = GetComponent<AudioSource>();
        if (source && pickupsound) source.clip = HandlingProp.ContactSound;
    }
    public void pickup() => TryPickup();

    public bool TryPickup()
    {
        if (!interact || !theinv || !theinv.TryAdd(this)) return false;
        if (source && source.clip)
        {
            if (source.isActiveAndEnabled && invslot < theinv.inv.Length) source.Play();
            else AudioSource.PlayClipAtPoint(source.clip, transform.position, source.volume);
        }
        if (mr) mr.enabled = false;
        if (TryGetComponent(out Collider hitbox)) hitbox.enabled = false;
        if (TryGetComponent(out carriedBody))
        {
            wasKinematic = carriedBody.isKinematic;
            carriedBody.isKinematic = true;
        }
        interact = false;
        FieldHands.Take(gameObject);
        return true;
    }
}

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

    protected bool iteractable = false;
    public int invslot = 10;

    public MeshRenderer mr;
    public bool interact = true;


    private void Awake()
    {
        mr = GetComponent<MeshRenderer>();
        source = GetComponent<AudioSource>();
        source.generator = pickupsound;
    }
    private void Update()
    {
        if(iteractable && Keyboard.current.eKey.isPressed)
        {
            pickup();
        }
    }

    public void pickup()
    {
        theinv.it_add(gameObject.GetComponent<item>());
        source.Play();
        mr.enabled = false;
        iteractable = false;
        interact = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if(collision.gameObject.tag == pltag && interact)
        {
            iteractable = true;
        }
    }
    private void OnCollisionExit(Collision collision)
    {
        if(collision.gameObject.tag == pltag)
        {
            iteractable = false;
        }
    }
}

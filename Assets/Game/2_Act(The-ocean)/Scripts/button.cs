using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class button : MonoBehaviour
{
    [SerializeField] private givekey gk;
    [SerializeField] private GameObject ipanel;
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip clicksound;
    public string playertag = "Player";
    public string message1 = "press E to press the button";
    public string message2 = "button needs fixing";

    public bool openable;
    public bool playernear;

    private void Awake()
    {
        if(source != null)
        {
            if(clicksound != null && source.generator == null)
            {
                source.generator = clicksound;
            }
        }
    }

    void Update()
    {
        if(openable && playernear && Keyboard.current.eKey.isPressed)
        {
            gk.delete_obstacle();
            source.Play();
            playernear = false;
            ipanel.SetActive(false);
            gameObject.SetActive(false);
        }
    }

    public void fix()
    {
        openable = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == playertag)
        {
            ipanel.SetActive(true);
            playernear = true;
            if (openable)
            {
                text.text = message1;
            }
            else
            {
                text.text = message2;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.tag == playertag)
        {
            playernear = false;
            ipanel.SetActive(false);
        }
    }
}


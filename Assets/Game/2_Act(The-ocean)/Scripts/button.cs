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

    public void Activate()
    {
        if (!openable || !playernear || !gk) return;
        if (clicksound) AudioSource.PlayClipAtPoint(clicksound, transform.position);
        else if (source && source.clip) AudioSource.PlayClipAtPoint(source.clip, transform.position);
        gk.delete_obstacle();
        playernear = false;
        gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playertag)) playernear = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playertag)) playernear = false;
    }
}

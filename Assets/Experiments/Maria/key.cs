using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class key : MonoBehaviour
{
    [SerializeField] private OpenDoor door;
    [SerializeField] private GameObject ipanel;
    [SerializeField] private TextMeshProUGUI text;
    public string playertag = "Player";
    public string interactivemessage = "press E to pick up the key";
    private bool playernear;
    public bool Released { get; set; }
    private bool Managed => gameObject.scene.name == "UnderWaterBase_Scene";

    public void TakeCard()
    {
        if (!door) return;
        FieldHands.Reach(transform.position);
        door.GiveKey();
        if (ipanel) ipanel.SetActive(false);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void Update()
    {
        if (!Managed && playernear && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            TakeCard();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!Managed && collision.gameObject.CompareTag(playertag))
        {
            playernear = true;
            text.text = interactivemessage;
            ipanel.SetActive(true);
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (!Managed && collision.gameObject.CompareTag(playertag))
        {
            playernear = false;
            ipanel.SetActive(false);
        }
    }
}

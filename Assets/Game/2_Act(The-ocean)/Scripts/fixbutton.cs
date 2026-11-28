using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Composites;

public class fixbutton : MonoBehaviour
{
    [SerializeField] private button button;
    [SerializeField] private GameObject intpanel;
    [SerializeField] private TextMeshProUGUI text;
    public string helptext = "you are not near buton needing these tools";
    private bool nearthebutton;
    private void Update()
    {
        if (Keyboard.current.eKey.isPressed)
        {
            if (nearthebutton)
            {
                button.fix();
            }
            else if(intpanel != null && text != null) 
            {
                intpanel.SetActive(true);
                text.text = helptext;
            }
        }
    }

    public void OnTriggerEnter(Collider other)
    {
        if(other.gameObject == button.gameObject)
        {
            nearthebutton = true;
            if(intpanel != null)
            {
                intpanel.SetActive(false);
            }
        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject == button.gameObject)
        {
            nearthebutton = false;
        }
    }
}

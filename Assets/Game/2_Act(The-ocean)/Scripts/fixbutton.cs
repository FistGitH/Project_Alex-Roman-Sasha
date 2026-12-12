using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Composites;

public class fixbutton : item
{
    [SerializeField] private button button;
    [SerializeField] private GameObject intpanel;
    [SerializeField] private TextMeshProUGUI text;
    public string helptext = "you are not near buton needing these tools";
    private bool nearthebutton = true;


    private void Update()
    {
        if (iteractable && Keyboard.current.eKey.isPressed)
        {
            pickup();
            inv();
        }
        if (Keyboard.current.eKey.isPressed && theinv.cci == invslot)
        {
            nearthebutton = button.playernear;
            if (nearthebutton)
            {
                button.fix();
                theinv.it_remove(gameObject.GetComponent<fixbutton>());
                Destroy(gameObject);
            }
            else if(intpanel != null && text != null) 
            {
                intpanel.SetActive(true);
                text.text = helptext;
            }
        }
    }
    private void inv()
    {
        invslot = theinv.ininv(gameObject.GetComponent<fixbutton>());
    }
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.tag == pltag)
        {
            iteractable = true;
        }
    }
    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.tag == pltag)
        {
            iteractable = false;
        }
    }
}

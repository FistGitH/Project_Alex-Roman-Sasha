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
    public button Target => button;
}

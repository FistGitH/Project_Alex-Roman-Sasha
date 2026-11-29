using UnityEngine;

public class check : MonoBehaviour
{
    [SerializeField] public GameObject obj;

    void Update()
    {
        if (!obj.activeSelf)
        {
            Debug.Log("works");
        }
    }
}

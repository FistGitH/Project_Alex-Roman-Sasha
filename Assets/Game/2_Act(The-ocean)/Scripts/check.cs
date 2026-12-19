using UnityEngine;

public class check : MonoBehaviour
{
    [SerializeField] public GameObject obj1;
    [SerializeField] public GameObject obj2;
    [SerializeField] public GameObject obj3;

    void Update()
    {
        if ((!obj1 || !obj1.activeSelf) && (!obj2 || !obj2.activeSelf) && (!obj3 || !obj3.activeSelf))
        {
            Destroy(gameObject);
        }
    }
}

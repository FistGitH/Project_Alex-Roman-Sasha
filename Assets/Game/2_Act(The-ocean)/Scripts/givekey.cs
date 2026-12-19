using UnityEngine;

public class givekey : MonoBehaviour
{
    [SerializeField] private GameObject obstacletodelete;
    [SerializeField] private GameObject key;
    [SerializeField] private Vector3 movekey;

    public void delete_obstacle()
    {
        if (!key) return;
        key.transform.position += movekey;
        if (key.TryGetComponent(out global::key card)) card.Released = true;
        if(obstacletodelete != null )
            Destroy(obstacletodelete);
    }
}

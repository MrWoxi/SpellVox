using UnityEngine;

public class Spawner : MonoBehaviour
{
    public GameObject prefab;

    public int countSpawn = 300;
    private void FixedUpdate()
    {
        if (prefab && countSpawn > 0)
        {
            countSpawn--;
            Instantiate(prefab, transform.position, Quaternion.identity);
        }
    }
}

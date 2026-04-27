using UnityEngine;

public class VillageSpawner : MonoBehaviour
{
    public GameObject housePrefab;
    public int numberOfHouses = 10;
    public float radius = 100f;

    void Start()
    {
        SpawnVillage();
    }

    void SpawnVillage()
    {
        for (int i = 0; i < numberOfHouses; i++)
        {
            Vector2 rand = Random.insideUnitCircle * radius;

            Vector3 pos = new Vector3(rand.x, 0, rand.y);

            Instantiate(housePrefab, pos, Quaternion.identity);
        }
    }
}
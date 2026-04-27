using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DeliveryScoreManager : MonoBehaviour
{
    public Transform drone;
    public List<House> houses;

    public float maxRange = 10f;
    public int score = 0;
    public TextMeshProUGUI scoreText;

    void Update()
    {
        foreach (House house in houses)
        {
            if (house.isDelivered) continue;

            float distance = Vector3.Distance(drone.position, house.transform.position);

            if (distance < maxRange)
            {
                float accuracy = 1f - (distance / maxRange);
                int reward = Mathf.RoundToInt(accuracy * 100);

                score += reward;
                house.isDelivered = true;
                UpdateScoreUI();

                Debug.Log("Delivered! +" + reward + " | Total: " + score);
            }
        }
    }

    void Start()
    {
        GameObject village = GameObject.Find("Village");

        foreach (Transform child in village.transform)
        {
            House house = child.GetComponent<House>();

            if (house != null)
            {
                houses.Add(house);
            }
        }
        UpdateScoreUI();
    }

    void UpdateScoreUI()
    {
        scoreText.text = "Score: " + score;
    }
}
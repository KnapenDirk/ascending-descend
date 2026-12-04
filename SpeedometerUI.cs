using UnityEngine;
using TMPro;

public class SpeedometerUI : MonoBehaviour
{
    [Header("References")]
    public BikePhysics bikePhysics;
    public TMP_Text speedText;

    void Update()
    {
        if (bikePhysics == null || speedText == null)
            return;

        float speed = bikePhysics.speed;

        speedText.text = Mathf.RoundToInt(speed) + " km/h";
    }
}
using UnityEngine;
using TMPro;

public class GripGaugeController : MonoBehaviour
{
    [Header("Gauge References")]
    public RectTransform gaugeNeedle;
    public TMP_Text gripPercentage;
    public BikePhysics bikePhysics;

    [Header("Needle Position")]
    public float leftPosition = -150f;
    public float rightPosition = 150f;

    [Header("Grip Reserve")]
    [Range(0f, 100f)]
    public float gripReserve = 100f;

    void Update()
    {
        if (bikePhysics == null)
            return;

        float gripReserve =
            (1f - bikePhysics.combinedGripUsage) * 100f;

        UpdateGauge(gripReserve);
    }

    public void UpdateGauge(float reserve)
    {
        gripReserve = Mathf.Clamp(reserve, 0f, 100f);

        // Calculate needle position
        float positionX = Mathf.Lerp(
            rightPosition,
            leftPosition,
            gripReserve / 100f
        );

        // Move needle
        if (gaugeNeedle != null)
        {
            Vector2 position = gaugeNeedle.anchoredPosition;
            position.x = positionX;
            gaugeNeedle.anchoredPosition = position;
        }

        // Update percentage
        if (gripPercentage != null)
        {
            gripPercentage.text =
                Mathf.RoundToInt(gripReserve) + "%";
        }
    }
}
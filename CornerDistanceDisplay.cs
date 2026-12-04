using UnityEngine;
using TMPro;

public class CornerDistanceDisplay : MonoBehaviour
{
    [Header("References")]
    public CornerWarningSystem warningSystem;
    public TMP_Text distanceText;

    void Update()
    {
        if (warningSystem == null || distanceText == null)
            return;

        if (warningSystem.hasNextCorner)
        {
            distanceText.text =
                "DISTANCE TO NEXT CORNER: " +
                Mathf.CeilToInt(warningSystem.distanceToNextCorner) +
                " m";
        }
        else
        {
            distanceText.text = "NO UPCOMING CORNER";
        }
    }
}
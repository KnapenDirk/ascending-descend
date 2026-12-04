using UnityEngine;

public class CornerWarningSystem : MonoBehaviour
{
    public enum WarningLevel
    {
        Green,
        Yellow,
        Orange,
        Red
    }

    [Header("References")]
    public CornerDetector cornerDetector;
    public BikeMovement bikeMovement;

    [Header("Warning Distances")]
    public float yellowDistance = 150f;
    public float orangeDistance = 100f;
    public float redDistance = 75f;

    [Header("Current Warning")]
    public WarningLevel currentWarning = WarningLevel.Green;

    [Header("Next Corner Information")]
    public bool hasNextCorner;
    public int nextCornerIndex = -1;
    public float distanceToNextCorner;
    public float nextCornerRadius;
    public float nextCornerApexDistance;
    public string nextCornerDirection;
    public string nextCornerProfile;
    public float distanceToNextApex;

    void Update()
    {
        if (cornerDetector == null || bikeMovement == null)
            return;

        UpdateNextCorner();
        UpdateWarningLevel();
    }

    void UpdateNextCorner()
    {
        float currentDistance = bikeMovement.distanceAlongRoute;

        hasNextCorner = false;
        nextCornerIndex = -1;
        distanceToNextCorner = -1f;
        nextCornerRadius = 0f;
        nextCornerApexDistance = 0f;
        distanceToNextApex = 0f;
        nextCornerDirection = "";

        for (int i = 0;
             i < cornerDetector.detectedCorners.Count;
             i++)
        {
            CornerDetector.CornerSegment corner =
                cornerDetector.detectedCorners[i];

            // Skip corners that have already been passed.
            if (currentDistance > corner.endDistance)
                continue;

            hasNextCorner = true;
            nextCornerIndex = i;

            distanceToNextCorner = Mathf.Max(
                0f,
                corner.startDistance - currentDistance
            );

            nextCornerRadius = corner.minimumRadius;

            // Store the absolute apex position
            nextCornerApexDistance = corner.apexDistance;

            // Calculate remaining distance to the apex
            distanceToNextApex = Mathf.Max(
                0f,
                corner.apexDistance - currentDistance
            );

            nextCornerDirection =
                corner.turnDirection;

            nextCornerProfile = corner.turnProfile;

            return;
        }
    }

    void UpdateWarningLevel()
    {
        if (!hasNextCorner)
        {
            currentWarning = WarningLevel.Green;
            return;
        }

        if (distanceToNextCorner <= redDistance)
        {
            currentWarning = WarningLevel.Red;
        }
        else if (distanceToNextCorner <= orangeDistance)
        {
            currentWarning = WarningLevel.Orange;
        }
        else if (distanceToNextCorner <= yellowDistance)
        {
            currentWarning = WarningLevel.Yellow;
        }
        else
        {
            currentWarning = WarningLevel.Green;
        }
    }
}
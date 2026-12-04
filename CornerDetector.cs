using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

public class CornerDetector : MonoBehaviour
{
    [System.Serializable]
    public class CornerSegment
    {
        public float startDistance;
        public float endDistance;
        public float apexDistance;
        public float minimumRadius;
        public float peakCurvature;
        public string turnDirection;
        public float totalTurnAngle;
        public string turnProfile;
    }

    [Header("References")]
    public SplineContainer roadSpline;

    [Header("Scan Settings")]
    public int lookupResolution = 5000;
    public float scanInterval = 1f;
    public float sampleDistance = 5f;

    [Header("Corner Detection")]
    public float cornerRadiusThreshold = 50f;
    public float minimumCornerLength = 5f;

    [Header("Detected Corners")]
    public List<CornerSegment> detectedCorners =
        new List<CornerSegment>();

    private float routeLength;
    private float[] distanceTable;
    private float[] tTable;

    void Start()
    {
        if (roadSpline == null)
        {
            Debug.LogError("Corner Detector: Road Spline missing!");
            enabled = false;
            return;
        }

        BuildDistanceTable();
        ScanRoute();
    }

    void BuildDistanceTable()
    {
        distanceTable = new float[lookupResolution + 1];
        tTable = new float[lookupResolution + 1];

        Vector3 previousPosition =
            roadSpline.EvaluatePosition(0f);

        for (int i = 1; i <= lookupResolution; i++)
        {
            float t = (float)i / lookupResolution;
            Vector3 position = roadSpline.EvaluatePosition(t);

            distanceTable[i] = distanceTable[i - 1] +
                Vector3.Distance(previousPosition, position);

            tTable[i] = t;
            previousPosition = position;
        }

        routeLength = distanceTable[lookupResolution];
    }

    float GetTAtDistance(float targetDistance)
    {
        targetDistance = Mathf.Clamp(
            targetDistance, 0f, routeLength);

        int low = 0;
        int high = lookupResolution;

        while (low < high)
        {
            int middle = (low + high) / 2;

            if (distanceTable[middle] < targetDistance)
                low = middle + 1;
            else
                high = middle;
        }

        int upper = low;
        int lower = Mathf.Max(0, upper - 1);

        float segmentLength =
            distanceTable[upper] - distanceTable[lower];

        if (segmentLength <= 0.0001f)
            return tTable[lower];

        float fraction =
            (targetDistance - distanceTable[lower]) /
            segmentLength;

        return Mathf.Lerp(
            tTable[lower], tTable[upper], fraction);
    }

    void GetCornerData(
        float distance,
        out float radius,
        out float curvature,
        out float turnAngle)
    {
        float beforeDistance =
            Mathf.Max(0f, distance - sampleDistance);

        float afterDistance =
            Mathf.Min(routeLength, distance + sampleDistance);

        Vector3 before = roadSpline.EvaluatePosition(
            GetTAtDistance(beforeDistance));

        Vector3 current = roadSpline.EvaluatePosition(
            GetTAtDistance(distance));

        Vector3 after = roadSpline.EvaluatePosition(
            GetTAtDistance(afterDistance));

        Vector3 directionBefore = current - before;
        Vector3 directionAfter = after - current;

        directionBefore.y = 0f;
        directionAfter.y = 0f;

        float a = directionBefore.magnitude;
        float b = directionAfter.magnitude;

        Vector3 horizontalBefore =
            new Vector3(before.x, 0f, before.z);

        Vector3 horizontalAfter =
            new Vector3(after.x, 0f, after.z);

        float c = Vector3.Distance(
            horizontalBefore, horizontalAfter);

        if (a < 0.001f || b < 0.001f)
        {
            radius = float.PositiveInfinity;
            curvature = 0f;
            turnAngle = 0f;
            return;
        }

        turnAngle = Vector3.SignedAngle(
            directionBefore,
            directionAfter,
            Vector3.up);

        float crossMagnitude = Mathf.Abs(
            Vector3.Cross(
                directionBefore,
                directionAfter
            ).y);

        if (crossMagnitude > 0.001f)
        {
            radius = (a * b * c) /
                (2f * crossMagnitude);

            curvature = 1f / radius;
        }
        else
        {
            radius = float.PositiveInfinity;
            curvature = 0f;
        }
    }

    void ScanRoute()
    {
        detectedCorners.Clear();

        bool insideCorner = false;
        CornerSegment currentCorner = null;

        for (float distance = 0f;
             distance <= routeLength;
             distance += scanInterval)
        {
            GetCornerData(
                distance,
                out float radius,
                out float curvature,
                out float turnAngle);

            bool isCorner =
                radius < cornerRadiusThreshold &&
                Mathf.Abs(turnAngle) > 1f;

            if (isCorner)
            {
                if (!insideCorner)
                {
                    currentCorner = new CornerSegment();

                    currentCorner.startDistance = distance;
                    currentCorner.endDistance = distance;
                    currentCorner.apexDistance = distance;
                    currentCorner.minimumRadius = radius;
                    currentCorner.peakCurvature = curvature;

                    currentCorner.turnDirection =
                        turnAngle > 0f ? "Positive" : "Negative";

                    insideCorner = true;
                }

                currentCorner.endDistance = distance;

                if (radius < currentCorner.minimumRadius)
                {
                    currentCorner.minimumRadius = radius;
                    currentCorner.apexDistance = distance;

                    currentCorner.turnDirection =
                        turnAngle > 0f ? "Positive" : "Negative";
                }

                if (curvature > currentCorner.peakCurvature)
                {
                    currentCorner.peakCurvature = curvature;
                }
            }
            else if (insideCorner)
            {
                FinishCorner(currentCorner);

                insideCorner = false;
                currentCorner = null;
            }
        }

        if (insideCorner && currentCorner != null)
        {
            FinishCorner(currentCorner);
        }

        Debug.Log(
            "Corner Detector: " +
            detectedCorners.Count +
            " potential corners detected.");

        for (int i = 0; i < detectedCorners.Count; i++)
        {
            CornerSegment corner = detectedCorners[i];

            Debug.Log(
                "Corner " + (i + 1) +
                " | Start: " +
                corner.startDistance.ToString("F1") +
                " m | Apex: " +
                corner.apexDistance.ToString("F1") +
                " m | End: " +
                corner.endDistance.ToString("F1") +
                " m | Minimum radius: " +
                corner.minimumRadius.ToString("F1") +
                " m | Direction: " +
                corner.turnDirection);
        }
    }

    void FinishCorner(CornerSegment corner)
    {
        float length = corner.endDistance - corner.startDistance;

        if (length < minimumCornerLength)
            return;

        // Calculate the total change in road direction
        float totalAngle = 0f;
        float distance = corner.startDistance;

        while (distance < corner.endDistance)
        {
            float nextDistance = Mathf.Min(
                distance + scanInterval,
                corner.endDistance
            );

            Vector3 directionA = (Vector3)roadSpline.EvaluateTangent(
                GetTAtDistance(distance)
            );

            Vector3 directionB = (Vector3)roadSpline.EvaluateTangent(
                GetTAtDistance(nextDistance)
            );

            // Only consider horizontal direction
            directionA.y = 0f;
            directionB.y = 0f;

            if (directionA.sqrMagnitude > 0.0001f &&
                directionB.sqrMagnitude > 0.0001f)
            {
                directionA.Normalize();
                directionB.Normalize();

                totalAngle += Vector3.SignedAngle(
                    directionA,
                    directionB,
                    Vector3.up
                );
            }

            distance = nextDistance;
        }

        corner.totalTurnAngle = Mathf.Abs(totalAngle);

        // Classify the corner profile
        if (corner.totalTurnAngle < 60f)
        {
            corner.turnProfile = "Gentle";
        }
        else if (corner.totalTurnAngle <= 120f)
        {
            corner.turnProfile = "Medium";
        }
        else
        {
            corner.turnProfile = "Sharp";
        }

        detectedCorners.Add(corner);
    }
}
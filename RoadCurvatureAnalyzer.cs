using UnityEngine;
using UnityEngine.Splines;

public class RoadCurvatureAnalyzer : MonoBehaviour
{
    [Header("References")]
    public SplineContainer roadSpline;
    public BikeMovement bikeMovement;

    [Header("Analysis Settings")]
    public int lookupResolution = 5000;
    public float sampleDistance = 5f;

    [Header("Current Analysis")]
    public float currentDistance;
    public float currentRadius;
    public float currentCurvature;
    public float currentTurnAngle;

    [Header("10m Ahead")]
    public float radius10m;
    public float curvature10m;
    public float turnAngle10m;

    [Header("20m Ahead")]
    public float radius20m;
    public float curvature20m;
    public float turnAngle20m;

    [Header("30m Ahead")]
    public float radius30m;
    public float curvature30m;
    public float turnAngle30m;

    [Header("40m Ahead")]
    public float radius40m;
    public float curvature40m;
    public float turnAngle40m;

    [Header("50m Ahead")]
    public float radius50m;
    public float curvature50m;
    public float turnAngle50m;

    private float routeLength;
    private float[] distanceTable;
    private float[] tTable;

    void Start()
    {
        if (roadSpline == null || bikeMovement == null)
        {
            Debug.LogError("Missing references in Road Curvature Analyzer!");
            enabled = false;
            return;
        }

        BuildDistanceTable();

        Debug.Log("Road Curvature Analyzer ready.");
        Debug.Log("Route length: " + routeLength.ToString("F1") + " m");
    }

    void Update()
    {
        float distance = bikeMovement.distanceAlongRoute;

        AnalyzeAtDistance(
            distance,
            out currentRadius,
            out currentCurvature,
            out currentTurnAngle
        );

        AnalyzeAtDistance(
            distance + 10f,
            out radius10m,
            out curvature10m,
            out turnAngle10m
        );

        AnalyzeAtDistance(
            distance + 20f,
            out radius20m,
            out curvature20m,
            out turnAngle20m
        );

        AnalyzeAtDistance(
            distance + 30f,
            out radius30m,
            out curvature30m,
            out turnAngle30m
        );

        AnalyzeAtDistance(
            distance + 40f,
            out radius40m,
            out curvature40m,
            out turnAngle40m
        );

        AnalyzeAtDistance(
            distance + 50f,
            out radius50m,
            out curvature50m,
            out turnAngle50m
        );
    }

    void BuildDistanceTable()
    {
        distanceTable = new float[lookupResolution + 1];
        tTable = new float[lookupResolution + 1];

        Vector3 previousPosition = roadSpline.EvaluatePosition(0f);

        distanceTable[0] = 0f;
        tTable[0] = 0f;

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
        targetDistance = Mathf.Clamp(targetDistance, 0f, routeLength);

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
            (targetDistance - distanceTable[lower]) / segmentLength;

        return Mathf.Lerp(tTable[lower], tTable[upper], fraction);
    }

    public void AnalyzeAtDistance(
        float distance,
        out float radius,
        out float curvature,
        out float turnAngle)
    {
        currentDistance = distance;
        float checkedDistance = Mathf.Clamp(distance, 0f, routeLength);

        float beforeDistance =
            Mathf.Max(0f, checkedDistance - sampleDistance);

        float afterDistance =
            Mathf.Min(routeLength, checkedDistance + sampleDistance);

        float tBefore = GetTAtDistance(beforeDistance);
        float tCurrent = GetTAtDistance(checkedDistance);
        float tAfter = GetTAtDistance(afterDistance);

        Vector3 before = roadSpline.EvaluatePosition(tBefore);
        Vector3 current = roadSpline.EvaluatePosition(tCurrent);
        Vector3 after = roadSpline.EvaluatePosition(tAfter);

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

        float c = Vector3.Distance(horizontalBefore, horizontalAfter);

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
            Vector3.up
        );

        float crossMagnitude = Mathf.Abs(
            Vector3.Cross(directionBefore, directionAfter).y
        );

        if (crossMagnitude > 0.001f)
        {
            radius = (a * b * c) / (2f * crossMagnitude);
            curvature = 1f / radius;
        }
        else
        {
            radius = float.PositiveInfinity;
            curvature = 0f;
        }
    }
}
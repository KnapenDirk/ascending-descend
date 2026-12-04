using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

public class IdealLineMarkers : MonoBehaviour
{
    [Header("References")]
    public SplineContainer idealLineSpline;
    public CornerWarningSystem warningSystem;
    public CornerDetector cornerDetector;
    public BikeMovement bikeMovement;

    [Header("Warning Sprites")]
    public Sprite greenSprite;
    public Sprite yellowSprite;
    public Sprite orangeSprite;
    public Sprite redSprite;

    [Header("Marker Settings")]
    public float markerSpacing = 1.5f;
    public float markerSize = 0.3f;
    public float heightOffset = 0.1f;

    public bool markersVisible = true;

    private readonly List<GameObject> markers = new List<GameObject>();
    private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
    private readonly List<float> markerDistances = new List<float>();
    private readonly List<float> roadDistances = new List<float>();

    [Header("Debug")]
    public bool showRouteDistanceDebug = true;
    public int debugMarkerInterval = 20;

    void Start()
    {
        GenerateMarkers();
    }

    void Update()
    {
        UpdateMarkerColors();
    }

    void GenerateMarkers()
    {
        if (idealLineSpline == null)
        {
            Debug.LogError("IdealLineMarkers: Ideal Line Spline missing!");
            return;
        }

        if (greenSprite == null)
        {
            Debug.LogError("IdealLineMarkers: Green Sprite missing!");
            return;
        }

        ClearMarkers();

        float routeLength = idealLineSpline.CalculateLength();

        for (float distance = 0f;
             distance <= routeLength;
             distance += markerSpacing)
        {
            float t = GetTAtDistance(distance);

            Vector3 position =
                (Vector3)idealLineSpline.EvaluatePosition(t);

            Vector3 tangent =
                ((Vector3)idealLineSpline.EvaluateTangent(t)).normalized;

            GameObject marker = new GameObject("IdealLineMarker");

            marker.transform.position =
                position + Vector3.up * heightOffset;

            if (tangent.sqrMagnitude > 0.001f)
            {
                marker.transform.rotation =
                    Quaternion.LookRotation(tangent, Vector3.up);
            }

            marker.transform.localScale =
                Vector3.one * markerSize;

            SpriteRenderer spriteRenderer =
                marker.AddComponent<SpriteRenderer>();

            spriteRenderer.sprite = greenSprite;

            markers.Add(marker);
            renderers.Add(spriteRenderer);
            markerDistances.Add(distance);

            // Store corresponding position along the road spline
            float roadDistance = GetClosestRoadDistance(position);
            roadDistances.Add(roadDistance);

            marker.SetActive(markersVisible);
        }

        Debug.Log("Generated " + markers.Count + " ideal line markers.");
    }

    float GetTAtDistance(float targetDistance)
    {
        const int resolution = 5000;

        float previousDistance = 0f;
        float previousT = 0f;

        Vector3 previousPosition =
            (Vector3)idealLineSpline.EvaluatePosition(0f);

        for (int i = 1; i <= resolution; i++)
        {
            float t = (float)i / resolution;

            Vector3 position =
                (Vector3)idealLineSpline.EvaluatePosition(t);

            float segmentLength =
                Vector3.Distance(previousPosition, position);

            float nextDistance = previousDistance + segmentLength;

            if (nextDistance >= targetDistance)
            {
                float fraction =
                    (targetDistance - previousDistance) /
                    Mathf.Max(segmentLength, 0.0001f);

                return Mathf.Lerp(previousT, t, fraction);
            }

            previousDistance = nextDistance;
            previousT = t;
            previousPosition = position;
        }

        return 1f;
    }

    float GetClosestRoadDistance(Vector3 targetPosition)
    {
        if (cornerDetector == null ||
            cornerDetector.roadSpline == null)
            return 0f;

        SplineContainer road = cornerDetector.roadSpline;

        const int resolution = 5000;

        float roadLength = road.CalculateLength();
        float closestDistance = 0f;
        float smallestDistance = float.MaxValue;

        Vector3 flatTarget = new Vector3(
            targetPosition.x, 0f, targetPosition.z);

        for (int i = 0; i <= resolution; i++)
        {
            float t = (float)i / resolution;

            Vector3 point = road.EvaluatePosition(t);

            Vector3 flatPoint = new Vector3(
                point.x, 0f, point.z);

            float distance = Vector3.Distance(
                flatTarget, flatPoint);

            if (distance < smallestDistance)
            {
                smallestDistance = distance;
                closestDistance = roadLength * t;
            }
        }

        return closestDistance;
    }

    public void SetMarkersVisible(bool visible)
    {
        markersVisible = visible;

        foreach (GameObject marker in markers)
        {
            if (marker != null)
                marker.SetActive(visible);
        }
    }

    void UpdateMarkerColors()
    {
        if (warningSystem == null ||
            bikeMovement == null ||
            !warningSystem.hasNextCorner)
        {
            SetAllMarkersGreen();
            return;
        }

        float currentDistance = bikeMovement.distanceAlongRoute;

        float apexDistance = warningSystem.nextCornerApexDistance;

        // Determine warning color for the approaching corner
        Sprite warningSprite = greenSprite;

        switch (warningSystem.currentWarning)
        {
            case CornerWarningSystem.WarningLevel.Yellow:
                warningSprite = yellowSprite;
                break;

            case CornerWarningSystem.WarningLevel.Orange:
                warningSprite = orangeSprite;
                break;

            case CornerWarningSystem.WarningLevel.Red:
                warningSprite = redSprite;
                break;
        }

        // Color markers up to the apex
        for (int i = 0; i < renderers.Count; i++)
        {
            float markerDistance = markerDistances[i];

            bool beforeApex =
                markerDistance >= currentDistance &&
                markerDistance <= apexDistance;

            renderers[i].sprite =
                beforeApex ? warningSprite : greenSprite;
        }
    }

    void SetAllMarkersGreen()
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            renderers[i].sprite = greenSprite;
        }
    }

    void ClearMarkers()
    {
        foreach (GameObject marker in markers)
        {
            if (marker != null)
                Destroy(marker);
        }

        markers.Clear();
        renderers.Clear();
        markerDistances.Clear();
    }

    void OnDrawGizmos()
    {
        if (!showRouteDistanceDebug ||
            markers == null ||
            roadDistances == null)
            return;

        for (int i = 0; i < markers.Count; i++)
        {
            if (i % debugMarkerInterval != 0)
                continue;

            if (markers[i] == null)
                continue;

            Vector3 position = markers[i].transform.position;

            #if UNITY_EDITOR
            UnityEditor.Handles.Label(
               position + Vector3.up * 0.5f,
               "Road: " + roadDistances[i].ToString("F0") + "m"
            );
            #endif

        }
    }
}
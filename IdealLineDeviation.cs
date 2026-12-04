using UnityEngine;
using UnityEngine.Splines;

public class IdealLineDeviation : MonoBehaviour
{
    [Header("References")]
    public SplineContainer idealLineSpline;

    [Header("Settings")]
    public int resolution = 2000;

    [Header("Current Deviation")]
    public float lateralDeviation;

    public float absoluteDeviation;

    void Update()
    {
        if (idealLineSpline == null)
            return;

        Vector3 bikePosition = transform.position;

        float closestDistance = float.MaxValue;
        Vector3 closestPoint = Vector3.zero;
        Vector3 closestDirection = Vector3.forward;

        for (int i = 0; i <= resolution; i++)
        {
            float t = (float)i / resolution;

            Vector3 point = idealLineSpline.EvaluatePosition(t);
            Vector3 direction = (Vector3)idealLineSpline.EvaluateTangent(t);
            direction.Normalize();

            // Ignore vertical direction
            direction.y = 0f;
            direction.Normalize();

            Vector3 flatBikePosition =
                new Vector3(bikePosition.x, 0f, bikePosition.z);

            Vector3 flatPoint =
                new Vector3(point.x, 0f, point.z);

            float distance =
                Vector3.Distance(flatBikePosition, flatPoint);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestPoint = point;
                closestDirection = direction;
            }
        }

        Vector3 right =
            Vector3.Cross(Vector3.up, closestDirection).normalized;

        Vector3 difference = bikePosition - closestPoint;
        difference.y = 0f;

        lateralDeviation = Vector3.Dot(difference, right);

        absoluteDeviation = Mathf.Abs(lateralDeviation);
    }
}
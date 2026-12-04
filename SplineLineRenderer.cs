using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;

[RequireComponent(typeof(LineRenderer))]
public class SplineLineRenderer : MonoBehaviour
{
    [Header("References")]
    public SplineContainer spline;
    public LayerMask roadLayer;

    [Header("Line Settings")]
    public int resolution = 500;
    public float lineWidth = 0.08f;
    public float surfaceOffset = 0.08f;

    [Header("Raycast Settings")]
    public float raycastStartHeight = 100f;
    public float raycastDistance = 200f;

    [Header("Appearance")]
    public Color lineColor = Color.green;

    private LineRenderer lineRenderer;

    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();

        if (spline == null)
        {
            Debug.LogError("No spline assigned!");
            return;
        }

        DrawSpline();
    }

    void DrawSpline()
    {
        lineRenderer.positionCount = resolution + 1;
        lineRenderer.useWorldSpace = true;
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;

        lineRenderer.material =
            new Material(Shader.Find("Sprites/Default"));

        lineRenderer.startColor = lineColor;
        lineRenderer.endColor = lineColor;

        int validPoints = 0;

        for (int i = 0; i <= resolution; i++)
        {
            float t = (float)i / resolution;

            Vector3 splinePosition =
                spline.EvaluatePosition(t);

            // Start raycast high above the spline
            Vector3 rayOrigin = new Vector3(
                splinePosition.x,
                splinePosition.y + raycastStartHeight,
                splinePosition.z
            );

            if (Physics.Raycast(
                rayOrigin,
                Vector3.down,
                out RaycastHit hit,
                raycastDistance,
                roadLayer))
            {
                Vector3 surfacePosition =
                    hit.point + hit.normal * surfaceOffset;

                lineRenderer.SetPosition(i, surfacePosition);
                validPoints++;
            }
            else
            {
                // Keep the point at the previous position if no road is found
                Vector3 fallback = splinePosition;

                if (i > 0)
                    fallback = lineRenderer.GetPosition(i - 1);

                lineRenderer.SetPosition(i, fallback);

                Debug.LogWarning(
                    "Road not found at spline sample " + i
                );
            }
        }

        Debug.Log(
            "Ideal line generated. Valid road points: "
            + validPoints + " / " + (resolution + 1)
        );
    }
}
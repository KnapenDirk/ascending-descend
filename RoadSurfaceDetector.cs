
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

public class RoadSurfaceDetector : MonoBehaviour
{
    [Header("Detected Road Surface")]
    public List<MeshFilter> roadSurfaces = new List<MeshFilter>();

    [Header("Detection")]
    public string roadSurfacePrefix = "RoadSurface_";

    [Header("Generated Geometry")]
    public Mesh combinedRoadMesh;
    public MeshCollider roadCollider;

    [Header("Raycast Test")]
    public Transform testPoint;
    public float raycastHeight = 2f;
    public float raycastDistance = 5f;

    [Header("Road Width Measurement")]
    public float lateralSearchStep = 0.25f;
    public float maxLateralSearchDistance = 5f;
    public bool centerRaycastHit;

    public float leftRoadWidth;
    public float rightRoadWidth;

    [Header("Bike Reference")]
    public BikeMovement bikeMovement;

    void Start()
    {
        FindRoadSurfaces();
        BuildCombinedRoadMesh();
        ShowCombinedRoadMesh();
    }

    [ContextMenu("Find Road Surfaces")]
    public void FindRoadSurfaces()
    {
        roadSurfaces.Clear();

        MeshFilter[] allMeshes =
            FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);

        foreach (MeshFilter meshFilter in allMeshes)
        {
            if (meshFilter.gameObject.name.StartsWith(roadSurfacePrefix))
            {
                roadSurfaces.Add(meshFilter);
            }
        }

        Debug.Log("Found " + roadSurfaces.Count + " road surface segments.");
    }

    [ContextMenu("Build Combined Road Mesh")]
    public void BuildCombinedRoadMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        foreach (MeshFilter meshFilter in roadSurfaces)
        {
            Mesh mesh = meshFilter.sharedMesh;

            if (mesh == null)
                continue;

            MeshRenderer renderer =
                meshFilter.GetComponent<MeshRenderer>();

            if (renderer == null)
                continue;

            int roadSubmesh = -1;

            if (meshFilter.gameObject.name == "RoadSurface_001")
            {
                roadSubmesh = 1;
            }
            else if (renderer.sharedMaterials.Length == 1)
            {
                roadSubmesh = 0;
            }
            else if (renderer.sharedMaterials.Length == 2)
            {
                roadSubmesh = 0;
            }

            if (roadSubmesh < 0 ||
                roadSubmesh >= mesh.subMeshCount)
                continue;

            int vertexOffset = vertices.Count;

            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 worldPosition =
                    meshFilter.transform.TransformPoint(vertex);

                Vector3 localPosition =
                    transform.InverseTransformPoint(worldPosition);

                vertices.Add(localPosition);
            }

            int[] meshTriangles = mesh.GetTriangles(roadSubmesh);

            foreach (int triangleIndex in meshTriangles)
            {
                triangles.Add(vertexOffset + triangleIndex);
            }
        }

        if (combinedRoadMesh != null)
        {
            Destroy(combinedRoadMesh);
        }

        combinedRoadMesh = new Mesh();
        combinedRoadMesh.name = "CombinedRoadSurface";
        combinedRoadMesh.indexFormat = IndexFormat.UInt32;

        combinedRoadMesh.SetVertices(vertices);
        combinedRoadMesh.SetTriangles(triangles, 0);
        combinedRoadMesh.RecalculateBounds();

        Debug.Log(
            "Combined road mesh created. Vertices: " +
            vertices.Count +
            ", Triangles: " +
            triangles.Count / 3
        );
    }

    void ShowCombinedRoadMesh()
    {
        GameObject preview = new GameObject("RoadSurface_Preview");

        preview.transform.position = transform.position;
        preview.transform.rotation = transform.rotation;
        preview.transform.localScale = transform.lossyScale;

        MeshFilter filter = preview.AddComponent<MeshFilter>();
        filter.sharedMesh = combinedRoadMesh;

        // Alleen een collider aanmaken voor road detection.
        // Geen MeshRenderer of materiaal nodig.
        roadCollider = preview.AddComponent<MeshCollider>();
        roadCollider.sharedMesh = combinedRoadMesh;
    }

    void Update()
    {
        if (testPoint == null || bikeMovement == null || roadCollider == null)
            return;

        Vector3 leftDirection = -bikeMovement.transform.right;
        Vector3 rightDirection = bikeMovement.transform.right;

        Vector3 centerOrigin =
    testPoint.position + Vector3.up * raycastHeight;

        Ray centerRay = new Ray(centerOrigin, Vector3.down);

        centerRaycastHit = roadCollider.Raycast(
            centerRay,
            out RaycastHit centerHit,
            raycastDistance
        );

        Debug.DrawRay(
            centerOrigin,
            Vector3.down * raycastDistance,
            centerRaycastHit ? Color.green : Color.red
        );

        leftRoadWidth = MeasureRoadWidth(leftDirection);
        rightRoadWidth = MeasureRoadWidth(rightDirection);
    }

    float MeasureRoadWidth(Vector3 direction)
    {
        float lastValidDistance = 0f;

        for (float distance = lateralSearchStep;
             distance <= maxLateralSearchDistance;
             distance += lateralSearchStep)
        {
            Vector3 samplePosition =
                testPoint.position + direction * distance;

            Vector3 rayOrigin =
                samplePosition + Vector3.up * raycastHeight;

            Ray ray = new Ray(rayOrigin, Vector3.down);

            if (roadCollider.Raycast(ray, out RaycastHit hit, raycastDistance))
            {
                lastValidDistance = distance;

                Debug.DrawLine(
                    rayOrigin,
                    hit.point,
                    Color.green
                );
            }
            else
            {
                Debug.DrawRay(
                    rayOrigin,
                    Vector3.down * raycastDistance,
                    Color.red
                );

                break;
            }
        }

        return lastValidDistance;
    }
}
using UnityEngine;

public class RoutePointSnapper : MonoBehaviour
{
    public LayerMask roadLayer;
    public float rayHeight = 20f;
    public float rayDistance = 100f;

    [ContextMenu("Snap selected route points to road")]
    public void SnapSelectedRoutePoints()
    {
        foreach (Transform point in transform.GetComponentsInChildren<Transform>())
        {
            if (point == transform) continue;

            Vector3 origin = point.position + Vector3.up * rayHeight;

            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                rayDistance, roadLayer))
            {
                point.position = hit.point;
                Debug.Log(point.name + " snapped to road.");
            }
            else
            {
                Debug.LogWarning("No road found below " + point.name);
            }
        }
    }
}
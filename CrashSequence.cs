using UnityEngine;
using System.Collections;

public class CrashSequence : MonoBehaviour
{
    [Header("References")]
    public BikeMovement bikeMovement;
    public Transform physicalBike;
    public Transform cameraPivot;

    [Header("Crash Animation")]
    public float fallDuration = 0.8f;
    public float fallDistance = 1.0f;
    public float fallAngle = 65f;

    private bool crashStarted = false;
    private Vector3 initialBikePosition;
    private Quaternion initialBikeRotation;
    private Vector3 initialCameraPosition;

    void Start()
    {
        initialBikePosition = physicalBike.localPosition;
        initialBikeRotation = physicalBike.localRotation;
        initialCameraPosition = cameraPivot.localPosition;
    }

    void Update()
    {
        if (bikeMovement != null &&
            bikeMovement.hasCrashed &&
            !crashStarted)
        {
            crashStarted = true;
            StartCoroutine(PlayCrash());
        }
    }

    IEnumerator PlayCrash()
    {
        Vector3 bikeStartPosition = physicalBike.localPosition;
        Quaternion bikeStartRotation = physicalBike.localRotation;

        Vector3 cameraStartPosition = cameraPivot.localPosition;

        Quaternion bikeTargetRotation =
            bikeStartRotation *
            Quaternion.AngleAxis(fallAngle, Vector3.forward);

        Vector3 bikeTargetPosition =
            bikeStartPosition + Vector3.down * fallDistance;

        Vector3 cameraTargetPosition =
            cameraStartPosition + Vector3.down * fallDistance;

        float elapsed = 0f;

        while (elapsed < fallDuration)
        {
            float t = elapsed / fallDuration;
            t = Mathf.SmoothStep(0f, 1f, t);

            physicalBike.localPosition =
                Vector3.Lerp(bikeStartPosition, bikeTargetPosition, t);

            physicalBike.localRotation =
                Quaternion.Slerp(bikeStartRotation, bikeTargetRotation, t);

            cameraPivot.localPosition =
                Vector3.Lerp(cameraStartPosition, cameraTargetPosition, t);

            elapsed += Time.deltaTime;
            yield return null;
        }

        physicalBike.localPosition = bikeTargetPosition;
        physicalBike.localRotation = bikeTargetRotation;
        cameraPivot.localPosition = cameraTargetPosition;
    }

    public void ResetCrash()
    {
        StopAllCoroutines();

        physicalBike.localPosition = initialBikePosition;
        physicalBike.localRotation = initialBikeRotation;

        cameraPivot.localPosition = initialCameraPosition;

        crashStarted = false;
    }
}

using UnityEngine;

public class CameraSpeedEffects : MonoBehaviour
{
    [Header("References")]
    public Camera bikeCamera;
    public BikePhysics bikePhysics;
    public Transform cameraPivot;

    [Header("Field of View")]
    public float baseFOV = 85f;
    public float maxFOV = 100f;
    public float effectStartSpeed = 30f;
    public float maxEffectSpeed = 50f;
    public float fovSmoothSpeed = 2f;

    [Header("Camera Shake")]
    public float maxShakeIntensity = 0.035f;
    public float shakeFrequency = 18f;
    public float shakeStartSpeed = 30f;
    public float shakeMaxSpeed = 50f;
    public float shakeSmoothSpeed = 3f;

    private Vector3 originalPivotPosition;
    private float currentShakeIntensity;
    private float shakeTime;

    void Start()
    {
        if (bikeCamera != null)
            bikeCamera.fieldOfView = baseFOV;

        if (cameraPivot != null)
            originalPivotPosition = cameraPivot.localPosition;
    }

    void Update()
    {
        if (bikeCamera == null || bikePhysics == null)
            return;

        float speedKmh = bikePhysics.speed;

        UpdateFOV(speedKmh);
        UpdateCameraShake(speedKmh);
    }

    void UpdateFOV(float speedKmh)
    {
        float speedFactor = Mathf.InverseLerp(
            effectStartSpeed,
            maxEffectSpeed,
            speedKmh
        );

        float targetFOV = Mathf.Lerp(
            baseFOV,
            maxFOV,
            speedFactor
        );

        bikeCamera.fieldOfView = Mathf.Lerp(
            bikeCamera.fieldOfView,
            targetFOV,
            Time.deltaTime * fovSmoothSpeed
        );
    }

    void UpdateCameraShake(float speedKmh)
    {
        if (cameraPivot == null)
            return;

        float speedFactor = Mathf.InverseLerp(
            shakeStartSpeed,
            shakeMaxSpeed,
            speedKmh
        );

        float targetIntensity = maxShakeIntensity * speedFactor;

        currentShakeIntensity = Mathf.Lerp(
            currentShakeIntensity,
            targetIntensity,
            Time.deltaTime * shakeSmoothSpeed
        );

        shakeTime += Time.deltaTime * shakeFrequency;

        float offsetX = Mathf.Sin(shakeTime) * currentShakeIntensity;
        float offsetY = Mathf.Cos(shakeTime * 1.3f) * currentShakeIntensity;

        cameraPivot.localPosition = originalPivotPosition +
            new Vector3(offsetX, offsetY, 0f);
    }

    void LateUpdate()
    {
        if (cameraPivot != null)
        {
            // Keep the pivot from accumulating positional offsets.
            // The shake is applied relative to its original position.
        }
    }
}
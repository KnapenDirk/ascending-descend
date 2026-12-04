using UnityEngine;
using UnityEngine.Splines;

public class BikeMovement : MonoBehaviour
{
    [Header("References")]
    public SplineContainer roadSpline;
    public BikePhysics bikePhysics;
    public FeedbackController feedbackController;
    public Transform handlebar;
    private Quaternion initialHandlebarRotation;
    public Transform frontWheel;
    public Transform rearWheel;
    private Quaternion initialFrontWheelRotation;
    private Quaternion initialRearWheelRotation;
    private Quaternion initialPhysicalBikeRotation;
    public Transform physicalBike;

    [Header("Bike Lean")]
    public float maxLeanAngle = 17.5f;
    public float leanSpeed = 90f;
    [Range(0f, 1f)]
    public float leanSensitivity = 0.6f;
    private float wheelRotationAngle = 0f;


    [Header("Arduino Input")]
    public ArduinoSerialReader arduinoReader;
    public bool useArduinoInput = false;
    public bool invertSteering = false;

    [Header("Movement")]
    public float distanceAlongRoute = 0f;
    public float lateralOffset = 0f;

    [Header("Bike Steering")]
    public float wheelbase = 1.0f;
    public float maxSteeringAngle = 25f;
    public float steeringRadius = 0f;
    public float minimumTurningRadius = 3.0f;

    [Header("Current State")]
    public float steeringInput;
    public float headingAngle;

    [Header("Cornering / Grip")]
    public float gripCoefficient = 0.6f;
    public float lateralAcceleration = 0f;
    public float maxLateralAcceleration = 0f;
    public float gripUsage = 0f;

    [Range(0f, 1f)]
    public float slipAmount = 0f;

    [Header("Slip Behaviour")]
    public float slipAngle = 0f;
    private float currentMovementHeading;
    public float maxSlipAngle = 20f;
    public float gripOverloadDuration = 0f;
    public float crashThresholdDuration = 1.0f;
    public float minimumCrashSpeed = 15f;
    public bool hasCrashed = false;
    public bool enableCrashDetection = true;

    [Header("Sensor Calibration")]
    public float steeringZero;
    private float routeLength;

    public RoadSurfaceDetector roadSurfaceDetector;

    void Start()
    {
        if (frontWheel != null)
            initialFrontWheelRotation = frontWheel.localRotation;

        if (rearWheel != null)
            initialRearWheelRotation = rearWheel.localRotation;

        if (roadSpline == null || bikePhysics == null)
        {
            Debug.LogError("Missing references!");
            enabled = false;
            return;
        }

        routeLength = roadSpline.CalculateLength();
        currentMovementHeading = transform.eulerAngles.y;

        if (handlebar != null)
        {
            initialHandlebarRotation = handlebar.localRotation;
        }

        if (physicalBike != null)
        {
            initialPhysicalBikeRotation = physicalBike.localRotation;
        }
    }

    void Update()
    {
        // Allow steering calibration even before the trial starts
        if (useArduinoInput && arduinoReader != null &&
            Input.GetKeyDown(KeyCode.Z))
        {
            steeringZero = arduinoReader.steering;
            Debug.Log("Steering zero calibrated: " + steeringZero);
        }

        // Block bike movement until the trial starts
        if (bikePhysics != null && !bikePhysics.trialActive)
        {
            steeringInput = 0f;
            lateralAcceleration = 0f;
            bikePhysics.lateralAcceleration = 0f;
            return;
        }

        if (hasCrashed)
            return;

        if (distanceAlongRoute >= routeLength)
        {
            if (feedbackController != null)
            {
                feedbackController.ResetTrial();
            }

            return;
        }

        float dt = Time.deltaTime;
        float speed = bikePhysics.speed / 3.6f;

        // Rotate wheels according to bike speed
        float wheelRadius = 0.34f;

        wheelRotationAngle +=
            (speed / wheelRadius) * Mathf.Rad2Deg * dt;

        if (frontWheel != null)
        {
            frontWheel.localRotation =
                initialFrontWheelRotation *
                Quaternion.AngleAxis(wheelRotationAngle, Vector3.right);
        }

        if (rearWheel != null)
        {
            rearWheel.localRotation =
                initialRearWheelRotation *
                Quaternion.AngleAxis(wheelRotationAngle, Vector3.right);
        }

        // Read steering input
        if (useArduinoInput && arduinoReader != null)
        {
            
            // Read steering relative to calibrated zero
            steeringInput = Mathf.Clamp(
                Mathf.DeltaAngle(steeringZero, arduinoReader.steering) / 90f,
                -1f,
                1f
                );

            if (invertSteering)
            {
                steeringInput *= -1f;
            }
        }

        else
        {
            steeringInput = Input.GetAxis("Horizontal");
        }

        // Rotate visible handlebar
        if (handlebar != null)
        {
            float visualSteeringAngle = steeringInput * maxSteeringAngle;

            handlebar.localRotation =
                initialHandlebarRotation *
                Quaternion.AngleAxis(visualSteeringAngle, Vector3.forward);
        }

        // Calculate steering angle
        float steeringAngle =
            steeringInput * maxSteeringAngle * Mathf.Deg2Rad;

        // Calculate steering radius
        if (Mathf.Abs(steeringAngle) > 0.001f)
        {
            steeringRadius = Mathf.Max(
                wheelbase / Mathf.Abs(Mathf.Tan(steeringAngle)),
                minimumTurningRadius
            );
        }
        else
        {
            steeringRadius = 0f;
        }

        // Calculate lateral acceleration
        if (steeringRadius > 0f)
        {
            lateralAcceleration = (speed * speed) / steeringRadius;
        }
        else
        {
            lateralAcceleration = 0f;
        }

        // Calculate bike lean
        if (physicalBike != null)
        {
            float leanAngle = Mathf.Sign(steeringAngle) *
                Mathf.Atan(lateralAcceleration / 9.81f) *
                Mathf.Rad2Deg;

            leanAngle *= leanSensitivity;

            leanAngle = Mathf.Clamp(
                leanAngle,
                -maxLeanAngle,
                maxLeanAngle
            );

            Quaternion targetRotation =
                initialPhysicalBikeRotation *
                Quaternion.AngleAxis(leanAngle, Vector3.up);

            physicalBike.localRotation = Quaternion.RotateTowards(
                physicalBike.localRotation,
                targetRotation,
                leanSpeed * dt
            );
        }

        // Send lateral acceleration to BikePhysics
        bikePhysics.lateralAcceleration = lateralAcceleration;
        bikePhysics.availableGrip = gripCoefficient;

        maxLateralAcceleration = gripCoefficient * 9.81f;

        // Use combined braking and cornering grip
        gripUsage = bikePhysics.combinedGripUsage;

        // Measure duration and severity of grip overload
        if (enableCrashDetection)
        {
            float crashGripOverload = Mathf.Max(0f, gripUsage - 1.15f);

            if (crashGripOverload > 0f &&
                bikePhysics.speed > minimumCrashSpeed)
            {
                gripOverloadDuration += dt;

                // Calculate overload severity
                float overloadSeverity = Mathf.Clamp01(crashGripOverload / 0.8f);

                // Severe overload causes faster crashes
                float requiredCrashDuration = crashThresholdDuration *
                    Mathf.Lerp(1.5f, 0.4f, overloadSeverity);

                if (gripOverloadDuration >= requiredCrashDuration)
{
    hasCrashed = true;
    bikePhysics.speed = 0f;
    bikePhysics.riderPower = 0f;
    bikePhysics.brakeInput = 0f;
}
            }
            else
            {
                gripOverloadDuration = 0f;
            }
        }
        else
        {
            gripOverloadDuration = 0f;
            hasCrashed = false;
        }

        // Calculate progressive grip loss
        float gripOverload = Mathf.Max(0f, gripUsage - 1.15f);

        float targetSlip = Mathf.Clamp01(gripOverload / 0.8f);

        // Speed influence
        float speedFactor = Mathf.InverseLerp(5f, 30f, speed);

        // Progressive slip development
        float slipResponse = Mathf.Lerp(0.5f, 3f, targetSlip);

        slipAmount = Mathf.MoveTowards(
            slipAmount,
            targetSlip * speedFactor,
            slipResponse * dt
        );

        // Calculate bicycle yaw rate
        float yawRate = 0f;

        if (speed > 0.01f)
        {
            float frontGripEffect = 1f - bikePhysics.frontSlipAmount;

            yawRate = speed / wheelbase *
                      Mathf.Tan(steeringAngle) *
                      frontGripEffect;
        }

        // Rotate bike around its own position
        transform.Rotate(
            Vector3.up,
            yawRate * Mathf.Rad2Deg * dt,
            Space.World
        );

        // Calculate movement direction with slip
        float bikeHeading = transform.eulerAngles.y;

        float targetMovementHeading = bikeHeading;

        if (bikePhysics.rearSlipAmount > 0f &&
            Mathf.Abs(steeringInput) > 0.001f)
        {
            targetMovementHeading -=
                Mathf.Sign(steeringInput) *
                bikePhysics.rearSlipAmount *
                maxSlipAngle;
        }

        // Smoothly adjust actual movement direction
        currentMovementHeading = Mathf.MoveTowardsAngle(
            currentMovementHeading,
            targetMovementHeading,
            45f * dt
        );

        // Calculate movement using actual movement heading
        Vector3 movementDirection =
            Quaternion.Euler(0f, currentMovementHeading, 0f) * Vector3.forward;

        Vector3 movement = movementDirection * speed * dt;
        Vector3 proposedPosition = transform.position + movement;

        // Calculate slip angle for monitoring
        slipAngle = Mathf.DeltaAngle(
            bikeHeading,
            currentMovementHeading
        );

        // Check if proposed position is on the road
        bool canMove = false;

        if (roadSurfaceDetector != null &&
            roadSurfaceDetector.roadCollider != null)
        {
            Vector3 rayOrigin = proposedPosition + Vector3.up * 5f;
            Ray ray = new Ray(rayOrigin, Vector3.down);

            if (roadSurfaceDetector.roadCollider.Raycast(
                ray, out RaycastHit hit, 20f))
            {
                canMove = true;
            }
        }

        // Only apply movement when on road
        if (canMove)
        {
            transform.position = proposedPosition;
        }

        // Follow road surface height
        if (roadSurfaceDetector != null &&
            roadSurfaceDetector.roadCollider != null)
        {
            Vector3 rayOrigin = transform.position + Vector3.up * 5f;

            Ray ray = new Ray(rayOrigin, Vector3.down);

            if (roadSurfaceDetector.roadCollider.Raycast(
                ray, out RaycastHit hit, 20f))
            {
                Vector3 position = transform.position;
                position.y = hit.point.y;
                transform.position = position;
            }
        }

        // Update route progress using the spline direction
        float t = distanceAlongRoute / routeLength;

        Vector3 roadDirection =
            ((Vector3)roadSpline.EvaluateTangent(t)).normalized;

        Vector3 actualMovementDirection =
            Quaternion.Euler(0f, currentMovementHeading, 0f) * Vector3.forward;

        // Always advance along the route while the bike is moving
        distanceAlongRoute += speed * dt;

        distanceAlongRoute = Mathf.Clamp(
            distanceAlongRoute,
            0f,
            routeLength
        );

        // Update heading relative to the road
        headingAngle = Vector3.SignedAngle(
            roadDirection,
            transform.forward,
            Vector3.up
        );

        // Calculate lateral offset relative to the road centerline
        float closestDistance = float.MaxValue;
        Vector3 closestRoadPoint = Vector3.zero;
        Vector3 closestRoadDirection = Vector3.forward;

        const int offsetResolution = 2000;

        Vector3 flatBikePosition = new Vector3(
            transform.position.x,
            0f,
            transform.position.z
        );

        for (int i = 0; i <= offsetResolution; i++)
        {
            float sampleT = (float)i / offsetResolution;

            Vector3 point = roadSpline.EvaluatePosition(sampleT);
            Vector3 direction =
                ((Vector3)roadSpline.EvaluateTangent(sampleT)).normalized;

            direction.y = 0f;
            direction.Normalize();

            Vector3 flatPoint = new Vector3(
                point.x,
                0f,
                point.z
            );

            float distance = Vector3.Distance(
                flatBikePosition,
                flatPoint
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestRoadPoint = point;
                closestRoadDirection = direction;
            }
        }

        Vector3 roadRight =
            Vector3.Cross(Vector3.up, closestRoadDirection).normalized;

        Vector3 difference = transform.position - closestRoadPoint;
        difference.y = 0f;

        lateralOffset = Vector3.Dot(difference, roadRight);
    }

    public void ResetMovement()
    {
        // Reset movement variables
        distanceAlongRoute = 0f;
        lateralOffset = 0f;
        steeringInput = 0f;
        headingAngle = 0f;
        hasCrashed = false;
        gripOverloadDuration = 0f;
        slipAmount = 0f;

        // Get starting position and direction
        Vector3 roadPosition =
            (Vector3)roadSpline.EvaluatePosition(0f);

        Vector3 roadDirection =
            ((Vector3)roadSpline.EvaluateTangent(0f)).normalized;

        // Reset bike position and orientation
        transform.position = roadPosition;

        transform.rotation =
            Quaternion.LookRotation(roadDirection, Vector3.up);
        currentMovementHeading = transform.eulerAngles.y;

        // Reset crash state
        hasCrashed = false;
        gripOverloadDuration = 0f;

        // Reset slip state
        slipAmount = 0f;
        slipAngle = 0f;
    }
}
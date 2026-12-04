using UnityEngine;

public class BikePhysics : MonoBehaviour
{
    public enum PedalingMode
    {
        Keyboard,
        ANT
    }

    [Header("Pedaling Input")]
    public PedalingMode pedalingMode = PedalingMode.Keyboard;

    [Header("ANT+ Data")]
    public ANTDataReceiver antReceiver;
    public float riderCadence = 0f;

    [Header("Bike properties")]
    public float totalMass = 85f;
    public float gravity = 9.81f;
    public float slopeAngle = 6f;

    [Header("Arduino Brakes")]
    public ArduinoSerialReader arduinoReader;
    public bool useArduinoBrakes = true;

    public float brakeAngleRange = 30f;

    [Header("Brake Deadzone")]
    [Range(0f, 0.2f)]
    public float brakeDeadzone = 0.02f;

    private float brakeLeftStart;
    private float brakeRightStart;
    private bool brakeCalibrationComplete = false;

    [Header("Brake Direction")]
    public bool invertLeftBrakeDirection = false;
    public bool invertRightBrakeDirection = false;

    [Header("Resistance")]
    public float cda = 0.35f;
    public float airDensity = 1.225f;
    public float rollingResistance = 0.004f;

    [Header("Pedaling")]
    public float riderPower = 0f;
    public float maxPower = 400f;
    public float powerChangeRate = 150f;
    public float maxDriveForce = 500f;

    [Header("Pedaling Assistance")]
    public float powerMultiplier = 1.25f;

    [Header("Braking")]
    public float maxBrakeForce = 700f;
    [Range(0f, 1f)]
    public float brakeInput = 0f;

    [Header("Current state")]
    public float speed = 0f;

    [Header("Combined Grip")]
    public float longitudinalAcceleration = 0f;
    public float lateralAcceleration = 0f;
    public float combinedGripUsage = 0f;
    public float availableGrip = 0.6f;

    [Header("Individual Wheel Grip")]
    [Range(0f, 1f)]
    public float frontLoadShare = 0.45f;

    [Range(0f, 1f)]
    public float frontBrakeShare = 0.65f;

    [Range(0f, 1f)]
    public float frontLateralShare = 0.5f;

    [Header("Wheel Grip State")]
    public float frontGripUsage = 0f;
    public float rearGripUsage = 0f;

    public float frontSlipAmount = 0f;
    public float rearSlipAmount = 0f;

    [Header("Trial State")]
    public bool trialActive = false;

    void Update()
    {
        float dt = Time.deltaTime;

        // Calibrate all brake sensors when pressing Z
        if (Input.GetKeyDown(KeyCode.Z) && arduinoReader != null)
        {
            brakeLeftStart = arduinoReader.brakeLeft;
            brakeRightStart = arduinoReader.brakeRight;

            brakeCalibrationComplete = true;

            Debug.Log(
                "Brake calibration complete | " +
                "Left: " + brakeLeftStart +
                " | Right: " + brakeRightStart
            );
        }

        // Block bike physics until the trial starts
        if (!trialActive)
        {
            speed = 0f;
            riderPower = 0f;
            riderCadence = 0f;
            brakeInput = 0f;

            longitudinalAcceleration = 0f;
            combinedGripUsage = 0f;
            frontGripUsage = 0f;
            rearGripUsage = 0f;
            frontSlipAmount = 0f;
            rearSlipAmount = 0f;

            return;
        }

        // Pedaling input selection
        if (pedalingMode == PedalingMode.Keyboard)
        {
            if (Input.GetKey(KeyCode.W))
                riderPower += powerChangeRate * dt;

            if (Input.GetKey(KeyCode.S))
                riderPower -= powerChangeRate * dt;

            riderPower = Mathf.Clamp(riderPower, 0f, maxPower);
            riderCadence = 0f;
        }
        else if (pedalingMode == PedalingMode.ANT)
        {
            if (antReceiver != null)
            {
                riderPower = Mathf.Clamp(antReceiver.power, 0f, maxPower);
                riderCadence = antReceiver.cadence;
            }
            else
            {
                riderPower = 0f;
                riderCadence = 0f;
            }
        }

        // Keyboard brake
        float keyboardBrake = Input.GetKey(KeyCode.Space) ? 1f : 0f;

        // Arduino brake
        float leftBrake = 0f;
        float rightBrake = 0f;

        if (useArduinoBrakes && arduinoReader != null && brakeCalibrationComplete)
        {
            float leftAngle = Mathf.DeltaAngle(
                brakeLeftStart,
                arduinoReader.brakeLeft
            );

            float rightAngle = Mathf.DeltaAngle(
                brakeRightStart,
                arduinoReader.brakeRight
            );

            // Correct sensor direction if necessary
            if (invertLeftBrakeDirection)
                leftAngle = -leftAngle;

            if (invertRightBrakeDirection)
                rightAngle = -rightAngle;

            // Ignore movement in the opposite direction
            leftAngle = Mathf.Max(0f, leftAngle);
            rightAngle = Mathf.Max(0f, rightAngle);

            // Convert angle to brake input
            leftBrake = Mathf.Clamp01(leftAngle / brakeAngleRange);
            rightBrake = Mathf.Clamp01(rightAngle / brakeAngleRange);

            if (leftBrake < brakeDeadzone)
                leftBrake = 0f;

            if (rightBrake < brakeDeadzone)
                rightBrake = 0f;
        }

        float arduinoBrake = Mathf.Max(leftBrake, rightBrake);
        brakeInput = Mathf.Max(keyboardBrake, arduinoBrake);

        // Keep the bike stationary until pedaling starts
        if (riderPower <= 0f && speed <= 0.01f)
        {
            speed = 0f;
            return;
        }

        float velocity = speed / 3.6f;

        // Forces acting on the bike
        float slopeForce =
            totalMass * gravity *
            Mathf.Sin(slopeAngle * Mathf.Deg2Rad);

        float dragForce =
            0.5f * airDensity * cda * velocity * velocity;

        float rollingForce =
            totalMass * gravity *
            Mathf.Cos(slopeAngle * Mathf.Deg2Rad) *
            rollingResistance;

        // Apply pedaling assistance
        float effectivePower = riderPower * powerMultiplier;

        // Convert effective power into driving force
        float driveForce = 0f;

        if (effectivePower > 0f)
        {
            driveForce = effectivePower / Mathf.Max(velocity, 1f);
            driveForce = Mathf.Min(driveForce, maxDriveForce);
        }

        float brakingForce = brakeInput * maxBrakeForce;

        // Calculate maximum available tire acceleration
        float maxTireAcceleration = availableGrip * gravity;

        // Calculate lateral grip already being used
        float lateralGrip = Mathf.Min(
            Mathf.Abs(lateralAcceleration),
            maxTireAcceleration
        );

        // Calculate remaining grip for acceleration and braking
        float availableLongitudinalGrip = Mathf.Sqrt(
            Mathf.Max(
                0f,
                maxTireAcceleration * maxTireAcceleration -
                lateralGrip * lateralGrip
            )
        );

        // Calculate requested longitudinal acceleration
        float requestedLongitudinalAcceleration =
            (driveForce - brakingForce) / totalMass;

        // Calculate combined grip demand

        float normalizedLongitudinal =
            requestedLongitudinalAcceleration / maxTireAcceleration;

        float normalizedLateral =
            lateralAcceleration / maxTireAcceleration;

        combinedGripUsage = Mathf.Sqrt(
            normalizedLongitudinal * normalizedLongitudinal +
            normalizedLateral * normalizedLateral
            
        );

        // Calculate individual wheel grip demand
        float frontGripCapacity =
            maxTireAcceleration * frontLoadShare;

        float rearGripCapacity =
            maxTireAcceleration * (1f - frontLoadShare);

        // Separate braking and driving acceleration
        float driveAcceleration = driveForce / totalMass;
        float brakingAcceleration = brakingForce / totalMass;

        // Distribute longitudinal forces
        float frontLongitudinal =
            -brakingAcceleration * frontBrakeShare;

        float rearLongitudinal =
            driveAcceleration -
            brakingAcceleration * (1f - frontBrakeShare);

        // Distribute lateral acceleration
        float frontLateral =
            lateralAcceleration * frontLateralShare;

        float rearLateral =
            lateralAcceleration * (1f - frontLateralShare);

        // Calculate normalized grip usage per wheel
        frontGripUsage = Mathf.Sqrt(
            Mathf.Pow(frontLongitudinal / frontGripCapacity, 2f) +
            Mathf.Pow(frontLateral / frontGripCapacity, 2f)
        );

        rearGripUsage = Mathf.Sqrt(
            Mathf.Pow(rearLongitudinal / rearGripCapacity, 2f) +
            Mathf.Pow(rearLateral / rearGripCapacity, 2f)
        );

        // Calculate individual wheel slip targets
        float speedSlipFactor = Mathf.InverseLerp(10f, 35f, speed);

        float frontSlipTarget = Mathf.Clamp01(
            (frontGripUsage - 1.15f) / 0.8f
        ) * speedSlipFactor;

        float rearSlipTarget = Mathf.Clamp01(
            (rearGripUsage - 1.15f) / 0.8f
        ) * speedSlipFactor;

        // Smoothly develop individual wheel slip
        frontSlipAmount = Mathf.MoveTowards(
            frontSlipAmount,
            frontSlipTarget,
            2f * Time.deltaTime
        );

        rearSlipAmount = Mathf.MoveTowards(
            rearSlipAmount,
            rearSlipTarget,
            2f * Time.deltaTime
        );

        // Limit longitudinal acceleration to available grip
        longitudinalAcceleration = Mathf.Clamp(
            requestedLongitudinalAcceleration,
            -availableLongitudinalGrip,
            availableLongitudinalGrip
        );

        // Convert limited acceleration back into force
        float limitedTireForce =
            longitudinalAcceleration * totalMass;

        // Calculate total acceleration
        float netForce =
            limitedTireForce + slopeForce -
            dragForce - rollingForce;

        float acceleration = netForce / totalMass;

        
        velocity += acceleration * dt;
        velocity = Mathf.Max(0f, velocity);

        speed = velocity * 3.6f;
    }

    public void ResetPhysics()
    {
        speed = 0f;
        riderPower = 0f;
        brakeInput = 0f;
    }

    void Start()
    {
        if (arduinoReader != null)
        {
            brakeLeftStart = arduinoReader.brakeLeft;
            brakeRightStart = arduinoReader.brakeRight;
        }
    }
}
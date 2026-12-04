using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Globalization;

public class BikeDataLogger : MonoBehaviour
{
    [Header("References")]
    public BikeMovement bikeMovement;
    public BikePhysics bikePhysics;
    public IdealLineDeviation idealLineDeviation;
    public FeedbackController feedbackController;

    [Header("Test Information")]
    public string participantID = "P01";
    public string trialID = "T01";
    public string condition = "Baseline";

    [Header("Logging Settings")]
    public float loggingFrequency = 20f;
    public float startPowerThreshold = 5f;

    private float timer;
    private float elapsedTime;
    private bool isLogging = false;
    private bool isFinished = false;

    private StringBuilder data = new StringBuilder();
    private string startTime;

    void Start()
    {
        if (bikeMovement == null || bikePhysics == null ||
            idealLineDeviation == null)
        {
            Debug.LogError("Missing logger references!");
            enabled = false;
            return;
        }

        data.AppendLine(
            "ParticipantID,TrialID,Condition,StartTime," +
            "Time_s,Distance_m,Speed_kmh,Power_W,SteeringInput," +
            "HeadingAngle_deg,LateralOffset_m,BrakeInput," +
            "BrakeLeft,BrakeRight," +
            "LateralDeviation_m,AbsoluteDeviation_m"
        );

        Debug.Log("Logger ready. Waiting for participant to pedal.");
    }

    void Update()
    {
        if (isFinished)
            return;

        // Wait until participant starts pedaling
        if (!isLogging)
        {
            if (bikePhysics.riderPower > startPowerThreshold)
            {
                StartLogging();
            }
            else
            {
                return;
            }
        }

        // Stop logging when the route is completed
        if (bikeMovement.distanceAlongRoute >= bikeMovement.roadSpline.CalculateLength())
        {
            StopLogging();
            return;
        }

        timer += Time.deltaTime;

        float loggingInterval = 1f / loggingFrequency;

        while (timer >= loggingInterval)
        {
            timer -= loggingInterval;
            elapsedTime += loggingInterval;

            RecordData();
        }
    }

    void StartLogging()
    {
        // Determine the experimental condition
        if (feedbackController != null)
        {
            condition = feedbackController.GetRunCondition();

            // Lock feedback settings for the duration of the trial
            feedbackController.LockSettings();
        }
        else
        {
            Debug.LogError("FeedbackController reference is missing!");
        }

        isLogging = true;
        elapsedTime = 0f;
        timer = 0f;
        startTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        Debug.Log("Logging started! Condition: " + condition);
    }

    void RecordData()
    {
        string row =
            participantID + "," +
            trialID + "," +
            condition + "," +
            startTime + "," +
            elapsedTime.ToString("F3", CultureInfo.InvariantCulture) + "," +
            bikeMovement.distanceAlongRoute.ToString("F3", CultureInfo.InvariantCulture) + "," +
            bikePhysics.speed.ToString("F2", CultureInfo.InvariantCulture) + "," +
            bikePhysics.riderPower.ToString("F1", CultureInfo.InvariantCulture) + "," +
            bikeMovement.steeringInput.ToString("F3", CultureInfo.InvariantCulture) + "," +
            bikeMovement.headingAngle.ToString("F2", CultureInfo.InvariantCulture) + "," +
            bikeMovement.lateralOffset.ToString("F3", CultureInfo.InvariantCulture) + "," +
            bikePhysics.brakeInput.ToString("F2", CultureInfo.InvariantCulture) + "," +
            bikePhysics.arduinoReader.brakeLeft.ToString("F1", CultureInfo.InvariantCulture) + "," +
            bikePhysics.arduinoReader.brakeRight.ToString("F1", CultureInfo.InvariantCulture) + "," +
            idealLineDeviation.lateralDeviation.ToString("F3", CultureInfo.InvariantCulture) + "," +
            idealLineDeviation.absoluteDeviation.ToString("F3", CultureInfo.InvariantCulture);

        data.AppendLine(row);
    }

    void StopLogging()
    {
        isLogging = false;
        isFinished = true;

        SaveData();

        Debug.Log("Trial completed. Logging stopped.");
    }

    void SaveData()
    {
        string filename = "BikeData_" +
            participantID + "_" +
            trialID + "_" +
            DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";

        string path = Path.Combine(
            Application.persistentDataPath,
            filename
        );

        File.WriteAllText(path, data.ToString());

        Debug.Log("Bike data saved to: " + path);
    }

    void OnApplicationQuit()
    {
        // Save unfinished trials as well
        if (!isFinished && data.Length > 0)
        {
            SaveData();
        }
    }

    public void ResetLogger()
    {
        // Reset logging state
        timer = 0f;
        elapsedTime = 0f;
        isLogging = false;
        isFinished = false;

        // Clear previous trial data
        data.Clear();

        // Reset start time
        startTime = "";

        // Prepare new CSV header
        data.AppendLine(
            "ParticipantID,TrialID,Condition,StartTime," +
            "Time_s,Distance_m,Speed_kmh,Power_W,SteeringInput," +
            "HeadingAngle_deg,LateralOffset_m,BrakeInput," +
            "BrakeLeft,BrakeRight," +
            "LateralDeviation_m,AbsoluteDeviation_m"
        );

        Debug.Log("Logger reset. Ready for next trial.");

        Debug.Log("Logger reset. Header: " + data.ToString().Split('\n')[0]);
    }

    public void SaveActiveTrialBeforeReset()
    {
        if (isLogging && !isFinished)
        {
            Debug.Log("Active trial interrupted. Saving data before reset.");

            StopLogging();
        }
    }
}
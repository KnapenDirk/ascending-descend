using UnityEngine;
using TMPro;

public class TestSetupController : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField participantInput;
    public TMP_InputField trialInput;
    public GameObject testSetupPanel;

    [Header("Logger Reference")]
    public BikeDataLogger bikeDataLogger;

    [Header("Bike Reference")]
    public BikePhysics bikePhysics;

    public void StartTrial()
    {
        if (participantInput == null ||
            trialInput == null ||
            bikeDataLogger == null ||
            bikePhysics == null)
        {
            Debug.LogError("Test Setup: Missing references!");
            return;
        }

        string participantID = participantInput.text.Trim();
        string trialID = trialInput.text.Trim();

        if (string.IsNullOrEmpty(participantID) ||
            string.IsNullOrEmpty(trialID))
        {
            Debug.LogWarning("Please enter a Participant ID and Trial ID.");
            return;
        }

        bikeDataLogger.participantID = participantID;
        bikeDataLogger.trialID = trialID;

        // Activate bike movement
        bikePhysics.trialActive = true;

        testSetupPanel.SetActive(false);

        Debug.Log("Trial setup complete: " +
                  participantID + " - " + trialID);
    }

    public void ShowSetupPanel()
    {
        // Block bike movement while setting up
        if (bikePhysics != null)
        {
            bikePhysics.trialActive = false;
        }

        testSetupPanel.SetActive(true);
    }
}
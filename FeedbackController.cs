using UnityEngine;

public class FeedbackController : MonoBehaviour
{
    [Header("References")]
    public BikeMovement bikeMovement;
    public BikePhysics bikePhysics;
    public BikeDataLogger bikeDataLogger;
    public CrashSequence crashSequence;
    public TestSetupController testSetupController;

    [Header("Ideal Line")]
    public LineRenderer idealLineRenderer;
    public bool idealLineEnabled = false;

    [Header("Corner Information")]
    public IdealLineMarkers markerController;
    public GameObject turnProfileImage;
    public GameObject turnProfileTitle;
    public GameObject distanceToNextCorner;
    public bool assistedRunEnabled = false;

    [Header("Grip Awareness")]
    public GameObject gripReserveRing;
    public bool gripAwarenessEnabled = false;

    [Header("Run Condition")]
    private string selectedCondition = "Baseline";

    [Header("Run State")]
    public bool settingsLocked = false;
    public KeyCode resetKey = KeyCode.R;

    void Start()
    {
        SetIdealLine(false);
        SetAssistedRun(false);
        SetGripAwareness(false);

        selectedCondition = "Baseline";
        settingsLocked = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(resetKey))
        {
            ResetTrial();
            return;
        }

        if (settingsLocked)
            return;

        if (Input.GetKeyDown(KeyCode.Alpha1))
            SelectFeedbackCondition(1);

        if (Input.GetKeyDown(KeyCode.Alpha2))
            SelectFeedbackCondition(2);

        if (Input.GetKeyDown(KeyCode.Alpha3))
            SelectFeedbackCondition(3);
    }

    void SelectFeedbackCondition(int condition)
    {
        if (selectedCondition == GetConditionName(condition))
        {
            SetIdealLine(false);
            SetAssistedRun(false);
            SetGripAwareness(false);

            selectedCondition = "Baseline";

            Debug.Log("Selected condition: Baseline");
            return;
        }

        SetIdealLine(false);
        SetAssistedRun(false);
        SetGripAwareness(false);

        switch (condition)
        {
            case 1:
                SetAssistedRun(true);
                selectedCondition = "CornerInformation";
                break;

            case 2:
                SetIdealLine(true);
                selectedCondition = "IdealLine";
                break;

            case 3:
                SetGripAwareness(true);
                selectedCondition = "GripAwareness";
                break;
        }

        Debug.Log("Selected condition: " + selectedCondition);
    }

    string GetConditionName(int condition)
    {
        switch (condition)
        {
            case 1: return "CornerInformation";
            case 2: return "IdealLine";
            case 3: return "GripAwareness";
            default: return "Baseline";
        }
    }

    void SetIdealLine(bool enabled)
    {
        idealLineEnabled = enabled;

        if (markerController != null)
            markerController.SetMarkersVisible(enabled);

        Debug.Log("Ideal Line: " + (enabled ? "ON" : "OFF"));
    }

    void SetAssistedRun(bool enabled)
    {
        assistedRunEnabled = enabled;

        if (turnProfileImage != null)
            turnProfileImage.SetActive(enabled);

        if (turnProfileTitle != null)
            turnProfileTitle.SetActive(enabled);

        if (distanceToNextCorner != null)
            distanceToNextCorner.SetActive(enabled);

        Debug.Log("Corner Information: " + (enabled ? "ON" : "OFF"));
    }

    void SetGripAwareness(bool enabled)
    {
        gripAwarenessEnabled = enabled;

        if (gripReserveRing != null)
            gripReserveRing.SetActive(enabled);

        Debug.Log("Grip Awareness: " + (enabled ? "ON" : "OFF"));
    }

    public string GetRunCondition()
    {
        return selectedCondition;
    }

    public void LockSettings()
    {
        settingsLocked = true;

        Debug.Log("Feedback settings locked. Condition: " + GetRunCondition());
    }

    public void ResetTrial()
    {
        if (bikeDataLogger != null)
            bikeDataLogger.SaveActiveTrialBeforeReset();

        settingsLocked = false;

        SetIdealLine(false);
        SetAssistedRun(false);
        SetGripAwareness(false);

        selectedCondition = "Baseline";

        if (crashSequence != null)
            crashSequence.ResetCrash();

        if (bikeMovement != null)
            bikeMovement.ResetMovement();

        if (bikePhysics != null)
            bikePhysics.ResetPhysics();

        if (bikeDataLogger != null)
            bikeDataLogger.ResetLogger();

        if (testSetupController != null)
            testSetupController.ShowSetupPanel();

        Debug.Log("Trial reset. Ready for a new run.");
    }
}
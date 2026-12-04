using UnityEngine;
using UnityEngine.UI;

public class TurnProfileDisplay : MonoBehaviour
{
    [Header("References")]
    public CornerWarningSystem warningSystem;
    public Image profileImage;

    [Header("Turn Profile Sprites")]
    public Sprite gentleLeft;
    public Sprite gentleRight;
    public Sprite mediumLeft;
    public Sprite mediumRight;
    public Sprite sharpLeft;
    public Sprite sharpRight;

    void Update()
    {
        if (warningSystem == null || profileImage == null)
            return;

        if (!warningSystem.hasNextCorner)
        {
            profileImage.enabled = false;
            return;
        }

        profileImage.enabled = true;

        string profile = warningSystem.nextCornerProfile;
        string direction = warningSystem.nextCornerDirection;

        bool isLeft = direction == "Negative";

        switch (profile)
        {
            case "Gentle":
                profileImage.sprite = isLeft ? gentleLeft : gentleRight;
                break;

            case "Medium":
                profileImage.sprite = isLeft ? mediumLeft : mediumRight;
                break;

            case "Sharp":
                profileImage.sprite = isLeft ? sharpLeft : sharpRight;
                break;
        }
    }
}
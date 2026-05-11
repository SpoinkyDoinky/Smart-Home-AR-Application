using UnityEngine;

/// <summary>
/// Helper component for positioning a world-space UI object in front of the user.
/// 
/// This can be used for menus or canvases that need to appear at a fixed distance
/// from the headset view. It supports both instant recentering and smooth following.
/// 
/// In the current project, UIManager handles most active UI panel positioning,
/// but this script is still useful as a reusable positioning helper if attached
/// to a world-space canvas or panel.
/// </summary>
public class WorldUIPositioner : MonoBehaviour
{
    [Header("Target")]

    // Usually assigned to the Main Camera inside the XR Origin.
    // If left empty, the script attempts to use Camera.main.
    [SerializeField] private Transform userViewTransform;

    [Header("Placement")]

    // Distance in metres from the user where the UI should appear.
    [SerializeField] private float distanceFromUser = 1.5f;

    // Vertical offset applied to the UI position.
    // Negative values place the UI slightly lower in the user's view.
    [SerializeField] private float heightOffset = -0.15f;

    // If true, the UI is positioned using only the horizontal direction of the
    // user's view. This stops the UI from moving up/down when the user tilts
    // their head.
    [SerializeField] private bool useOnlyHorizontalForward = true;

    [Header("Rotation")]

    // If true, the UI rotates to face the user.
    [SerializeField] private bool faceUser = true;

    // Useful if the UI appears backwards due to canvas orientation.
    [SerializeField] private bool flipFacingDirection = false;

    [Header("Smooth Follow")]

    // How quickly the UI moves towards the target position during smooth follow.
    [SerializeField] private float followMoveSpeed = 8f;

    // How quickly the UI rotates towards the target rotation during smooth follow.
    [SerializeField] private float followRotateSpeed = 8f;

    private void Awake()
    {
        // Automatically use the main camera if a target was not assigned manually.
        if (userViewTransform == null && Camera.main != null)
        {
            userViewTransform = Camera.main.transform;
        }
    }

    /// <summary>
    /// Instantly moves and rotates this UI object in front of the user.
    /// 
    /// This is useful when opening a menu and snapping it into a comfortable
    /// starting position.
    /// </summary>
    public void RecenterInFrontOfUser()
    {
        if (!TryGetTargetPlacement(out Vector3 targetPosition, out Quaternion targetRotation))
        {
            return;
        }

        transform.position = targetPosition;
        transform.rotation = targetRotation;
    }

    /// <summary>
    /// Smoothly moves and rotates this UI object towards the user's current view.
    /// 
    /// This is useful for menus that should gently follow the user instead of
    /// snapping instantly every frame.
    /// </summary>
    public void SmoothFollowInFrontOfUser(float deltaTime)
    {
        if (!TryGetTargetPlacement(out Vector3 targetPosition, out Quaternion targetRotation))
        {
            return;
        }

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            deltaTime * followMoveSpeed
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            deltaTime * followRotateSpeed
        );
    }

    /// <summary>
    /// Calculates the target position and rotation for the UI object.
    /// 
    /// Returns false if no user view/camera can be found.
    /// </summary>
    private bool TryGetTargetPlacement(out Vector3 targetPosition, out Quaternion targetRotation)
    {
        targetPosition = transform.position;
        targetRotation = transform.rotation;

        if (userViewTransform == null)
        {
            if (Camera.main != null)
            {
                userViewTransform = Camera.main.transform;
            }
            else
            {
                Debug.LogWarning("WorldUIPositioner could not find a camera.");
                return false;
            }
        }

        Vector3 forwardDirection = userViewTransform.forward;

        // Project the forward direction onto the horizontal plane so the UI stays
        // level instead of following the user's head pitch.
        if (useOnlyHorizontalForward)
        {
            forwardDirection = Vector3.ProjectOnPlane(forwardDirection, Vector3.up);

            if (forwardDirection.sqrMagnitude < 0.001f)
            {
                forwardDirection = userViewTransform.forward;
            }
        }

        forwardDirection.Normalize();

        targetPosition =
            userViewTransform.position +
            forwardDirection * distanceFromUser +
            Vector3.up * heightOffset;

        if (faceUser)
        {
            Vector3 directionToUser = userViewTransform.position - targetPosition;

            // Keep the UI upright by ignoring vertical rotation.
            directionToUser.y = 0f;

            if (directionToUser.sqrMagnitude > 0.001f)
            {
                targetRotation = Quaternion.LookRotation(
                    directionToUser.normalized,
                    Vector3.up
                );

                // Some world-space canvases face the opposite direction by default.
                // This option corrects that without needing to rotate the prefab manually.
                if (flipFacingDirection)
                {
                    targetRotation *= Quaternion.Euler(0f, 180f, 0f);
                }
            }
        }

        return true;
    }
}
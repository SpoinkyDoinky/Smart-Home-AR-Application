using UnityEngine;

public class WorldUIPositioner : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform userViewTransform;

    [Header("Placement")]
    [SerializeField] private float distanceFromUser = 1.5f;
    [SerializeField] private float heightOffset = -0.15f;
    [SerializeField] private bool useOnlyHorizontalForward = true;

    [Header("Rotation")]
    [SerializeField] private bool faceUser = true;
    [SerializeField] private bool flipFacingDirection = false;

    [Header("Smooth Follow")]
    [SerializeField] private float followMoveSpeed = 8f;
    [SerializeField] private float followRotateSpeed = 8f;

    private void Awake()
    {
        if (userViewTransform == null && Camera.main != null)
        {
            userViewTransform = Camera.main.transform;
        }
    }

    public void RecenterInFrontOfUser()
    {
        if (!TryGetTargetPlacement(out Vector3 targetPosition, out Quaternion targetRotation))
            return;

        transform.position = targetPosition;
        transform.rotation = targetRotation;
    }

    public void SmoothFollowInFrontOfUser(float deltaTime)
    {
        if (!TryGetTargetPlacement(out Vector3 targetPosition, out Quaternion targetRotation))
            return;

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
            directionToUser.y = 0f;

            if (directionToUser.sqrMagnitude > 0.001f)
            {
                targetRotation = Quaternion.LookRotation(directionToUser.normalized, Vector3.up);

                if (flipFacingDirection)
                {
                    targetRotation *= Quaternion.Euler(0f, 180f, 0f);
                }
            }
        }

        return true;
    }
}
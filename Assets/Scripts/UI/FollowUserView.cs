using UnityEngine;

public class FollowUserView : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform userViewTransform;

    [Header("Follow Position")]
    [SerializeField] private float distanceFromUser = 1.4f;
    [SerializeField] private float heightOffset = -0.05f;
    [SerializeField] private bool useHorizontalForwardOnly = true;

    [Header("Smoothing")]
    [SerializeField] private bool smoothFollow = true;
    [SerializeField] private float positionSmoothSpeed = 8f;
    [SerializeField] private float rotationSmoothSpeed = 8f;

    [Header("Dead Zone")]
    [SerializeField] private bool useDeadZone = true;
    [SerializeField] private float movementDeadZone = 0.15f;
    [SerializeField] private float rotationDeadZoneDegrees = 8f;

    private void Awake()
    {
        if (userViewTransform == null && Camera.main != null)
        {
            userViewTransform = Camera.main.transform;
        }
    }

    private void LateUpdate()
    {
        if (userViewTransform == null)
        {
            return;
        }

        Vector3 forward = userViewTransform.forward;

        if (useHorizontalForwardOnly)
        {
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.001f)
            {
                forward = userViewTransform.forward;
            }
        }

        forward.Normalize();

        Vector3 targetPosition =
            userViewTransform.position +
            forward * distanceFromUser +
            Vector3.up * heightOffset;

        Vector3 lookDirection = transform.position - userViewTransform.position;

        if (useHorizontalForwardOnly)
        {
            lookDirection.y = 0f;
        }

        Quaternion targetRotation = transform.rotation;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            targetRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
        }

        bool shouldMove = true;
        bool shouldRotate = true;

        if (useDeadZone)
        {
            float distanceFromTarget = Vector3.Distance(transform.position, targetPosition);
            float angleFromTarget = Quaternion.Angle(transform.rotation, targetRotation);

            shouldMove = distanceFromTarget > movementDeadZone;
            shouldRotate = angleFromTarget > rotationDeadZoneDegrees;
        }

        if (smoothFollow)
        {
            if (shouldMove)
            {
                transform.position = Vector3.Lerp(
                    transform.position,
                    targetPosition,
                    Time.deltaTime * positionSmoothSpeed
                );
            }

            if (shouldRotate)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    Time.deltaTime * rotationSmoothSpeed
                );
            }
        }
        else
        {
            if (shouldMove)
            {
                transform.position = targetPosition;
            }

            if (shouldRotate)
            {
                transform.rotation = targetRotation;
            }
        }
    }

    public void SnapToUserView()
    {
        if (userViewTransform == null)
        {
            return;
        }

        Vector3 forward = userViewTransform.forward;

        if (useHorizontalForwardOnly)
        {
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.001f)
            {
                forward = userViewTransform.forward;
            }
        }

        forward.Normalize();

        transform.position =
            userViewTransform.position +
            forward * distanceFromUser +
            Vector3.up * heightOffset;

        Vector3 lookDirection = transform.position - userViewTransform.position;

        if (useHorizontalForwardOnly)
        {
            lookDirection.y = 0f;
        }

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
        }
    }
}
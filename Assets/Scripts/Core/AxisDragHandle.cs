using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Allows a placed sensor marker to be moved along a single world axis using
/// XR ray interaction.
/// 
/// Each handle is assigned an axis, such as X, Y, or Z. When the user selects
/// and drags the handle with the Quest controller ray, the target object moves
/// only along that assigned axis.
/// </summary>
public class AxisDragHandle : MonoBehaviour
{
    /// <summary>
    /// The axis this handle controls.
    /// </summary>
    public enum MovementAxis
    {
        X,
        Y,
        Z
    }

    [Header("Axis Settings")]
    [SerializeField] private MovementAxis axis = MovementAxis.X;

    // The object that should be moved when this handle is dragged.
    // This is normally the placed sensor marker parent object.
    [SerializeField] private Transform targetToMove;

    [Header("Movement Settings")]

    // Allows the movement sensitivity to be adjusted from the Inspector.
    [SerializeField] private float movementMultiplier = 1f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private XRSimpleInteractable xrInteractable;
    private Renderer[] renderers;
    private Collider[] colliders;

    // The XR interactor currently selecting this handle.
    // This is usually the controller ray transform.
    private Transform activeInteractorTransform;

    private bool isXRDragging;

    // Values captured at the start of a drag operation.
    // These are used so movement is relative to the initial grab position.
    private Vector3 dragStartTargetPosition;
    private Vector3 dragStartAxisOrigin;
    private Vector3 dragAxisWorld;
    private float dragStartAxisValue;

    private void Awake()
    {
        CacheComponents();
        EnsureXRInteractableExists();
        RegisterXREvents();
    }

    private void OnDestroy()
    {
        // Remove XR event listeners to avoid callbacks being fired on destroyed objects.
        if (xrInteractable != null)
        {
            xrInteractable.selectEntered.RemoveListener(OnXRSelectEntered);
            xrInteractable.selectExited.RemoveListener(OnXRSelectExited);
        }
    }

    private void Update()
    {
        // While selected, continuously update the target position based on the
        // current controller ray direction.
        if (isXRDragging)
        {
            UpdateXRDrag();
        }
    }

    /// <summary>
    /// Assigns the transform that this handle should move.
    /// </summary>
    public void SetTarget(Transform newTarget)
    {
        targetToMove = newTarget;
    }

    /// <summary>
    /// Shows or hides the visual handle and enables/disables its colliders.
    /// 
    /// Disabling colliders is important because hidden handles should not still
    /// be selectable by the XR ray.
    /// </summary>
    public void SetVisible(bool visible)
    {
        CacheComponents();

        foreach (Renderer handleRenderer in renderers)
        {
            if (handleRenderer != null)
            {
                handleRenderer.enabled = visible;
            }
        }

        foreach (Collider handleCollider in colliders)
        {
            if (handleCollider != null)
            {
                handleCollider.enabled = visible;
            }
        }

        // If the handle is hidden during a drag, cancel the drag state safely.
        if (!visible)
        {
            isXRDragging = false;
            activeInteractorTransform = null;
        }
    }

    /// <summary>
    /// Caches renderers and colliders from this handle and its children.
    /// </summary>
    private void CacheComponents()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
    }

    /// <summary>
    /// Ensures the handle has an XRSimpleInteractable component so it can be
    /// selected by the XR ray interactor.
    /// </summary>
    private void EnsureXRInteractableExists()
    {
        xrInteractable = GetComponent<XRSimpleInteractable>();

        if (xrInteractable == null)
        {
            xrInteractable = gameObject.AddComponent<XRSimpleInteractable>();

            if (showDebugLogs)
            {
                Debug.LogWarning(
                    $"{gameObject.name} was missing XR Simple Interactable, so one was added automatically."
                );
            }
        }

        ConfigureInteractableColliders();
    }

    /// <summary>
    /// Assigns the handle's collider to the XR interactable.
    /// Without a collider, the controller ray cannot select the handle.
    /// </summary>
    private void ConfigureInteractableColliders()
    {
        if (xrInteractable == null)
        {
            return;
        }

        xrInteractable.colliders.Clear();

        Collider ownCollider = GetComponent<Collider>();

        if (ownCollider != null)
        {
            xrInteractable.colliders.Add(ownCollider);
        }
        else if (showDebugLogs)
        {
            Debug.LogWarning(
                $"{gameObject.name} has no Collider. XR ray selection will not work on this handle."
            );
        }
    }

    /// <summary>
    /// Registers callbacks for when the XR ray starts and stops selecting this handle.
    /// </summary>
    private void RegisterXREvents()
    {
        if (xrInteractable == null)
        {
            return;
        }

        // Remove first to avoid duplicate listener registration if this method
        // is ever called more than once.
        xrInteractable.selectEntered.RemoveListener(OnXRSelectEntered);
        xrInteractable.selectExited.RemoveListener(OnXRSelectExited);

        xrInteractable.selectEntered.AddListener(OnXRSelectEntered);
        xrInteractable.selectExited.AddListener(OnXRSelectExited);

        if (showDebugLogs)
        {
            Debug.Log($"AxisDragHandle XR listener ready on: {gameObject.name}");
        }
    }

    /// <summary>
    /// Called when the user selects the handle with the XR ray.
    /// </summary>
    private void OnXRSelectEntered(SelectEnterEventArgs args)
    {
        // Prevent movement handles from being used while modal UI is open.
        if (WorldInteractionLock.IsWorldInteractionBlocked)
        {
            if (showDebugLogs)
            {
                Debug.Log($"Ignored XR handle click because modal UI is open: {gameObject.name}");
            }

            return;
        }

        if (showDebugLogs)
        {
            Debug.Log($"XR SELECTED HANDLE: {gameObject.name}");
        }

        if (targetToMove == null)
        {
            Debug.LogWarning(
                $"{gameObject.name} cannot move anything because Target To Move is not assigned."
            );

            return;
        }

        activeInteractorTransform = args.interactorObject.transform;

        BeginXRDrag();

        isXRDragging = true;
    }

    /// <summary>
    /// Called when the user releases the handle.
    /// </summary>
    private void OnXRSelectExited(SelectExitEventArgs args)
    {
        if (showDebugLogs)
        {
            Debug.Log($"XR RELEASED HANDLE: {gameObject.name}");
        }

        isXRDragging = false;
        activeInteractorTransform = null;
    }

    /// <summary>
    /// Captures the starting state of the drag.
    /// 
    /// The target's initial position and the starting controller ray position
    /// are used as the baseline for calculating movement.
    /// </summary>
    private void BeginXRDrag()
    {
        dragStartTargetPosition = targetToMove.position;
        dragStartAxisOrigin = targetToMove.position;
        dragAxisWorld = GetWorldAxis();

        if (activeInteractorTransform != null)
        {
            dragStartAxisValue = GetClosestValueAlongAxisFromRay(
                activeInteractorTransform.position,
                activeInteractorTransform.forward
            );
        }
        else
        {
            dragStartAxisValue = 0f;
        }
    }

    /// <summary>
    /// Updates the target's position while the user is dragging the handle.
    /// 
    /// The controller ray is projected onto the selected movement axis, and the
    /// target is moved by the difference from the drag start position.
    /// </summary>
    private void UpdateXRDrag()
    {
        if (targetToMove == null || activeInteractorTransform == null)
        {
            return;
        }

        float currentAxisValue = GetClosestValueAlongAxisFromRay(
            activeInteractorTransform.position,
            activeInteractorTransform.forward
        );

        float movementAmount =
            (currentAxisValue - dragStartAxisValue) * movementMultiplier;

        targetToMove.position =
            dragStartTargetPosition + dragAxisWorld * movementAmount;
    }

    /// <summary>
    /// Converts the selected enum axis into a world-space direction.
    /// </summary>
    private Vector3 GetWorldAxis()
    {
        switch (axis)
        {
            case MovementAxis.X:
                return Vector3.right;

            case MovementAxis.Y:
                return Vector3.up;

            case MovementAxis.Z:
                return Vector3.forward;

            default:
                return Vector3.right;
        }
    }

    /// <summary>
    /// Finds the closest point value along the movement axis from the current XR ray.
    /// 
    /// This allows the handle to behave like a one-dimensional slider, even though
    /// the user is interacting with it through a 3D controller ray.
    /// </summary>
    private float GetClosestValueAlongAxisFromRay(Vector3 rayOrigin, Vector3 rayDirection)
    {
        Vector3 axisDirection = dragAxisWorld.normalized;
        rayDirection = rayDirection.normalized;

        Vector3 difference = dragStartAxisOrigin - rayOrigin;

        float axisDotRay = Vector3.Dot(axisDirection, rayDirection);
        float axisDotDifference = Vector3.Dot(axisDirection, difference);
        float rayDotDifference = Vector3.Dot(rayDirection, difference);

        float denominator = 1f - axisDotRay * axisDotRay;

        // If the ray is almost parallel to the movement axis, the calculation
        // becomes unstable. In that case, keep the previous value.
        if (Mathf.Abs(denominator) < 0.0001f)
        {
            return dragStartAxisValue;
        }

        return (axisDotRay * rayDotDifference - axisDotDifference) / denominator;
    }
}
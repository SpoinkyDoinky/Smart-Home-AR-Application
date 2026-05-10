using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class AxisDragHandle : MonoBehaviour
{
    public enum MovementAxis
    {
        X,
        Y,
        Z
    }

    [Header("Axis Settings")]
    [SerializeField] private MovementAxis axis = MovementAxis.X;
    [SerializeField] private Transform targetToMove;

    [Header("Movement Settings")]
    [SerializeField] private float movementMultiplier = 1f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private XRSimpleInteractable xrInteractable;
    private Renderer[] renderers;
    private Collider[] colliders;

    private Transform activeInteractorTransform;

    private bool isXRDragging;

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
        if (xrInteractable != null)
        {
            xrInteractable.selectEntered.RemoveListener(OnXRSelectEntered);
            xrInteractable.selectExited.RemoveListener(OnXRSelectExited);
        }
    }

    private void Update()
    {
        if (isXRDragging)
        {
            UpdateXRDrag();
        }
    }

    public void SetTarget(Transform newTarget)
    {
        targetToMove = newTarget;
    }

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

        if (!visible)
        {
            isXRDragging = false;
            activeInteractorTransform = null;
        }
    }

    private void CacheComponents()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
    }

    private void EnsureXRInteractableExists()
    {
        xrInteractable = GetComponent<XRSimpleInteractable>();

        if (xrInteractable == null)
        {
            xrInteractable = gameObject.AddComponent<XRSimpleInteractable>();

            if (showDebugLogs)
            {
                Debug.LogWarning($"{gameObject.name} was missing XR Simple Interactable, so one was added automatically.");
            }
        }

        ConfigureInteractableColliders();
    }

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
            Debug.LogWarning($"{gameObject.name} has no Collider. XR ray selection will not work on this handle.");
        }
    }

    private void RegisterXREvents()
    {
        if (xrInteractable == null)
        {
            return;
        }

        xrInteractable.selectEntered.RemoveListener(OnXRSelectEntered);
        xrInteractable.selectExited.RemoveListener(OnXRSelectExited);

        xrInteractable.selectEntered.AddListener(OnXRSelectEntered);
        xrInteractable.selectExited.AddListener(OnXRSelectExited);

        if (showDebugLogs)
        {
            Debug.Log($"AxisDragHandle XR listener ready on: {gameObject.name}");
        }
    }

    private void OnXRSelectEntered(SelectEnterEventArgs args)
    {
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
            Debug.LogWarning($"{gameObject.name} cannot move anything because Target To Move is not assigned.");
            return;
        }

        activeInteractorTransform = args.interactorObject.transform;

        BeginXRDrag();

        isXRDragging = true;
    }

    private void OnXRSelectExited(SelectExitEventArgs args)
    {
        if (showDebugLogs)
        {
            Debug.Log($"XR RELEASED HANDLE: {gameObject.name}");
        }

        isXRDragging = false;
        activeInteractorTransform = null;
    }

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

        float movementAmount = (currentAxisValue - dragStartAxisValue) * movementMultiplier;

        targetToMove.position = dragStartTargetPosition + dragAxisWorld * movementAmount;
    }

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

    private float GetClosestValueAlongAxisFromRay(Vector3 rayOrigin, Vector3 rayDirection)
    {
        Vector3 axisDirection = dragAxisWorld.normalized;
        rayDirection = rayDirection.normalized;

        Vector3 difference = dragStartAxisOrigin - rayOrigin;

        float axisDotRay = Vector3.Dot(axisDirection, rayDirection);
        float axisDotDifference = Vector3.Dot(axisDirection, difference);
        float rayDotDifference = Vector3.Dot(rayDirection, difference);

        float denominator = 1f - axisDotRay * axisDotRay;

        if (Mathf.Abs(denominator) < 0.0001f)
        {
            return dragStartAxisValue;
        }

        return (axisDotRay * rayDotDifference - axisDotDifference) / denominator;
    }
}
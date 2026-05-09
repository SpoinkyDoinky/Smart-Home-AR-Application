using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Collider))]
public class AxisDragHandle : MonoBehaviour
{
    public enum Axis
    {
        X,
        Y,
        Z
    }

    [Header("Axis Settings")]
    [SerializeField] private Axis axis = Axis.X;
    [SerializeField] private Transform targetToMove;

    [Header("Movement Settings")]
    [SerializeField] private float xrMovementMultiplier = 2.0f;

    private XRSimpleInteractable xrInteractable;

    private Transform activeInteractorTransform;
    private Transform activeCameraTransform;

    private bool isMouseDragging;
    private bool isXRDragging;

    private Vector3 dragAxisWorld;
    private Vector3 dragStartTargetPosition;
    private float dragStartAxisValue;

    private void Awake()
    {
        xrInteractable = GetComponent<XRSimpleInteractable>();

        if (xrInteractable == null)
        {
            xrInteractable = gameObject.AddComponent<XRSimpleInteractable>();
        }

        xrInteractable.selectEntered.AddListener(OnXRSelectEntered);
        xrInteractable.selectExited.AddListener(OnXRSelectExited);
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
        gameObject.SetActive(visible);
    }

    private Vector3 GetWorldAxis()
    {
        return axis switch
        {
            Axis.X => Vector3.right,
            Axis.Y => Vector3.up,
            Axis.Z => Vector3.forward,
            _ => Vector3.right
        };
    }

    private void BeginDrag(Vector3 startPoint)
    {
        if (targetToMove == null)
            return;

        dragAxisWorld = GetWorldAxis();
        dragStartTargetPosition = targetToMove.position;
        dragStartAxisValue = Vector3.Dot(startPoint, dragAxisWorld);
    }

    private void ApplyDrag(Vector3 currentPoint, float multiplier = 1.0f)
    {
        if (targetToMove == null)
            return;

        float currentAxisValue = Vector3.Dot(currentPoint, dragAxisWorld);
        float axisDelta = (currentAxisValue - dragStartAxisValue) * multiplier;

        targetToMove.position = dragStartTargetPosition + dragAxisWorld * axisDelta;
    }

    // ------------------------------------------------------------
    // Mouse/editor dragging
    // ------------------------------------------------------------

    private void OnMouseDown()
    {
        if (Camera.main == null || targetToMove == null)
            return;

        activeCameraTransform = Camera.main.transform;

        if (TryGetPointFromMouseRay(out Vector3 startPoint))
        {
            isMouseDragging = true;
            BeginDrag(startPoint);
        }
    }

    private void OnMouseDrag()
    {
        if (!isMouseDragging)
            return;

        if (TryGetPointFromMouseRay(out Vector3 currentPoint))
        {
            ApplyDrag(currentPoint);
        }
    }

    private void OnMouseUp()
    {
        isMouseDragging = false;
    }

    private bool TryGetPointFromMouseRay(out Vector3 point)
    {
        point = Vector3.zero;

        if (Camera.main == null || targetToMove == null)
            return false;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        return TryGetPointFromRay(ray, Camera.main.transform, out point);
    }

    // ------------------------------------------------------------
    // XR controller dragging
    // ------------------------------------------------------------

    private void OnXRSelectEntered(SelectEnterEventArgs args)
    {
        if (targetToMove == null)
            return;

        activeInteractorTransform = (args.interactorObject as Component)?.transform;

        if (activeInteractorTransform == null)
            return;

        Ray ray = new Ray(activeInteractorTransform.position, activeInteractorTransform.forward);

        if (TryGetPointFromRay(ray, activeInteractorTransform, out Vector3 startPoint))
        {
            isXRDragging = true;
            BeginDrag(startPoint);
        }
    }

    private void OnXRSelectExited(SelectExitEventArgs args)
    {
        isXRDragging = false;
        activeInteractorTransform = null;
    }

    private void UpdateXRDrag()
    {
        if (activeInteractorTransform == null)
        {
            isXRDragging = false;
            return;
        }

        Ray ray = new Ray(activeInteractorTransform.position, activeInteractorTransform.forward);

        if (TryGetPointFromRay(ray, activeInteractorTransform, out Vector3 currentPoint))
        {
            ApplyDrag(currentPoint, xrMovementMultiplier);
        }
    }

    // ------------------------------------------------------------
    // Shared ray/axis plane calculation
    // ------------------------------------------------------------

    private bool TryGetPointFromRay(Ray ray, Transform viewTransform, out Vector3 point)
    {
        point = Vector3.zero;

        if (targetToMove == null)
            return false;

        Vector3 worldAxis = GetWorldAxis();

        Vector3 planeNormal = Vector3.ProjectOnPlane(viewTransform.forward, worldAxis);

        if (planeNormal.sqrMagnitude < 0.001f)
        {
            planeNormal = Vector3.ProjectOnPlane(viewTransform.up, worldAxis);
        }

        if (planeNormal.sqrMagnitude < 0.001f)
        {
            planeNormal = Vector3.Cross(worldAxis, Vector3.up);

            if (planeNormal.sqrMagnitude < 0.001f)
            {
                planeNormal = Vector3.Cross(worldAxis, Vector3.right);
            }
        }

        planeNormal.Normalize();

        Plane dragPlane = new Plane(planeNormal, targetToMove.position);

        if (dragPlane.Raycast(ray, out float distance))
        {
            point = ray.GetPoint(distance);
            return true;
        }

        return false;
    }
}
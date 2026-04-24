using UnityEngine;

public class AxisDragHandle : MonoBehaviour
{
    public enum DragAxis
    {
        X,
        Y,
        Z
    }

    [SerializeField] private DragAxis axis;
    [SerializeField] private Transform targetToMove;
    [SerializeField] private float dragSensitivity = 0.01f;

    private bool isDragging;
    private Vector3 axisDirection;
    private Camera mainCamera;
    private Vector3 lastMousePosition;

    private void Start()
    {
        mainCamera = Camera.main;

        axisDirection = axis switch
        {
            DragAxis.X => Vector3.right,
            DragAxis.Y => Vector3.up,
            DragAxis.Z => Vector3.forward,
            _ => Vector3.zero
        };
    }

    private void OnMouseDown()
    {
        isDragging = true;
        lastMousePosition = Input.mousePosition;
    }

    private void OnMouseUp()
    {
        isDragging = false;
    }

    private void Update()
    {
        if (!isDragging || targetToMove == null || mainCamera == null)
            return;

        Vector3 mouseDelta = Input.mousePosition - lastMousePosition;

        // Convert axis direction into screen space
        Vector3 screenAxis = mainCamera.WorldToScreenPoint(targetToMove.position + axisDirection)
                           - mainCamera.WorldToScreenPoint(targetToMove.position);

        screenAxis.Normalize();

        // Project mouse movement onto that axis
        float movementAmount = Vector3.Dot(mouseDelta, screenAxis) * dragSensitivity;

        targetToMove.position += axisDirection * movementAmount;

        lastMousePosition = Input.mousePosition;
    }
}
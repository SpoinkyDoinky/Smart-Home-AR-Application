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
    private Vector3 lastMousePosition;

    public void SetTarget(Transform newTarget)
    {
        targetToMove = newTarget;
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
        if (!isDragging || targetToMove == null || Camera.main == null)
            return;

        Vector3 axisDirection = GetAxisDirection();

        Vector3 mouseDelta = Input.mousePosition - lastMousePosition;

        Vector3 screenAxis =
            Camera.main.WorldToScreenPoint(targetToMove.position + axisDirection) -
            Camera.main.WorldToScreenPoint(targetToMove.position);

        if (screenAxis.sqrMagnitude < 0.001f)
            return;

        screenAxis.Normalize();

        float movementAmount = Vector3.Dot(mouseDelta, screenAxis) * dragSensitivity;

        targetToMove.position += axisDirection * movementAmount;

        lastMousePosition = Input.mousePosition;
    }

    private Vector3 GetAxisDirection()
    {
        return axis switch
        {
            DragAxis.X => Vector3.right,
            DragAxis.Y => Vector3.up,
            DragAxis.Z => Vector3.forward,
            _ => Vector3.zero
        };
    }
}
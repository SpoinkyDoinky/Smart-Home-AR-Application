using UnityEngine;

public class PlaceableMarker : MonoBehaviour
{
    private Camera mainCamera;
    private bool isDragging = true;

    private void Start()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        if (!isDragging || mainCamera == null)
            return;

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            transform.position = hit.point + new Vector3(0f, 0.5f, 0f);
        }
    }

    public void SetDragging(bool dragging)
    {
        isDragging = dragging;
    }

    public bool IsDragging()
    {
        return isDragging;
    }
}
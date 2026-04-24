using UnityEngine;

public class PlaceableMarker : MonoBehaviour
{
    private bool isPlacementActive = true;

    public bool IsPlacementActive()
    {
        return isPlacementActive;
    }

    public void ConfirmPlacement()
    {
        isPlacementActive = false;

        AxisDragHandle[] handles = GetComponentsInChildren<AxisDragHandle>();
        foreach (AxisDragHandle handle in handles)
        {
            handle.gameObject.SetActive(false);
        }
    }
}
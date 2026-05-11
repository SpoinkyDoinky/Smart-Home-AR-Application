using UnityEngine;

/// <summary>
/// Represents a temporary marker while the user is choosing where to place a sensor.
/// 
/// The marker starts in an active placement state, meaning it can still be adjusted.
/// Once the user confirms the placement, the marker is locked and its temporary
/// movement handles are hidden.
/// </summary>
public class PlaceableMarker : MonoBehaviour
{
    // True while the marker is still being positioned by the user.
    private bool isPlacementActive = true;

    /// <summary>
    /// Returns whether this marker is still in the temporary placement stage.
    /// </summary>
    public bool IsPlacementActive()
    {
        return isPlacementActive;
    }

    /// <summary>
    /// Confirms the current marker position.
    /// 
    /// After confirmation, the marker is no longer considered actively placeable
    /// and any axis drag handles attached to it are disabled so the user cannot
    /// keep moving it during sensor selection.
    /// </summary>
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
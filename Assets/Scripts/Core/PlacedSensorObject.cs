using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Represents a sensor marker that has been placed into the mixed reality scene.
/// 
/// This object is linked to a saved PlacedSensorBinding, which stores the
/// placement ID, the sensor ID, and the marker's world position.
/// 
/// The marker can be selected with the XR ray to open the sensor details panel.
/// It can also enter move mode, where axis drag handles become visible so the
/// user can adjust its position.
/// </summary>
public class PlacedSensorObject : MonoBehaviour
{
    [Header("Sensor Binding")]
    [SerializeField] private string placementId;
    [SerializeField] private string sensorId;

    [Header("Movement Handles")]
    [SerializeField] private AxisDragHandle[] dragHandles;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private XRSimpleInteractable xrInteractable;
    private Collider rootCollider;

    // Used to restore the marker if the user cancels move mode.
    private Vector3 originalPosition;

    private bool isMoveModeActive;

    public string PlacementId => placementId;
    public string SensorId => sensorId;
    public bool IsMoveModeActive => isMoveModeActive;

    private void Awake()
    {
        xrInteractable = GetComponent<XRSimpleInteractable>();
        rootCollider = GetComponent<Collider>();

        // Automatically find drag handles if they were not assigned manually.
        if (dragHandles == null || dragHandles.Length == 0)
        {
            dragHandles = GetComponentsInChildren<AxisDragHandle>(true);
        }

        // Each drag handle should move this placed sensor object.
        // Handles are hidden by default until move mode is activated.
        foreach (AxisDragHandle handle in dragHandles)
        {
            if (handle == null)
            {
                continue;
            }

            handle.SetTarget(transform);
            handle.SetVisible(false);
        }

        if (xrInteractable != null)
        {
            xrInteractable.selectEntered.AddListener(OnXRSelectEntered);

            if (showDebugLogs)
            {
                Debug.Log($"PlacedSensorObject XR listener added on: {gameObject.name}");
            }
        }
        else
        {
            Debug.LogWarning($"{gameObject.name} has no XR Simple Interactable component.");
        }
    }

    private void OnDestroy()
    {
        // Remove event listener to avoid callbacks on destroyed objects.
        if (xrInteractable != null)
        {
            xrInteractable.selectEntered.RemoveListener(OnXRSelectEntered);
        }
    }

    /// <summary>
    /// Initialises this placed sensor using a saved binding.
    /// 
    /// This links the world-space marker to a sensor ID and restores its saved
    /// position from persistent storage.
    /// </summary>
    public void Initialise(PlacedSensorBinding binding)
    {
        if (binding == null)
        {
            Debug.LogWarning("PlacedSensorObject was initialised with a null binding.");
            return;
        }

        placementId = binding.placementId;
        sensorId = binding.sensorId;

        transform.position = new Vector3(binding.posX, binding.posY, binding.posZ);

        SensorData sensor = GetLinkedSensor();

        if (sensor != null)
        {
            gameObject.name = $"Placed_{sensor.sensorName}";
        }
        else
        {
            gameObject.name = $"Placed_UnlinkedSensor_{sensorId}";
        }

        SetHandlesVisible(false);

        if (showDebugLogs)
        {
            Debug.Log($"Placed sensor initialised. Placement ID: {placementId}, Sensor ID: {sensorId}");
        }
    }

    /// <summary>
    /// Called when the placed sensor is selected using the XR ray.
    /// </summary>
    private void OnXRSelectEntered(SelectEnterEventArgs args)
    {
        // Prevent accidental world interactions while a modal UI panel is open.
        if (WorldInteractionLock.IsWorldInteractionBlocked)
        {
            if (showDebugLogs)
            {
                Debug.Log($"Ignored XR sensor click because modal UI is open: {gameObject.name}");
            }

            return;
        }

        if (showDebugLogs)
        {
            Debug.Log($"XR SELECTED SENSOR: {gameObject.name}");
        }

        TryOpenSensorPanel();
    }

    /// <summary>
    /// Opens the sensor details panel for this marker's linked sensor.
    /// </summary>
    private void TryOpenSensorPanel()
    {
        // When move mode is active, selecting the sensor body should not open
        // the details panel again. Only the movement handles should be used.
        if (isMoveModeActive)
        {
            if (showDebugLogs)
            {
                Debug.Log("Sensor body was selected while move mode is active. Ignoring body selection.");
            }

            return;
        }

        SensorData sensor = GetLinkedSensor();

        if (sensor == null)
        {
            Debug.LogWarning($"Could not open sensor panel. No sensor found with ID: {sensorId}");
            return;
        }

        if (UIManager.Instance == null)
        {
            Debug.LogWarning("Could not open sensor panel because UIManager.Instance was not found.");
            return;
        }

        UIManager.Instance.ShowSensorPanel(sensor, this);
    }

    /// <summary>
    /// Finds the SensorData object linked to this placed marker.
    /// </summary>
    private SensorData GetLinkedSensor()
    {
        if (SensorManager.Instance == null)
        {
            Debug.LogWarning("SensorManager.Instance was not found.");
            return null;
        }

        return SensorManager.Instance.GetSensorById(sensorId);
    }

    /// <summary>
    /// Starts marker movement mode.
    /// 
    /// The current position is stored in case the user cancels, and the axis
    /// handles are shown so the user can move the marker.
    /// </summary>
    public void BeginMoveMode()
    {
        originalPosition = transform.position;
        isMoveModeActive = true;

        SetHandlesVisible(true);

        // Stops the main sensor sphere from blocking ray hits on the movement handles.
        if (rootCollider != null)
        {
            rootCollider.enabled = false;
        }

        if (showDebugLogs)
        {
            Debug.Log($"Move mode started for: {gameObject.name}");
        }
    }

    /// <summary>
    /// Saves the marker's new position and exits move mode.
    /// </summary>
    public void SaveMove()
    {
        if (!isMoveModeActive)
        {
            return;
        }

        isMoveModeActive = false;
        SetHandlesVisible(false);

        if (rootCollider != null)
        {
            rootCollider.enabled = true;
        }

        SavePositionToBindingManager();

        if (showDebugLogs)
        {
            Debug.Log($"Move saved for: {gameObject.name}");
        }
    }

    /// <summary>
    /// Cancels marker movement and restores the marker to its original position.
    /// </summary>
    public void CancelMove()
    {
        if (!isMoveModeActive)
        {
            return;
        }

        transform.position = originalPosition;

        isMoveModeActive = false;
        SetHandlesVisible(false);

        if (rootCollider != null)
        {
            rootCollider.enabled = true;
        }

        if (showDebugLogs)
        {
            Debug.Log($"Move cancelled for: {gameObject.name}");
        }
    }

    /// <summary>
    /// Deletes this placed marker and removes its saved binding.
    /// </summary>
    public void DeleteMarker()
    {
        RemoveBindingFromBindingManager();

        if (showDebugLogs)
        {
            Debug.Log($"Deleted placed marker: {gameObject.name}");
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// Shows or hides all axis movement handles attached to this marker.
    /// </summary>
    private void SetHandlesVisible(bool visible)
    {
        if (dragHandles == null || dragHandles.Length == 0)
        {
            dragHandles = GetComponentsInChildren<AxisDragHandle>(true);
        }

        foreach (AxisDragHandle handle in dragHandles)
        {
            if (handle != null)
            {
                handle.SetVisible(visible);
            }
        }
    }

    /// <summary>
    /// Saves the marker's current world position back to the binding manager.
    /// 
    /// The method first tries known manager methods. If those are not available,
    /// it falls back to locating the stored binding directly and updating its
    /// position values.
    /// </summary>
    private void SavePositionToBindingManager()
    {
        if (PlacedSensorBindingManager.Instance == null)
        {
            Debug.LogWarning("Could not save marker position because PlacedSensorBindingManager.Instance was not found.");
            return;
        }

        object manager = PlacedSensorBindingManager.Instance;

        // These method names are tried for compatibility with different versions
        // of the binding manager used during development.
        if (TryCallManagerMethod(manager, "UpdateBindingPosition", placementId, transform.position) ||
            TryCallManagerMethod(manager, "UpdateBindingWorldPosition", placementId, transform.position) ||
            TryCallManagerMethod(manager, "UpdatePlacedSensorPosition", placementId, transform.position))
        {
            TryCallManagerMethod(manager, "SaveBindings");
            return;
        }

        // Fallback path: directly find the binding and update its stored position.
        PlacedSensorBinding binding = FindBinding(manager, placementId);

        if (binding == null)
        {
            Debug.LogWarning($"Could not find binding to update for placement ID: {placementId}");
            return;
        }

        binding.posX = transform.position.x;
        binding.posY = transform.position.y;
        binding.posZ = transform.position.z;

        TryCallManagerMethod(manager, "SaveBindings");
    }

    /// <summary>
    /// Removes this marker's binding from the binding manager.
    /// 
    /// Similar to position saving, this uses known manager methods first and then
    /// falls back to direct list access if needed.
    /// </summary>
    private void RemoveBindingFromBindingManager()
    {
        if (PlacedSensorBindingManager.Instance == null)
        {
            Debug.LogWarning("Could not remove marker binding because PlacedSensorBindingManager.Instance was not found.");
            return;
        }

        object manager = PlacedSensorBindingManager.Instance;

        // Try common deletion method names first.
        if (TryCallManagerMethod(manager, "RemoveBinding", placementId) ||
            TryCallManagerMethod(manager, "DeleteBinding", placementId) ||
            TryCallManagerMethod(manager, "RemovePlacedSensor", placementId) ||
            TryCallManagerMethod(manager, "DeletePlacedSensor", placementId))
        {
            TryCallManagerMethod(manager, "SaveBindings");
            return;
        }

        // Fallback path: directly remove the binding from the manager's list.
        IList bindingList = FindBindingList(manager);

        if (bindingList == null)
        {
            Debug.LogWarning("Could not find binding list on PlacedSensorBindingManager.");
            return;
        }

        for (int i = bindingList.Count - 1; i >= 0; i--)
        {
            if (bindingList[i] is PlacedSensorBinding binding &&
                binding.placementId == placementId)
            {
                bindingList.RemoveAt(i);
                TryCallManagerMethod(manager, "SaveBindings");
                return;
            }
        }

        Debug.LogWarning($"Could not remove binding for placement ID: {placementId}");
    }

    /// <summary>
    /// Attempts to call a method on the binding manager using reflection.
    /// 
    /// This keeps the placed sensor object tolerant of small naming differences
    /// in the binding manager methods.
    /// </summary>
    private bool TryCallManagerMethod(object target, string methodName, params object[] parameters)
    {
        if (target == null)
        {
            return false;
        }

        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        if (method == null)
        {
            return false;
        }

        try
        {
            method.Invoke(target, parameters);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Tried to call {methodName}, but it failed: {exception.Message}");
            return false;
        }
    }

    /// <summary>
    /// Finds a saved binding with the matching placement ID.
    /// </summary>
    private PlacedSensorBinding FindBinding(object manager, string targetPlacementId)
    {
        IList bindingList = FindBindingList(manager);

        if (bindingList == null)
        {
            return null;
        }

        foreach (object item in bindingList)
        {
            if (item is PlacedSensorBinding binding &&
                binding.placementId == targetPlacementId)
            {
                return binding;
            }
        }

        return null;
    }

    /// <summary>
    /// Attempts to find the binding list inside the binding manager.
    /// 
    /// This supports both a private field named "bindings" and a public/private
    /// property named "Bindings".
    /// </summary>
    private IList FindBindingList(object manager)
    {
        if (manager == null)
        {
            return null;
        }

        Type managerType = manager.GetType();

        FieldInfo bindingsField = managerType.GetField(
            "bindings",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        if (bindingsField != null && bindingsField.GetValue(manager) is IList fieldList)
        {
            return fieldList;
        }

        PropertyInfo bindingsProperty = managerType.GetProperty(
            "Bindings",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        if (bindingsProperty != null && bindingsProperty.GetValue(manager) is IList propertyList)
        {
            return propertyList;
        }

        return null;
    }
}
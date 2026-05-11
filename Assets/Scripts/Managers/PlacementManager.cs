using System;
using UnityEngine;

/// <summary>
/// Handles the temporary sensor placement workflow.
/// 
/// This manager is responsible for:
/// - creating a temporary marker in front of the user
/// - confirming the marker position
/// - opening the sensor selection UI
/// - converting the temporary marker into a saved placed sensor binding
/// 
/// The actual saved placed sensor object is spawned by PlacedSensorBindingManager.
/// </summary>
public class PlacementManager : MonoBehaviour
{
    public static PlacementManager Instance { get; private set; }

    [Header("Marker Prefab")]
    [SerializeField] private GameObject placeableMarkerPrefab;

    [Header("Placement Settings")]

    // Distance in metres from the user's camera where the temporary marker appears.
    [SerializeField] private float spawnDistanceFromUser = 2f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // The temporary marker currently being placed.
    private GameObject currentMarkerObject;
    private PlaceableMarker currentMarker;

    // Tracks whether the temporary marker position has already been confirmed.
    private bool currentMarkerHasBeenConfirmed;

    /// <summary>
    /// Returns true if there is currently a temporary marker waiting to be finalised.
    /// </summary>
    public bool HasCurrentMarker => currentMarkerObject != null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    /// <summary>
    /// Creates a temporary marker in front of the user's current view.
    /// 
    /// Only one marker can be pending at a time. The marker is not permanently
    /// saved until the user selects a sensor and confirms the binding.
    /// </summary>
    public void CreateMarker()
    {
        if (currentMarkerObject != null)
        {
            if (showDebugLogs)
            {
                Debug.Log("Cannot create a new marker because one is already pending.");
            }

            return;
        }

        if (placeableMarkerPrefab == null)
        {
            Debug.LogWarning("Cannot create marker because Placeable Marker Prefab is not assigned.");
            return;
        }

        if (Camera.main == null)
        {
            Debug.LogWarning("Cannot create marker because Camera.main was not found.");
            return;
        }

        Vector3 spawnPosition =
            Camera.main.transform.position +
            Camera.main.transform.forward * spawnDistanceFromUser;

        currentMarkerObject = Instantiate(
            placeableMarkerPrefab,
            spawnPosition,
            Quaternion.identity
        );

        currentMarker = currentMarkerObject.GetComponent<PlaceableMarker>();
        currentMarkerHasBeenConfirmed = false;

        if (showDebugLogs)
        {
            Debug.Log($"Created temporary marker at: {spawnPosition}");
        }
    }

    /// <summary>
    /// Confirms the temporary marker position and opens the sensor selection panel.
    /// 
    /// This does not create the final placed sensor yet. It only locks the
    /// temporary marker position and asks the user which sensor should be linked.
    /// </summary>
    public void ConfirmPlacement()
    {
        if (currentMarkerObject == null || currentMarker == null)
        {
            if (showDebugLogs)
            {
                Debug.LogWarning("Cannot confirm placement because there is no current marker.");
            }

            return;
        }

        currentMarker.ConfirmPlacement();
        currentMarkerHasBeenConfirmed = true;

        if (UIManager.Instance == null)
        {
            Debug.LogWarning("Cannot open sensor selection because UIManager.Instance was not found.");
            return;
        }

        // Tell the UI which temporary marker is being assigned to a sensor.
        UIManager.Instance.SetPendingMarker(currentMarker.transform);
        UIManager.Instance.ShowSensorSelectionPanel(currentMarker.transform);

        if (showDebugLogs)
        {
            Debug.Log("Confirmed marker placement and opened sensor selection panel.");
        }
    }

    /// <summary>
    /// Converts the current temporary marker into a saved placed sensor.
    /// 
    /// This creates a PlacedSensorBinding using the selected sensor ID and the
    /// marker's final world position. The binding manager then saves and spawns
    /// the real placed sensor object.
    /// </summary>
    public bool FinaliseCurrentPlacementWithSensor(SensorData selectedSensor)
    {
        if (selectedSensor == null)
        {
            Debug.LogWarning("Cannot finalise placement because selected sensor is null.");
            return false;
        }

        if (currentMarkerObject == null || currentMarker == null)
        {
            Debug.LogWarning("Cannot finalise placement because there is no current marker.");
            return false;
        }

        if (PlacedSensorBindingManager.Instance == null)
        {
            Debug.LogWarning("Cannot finalise placement because PlacedSensorBindingManager.Instance was not found.");
            return false;
        }

        // Safety check: if the marker was not confirmed earlier, confirm it now
        // before creating the saved binding.
        if (!currentMarkerHasBeenConfirmed)
        {
            currentMarker.ConfirmPlacement();
            currentMarkerHasBeenConfirmed = true;
        }

        Vector3 finalPosition = currentMarker.transform.position;

        PlacedSensorBinding binding = new PlacedSensorBinding
        {
            placementId = Guid.NewGuid().ToString(),
            sensorId = selectedSensor.sensorId,
            posX = finalPosition.x,
            posY = finalPosition.y,
            posZ = finalPosition.z
        };

        PlacedSensorBindingManager.Instance.AddBinding(binding);

        if (showDebugLogs)
        {
            Debug.Log($"Finalised marker placement for sensor: {selectedSensor.sensorName}");
        }

        // Remove the temporary marker now that the real placed sensor has been spawned.
        ClearCurrentMarker();

        return true;
    }

    /// <summary>
    /// Clears the current temporary marker and resets placement state.
    /// 
    /// This is called after a placement is finalised, or could be used to cancel
    /// an unfinished placement if needed.
    /// </summary>
    public void ClearCurrentMarker()
    {
        if (currentMarkerObject != null)
        {
            Destroy(currentMarkerObject);
        }

        currentMarkerObject = null;
        currentMarker = null;
        currentMarkerHasBeenConfirmed = false;

        if (showDebugLogs)
        {
            Debug.Log("Cleared current temporary marker.");
        }
    }
}
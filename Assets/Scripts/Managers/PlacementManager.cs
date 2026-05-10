using System;
using UnityEngine;

public class PlacementManager : MonoBehaviour
{
    public static PlacementManager Instance { get; private set; }

    [Header("Marker Prefab")]
    [SerializeField] private GameObject placeableMarkerPrefab;

    [Header("Placement Settings")]
    [SerializeField] private float spawnDistanceFromUser = 2f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private GameObject currentMarkerObject;
    private PlaceableMarker currentMarker;
    private bool currentMarkerHasBeenConfirmed;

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

        UIManager.Instance.SetPendingMarker(currentMarker.transform);
        UIManager.Instance.ShowSensorSelectionPanel(currentMarker.transform);

        if (showDebugLogs)
        {
            Debug.Log("Confirmed marker placement and opened sensor selection panel.");
        }
    }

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

        ClearCurrentMarker();

        return true;
    }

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
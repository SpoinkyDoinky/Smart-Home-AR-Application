using UnityEngine;

public class PlacedSensorObject : MonoBehaviour
{
    [Header("Binding Data")]
    [SerializeField] private string placementId;
    [SerializeField] private string sensorId;

    private AxisDragHandle[] dragHandles;
    private Vector3 originalPosition;
    private bool isMoveModeActive;

    public string PlacementId => placementId;
    public string SensorId => sensorId;
    public bool IsMoveModeActive => isMoveModeActive;

    private void Awake()
    {
        dragHandles = GetComponentsInChildren<AxisDragHandle>(true);

        foreach (AxisDragHandle handle in dragHandles)
        {
            handle.SetTarget(transform);
        }

        SetHandlesVisible(false);
    }

    public void Initialise(PlacedSensorBinding binding)
    {
        placementId = binding.placementId;
        sensorId = binding.sensorId;

        SensorData sensor = SensorManager.Instance.GetSensorById(sensorId);

        if (sensor != null)
        {
            gameObject.name = $"Placed_{sensor.sensorName}";
        }
        else
        {
            gameObject.name = $"Placed_UnlinkedSensor_{sensorId}";
        }
    }

    private void OnMouseDown()
    {
        SelectMarker();
    }

    public void SelectMarker()
    {
        if (isMoveModeActive)
        {
            Debug.Log("Marker is currently in move mode, ignoring normal click.");
            return;
        }

        if (SensorManager.Instance == null)
        {
            Debug.LogError("SensorManager instance not found.");
            return;
        }

        SensorData sensor = SensorManager.Instance.GetSensorById(sensorId);

        if (sensor == null)
        {
            Debug.LogWarning($"No sensor found for placed binding. Sensor ID: {sensorId}");
            return;
        }

        if (UIManager.Instance == null)
        {
            Debug.LogError("UIManager instance not found.");
            return;
        }

        Debug.Log($"Opening sensor panel for: {sensor.sensorName}");
        UIManager.Instance.ShowSensorPanel(sensor, this);
    }

    public void BeginMoveMode()
    {
        Debug.Log($"Move mode started for: {gameObject.name}");

        originalPosition = transform.position;
        isMoveModeActive = true;

        SetHandlesVisible(true);
    }

    public void SaveMove()
    {
        Debug.Log($"Move saved for: {gameObject.name}");

        ExitMoveMode();

        if (PlacedSensorBindingManager.Instance != null)
        {
            PlacedSensorBindingManager.Instance.UpdateBindingPosition(placementId, transform.position);
        }
        else
        {
            Debug.LogError("PlacedSensorBindingManager instance not found.");
        }
    }

    public void CancelMove()
    {
        Debug.Log($"Move cancelled for: {gameObject.name}");

        transform.position = originalPosition;

        ExitMoveMode();
    }

    public void DeleteMarker()
    {
        if (PlacedSensorBindingManager.Instance != null)
        {
            PlacedSensorBindingManager.Instance.RemoveBinding(placementId);
        }
        else
        {
            Debug.LogError("PlacedSensorBindingManager instance not found.");
        }

        Destroy(gameObject);
    }

    private void ExitMoveMode()
    {
        isMoveModeActive = false;
        SetHandlesVisible(false);
    }

    private void SetHandlesVisible(bool visible)
    {
        if (dragHandles == null)
            return;

        foreach (AxisDragHandle handle in dragHandles)
        {
            if (handle != null)
            {
                handle.gameObject.SetActive(visible);
            }
        }
    }
}
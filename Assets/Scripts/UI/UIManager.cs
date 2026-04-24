using TMPro;
using UnityEngine;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [SerializeField] private GameObject sensorPanel;
    [SerializeField] private TextMeshProUGUI sensorTitleText;
    [SerializeField] private TextMeshProUGUI sensorValueText;
    [SerializeField] private TextMeshProUGUI sensorTypeText;
    [SerializeField] private TextMeshProUGUI sensorLocationText;

    [SerializeField] private GameObject sensorSelectionPanel;
    [SerializeField] private TMP_Dropdown sensorDropdown;
    [SerializeField] private TMP_InputField sensorSearchInput;

    private string currentlyDisplayedSensorId;
    private List<SensorData> filteredSensors = new List<SensorData>();

    private Vector3 pendingPlacementPosition;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        HideSensorPanel();
        HideSensorSelectionPanel();
    }

    public void ShowSensorPanel(SensorData sensor)
    {
        currentlyDisplayedSensorId = sensor.id;

        sensorPanel.SetActive(true);
        sensorTitleText.text = sensor.sensorName;
        sensorValueText.text = $"Value: {sensor.currentValue} {sensor.unit}";
        sensorTypeText.text = $"Type: {sensor.sensorType}";
        sensorLocationText.text = $"Location: {sensor.locationName}";
    }

    private void RebuildSensorDropdown()
    {
        sensorDropdown.ClearOptions();

        List<string> options = new List<string>();

        foreach (SensorData sensor in filteredSensors)
        {
            options.Add(sensor.sensorName);
        }

        sensorDropdown.AddOptions(options);
    }

    public void HideSensorPanel()
    {
        sensorPanel.SetActive(false);
    }

    public void ShowSensorSelectionPanel(Vector3 placementPosition)
    {
        pendingPlacementPosition = placementPosition;
        sensorSelectionPanel.SetActive(true);

        sensorSearchInput.text = "";

        filteredSensors = new List<SensorData>(SensorManager.Instance.Sensors);

        RebuildSensorDropdown();
    }

    public void HideSensorSelectionPanel()
    {
        sensorSelectionPanel.SetActive(false);
    }

    public void FilterSensorDropdown(string searchText)
    {
        searchText = searchText.ToLower().Trim();

        filteredSensors.Clear();

        foreach (SensorData sensor in SensorManager.Instance.Sensors)
        {
            bool matchesName = sensor.sensorName.ToLower().Contains(searchText);
            bool matchesType = sensor.sensorType.ToLower().Contains(searchText);
            bool matchesLocation = sensor.locationName.ToLower().Contains(searchText);

            if (matchesName || matchesType || matchesLocation)
            {
                filteredSensors.Add(sensor);
            }
        }

        RebuildSensorDropdown();
    }

    public void BindSelectedSensorToPendingPlacement()
    {
        int selectedIndex = sensorDropdown.value;
        SensorData selectedSensor = filteredSensors[selectedIndex];

        PlacedSensorBinding binding = new PlacedSensorBinding
        {
            placementId = System.Guid.NewGuid().ToString(),
            sensorId = selectedSensor.id,
            customLabel = selectedSensor.sensorName,
            usesAnchor = false,
            anchorId = "",
            posX = pendingPlacementPosition.x,
            posY = pendingPlacementPosition.y,
            posZ = pendingPlacementPosition.z
        };

        PlacedSensorBindingManager.Instance.AddBinding(binding);

        HideSensorSelectionPanel();
        PlacementManager.Instance.ClearCurrentMarker();

        Debug.Log($"Bound marker to sensor: {selectedSensor.sensorName}");
    }

    private void OnEnable()
    {
        if (SensorManager.Instance != null)
        {
            SensorManager.Instance.OnSensorUpdated += HandleSensorUpdated;
        }
    }

    private void OnDisable()
    {
        if (SensorManager.Instance != null)
        {
            SensorManager.Instance.OnSensorUpdated -= HandleSensorUpdated;
        }
    }

    private void HandleSensorUpdated(SensorData updatedSensor)
    {
        if (updatedSensor.id == currentlyDisplayedSensorId && sensorPanel.activeSelf)
        {
            ShowSensorPanel(updatedSensor);
        }
    }

}
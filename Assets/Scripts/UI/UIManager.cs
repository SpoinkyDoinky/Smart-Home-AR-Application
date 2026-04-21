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
        sensorPanel.SetActive(true);
        sensorTitleText.text = sensor.sensorName;
        sensorValueText.text = $"Value: {sensor.currentValue} {sensor.unit}";
        sensorTypeText.text = $"Type: {sensor.sensorType}";
        sensorLocationText.text = $"Location: {sensor.locationName}";
    }

    public void HideSensorPanel()
    {
        sensorPanel.SetActive(false);
    }

    public void ShowSensorSelectionPanel(Vector3 placementPosition)
    {
        pendingPlacementPosition = placementPosition;
        sensorSelectionPanel.SetActive(true);

        sensorDropdown.ClearOptions();

        List<string> options = new List<string>();
        foreach (SensorData sensor in SensorManager.Instance.Sensors)
        {
            options.Add(sensor.sensorName);
        }

        sensorDropdown.AddOptions(options);
    }

    public void HideSensorSelectionPanel()
    {
        sensorSelectionPanel.SetActive(false);
    }

    public void BindSelectedSensorToPendingPlacement()
    {
        int selectedIndex = sensorDropdown.value;
        SensorData selectedSensor = SensorManager.Instance.Sensors[selectedIndex];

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
}
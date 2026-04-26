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

    [SerializeField] private GameObject placementControls;

    [SerializeField] private TextMeshProUGUI selectedSensorNameText;
    [SerializeField] private TextMeshProUGUI selectedSensorDetailsText;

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
        if (sensorDropdown == null)
        {
            Debug.LogError("Sensor dropdown is not assigned.");
            return;
        }

        sensorDropdown.ClearOptions();

        List<TMP_Dropdown.OptionData> options = new List<TMP_Dropdown.OptionData>();

        foreach (SensorData sensor in filteredSensors)
        {
            Debug.Log($"Adding dropdown option: {sensor.sensorName}");
            options.Add(new TMP_Dropdown.OptionData(sensor.sensorName));
        }

        sensorDropdown.options = options;

        if (options.Count > 0)
        {
            sensorDropdown.value = 0;
            sensorDropdown.captionText.text = options[0].text;
            sensorDropdown.interactable = true;
        }
        else
        {
            sensorDropdown.options.Add(new TMP_Dropdown.OptionData("No sensors found"));
            sensorDropdown.value = 0;
            sensorDropdown.captionText.text = "No sensors found";
            sensorDropdown.interactable = false;
        }

        sensorDropdown.RefreshShownValue();

        UpdateSelectedSensorPreview();
    }

    public void UpdateSelectedSensorPreview()
    {
        if (filteredSensors == null || filteredSensors.Count == 0)
        {
            selectedSensorNameText.text = "No sensor selected";
            selectedSensorDetailsText.text = "";
            return;
        }

        int selectedIndex = sensorDropdown.value;

        if (selectedIndex < 0 || selectedIndex >= filteredSensors.Count)
        {
            return;
        }

        SensorData selectedSensor = filteredSensors[selectedIndex];

        selectedSensorNameText.text = selectedSensor.sensorName;
        selectedSensorDetailsText.text =
            $"Type: {selectedSensor.sensorType}\n" +
            $"Value: {selectedSensor.currentValue} {selectedSensor.unit}\n" +
            $"Location: {selectedSensor.locationName}";
    }

    public void HideSensorPanel()
    {
        sensorPanel.SetActive(false);
        placementControls.SetActive(true);
    }

    public void ShowSensorSelectionPanel(Vector3 placementPosition)
    {
        pendingPlacementPosition = placementPosition;

        sensorSelectionPanel.SetActive(true);

        if (placementControls != null)
        {
            placementControls.SetActive(false);
        }

        filteredSensors = new List<SensorData>(SensorManager.Instance.Sensors);

        Debug.Log($"Building dropdown with {filteredSensors.Count} sensors.");

        RebuildSensorDropdown();

        if (sensorSearchInput != null)
        {
            sensorSearchInput.text = "";
        }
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
        if (filteredSensors == null || filteredSensors.Count == 0)
        {
            Debug.LogWarning("No sensor selected because the filtered sensor list is empty.");
            return;
        }

        int selectedIndex = sensorDropdown.value;

        if (selectedIndex < 0 || selectedIndex >= filteredSensors.Count)
        {
            Debug.LogWarning($"Invalid sensor dropdown index: {selectedIndex}. Filtered sensor count: {filteredSensors.Count}");
            return;
        }

        SensorData selectedSensor = filteredSensors[selectedIndex];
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
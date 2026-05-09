using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("World UI Positioning")]
    [SerializeField] private WorldUIPositioner worldUIPositioner;

    [Header("Sensor Info Panel")]
    [SerializeField] private GameObject sensorPanel;
    [SerializeField] private TextMeshProUGUI sensorTitleText;
    [SerializeField] private TextMeshProUGUI sensorValueText;
    [SerializeField] private TextMeshProUGUI sensorTypeText;
    [SerializeField] private TextMeshProUGUI sensorLocationText;

    [Header("Sensor Selection Panel")]
    [SerializeField] private GameObject sensorSelectionPanel;
    [SerializeField] private TMP_InputField sensorSearchInput;
    [SerializeField] private Transform sensorListContent;
    [SerializeField] private SensorListItemUI sensorListItemPrefab;
    [SerializeField] private TextMeshProUGUI selectedSensorNameText;
    [SerializeField] private TextMeshProUGUI selectedSensorDetailsText;

    [Header("Placement Controls")]
    [SerializeField] private GameObject placementControls;

    [Header("Marker Management Buttons")]
    [SerializeField] private GameObject moveMarkerButton;
    [SerializeField] private GameObject saveMoveButton;
    [SerializeField] private GameObject cancelMoveButton;
    [SerializeField] private GameObject deleteMarkerButton;
    [SerializeField] private GameObject closeButton;

    private Vector3 pendingPlacementPosition;

    private readonly List<SensorData> filteredSensors = new List<SensorData>();
    private readonly List<SensorListItemUI> activeSensorItems = new List<SensorListItemUI>();

    private SensorData selectedSensorForPlacement;

    private string currentlyDisplayedSensorId;
    private PlacedSensorObject currentPlacedSensorObject;

    private bool subscribedToSensorEvents;

    private bool IsSensorPanelOpen =>
        sensorPanel != null && sensorPanel.activeSelf;

    private bool IsSensorSelectionPanelOpen =>
        sensorSelectionPanel != null && sensorSelectionPanel.activeSelf;

    private bool IsLargePanelOpen =>
        IsSensorPanelOpen || IsSensorSelectionPanelOpen;

    private bool ArePlacementControlsVisible =>
        placementControls != null && placementControls.activeSelf;

    private bool ShouldWorldUIFollowUser =>
        ArePlacementControlsVisible || IsLargePanelOpen;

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

    private void Start()
    {
        SubscribeToSensorEvents();
        RecenterWorldUI();
    }

    private void Update()
    {
        // Quest-ready behaviour:
        // - placement controls stay accessible in front of the user
        // - larger panels recenter when opened, then smoothly follow while visible
        if (worldUIPositioner != null && ShouldWorldUIFollowUser)
        {
            worldUIPositioner.SmoothFollowInFrontOfUser(Time.deltaTime);
        }
    }

    private void OnDisable()
    {
        UnsubscribeFromSensorEvents();
    }

    private void SubscribeToSensorEvents()
    {
        if (subscribedToSensorEvents)
            return;

        if (SensorManager.Instance == null)
            return;

        SensorManager.Instance.OnSensorUpdated += HandleSensorUpdated;
        subscribedToSensorEvents = true;
    }

    private void UnsubscribeFromSensorEvents()
    {
        if (!subscribedToSensorEvents)
            return;

        if (SensorManager.Instance != null)
        {
            SensorManager.Instance.OnSensorUpdated -= HandleSensorUpdated;
        }

        subscribedToSensorEvents = false;
    }

    private void RecenterWorldUI()
    {
        if (worldUIPositioner != null)
        {
            worldUIPositioner.RecenterInFrontOfUser();
        }
    }

    private void SetPlacementControlsVisible(bool visible)
    {
        if (placementControls != null)
        {
            placementControls.SetActive(visible);
        }
    }

    // ------------------------------------------------------------
    // SENSOR INFO PANEL
    // ------------------------------------------------------------

    public void ShowSensorPanel(SensorData sensor)
    {
        ShowSensorPanel(sensor, null);
    }

    public void ShowSensorPanel(SensorData sensor, PlacedSensorObject placedSensorObject)
    {
        if (sensor == null)
        {
            Debug.LogWarning("Tried to show sensor panel, but sensor was null.");
            return;
        }

        RecenterWorldUI();

        currentlyDisplayedSensorId = sensor.id;
        currentPlacedSensorObject = placedSensorObject;

        if (sensorSelectionPanel != null)
        {
            sensorSelectionPanel.SetActive(false);
        }

        if (sensorPanel != null)
        {
            sensorPanel.SetActive(true);
        }

        SetPlacementControlsVisible(false);

        UpdateSensorPanelText(sensor);
        SetSensorPanelNormalMode();
    }

    public void HideSensorPanel()
    {
        if (currentPlacedSensorObject != null && currentPlacedSensorObject.IsMoveModeActive)
        {
            currentPlacedSensorObject.CancelMove();
        }

        if (sensorPanel != null)
        {
            sensorPanel.SetActive(false);
        }

        currentlyDisplayedSensorId = null;
        currentPlacedSensorObject = null;

        SetSensorPanelNormalMode();

        if (!IsSensorSelectionPanelOpen)
        {
            SetPlacementControlsVisible(true);
        }
    }

    private void UpdateSensorPanelText(SensorData sensor)
    {
        if (sensorTitleText != null)
        {
            sensorTitleText.text = sensor.sensorName;
        }

        if (sensorValueText != null)
        {
            sensorValueText.text = $"Value: {sensor.currentValue} {sensor.unit}";
        }

        if (sensorTypeText != null)
        {
            sensorTypeText.text = $"Type: {sensor.sensorType}";
        }

        if (sensorLocationText != null)
        {
            sensorLocationText.text = $"Location: {sensor.locationName}";
        }
    }

    private void HandleSensorUpdated(SensorData updatedSensor)
    {
        if (updatedSensor == null)
            return;

        if (IsSensorPanelOpen && updatedSensor.id == currentlyDisplayedSensorId)
        {
            UpdateSensorPanelText(updatedSensor);
        }

        if (IsSensorSelectionPanelOpen)
        {
            RefreshVisibleSensorListText();

            if (selectedSensorForPlacement != null &&
                selectedSensorForPlacement.id == updatedSensor.id)
            {
                selectedSensorForPlacement = updatedSensor;
                UpdateSelectedSensorPreview(updatedSensor);
            }
        }
    }

    // ------------------------------------------------------------
    // SENSOR SELECTION PANEL
    // ------------------------------------------------------------

    public void ShowSensorSelectionPanel(Vector3 placementPosition)
    {
        RecenterWorldUI();

        pendingPlacementPosition = placementPosition;

        if (sensorPanel != null)
        {
            sensorPanel.SetActive(false);
        }

        if (sensorSelectionPanel != null)
        {
            sensorSelectionPanel.SetActive(true);
        }

        SetPlacementControlsVisible(false);

        if (sensorSearchInput != null)
        {
            sensorSearchInput.SetTextWithoutNotify("");
        }

        BuildFilteredSensorList("");
    }

    public void HideSensorSelectionPanel()
    {
        if (sensorSelectionPanel != null)
        {
            sensorSelectionPanel.SetActive(false);
        }

        selectedSensorForPlacement = null;
        ClearSensorListItems();

        if (!IsSensorPanelOpen)
        {
            SetPlacementControlsVisible(true);
        }
    }

    public void FilterSensorList(string searchText)
    {
        BuildFilteredSensorList(searchText);
    }

    private void BuildFilteredSensorList(string searchText)
    {
        if (SensorManager.Instance == null)
        {
            Debug.LogError("SensorManager instance not found.");
            filteredSensors.Clear();
            RebuildSensorList();
            return;
        }

        searchText = searchText.ToLower().Trim();

        filteredSensors.Clear();

        foreach (SensorData sensor in SensorManager.Instance.Sensors)
        {
            bool matchesName = !string.IsNullOrEmpty(sensor.sensorName) &&
                               sensor.sensorName.ToLower().Contains(searchText);

            bool matchesType = !string.IsNullOrEmpty(sensor.sensorType) &&
                               sensor.sensorType.ToLower().Contains(searchText);

            bool matchesLocation = !string.IsNullOrEmpty(sensor.locationName) &&
                                   sensor.locationName.ToLower().Contains(searchText);

            if (string.IsNullOrEmpty(searchText) || matchesName || matchesType || matchesLocation)
            {
                filteredSensors.Add(sensor);
            }
        }

        RebuildSensorList();
    }

    private void RebuildSensorList()
    {
        ClearSensorListItems();

        if (sensorListContent == null)
        {
            Debug.LogError("Sensor list content is not assigned.");
            return;
        }

        if (sensorListItemPrefab == null)
        {
            Debug.LogError("Sensor list item prefab is not assigned.");
            return;
        }

        foreach (SensorData sensor in filteredSensors)
        {
            SensorListItemUI item = Instantiate(sensorListItemPrefab, sensorListContent);
            item.Initialise(sensor, SelectSensorForPlacement);
            activeSensorItems.Add(item);
        }

        if (filteredSensors.Count > 0)
        {
            SelectSensorForPlacement(filteredSensors[0]);
        }
        else
        {
            selectedSensorForPlacement = null;
            UpdateSelectedSensorPreview(null);
        }
    }

    private void ClearSensorListItems()
    {
        activeSensorItems.Clear();

        if (sensorListContent == null)
            return;

        for (int i = sensorListContent.childCount - 1; i >= 0; i--)
        {
            Destroy(sensorListContent.GetChild(i).gameObject);
        }
    }

    private void SelectSensorForPlacement(SensorData sensor)
    {
        if (sensor == null)
            return;

        selectedSensorForPlacement = sensor;

        foreach (SensorListItemUI item in activeSensorItems)
        {
            item.SetSelected(item.SensorId == sensor.id);
        }

        UpdateSelectedSensorPreview(sensor);
    }

    private void UpdateSelectedSensorPreview(SensorData sensor)
    {
        if (sensor == null)
        {
            if (selectedSensorNameText != null)
            {
                selectedSensorNameText.text = "No sensor selected";
            }

            if (selectedSensorDetailsText != null)
            {
                selectedSensorDetailsText.text = "Select a sensor from the list above.";
            }

            return;
        }

        if (selectedSensorNameText != null)
        {
            selectedSensorNameText.text = sensor.sensorName;
        }

        if (selectedSensorDetailsText != null)
        {
            selectedSensorDetailsText.text =
                $"Type: {sensor.sensorType}\n" +
                $"Value: {sensor.currentValue} {sensor.unit}\n" +
                $"Location: {sensor.locationName}";
        }
    }

    private void RefreshVisibleSensorListText()
    {
        if (SensorManager.Instance == null)
            return;

        foreach (SensorListItemUI item in activeSensorItems)
        {
            SensorData updatedSensor = SensorManager.Instance.GetSensorById(item.SensorId);

            if (updatedSensor != null)
            {
                item.Initialise(updatedSensor, SelectSensorForPlacement);

                bool isSelected = selectedSensorForPlacement != null &&
                                  selectedSensorForPlacement.id == updatedSensor.id;

                item.SetSelected(isSelected);
            }
        }
    }

    public void BindSelectedSensorToPendingPlacement()
    {
        if (selectedSensorForPlacement == null)
        {
            Debug.LogWarning("No sensor selected for placement.");
            return;
        }

        PlacedSensorBinding binding = new PlacedSensorBinding
        {
            placementId = System.Guid.NewGuid().ToString(),
            sensorId = selectedSensorForPlacement.id,
            customLabel = selectedSensorForPlacement.sensorName,

            usesAnchor = false,
            anchorId = "",

            posX = pendingPlacementPosition.x,
            posY = pendingPlacementPosition.y,
            posZ = pendingPlacementPosition.z
        };

        if (PlacedSensorBindingManager.Instance != null)
        {
            PlacedSensorBindingManager.Instance.AddBinding(binding);
        }
        else
        {
            Debug.LogError("PlacedSensorBindingManager instance not found.");
            return;
        }

        string selectedSensorName = selectedSensorForPlacement.sensorName;

        HideSensorSelectionPanel();

        if (PlacementManager.Instance != null)
        {
            PlacementManager.Instance.ClearCurrentMarker();
        }

        Debug.Log($"Bound marker to sensor: {selectedSensorName}");
    }

    // ------------------------------------------------------------
    // MARKER MANAGEMENT
    // ------------------------------------------------------------

    public void BeginMoveSelectedMarker()
    {
        if (currentPlacedSensorObject == null)
        {
            Debug.LogWarning("No placed marker selected to move.");
            return;
        }

        currentPlacedSensorObject.BeginMoveMode();
        SetSensorPanelMoveMode();
    }

    public void SaveMovedMarker()
    {
        if (currentPlacedSensorObject == null)
        {
            Debug.LogWarning("No placed marker selected to save.");
            return;
        }

        currentPlacedSensorObject.SaveMove();
        HideSensorPanel();
    }

    public void CancelMovedMarker()
    {
        if (currentPlacedSensorObject == null)
        {
            Debug.LogWarning("No placed marker selected to cancel.");
            return;
        }

        currentPlacedSensorObject.CancelMove();
        HideSensorPanel();
    }

    public void DeleteSelectedMarker()
    {
        if (currentPlacedSensorObject == null)
        {
            Debug.LogWarning("No placed marker selected to delete.");
            return;
        }

        currentPlacedSensorObject.DeleteMarker();
        HideSensorPanel();
    }

    private void SetSensorPanelNormalMode()
    {
        bool markerSelected = currentPlacedSensorObject != null;

        if (moveMarkerButton != null)
        {
            moveMarkerButton.SetActive(markerSelected);
        }

        if (deleteMarkerButton != null)
        {
            deleteMarkerButton.SetActive(markerSelected);
        }

        if (saveMoveButton != null)
        {
            saveMoveButton.SetActive(false);
        }

        if (cancelMoveButton != null)
        {
            cancelMoveButton.SetActive(false);
        }

        if (closeButton != null)
        {
            closeButton.SetActive(true);
        }
    }

    private void SetSensorPanelMoveMode()
    {
        if (moveMarkerButton != null)
        {
            moveMarkerButton.SetActive(false);
        }

        if (deleteMarkerButton != null)
        {
            deleteMarkerButton.SetActive(false);
        }

        if (saveMoveButton != null)
        {
            saveMoveButton.SetActive(true);
        }

        if (cancelMoveButton != null)
        {
            cancelMoveButton.SetActive(true);
        }

        if (closeButton != null)
        {
            closeButton.SetActive(false);
        }
    }
}
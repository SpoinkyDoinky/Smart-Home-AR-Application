using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Central controller for the application's user interface.
/// 
/// This script manages the main UI workflow for the mixed reality prototype:
/// - placement controls
/// - sensor selection
/// - sensor details display
/// - move/delete controls
/// - sensor list filtering
/// - binding selected sensors to placed markers
/// - keeping UI panels positioned relative to the user's headset view
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Sensor Details Panel")]
    [SerializeField] private GameObject sensorPanel;
    [SerializeField] private TextMeshProUGUI sensorTitleText;
    [SerializeField] private TextMeshProUGUI sensorValueText;
    [SerializeField] private TextMeshProUGUI sensorTypeText;
    [SerializeField] private TextMeshProUGUI sensorLocationText;

    [Header("Sensor Details Buttons")]
    [SerializeField] private Button moveButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button saveMoveButton;
    [SerializeField] private Button cancelMoveButton;

    [Header("Optional Button Groups")]
    [SerializeField] private GameObject normalButtonsGroup;
    [SerializeField] private GameObject moveButtonsGroup;

    [Header("Sensor Selection Panel")]
    [SerializeField] private GameObject sensorSelectionPanel;
    [SerializeField] private TMP_InputField sensorSearchInput;
    [SerializeField] private Transform sensorListContent;
    [SerializeField] private GameObject sensorListItemPrefab;
    [SerializeField] private TextMeshProUGUI selectedSensorNameText;
    [SerializeField] private TextMeshProUGUI selectedSensorDetailsText;

    [Header("Confirm Sensor Button")]
    [SerializeField] private Button bindSelectedSensorButton;

    // Prevents the confirm sensor button from firing repeatedly if the user
    // presses it more than once in quick succession.
    [SerializeField] private float bindSensorPressCooldown = 0.25f;

    // Adds a short delay before the confirm action executes.
    // This gives the button enough time to show visual pressed feedback.
    [SerializeField] private float bindSensorPressVisualDelay = 0.15f;

    [Header("Placement Controls")]
    [SerializeField] private GameObject placementControls;

    [Header("Panel Positioning")]

    // Usually assigned to the Main Camera inside the XR Origin.
    // This represents the user's headset view.
    [SerializeField] private Transform userViewTransform;

    // If true, active UI panels are repositioned relative to the headset view.
    [SerializeField] private bool panelsFollowUserWhileOpen = true;

    // Distance used for centre-positioned panels such as the sensor selection
    // panel and sensor details panel.
    [SerializeField] private float panelDistanceFromUser = 1.4f;

    // Vertical offset for centre-positioned panels.
    [SerializeField] private float panelHeightOffset = 0f;

    // Keeps panels level with the floor rather than tilting up/down with the
    // user's head pitch.
    [SerializeField] private bool useOnlyHorizontalForward = true;

    [Header("Placement Controls HUD Positioning")]

    // Placement controls use separate positioning values because they should
    // behave more like a bottom-left HUD, rather than a centred modal panel.
    [SerializeField] private float placementControlsDistanceFromUser = 1.4f;
    [SerializeField] private float placementControlsLeftOffset = -0.55f;
    [SerializeField] private float placementControlsDownOffset = -0.32f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // All sensors loaded from SensorManager.
    private readonly List<SensorData> allSensors = new List<SensorData>();

    // Sensors currently matching the search/filter text.
    private readonly List<SensorData> filteredSensors = new List<SensorData>();

    // Sensor currently selected in the sensor selection panel.
    private SensorData selectedSensor;

    // Sensor currently being displayed in the sensor details panel.
    private SensorData currentDisplayedSensor;

    // Placed sensor marker currently selected by the user.
    private PlacedSensorObject selectedPlacedSensor;

    // Temporary marker that is waiting to be bound to a selected sensor.
    private Transform pendingMarkerTransform;
    private GameObject pendingMarkerObject;

    // Position fallback for older placement code that passes a Vector3 instead
    // of a marker transform.
    private Vector3 pendingPlacementPosition;
    private bool hasPendingPlacementPosition;

    private float lastBindSensorPressTime = -999f;
    private Coroutine bindSensorDelayCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Duplicate UIManager found. Destroying duplicate.");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Automatically use the main camera as the user's view if no reference
        // has been assigned in the Inspector.
        if (userViewTransform == null && Camera.main != null)
        {
            userViewTransform = Camera.main.transform;
        }
    }

    private void OnEnable()
    {
        // Listen for sensor updates so open UI can refresh when mock/live values change.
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

        // Stop any delayed confirm action if the UI manager is disabled.
        if (bindSensorDelayCoroutine != null)
        {
            StopCoroutine(bindSensorDelayCoroutine);
            bindSensorDelayCoroutine = null;
        }
    }

    private void Start()
    {
        AutoFindMissingReferences();

        SetupNormalButtonsRuntime();
        SetupBindSelectedSensorButtonRuntime();

        HideSensorPanel();
        HideSensorSelectionPanel();

        RefreshSensorList();
    }

    private void LateUpdate()
    {
        if (!panelsFollowUserWhileOpen)
        {
            return;
        }

        // Keep the sensor details panel in front of the user while open.
        if (sensorPanel != null && sensorPanel.activeSelf)
        {
            PositionPanelInFrontOfUser(sensorPanel.transform);
        }

        // Keep the sensor selection panel in front of the user while open.
        if (sensorSelectionPanel != null && sensorSelectionPanel.activeSelf)
        {
            PositionPanelInFrontOfUser(sensorSelectionPanel.transform);
        }

        // Placement controls follow the user separately with a bottom-left offset.
        if (placementControls != null && placementControls.activeSelf)
        {
            PositionPlacementControlsBottomLeft(placementControls.transform);
        }
    }

    /// <summary>
    /// Attempts to find important references automatically if they have not
    /// been assigned in the Inspector.
    /// </summary>
    private void AutoFindMissingReferences()
    {
        if (bindSelectedSensorButton == null)
        {
            bindSelectedSensorButton = FindButtonByName("Button_BindSelectedSensor");
        }
    }

    /// <summary>
    /// Searches all active and inactive UI buttons by GameObject name.
    /// 
    /// This is mainly used as a safety fallback so the confirm sensor button can
    /// still be found if the Inspector reference is missing.
    /// </summary>
    private Button FindButtonByName(string objectName)
    {
        Button[] buttons = FindObjectsByType<Button>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (Button button in buttons)
        {
            if (button != null && button.gameObject.name == objectName)
            {
                return button;
            }
        }

        return null;
    }

    /// <summary>
    /// Connects standard UI buttons to their methods at runtime.
    /// 
    /// Runtime wiring reduces reliance on manually configured Inspector events
    /// and makes the UI behaviour more consistent between the editor and Quest.
    /// </summary>
    private void SetupNormalButtonsRuntime()
    {
        if (moveButton != null)
        {
            moveButton.onClick.RemoveListener(BeginMoveSelectedMarker);
            moveButton.onClick.AddListener(BeginMoveSelectedMarker);
        }

        if (deleteButton != null)
        {
            deleteButton.onClick.RemoveListener(DeleteSelectedMarker);
            deleteButton.onClick.AddListener(DeleteSelectedMarker);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(HideSensorPanel);
            closeButton.onClick.AddListener(HideSensorPanel);
        }

        if (saveMoveButton != null)
        {
            saveMoveButton.onClick.RemoveListener(SaveMovedMarker);
            saveMoveButton.onClick.AddListener(SaveMovedMarker);
        }

        if (cancelMoveButton != null)
        {
            cancelMoveButton.onClick.RemoveListener(CancelMovedMarker);
            cancelMoveButton.onClick.AddListener(CancelMovedMarker);
        }

        if (sensorSearchInput != null)
        {
            sensorSearchInput.onValueChanged.RemoveListener(FilterSensorList);
            sensorSearchInput.onValueChanged.AddListener(FilterSensorList);
        }
    }

    /// <summary>
    /// Wires the confirm sensor button at runtime.
    /// 
    /// The button uses both a normal click event and a PointerDown event. The
    /// PointerDown event is useful for Quest/XR UI input because the controller
    /// ray can sometimes visually press a button without reliably completing the
    /// normal onClick sequence.
    /// </summary>
    private void SetupBindSelectedSensorButtonRuntime()
    {
        if (bindSelectedSensorButton == null)
        {
            Debug.LogWarning("Bind Selected Sensor Button is not assigned/found on UIManager.");
            return;
        }

        bindSelectedSensorButton.onClick.RemoveListener(HandleBindSelectedSensorButtonPressed);
        bindSelectedSensorButton.onClick.AddListener(HandleBindSelectedSensorButtonPressed);

        EventTrigger eventTrigger = bindSelectedSensorButton.GetComponent<EventTrigger>();

        if (eventTrigger == null)
        {
            eventTrigger = bindSelectedSensorButton.gameObject.AddComponent<EventTrigger>();
        }

        eventTrigger.triggers.Clear();

        EventTrigger.Entry pointerDownEntry = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerDown
        };

        pointerDownEntry.callback.AddListener(_ => HandleBindSelectedSensorButtonPressed());
        eventTrigger.triggers.Add(pointerDownEntry);

        if (showDebugLogs)
        {
            Debug.Log("Bind Selected Sensor button wired at runtime.");
        }
    }

    /// <summary>
    /// Starts the confirm sensor process when the confirm button is pressed.
    /// 
    /// A cooldown prevents duplicate activations, and the coroutine delay gives
    /// the button time to show its pressed visual state before the panel closes.
    /// </summary>
    private void HandleBindSelectedSensorButtonPressed()
    {
        if (Time.unscaledTime - lastBindSensorPressTime < bindSensorPressCooldown)
        {
            return;
        }

        lastBindSensorPressTime = Time.unscaledTime;

        if (bindSensorDelayCoroutine != null)
        {
            StopCoroutine(bindSensorDelayCoroutine);
        }

        bindSensorDelayCoroutine = StartCoroutine(BindSelectedSensorAfterVisualDelay());
    }

    /// <summary>
    /// Waits briefly before binding the selected sensor to the pending marker.
    /// </summary>
    private IEnumerator BindSelectedSensorAfterVisualDelay()
    {
        if (showDebugLogs)
        {
            Debug.Log("Bind Selected Sensor button pressed. Waiting briefly for visual feedback.");
        }

        yield return new WaitForSecondsRealtime(bindSensorPressVisualDelay);

        bindSensorDelayCoroutine = null;

        BindSelectedSensorToPendingPlacement();
    }

    /// <summary>
    /// Opens the sensor selection panel for a temporary marker transform.
    /// </summary>
    public void OpenSensorSelectionForPendingPlacement(Transform markerTransform)
    {
        pendingMarkerTransform = markerTransform;
        pendingMarkerObject = markerTransform != null ? markerTransform.gameObject : null;

        if (markerTransform != null)
        {
            pendingPlacementPosition = markerTransform.position;
            hasPendingPlacementPosition = true;
        }

        OpenSensorSelectionPanelCommon();

        if (showDebugLogs)
        {
            Debug.Log("Opened sensor selection panel for pending marker transform.");
        }
    }

    /// <summary>
    /// Opens the sensor selection panel for a pending world position.
    /// 
    /// This overload is kept for compatibility with earlier placement code that
    /// passed only a Vector3 instead of the marker transform.
    /// </summary>
    public void OpenSensorSelectionForPendingPlacement(Vector3 markerPosition)
    {
        pendingMarkerTransform = null;
        pendingMarkerObject = null;
        pendingPlacementPosition = markerPosition;
        hasPendingPlacementPosition = true;

        OpenSensorSelectionPanelCommon();

        if (showDebugLogs)
        {
            Debug.Log($"Opened sensor selection panel for pending position: {markerPosition}");
        }
    }

    /// <summary>
    /// Opens the sensor selection panel using the current pending marker state.
    /// </summary>
    public void ShowSensorSelectionPanel()
    {
        OpenSensorSelectionPanelCommon();
    }

    /// <summary>
    /// Opens the sensor selection panel for a marker transform.
    /// </summary>
    public void ShowSensorSelectionPanel(Transform markerTransform)
    {
        OpenSensorSelectionForPendingPlacement(markerTransform);
    }

    /// <summary>
    /// Opens the sensor selection panel for a marker position.
    /// </summary>
    public void ShowSensorSelectionPanel(Vector3 markerPosition)
    {
        OpenSensorSelectionForPendingPlacement(markerPosition);
    }

    /// <summary>
    /// Stores the temporary marker that is currently waiting for a sensor to be selected.
    /// </summary>
    public void SetPendingMarker(Transform markerTransform)
    {
        pendingMarkerTransform = markerTransform;
        pendingMarkerObject = markerTransform != null ? markerTransform.gameObject : null;

        if (markerTransform != null)
        {
            pendingPlacementPosition = markerTransform.position;
            hasPendingPlacementPosition = true;
        }
    }

    /// <summary>
    /// Stores a pending marker position without storing a transform.
    /// 
    /// This exists for compatibility with older placement workflow versions.
    /// </summary>
    public void SetPendingMarker(Vector3 markerPosition)
    {
        pendingMarkerTransform = null;
        pendingMarkerObject = null;
        pendingPlacementPosition = markerPosition;
        hasPendingPlacementPosition = true;
    }

    /// <summary>
    /// Shared setup logic for showing the sensor selection panel.
    /// </summary>
    private void OpenSensorSelectionPanelCommon()
    {
        RefreshSensorList();

        if (sensorSelectionPanel != null)
        {
            sensorSelectionPanel.SetActive(true);
            PositionPanelInFrontOfUser(sensorSelectionPanel.transform);
        }

        // Hide the placement controls while the user is choosing a sensor.
        if (placementControls != null)
        {
            placementControls.SetActive(false);
        }

        if (allSensors.Count > 0)
        {
            SelectSensor(allSensors[0]);
        }
        else
        {
            selectedSensor = null;
            UpdateSelectedSensorPreview();
        }
    }

    /// <summary>
    /// Binds the currently selected sensor to the temporary marker being placed.
    /// 
    /// UIManager handles the UI side of the action, while PlacementManager handles
    /// the actual placement finalisation and creation of the saved binding.
    /// </summary>
    public void BindSelectedSensorToPendingPlacement()
    {
        if (showDebugLogs)
        {
            Debug.Log("BindSelectedSensorToPendingPlacement called.");
        }

        if (selectedSensor == null)
        {
            Debug.LogWarning("Cannot bind sensor because no sensor is selected.");
            return;
        }

        if (PlacementManager.Instance == null)
        {
            Debug.LogWarning("Cannot bind sensor because PlacementManager.Instance was not found.");
            return;
        }

        bool placementFinalised =
            PlacementManager.Instance.FinaliseCurrentPlacementWithSensor(selectedSensor);

        if (!placementFinalised)
        {
            Debug.LogWarning("Sensor binding failed because PlacementManager could not finalise the current placement.");
            return;
        }

        pendingMarkerTransform = null;
        pendingMarkerObject = null;
        hasPendingPlacementPosition = false;

        HideSensorSelectionPanel();

        if (placementControls != null)
        {
            placementControls.SetActive(true);
        }

        if (showDebugLogs)
        {
            Debug.Log($"Bound marker to sensor: {selectedSensor.sensorName}");
        }
    }

    /// <summary>
    /// Hides the sensor selection panel.
    /// </summary>
    public void HideSensorSelectionPanel()
    {
        if (sensorSelectionPanel != null)
        {
            sensorSelectionPanel.SetActive(false);
        }
    }

    /// <summary>
    /// Opens the sensor details panel without a placed sensor object reference.
    /// 
    /// This overload is mainly kept for compatibility with older desktop/mouse
    /// sensor scripts.
    /// </summary>
    public void ShowSensorPanel(SensorData sensor)
    {
        ShowSensorPanel(sensor, null);
    }

    /// <summary>
    /// Opens the sensor details panel for a selected placed sensor.
    /// </summary>
    public void ShowSensorPanel(SensorData sensor, PlacedSensorObject placedSensorObject)
    {
        if (sensor == null)
        {
            Debug.LogWarning("Cannot show sensor panel because sensor is null.");
            return;
        }

        currentDisplayedSensor = sensor;
        selectedPlacedSensor = placedSensorObject;

        UpdateSensorPanelText(sensor);
        SetSensorPanelMoveMode(false);

        // Hide placement controls while viewing or editing an existing sensor.
        if (placementControls != null)
        {
            placementControls.SetActive(false);
        }

        if (sensorPanel != null)
        {
            sensorPanel.SetActive(true);
            PositionPanelInFrontOfUser(sensorPanel.transform);
        }

        if (showDebugLogs)
        {
            Debug.Log($"Opening sensor panel for: {sensor.sensorName}");
        }
    }

    /// <summary>
    /// Closes the sensor details panel and restores the placement controls if no
    /// other modal UI panel is currently open.
    /// </summary>
    public void HideSensorPanel()
    {
        if (selectedPlacedSensor != null)
        {
            TryCallMethod(selectedPlacedSensor, "CancelMove");
            TryCallMethod(selectedPlacedSensor, "CancelMoveMode");
        }

        if (sensorPanel != null)
        {
            sensorPanel.SetActive(false);
        }

        SetSensorPanelMoveMode(false);

        currentDisplayedSensor = null;
        selectedPlacedSensor = null;

        bool sensorSelectionIsOpen =
            sensorSelectionPanel != null &&
            sensorSelectionPanel.activeSelf;

        if (placementControls != null && !sensorSelectionIsOpen)
        {
            placementControls.SetActive(true);
        }
    }

    /// <summary>
    /// Starts move mode for the currently selected placed sensor marker.
    /// </summary>
    public void BeginMoveSelectedMarker()
    {
        if (selectedPlacedSensor == null)
        {
            Debug.LogWarning("Cannot move marker because no placed sensor is selected.");
            return;
        }

        bool moveStarted =
            TryCallMethod(selectedPlacedSensor, "BeginMoveMode") ||
            TryCallMethod(selectedPlacedSensor, "StartMoveMode");

        if (!moveStarted)
        {
            Debug.LogWarning("Selected marker does not have a compatible move mode method.");
            return;
        }

        SetSensorPanelMoveMode(true);
    }

    /// <summary>
    /// Saves a moved marker and exits move mode.
    /// </summary>
    public void SaveMovedMarker()
    {
        if (selectedPlacedSensor == null)
        {
            Debug.LogWarning("Cannot save move because no placed sensor is selected.");
            return;
        }

        TryCallMethod(selectedPlacedSensor, "SaveMove");
        TryCallMethod(selectedPlacedSensor, "SaveMoveMode");

        SetSensorPanelMoveMode(false);
    }

    /// <summary>
    /// Cancels a marker movement operation and exits move mode.
    /// </summary>
    public void CancelMovedMarker()
    {
        if (selectedPlacedSensor == null)
        {
            Debug.LogWarning("Cannot cancel move because no placed sensor is selected.");
            return;
        }

        TryCallMethod(selectedPlacedSensor, "CancelMove");
        TryCallMethod(selectedPlacedSensor, "CancelMoveMode");

        SetSensorPanelMoveMode(false);
    }

    /// <summary>
    /// Deletes the currently selected placed marker.
    /// </summary>
    public void DeleteSelectedMarker()
    {
        if (selectedPlacedSensor == null)
        {
            Debug.LogWarning("Cannot delete marker because no placed sensor is selected.");
            return;
        }

        PlacedSensorObject objectToDelete = selectedPlacedSensor;

        HideSensorPanel();

        bool deleted =
            TryCallMethod(objectToDelete, "DeleteMarker") ||
            TryCallMethod(objectToDelete, "DeletePlacedSensor");

        // Fallback safety: if the placed sensor object does not expose a delete
        // method, destroy the GameObject directly.
        if (!deleted && objectToDelete != null)
        {
            Destroy(objectToDelete.gameObject);
        }
    }

    /// <summary>
    /// Switches the sensor details panel between normal view mode and move mode.
    /// </summary>
    private void SetSensorPanelMoveMode(bool moveMode)
    {
        if (normalButtonsGroup != null)
        {
            normalButtonsGroup.SetActive(!moveMode);
        }
        else
        {
            if (moveButton != null)
            {
                moveButton.gameObject.SetActive(!moveMode);
            }

            if (deleteButton != null)
            {
                deleteButton.gameObject.SetActive(!moveMode);
            }

            if (closeButton != null)
            {
                closeButton.gameObject.SetActive(!moveMode);
            }
        }

        if (moveButtonsGroup != null)
        {
            moveButtonsGroup.SetActive(moveMode);
        }
        else
        {
            if (saveMoveButton != null)
            {
                saveMoveButton.gameObject.SetActive(moveMode);
            }

            if (cancelMoveButton != null)
            {
                cancelMoveButton.gameObject.SetActive(moveMode);
            }
        }
    }

    /// <summary>
    /// Updates all text fields in the sensor details panel.
    /// </summary>
    private void UpdateSensorPanelText(SensorData sensor)
    {
        if (sensorTitleText != null)
        {
            sensorTitleText.text = sensor.GetDisplayName();
        }

        if (sensorValueText != null)
        {
            sensorValueText.text = $"Value: {sensor.GetDisplayValue()}";
        }

        if (sensorTypeText != null)
        {
            sensorTypeText.text = $"Type: {sensor.sensorType}";
        }

        if (sensorLocationText != null)
        {
            sensorLocationText.text = $"Location: {sensor.sensorLocation}";
        }
    }

    /// <summary>
    /// Handles sensor data updates from SensorManager.
    /// 
    /// If the updated sensor is currently being displayed, the details panel is
    /// refreshed. If the selection panel is open, its visible list is also rebuilt.
    /// </summary>
    private void HandleSensorUpdated(SensorData updatedSensor)
    {
        if (updatedSensor == null)
        {
            return;
        }

        if (currentDisplayedSensor != null &&
            currentDisplayedSensor.sensorId == updatedSensor.sensorId)
        {
            currentDisplayedSensor = updatedSensor;
            UpdateSensorPanelText(updatedSensor);
        }

        RefreshVisibleSensorListOnly();
    }

    /// <summary>
    /// Reloads all sensors from SensorManager and then applies the current search filter.
    /// </summary>
    public void RefreshSensorList()
    {
        allSensors.Clear();

        if (SensorManager.Instance != null)
        {
            List<SensorData> sensors = SensorManager.Instance.GetAllSensors();

            if (sensors != null)
            {
                allSensors.AddRange(sensors);
            }
        }

        string currentSearchText = sensorSearchInput != null ? sensorSearchInput.text : "";

        FilterSensorList(currentSearchText);
    }

    /// <summary>
    /// Filters the sensor list using the provided search text.
    /// 
    /// The filter checks sensor name, type, and location.
    /// </summary>
    public void FilterSensorList(string searchText)
    {
        filteredSensors.Clear();

        string loweredSearch = string.IsNullOrWhiteSpace(searchText)
            ? ""
            : searchText.ToLowerInvariant();

        foreach (SensorData sensor in allSensors)
        {
            if (sensor == null)
            {
                continue;
            }

            bool matchesSearch =
                string.IsNullOrWhiteSpace(loweredSearch) ||
                TextContains(sensor.sensorName, loweredSearch) ||
                TextContains(sensor.sensorType, loweredSearch) ||
                TextContains(sensor.sensorLocation, loweredSearch);

            if (matchesSearch)
            {
                filteredSensors.Add(sensor);
            }
        }

        BuildSensorListUI();

        if (selectedSensor == null && filteredSensors.Count > 0)
        {
            SelectSensor(filteredSensors[0]);
        }
        else
        {
            UpdateSelectedSensorPreview();
        }
    }

    /// <summary>
    /// Case-insensitive helper for checking whether text contains a search term.
    /// </summary>
    private bool TextContains(string source, string search)
    {
        return !string.IsNullOrWhiteSpace(source) &&
               source.ToLowerInvariant().Contains(search);
    }

    /// <summary>
    /// Refreshes the sensor list only if the selection panel is currently visible.
    /// </summary>
    private void RefreshVisibleSensorListOnly()
    {
        if (sensorSelectionPanel != null && sensorSelectionPanel.activeSelf)
        {
            string currentSearchText = sensorSearchInput != null ? sensorSearchInput.text : "";

            FilterSensorList(currentSearchText);
        }
    }

    /// <summary>
    /// Rebuilds the scrollable sensor list from the filtered sensor collection.
    /// </summary>
    private void BuildSensorListUI()
    {
        if (sensorListContent == null || sensorListItemPrefab == null)
        {
            return;
        }

        for (int i = sensorListContent.childCount - 1; i >= 0; i--)
        {
            Destroy(sensorListContent.GetChild(i).gameObject);
        }

        foreach (SensorData sensor in filteredSensors)
        {
            GameObject itemObject = Instantiate(sensorListItemPrefab, sensorListContent);

            itemObject.name = $"SensorListItem_{sensor.sensorName}";

            Button itemButton = itemObject.GetComponent<Button>();

            if (itemButton == null)
            {
                itemButton = itemObject.GetComponentInChildren<Button>();
            }

            TextMeshProUGUI[] texts = itemObject.GetComponentsInChildren<TextMeshProUGUI>(true);

            if (texts.Length > 0)
            {
                texts[0].text = sensor.sensorName;
            }

            if (texts.Length > 1)
            {
                texts[1].text = $"{sensor.sensorType} • {sensor.GetDisplayValue()} • {sensor.sensorLocation}";
            }

            if (itemButton != null)
            {
                SensorData capturedSensor = sensor;

                itemButton.onClick.RemoveAllListeners();
                itemButton.onClick.AddListener(() => SelectSensor(capturedSensor));
            }
        }
    }

    /// <summary>
    /// Stores the currently selected sensor and updates the preview area.
    /// </summary>
    private void SelectSensor(SensorData sensor)
    {
        selectedSensor = sensor;

        UpdateSelectedSensorPreview();

        if (bindSelectedSensorButton != null)
        {
            bindSelectedSensorButton.interactable = selectedSensor != null;
        }

        if (showDebugLogs && sensor != null)
        {
            Debug.Log($"Selected sensor: {sensor.sensorName}");
        }
    }

    /// <summary>
    /// Updates the preview area in the sensor selection panel.
    /// </summary>
    private void UpdateSelectedSensorPreview()
    {
        if (selectedSensor == null)
        {
            if (selectedSensorNameText != null)
            {
                selectedSensorNameText.text = "No sensor selected";
            }

            if (selectedSensorDetailsText != null)
            {
                selectedSensorDetailsText.text = "Select a sensor from the list above.";
            }

            if (bindSelectedSensorButton != null)
            {
                bindSelectedSensorButton.interactable = false;
            }

            return;
        }

        if (selectedSensorNameText != null)
        {
            selectedSensorNameText.text = selectedSensor.sensorName;
        }

        if (selectedSensorDetailsText != null)
        {
            selectedSensorDetailsText.text =
                $"Type: {selectedSensor.sensorType}\n" +
                $"Value: {selectedSensor.GetDisplayValue()}\n" +
                $"Location: {selectedSensor.sensorLocation}";
        }

        if (bindSelectedSensorButton != null)
        {
            bindSelectedSensorButton.interactable = true;
        }
    }

    /// <summary>
    /// Positions a modal panel directly in front of the user's headset view.
    /// </summary>
    private void PositionPanelInFrontOfUser(Transform panelTransform)
    {
        if (panelTransform == null || userViewTransform == null)
        {
            return;
        }

        Vector3 forward = userViewTransform.forward;

        if (useOnlyHorizontalForward)
        {
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.001f)
            {
                forward = userViewTransform.forward;
            }
        }

        forward.Normalize();

        Vector3 targetPosition =
            userViewTransform.position +
            forward * panelDistanceFromUser +
            Vector3.up * panelHeightOffset;

        panelTransform.position = targetPosition;

        Vector3 lookDirection = panelTransform.position - userViewTransform.position;

        if (useOnlyHorizontalForward)
        {
            lookDirection.y = 0f;
        }

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            panelTransform.rotation = Quaternion.LookRotation(
                lookDirection.normalized,
                Vector3.up
            );
        }
    }

    /// <summary>
    /// Positions the placement controls as a bottom-left HUD relative to the user.
    /// 
    /// This is separate from PositionPanelInFrontOfUser because placement controls
    /// should remain offset to the lower-left rather than appearing in the centre.
    /// </summary>
    private void PositionPlacementControlsBottomLeft(Transform panelTransform)
    {
        if (panelTransform == null || userViewTransform == null)
        {
            return;
        }

        Vector3 forward = userViewTransform.forward;
        Vector3 right = userViewTransform.right;
        Vector3 up = userViewTransform.up;

        if (useOnlyHorizontalForward)
        {
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.001f)
            {
                forward = userViewTransform.forward;
            }

            forward.Normalize();
        }

        Vector3 targetPosition =
            userViewTransform.position +
            forward * placementControlsDistanceFromUser +
            right * placementControlsLeftOffset +
            up * placementControlsDownOffset;

        panelTransform.position = targetPosition;

        // Keep the HUD parallel to the user's current view. This avoids the
        // controls appearing slanted because of their left-side offset.
        panelTransform.rotation = Quaternion.LookRotation(
            forward,
            userViewTransform.up
        );
    }

    /// <summary>
    /// Attempts to call a method by name on a target object.
    /// 
    /// This is mainly used for compatibility with slightly different method names
    /// used during development for placed sensor movement and deletion.
    /// </summary>
    private bool TryCallMethod(object target, string methodName, params object[] arguments)
    {
        if (target == null)
        {
            return false;
        }

        MethodInfo[] methods = target.GetType().GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        foreach (MethodInfo method in methods)
        {
            if (method.Name != methodName)
            {
                continue;
            }

            ParameterInfo[] parameters = method.GetParameters();

            if (parameters.Length != arguments.Length)
            {
                continue;
            }

            bool compatible = true;

            for (int i = 0; i < parameters.Length; i++)
            {
                if (arguments[i] == null)
                {
                    continue;
                }

                if (!parameters[i].ParameterType.IsInstanceOfType(arguments[i]))
                {
                    compatible = false;
                    break;
                }
            }

            if (!compatible)
            {
                continue;
            }

            try
            {
                method.Invoke(target, arguments);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Failed to call {methodName}: {exception.Message}");
                return false;
            }
        }

        return false;
    }
}
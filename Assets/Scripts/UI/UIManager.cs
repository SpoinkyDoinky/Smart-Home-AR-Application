using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
    [SerializeField] private float bindSensorPressCooldown = 0.25f;
    [SerializeField] private float bindSensorPressVisualDelay = 0.15f;

    [Header("Placement Controls")]
    [SerializeField] private GameObject placementControls;

    [Header("Panel Positioning")]
    [SerializeField] private Transform userViewTransform;
    [SerializeField] private bool panelsFollowUserWhileOpen = true;
    [SerializeField] private float panelDistanceFromUser = 1.4f;
    [SerializeField] private float panelHeightOffset = 0f;
    [SerializeField] private bool useOnlyHorizontalForward = true;

    [Header("Placement Controls HUD Positioning")]
    [SerializeField] private float placementControlsDistanceFromUser = 1.4f;
    [SerializeField] private float placementControlsLeftOffset = -0.55f;
    [SerializeField] private float placementControlsDownOffset = -0.32f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private readonly List<SensorData> allSensors = new List<SensorData>();
    private readonly List<SensorData> filteredSensors = new List<SensorData>();

    private SensorData selectedSensor;
    private SensorData currentDisplayedSensor;
    private PlacedSensorObject selectedPlacedSensor;

    private Transform pendingMarkerTransform;
    private GameObject pendingMarkerObject;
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

        if (userViewTransform == null && Camera.main != null)
        {
            userViewTransform = Camera.main.transform;
        }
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

        if (sensorPanel != null && sensorPanel.activeSelf)
        {
            PositionPanelInFrontOfUser(sensorPanel.transform);
        }

        if (sensorSelectionPanel != null && sensorSelectionPanel.activeSelf)
        {
            PositionPanelInFrontOfUser(sensorSelectionPanel.transform);
        }

        if (placementControls != null && placementControls.activeSelf)
        {
            PositionPlacementControlsBottomLeft(placementControls.transform);
        }
    }

    private void AutoFindMissingReferences()
    {
        if (bindSelectedSensorButton == null)
        {
            bindSelectedSensorButton = FindButtonByName("Button_BindSelectedSensor");
        }
    }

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

    public void ShowSensorSelectionPanel()
    {
        OpenSensorSelectionPanelCommon();
    }

    public void ShowSensorSelectionPanel(Transform markerTransform)
    {
        OpenSensorSelectionForPendingPlacement(markerTransform);
    }

    public void ShowSensorSelectionPanel(Vector3 markerPosition)
    {
        OpenSensorSelectionForPendingPlacement(markerPosition);
    }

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

    public void SetPendingMarker(Vector3 markerPosition)
    {
        pendingMarkerTransform = null;
        pendingMarkerObject = null;
        pendingPlacementPosition = markerPosition;
        hasPendingPlacementPosition = true;
    }

    private void OpenSensorSelectionPanelCommon()
    {
        RefreshSensorList();

        if (sensorSelectionPanel != null)
        {
            sensorSelectionPanel.SetActive(true);
            PositionPanelInFrontOfUser(sensorSelectionPanel.transform);
        }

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

    public void HideSensorSelectionPanel()
    {
        if (sensorSelectionPanel != null)
        {
            sensorSelectionPanel.SetActive(false);
        }
    }

    public void ShowSensorPanel(SensorData sensor)
    {
        ShowSensorPanel(sensor, null);
    }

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

        if (!deleted && objectToDelete != null)
        {
            Destroy(objectToDelete.gameObject);
        }
    }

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

    private bool TextContains(string source, string search)
    {
        return !string.IsNullOrWhiteSpace(source) &&
               source.ToLowerInvariant().Contains(search);
    }

    private void RefreshVisibleSensorListOnly()
    {
        if (sensorSelectionPanel != null && sensorSelectionPanel.activeSelf)
        {
            string currentSearchText = sensorSearchInput != null ? sensorSearchInput.text : "";

            FilterSensorList(currentSearchText);
        }
    }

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

        panelTransform.rotation = Quaternion.LookRotation(
            forward,
            userViewTransform.up
        );
    }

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
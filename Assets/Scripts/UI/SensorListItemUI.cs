using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls one sensor row inside the sensor selection list.
/// 
/// Each list item displays basic sensor information and notifies the UIManager
/// when the user selects that sensor.
/// </summary>
public class SensorListItemUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI sensorNameText;
    [SerializeField] private TextMeshProUGUI sensorDetailsText;
    [SerializeField] private Image backgroundImage;

    [Header("Selection Colours")]

    // Colour used when this sensor item is not selected.
    [SerializeField] private Color normalColour = new Color(1f, 1f, 1f, 0.08f);

    // Colour used when this sensor item is selected.
    [SerializeField] private Color selectedColour = new Color(0.25f, 0.55f, 1f, 0.25f);

    private SensorData sensorData;
    private Action<SensorData> onSelected;

    /// <summary>
    /// Returns the ID of the sensor represented by this list item.
    /// </summary>
    public string SensorId => sensorData != null ? sensorData.id : string.Empty;

    private void Awake()
    {
        // Automatically find common UI components if they were not assigned
        // manually in the prefab.
        if (button == null)
        {
            button = GetComponent<Button>();
        }

        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }
    }

    /// <summary>
    /// Sets up this list item with sensor data and a selection callback.
    /// 
    /// The callback is normally provided by UIManager, allowing the list item
    /// to report which sensor was selected without directly controlling the
    /// rest of the UI.
    /// </summary>
    public void Initialise(SensorData sensor, Action<SensorData> selectedCallback)
    {
        sensorData = sensor;
        onSelected = selectedCallback;

        if (sensorNameText != null)
        {
            sensorNameText.text = sensor.sensorName;
        }

        if (sensorDetailsText != null)
        {
            sensorDetailsText.text =
                $"{sensor.sensorType} • {sensor.currentValue} {sensor.unit} • {sensor.locationName}";
        }

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onSelected?.Invoke(sensorData));
        }

        SetSelected(false);
    }

    /// <summary>
    /// Updates the background colour to show whether this item is selected.
    /// </summary>
    public void SetSelected(bool selected)
    {
        if (backgroundImage != null)
        {
            backgroundImage.color = selected ? selectedColour : normalColour;
        }
    }
}
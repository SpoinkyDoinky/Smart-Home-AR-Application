using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SensorListItemUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI sensorNameText;
    [SerializeField] private TextMeshProUGUI sensorDetailsText;
    [SerializeField] private Image backgroundImage;

    [Header("Selection Colours")]
    [SerializeField] private Color normalColour = new Color(1f, 1f, 1f, 0.08f);
    [SerializeField] private Color selectedColour = new Color(0.25f, 0.55f, 1f, 0.25f);

    private SensorData sensorData;
    private Action<SensorData> onSelected;

    public string SensorId => sensorData != null ? sensorData.id : string.Empty;

    private void Awake()
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }

        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }
    }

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

    public void SetSelected(bool selected)
    {
        if (backgroundImage != null)
        {
            backgroundImage.color = selected ? selectedColour : normalColour;
        }
    }
}
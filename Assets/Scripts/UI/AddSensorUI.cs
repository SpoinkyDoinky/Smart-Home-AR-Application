using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AddSensorUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField sensorNameInput;
    [SerializeField] private TMP_InputField sensorTypeInput;
    [SerializeField] private TMP_InputField unitInput;
    [SerializeField] private TMP_InputField locationInput;
    [SerializeField] private TMP_InputField posXInput;
    [SerializeField] private TMP_InputField posYInput;
    [SerializeField] private TMP_InputField posZInput;
    [SerializeField] private Toggle useAnchorToggle;

    public void AddSensor()
    {
        if (string.IsNullOrWhiteSpace(sensorNameInput.text))
        {
            Debug.LogWarning("Sensor name is required.");
            return;
        }

        float.TryParse(posXInput.text, out float posX);
        float.TryParse(posYInput.text, out float posY);
        float.TryParse(posZInput.text, out float posZ);

        SensorData newSensor = new SensorData
        {
            id = System.Guid.NewGuid().ToString(),
            sensorName = sensorNameInput.text,
            sensorType = sensorTypeInput.text,
            unit = unitInput.text,
            currentValue = 0f,
            locationName = locationInput.text,
            posX = posX,
            posY = posY,
            posZ = posZ,
            usesAnchor = useAnchorToggle.isOn,
            anchorId = ""
        };

        SensorManager.Instance.AddSensor(newSensor);
        SensorSpawner.Instance.SpawnSingleSensor(newSensor);

        ClearFields();
    }

    private void ClearFields()
    {
        sensorNameInput.text = "";
        sensorTypeInput.text = "";
        unitInput.text = "";
        locationInput.text = "";
        posXInput.text = "";
        posYInput.text = "";
        posZInput.text = "";
        useAnchorToggle.isOn = false;
    }
}
using UnityEngine;

public class SensorObject : MonoBehaviour
{
    [SerializeField] private string sensorId;

    public void Initialise(string newSensorId)
    {
        sensorId = newSensorId;

        SensorData sensor = SensorManager.Instance.GetSensorById(sensorId);
        if (sensor != null)
        {
            gameObject.name = sensor.sensorName;
        }
        else
        {
            gameObject.name = $"Sensor_{newSensorId}";
        }
    }

    private void OnMouseDown()
    {
        SensorData sensor = SensorManager.Instance.GetSensorById(sensorId);

        if (sensor != null)
        {
            UIManager.Instance.ShowSensorPanel(sensor);
        }
        else
        {
            Debug.LogWarning($"No sensor found with ID: {sensorId}");
        }
    }
}
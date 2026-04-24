using UnityEngine;

public class PlacedSensorObject : MonoBehaviour
{
    [SerializeField] private string placementId;
    [SerializeField] private string sensorId;

    public void Initialise(PlacedSensorBinding binding)
    {
        placementId = binding.placementId;
        sensorId = binding.sensorId;

        SensorData sensor = SensorManager.Instance.GetSensorById(sensorId);

        if (sensor != null)
        {
            gameObject.name = $"Placed_{sensor.sensorName}";
        }
        else
        {
            gameObject.name = $"Placed_UnlinkedSensor_{sensorId}";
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
            Debug.LogWarning($"No sensor found for placed binding: {sensorId}");
        }
    }
}
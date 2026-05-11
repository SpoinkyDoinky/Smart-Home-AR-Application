using UnityEngine;

/// <summary>
/// Simple non-XR sensor interaction script.
/// 
/// This script is mainly useful for desktop/editor testing, where the user can
/// click a sensor object with the mouse. In the final Quest/MR workflow,
/// placed sensors are normally handled by PlacedSensorObject and XR ray
/// interaction instead.
/// </summary>
public class SensorObject : MonoBehaviour
{
    [Header("Sensor Reference")]
    [SerializeField] private string sensorId;

    /// <summary>
    /// Links this object to a sensor ID and updates the GameObject name so it is
    /// easier to identify in the Unity hierarchy.
    /// </summary>
    public void Initialise(string newSensorId)
    {
        sensorId = newSensorId;

        if (SensorManager.Instance == null)
        {
            Debug.LogWarning("Cannot initialise SensorObject because SensorManager.Instance was not found.");
            gameObject.name = $"Sensor_{newSensorId}";
            return;
        }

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

    /// <summary>
    /// Opens the sensor panel when clicked with the mouse.
    /// 
    /// This is not used for Quest controller ray input. XR interaction is handled
    /// by PlacedSensorObject.
    /// </summary>
    private void OnMouseDown()
    {
        if (SensorManager.Instance == null)
        {
            Debug.LogWarning("Cannot open sensor panel because SensorManager.Instance was not found.");
            return;
        }

        if (UIManager.Instance == null)
        {
            Debug.LogWarning("Cannot open sensor panel because UIManager.Instance was not found.");
            return;
        }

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
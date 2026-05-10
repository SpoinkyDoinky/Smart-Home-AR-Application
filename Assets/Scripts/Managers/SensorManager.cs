using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SensorManager : MonoBehaviour
{
    public static SensorManager Instance { get; private set; }

    // UIManager is expecting this event to pass a SensorData object.
    public event Action<SensorData> OnSensorUpdated;

    [Header("Sensor Source")]
    [SerializeField] private bool useMockSensors = true;
    [SerializeField] private bool refreshMockValues = true;

    [Header("Refresh")]
    [SerializeField] private float refreshInterval = 5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    [Header("Runtime Sensors")]
    [SerializeField] private List<SensorData> sensors = new List<SensorData>();

    public List<SensorData> Sensors => sensors;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Duplicate SensorManager found. Destroying duplicate.");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        LoadSensors();
    }

    private void Start()
    {
        if (refreshMockValues)
        {
            InvokeRepeating(nameof(MockRefreshSensorValues), refreshInterval, refreshInterval);
        }

        if (showDebugLogs)
        {
            Debug.Log($"Total sensors in manager: {sensors.Count}");
        }

        NotifyAllSensorsUpdated();
    }

    private void LoadSensors()
    {
        sensors.Clear();

        if (useMockSensors)
        {
            LoadMockSensors();
        }
        else
        {
            Debug.LogWarning("Real iMonnit sensor loading is not implemented yet. Falling back to mock sensors.");
            LoadMockSensors();
        }

        if (sensors.Count == 0)
        {
            Debug.LogWarning("Sensor list was empty after loading. Adding emergency fallback sensors.");
            LoadMockSensors();
        }

        if (showDebugLogs)
        {
            Debug.Log($"Loaded {sensors.Count} sensors.");
        }

        NotifyAllSensorsUpdated();
    }

    private void LoadMockSensors()
    {
        sensors.Clear();

        sensors.Add(new SensorData(
            "sensor_001",
            "Living Room Temperature",
            "Temperature",
            "Living Room",
            21.5f,
            "°C"
        ));

        sensors.Add(new SensorData(
            "sensor_002",
            "Kitchen Humidity",
            "Humidity",
            "Kitchen",
            48.0f,
            "%"
        ));

        sensors.Add(new SensorData(
            "sensor_003",
            "Hallway Air Quality",
            "Air Quality",
            "Hallway",
            72.0f,
            "AQI"
        ));

        if (showDebugLogs)
        {
            Debug.Log($"Loaded {sensors.Count} mock iMonnit sensors.");
        }
    }

    public void ReloadSensors()
    {
        LoadSensors();
    }

    public SensorData GetSensorById(string sensorId)
    {
        if (string.IsNullOrWhiteSpace(sensorId))
        {
            return null;
        }

        return sensors.FirstOrDefault(sensor => sensor.sensorId == sensorId);
    }

    public List<SensorData> GetAllSensors()
    {
        return sensors;
    }

    public bool HasSensors()
    {
        return sensors != null && sensors.Count > 0;
    }

    public void MockRefreshSensorValues()
    {
        if (sensors == null || sensors.Count == 0)
        {
            LoadMockSensors();
        }

        foreach (SensorData sensor in sensors)
        {
            if (sensor == null)
            {
                continue;
            }

            switch (sensor.sensorType)
            {
                case "Temperature":
                    sensor.sensorValue = UnityEngine.Random.Range(19.5f, 23.5f);
                    break;

                case "Humidity":
                    sensor.sensorValue = UnityEngine.Random.Range(42.0f, 55.0f);
                    break;

                case "Air Quality":
                    sensor.sensorValue = UnityEngine.Random.Range(60.0f, 85.0f);
                    break;

                default:
                    sensor.sensorValue += UnityEngine.Random.Range(-1.0f, 1.0f);
                    break;
            }

            sensor.lastUpdated = DateTime.Now;

            // Notify UIManager that this specific sensor changed.
            NotifySensorUpdated(sensor);
        }

        if (showDebugLogs)
        {
            Debug.Log("Mock iMonnit sensor values refreshed.");
        }
    }

    public void AddSensor(SensorData sensor)
    {
        if (sensor == null)
        {
            Debug.LogWarning("Tried to add a null sensor.");
            return;
        }

        if (string.IsNullOrWhiteSpace(sensor.sensorId))
        {
            Debug.LogWarning("Tried to add a sensor with no sensorId.");
            return;
        }

        SensorData existingSensor = GetSensorById(sensor.sensorId);

        if (existingSensor != null)
        {
            existingSensor.sensorName = sensor.sensorName;
            existingSensor.sensorType = sensor.sensorType;
            existingSensor.sensorLocation = sensor.sensorLocation;
            existingSensor.sensorValue = sensor.sensorValue;
            existingSensor.sensorUnit = sensor.sensorUnit;
            existingSensor.lastUpdated = sensor.lastUpdated;

            NotifySensorUpdated(existingSensor);
        }
        else
        {
            sensors.Add(sensor);
            NotifySensorUpdated(sensor);
        }

        if (showDebugLogs)
        {
            Debug.Log($"Added/updated sensor: {sensor.sensorName}");
        }
    }

    private void NotifySensorUpdated(SensorData sensor)
    {
        OnSensorUpdated?.Invoke(sensor);
    }

    private void NotifyAllSensorsUpdated()
    {
        foreach (SensorData sensor in sensors)
        {
            NotifySensorUpdated(sensor);
        }
    }
}
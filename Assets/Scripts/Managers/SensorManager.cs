using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Central manager for all sensor data used by the application.
/// 
/// At the current prototype stage, this manager loads representative/mock
/// iMonnit-style sensor data. The rest of the application reads SensorData
/// objects from this manager without needing to know whether the values came
/// from mock data or a future live iMonnit API client.
/// </summary>
public class SensorManager : MonoBehaviour
{
    public static SensorManager Instance { get; private set; }

    /// <summary>
    /// Event raised whenever a sensor value changes.
    /// 
    /// UIManager listens to this so open panels and sensor lists can update when
    /// new readings are available.
    /// </summary>
    public event Action<SensorData> OnSensorUpdated;

    [Header("Sensor Source")]

    // Currently true for the final prototype, because live iMonnit access is not
    // available. This keeps the application demonstrable and stable.
    [SerializeField] private bool useMockSensors = true;

    // If enabled, mock values change periodically to simulate live sensor updates.
    [SerializeField] private bool refreshMockValues = true;

    [Header("Refresh")]

    // Time in seconds between mock sensor value updates.
    [SerializeField] private float refreshInterval = 5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    [Header("Runtime Sensors")]

    // The current sensors available to the application at runtime.
    [SerializeField] private List<SensorData> sensors = new List<SensorData>();

    /// <summary>
    /// Public read access to the runtime sensor list.
    /// </summary>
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
        // Simulates live updates for the prototype by periodically changing
        // mock sensor readings.
        if (refreshMockValues)
        {
            InvokeRepeating(
                nameof(MockRefreshSensorValues),
                refreshInterval,
                refreshInterval
            );
        }

        if (showDebugLogs)
        {
            Debug.Log($"Total sensors in manager: {sensors.Count}");
        }

        NotifyAllSensorsUpdated();
    }

    /// <summary>
    /// Loads the available sensors.
    /// 
    /// The current implementation uses mock data. If real iMonnit loading is
    /// enabled before it has been implemented, the manager safely falls back to
    /// mock data so the application remains usable.
    /// </summary>
    private void LoadSensors()
    {
        sensors.Clear();

        if (useMockSensors)
        {
            LoadMockSensors();
        }
        else
        {
            Debug.LogWarning(
                "Real iMonnit sensor loading is not implemented yet. Falling back to mock sensors."
            );

            LoadMockSensors();
        }

        // Safety fallback so the app always has something to display during a demo.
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

    /// <summary>
    /// Creates representative mock iMonnit-style sensors for demonstration.
    /// 
    /// These sensors allow the AR placement, binding, persistence, and UI systems
    /// to be tested without requiring live iMonnit account/API access.
    /// </summary>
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

    /// <summary>
    /// Reloads the sensor list from the configured source.
    /// </summary>
    public void ReloadSensors()
    {
        LoadSensors();
    }

    /// <summary>
    /// Finds a sensor by its unique sensor ID.
    /// 
    /// Placed sensor bindings use this method to resolve a saved sensor ID back
    /// into a SensorData object.
    /// </summary>
    public SensorData GetSensorById(string sensorId)
    {
        if (string.IsNullOrWhiteSpace(sensorId))
        {
            return null;
        }

        return sensors.FirstOrDefault(sensor => sensor.sensorId == sensorId);
    }

    /// <summary>
    /// Returns all currently loaded sensors.
    /// </summary>
    public List<SensorData> GetAllSensors()
    {
        return sensors;
    }

    /// <summary>
    /// Returns whether the manager currently contains any sensors.
    /// </summary>
    public bool HasSensors()
    {
        return sensors != null && sensors.Count > 0;
    }

    /// <summary>
    /// Randomly updates mock sensor readings to simulate live sensor changes.
    /// 
    /// This gives the prototype a more realistic behaviour during testing and
    /// demonstration, without relying on real iMonnit API access.
    /// </summary>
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

            NotifySensorUpdated(sensor);
        }

        if (showDebugLogs)
        {
            Debug.Log("Mock iMonnit sensor values refreshed.");
        }
    }

    /// <summary>
    /// Adds a new sensor or updates an existing sensor with the same ID.
    /// 
    /// This method is useful for future live API integration because an iMonnit
    /// client could call this whenever new sensor readings are received.
    /// </summary>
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

    /// <summary>
    /// Notifies listeners that a specific sensor has changed.
    /// </summary>
    private void NotifySensorUpdated(SensorData sensor)
    {
        OnSensorUpdated?.Invoke(sensor);
    }

    /// <summary>
    /// Notifies listeners once for each loaded sensor.
    /// </summary>
    private void NotifyAllSensorsUpdated()
    {
        foreach (SensorData sensor in sensors)
        {
            NotifySensorUpdated(sensor);
        }
    }
}
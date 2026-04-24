using System.Collections.Generic;
using UnityEngine;

public class SensorManager : MonoBehaviour
{
    public static SensorManager Instance { get; private set; }

    [SerializeField] private List<SensorData> sensors = new List<SensorData>();
    [SerializeField] private float refreshInterval = 5f;

    private ISensorDataService sensorDataService;

    public IReadOnlyList<SensorData> Sensors => sensors;

    public System.Action<SensorData> OnSensorUpdated;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        sensorDataService = new MockImonnitSensorService();
        LoadSensors();
    }

    private void Start()
    {
        InvokeRepeating(nameof(MockRefreshSensorValues), refreshInterval, refreshInterval);
    }

    private void LoadSensors()
    {
        sensors = sensorDataService.LoadSensors();
    }

    public SensorData GetSensorById(string id)
    {
        return sensors.Find(sensor => sensor.id == id);
    }

    private void MockRefreshSensorValues()
    {
        foreach (SensorData sensor in sensors)
        {
            float randomChange = Random.Range(-0.5f, 0.5f);
            sensor.currentValue += randomChange;
            sensor.currentValue = Mathf.Round(sensor.currentValue * 10f) / 10f;

            OnSensorUpdated?.Invoke(sensor);
        }

        Debug.Log("Mock iMonnit sensor values refreshed.");
    }
}
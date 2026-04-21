using UnityEngine;

public class SensorSpawner : MonoBehaviour
{
    public static SensorSpawner Instance { get; private set; }

    [SerializeField] private GameObject sensorPrefab;
    [SerializeField] private Transform sensorParent;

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
    }

    private void Start()
    {
        SpawnSensors();
    }

    private void SpawnSensors()
    {
        if (SensorManager.Instance == null)
        {
            Debug.LogError("SensorManager instance not found.");
            return;
        }

        foreach (SensorData sensor in SensorManager.Instance.Sensors)
        {
            SpawnSingleSensor(sensor);
        }
    }

    public void SpawnSingleSensor(SensorData sensor)
    {
        GameObject sensorObject = Instantiate(
            sensorPrefab,
            sensor.GetWorldPosition(),
            Quaternion.identity,
            sensorParent
        );

        SensorObject sensorComponent = sensorObject.GetComponent<SensorObject>();

        if (sensorComponent != null)
        {
            sensorComponent.Initialise(sensor.id);
        }
        else
        {
            Debug.LogWarning("Spawned object is missing SensorObject component.");
        }
    }
}
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SensorManager : MonoBehaviour
{
    public static SensorManager Instance { get; private set; }

    [SerializeField] private List<SensorData> sensors = new List<SensorData>();

    public IReadOnlyList<SensorData> Sensors => sensors;

    private string FilePath => Path.Combine(Application.streamingAssetsPath, "sensors.json");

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

        LoadSensorsFromJson();
    }

    private void LoadSensorsFromJson()
    {
        if (!File.Exists(FilePath))
        {
            Debug.LogError($"Sensor JSON file not found at: {FilePath}");
            sensors = new List<SensorData>();
            return;
        }

        string json = File.ReadAllText(FilePath);
        SensorDataList loadedData = JsonUtility.FromJson<SensorDataList>(json);

        if (loadedData != null && loadedData.sensors != null)
        {
            sensors = loadedData.sensors;
            Debug.Log($"Loaded {sensors.Count} sensors from JSON.");
        }
        else
        {
            Debug.LogError("Failed to parse sensor JSON.");
            sensors = new List<SensorData>();
        }
    }

    public SensorData GetSensorById(string id)
    {
        return sensors.Find(sensor => sensor.id == id);
    }

    public void AddSensor(SensorData newSensor)
    {
        sensors.Add(newSensor);
        SaveSensorsToJson();
    }

    private void SaveSensorsToJson()
    {
        SensorDataList dataList = new SensorDataList
        {
            sensors = sensors
        };

        string json = JsonUtility.ToJson(dataList, true);
        File.WriteAllText(FilePath, json);
        Debug.Log("Saved sensors to JSON.");
    }
}
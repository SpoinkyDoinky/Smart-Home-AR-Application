using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class MockImonnitSensorService : ISensorDataService
{
    private readonly string filePath;

    public MockImonnitSensorService()
    {
        filePath = Path.Combine(Application.streamingAssetsPath, "mockImonnitSensors.json");
    }

    public List<SensorData> LoadSensors()
    {
        if (!File.Exists(filePath))
        {
            Debug.LogError($"Mock iMonnit sensor file not found: {filePath}");
            return new List<SensorData>();
        }

        string json = File.ReadAllText(filePath);
        SensorDataList loadedData = JsonUtility.FromJson<SensorDataList>(json);

        if (loadedData == null || loadedData.sensors == null)
        {
            Debug.LogError("Failed to parse mock iMonnit sensor data.");
            return new List<SensorData>();
        }

        Debug.Log($"Loaded {loadedData.sensors.Count} mock iMonnit sensors.");
        return loadedData.sensors;
    }
}
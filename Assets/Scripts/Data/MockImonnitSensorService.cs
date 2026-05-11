using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Loads representative/mock iMonnit-style sensor data from a JSON file.
/// 
/// This service is useful for testing and demonstration when live iMonnit API
/// access is unavailable. It keeps the rest of the application working with the
/// same SensorData model that a future iMonnit API implementation would use.
/// </summary>
public class MockImonnitSensorService : ISensorDataService
{
    // Path to the mock sensor JSON file inside Unity's StreamingAssets folder.
    private readonly string filePath;

    public MockImonnitSensorService()
    {
        filePath = Path.Combine(
            Application.streamingAssetsPath,
            "mockImonnitSensors.json"
        );
    }

    /// <summary>
    /// Loads mock sensor records from the JSON file and converts them into the
    /// application's internal SensorData list.
    /// </summary>
    public List<SensorData> LoadSensors()
    {
        if (!File.Exists(filePath))
        {
            Debug.LogError($"Mock iMonnit sensor file not found: {filePath}");
            return new List<SensorData>();
        }

        string json = File.ReadAllText(filePath);

        SensorDataList loadedData =
            JsonUtility.FromJson<SensorDataList>(json);

        if (loadedData == null || loadedData.sensors == null)
        {
            Debug.LogError("Failed to parse mock iMonnit sensor data.");
            return new List<SensorData>();
        }

        Debug.Log($"Loaded {loadedData.sensors.Count} mock iMonnit sensors.");

        return loadedData.sensors;
    }
}
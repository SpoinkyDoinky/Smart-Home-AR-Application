using System;
using UnityEngine;

/// <summary>
/// Represents a single sensor record used by the application.
/// 
/// This class is intentionally independent from the specific data source.
/// At the moment, SensorData can be filled using representative/mock iMonnit data.
/// In future work, the same class can be populated from the real iMonnit API.
/// </summary>
[Serializable]
public class SensorData
{
    [Header("Core Sensor Data")]

    // Unique identifier for the sensor.
    // This is used when binding a placed marker to a specific sensor.
    public string sensorId;

    // Human-readable sensor name shown in the UI.
    public string sensorName;

    // Type/category of the sensor, such as temperature, humidity, or air quality.
    public string sensorType;

    // Location description for the sensor, such as living room or kitchen.
    public string sensorLocation;

    [Header("Live Reading")]

    // Current or representative sensor reading.
    public float sensorValue;

    // Unit displayed alongside the value, such as °C, %, or AQI.
    public string sensorUnit;

    [Header("Optional Metadata")]

    // Timestamp for when this reading was last updated.
    // This is useful for future live API integration.
    public DateTime lastUpdated;

    // Compatibility aliases for older scripts.
    // These properties allow earlier versions of the project to keep working
    // even if they used shorter field names such as id, name, or value.
    public string id
    {
        get => sensorId;
        set => sensorId = value;
    }

    public string name
    {
        get => sensorName;
        set => sensorName = value;
    }

    public string type
    {
        get => sensorType;
        set => sensorType = value;
    }

    public string location
    {
        get => sensorLocation;
        set => sensorLocation = value;
    }

    public string locationName
    {
        get => sensorLocation;
        set => sensorLocation = value;
    }

    public string sensorLocationName
    {
        get => sensorLocation;
        set => sensorLocation = value;
    }

    public float value
    {
        get => sensorValue;
        set => sensorValue = value;
    }

    public float currentValue
    {
        get => sensorValue;
        set => sensorValue = value;
    }

    public string unit
    {
        get => sensorUnit;
        set => sensorUnit = value;
    }

    /// <summary>
    /// Default constructor used by Unity and JSON deserialisation.
    /// </summary>
    public SensorData()
    {
        lastUpdated = DateTime.Now;
    }

    /// <summary>
    /// Convenience constructor for creating sensor records in code.
    /// </summary>
    public SensorData(
        string id,
        string name,
        string type,
        string location,
        float value,
        string unit
    )
    {
        sensorId = id;
        sensorName = name;
        sensorType = type;
        sensorLocation = location;
        sensorValue = value;
        sensorUnit = unit;
        lastUpdated = DateTime.Now;
    }

    /// <summary>
    /// Returns the best available display name for the sensor.
    /// Falls back to the sensor ID if no name is available.
    /// </summary>
    public string GetDisplayName()
    {
        return string.IsNullOrWhiteSpace(sensorName) ? sensorId : sensorName;
    }

    /// <summary>
    /// Formats the sensor reading for display in the UI.
    /// </summary>
    public string GetDisplayValue()
    {
        return $"{sensorValue:0.0} {sensorUnit}";
    }

    /// <summary>
    /// Returns a compact summary used in sensor lists and previews.
    /// </summary>
    public string GetSummary()
    {
        return $"{sensorType} • {GetDisplayValue()} • {sensorLocation}";
    }
}
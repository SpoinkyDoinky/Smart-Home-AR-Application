using System;
using UnityEngine;

[Serializable]
public class SensorData
{
    [Header("Core Sensor Data")]
    public string sensorId;
    public string sensorName;
    public string sensorType;
    public string sensorLocation;

    [Header("Live Reading")]
    public float sensorValue;
    public string sensorUnit;

    [Header("Optional Metadata")]
    public DateTime lastUpdated;

    // Compatibility aliases for older scripts.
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

    public SensorData()
    {
        lastUpdated = DateTime.Now;
    }

    public SensorData(string id, string name, string type, string location, float value, string unit)
    {
        sensorId = id;
        sensorName = name;
        sensorType = type;
        sensorLocation = location;
        sensorValue = value;
        sensorUnit = unit;
        lastUpdated = DateTime.Now;
    }

    public string GetDisplayName()
    {
        return string.IsNullOrWhiteSpace(sensorName) ? sensorId : sensorName;
    }

    public string GetDisplayValue()
    {
        return $"{sensorValue:0.0} {sensorUnit}";
    }

    public string GetSummary()
    {
        return $"{sensorType} • {GetDisplayValue()} • {sensorLocation}";
    }
}
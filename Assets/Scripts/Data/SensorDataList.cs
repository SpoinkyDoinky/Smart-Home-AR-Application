using System;
using System.Collections.Generic;

/// <summary>
/// Wrapper class used for loading multiple sensor records from JSON.
/// 
/// Unity's JsonUtility works best when serialising/deserialising an object with
/// named fields, rather than a raw top-level List. This class wraps the list of
/// SensorData objects used by the mock iMonnit sensor data.
/// </summary>
[Serializable]
public class SensorDataList
{
    /// <summary>
    /// List of available sensors loaded into the application.
    /// </summary>
    public List<SensorData> sensors;
}
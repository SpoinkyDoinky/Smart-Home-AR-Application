using System.Collections.Generic;

/// <summary>
/// Defines a simple contract for classes that can load sensor data.
/// 
/// This interface allows the application to separate the source of sensor data
/// from the rest of the system. For example, one implementation could load mock
/// sensor data for testing, while another could load real sensor data from the
/// iMonnit API in future work.
/// </summary>
public interface ISensorDataService
{
    /// <summary>
    /// Loads and returns the available sensors.
    /// </summary>
    List<SensorData> LoadSensors();
}
using System;
using System.Collections.Generic;

/// <summary>
/// Wrapper class used for saving and loading multiple placed sensor bindings as JSON.
/// 
/// Unity's JsonUtility works best when serialising an object with fields, rather
/// than a raw top-level List. This class provides that wrapper around the list of
/// saved marker-to-sensor bindings.
/// </summary>
[Serializable]
public class PlacedSensorBindingList
{
    /// <summary>
    /// All saved sensor marker bindings.
    /// </summary>
    public List<PlacedSensorBinding> bindings;
}
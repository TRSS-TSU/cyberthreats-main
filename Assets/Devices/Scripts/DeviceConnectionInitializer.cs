using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Defines a connection from one device to a list of targets.
/// </summary>
[System.Serializable]
public class DeviceConnection
{
    public DeviceBase source;
    public List<DeviceBase> targets;
}

/// <summary>
/// This MonoBehaviour assigns those connections at runtime.
/// </summary>
public class DeviceConnectionInitializer : MonoBehaviour
{
    [Header("Define direct connections between devices")]
    public List<DeviceConnection> connectionList = new();

    [Tooltip("If enabled, each connection will be reciprocated back to the source.")]
    public bool enforceBidirectional = true;

    void Awake()
    {
        foreach (var connection in connectionList)
        {
            if (connection.source == null) continue;

            foreach (var target in connection.targets)
            {
                if (target == null || target == connection.source) continue;

                if (!connection.source.connectedDevices.Contains(target))
                    connection.source.connectedDevices.Add(target);

                if (enforceBidirectional && !target.connectedDevices.Contains(connection.source))
                    target.connectedDevices.Add(connection.source);
            }
        }
    }
}

using UnityEngine;
using Unity.Netcode;

public class NetworkGameManager : NetworkBehaviour
{
    public static NetworkGameManager Instance { get; private set; }

    public static event System.Action OnGameManagerSpawned;


    public NetworkVariable<float> NetworkHealth = new NetworkVariable<float>(
        100f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        OnGameManagerSpawned?.Invoke();
        if (IsServer)
        {
            RecalculateNetworkHealth();
        }
    }

    public void RecalculateNetworkHealth()
    {
        if (!IsServer) return;

        DeviceBase[] allDevices = FindObjectsByType<DeviceBase>(FindObjectsSortMode.None);
        if (allDevices.Length == 0)
        {
            NetworkHealth.Value = 100f;
            return;
        }

        float total = 0f;
        foreach (var device in allDevices)
        {
            total += device.CurrentHealth.Value;
        }

        float avgHealth = total / allDevices.Length;
        NetworkHealth.Value = avgHealth;
    }

}


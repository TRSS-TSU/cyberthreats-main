using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class SuspicionManager : NetworkBehaviour
{
    public static SuspicionManager Instance;

    private Dictionary<ulong, int> suspicionLevels = new(); // clientId -> suspicion
    private Dictionary<ulong, NetworkObject> playerObjects = new();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            Debug.Log("🟢 SuspicionManager: Server is active. Listening for client connections.");
            NetworkManager.OnClientConnectedCallback += OnClientConnected;
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        suspicionLevels[clientId] = 0;

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            var playerObj = client.PlayerObject;
            playerObjects[clientId] = playerObj;
            Debug.Log($"✅ SuspicionManager: Registered player {clientId}");
        }
        else
        {
            Debug.LogWarning($"⚠️ SuspicionManager: Could not register player {clientId}, PlayerObject not found.");
        }
    }

    public void RegisterPlayer(ulong clientId, NetworkObject obj)
    {
        if (!suspicionLevels.ContainsKey(clientId))
        {
            suspicionLevels[clientId] = 0;
            playerObjects[clientId] = obj;

            Debug.Log($"✅ SuspicionManager: Registered player {clientId} via SuspicionTracker");
        }
        else
        {
            Debug.Log($"🔁 SuspicionManager: Player {clientId} already registered.");
        }
    }


    [ServerRpc(RequireOwnership = false)]
    public void RequestAddSuspicionServerRpc(ulong targetClientId, int amount)
    {
        if (!suspicionLevels.ContainsKey(targetClientId))
        {
            Debug.LogWarning($"⚠️ SuspicionManager: Attempted to add suspicion to unregistered client {targetClientId}");
            return;
        }

        suspicionLevels[targetClientId] = Mathf.Clamp(suspicionLevels[targetClientId] + amount, 0, 100);
        int current = suspicionLevels[targetClientId];

        Debug.Log($"📈 SuspicionManager: Added {amount} suspicion to client {targetClientId}. New total: {current}");

        // Send update to all clients so everyone updates the suspicious player's visual
        UpdateSuspicionClientRpc(targetClientId, current);
    }


    [ClientRpc]
    private void UpdateSuspicionClientRpc(ulong targetClientId, int newSuspicion)
    {
        // Find the SuspicionTracker of the player whose suspicion changed
        var allTrackers = Object.FindObjectsByType<SuspicionTracker>(FindObjectsSortMode.None);
        foreach (var tracker in allTrackers)
        {
            if (tracker.OwnerClientId == targetClientId)
            {
                tracker.UpdateLocalSuspicionVisual(newSuspicion);
                break;
            }
        }
    }


}



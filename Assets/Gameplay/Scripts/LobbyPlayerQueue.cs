using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class LobbyPlayerQueue : MonoBehaviour
{
    [Tooltip("Name of the scene where player prefabs should be spawned")]
    public string gameSceneName = "MultiplayerScene";

    [Tooltip("Prefab to spawn for each player once the game begins")]
    public GameObject playerPrefab;

    // Track client IDs who joined before the game scene
    private readonly HashSet<ulong> queuedClientIds = new();

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);

        if (NetworkManager.Singleton == null)
        {
            return;
        }

        // Disable automatic spawning
        NetworkManager.Singleton.NetworkConfig.PlayerPrefab = null;

        // Record all clients who connect before game scene loads
        NetworkManager.Singleton.OnClientConnectedCallback += clientId =>
        {
            if (SceneManager.GetActiveScene().name != gameSceneName)
            {
                queuedClientIds.Add(clientId);
            }
        };

        // Called when a scene finishes loading for each client
        NetworkManager.Singleton.SceneManager.OnLoadComplete += (clientId, sceneName, loadMode) =>
        {

            if (!NetworkManager.Singleton.IsServer) return;
            if (sceneName != gameSceneName) return;

            if (queuedClientIds.Contains(clientId))
            {
                SpawnPlayerForClient(clientId);
                queuedClientIds.Remove(clientId);
            }
        };
    }

    private void SpawnPlayerForClient(ulong clientId)
    {
        if (playerPrefab == null)
        {
            Debug.LogError("❌ Cannot spawn player: playerPrefab is not assigned.");
            return;
        }

        Vector3 spawnPos = GetSpawnPointFor(clientId);
        GameObject playerObj = Instantiate(playerPrefab, spawnPos, Quaternion.identity);

        NetworkObject netObj = playerObj.GetComponent<NetworkObject>();
        if (netObj == null)
        {
            Debug.LogError("❌ playerPrefab is missing a NetworkObject component.");
            Destroy(playerObj);
            return;
        }

        netObj.SpawnAsPlayerObject(clientId, true);
    }

    private Vector3 GetSpawnPointFor(ulong clientId)
    {
        // Customize this as needed — currently spawns all at Vector3.zero
        return Vector3.zero;
    }
}

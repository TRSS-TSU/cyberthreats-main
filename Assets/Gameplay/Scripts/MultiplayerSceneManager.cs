using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;


public class MultiplayerSceneManager : NetworkBehaviour

{
    public GameObject playerPrefab; // Assign this in the Inspector

    public Transform[] spawnPoints;  // Assign this in Inspector
    private Dictionary<ulong, int> assignedSpawns = new Dictionary<ulong, int>();

    public GameObject computerCanvasPrefab; // assign in inspector




    private void Start()
    {
        if (playerPrefab == null)
        {
            return;
        }

        if (NetworkManager.Singleton == null)
        {
            return;
        }

        if (NetworkManager.Singleton.IsHost || NetworkManager.Singleton.IsServer)
        {
            SpawnPlayer();
            StartCoroutine(AssignRolesAfterDelay());
        }

        // ONLY subscribe — do not unsubscribe here
        NetworkManager.Singleton.SceneManager.OnLoadComplete += OnSceneLoaded;
    }


    private void SpawnPlayer()
    {
        GameObject playerInstance = Instantiate(playerPrefab);

        if (spawnPoints.Length > 0)
        {
            playerInstance.transform.position = spawnPoints[0].position;
            assignedSpawns[NetworkManager.Singleton.LocalClientId] = 0;
        }

        NetworkObject networkObject = playerInstance.GetComponent<NetworkObject>();
        if (networkObject == null)
        {
            Destroy(playerInstance);
            return;
        }
        networkObject.Spawn();
    }



    private IEnumerator AssignRolesAfterDelay()
    {
        yield return new WaitForSeconds(2f); // Give time for all players to spawn

        List<ulong> clientIds = new List<ulong>(NetworkManager.Singleton.ConnectedClientsIds);
        List<RoleType> rolePool = new List<RoleType>
        {
            RoleType.Attacker,
            RoleType.Defender,

        };

        for (int i = 0; i < clientIds.Count; i++)
        {
            if (rolePool.Count == 0) break;

            if (i % rolePool.Count == 0)
            {
                Shuffle(rolePool);
            }

            RoleType role = rolePool[i % rolePool.Count];

            foreach (var netObj in NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
            {
                var playerRole = netObj.GetComponent<PlayerRole>();
                if (playerRole != null && playerRole.OwnerClientId == clientIds[i])
                {
                    playerRole.AssignedRole.Value = role;
                    break;
                }
            }
        }
        yield return new WaitForSeconds(1f); // Wait a frame for NetworkVariables to sync
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void OnSceneLoaded(ulong clientId, string sceneName, LoadSceneMode mode)
    {
        if (!IsServer || sceneName != "MultiplayerScene") return;

        // Skip host — already assigned below in SpawnPlayer()
        if (clientId == NetworkManager.Singleton.LocalClientId && IsHost) return;

        int spawnIndex = assignedSpawns.Count;
        if (spawnIndex >= spawnPoints.Length)
        {
            return;
        }

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            if (client.PlayerObject == null || client.PlayerObject.gameObject == null)
            {
                return;
            }

            GameObject playerObj = client.PlayerObject.gameObject;
            playerObj.transform.position = spawnPoints[spawnIndex].position;
            assignedSpawns[clientId] = spawnIndex;
        }
        else
        {
            Debug.LogWarning($"[SpawnManager] Could not find client entry for {clientId}");
        }

    }

    public void AssignSpawnPositionForClient(ulong clientId)
    {
        int spawnIndex = assignedSpawns.Count;
        if (spawnIndex >= spawnPoints.Length)
        {
            return;
        }

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            GameObject playerObj = client.PlayerObject.gameObject;
            Vector3 spawnPos = spawnPoints[spawnIndex].position;

            playerObj.transform.position = spawnPos;
            assignedSpawns[clientId] = spawnIndex;

            // Also tell the client to correct the position
            var controller = playerObj.GetComponent<CharacterControllerV1>();
            if (controller != null)
            {
                controller.SetSpawnPositionClientRpc(spawnPos);
            }
        }
    }


}

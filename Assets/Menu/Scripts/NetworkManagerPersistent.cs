using UnityEngine;
using Unity.Netcode;

public class NetworkManagerPersistent : MonoBehaviour
{
    void Awake()
    {
        // Prevent the NetworkManager from being destroyed on scene load
        if (NetworkManager.Singleton != null)
        {
            DontDestroyOnLoad(NetworkManager.Singleton.gameObject);
        }
    }
}


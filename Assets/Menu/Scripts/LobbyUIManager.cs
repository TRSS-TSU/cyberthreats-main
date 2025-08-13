using UnityEngine;
using Unity.Netcode;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class LobbyUIManager : MonoBehaviour
{
    public TMP_Text clientCountText;
    public TMP_Text hostIPAddressText;
    public Button returnToMainMenuButton;
    public Button startSessionButton;
    public bool requireMinimumPlayers = true;

    private void Start()
    {
        hostIPAddressText.text = "IP Address: " + GetLocalIPAddress();

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

        returnToMainMenuButton.onClick.AddListener(ReturnToMainMenu);
        startSessionButton.onClick.AddListener(StartSession);

        startSessionButton.gameObject.SetActive(NetworkManager.Singleton.IsHost);
        startSessionButton.interactable = false;
        if (!requireMinimumPlayers)
        {
            startSessionButton.interactable = true;
        }
    }

    private void Update()
    {
        UpdateClientCount();
    }

    private void OnClientConnected(ulong clientId)
    {
        UpdateClientCount();

        if (NetworkManager.Singleton.IsHost)
        {
            CheckAllClientsConnected();
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        UpdateClientCount();

        if (NetworkManager.Singleton.IsHost)
        {
            CheckAllClientsConnected();
        }

        // Only run this on clients
        if (!NetworkManager.Singleton.IsHost)
        {
            if (clientId == NetworkManager.ServerClientId)
            {
                SceneManager.LoadScene("Main Menu");
            }
            else
            {
                Debug.Log("A peer client disconnected.");
            }
        }
    }



    private void UpdateClientCount()
    {
        int clientCount = NetworkManager.Singleton.ConnectedClientsList.Count;
        clientCountText.text = "Players: " + clientCount;
    }

    private void CheckAllClientsConnected()
    {
        if (!NetworkManager.Singleton.IsHost) return;

        int clientCount = NetworkManager.Singleton.ConnectedClientsList.Count;

        // Enable the start button when there are enough clients
        if (clientCount >= 2)
        {
            startSessionButton.interactable = true;
        }
        else
        {
            startSessionButton.interactable = false;
        }
    }

    public void StartSession()
    {
        if (NetworkManager.Singleton.IsHost)
        {
            NetworkManager.Singleton.SceneManager.LoadScene("MultiplayerScene", LoadSceneMode.Single);
        }

    }

    public void ReturnToMainMenu()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            Destroy(NetworkManager.Singleton.gameObject);
        }
        SceneManager.LoadScene("Main Menu");
    }

    private string GetLocalIPAddress()
    {
        string localIP = "";
        foreach (var address in System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName()))
        {
            if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                localIP = address.ToString();
                break;
            }
        }
        return localIP;
    }
}



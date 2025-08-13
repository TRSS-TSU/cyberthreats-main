using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine.SceneManagement;
using TMPro;
using System.Net;
using System.Net.Sockets;
using System.Collections;
using System.Collections.Generic;

public class MainMenuUIManager : MonoBehaviour
{
    public Button hostButton;
    public Button joinButton;
    public TMP_InputField ipInputField; // Use TMP_InputField instead of InputField
    public TextMeshProUGUI errorMessageText; // Text component to display error messages
    public TMP_InputField nameInputField;
    public TMP_Dropdown colorDropdown;

    public GameObject networkManagerPrefab; // Reference to the NetworkManager prefab

    void Start()
    {
        StartCoroutine(InitializeNetworkAndUI());

    }

    private Color GetSelectedColorFromDropdown()
    {
        switch (colorDropdown.value)
        {
            case 0: return Color.white;
            case 1: return Color.green;
            case 2: return Color.cyan;
            case 3: return Color.yellow;
            case 4: return Color.white;
            default: return Color.white;
        }
    }

    private void PopulateColorDropdown()
    {
        if (colorDropdown == null) return;

        colorDropdown.ClearOptions();

        var options = new List<TMP_Dropdown.OptionData>
    {
        new TMP_Dropdown.OptionData("Select a color"),
        new TMP_Dropdown.OptionData("Green"),
        new TMP_Dropdown.OptionData("Cyan"),
        new TMP_Dropdown.OptionData("Yellow"),
        new TMP_Dropdown.OptionData("White")
    };

        colorDropdown.AddOptions(options);

        colorDropdown.value = -1;  // No option selected
        colorDropdown.captionText.text = "Select a color";
    }

    private IEnumerator InitializeNetworkAndUI()
    {


        if (NetworkManager.Singleton != null)
        {
            Destroy(NetworkManager.Singleton.gameObject);
            yield return null; // Wait for destruction
        }

        // Create new NetworkManager instance
        if (networkManagerPrefab != null)
        {
            GameObject networkManagerObject = Instantiate(networkManagerPrefab);
            DontDestroyOnLoad(networkManagerObject);
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;


            // 🔁 Wait one frame for NetworkManager.Singleton to be assigned
            yield return null;
        }
        else
        {
            yield break;
        }

        if (NetworkManager.Singleton == null)
        {
            yield break;
        }

        PopulateColorDropdown();

        if (nameInputField != null && !string.IsNullOrWhiteSpace(nameInputField.text))
        {
            PlayerInfo.PlayerName = nameInputField.text.Trim();
        }
        else
        {
            PlayerInfo.PlayerName = "Player";
        }

        PlayerInfo.PlayerName = nameInputField.text.Trim();
        PlayerInfo.SelectedColor = GetSelectedColorFromDropdown();

        // Safe to hook up UI now
        hostButton.onClick.AddListener(StartHost);
        joinButton.onClick.AddListener(JoinGame);
        nameInputField.onValueChanged.AddListener(delegate { ValidateUserInput(); });
        colorDropdown.onValueChanged.AddListener(delegate { ValidateUserInput(); });
        ValidateUserInput();
    }

    void ValidateUserInput()
    {
        bool isNameEntered = !string.IsNullOrWhiteSpace(nameInputField.text);
        bool isColorSelected = colorDropdown.value != 0; // assuming 0 is default like "Select a color"

        bool enableButtons = isNameEntered && isColorSelected;

        hostButton.interactable = enableButtons;
        joinButton.interactable = enableButtons;
    }

    void StartHost()
    {
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.IsListening)
            return;

        // Read fresh input values just before starting
        PlayerInfo.PlayerName = (nameInputField != null && !string.IsNullOrWhiteSpace(nameInputField.text)) ? nameInputField.text.Trim() : "Player";
        PlayerInfo.SelectedColor = GetSelectedColorFromDropdown();

        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.ConnectionData.Address = GetLocalIPAddress();
        transport.ConnectionData.Port = 7777;
        NetworkManager.Singleton.StartHost();

        SceneManager.LoadScene("Lobby");
    }

    void JoinGame()
    {
        PlayerInfo.PlayerName = (nameInputField != null && !string.IsNullOrWhiteSpace(nameInputField.text)) ? nameInputField.text.Trim() : "Player";
        PlayerInfo.SelectedColor = GetSelectedColorFromDropdown();

        string ipAddress = ipInputField.text.Trim();

        if (!string.IsNullOrEmpty(ipAddress))
        {
            if (IsValidIPAddress(ipAddress))
            {
                UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                if (transport == null)
                {
                    Debug.LogError("❌ UnityTransport not found on NetworkManager. Cannot connect.");
                    ShowErrorMessage("Transport layer missing!");
                    return;
                }
                transport.ConnectionData.Address = ipAddress;
                transport.ConnectionData.Port = 7777;
                NetworkManager.Singleton.StartClient();
            }
            else
            {
                ShowErrorMessage("Invalid IP Address!");
            }
        }
        else
        {
            ShowErrorMessage("IP Address is empty!");
        }
    }


    // Callback when the client connects
    private void OnClientConnected(ulong clientId)
    {
        Debug.Log($"[MainMenu] Client {clientId} connected.");
        // Do nothing — the host controls scene loading.
    }



    // Callback when the client disconnects (handles errors during connection)
    private void OnClientDisconnected(ulong clientId)
    {
        ShowErrorMessage("Failed to connect to the host. Please check the IP address and try again.");

        // Optionally, reload the main menu scene after a failure
        ReloadMainMenu();
    }

    // Method to validate IP address format
    private bool IsValidIPAddress(string ipAddress)
    {
        // Try parsing the IP address
        return System.Net.IPAddress.TryParse(ipAddress, out _);
    }

    // Method to display error messages on screen
    private void ShowErrorMessage(string message)
    {
        if (errorMessageText != null)
        {
            errorMessageText.text = message;
        }
        else
        {
            Debug.LogError(message);
        }
    }

    // Method to reload the main menu scene
    private void ReloadMainMenu()
    {
        // Reload the main menu scene
        SceneManager.LoadScene("Main Menu");
    }

    public void ResetNetworkAndReloadScene()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }


    string GetLocalIPAddress()
    {
        string localIP = ""; //using local for local testing can/will change later

        foreach (var address in Dns.GetHostAddresses(Dns.GetHostName()))
        {
            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                localIP = address.ToString();
                break;
            }
        }
        return localIP;
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Stop play mode in the editor
#else
            Application.Quit(); // Close the application in a build
#endif
    }

}




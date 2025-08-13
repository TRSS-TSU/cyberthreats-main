using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using TMPro;
using Unity.Collections;

public class RedFlagDetector : NetworkBehaviour
{
	[Header("UI References")]
	public Button redFlagButton;
	public Button closeButton;
	public Image buttonImage;
	public GameObject playerListPanel;
	public Transform playerListContainer;
	public GameObject playerEntryTemplate;

	[Header("Visual Settings")]
	[SerializeField] private Color activeColor = Color.red;
	[SerializeField] private Color inactiveColor = new Color(1f, 0f, 0f, 0.5f);

	[Header("Flag Settings")]
	[SerializeField] private int maxFlags = 1;
	private int flagsUsed = 0;

	private List<ulong> playerClientIds = new();

	private void Awake()
	{
		redFlagButton.onClick.AddListener(OpenPlayerList);
		closeButton.onClick.AddListener(ClosePlayerList);
		playerListPanel.SetActive(false);
	}

	public override void OnNetworkSpawn()
	{
		if (IsOwner)
		{
			SetFlagActive(true);
		}

		if (IsServer)
		{
			NetworkManager.Singleton.OnClientConnectedCallback += OnClientListChanged;
			NetworkManager.Singleton.OnClientDisconnectCallback += OnClientListChanged;
		}
	}

	public override void OnDestroy()
	{
		base.OnDestroy();

		if (NetworkManager.Singleton != null && IsServer)
		{
			NetworkManager.Singleton.OnClientConnectedCallback -= OnClientListChanged;
			NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientListChanged;
		}
	}

	private void OnClientListChanged(ulong _)
	{
		// Optional: refresh list if needed
	}

	private void SetFlagActive(bool isActive)
	{
		redFlagButton.interactable = isActive;
		if (buttonImage != null)
		{
			buttonImage.color = isActive ? activeColor : inactiveColor;
		}
	}

	private void OpenPlayerList()
	{
		Debug.Log("Red flag clicked!");

		if (flagsUsed >= maxFlags)
		{
			Debug.Log("Flag limit reached.");
			return;
		}

		Debug.Log("Requesting player list from server in 0.5s...");
		Invoke(nameof(DelayedRequestPlayerList), 0.5f); // Wait half a second
	}

	private void ClosePlayerList()
	{
		Debug.Log("Player closed the red flag panel.");

		// Optional: clear any entries (except the template)
		foreach (Transform child in playerListContainer)
		{
			if (child.gameObject != playerEntryTemplate)
			{
				Destroy(child.gameObject);
			}
		}

		playerClientIds.Clear();
		playerListPanel.SetActive(false);
	}


	private void DelayedRequestPlayerList()
	{
		Debug.Log("Sending ServerRpc: RequestPlayerList");
		RequestPlayerListServerRpc();
	}

	[ServerRpc]
	private void RequestPlayerListServerRpc(ServerRpcParams rpcParams = default)
	{
		Debug.Log($"Server received RequestPlayerList from client {rpcParams.Receive.SenderClientId}");

		List<FlaggablePlayer> flaggablePlayers = new();

		foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
		{
			ulong clientId = client.ClientId;

			if (clientId == rpcParams.Receive.SenderClientId)
			{
				Debug.Log($"Skipping sender client {clientId}");
				continue;
			}

			var playerObject = client.PlayerObject;

			if (playerObject == null && clientId == 0) // Manual find for host
			{
				Debug.LogWarning("Host PlayerObject is null — attempting manual find.");

				var allNetworkObjects = GameObject.FindObjectsByType<NetworkObject>(FindObjectsSortMode.None);
				playerObject = null;

				foreach (var obj in allNetworkObjects)
				{

					if (obj.OwnerClientId == 0)
					{
						var nameHandler = obj.GetComponentInChildren<PlayerNameHandler>();
						if (nameHandler != null)
						{
							playerObject = obj;
							Debug.Log($"Found host PlayerObject manually: {obj.name}");
							break;
						}
					}
				}

				if (playerObject == null)
				{
					Debug.LogError("Failed to find host PlayerObject manually!");
					continue;
				}
			}

			if (playerObject == null)
			{
				Debug.Log($"PlayerObject is null for client {clientId}, skipping");
				continue;
			}

			var playerNameHandler = playerObject.GetComponentInChildren<PlayerNameHandler>();
			if (playerNameHandler == null)
			{
				Debug.Log($"PlayerNameHandler is missing for client {clientId}, skipping");
				continue;
			}

			string playerName = playerNameHandler.GetPlayerName();
			Debug.Log($"Adding player {playerName} (ClientId: {clientId}) to flaggable list.");

			flaggablePlayers.Add(new FlaggablePlayer
			{
				ClientId = clientId,
				PlayerName = playerName
			});
		}

		Debug.Log($"Server sending back list of {flaggablePlayers.Count} players to client {rpcParams.Receive.SenderClientId}");

		var clientRpcParams = new ClientRpcParams
		{
			Send = new ClientRpcSendParams
			{
				TargetClientIds = new[] { rpcParams.Receive.SenderClientId }
			}
		};

		SendPlayerListClientRpc(flaggablePlayers.ToArray(), clientRpcParams);
	}

	[ClientRpc]
	private void SendPlayerListClientRpc(FlaggablePlayer[] players, ClientRpcParams clientRpcParams = default)
	{
		Debug.Log($"ClientRpc received with {players.Length} players.");

		playerClientIds.Clear();

		// Clear existing entries except the template
		foreach (Transform child in playerListContainer)
		{
			if (child.gameObject != playerEntryTemplate)
			{
				Destroy(child.gameObject);
			}
		}

		foreach (var player in players)
		{
			Debug.Log($"Adding player UI entry for {player.PlayerName.ToString()} (ClientId: {player.ClientId})");

			playerClientIds.Add(player.ClientId);

			GameObject entry = Instantiate(playerEntryTemplate, playerListContainer, false);
			entry.SetActive(true);

			TMP_Text nameText = entry.GetComponentInChildren<TMP_Text>();
			if (nameText != null)
			{
				nameText.text = player.PlayerName.ToString();
			}

			Button entryButton = entry.GetComponentInChildren<Button>();
			ulong capturedId = player.ClientId;
			if (entryButton != null)
			{
				entryButton.onClick.AddListener(() => OnPlayerSelected(capturedId));
			}
		}

		// Force Unity to update layout after all entries are added
		Canvas.ForceUpdateCanvases();
		LayoutRebuilder.ForceRebuildLayoutImmediate(playerListContainer.GetComponent<RectTransform>());

		SetFlagActive(flagsUsed < maxFlags);
		playerListPanel.SetActive(playerClientIds.Count > 0);
	}




	private void OnPlayerSelected(ulong targetClientId)
	{
		if (flagsUsed >= maxFlags)
			return;

		if (SuspicionManager.Instance != null)
		{
			SuspicionManager.Instance.RequestAddSuspicionServerRpc(targetClientId, 40);
		}

		flagsUsed++;
		playerListPanel.SetActive(false);
		SetFlagActive(false);
	}

	private void Start()
	{
		Debug.Log($"IsOwner: {IsOwner}, ClientId: {NetworkManager.Singleton.LocalClientId}");
		if (IsOwner)
		{
			SetFlagActive(flagsUsed < maxFlags);
		}
	}

	public struct FlaggablePlayer : INetworkSerializable
	{
		public ulong ClientId;
		public FixedString64Bytes PlayerName;

		public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
		{
			serializer.SerializeValue(ref ClientId);
			serializer.SerializeValue(ref PlayerName);
		}
	}
}



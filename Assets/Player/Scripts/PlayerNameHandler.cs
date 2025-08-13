using UnityEngine;
using Unity.Netcode;
using TMPro;
using Unity.Collections; // For FixedString128Bytes

public class PlayerNameHandler : NetworkBehaviour
{
	[SerializeField] private TMP_Text nameLabel; // Assign the TextMeshProUGUI component in inspector

	private NetworkVariable<FixedString128Bytes> playerName = new NetworkVariable<FixedString128Bytes>(
		new FixedString128Bytes(""),
		NetworkVariableReadPermission.Everyone,
		NetworkVariableWritePermission.Server
	);

	public override void OnNetworkSpawn()
	{
		playerName.OnValueChanged += OnNameChanged;

		if (IsOwner && IsClient)
		{
			// Set initial name from PlayerInfo on the server
			SetNameServerRpc(PlayerInfo.PlayerName);
		}

		// Apply initial name
		nameLabel.text = playerName.Value.ToString();
	}

	[ServerRpc]
	private void SetNameServerRpc(string name)
	{
		playerName.Value = new FixedString128Bytes(name);
	}

	private void OnNameChanged(FixedString128Bytes oldName, FixedString128Bytes newName)
	{
		nameLabel.text = newName.ToString();
	}

	public string GetPlayerName()
	{
		return nameLabel.text;
	}

}


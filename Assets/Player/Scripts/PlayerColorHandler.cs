using UnityEngine;
using Unity.Netcode;

public class PlayerColorHandler : NetworkBehaviour
{
	[SerializeField] private SpriteRenderer[] spriteRenderers; // Assign your sprite renderers in the inspector

	private NetworkVariable<Color> playerColor = new NetworkVariable<Color>(
		default,
		NetworkVariableReadPermission.Everyone,
		NetworkVariableWritePermission.Server
	);

	public override void OnNetworkSpawn()
	{
		playerColor.OnValueChanged += OnColorChanged;

		if (IsOwner && IsClient)
		{
			// Only the owning client sets the initial color using the value from main menu
			SetColorServerRpc(PlayerInfo.SelectedColor);
		}

		ApplyColor(playerColor.Value);
	}

	[ServerRpc]
	private void SetColorServerRpc(Color color)
	{
		playerColor.Value = color;
	}

	private void OnColorChanged(Color oldColor, Color newColor)
	{
		ApplyColor(newColor);
	}

	private void ApplyColor(Color color)
	{
		if (spriteRenderers == null) return;

		foreach (var sr in spriteRenderers)
		{
			if (sr != null && sr.material.HasProperty("_NewColor"))
			{
				sr.material.SetColor("_NewColor", color);
			}
		}
	}
}

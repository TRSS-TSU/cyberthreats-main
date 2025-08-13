using System;
using Unity.Netcode;
using UnityEngine;
using System.Collections;

public class SuspicionTracker : NetworkBehaviour
{
	[Header("Eye Icon")]
	public GameObject eyeIcon;
	public GameObject eliminatedIcon;
	private SpriteRenderer eyeRenderer;
	private SpriteRenderer eliminatedRenderer;
	private InteractButton interactButton;

	[Header("Suspicion Colors")]
	public Color watchedColor = new Color(1f, 1f, 0f, 0.3f);  // Faint yellow
	public Color lockedColor = new Color(1f, 0f, 0f, 1f);      // Red

	private int lastSuspicion = -1; // Track previous value for change detection

	private void Start()
	{
		if (eyeIcon != null)
		{
			eyeRenderer = eyeIcon.GetComponent<SpriteRenderer>();
			eyeIcon.SetActive(false); // Start hidden
			eliminatedRenderer = eliminatedIcon.GetComponent<SpriteRenderer>();
			eliminatedIcon.SetActive(false);
		}
		else
		{
			Debug.LogError("❌ SuspicionTracker: Eye icon GameObject is not assigned.");
		}

		interactButton = GetComponentInChildren<InteractButton>(true);
	}

	public bool isEliminated = false;

	public void UpdateLocalSuspicionVisual(int suspicion)
	{
		Debug.Log($"📥 UpdateLocalSuspicionVisual called on {gameObject.name} (IsOwner: {IsOwner}) with suspicion: {suspicion}");

		if (eyeRenderer == null || eliminatedRenderer == null)
		{
			Debug.LogWarning("⚠️ SuspicionTracker: SpriteRenderer(s) missing.");
			return;
		}

		if (suspicion == lastSuspicion)
			return;

		lastSuspicion = suspicion;

		// ✅ Elimination logic
		if (suspicion >= 100 && !isEliminated)
		{
			isEliminated = true;

			eliminatedIcon.SetActive(true);
			eliminatedRenderer.enabled = true;
			eliminatedRenderer.color = Color.red;
			eliminatedRenderer.sortingOrder = 100;
			eliminatedRenderer.sprite = eliminatedRenderer.sprite; // force refresh

			Debug.Log($"❌ X Activated on {gameObject.name} | Active: {eliminatedIcon.activeSelf}, " +
					  $"Enabled: {eliminatedRenderer.enabled}, Alpha: {eliminatedRenderer.color.a}, " +
					  $"Sprite: {(eliminatedRenderer.sprite != null ? eliminatedRenderer.sprite.name : "NULL")}");

			if (eyeIcon.activeSelf)
			{
				eyeIcon.SetActive(false);
				Debug.Log("👁️ Eye Hidden due to elimination.");
			}

			if (interactButton != null)
			{
				interactButton.ForceDisable();
				Debug.Log("🚫 Interact button disabled and dimmed due to elimination.");
			}
			else
			{
				Debug.LogWarning("⚠️ InteractButton not found during elimination.");
			}

			return; // Stop here — no more updates after elimination
		}

		if (isEliminated)
		{
			Debug.Log("❌ Already eliminated — skipping further visual updates.");
			return;
		}

		// Suspicion < 30: hide the eye
		if (suspicion < 30)
		{
			if (eyeIcon.activeSelf)
			{
				eyeIcon.SetActive(false);
				Debug.Log("👁️ Eye Hidden (suspicion < 30)");
			}
			return;
		}

		// Suspicion >= 30: show the eye
		if (!eyeIcon.activeSelf)
		{
			eyeIcon.SetActive(true);
			Debug.Log("👁️ Eye Shown (suspicion >= 30)");
		}

		// Set eye color
		if (IsOwner)
		{
			eyeRenderer.color = watchedColor;
			Debug.Log("🟡 (Owner) Eye Color Set to YELLOW (watched)");
		}
		else
		{
			if (suspicion >= 75)
			{
				eyeRenderer.color = lockedColor;
				Debug.Log("🔴 Eye Color Set to RED (suspicion >= 75)");
			}
			else
			{
				eyeRenderer.color = watchedColor;
				Debug.Log("🟡 Eye Color Set to YELLOW (30 <= suspicion < 75)");
			}
		}
	}



	public override void OnNetworkSpawn()
	{
		if (IsServer)
			StartCoroutine(WaitAndRegister());
	}

	private IEnumerator WaitAndRegister()
	{
		while (SuspicionManager.Instance == null)
		{
			yield return null; // Wait one frame
		}

		Debug.Log("✅ Registering with SuspicionManager");
		SuspicionManager.Instance.RegisterPlayer(OwnerClientId, NetworkObject);
	}

	[ClientRpc]
	public void UpdateVisualClientRpc(int suspicion)
	{
		UpdateLocalSuspicionVisual(suspicion);
	}

}





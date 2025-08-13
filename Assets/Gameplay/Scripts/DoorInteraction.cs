using UnityEngine;
using Unity.Netcode;

public class DoorInteraction : NetworkBehaviour, IInteractable // Implement IInteractable
{
    public GameObject door;

    private NetworkVariable<bool> isOpen = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private void Start()
    {
        isOpen.OnValueChanged += (oldValue, newValue) =>
        {
            door.SetActive(!newValue); // Update door visibility
        };
    }


    [ServerRpc(RequireOwnership = false)]
    public void ToggleDoorServerRpc()
    {
        isOpen.Value = !isOpen.Value;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            InteractButton playerButton = other.GetComponentInChildren<InteractButton>();
            if (playerButton != null)
            {
                playerButton.SetInteractable(true, this); // Use IInteractable for door
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            InteractButton playerButton = other.GetComponentInChildren<InteractButton>();
            if (playerButton != null)
            {
                playerButton.SetInteractable(false, null); // Disable interaction when player leaves
            }
        }
    }

    // Implement HandleInteraction from IInteractable
    public void HandleInteraction(GameObject playerObject)
    {

        if (IsServer)
        {
            isOpen.Value = !isOpen.Value;
        }
        else if (IsClient)
        {
            ToggleDoorServerRpc();
        }
    }
}















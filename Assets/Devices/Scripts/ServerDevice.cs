using UnityEngine;
using Unity.Netcode;


public class ServerDevice : DeviceBase, IInteractable
{

    public void HandleInteraction(GameObject playerObject)
    {
        var controller = playerObject.GetComponent<CharacterControllerV1>();
        if (controller == null || (!controller.IsOwner && !NetworkManager.Singleton.IsHost)) return;

        // 🛡️ BLOCK ATTACKER IF FIREWALL ACTIVE
        if (IsDevicePlayerAttacker(playerObject))
        {
            if (IsFirewallActive.Value)
            {
                if (!IsFirewallTimerActive.Value)
                {
                    var netObj = playerObject.GetComponent<NetworkObject>();
                    if (netObj != null)
                    {
                        var playerRef = new NetworkObjectReference(netObj);
                        RequestTriggerFirewallServerRpc(playerRef);
                    }
                    return;
                }

                if (IsFirewallTimerActive.Value)
                {
                    Debug.Log($"🧱 [Firewall] {name} access blocked for attacker {playerObject.name}.");
                    return;
                }
            }
        }

        if (IsDDoSActive.Value)
        {
            Debug.Log($"💥 [DDoS] {name} is under DDoS attack. Cannot interact.");
            ShowDDoSCanvasFromPrefab(ddoSCanvasPrefab);
            return;
        }


        controller.ShowServerCanvas(this);
        UpdateAntimalwareDefenseUI();
    }




    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (other.TryGetComponent(out InteractButton button))
        {
            button.SetInteractable(true, this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (other.TryGetComponent(out InteractButton button))
        {
            button.SetInteractable(false, null);
        }
    }
}

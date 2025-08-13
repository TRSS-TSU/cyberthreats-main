using UnityEngine;
using Unity.Netcode;

public class CardPlayHandler : MonoBehaviour
{
    private PlayerCardManager playerCardManager;
    private NearbyDeviceTracker nearbyDeviceTracker;

    private void Awake()
    {
        playerCardManager = GetComponent<PlayerCardManager>();
        nearbyDeviceTracker = GetComponentInParent<NearbyDeviceTracker>();
    }

    public void TryPlayCard(int selectedIndex)
    {
        CardInstance instance = playerCardManager.cardHandManager.Hand[selectedIndex];
        CardBase selectedCard = instance.GetCardBase();

        // 🎯 Handle PlayerHand-targeting cards (Trojan, Phishing, etc.)
        if ((selectedCard.targetTypes & TargetType.PlayerHand) != 0)
        {
            bool foundValidTarget = false;

            Vector2 origin = playerCardManager.transform.position;
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, 2f);

            foreach (var hit in hits)
            {
                if (hit.CompareTag("Player") && hit.gameObject != playerCardManager.gameObject)
                {
                    PlayerRole role = hit.GetComponent<PlayerRole>();
                    if (role != null && role.AssignedRole.Value == RoleType.Defender)
                    {
                        foundValidTarget = true;
                        if (selectedCard is TrojanCard trojanCard)
                        {
                            trojanCard.ApplyEffect(null, hit.gameObject, instance);
                        }
                        else if (selectedCard is PhishingCard phishingCard)
                        {
                            phishingCard.ApplyEffect(null, hit.gameObject, instance);
                        }
                        else
                        {
                            Debug.LogWarning($"❌ [CardPlayHandler] Unsupported PlayerHand-targeting card: {selectedCard.cardName}");
                        }
                        break;
                    }
                }
            }

            if (!foundValidTarget)
            {
                Debug.LogWarning("❌ [CardPlayHandler] No valid Defender in range for PlayerHand-targeting card.");
                playerCardManager.cardInventoryUI?.ShowError("No defender nearby!");
                return;
            }
            return;
        }

        // 🖥️ Default device-targeting behavior (Computer, Server, WAP)
        DeviceBase nearbyDevice = nearbyDeviceTracker.GetNearbyDevice();
        if (nearbyDevice == null)
        {
            Debug.LogWarning("⚠️ [CardPlayHandler] No nearby device found.");
            return;
        }

        NetworkObject netObj = nearbyDevice.GetComponent<NetworkObject>();
        if (netObj == null)
        {
            Debug.LogWarning("⚠️ [CardPlayHandler] Target device lacks NetworkObject.");
            return;
        }

        NetworkObjectReference netRef = new NetworkObjectReference(netObj);
        playerCardManager.UseCardByIdServerRpc(netRef, instance.instanceId);
    }

}

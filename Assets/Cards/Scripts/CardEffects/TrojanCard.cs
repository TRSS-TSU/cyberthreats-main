using UnityEngine;

[CreateAssetMenu(fileName = "TrojanCard", menuName = "Cards/Threats/Phishing")]
public class TrojanCard : CardBase
{
    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {
        if (sourcePlayer == null || cardInstance == null)
        {
            PlayerCardManager playerManager = sourcePlayer.GetComponent<PlayerCardManager>();
            playerManager.ApplyTrojanEffectServerRpc(cardInstance.instanceId);
            return;
        }
        else
        {
            Debug.LogWarning($"❌ [TrojanCard] Instance of '{cardName}' found in hand.");
        }
    }
}
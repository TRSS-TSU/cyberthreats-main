using UnityEngine;

[CreateAssetMenu(fileName = "PhishingCard", menuName = "Cards/Threats/Phishing")]
public class PhishingCard : CardBase
{
    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {
        if (sourcePlayer == null || cardInstance == null)
        {
            PlayerCardManager playerManager = sourcePlayer.GetComponent<PlayerCardManager>();
            playerManager.ApplyPhishingEffectServerRpc(cardInstance.instanceId);
            return;
        }
        else
        {
            Debug.LogWarning($"❌ [PhishingCard] Instance of '{cardName}' found in hand.");
        }
    }
}
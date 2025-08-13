using UnityEngine;

[CreateAssetMenu(fileName = "PatchingCard", menuName = "Cards/Defense/Patching")]
public class PatchingCard : CardBase
{
    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {

        if (targetDevice == null) return;
        var playerManager = sourcePlayer.GetComponent<PlayerCardManager>();
        if (playerManager != null)
        {
            // Compute which options are available (e.g., canHeal, canExtendTimer, canBoostDefense)
            bool canHeal = targetDevice.CurrentHealth.Value < targetDevice.MaxHealth;
            bool canExtendTimer =
              targetDevice.IsFirewallActive.Value ||
              targetDevice.IsLogicBombActive.Value ||
              targetDevice.IsBotDetectionActive.Value ||
              targetDevice.IsEncryptionActiveVar();
            bool canBoostDefense = targetDevice.AntimalwareCharges.Value < 3;

            // Show the patching options UI on the client
            playerManager.ShowPatchingOptionsClientRpc(targetDevice.NetworkObjectId, cardInstance.instanceId, canHeal, canExtendTimer, canBoostDefense);
        }

    }
}

using UnityEngine;

[CreateAssetMenu(fileName = "FirewallCard", menuName = "Cards/Defense/Firewall")]
public class FirewallCard : CardBase
{
    [Header("Firewall Settings")]
    public int duration = 300; // 5 minutes
    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {
        if (targetDevice == null) return;
        targetDevice.ApplyFirewallEffect(duration);
    }

}
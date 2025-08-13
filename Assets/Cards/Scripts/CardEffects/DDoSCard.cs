using UnityEngine;

[CreateAssetMenu(fileName = "DDoSCard", menuName = "Cards/Threats/DDoS")]
public class DDoSCard : CardBase
{
    [Header("DDoS Settings")]
    public float duration = 180f; // 3 minutes

    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)

    {
        if (targetDevice == null) return;
        targetDevice.ApplyDDoSEffect(duration);

    }
}
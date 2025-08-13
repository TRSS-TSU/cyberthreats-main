using UnityEngine;

[CreateAssetMenu(fileName = "ManInTheMiddleCard", menuName = "Cards/Threats/ManInTheMiddle")]
public class ManInTheMiddleCard : CardBase
{
    public float duration = 120f; // 2 minutes
    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {
        if (targetDevice == null || targetDevice is not WAPDevice) return;
        targetDevice.ApplyMitm(duration);
    }
}
using UnityEngine;

[CreateAssetMenu(fileName = "ManInTheMiddleCard", menuName = "Cards/Threats/ManInTheMiddle")]
public class ManInTheMiddleCard : CardBase
{
    public float duration = 120f; // 2 minutes
    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {
        if (targetDevice == null || targetDevice is not WAPDevice) return;

        if (targetDevice.IsEncryptionActiveVar())
        {
            Debug.Log($"[MITM] Attack on {targetDevice.name} blocked by active encryption.");
            return;
        }

        targetDevice.ApplyMitm(duration);
    }
}
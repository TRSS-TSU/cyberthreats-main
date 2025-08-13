using UnityEngine;

[CreateAssetMenu(fileName = "EncryptionCard", menuName = "Cards/Defense/Encryption")]
public class EncryptionCard : CardBase
{
    [Header("Encryption Settings")]
    public float duration = 30f;

    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {
        if (targetDevice == null || targetDevice is not WAPDevice) return;
        targetDevice.ApplyEncryption(duration);
    }
}

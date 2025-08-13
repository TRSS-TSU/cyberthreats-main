using UnityEngine;

[CreateAssetMenu(fileName = "RansomwareCard", menuName = "Cards/Threats/Ransomware")]
public class RansomwareCard : CardBase
{
    [Header("Ransomware Settings")]
    public float duration = 45f;
    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {
        if (targetDevice == null || targetDevice is not ComputerDevice) return;
        (targetDevice as ComputerDevice).ApplyRansomwareEffect(duration); // ⏱️ 45s effect



    }

}
using UnityEngine;

[CreateAssetMenu(fileName = "WormCard", menuName = "Cards/Threats/Worm")]
public class WormCard : CardBase
{
    [Header("Worm Effect Settings")]
    public float damagePerTick = 0.5f;
    public float intervalSeconds = 1f;
    public float spreadInterval = 30f;
    public float damageAmount = 10f;

    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)

    {

        if (targetDevice == null) return;
        targetDevice.ApplyWormEffect(damagePerTick, intervalSeconds, spreadInterval);

    }
}
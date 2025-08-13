using UnityEngine;

[CreateAssetMenu(fileName = "BotDetectionCard", menuName = "Cards/Defense/BotDetection")]
public class BotDetectionCard : CardBase
{
    public float timerDuration = 30f;
    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {
        if (targetDevice == null) return;

        targetDevice.ApplyBotDetectionEffect(timerDuration);
    }
}



using UnityEngine;

[CreateAssetMenu(fileName = "LogicBombCard", menuName = "Cards/Threats/LogicBomb")]
public class LogicBombCard : CardBase
{
    [Header("Logic Bomb Settings")]
    public float duration = 120f;
    public override void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance)
    {
        if (targetDevice == null) return;
        targetDevice.ApplyLogicBombEffect(duration);





    }
}

using UnityEngine;
using System.Linq;

public enum CardCategory
{
    Defense,
    Threat,
    Utility,
    Special
}

[System.Flags]
public enum TargetType
{
    None = 0,
    Computer = 1 << 0,
    Server = 1 << 1,
    WAP = 1 << 2,
    AllDevices = Computer | Server | WAP,

    PlayerHand = 1 << 3
}
public enum CardRarity
{
    Common,
    Uncommon,
    Rare
}

public abstract class CardBase : ScriptableObject
{
    [Header("Card Info")]
    public string cardName;
    [TextArea(2, 5)] public string description;
    public Sprite cardIcon;


    [Header("Card Meta")]
    public CardCategory cardCategory;
    public TargetType targetTypes;
    public CardRarity rarity;
    public bool destroysOnUse = true;

    public abstract void ApplyEffect(DeviceBase targetDevice, GameObject sourcePlayer, CardInstance cardInstance);
    public bool IsValidTarget(DeviceBase device)
    {
        if (device is ComputerDevice && (targetTypes & TargetType.Computer) != 0) return true;
        if (device is ServerDevice && (targetTypes & TargetType.Server) != 0) return true;
        if (device is WAPDevice && (targetTypes & TargetType.WAP) != 0) return true;
        return false;
    }

}
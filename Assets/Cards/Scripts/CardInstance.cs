using System;

[System.Serializable]
public class CardInstance
{
    public string cardName;
    public bool isInfected = false;
    public string instanceId;
    public string spoofedOwnerName;

    // Default constructor for generating new instances
    public CardInstance(string name)
    {
        cardName = name;
        isInfected = false;
        instanceId = Guid.NewGuid().ToString();
    }

    // Secondary constructor for syncing existing instance IDs
    public CardInstance(string name, string fixedId)
    {
        cardName = name;
        instanceId = fixedId;
        isInfected = false;
    }


    public CardBase GetCardBase()
    {
        if (CardRegistry.CardsByName.TryGetValue(cardName, out var card))
        {
            return card;
        }

        UnityEngine.Debug.LogWarning($"[CardInstance] Card '{cardName}' not found in registry.");
        return null;
    }
}

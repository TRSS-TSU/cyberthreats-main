using System.Collections.Generic;
using UnityEngine;

public static class CardRegistry
{
    public static Dictionary<string, CardBase> CardsByName = new();

    public static void Register(CardBase card)
    {
        if (card == null || string.IsNullOrWhiteSpace(card.cardName)) return;

        if (!CardsByName.ContainsKey(card.cardName))
        {
            CardsByName[card.cardName] = card;
        }
        else
        {
            Debug.LogWarning($"[CardRegistry] Duplicate card name detected: {card.cardName}. Skipping.");
        }
    }

    public static void Clear()
    {
        CardsByName.Clear();
    }
}

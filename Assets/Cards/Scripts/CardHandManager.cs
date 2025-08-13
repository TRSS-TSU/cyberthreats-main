using System.Collections.Generic;
using UnityEngine;

public class CardHandManager : MonoBehaviour
{
    [Header("Card Hand Settings")]
    public int maxHandSize = 5;

    public List<CardInstance> Hand { get; private set; } = new();

    public bool CanAddCard => Hand.Count < maxHandSize;

    public void ClearHand()
    {
        Hand.Clear();
    }

    public bool AddCard(CardInstance newCard)
    {
        if (!CanAddCard) return false;
        Hand.Add(newCard);
        return true;
    }

    public bool RemoveCardById(string instanceId)
    {
        CardInstance card = GetCardById(instanceId);
        if (card != null)
        {
            return Hand.Remove(card);
        }
        return false;
    }

    public CardInstance GetCardById(string instanceId)
    {
        return Hand.Find(c => c.instanceId == instanceId);
    }
}

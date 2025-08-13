using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public abstract class EnemyHandUIManager : MonoBehaviour
{
    [Header("UI Prefab + Layout")]
    public GameObject faceDownCardPrefab;
    public Transform cardParent;

    protected List<CardSnapshot> targetHand;
    protected List<GameObject> spawnedCards = new();
    public PlayerCardManager targetManager;
    protected PlayerCardManager attackerManager; // ✅ NEW: reference to attacker

    protected CardInventoryUI attackerInventoryUI;

    protected string attackerCardInstanceId;
    protected Action onCardChosen;

    public void ShowEnemyHandFromSnapshot(List<CardSnapshot> snapshot, PlayerCardManager attacker, string trojanCardId, Action onComplete)
    {
        ClearExistingCards(); // ✅ First clear UI
        onCardChosen = onComplete;
        attackerManager = attacker; // ✅ Save attacker reference
        attackerCardInstanceId = trojanCardId;
        attackerInventoryUI = attacker?.cardInventoryUI;

        if (faceDownCardPrefab == null || cardParent == null)
        {
            return;
        }

        // ✅ Ensure parent canvas is active (EnemySelectionCanvas)
        if (transform.parent != null && !transform.parent.gameObject.activeSelf)
        {
            transform.parent.gameObject.SetActive(true);
        }

        // ✅ Enable the close button
        Transform closeBtn = transform.parent?.Find("CloseEnemyHandButton");
        if (closeBtn != null)
        {
            closeBtn.gameObject.SetActive(true);
        }

        gameObject.SetActive(true); // ✅ Now show the panel

        targetHand = new List<CardSnapshot>(snapshot);

        if (targetHand.Count == 0)
        {
            Debug.LogWarning("⚠️ [EnemyHandUIManager] Snapshot received but no cards to display.");
        }

        for (int i = 0; i < targetHand.Count; i++)
        {
            GameObject cardObj = Instantiate(faceDownCardPrefab, cardParent);
            if (cardObj == null) continue;

            int capturedIndex = i;

            Button cardButton = cardObj.GetComponent<Button>();
            if (cardButton != null)
            {
                cardButton.onClick.AddListener(() =>
                {
                    OnCardClicked(capturedIndex, cardObj);
                });
            }

            // Show infected marker (only used by Trojan)
            Transform marker = cardObj.transform.Find("Card/EnemyCardInfectionIndicator");
            if (marker != null)
                marker.gameObject.SetActive(targetHand[i].isInfected);

            spawnedCards.Add(cardObj);
        }
    }


    protected virtual void ClearExistingCards()
    {
        foreach (var card in spawnedCards)
        {
            Destroy(card);
        }
        spawnedCards.Clear();
        targetHand = null;

        // Hide the close button again
        Transform closeBtn = transform.parent?.Find("CloseEnemyHandButton");
        if (closeBtn != null)
        {
            closeBtn.gameObject.SetActive(false);
        }

        if (transform.parent != null)
        {
            transform.parent.gameObject.SetActive(false);
        }
        if (attackerInventoryUI != null)
            attackerInventoryUI.SetInventoryPanelVisible(true);

        gameObject.SetActive(false);
    }

    public void ForceCloseUI()
    {
        ClearExistingCards();
        onCardChosen?.Invoke(); // In case we still need cleanup
    }

    protected abstract void OnCardClicked(int index, GameObject cardObject);
}

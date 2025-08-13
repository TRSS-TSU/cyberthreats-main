using UnityEngine;
using Unity.Netcode;

public class PhishingEnemyHandUIManager : EnemyHandUIManager
{
    [Header("Phishing Reward Pool")]
    public CardBase[] threatRewardPool;

    private ulong defenderNetId; // 👈 from ShowEnemyHandFromSnapshot override

    public void SetDefenderNetId(ulong netId)
    {
        defenderNetId = netId;
    }


    protected override void OnCardClicked(int index, GameObject cardObject)
    {
        CardSnapshot snap = targetHand[index];
        string stolenCardId = snap.instanceId.ToString().Trim();

        if (attackerManager == null || targetManager == null)
        {
            Debug.LogError("❌ Missing attacker or target reference.");
            return;
        }

        // Step 1: Remove card from defender
        attackerManager.RemoveDefenderCardServerRpc(defenderNetId, stolenCardId);

        // Step 2: Reward attacker with spoofed threat card
        CardBase reward = null;
        if (threatRewardPool != null && threatRewardPool.Length > 0)
        {
            reward = threatRewardPool[Random.Range(0, threatRewardPool.Length)];
            var inst = new CardInstance(reward.cardName);
            var nameHandler = targetManager.GetComponentInChildren<PlayerNameHandler>();
            string defenderName = nameHandler?.GetPlayerName()?.Trim() ?? "Unknown";

            attackerManager.RegisterSpoofedCard(inst.instanceId, defenderName);
            attackerManager.AddCardToServerHandServerRpc(inst.cardName, inst.instanceId, inst.isInfected, defenderName);
        }

        // ✅ Step 3: Confirm card use to remove phishing card
        attackerManager.ConfirmPhishingCardUsedServerRpc(attackerCardInstanceId, stolenCardId, defenderNetId);

        // Step 4: UI cleanup
        ClearExistingCards();
        onCardChosen?.Invoke();

        if (attackerManager?.cardInventoryUI != null)
        {
            attackerManager.cardInventoryUI.SetInventoryPanelVisible(true);
        }
    }

}

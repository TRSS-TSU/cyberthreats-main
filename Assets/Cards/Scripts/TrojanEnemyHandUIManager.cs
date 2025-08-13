using UnityEngine;
using Unity.Netcode;

public class TrojanEnemyHandUIManager : EnemyHandUIManager
{
    protected override void OnCardClicked(int index, GameObject cardObject)
    {

        var snapshotCard = targetHand[index];
        targetManager.InfectCardByIdServerRpc(snapshotCard.instanceId.ToString());

        attackerManager.ConfirmTrojanCardUsedServerRpc(attackerCardInstanceId, new ServerRpcParams
        {
            Receive = new ServerRpcReceiveParams
            {
                SenderClientId = NetworkManager.Singleton.LocalClientId
            }
        });

        Transform marker = cardObject.transform.Find("Card/EnemyCardInfectionIndicator");
        if (marker != null)
            marker.gameObject.SetActive(true);

        ClearExistingCards();
        onCardChosen?.Invoke();

        if (attackerManager != null && attackerManager.cardInventoryUI != null)
        {
            attackerManager.cardInventoryUI.SetInventoryPanelVisible(true);
        }
    }
}


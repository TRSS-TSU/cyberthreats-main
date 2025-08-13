using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using System.Linq;

public class PlayerCardManager : NetworkBehaviour
{
    [Header("Card UI")]
    [SerializeField] private GameObject inventoryCanvasObject;
    [SerializeField] public CardInventoryUI cardInventoryUI;

    [Header("Other")]
    public NearbyDeviceTracker nearbyDeviceTracker { get; private set; }
    private CardPlayHandler cardPlayHandler;
    public CardHandManager cardHandManager { get; private set; }
    public TrojanEnemyHandUIManager trojanEnemyHandUIManager;
    private Dictionary<string, string> spoofedCards = new();
    public PhishingEnemyHandUIManager phishingEnemyHandUIManager;
    public CardBase lastPlayedCard;

    //Public API Methods
    public override void OnNetworkSpawn()
    {
        cardHandManager = GetComponent<CardHandManager>();
        nearbyDeviceTracker = GetComponentInParent<NearbyDeviceTracker>();
        cardPlayHandler = GetComponent<CardPlayHandler>();
        phishingEnemyHandUIManager = FindFirstObjectByType<PhishingEnemyHandUIManager>(FindObjectsInactive.Include);
    }


    public bool AddCard(CardBase newCard)
    {
        // 🛡️ Safety check: make sure cardHandManager is assigned
        if (cardHandManager == null)
        {
            cardHandManager = GetComponent<CardHandManager>();
            if (cardHandManager == null)
            {
                Debug.LogError("[PlayerCardManager] ❌ Missing CardHandManager component.");
                return false;
            }
        }

        if (!cardHandManager.CanAddCard) return false;

        var instance = new CardInstance(newCard.cardName);

        if (IsServer)
        {
            cardHandManager.AddCard(instance);
            RefreshInventoryUI();
        }

        if (IsOwner)
        {
            AddCardToServerHandServerRpc(instance.cardName, instance.instanceId, instance.isInfected, "");
        }

        return true;
    }


    public void PlaySelectedCard()
    {
        int selectedIndex = cardInventoryUI.GetSelectedCardIndex();

        if (selectedIndex < 0 || selectedIndex >= cardHandManager.Hand.Count)
        {
            return;
        }

        if (cardInventoryUI != null)
        {
            cardInventoryUI.HideCardControls();
            cardInventoryUI.HideCardPreview();
        }

        cardPlayHandler.TryPlayCard(selectedIndex);
    }




    //Server RPC Methods

    [ServerRpc(RequireOwnership = false)]
    public void UseCardByIdServerRpc(NetworkObjectReference targetRef, string cardInstanceId)
    {
        // 1) Resolve target device
        if (!targetRef.TryGet(out NetworkObject targetNetworkObject) || targetNetworkObject == null) return;
        if (!targetNetworkObject.TryGetComponent(out DeviceBase deviceBase) || deviceBase == null) return;

        // 2) Resolve card instance + base
        CardInstance cardInstance = cardHandManager.GetCardById(cardInstanceId);
        if (cardInstance == null)
        {
            Debug.LogWarning($"❌ [UseCardById] Card with ID {cardInstanceId} not found.");
            return;
        }

        CardBase selectedCard = cardInstance.GetCardBase();
        if (selectedCard == null)
        {
            Debug.LogWarning($"❌ [UseCardById] CardBase missing for instance {cardInstanceId}.");
            return;
        }

        lastPlayedCard = selectedCard;

        string spoofed = TryGetSpoofedName(cardInstanceId);
        string playerName = GetComponentInChildren<PlayerNameHandler>()?.GetPlayerName() ?? "Unknown";
        var role = GetComponentInParent<PlayerRole>();

        // 3) FIREWALL gating for attackers (unchanged)
        if (role != null && role.AssignedRole.Value == RoleType.Attacker)
        {
            if (deviceBase.IsFirewallActive.Value)
            {
                if (!deviceBase.IsFirewallTimerActive.Value)
                {
                    var netObj = GetComponent<NetworkObject>();
                    if (netObj != null)
                    {
                        var playerRef = new NetworkObjectReference(netObj);
                        deviceBase.RequestTriggerFirewallServerRpc(playerRef);
                    }
                    // Triggering consumes interaction; do not proceed to apply effect.
                    return;
                }

                if (deviceBase.IsFirewallTimerActive.Value)
                {
                    Debug.Log($"🧱 [Firewall] Blocked card '{selectedCard.cardName}' by attacker {playerName} on {deviceBase.name}.");
                    if (IsOwner) cardInventoryUI?.ShowError("Firewall blocked your attack!");
                    return;
                }
            }
        }

        // 4) Trojan-infected card behavior (applies the Trojan consequence in addition to the card effect)
        if (cardInstance.isInfected)
        {
            string fakeName = !string.IsNullOrEmpty(spoofed) ? spoofed : playerName;

            if (deviceBase.AntimalwareCharges.Value > 0)
            {
                deviceBase.ConsumeAntimalwareCharge();
            }
            else
            {
                deviceBase.TakeDamage(10f);
            }

            deviceBase.LogCardUse(fakeName, CardEffectLogLibrary.GetBlockedDeceptionLog(fakeName));
            cardInstance.isInfected = false; // clear infection after it fires once
        }
        else
        {
            string playerDisplayName = !string.IsNullOrEmpty(spoofed) ? spoofed : playerName;
            deviceBase.LogCardUse(playerDisplayName, CardEffectLogLibrary.GetLogDescription(selectedCard.cardName, playerDisplayName));
        }

        // 5) Always apply the card effect, regardless of infection
        bool blockedByMitm = false;
        if (deviceBase is WAPDevice wAPDevice)
        {
            if (wAPDevice.TryBlockDefenseDuringMitm(selectedCard))
            {
                Debug.Log($"❌ [MITM-Block] {selectedCard.cardName} effect prevented on {deviceBase.name} due to MITM.");
                blockedByMitm = true;
            }
        }

        if (!blockedByMitm)
        {
            selectedCard.ApplyEffect(deviceBase, this.gameObject, cardInstance);
        }

        // --- always clean up the card (blocked or not) ---
        spoofedCards.Remove(cardInstanceId);
        cardHandManager.RemoveCardById(cardInstanceId);
        RemoveCardByIdClientRpc(cardInstanceId);
        RefreshInventoryUI();
    }





    [ServerRpc(RequireOwnership = false)]
    public void ApplyTrojanEffectServerRpc(string instanceId, ServerRpcParams rpcParams = default)
    {
        Vector2 origin = transform.position;
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, 2f);
        List<CardSnapshot> snapshot = new();
        ulong attackerClientId = rpcParams.Receive.SenderClientId;

        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Player")) continue;
            if (hit.gameObject == this.gameObject) continue;



            var role = hit.GetComponent<PlayerRole>();
            if (role == null || role.AssignedRole.Value != RoleType.Defender) continue;

            var defenderManager = hit.GetComponentInChildren<PlayerCardManager>();

            foreach (var card in defenderManager.cardHandManager.Hand)

            {
                snapshot.Add(new CardSnapshot
                {
                    cardName = card.cardName,
                    instanceId = card.instanceId,
                    isInfected = card.isInfected
                });
            }

            ShowTrojanUIClientRpc(snapshot.ToArray(), instanceId,
            new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { attackerClientId }
                }
            });
            break;
        }
    }


    [ServerRpc]
    public void ConfirmTrojanCardUsedServerRpc(string instanceId, ServerRpcParams rpcParams = default)
    {
        cardHandManager.RemoveCardById(instanceId);
        RemoveCardByIdClientRpc(instanceId);
    }

    [ServerRpc(RequireOwnership = false)]
    public void ConfirmPhishingCardUsedServerRpc(string trojanCardId, string selectedTargetCardId, ulong defenderNetId)
    {
        // Remove the phishing card from attacker's hand
        cardHandManager.RemoveCardById(trojanCardId);
        RemoveCardByIdClientRpc(trojanCardId);
    }


    [ServerRpc(RequireOwnership = false)]
    public void ApplyPhishingEffectServerRpc(string instanceId, ServerRpcParams rpcParams = default)
    {
        // Step 1: Remove the phishing card from the attacker's hand
        var cardToRemove = cardHandManager.GetCardById(instanceId);
        if (cardToRemove != null)
        {
            cardHandManager.RemoveCardById(instanceId);
            RemoveCardByIdClientRpc(instanceId);
        }


        // Step 2: Find a defender nearby
        Vector2 origin = transform.position;
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, 2f);
        List<CardSnapshot> snapshot = new();

        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Player") || hit.gameObject == this.gameObject) continue;

            var role = hit.GetComponent<PlayerRole>();
            if (role == null || role.AssignedRole.Value != RoleType.Defender) continue;

            var defenderManager = hit.GetComponentInChildren<PlayerCardManager>();
            if (defenderManager == null) continue;

            foreach (var card in defenderManager.cardHandManager.Hand)
            {
                snapshot.Add(new CardSnapshot
                {
                    cardName = card.cardName,
                    instanceId = card.instanceId,
                    isInfected = card.isInfected
                });
            }

            ulong attackerClientId = rpcParams.Receive.SenderClientId;
            ulong defenderNetId = defenderManager.GetComponentInParent<NetworkObject>().NetworkObjectId;

            ShowPhishingUIClientRpc(snapshot.ToArray(), defenderNetId, instanceId, new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { attackerClientId }
                }
            });

            break;
        }
    }


    [ServerRpc]
    public void AddCardToServerHandServerRpc(string cardName, string instanceId, bool isInfected, string spoofedName, ServerRpcParams rpcParams = default)
    {
        var instance = new CardInstance(cardName, instanceId)
        {
            isInfected = isInfected
        };

        // ✅ Always add to server hand regardless of host status
        cardHandManager.AddCard(instance);

        if (!string.IsNullOrEmpty(spoofedName))
        {
            RegisterSpoofedCard(instanceId, spoofedName);
        }

        // ✅ Sync to client
        ulong clientId = rpcParams.Receive.SenderClientId;
        AddCardToClientRpc(instance.cardName, instance.instanceId, instance.isInfected, spoofedName, new ClientRpcParams
        {
            Send = new ClientRpcSendParams
            {
                TargetClientIds = new[] { clientId }
            }
        });
    }


    [ServerRpc(RequireOwnership = false)]
    public void RemoveCardByIdServerRpc(string instanceId)
    {
        if (cardHandManager == null) return;
        cardHandManager.RemoveCardById(instanceId);
    }


    [ServerRpc(RequireOwnership = false)]
    public void InfectCardByIdServerRpc(string instanceId)
    {
        CardInstance instance = cardHandManager.GetCardById(instanceId);
        instance.isInfected = true;
        RefreshInventoryUI();
    }



    [ServerRpc(RequireOwnership = false)]
    public void RemoveDefenderCardServerRpc(ulong defenderNetId, string instanceId,
                                        ServerRpcParams rpcParams = default)
    {
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(defenderNetId,
                                                                              out var defObj))
        {
            return;
        }

        var defenderMgr = defObj.GetComponentInChildren<PlayerCardManager>();
        if (defenderMgr == null)
        {
            return;
        }
        defenderMgr.cardHandManager.RemoveCardById(instanceId);
        defenderMgr.RemoveCardByIdClientRpc(instanceId);
    }

    [ServerRpc(RequireOwnership = false)]
    public void ApplyPatchingHealServerRpc(ulong deviceId, string cardId)
    {
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(deviceId, out var deviceObj)) return;
        if (!deviceObj.TryGetComponent(out DeviceBase device)) return;

        device.StartCoroutine(device.HealOverTime(30, 1f));

        string playerName = GetComponentInChildren<PlayerNameHandler>()?.GetPlayerName() ?? "Unknown";
        device.LogCardUse(playerName, CardEffectLogLibrary.GetLogDescription("PatchingHeal", playerName));

        RemoveCardById(cardId);
    }


    [ServerRpc(RequireOwnership = false)]
    public void ApplyPatchingTimerServerRpc(ulong deviceId, string cardId)
    {
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(deviceId, out var deviceObj)) return;
        if (!deviceObj.TryGetComponent(out DeviceBase device)) return;

        string playerName = GetComponentInChildren<PlayerNameHandler>()?.GetPlayerName() ?? "Unknown";

        bool didExtend = false;

        if (device.IsBotDetectionActive.Value)
        {
            float old = device.BotDetectionTimer.Value;
            device.BotDetectionTimer.Value = Mathf.Min(old + 30f, 60f);
            Debug.Log($"⏱️ [TimerPatch] BotDetectionTimer: {old} → {device.BotDetectionTimer.Value}");
            device.RestartBotDetectionCountdownUIClientRpc();

            device.LogCardUse(playerName, CardEffectLogLibrary.GetLogDescription("PatchingBotDetectionTimer", playerName));
            didExtend = true;
        }

        if (device.IsLogicBombActive.Value)
        {
            float old = device.LogicBombTimer.Value;
            device.LogicBombTimer.Value = Mathf.Min(old + 60f, 120f);
            device.RestartLogicBombUICountdownClientRpc(device.LogicBombTimer.Value);

            device.LogCardUse(playerName, CardEffectLogLibrary.GetLogDescription("PatchingLogicBombTimer", playerName));
            didExtend = true;
        }

        // 🔥 Firewall extension support
        var result = device.TryExtendFirewallTimer(30f);
        switch (result)
        {
            case FirewallExtendResult.Extended:
                device.LogCardUse(playerName, "Extended firewall timer by 30 seconds.");
                didExtend = true;
                break;
            case FirewallExtendResult.AlreadyExtendedDormant:
                device.LogCardUse(playerName, "Attempted to patch dormant firewall — already extended once.");
                break;
            case FirewallExtendResult.NoFirewallPresent:
                device.LogCardUse(playerName, "Tried to patch firewall — but no firewall is installed.");
                break;
            case FirewallExtendResult.Invalid:
            default:
                break;
        }



        // Encryption extension support
        if (device.IsEncryptionActiveVar())
        {
            float old = device.GetEncryptionTimer();
            float newTimerDuration = Mathf.Min(old + 30f, 120f);
            float newEncryptionTimer = device.IncreaseEncryptionTimer(newTimerDuration);
            device.RestartUICountdownClientRpc(newEncryptionTimer);

            device.LogCardUse(playerName, $"{playerName} extended encryption protection by 30 seconds.");
            didExtend = true;
        }


        if (didExtend)
        {
            RemoveCardById(cardId);
        }


    }


    [ServerRpc(RequireOwnership = false)]
    public void ApplyPatchingDefenseServerRpc(ulong deviceId, string cardId)
    {
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(deviceId, out var deviceObj)) return;
        if (!deviceObj.TryGetComponent(out DeviceBase device)) return;

        device.AntimalwareCharges.Value = 3;

        string playerName = GetComponentInChildren<PlayerNameHandler>()?.GetPlayerName() ?? "Unknown";
        device.LogCardUse(playerName, CardEffectLogLibrary.GetLogDescription("PatchingDefense", playerName));


        // 🔍 Remove any active Worm
        if (device.IsWormActive.Value)
        {
            device.RemoveWorm();
        }

        RemoveCardById(cardId);
    }

    [ServerRpc(RequireOwnership = false)]
    public void TryPayRansomServerRpc(NetworkObjectReference deviceRef, ServerRpcParams rpcParams = default)
    {
        Debug.Log("🧪 [Server] TryPayRansomServerRpc CALLED");
        if (!deviceRef.TryGet(out NetworkObject netObj))
        {
            Debug.LogWarning("❌ [TryPayRansom] Failed to resolve NetworkObjectReference");
            return;
        }
        if (!netObj.TryGetComponent(out ComputerDevice computer)) return;

        if (cardHandManager.Hand.Count < 3)
        {
            Debug.Log($"❌ [TryPayRansom] Not enough cards to nullify ransomware.");
            return;
        }

        // Remove 3 cards from hand
        var cardsToRemove = cardHandManager.Hand.Take(3).ToList();

        foreach (var card in cardsToRemove)
        {
            cardHandManager.RemoveCardById(card.instanceId);
            RemoveCardByIdClientRpc(card.instanceId); // remove from UI
        }

        Debug.Log($"🔓 [TryPayRansom] Removed 3 cards to cancel ransomware on {computer.name}");

        computer.CancelRansomwareEffect();
        string defenderName = GetComponentInChildren<PlayerNameHandler>()?.GetPlayerName() ?? "Defender";
        computer.LogCardUse(defenderName, $"{defenderName} sacrificed 3 cards to nullify Ransomware.");
    }



    //Client RPC Methods

    [ClientRpc]
    public void ShowTrojanUIClientRpc(CardSnapshot[] snapshotArray, string trojanCardId, ClientRpcParams rpcParams = default)
    {
        if (trojanEnemyHandUIManager == null)
        {
            return;
        }

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        foreach (var player in players)
        {
            var role = player.GetComponent<PlayerRole>();
            if (role != null && role.AssignedRole.Value == RoleType.Defender)
            {
                var PlayerCardManager = player.GetComponentInChildren<PlayerCardManager>();
                if (PlayerCardManager != null)
                {
                    trojanEnemyHandUIManager.targetManager = PlayerCardManager;
                    break;
                }
            }
        }

        if (trojanEnemyHandUIManager.targetManager == null)
        {
            Debug.LogWarning("⚠️ [ClientRpc] Could not assign targetManager from scene.");
            return;
        }

        var snapshot = new List<CardSnapshot>(snapshotArray);
        trojanEnemyHandUIManager.ShowEnemyHandFromSnapshot(snapshot, this, trojanCardId, () =>
        {
            Debug.Log("☣️ TrojanCard: Infection UI shown from snapshot.");
        });
    }


    [ClientRpc]
    private void ShowPhishingUIClientRpc(CardSnapshot[] snapshotArray, ulong defenderNetId, string phishingCardId, ClientRpcParams rpcParams = default)
    {
        if (phishingEnemyHandUIManager == null)
        {
            Debug.LogWarning("⚠️ [ClientRpc] phishingEnemyHandUIManager is not assigned.");
            return;
        }

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(defenderNetId, out var defObj))
        {
            Debug.LogWarning("⚠️ [Phishing] Could not resolve defender from net ID.");
            return;
        }

        var PlayerCardManager = defObj.GetComponentInChildren<PlayerCardManager>();
        if (PlayerCardManager == null)
        {
            Debug.LogWarning("⚠️ [Phishing] Defender PlayerCardManager missing.");
            return;
        }

        phishingEnemyHandUIManager.targetManager = PlayerCardManager;


        if (phishingEnemyHandUIManager.targetManager == null)
        {
            Debug.LogWarning("⚠️ [ClientRpc] Could not assign targetManager for phishing.");
            return;
        }

        phishingEnemyHandUIManager.SetDefenderNetId(defenderNetId);

        var snapshot = new System.Collections.Generic.List<CardSnapshot>(snapshotArray);
        phishingEnemyHandUIManager.ShowEnemyHandFromSnapshot(snapshot, this, phishingCardId, () =>
        {
            Debug.Log("🎣 PhishingCard: UI shown from snapshot.");
        });
    }


    [ClientRpc]
    private void AddCardToClientRpc(string cardName, string instanceId, bool isInfected, string spoofedName, ClientRpcParams rpcParams = default)
    {

        if (cardInventoryUI == null)
        {
            Debug.LogWarning("⚠️ [AddCardToClientRpc] cardInventoryUI was not assigned in the Inspector.");
            return;
        }

        if (cardHandManager == null)
        {
            Debug.LogWarning("⚠️ [AddCardToClientRpc] cardHandManager is null.");
            return;
        }

        // 🛑 Skip adding to hand if we're the Host (already added on server)
        if (IsHost)
        {
            RefreshInventoryUI();
            return;
        }

        var instance = new CardInstance(cardName, instanceId)
        {
            isInfected = isInfected
        };
        cardHandManager.AddCard(instance);

        if (!string.IsNullOrEmpty(spoofedName))
        {
            RegisterSpoofedCard(instanceId, spoofedName);
        }

        RefreshInventoryUI();
    }

    [ClientRpc]
    public void RemoveCardByIdClientRpc(string instanceId, ClientRpcParams rpcParams = default)
    {
        if (cardInventoryUI == null || cardHandManager == null)
        {
            Debug.LogWarning("⚠️ RemoveCardByIdClientRpc: Missing components.");
            return;
        }

        cardHandManager.RemoveCardById(instanceId);  // ✅ Remove from backend list
        cardInventoryUI.HideCardPreview();          // ✅ Hide preview UI
        RefreshInventoryUI();                       // ✅ Refresh visual list (this is the missing piece)
    }

    [ClientRpc]
    public void ShowPatchingOptionsClientRpc(
        ulong deviceId,
        string instanceId,
        bool canHeal = true,
        bool canExtendTimer = true,
        bool canRefillDefense = true,
        ClientRpcParams rpcParams = default)
    {

        GameObject playerRoot = GetComponentInParent<NetworkObject>()?.gameObject;
        var patchingCanvasController = playerRoot?.GetComponentInChildren<PatchingCanvasController>(true);

        if (patchingCanvasController == null)
        {
            Debug.LogWarning("⚠ [PatchingCard] No PatchingCanvasController found on player.");
            return;
        }

        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(deviceId, out var deviceObj))
        {
            Debug.LogWarning($"⚠️ [PatchingCard] Could not find device with ID: {deviceId}");
            return;
        }

        var device = deviceObj.GetComponent<DeviceBase>();
        if (device == null)
        {
            Debug.LogWarning("⚠️ [PatchingCard] DeviceBase missing on target object.");
            return;
        }

        CardInstance cardInstance = cardHandManager.GetCardById(instanceId);
        if (cardInstance == null)
        {
            Debug.LogWarning($"⚠️ [PatchingCard] Could not find CardInstance with ID: {instanceId}");
            return;
        }

        patchingCanvasController.ShowOptions(cardInstance, this, device, canHeal, canExtendTimer, canRefillDefense);
    }





    //Private Utility Methods


    private void RemoveCardById(string cardId)
    {
        CardInstance instance = cardHandManager.GetCardById(cardId);
        if (instance != null)
        {
            cardHandManager.RemoveCardById(instance.instanceId);
            RemoveCardByIdClientRpc(instance.instanceId);
        }
    }


    public void RegisterSpoofedCard(string instanceId, string defenderName)
    {
        if (!string.IsNullOrEmpty(instanceId) && !string.IsNullOrEmpty(defenderName))
        {
            spoofedCards[instanceId] = defenderName;
        }
    }


    public string TryGetSpoofedName(string instanceId)
    {
        return spoofedCards.TryGetValue(instanceId, out string name) ? name : null;
    }


    public void RefreshInventoryUI(bool keepSelection = false)
    {
        if (cardInventoryUI == null)
        {
            Debug.LogWarning("⚠️ [RefreshInventoryUI] cardInventoryUI is null.");
            return;
        }
        cardInventoryUI.DisplayCards(cardHandManager.Hand, keepSelection);
    }


}

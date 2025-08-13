using UnityEngine;
using Unity.Netcode;
using TMPro;
using System.Collections;
using System.Linq;

public class WAPDevice : DeviceBase, IInteractable
{
    // UI instances (do NOT assign prefabs here)
    private GameObject mitmUIInstance;

    // UI text refs
    private TextMeshProUGUI mitmTimerText;
    private TextMeshProUGUI encryptionTimerText;

    // Coroutines
    private Coroutine mitmUICoroutine;
    private Coroutine encryptionUICoroutine;


    // ────────────── Man-in-the-Middle Fields ──────────────
    [Header("MITM Effect Settings")]
    public NetworkVariable<bool> IsMitmActive = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<float> MitmTimer = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public GameObject mitmCanvasPrefab;


    // ────────────── Encryption Effect Fields ──────────────
    [Header("Encryption Effect Settings")]
    public NetworkVariable<bool> IsEncryptionActive = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<float> EncryptionTimer = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private GameObject activeEncryptionUI;
    public GameObject encryptionCanvasPrefab;



    protected override void Update()
    {
        base.Update();

        // MITM countdown (server authoritative)
        if (IsServer && IsMitmActive.Value)
        {
            MitmTimer.Value -= Time.deltaTime;
            if (MitmTimer.Value <= 0f)
            {
                MitmTimer.Value = 0f;
                IsMitmActive.Value = false;
                HideMITMCanvasClientRpc(GetRpcParamsForAttackers());
            }
        }


        // Encryption countdown (server authoritative)
        if (IsServer && IsEncryptionActive.Value)
        {
            EncryptionTimer.Value -= Time.deltaTime;
            if (EncryptionTimer.Value <= 0f)
            {
                EncryptionTimer.Value = 0f;
                IsEncryptionActive.Value = false;
                HideEncryptionCanvasClientRpc();
            }
        }
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (other.TryGetComponent(out InteractButton button))
        {
            button.SetInteractable(true, this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (other.TryGetComponent(out InteractButton button))
        {
            button.SetInteractable(false, null);
        }
    }

    public void HandleInteraction(GameObject playerObject)
    {
        var controller = playerObject.GetComponent<CharacterControllerV1>();
        if (controller == null || (!controller.IsOwner && !NetworkManager.Singleton.IsHost)) return;

        // 🛡️ BLOCK ATTACKER IF FIREWALL ACTIVE
        if (IsDevicePlayerAttacker(playerObject))
        {
            if (IsFirewallActive.Value)
            {
                if (!IsFirewallTimerActive.Value)
                {
                    var netObj = playerObject.GetComponent<NetworkObject>();
                    if (netObj != null)
                    {
                        var playerRef = new NetworkObjectReference(netObj);
                        RequestTriggerFirewallServerRpc(playerRef);
                    }
                    return;
                }

                if (IsFirewallTimerActive.Value)
                {
                    Debug.Log($"🧱 [Firewall] {name} access blocked for attacker {playerObject.name}.");
                    return;
                }
            }
        }

        // DDoS: block defenders from interacting with the asset while active
        if (!IsDevicePlayerAttacker(playerObject) && IsDDoSActive.Value)
        {
            Debug.Log($"💥 [DDoS] {name} is under DDoS attack. Cannot interact.");
            ShowDDoSCanvasFromPrefab(ddoSCanvasPrefab);
            return;
        }

        // MITM: attackers see a UI when trying to interact
        if (IsDevicePlayerAttacker(playerObject) && IsMitmActive.Value)
        {
            Debug.Log($"🔗 [MITM] {name} is under MITM attack.");
            ShowMitmCanvasLocal();
            return;
        }

        // Encryption: defenders see protection UI (attacker sees nothing)
        if (!IsDevicePlayerAttacker(playerObject) && IsEncryptionActive.Value)
        {
            Debug.Log($"🔐 [Encryption] {name} is under Encryption protection.");
            ShowEncryptionCanvasLocal();
            return;
        }

        controller.ShowWapCanvas(this);
        UpdateAntimalwareDefenseUI();
    }




    //________________ MITM Effect ____________________
    public override void ApplyMitm(float duration)
    {
        if (!IsServer) return;

        if (IsEncryptionActive.Value)
        {
            Debug.Log($"[MITM] {name} is encrypted; MITM blocked.");
            return;
        }

        IsMitmActive.Value = true;
        MitmTimer.Value = duration;

        if (PlayerRoleTracker.Instance != null && PlayerRoleTracker.Instance.AttackerClientIds.Count > 0)
        {
            var attackerIds = PlayerRoleTracker.Instance.GetAttackerArrayServer();
            var rpcParams = new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = attackerIds }
            };
            ShowMITMCanvasClientRpc(rpcParams);
        }
        else
        {
            // ❗ Role list not populated yet — broadcast and let clients self-filter
            Debug.LogWarning("[MITM] No attackers found for RPC — broadcasting with local check.");
            ShowMITMCanvasClientRpc(); // No params = send to all clients
        }
    }



    [ClientRpc]
    public void ShowMITMCanvasClientRpc(ClientRpcParams rpcParams = default)
    {
        // Defensive: ensure only the attacker sees it
        if (!IsLocalPlayerAttacker())
        {
            Debug.Log("[MITM] Local player is not attacker — ignoring MITMCanvas spawn.");
            return;
        }

        ShowMitmCanvasLocal();
    }

    [ClientRpc]
    public void HideMITMCanvasClientRpc(ClientRpcParams rpcParams = default) => HideMitmCanvasLocal();

    private IEnumerator RetrySendMitmUI(float delaySeconds, int maxTries)
    {
        for (int i = 0; i < maxTries; i++)
        {
            yield return new WaitForSeconds(delaySeconds);

            if (PlayerRoleTracker.Instance != null && PlayerRoleTracker.Instance.AttackerClientIds.Count > 0)
            {
                var rpcParams = new ClientRpcParams
                {
                    // ✅ Use array copy from the tracker (IReadOnlyList-friendly)
                    Send = new ClientRpcSendParams { TargetClientIds = PlayerRoleTracker.Instance.GetAttackerArrayServer() }
                };
                Debug.Log($"[MITM] Retry {i + 1}: sending ShowMITMCanvasClientRpc to {PlayerRoleTracker.Instance.AttackerClientIds.Count} attacker(s).");
                ShowMITMCanvasClientRpc(rpcParams);
                yield break;
            }
        }

        Debug.LogError("[MITM] Gave up: PlayerRoleTracker never reported any attackers during retry window.");
    }

    public ClientRpcParams GetRpcParamsForAttackers()
    {
        var ids = PlayerRoleTracker.Instance != null
          ? PlayerRoleTracker.Instance.GetAttackerArrayServer()
          : System.Array.Empty<ulong>();

        return new ClientRpcParams
        {
            Send = new ClientRpcSendParams { TargetClientIds = ids }
        };
    }

    // ---- MITM LOCAL UI HELPERS (no RPC) ----
    private void ShowMitmCanvasLocal()
    {
        // Attacker-only UI; bail if not active or already shown
        if (!IsMitmActive.Value) return;
        if (!IsLocalPlayerAttacker()) return;
        if (mitmUIInstance != null) return;
        if (mitmCanvasPrefab == null) { Debug.LogWarning("❌ [MITMUI] Prefab missing."); return; }

        var parent = StatusCanvasRoot != null ? StatusCanvasRoot : transform;
        mitmUIInstance = Instantiate(mitmCanvasPrefab, parent);
        Debug.Log($"🧪 [MITMUI] Spawned on {name} under {(parent != null ? parent.name : "null")} (instanceID={mitmUIInstance.GetInstanceID()})");

        mitmTimerText = mitmUIInstance.transform.Find("MITMTimerText")?.GetComponent<TextMeshProUGUI>();
        if (mitmTimerText == null) Debug.LogWarning("⚠️ [MITMUI] Could not find 'MITMTimerText' in prefab. UI will show without a ticking label.");

        if (mitmUICoroutine != null) StopCoroutine(mitmUICoroutine);
        mitmUICoroutine = StartCoroutine(UpdateMITMCountdownUILocal());
    }

    private void HideMitmCanvasLocal()
    {
        if (mitmUICoroutine != null) { StopCoroutine(mitmUICoroutine); mitmUICoroutine = null; }
        if (mitmUIInstance != null) { Destroy(mitmUIInstance); mitmUIInstance = null; }
        mitmTimerText = null;
    }

    private IEnumerator UpdateMITMCountdownUILocal()
    {
        while (IsMitmActive.Value)
        {
            if (mitmTimerText != null)
            {
                float t = Mathf.Max(0f, MitmTimer.Value);
                mitmTimerText.text = FormatMMSS(t);
            }
            yield return new WaitForSeconds(0.25f);
        }
        // effect ended → local cleanup (do NOT call a ClientRpc from client)
        HideMitmCanvasLocal();
    }

    public override bool IsMitmActiveVar()
    {
        return IsMitmActive.Value;
    }

    public bool TryBlockDefenseDuringMitm(CardBase card)
    {
        // Only matters if MITM is currently active
        if (!IsMitmActive.Value) return false;

        // Allow Encryption to pass through (it cancels MITM in ApplyEncryption)
        if (card is EncryptionCard) return false;

        // Block common defender cards that target a WAP
        // (Add other defender types you support as needed)
        bool isDefenderCardThatShouldBeBlocked =
               card is AntimalwareCard          // if you have one
            || card is BotDetectionCard         // if you have one
            || card is FirewallCard             // if you have one
            || card is PatchingCard;            // if you have one

        return isDefenderCardThatShouldBeBlocked;
    }




    //________________ Encryption Effect ____________________
    public override void ApplyEncryption(float duration)
    {
        if (!IsServer) return;

        // Applying encryption cancels any active MITM on the WAP
        if (IsMitmActive.Value)
        {
            IsMitmActive.Value = false;
            MitmTimer.Value = 0f;
            HideMITMCanvasClientRpc(GetRpcParamsForAttackers());
            Debug.Log($"🛡️ [Encryption] Cancelled active MITM on {name}.");
        }

        IsEncryptionActive.Value = true;
        EncryptionTimer.Value = Mathf.Min(duration, 60f);
        ShowEncryptionCanvasClientRpc(); // broadcast; local guards handle visibility
    }



    [ClientRpc]
    public void ShowEncryptionCanvasClientRpc() => ShowEncryptionCanvasLocal();

    [ClientRpc]
    public void HideEncryptionCanvasClientRpc() => HideEncryptionCanvasLocal();

    [ClientRpc]
    public void RestartUICountdownClientRpc(float newTime, ClientRpcParams rpcParams = default)
    {
        // If the UI is not present, do nothing
        if (activeEncryptionUI == null || encryptionTimerText == null)
            return;

        // Stop any existing coroutine
        if (encryptionUICoroutine != null)
        {
            StopCoroutine(encryptionUICoroutine);
            encryptionUICoroutine = null;
        }

        // Update the timer text immediately
        int totalSeconds = Mathf.CeilToInt(newTime);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        encryptionTimerText.text = $"{minutes:00}:{seconds:00}";

        // Start the countdown coroutine again
        encryptionUICoroutine = StartCoroutine(UpdateEncryptionCountdown(encryptionTimerText));
    }



    public override bool IsEncryptionActiveVar()
    {
        return IsEncryptionActive.Value;
    }

    private IEnumerator UpdateEncryptionCountdown(TextMeshProUGUI text)
    {
        while (IsEncryptionActive.Value && text != null)
        {
            float timeLeft = EncryptionTimer.Value;
            text.text = FormatMMSS(timeLeft);

            yield return new WaitForSeconds(0.25f);
        }

        if (text != null)
            text.text = "✖";

        if (activeEncryptionUI != null)
        {
            Destroy(activeEncryptionUI);
            activeEncryptionUI = null;
        }

        if (encryptionUICoroutine != null)
        {
            StopCoroutine(encryptionUICoroutine);
            encryptionUICoroutine = null;
        }
    }

    public override float GetEncryptionTimer()
    {
        return EncryptionTimer.Value;
    }

    public override float IncreaseEncryptionTimer(float newDuration)
    {
        if (!IsServer) return 0f;
        EncryptionTimer.Value = Mathf.Min(newDuration, 60f);
        return EncryptionTimer.Value;
    }



    // ---- ENCRYPTION LOCAL UI HELPERS (no RPC) ----
    private void ShowEncryptionCanvasLocal()
    {
        if (!IsEncryptionActive.Value) return;
        if (IsLocalPlayerAttacker()) return; // defender-only UI
        if (activeEncryptionUI != null) return;
        if (encryptionCanvasPrefab == null) { Debug.LogWarning("❌ [EncryptionUI] Prefab missing."); return; }

        var parent = StatusCanvasRoot != null ? StatusCanvasRoot : transform;
        activeEncryptionUI = Instantiate(encryptionCanvasPrefab, parent);
        encryptionTimerText = activeEncryptionUI.transform.Find("EncryptionTimerText")?.GetComponent<TextMeshProUGUI>();

        if (encryptionUICoroutine != null) StopCoroutine(encryptionUICoroutine);
        encryptionUICoroutine = StartCoroutine(UpdateEncryptionCountdown(encryptionTimerText));
    }

    private void HideEncryptionCanvasLocal()
    {
        if (encryptionUICoroutine != null) { StopCoroutine(encryptionUICoroutine); encryptionUICoroutine = null; }
        if (activeEncryptionUI != null) { Destroy(activeEncryptionUI); activeEncryptionUI = null; }
        encryptionTimerText = null;
    }




    //________________ General Helpers ____________________
    private static string FormatMMSS(float seconds)
    {
        if (seconds < 0f) seconds = 0f;
        int s = Mathf.CeilToInt(seconds);
        int mPart = s / 60;
        int sPart = s % 60;
        return $"{mPart:00}:{sPart:00}";
    }



}

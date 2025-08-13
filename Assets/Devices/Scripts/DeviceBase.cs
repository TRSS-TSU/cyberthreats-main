using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;
using TMPro;
using System.Collections;
using System.Linq;
using UnityEngine.UI;

[System.Serializable]
public struct DeviceLogEntry
{
    public string playerName;
    public string cardName;
    public string timestampText;

    public DeviceLogEntry(string player, string card, string time)
    {
        playerName = player;
        cardName = card;
        timestampText = time;
    }
}

public enum FirewallApplyResult
{
    Applied,         // ✅ Applied dormant firewall
    Extended,        // ✅ Extended active timer
    AlreadyPresent,  // ❌ Already dormant
    Invalid          // ❌ Something else (e.g., not server)
}

public enum FirewallExtendResult
{
    Extended,             // ✅ Timer extended successfully
    AlreadyExtendedDormant, // ❌ Dormant firewall already patched once
    NoFirewallPresent,    // ❌ Cannot extend — no firewall applied
    Invalid               // ❌ Not server-side
}

public class DeviceBase : NetworkBehaviour
{
    public event System.Action OnLogChanged;

    // ────────────── Device Identity & Topology ──────────────

    [Header("Device Identity & Topology Settings")]
    [SerializeField] public string deviceName = "Unnamed Device";
    public float MaxHealth => 100f;
    public Transform CanvasRoot { get; set; }
    public Transform StatusCanvasRoot { get; private set; }
    [SerializeField] public List<DeviceBase> connectedDevices = new();

    // ────────────── Device Log Fields ──────────────

    [Header("Log Settings")]

    [SerializeField] private List<DeviceLogEntry> interactionLog = new(3);

    // ────────────── Defense + Status Fields ──────────────

    [Header("Defense + Status Settings")]
    public NetworkVariable<bool> IsOnline = new(true);
    public NetworkVariable<float> CurrentHealth = new(100f);


    // ────────────── Antimalware Effect Fields ──────────────

    [Header("Antimalware Effect Settings")]
    public NetworkVariable<int> AntimalwareCharges = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public TextMeshProUGUI antimalwareStatusText;


    // ────────────── DDoS Effect Fields ──────────────

    [Header("DDoS Effect Settings")]
    public NetworkVariable<bool> IsDDoSActive = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<float> DDoSTimer = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public GameObject ddoSCanvasPrefab;
    private Coroutine ddosCoroutine;
    private GameObject ddosUIInstance;


    // ────────────── Worm Effect Fields ──────────────

    [Header("Worm Effect Settings")]
    public NetworkVariable<bool> IsWormActive = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    [SerializeField] private GameObject wormIndicatorPrefab;
    private Coroutine wormCoroutine;
    private Coroutine wormSpreadCoroutine;

    // ────────────── Bot Detection Fields ──────────────

    [Header("Bot Detection Effect Settings")]
    public NetworkVariable<bool> IsBotDetectionActive = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<float> BotDetectionTimer = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> BotDetectionSeconds = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public TextMeshProUGUI botDetectionTimerText;

    // ────────────── Logic Bomb Fields ──────────────

    [Header("Logic Bomb Effect Settings")]
    public NetworkVariable<bool> IsLogicBombActive = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<float> LogicBombTimer = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private Coroutine logicBombRoutine;
    private Coroutine logicBombUICoroutine;
    [SerializeField] private GameObject logicBombEffectUIPrefab;
    private GameObject activeLogicBombUI;
    private TextMeshProUGUI logicBombTimerText;


    // ────────────── Firewall Effect Fields ──────────────

    [Header("Firewall Effect Settings")]
    public NetworkVariable<bool> IsFirewallActive = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    [SerializeField] private bool hasExtendedDormantFirewall; // 🧠 Only allow 1 extension before activation
    public NetworkVariable<bool> IsFirewallTimerActive = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<float> FirewallTimer = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private Coroutine firewallUICoroutine;
    [SerializeField] private GameObject firewallCanvasPrefab;
    private GameObject activeFirewallUI;
    private TextMeshProUGUI firewallTimerText;





    virtual protected void Update()
    {
        if (!IsServer) return;

        if (IsBotDetectionActive.Value)
        {
            BotDetectionTimer.Value -= Time.deltaTime;
            if (BotDetectionTimer.Value < 0f)
                BotDetectionTimer.Value = 0f;

            int seconds = Mathf.CeilToInt(BotDetectionTimer.Value);
            if (BotDetectionSeconds.Value != seconds)
                BotDetectionSeconds.Value = seconds;   // pushes new value to clients

            if (BotDetectionTimer.Value <= 0f)
                IsBotDetectionActive.Value = false;
        }
    }

    public override void OnNetworkSpawn()
    {
        BotDetectionSeconds.OnValueChanged += OnBotDetectionSecondsChanged;
        IsBotDetectionActive.OnValueChanged += OnBotDetectionActiveChanged;
        AntimalwareCharges.OnValueChanged += OnAntimalwareChargesChanged;
        IsWormActive.OnValueChanged += OnWormActiveChanged;
        var holder = transform.Find("CanvasHolder");
        if (holder != null)
            StatusCanvasRoot = holder;
        Debug.Log($"[DeviceBase] StatusCanvasRoot set to {StatusCanvasRoot?.name} on {name}.");
        base.OnNetworkSpawn();
    }

    public override void OnNetworkDespawn()
    {
        BotDetectionSeconds.OnValueChanged -= OnBotDetectionSecondsChanged;
        IsBotDetectionActive.OnValueChanged -= OnBotDetectionActiveChanged;
        AntimalwareCharges.OnValueChanged -= OnAntimalwareChargesChanged;
        IsWormActive.OnValueChanged -= OnWormActiveChanged;
        base.OnNetworkDespawn();
    }


    public string GetDeviceName() => deviceName;

    public virtual void TakeDamage(float amount)
    {
        if (!IsServer) return;

        float oldHealth = CurrentHealth.Value;
        CurrentHealth.Value = Mathf.Max(0, CurrentHealth.Value - amount);


        if (CurrentHealth.Value == 0 && IsOnline.Value)
        {
            IsOnline.Value = false;
            Debug.Log($"⚠️ [TakeDamage] {name} was shut down (offline).");
        }

        NetworkGameManager.Instance?.RecalculateNetworkHealth();
    }

    public virtual void RepairDevice(float amount)
    {
        if (!IsServer) return;

        if (!IsOnline.Value && CurrentHealth.Value == 0)
        {
            CurrentHealth.Value = Mathf.Min(MaxHealth, amount);
            IsOnline.Value = true;
            Debug.Log($"🔌 [RepairDevice] {name} rebooted with {CurrentHealth.Value} HP.");
        }
        else
        {
            float oldHealth = CurrentHealth.Value;
            CurrentHealth.Value = Mathf.Clamp(CurrentHealth.Value + amount, 0f, MaxHealth);
            Debug.Log($"🛠️ [RepairDevice] {name} healed {oldHealth} → {CurrentHealth.Value}");
        }

        UpdateHealthUI();
        UpdateHealthUIClientRpc();
        NetworkGameManager.Instance?.RecalculateNetworkHealth();
    }

    private void UpdateHealthUI()
    {
        if (CanvasRoot == null) return;

        Transform healthTransform = CanvasRoot.Find("DesktopBackground/DeviceHealthText");
        if (healthTransform == null) return;

        var text = healthTransform.GetComponent<TextMeshProUGUI>();
        if (text != null)
        {
            text.text = $"{CurrentHealth.Value:0}%";
        }
    }

    public void LogCardUse(string playerName, string logtext)
    {
        if (!IsServer) return;

        string timestamp = System.DateTime.Now.ToString("HH:mm:ss");
        if (interactionLog.Count >= 3) interactionLog.RemoveAt(0);
        interactionLog.Add(new DeviceLogEntry(playerName, logtext, timestamp));
        AddLogEntryClientRpc(playerName, logtext, timestamp);
        OnLogChanged?.Invoke();
    }

    public List<DeviceLogEntry> GetInteractionLog()
    {
        return new List<DeviceLogEntry>(interactionLog);
    }





    //Applied Effects:

    public virtual void ApplyAntimalwareEffect(int defenseCharges, int maxAntimalwareCharges)
    {
        if (!IsServer) return;



        // 🧹 Logic Bomb disarm logic
        if (IsLogicBombActive.Value)
        {

            IsLogicBombActive.Value = false;
            LogicBombTimer.Value = 0f;

            if (logicBombRoutine != null)
            {
                StopCoroutine(logicBombRoutine);
                logicBombRoutine = null;
            }

            RemoveLogicBombIndicator();

            if (NetworkObject != null)
            {
                HideLogicBombUIClientRpc(); // 🧹 Will self-filter on each client
            }
        }

        AntimalwareCharges.Value = Mathf.Clamp(AntimalwareCharges.Value + defenseCharges, 0, maxAntimalwareCharges);

        if (IsWormActive.Value && AntimalwareCharges.Value > 0)
        {
            AntimalwareCharges.Value = Mathf.Max(0, AntimalwareCharges.Value - 1);
            RemoveWorm();
        }

        UpdateAntimalwareDefenseUI();
    }

    public void ApplyWormEffect(float damagePerTick, float intervalSeconds, float spreadInterval)
    {
        if (!IsServer) return;
        if (AntimalwareCharges.Value > 0)
        {
            AntimalwareCharges.Value = Mathf.Max(0, AntimalwareCharges.Value - 1);
            return;
        }

        IsWormActive.Value = true;
        OnWormActiveChanged(false, true);
        wormCoroutine = StartCoroutine(WormDamageRoutine(damagePerTick, intervalSeconds));
        wormSpreadCoroutine = StartCoroutine(WormSpreadRoutine(spreadInterval));
    }

    public void ApplyBotDetectionEffect(float duration)
    {
        if (!IsServer) return;

        // Check for Man-In-The-Middle card
        if (IsMitmActiveVar())
        {
            Debug.Log($"🕵️ [MITM] Bot Detection blocked on {name}.");
            return;
        }

        BotDetectionTimer.Value = duration;
        BotDetectionSeconds.Value = Mathf.CeilToInt(duration);
        RestartBotDetectionCountdownUIClientRpc();
        IsBotDetectionActive.Value = true;
    }
    public void ApplyLogicBombEffect(float duration)
    {
        if (!IsServer) return;

        if (IsLogicBombActive.Value)
        {
            return;
        }

        IsLogicBombActive.Value = true;
        LogicBombTimer.Value = duration;


        if (logicBombRoutine == null)
            logicBombRoutine = StartCoroutine(LogicBombCountdownRoutine());

        ShowLogicBombUIClientRpc(duration); // ✔ Attacker-only filter is internal
    }

    public FirewallApplyResult ApplyFirewallEffect(float initialDuration)
    {
        if (!IsServer) return FirewallApplyResult.Invalid;

        //Check fpr Man-In-The-Middle card
        if (IsMitmActiveVar() && this is WAPDevice)
        {
            Debug.Log($"🕵️ [MITM] Firewall blocked on {name}.");
            return FirewallApplyResult.Invalid;
        }

        if (IsFirewallActive.Value && !IsFirewallTimerActive.Value)
        {
            Debug.Log($"⚠️ [Firewall] Firewall already present on {name} in dormant state.");
            return FirewallApplyResult.AlreadyPresent;
        }

        if (IsFirewallTimerActive.Value)
        {
            Debug.Log($"🧱 [Firewall] Active on {name}. Playing Firewall again does nothing.");
            return FirewallApplyResult.Invalid;
        }

        IsFirewallActive.Value = true;
        IsFirewallTimerActive.Value = false;
        FirewallTimer.Value = initialDuration;
        hasExtendedDormantFirewall = false;

        Debug.Log($"🛡️ [Firewall] Firewall installed on {name} with {initialDuration}s dormant protection.");
        return FirewallApplyResult.Applied;
    }

    public void ApplyDDoSEffect(float duration)
    {
        if (!IsServer) return;

        // Block DDoS if Bot Detection is active
        if (IsBotDetectionActive.Value)
        {
            Debug.Log($"🛡️ [DDoS] Blocked by Bot Detection on {name}.");
            return;
        }


        IsDDoSActive.Value = true;
        DDoSTimer.Value = duration;

        if (ddosCoroutine != null)
            StopCoroutine(ddosCoroutine);

        ddosCoroutine = StartCoroutine(DDoSTimerCountdown());
    }

    public virtual void ApplyEncryption(float duration)
    {
        Debug.LogWarning($"{name}: Encryption effect not supported on this device.");
    }


    public virtual void ApplyMitm(float duration)
    {
        Debug.LogWarning($"{name}: MITM effect not supported on this device.");
    }






    //Antimalware Card

    private void OnAntimalwareChargesChanged(int previous, int current) => UpdateAntimalwareDefenseUI();


    public virtual bool ConsumeAntimalwareCharge()
    {
        if (!IsServer || AntimalwareCharges.Value <= 0) return false;

        AntimalwareCharges.Value--;
        return true;
    }


    public void UpdateAntimalwareDefenseUI()
    {
        if (antimalwareStatusText == null && CanvasRoot != null)
        {
            Transform status = CanvasRoot.Find("DesktopBackground/AntimalwareStatusText");
            if (status != null) antimalwareStatusText = status.GetComponent<TextMeshProUGUI>();
        }

        if (antimalwareStatusText != null)
        {
            antimalwareStatusText.text = $"{AntimalwareCharges.Value}";
        }

        if (botDetectionTimerText == null && CanvasRoot != null)
        {
            Debug.LogWarning($"⚠️ [UpdateAntimalwareDefenseUI] CanvasRoot {CanvasRoot} not assigned.");
            Transform botTimerText = CanvasRoot.Find("DesktopBackground/BotDetectionTimerText");
            if (botTimerText != null)
                botDetectionTimerText = botTimerText.GetComponent<TextMeshProUGUI>();
        }
    }


    //WormCard

    public void RemoveWorm()
    {
        if (!IsServer || !IsWormActive.Value) return;

        IsWormActive.Value = false;

        if (wormCoroutine != null) StopCoroutine(wormCoroutine);
        if (wormSpreadCoroutine != null) StopCoroutine(wormSpreadCoroutine);
    }

    public void UpdateWormUI()
    {
        if (CanvasRoot == null) return;

        Transform slots = CanvasRoot.Find("DesktopBackground/IndicatorSlots");
        if (slots == null) return;

        bool indicatorExists = slots.Cast<Transform>()
            .SelectMany(slot => slot.Cast<Transform>())
            .Any(child => child.name == "WormIndicator");

        if (IsWormActive.Value && !indicatorExists)
        {
            foreach (Transform slot in slots)
            {
                if (slot.childCount == 0)
                {
                    // Create a new worm indicator in the first empty slot
                    if (wormIndicatorPrefab == null)
                    {
                        Debug.LogWarning("⚠️ [UpdateWormUI] wormIndicatorPrefab is not assigned.");
                        return;
                    }
                    GameObject newIndicator = Instantiate(wormIndicatorPrefab, slot);
                    newIndicator.name = "WormIndicator";

                    RectTransform rt = newIndicator.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchoredPosition = Vector2.zero;
                        rt.localScale = Vector3.one;
                        rt.localRotation = Quaternion.identity;
                    }
                    break;
                }
            }
        }
        else if (!IsWormActive.Value)
        {
            foreach (Transform slot in slots)
                foreach (Transform child in slot)
                    Destroy(child.gameObject);
        }
    }

    private void OnWormActiveChanged(bool previous, bool current) => UpdateWormUI();

    private DeviceBase FindWormSpreadTarget()
    {
        if (connectedDevices == null || connectedDevices.Count == 0)
            return null;

        var candidates = connectedDevices
            .Where(d => d != null && !d.IsWormActive.Value)
            .ToList();

        if (candidates.Count == 0)
            return null;

        int minCharges = candidates.Min(d => d.AntimalwareCharges.Value);

        var lowestOptions = candidates
            .Where(d => d.AntimalwareCharges.Value == minCharges)
            .ToList();

        return lowestOptions[Random.Range(0, lowestOptions.Count)];
    }

    private IEnumerator WormDamageRoutine(float damagePerTick, float interval)
    {
        while (IsWormActive.Value)
        {
            if (IsServer)
                TakeDamage(damagePerTick);

            yield return new WaitForSeconds(interval);
        }
    }

    private IEnumerator WormSpreadRoutine(float spreadInterval)
    {
        while (IsWormActive.Value)
        {
            yield return new WaitForSeconds(spreadInterval);

            if (!IsServer) continue;

            DeviceBase target = FindWormSpreadTarget();
            if (target == null) continue;

            if (target.AntimalwareCharges.Value > 0)
            {
                target.AntimalwareCharges.Value = Mathf.Max(0, target.AntimalwareCharges.Value - 1);
            }
            else
            {
                target.ApplyWormEffect(0.5f, 1f, 30f);
            }
        }
    }




    //Bot Detection Card



    public void RestartBotDetectionCountdownUI()
    {
        int seconds = Mathf.CeilToInt(BotDetectionTimer.Value);

        // Try to (re)bind if needed
        if (botDetectionTimerText == null)
        {
            if (CanvasRoot != null)
            {
                var t = CanvasRoot.Find("DesktopBackground/BotDetectionTimerText");
                if (t != null) botDetectionTimerText = t.GetComponent<TextMeshProUGUI>();
            }

            if (botDetectionTimerText == null)
            {
                Debug.LogWarning($"⚠️ [BotDetectUI] No CanvasRoot/TimerText yet on {name}. Will init when canvas opens.");
                return; // ← prevent NRE
            }
        }

        if (seconds > 0)
        {
            botDetectionTimerText.text = ToMMSS(seconds);
            botDetectionTimerText.gameObject.SetActive(true);
        }
        else
        {
            botDetectionTimerText.text = "00:00";
            botDetectionTimerText.gameObject.SetActive(false);
        }


    }

    private void OnBotDetectionSecondsChanged(int prev, int current)
    {
        // Bind once, if needed
        if (botDetectionTimerText == null && CanvasRoot != null)
        {
            var t = CanvasRoot.Find("DesktopBackground/BotDetectionTimerText");
            if (t != null) botDetectionTimerText = t.GetComponent<TextMeshProUGUI>();
        }
        if (botDetectionTimerText == null) return; // UI not spawned yet — that's fine

        if (current > 0)
        {
            botDetectionTimerText.text = ToMMSS(current);
            if (!botDetectionTimerText.gameObject.activeSelf)
                botDetectionTimerText.gameObject.SetActive(true);
        }
        else
        {
            // 0 or less → hide
            botDetectionTimerText.text = "00:00";
            if (botDetectionTimerText.gameObject.activeSelf)
                botDetectionTimerText.gameObject.SetActive(false);
        }
    }

    private void OnBotDetectionActiveChanged(bool wasActive, bool isActive)
    {
        if (!isActive && botDetectionTimerText != null)
        {
            // Ensure it’s fully hidden when the effect ends
            botDetectionTimerText.text = "00:00";
            botDetectionTimerText.gameObject.SetActive(false);
        }
    }




    //Logic Bomb Card



    private IEnumerator LogicBombCountdownRoutine()
    {
        while (LogicBombTimer.Value > 0f)
        {
            LogicBombTimer.Value -= Time.deltaTime;
            yield return null;
        }

        float radius = 15f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);

        foreach (Collider2D hit in hits)
        {
            DeviceBase device = hit.GetComponent<DeviceBase>();
            if (device == null)
                continue;

            if (device.AntimalwareCharges.Value > 0)
            {
                device.AntimalwareCharges.Value -= 1;
            }
            else
            {
                device.TakeDamage(40f);
            }

            device.RemoveLogicBombIndicator();
        }

        IsLogicBombActive.Value = false;
        LogicBombTimer.Value = 0f;

        if (logicBombRoutine != null)
        {
            StopCoroutine(logicBombRoutine);
            logicBombRoutine = null;
        }

        RemoveLogicBombIndicator();
        HideLogicBombUIClientRpc();
    }

    public void RemoveLogicBombIndicator()
    {
        if (activeLogicBombUI != null)
        {
            Destroy(activeLogicBombUI);
            activeLogicBombUI = null;

            HideLogicBombUIClientRpc();
        }
    }

    public void RestartLogicBombCountdownUI(float _newTime)
    {
        // UI exists + restart the polling loop
        if (activeLogicBombUI == null || logicBombTimerText == null)
            ShowLogicBombUIClientRpc(LogicBombTimer.Value);

        if (logicBombUICoroutine != null)
            StopCoroutine(logicBombUICoroutine);

        logicBombUICoroutine = StartCoroutine(UpdateLogicBombTimerUI());

        // Server keeps owning the true timer & countdown routine
        if (IsServer && IsLogicBombActive.Value)
            StartLogicBombCountdownIfMissing();
    }

    private void StartLogicBombCountdownIfMissing()
    {
        if (logicBombRoutine == null && LogicBombTimer.Value > 0f)
        {
            logicBombRoutine = StartCoroutine(LogicBombCountdownRoutine());
        }
    }

    private IEnumerator UpdateLogicBombTimerUI()
    {
        while (IsLogicBombActive.Value && logicBombTimerText != null)
        {
            float timeLeft = LogicBombTimer.Value;
            int totalSeconds = Mathf.CeilToInt(timeLeft);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            logicBombTimerText.text = $"{minutes:00}:{seconds:00}";

            yield return new WaitForSeconds(0.25f);
        }
    }



    //DDoS Card


    public void ShowDDoSCanvasFromPrefab(GameObject ddoSCanvasPrefab)
    {
        if (!IsDDoSActive.Value) return;
        if (ddosUIInstance != null) return;

        ddosUIInstance = Instantiate(ddoSCanvasPrefab, StatusCanvasRoot ?? transform);
        var canvas = ddosUIInstance.GetComponent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.WorldSpace) canvas.renderMode = RenderMode.WorldSpace;

        var timerText = ddosUIInstance.GetComponentInChildren<TextMeshProUGUI>();
        if (timerText != null) StartCoroutine(UpdateDDoSTimerUI(timerText, ddosUIInstance));
    }

    private IEnumerator DDoSTimerCountdown()
    {
        while (IsDDoSActive.Value && DDoSTimer.Value > 0f)
        {
            DDoSTimer.Value -= 0.25f;
            yield return new WaitForSeconds(0.25f);
        }

        IsDDoSActive.Value = false;
        DDoSTimer.Value = 0f;
        ddosCoroutine = null;
    }



    public IEnumerator UpdateDDoSTimerUI(TextMeshProUGUI timerText, GameObject canvasObject)
    {
        while (IsDDoSActive.Value)
        {
            float timeLeft = DDoSTimer.Value;

            int minutes = Mathf.FloorToInt(timeLeft / 60f);
            int seconds = Mathf.FloorToInt(timeLeft % 60f);
            timerText.text = $"{minutes:00}:{seconds:00}";
            yield return new WaitForSeconds(0.2f);
        }

        if (canvasObject != null)
            Destroy(canvasObject);
    }


    //Patching Card

    public IEnumerator HealOverTime(int totalSeconds, float healPerSecond)
    {
        if (!IsServer)
        {
            Debug.Log($"⛔ [HealOverTime] Ignored on client: {name}");
            yield break;
        }

        Debug.Log($"🩹 [HealOverTime] Started on {name} for {totalSeconds}s @ {healPerSecond}/s");

        int secondsElapsed = 0;

        while (secondsElapsed < totalSeconds && CurrentHealth.Value < MaxHealth)
        {
            RepairDevice(healPerSecond);
            UpdateHealthUIClientRpc();
            secondsElapsed++;

            yield return new WaitForSeconds(1f);
        }

        Debug.Log($"✅ [HealOverTime] Finished on {name} after {secondsElapsed}s");
    }


    //FirewallCard



    public FirewallExtendResult TryExtendFirewallTimer(float extraTime)
    {
        if (!IsServer) return FirewallExtendResult.Invalid;

        if (!IsFirewallActive.Value)
        {
            Debug.Log($"❌ [Firewall] Cannot extend — no firewall installed on {name}.");
            return FirewallExtendResult.NoFirewallPresent;
        }

        if (!IsFirewallTimerActive.Value)
        {
            if (hasExtendedDormantFirewall)
            {
                Debug.Log($"⚠️ [Firewall] Dormant firewall already extended once on {name}.");
                return FirewallExtendResult.AlreadyExtendedDormant;
            }

            FirewallTimer.Value += extraTime;
            hasExtendedDormantFirewall = true;

            Debug.Log($"🩹 [Firewall] Extended dormant firewall timer to {FirewallTimer.Value:0}s on {name}.");
            return FirewallExtendResult.Extended;
        }
        Debug.Log($"⚠️ [Firewall] Cannot extend — firewall timer already active on {name}.");
        return FirewallExtendResult.Invalid;
    }

    private IEnumerator FirewallCountdownRoutine()
    {
        while (FirewallTimer.Value > 0f)
        {
            FirewallTimer.Value -= Time.deltaTime;
            yield return null;
        }

        Debug.Log($"⏲️ [Firewall] Timer ended on {name}. Firewall removed.");

        IsFirewallActive.Value = false;
        IsFirewallTimerActive.Value = false;
        hasExtendedDormantFirewall = false;


        HideFirewallCanvasClientRpc();
    }

    private IEnumerator UpdateFirewallTimerUI()
    {
        // 🕒 Wait until the NetworkVariable becomes true
        while (!IsFirewallTimerActive.Value)
        {
            yield return null;
        }

        // ✅ Now the timer is active, begin countdown display
        while (IsFirewallTimerActive.Value)
        {
            float timeLeft = FirewallTimer.Value;
            int totalSeconds = Mathf.CeilToInt(timeLeft);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            if (firewallTimerText != null)
                firewallTimerText.text = $"{minutes:00}:{seconds:00}";

            yield return new WaitForSeconds(0.25f);
        }
    }

    public bool CanExtendDormantFirewall()
    {
        return IsFirewallActive.Value && !IsFirewallTimerActive.Value && !hasExtendedDormantFirewall;
    }

    public void TriggerFirewall(GameObject triggeringPlayer)
    {
        IsFirewallTimerActive.Value = true;

        Debug.Log($"🔥 [Firewall] Triggered on {name} by {triggeringPlayer.name}. Timer: {FirewallTimer.Value:0}s");

        ShowFirewallCanvasClientRpc();
        StartCoroutine(FirewallCountdownRoutine());

    }



    //Encryption Card
    public virtual bool IsEncryptionActiveVar()
    {
        return false;
    }

    public virtual float GetEncryptionTimer()
    {
        return 0f;
    }

    public virtual float IncreaseEncryptionTimer(float newDuration)
    {
        Debug.LogWarning($"{name}: Encryption timer not supported on this device.");
        return 0f;
    }

    [ClientRpc]
    public virtual void RestartUICountdownClientRpc(float newTimer)
    {
        // Optionally implement in derived class
    }


    // Man-In-The-Middle Card
    public virtual bool IsMitmActiveVar()
    {
        return false;
    }

    [ClientRpc]
    public virtual void ShowMITMCanvasClientRpc()
    {
        // Optionally implement in derived class
    }


    //Network Calls
    [ServerRpc(RequireOwnership = false)]
    public void RequestTriggerFirewallServerRpc(NetworkObjectReference playerRef)
    {
        if (playerRef.TryGet(out var playerNetworkObject))
        {
            var triggeringPlayer = playerNetworkObject.gameObject;
            TriggerFirewall(triggeringPlayer);
            LogCardUse(triggeringPlayer.name, "Firewall triggered by interaction.");
        }
        else
        {
            Debug.LogWarning($"⚠️ [Firewall] Could not resolve triggering player from reference.");
        }

    }

    [ClientRpc]
    public void UpdateHealthUIClientRpc(ClientRpcParams rpcParams = default)
    {
        UpdateHealthUI();
    }

    [ClientRpc]
    public void AddLogEntryClientRpc(string player, string logtext, string timestamp)
    {
        if (IsHost) return;

        if (interactionLog.Count >= 3)
            interactionLog.RemoveAt(0);

        interactionLog.Add(new DeviceLogEntry(player, logtext, timestamp));
        OnLogChanged?.Invoke();
    }

    [ClientRpc]
    public void ShowLogicBombUIClientRpc(float _duration)
    {
        // Only attackers see the logic-bomb UI
        if (!IsLocalPlayerAttacker())
        {
            Debug.Log($"👤 [LogicBombUI] Local player is not an attacker — skipping UI for {name}");
            return;
        }

        // Spawn once and parent under CanvasHolder if present
        if (activeLogicBombUI == null)
        {
            if (logicBombEffectUIPrefab == null)
            {
                Debug.LogWarning($"❌ [LogicBombUI] No prefab assigned on {name}");
                return;
            }

            activeLogicBombUI = Instantiate(logicBombEffectUIPrefab, StatusCanvasRoot ?? transform);
            activeLogicBombUI.name = "LogicBombCanvas(Clone)";

            // Make sure it's WorldSpace if the prefab has a Canvas
            var canvas = activeLogicBombUI.GetComponent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace)
                canvas.renderMode = RenderMode.WorldSpace;

            // Find the countdown label (be tolerant of prefab hierarchy)
            Transform t =
                activeLogicBombUI.transform.Find("LogicBombTimerText");

            logicBombTimerText = t != null
                ? t.GetComponent<TMPro.TextMeshProUGUI>()
                : activeLogicBombUI.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        }

        activeLogicBombUI.SetActive(true);

        // (Re)start the UI updater that derives from LogicBombTimer.Value
        if (logicBombUICoroutine != null)
        {
            StopCoroutine(logicBombUICoroutine);
            logicBombUICoroutine = null;
        }
        if (logicBombTimerText != null)
        {
            if (logicBombUICoroutine != null)
                StopCoroutine(logicBombUICoroutine);
            logicBombUICoroutine = StartCoroutine(UpdateLogicBombTimerUI());
        }
        else
        {
            Debug.LogWarning("⚠️ [LogicBombUI] Could not find countdown TextMeshProUGUI.");
        }
    }

    [ClientRpc]
    public void HideLogicBombUIClientRpc()
    {
        // 🔒 Only attacker clients should destroy their UI
        var localPlayer = NetworkManager.Singleton.LocalClient?.PlayerObject;

        if (localPlayer != null)
        {
            var role = localPlayer.GetComponent<PlayerRole>();
            if (role != null && role.AssignedRole.Value != RoleType.Attacker)
            {
                return; // ❌ Ignore if not attacker
            }
        }

        if (activeLogicBombUI != null)
        {
            Destroy(activeLogicBombUI);
            activeLogicBombUI = null;
        }

        if (logicBombUICoroutine != null)
        {
            StopCoroutine(logicBombUICoroutine);
            logicBombUICoroutine = null;
        }

        if (logicBombTimerText != null)
        {
            logicBombTimerText.text = "00:00";
            logicBombTimerText.gameObject.SetActive(false);
        }
    }

    [ClientRpc]
    public void RestartLogicBombUICountdownClientRpc(float newTime, ClientRpcParams rpcParams = default)
    {
        if (!IsLocalPlayerAttacker()) return;
        RestartLogicBombCountdownUI(newTime);
    }
    [ClientRpc]
    public void RestartBotDetectionCountdownUIClientRpc(ClientRpcParams rpcParams = default)
    {
        RestartBotDetectionCountdownUI();
    }


    [ClientRpc]
    public void ShowFirewallCanvasClientRpc()
    {
        if (firewallCanvasPrefab == null)
        {
            Debug.LogWarning("❌ [Firewall] No prefab assigned.");
            return;
        }

        activeFirewallUI = Instantiate(firewallCanvasPrefab, StatusCanvasRoot ?? transform);
        firewallTimerText = activeFirewallUI.transform.Find("FirewallTimerText")?.GetComponent<TextMeshProUGUI>();
        if (firewallUICoroutine != null)
            StopCoroutine(firewallUICoroutine);
        firewallUICoroutine = StartCoroutine(UpdateFirewallTimerUI());
    }

    [ClientRpc]
    public void HideFirewallCanvasClientRpc(ClientRpcParams rpcParams = default)
    {
        if (firewallUICoroutine != null)
        {
            StopCoroutine(firewallUICoroutine);
            firewallUICoroutine = null;
        }

        // Destroy and null the UI GameObject
        if (activeFirewallUI != null)
        {
            Destroy(activeFirewallUI);
            activeFirewallUI = null;
        }

        // Reset the timer text
        if (firewallTimerText != null)
        {
            firewallTimerText.text = "00:00";
            firewallTimerText.gameObject.SetActive(false);
        }
    }




    //Helper Methods
    public bool IsLocalPlayerAttacker()
    {
        foreach (var player in GameObject.FindGameObjectsWithTag("Player"))
        {
            bool isOwner = player.GetComponent<NetworkObject>()?.IsOwner == true;
            var role = player.GetComponent<PlayerRole>();

            if (isOwner && role != null && role.AssignedRole.Value == RoleType.Attacker)
            {
                return true;
            }
        }
        return false;
    }


    public bool IsDevicePlayerAttacker(GameObject playerObject)
    {
        var role = playerObject.GetComponent<PlayerRole>();
        return role != null && role.AssignedRole.Value == RoleType.Attacker;
    }

    internal void ApplyManInTheMiddleEffect(float duration)
    {
        throw new System.NotImplementedException();
    }

    private static string ToMMSS(int totalSeconds)
    {
        if (totalSeconds < 0) totalSeconds = 0;
        int m = totalSeconds / 60;
        int s = totalSeconds % 60;
        return $"{m:00}:{s:00}";
    }

}

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class PatchingCanvasController : MonoBehaviour
{
    [Header("Visual Feedback")]
    public Image healIcon;
    public Image timerIcon;
    public Image defenseIcon;
    public Sprite healEnabled;
    public Sprite healDisabled;
    public Sprite timerEnabled;
    public Sprite timerDisabled;
    public Sprite defenseEnabled;
    public Sprite defenseDisabled;

    [Header("Warning UI")]
    public TextMeshProUGUI warningText;

    [Header("Patch Option Buttons")]
    public Button healButton;
    public Button timerButton;
    public Button defenseButton;
    private CardInstance activeCard;

    [Header("Control")]
    public Button cancelButton;

    private PlayerCardManager playerCardManager;
    private DeviceBase currentDevice;


    public void ShowOptions(CardInstance cardInstance, PlayerCardManager playerCardManager, DeviceBase device, bool canHeal, bool canExtendTimer, bool canRefillDefense)
    {
        currentDevice = device;
        this.playerCardManager = playerCardManager;
        this.activeCard = cardInstance;

        gameObject.SetActive(true); // Ensure canvas is active before layout operations
        Canvas.ForceUpdateCanvases(); // Force Unity to rebuild layout now

        // Reset listeners
        if (healButton != null)
        {
            healButton.onClick.RemoveAllListeners();
            healButton.onClick.AddListener(ApplyHeal);
            healButton.interactable = canHeal;
            healIcon.sprite = canHeal ? healEnabled : healDisabled;
        }

        if (timerButton != null)
        {
            timerButton.onClick.RemoveAllListeners();
            timerButton.onClick.AddListener(ApplyTimer);
            timerButton.interactable = canExtendTimer;
            timerIcon.sprite = canExtendTimer ? timerEnabled : timerDisabled;
        }

        if (defenseButton != null)
        {
            defenseButton.onClick.RemoveAllListeners();
            defenseButton.onClick.AddListener(ApplyDefense);
            defenseButton.interactable = canRefillDefense;
            defenseIcon.sprite = canRefillDefense ? defenseEnabled : defenseDisabled;
        }

        if (warningText != null) warningText.gameObject.SetActive(false);
    }



    private bool ReadyToSend() => currentDevice != null && playerCardManager != null;

    public void ApplyHeal()
    {
        if (healButton != null && !healButton.interactable)
        {
            Debug.Log("❌ [ApplyHeal] Heal attempted while button was not interactable.");
            return;
        }
        Debug.Log($"🩹 [ApplyHeal] Attempting to heal device: {currentDevice?.name}");


        if (!ReadyToSend()) return;

        Debug.Log("💊 [ApplyHeal] Sending heal to server...");
        playerCardManager.ApplyPatchingHealServerRpc(currentDevice.NetworkObject.NetworkObjectId, activeCard.instanceId);

        Finish();
    }



    public void ApplyTimer()
    {
        if (!ReadyToSend())
        {
            Debug.LogWarning("⛔ [ApplyTimer] Cannot apply — either not server or device/player missing.");
            return;
        }

        Debug.Log($"⏱️ [ApplyTimer] Sending ServerRpc for device {currentDevice.name}, card ID: {activeCard.instanceId}");

        playerCardManager.ApplyPatchingTimerServerRpc(currentDevice.NetworkObject.NetworkObjectId, activeCard.instanceId);



        Finish();
    }

    public void ApplyDefense()
    {
        if (!ReadyToSend()) return;

        playerCardManager.ApplyPatchingDefenseServerRpc(currentDevice.NetworkObject.NetworkObjectId, activeCard.instanceId);

        Finish();
    }


    private void Finish()
    {
        gameObject.SetActive(false);
    }

    public void ShowWarning(string message, float duration = 2f)
    {
        if (warningText == null) return;
        warningText.text = message;
        warningText.gameObject.SetActive(true);
        StartCoroutine(HideWarningAfterDelay(duration));
    }

    private IEnumerator HideWarningAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        warningText.gameObject.SetActive(false);
    }

    public void HideCanvas()
    {
        activeCard = null;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!gameObject.activeSelf || currentDevice == null)
            return;

        // ✅ HEAL CHECK
        bool canHeal = currentDevice.CurrentHealth.Value < currentDevice.MaxHealth;
        if (healButton != null)
        {
            healButton.interactable = canHeal;
            if (healIcon != null)
                healIcon.sprite = canHeal ? healEnabled : healDisabled;
        }

        bool canExtendTimer =
    currentDevice.IsLogicBombActive.Value ||
    (currentDevice.IsBotDetectionActive.Value && currentDevice.BotDetectionTimer.Value < 60f) ||
    currentDevice.IsFirewallTimerActive.Value ||
    currentDevice.IsEncryptionActiveVar() ||
    currentDevice.CanExtendDormantFirewall();


        if (timerButton != null)
        {
            timerButton.interactable = canExtendTimer;
            if (timerIcon != null)
                timerIcon.sprite = canExtendTimer ? timerEnabled : timerDisabled;
        }

        // ✅ DEFENSE CHECK
        bool canRefill = currentDevice.AntimalwareCharges.Value < 3;
        if (defenseButton != null)
        {
            defenseButton.interactable = canRefill;
            if (defenseIcon != null)
                defenseIcon.sprite = canRefill ? defenseEnabled : defenseDisabled;
        }
    }


}

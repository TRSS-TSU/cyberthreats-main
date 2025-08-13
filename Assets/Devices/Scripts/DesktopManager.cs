using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Linq;
using System.Collections;

public class DesktopManager : MonoBehaviour
{

    [Header("Desktop UI Elements")]
    [SerializeField] private Button desktopCloseButton;
    public TextMeshProUGUI antimalwareStatusText;
    public TextMeshProUGUI botDetectionTimerText;
    public TextMeshProUGUI deviceHealthText;
    public TextMeshProUGUI deviceNameText;
    public TextMeshProUGUI logText;
    public Transform indicatorSlots;
    private DeviceBase device;
    private Coroutine botDetectionCountdownRoutine;


    public void Setup(DeviceBase linkedDevice)
    {
        device = linkedDevice;

        // ───────────────────────────────────────────────────────────
        // ✖ Close button wiring
        // ───────────────────────────────────────────────────────────
        if (desktopCloseButton != null)
        {
            desktopCloseButton.onClick.RemoveAllListeners();
            desktopCloseButton.onClick.AddListener(() =>
            {
                gameObject.SetActive(false);
            });
        }

        // ───────────────────────────────────────────────────────────
        // 🖥️ Link UI ↔ device
        // ───────────────────────────────────────────────────────────
        if (device != null)
        {
            device.CanvasRoot = transform;
            device.antimalwareStatusText = antimalwareStatusText;
            device.botDetectionTimerText = botDetectionTimerText;   // <— key assignment
            device.UpdateAntimalwareDefenseUI();
            device.UpdateWormUI();
            device.RestartBotDetectionCountdownUI();


            // Device Name
            if (deviceNameText != null)
                deviceNameText.text = device.GetDeviceName();

            // Health read-out & live binding
            if (deviceHealthText != null)
            {
                deviceHealthText.text = $"{device.CurrentHealth.Value:0}%";
                device.CurrentHealth.OnValueChanged += (oldV, newV) =>
                    deviceHealthText.text = $"{newV:0}%";
            }

            // Log text
            if (logText != null)
            {
                RefreshLogText();
                device.OnLogChanged -= RefreshLogText;   // avoid dupes
                device.OnLogChanged += RefreshLogText;
            }
        }

        // Bind health again after re-setup
        device.CurrentHealth.OnValueChanged -= UpdateHealthDisplay;
        device.CurrentHealth.OnValueChanged += UpdateHealthDisplay;

        // ───────────────────────────────────────────────────────────
        // ⏳ Bot-Detection countdown coroutine (NEW)
        // ───────────────────────────────────────────────────────────
        if (botDetectionCountdownRoutine != null)
            StopCoroutine(botDetectionCountdownRoutine);

        if (device != null && device.IsBotDetectionActive.Value)
            botDetectionCountdownRoutine = StartCoroutine(BotDetectionCountdownRoutine());
    }


    private void RefreshLogText()
    {
        if (logText == null || device == null) return;

        var logs = device.GetInteractionLog().AsEnumerable().Reverse();

        logText.text = string.Join("\n", logs.Select(e =>
            $"{e.timestampText} - {e.cardName}"));
    }

    private IEnumerator BotDetectionCountdownRoutine()
    {
        while (device != null && device.IsBotDetectionActive.Value)
        {
            if (botDetectionTimerText != null)
            {
                float totalSeconds = device.BotDetectionSeconds.Value;

                int minutes = Mathf.FloorToInt(totalSeconds / 60f);
                int seconds = Mathf.FloorToInt(totalSeconds % 60f);

                string formattedTime = string.Format("{0:00}:{1:00}", minutes, seconds);

                botDetectionTimerText.text = $"{formattedTime}";
            }

            yield return new WaitForSeconds(0.01f);
        }

    }


    void OnDisable()
    {
        if (botDetectionCountdownRoutine != null)
        {
            StopCoroutine(botDetectionCountdownRoutine);
            botDetectionCountdownRoutine = null;
        }

        if (device != null)
        {
            device.OnLogChanged -= RefreshLogText;
            device.CurrentHealth.OnValueChanged -= UpdateHealthDisplay;
        }
    }


    private void UpdateHealthDisplay(float oldValue, float newValue)
    {
        if (deviceHealthText != null)
            deviceHealthText.text = $"{newValue:0}%";
    }


}

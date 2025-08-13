using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;
using System.Collections;


public class ComputerDevice : DeviceBase, IInteractable
{

    private GameObject activeRansomwareUI;
    private TMPro.TextMeshProUGUI ransomwareCountdownText;
    public GameObject ransomwareCanvasPrefab;
    public NetworkVariable<bool> IsRansomwareActive = new NetworkVariable<bool>(false);
    public NetworkVariable<float> RansomwareTimer = new NetworkVariable<float>(0f);
    public void HandleInteraction(GameObject playerObject)
    {


        var controller = playerObject.GetComponent<CharacterControllerV1>();
        if (controller == null || (!controller.IsOwner && !NetworkManager.Singleton.IsHost)) return;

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

                    return; // Don't proceed with interaction on client — server handles it
                }

                if (IsFirewallTimerActive.Value)
                {
                    Debug.Log($"🧱 [Firewall] {name} access blocked for local attacker {playerObject.name}.");
                    return;
                }
            }
        }


        if (!IsDevicePlayerAttacker(playerObject)) // Defender assumed if not attacker
        {
            if (IsRansomwareActive.Value)
            {
                ShowRansomwareCanvasToPlayer(controller);
                return;
            }
        }

        if (IsDDoSActive.Value)
        {
            Debug.Log($"💥 [DDoS] {name} is under DDoS attack. Cannot interact.");
            ShowDDoSCanvasFromPrefab(ddoSCanvasPrefab);
            return;
        }

        controller.ShowComputerCanvas(this); // Defender or Attacker fallback
        UpdateAntimalwareDefenseUI();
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



    public void ApplyRansomwareEffect(float duration)
    {
        if (!IsServer) return;

        IsRansomwareActive.Value = true;
        RansomwareTimer.Value = duration;
    }

    public void CancelRansomwareEffect()
    {
        if (!IsServer) return;

        IsRansomwareActive.Value = false;
        RansomwareTimer.Value = 0f;
    }



    private void ShowRansomwareCanvasToPlayer(CharacterControllerV1 controller)
    {
        Debug.Log($"🧪 Instantiating RansomwareCanvas on {name} for {controller.name}");
        if (ransomwareCanvasPrefab == null)
        {
            Debug.LogWarning($"❌ [Ransomware] No ransomwareCanvasPrefab assigned on {name}");
            return;
        }

        if (activeRansomwareUI != null)
        {
            Debug.Log("⚠️ [Ransomware] Ransomware UI already shown");
            return;
        }

        activeRansomwareUI = Instantiate(ransomwareCanvasPrefab);
        activeRansomwareUI.SetActive(true);

        Canvas canvas = activeRansomwareUI.GetComponent<Canvas>();
        if (canvas != null)
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // Hook up Countdown Text
        Transform countdownT = activeRansomwareUI.transform.Find("DesktopBackground/Countdown/CountdownText");
        if (countdownT != null)
        {
            ransomwareCountdownText = countdownT.GetComponent<TMPro.TextMeshProUGUI>();
            StartCoroutine(UpdateRansomwareCountdown(ransomwareCountdownText));
        }
        Transform btn = activeRansomwareUI.transform.Find("DesktopBackground/PayRansomButton");
        if (btn != null)
        {
            Button payBtn = btn.GetComponent<Button>();
            payBtn.onClick.RemoveAllListeners();
            payBtn.onClick.AddListener(() =>
            {
                Debug.Log("🧪 PayRansomButton clicked — calling TryPayRansom...");
                controller.TryPayRansom(this);
            });
        }
        else
        {
            Debug.LogWarning("❌ PayRansomButton not found in instantiated canvas!");
        }

        Transform closeBtn = activeRansomwareUI.transform.Find("DesktopCloseButton");
        if (closeBtn != null && closeBtn.TryGetComponent(out Button ransomBtn))
        {
            ransomBtn.onClick.AddListener(CloseRansomwareCanvas);
            Debug.Log($"🧪 Hooked up CloseRansomwareCanvas to CloseButton.");
        }
    }

    public void CloseRansomwareCanvas()
    {
        if (activeRansomwareUI != null)
        {
            Debug.Log($"🧹 Closing RansomwareCanvas on {name}");
            Destroy(activeRansomwareUI);
            activeRansomwareUI = null;
        }
    }


    private IEnumerator UpdateRansomwareCountdown(TMPro.TextMeshProUGUI text)
    {
        while (IsRansomwareActive.Value)
        {
            float timeLeft = RansomwareTimer.Value;
            int totalSeconds = Mathf.CeilToInt(timeLeft);

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            text.text = $"{minutes:D2}:{seconds:D2}";

            yield return new WaitForSeconds(0.25f);
        }


        text.text = "00:00";

        if (activeRansomwareUI != null)
        {
            Destroy(activeRansomwareUI);
            activeRansomwareUI = null;
        }
    }


}
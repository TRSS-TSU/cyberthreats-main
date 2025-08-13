using TMPro;
using Unity.Netcode;

public class NetworkHealthHUD : NetworkBehaviour
{
    public TMP_Text networkHealthText;

    private void OnEnable()
    {
        if (NetworkGameManager.Instance != null)
        {
            SubscribeToHealth();
        }
        else
        {
            NetworkGameManager.OnGameManagerSpawned += SubscribeToHealth;
        }
    }

    private void OnDisable()
    {
        NetworkGameManager.OnGameManagerSpawned -= SubscribeToHealth;
    }

    protected new void OnDestroy()

    {
        if (!IsClient) return;

        if (NetworkGameManager.Instance != null)
        {
            NetworkGameManager.Instance.NetworkHealth.OnValueChanged -= OnNetworkHealthChanged;
        }
    }

    private void OnNetworkHealthChanged(float oldValue, float newValue)
    {
        if (networkHealthText != null)
        {
            networkHealthText.text = $"Network Health: {newValue:0}%";
        }
    }

    private void SubscribeToHealth()
    {
        var manager = NetworkGameManager.Instance;
        if (manager == null)
        {
            return;
        }
        manager.NetworkHealth.OnValueChanged += OnNetworkHealthChanged;

        // Optional: immediately reflect current health
        OnNetworkHealthChanged(0f, manager.NetworkHealth.Value);
    }

}



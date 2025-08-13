using Unity.Netcode;
using UnityEngine;
using TMPro;

public class PlayerListDisplay : NetworkBehaviour
{
    [SerializeField] private TextMeshProUGUI listText;

    private void Awake()
    {
        if (!listText)
        {
            listText = GetComponent<TextMeshProUGUI>();
            if (!listText) listText = GetComponentInChildren<TextMeshProUGUI>(true);
        }
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        if (PlayerRoleTracker.Instance != null)
            PlayerRoleTracker.Instance.OnListsChanged -= UpdateUI;
    }

    private void TrySubscribe()
    {
        if (PlayerRoleTracker.Instance == null) return;

        PlayerRoleTracker.Instance.OnListsChanged -= UpdateUI; // avoid dupes
        PlayerRoleTracker.Instance.OnListsChanged += UpdateUI;
        Debug.Log("[PlayerListDisplay] Subscribed to PlayerRoleTracker.");

        UpdateUI(); // initial draw
    }

    private void UpdateUI()
    {
        if (PlayerRoleTracker.Instance == null || listText == null) return;

        var atks = PlayerRoleTracker.Instance.GetAttackersSnapshot();
        var defs = PlayerRoleTracker.Instance.GetDefendersSnapshot();

        string attackers = atks.Count > 0 ? string.Join(", ", atks) : "—";
        string defenders = defs.Count > 0 ? string.Join(", ", defs) : "—";

        listText.text = $"Attackers: {attackers}\nDefenders: {defenders}";
        Debug.Log($"[PlayerListDisplay] Updated text → A:[{attackers}] D:[{defenders}]");
    }
}

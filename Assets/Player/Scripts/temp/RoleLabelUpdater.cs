using UnityEngine;
using TMPro;
using Unity.Netcode;

public class RoleLabelUpdater : NetworkBehaviour
{
    [SerializeField] private TextMeshProUGUI roleLabel;

    private PlayerRole playerRole;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return; // Only update for the local player's own label

        playerRole = GetComponent<PlayerRole>();

        if (roleLabel == null)
        {
            // Try to find the child object named "RoleLabel"
            var labelObj = transform.Find("RoleLabel");
            if (labelObj != null)
                roleLabel = labelObj.GetComponent<TextMeshProUGUI>();
        }

        if (roleLabel == null)
        {
            Debug.LogWarning($"[RoleLabelUpdater] RoleLabel text not assigned on {name}.");
        }
    }

    private void Update()
    {
        if (!IsOwner || playerRole == null || roleLabel == null) return;

        // Update role text from the player's assigned role
        roleLabel.text = playerRole.AssignedRole.Value.ToString();
    }
}

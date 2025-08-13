using Unity.Netcode;
using UnityEngine;
using System.Collections;

public class PlayerRole : NetworkBehaviour
{
    public NetworkVariable<RoleType> AssignedRole = new NetworkVariable<RoleType>(); // defaults to Attacker(0) unless set
    private bool hasRegistered = false;

    // Call from your role-selection UI
    public void SetRole(RoleType role)
    {
        if (IsOwner)
            AssignedRole.Value = role;

        // If server, register immediately (otherwise WaitAndRegister / Update will catch it)
        if (IsServer && PlayerRoleTracker.Instance != null && PlayerRoleTracker.Instance.IsSpawned)
        {
            PlayerRoleTracker.Instance.RegisterPlayerRoleServerRpc(OwnerClientId, AssignedRole.Value);
            hasRegistered = true;
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            // Register when the value changes (e.g. after UI picks a role)
            AssignedRole.OnValueChanged += OnRoleChangedServer;
            StartCoroutine(WaitAndRegister());
        }
    }

    private void OnRoleChangedServer(RoleType oldVal, RoleType newVal)
    {
        if (PlayerRoleTracker.Instance != null && PlayerRoleTracker.Instance.IsSpawned)
        {
            PlayerRoleTracker.Instance.RegisterPlayerRoleServerRpc(OwnerClientId, AssignedRole.Value);
            hasRegistered = true;
        }
    }

    private void Update()
    {
        // Safety net: if tracker spawns a bit later
        if (IsServer && !hasRegistered && PlayerRoleTracker.Instance != null && PlayerRoleTracker.Instance.IsSpawned)
        {
            PlayerRoleTracker.Instance.RegisterPlayerRoleServerRpc(OwnerClientId, AssignedRole.Value);
            hasRegistered = true;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer && hasRegistered && PlayerRoleTracker.Instance != null && PlayerRoleTracker.Instance.IsSpawned)
        {
            PlayerRoleTracker.Instance.UnregisterPlayerRoleServerRpc(OwnerClientId, AssignedRole.Value);
            hasRegistered = false;
        }

        if (IsServer)
            AssignedRole.OnValueChanged -= OnRoleChangedServer;
    }

    private IEnumerator WaitAndRegister()
    {
        while (PlayerRoleTracker.Instance == null || !PlayerRoleTracker.Instance.IsSpawned)
            yield return null;

        if (!hasRegistered)
        {
            PlayerRoleTracker.Instance.RegisterPlayerRoleServerRpc(OwnerClientId, AssignedRole.Value);
            hasRegistered = true;
            Debug.Log($"[PlayerRole] Registered {AssignedRole.Value} for client {OwnerClientId}");
        }
    }
}

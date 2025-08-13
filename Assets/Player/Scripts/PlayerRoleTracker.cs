using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-authoritative tracker for player roles with replicated NetworkLists
/// so all clients can read the current attacker/defender sets.
/// </summary>
public class PlayerRoleTracker : NetworkBehaviour
{
    public static PlayerRoleTracker Instance { get; private set; }

    // ✅ Initialize at declaration (cross-version safe). We enforce server-only writes in code paths.
    public NetworkList<ulong> AttackerClientIds = new NetworkList<ulong>();
    public NetworkList<ulong> DefenderClientIds = new NetworkList<ulong>();

    /// <summary>Raised locally on each peer whenever either list changes.</summary>
    public event Action OnListsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[PlayerRoleTracker] Duplicate instance detected. Destroying this component.");
            Destroy(this);
            return;
        }
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        AttackerClientIds.OnListChanged += OnAttackersChanged;
        DefenderClientIds.OnListChanged += OnDefendersChanged;

        if (IsServer && NetworkManager != null)
            NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;

        RaiseListsChanged(); // initial paint
    }

    public override void OnNetworkDespawn()
    {
        AttackerClientIds.OnListChanged -= OnAttackersChanged;
        DefenderClientIds.OnListChanged -= OnDefendersChanged;

        if (IsServer && NetworkManager != null)
            NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;

        if (Instance == this) Instance = null;
    }

    private void OnAttackersChanged(NetworkListEvent<ulong> _) => RaiseListsChanged();
    private void OnDefendersChanged(NetworkListEvent<ulong> _) => RaiseListsChanged();

    private void HandleClientDisconnected(ulong clientId)
    {
        if (!IsServer) return;
        AttackerClientIds.Remove(clientId);
        DefenderClientIds.Remove(clientId);
        Debug.Log($"[PlayerRoleTracker] Client {clientId} disconnected — removed from role sets.");
    }

    private void RaiseListsChanged()
    {
        try { OnListsChanged?.Invoke(); }
        catch (Exception e) { Debug.LogException(e); }
    }

    // ===== Server API =====
    [ServerRpc(RequireOwnership = false)]
    public void RegisterPlayerRoleServerRpc(ulong clientId, RoleType role)
    {
        // ensure uniqueness
        AttackerClientIds.Remove(clientId);
        DefenderClientIds.Remove(clientId);

        if (role == RoleType.Attacker)
        {
            if (!AttackerClientIds.Contains(clientId)) AttackerClientIds.Add(clientId);
        }
        else // Defender
        {
            if (!DefenderClientIds.Contains(clientId)) DefenderClientIds.Add(clientId);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void UnregisterPlayerRoleServerRpc(ulong clientId, RoleType role)
    {
        if (role == RoleType.Attacker) AttackerClientIds.Remove(clientId);
        else DefenderClientIds.Remove(clientId);
    }

    // ===== Read helpers =====
    private readonly List<ulong> _attackersCache = new();
    private readonly List<ulong> _defendersCache = new();

    public IReadOnlyList<ulong> GetAttackersSnapshot()
    {
        _attackersCache.Clear();
        for (int i = 0; i < AttackerClientIds.Count; i++)
            _attackersCache.Add(AttackerClientIds[i]);
        return _attackersCache;
    }

    public IReadOnlyList<ulong> GetDefendersSnapshot()
    {
        _defendersCache.Clear();
        for (int i = 0; i < DefenderClientIds.Count; i++)
            _defendersCache.Add(DefenderClientIds[i]);
        return _defendersCache;
    }

    /// <summary>Server side: get a copy for ClientRpc targeting.</summary>
    public ulong[] GetAttackerArrayServer()
    {
        int n = AttackerClientIds.Count;
        if (n == 0) return Array.Empty<ulong>();
        var arr = new ulong[n];
        for (int i = 0; i < n; i++) arr[i] = AttackerClientIds[i];
        return arr;
    }
}

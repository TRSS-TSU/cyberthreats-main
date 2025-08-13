using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;


public class CharacterControllerV1 : NetworkBehaviour
{
    // ─────────────────────────────────────────────────────────────────────────────
    // 🖥️ Interaction
    // ─────────────────────────────────────────────────────────────────────────────
    [Header("Interaction")]
    public InteractButton interactButton;

    // ─────────────────────────────────────────────────────────────────────────────
    // 👤 Movement Input
    // ─────────────────────────────────────────────────────────────────────────────
    [Header("Movement Input")]
    public VirtualJoystick joystick;
    public float speed = 5f;
    private Vector2 movement;
    private Vector2 inputSystemMovement;
    private PlayerControls controls;
    private Rigidbody2D rb;

    // ─────────────────────────────────────────────────────────────────────────────
    // 🎭 Visuals & Animation
    // ─────────────────────────────────────────────────────────────────────────────
    [Header("Visuals")]
    public Transform characterVisual;
    public GameObject walkSidePrefab;
    public GameObject idleDownPrefab;
    private GameObject activePrefab;
    private bool isFacingRight = true;
    private enum AnimationState { IdleDown, WalkSide }
    private AnimationState currentAnimationState;
    private AnimationState previousAnimationState;

    // ─────────────────────────────────────────────────────────────────────────────
    // 🖥️ Canvas UI (Player-Owned)
    // ─────────────────────────────────────────────────────────────────────────────
    [Header("Computer Canvas")]
    private GameObject activeDeviceCanvasInstance;
    [SerializeField] private GameObject computerCanvasPrefab;
    [SerializeField] private GameObject serverCanvasPrefab;
    [SerializeField] private GameObject wapCanvasPrefab;
    [SerializeField] private TrojanEnemyHandUIManager trojanUIManager;

    // ─────────────────────────────────────────────────────────────────────────────
    // 🖥️ Unity Lifecycle Methods
    // ─────────────────────────────────────────────────────────────────────────────
    void Awake()
    {
        controls = new PlayerControls();

        controls.Gameplay.Move.performed += ctx => inputSystemMovement = ctx.ReadValue<Vector2>();
        controls.Gameplay.Move.canceled += ctx => inputSystemMovement = Vector2.zero;

        controls.Gameplay.Interact.performed += ctx =>
        {
            if (interactButton != null)
                interactButton.interactButton.onClick.Invoke();
        };
    }
    void OnEnable()
    {
        controls.Gameplay.Enable();
    }
    void OnDisable()
    {
        controls.Gameplay.Disable();
    }
    void Start()
    {
        activePrefab = idleDownPrefab;
        SetActivePrefab(activePrefab);
    }
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        rb = GetComponent<Rigidbody2D>();

        if (walkSidePrefab != null)
            walkSidePrefab.SetActive(false);

        // ✅ Instantiate the  for owning client only
        if (IsOwner)
        {
            if (computerCanvasPrefab != null)
            {
                activeDeviceCanvasInstance = Instantiate(computerCanvasPrefab, transform);
                activeDeviceCanvasInstance.name = "ComputerCanvas_Local";
                activeDeviceCanvasInstance.SetActive(false);
            }
            else
            {
                Debug.LogWarning("🟡 ComputerCanvas prefab not assigned on player.");
            }

            if (!IsServer)
            {
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MultiplayerScene")
                {
                    NotifyServerSceneLoadedServerRpc();
                }
            }
        }
    }
    void LateUpdate()
    {
        if (IsOwner && IsClient)
        {
            rb.MovePosition(rb.position + Vector2.zero);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────────
    // 🖥️ Update & Physics Methods
    // ─────────────────────────────────────────────────────────────────────────────
    void Update()
    {
        if (!IsOwner) return;

        Vector2 joystickInput = joystick.GetDirection();
        movement = joystickInput + inputSystemMovement;

        if (movement.magnitude > 1)
            movement = movement.normalized;

        // Animation State Logic
        currentAnimationState = movement.sqrMagnitude > 0 ? AnimationState.WalkSide : AnimationState.IdleDown;

        if (currentAnimationState != previousAnimationState)
        {
            UpdateAnimationStateServerRpc(currentAnimationState);
            previousAnimationState = currentAnimationState;
        }

        // Flip sprite
        FlipSprite(movement);
    }
    void FixedUpdate()
    {
        if (!IsOwner) return;

        rb.linearVelocity = movement * speed;
        UpdateMovementServerRpc(movement);
    }

    // ─────────────────────────────────────────────────────────────────────────────
    // 🖥️ Animation & Visual Control Methods
    // ─────────────────────────────────────────────────────────────────────────────
    private void SetActivePrefab(GameObject newPrefab)
    {
        if (activePrefab != newPrefab)
        {
            if (activePrefab != null) activePrefab.SetActive(false);
            activePrefab = newPrefab;
            activePrefab.SetActive(true);
        }
    }
    private void FlipSprite(Vector2 moveDir)
    {
        bool shouldFlip = moveDir.x < 0;

        if (shouldFlip != isFacingRight)
        {
            isFacingRight = shouldFlip;
            UpdateFlipStateServerRpc(isFacingRight);
        }
    }

    [ServerRpc]
    private void UpdateAnimationStateServerRpc(AnimationState animationState)
    {
        UpdateAnimationStateClientRpc(animationState);
    }

    [ClientRpc]
    private void UpdateAnimationStateClientRpc(AnimationState animationState)
    {
        switch (animationState)
        {
            case AnimationState.IdleDown:
                SetActivePrefab(idleDownPrefab);
                break;
            case AnimationState.WalkSide:
                SetActivePrefab(walkSidePrefab);
                break;
        }
    }

    [ServerRpc]
    private void UpdateFlipStateServerRpc(bool isFlipped)
    {
        UpdateFlipStateClientRpc(isFlipped);
    }

    [ClientRpc]
    private void UpdateFlipStateClientRpc(bool isFlipped)
    {
        isFacingRight = isFlipped;
        characterVisual.localScale = new Vector3(isFacingRight ? 1 : -1, 1, 1);
    }


    // ─────────────────────────────────────────────────────────────────────────────
    // 🖥️ Network Setup / Spawn Position Methods
    // ─────────────────────────────────────────────────────────────────────────────
    [ServerRpc(RequireOwnership = false)]
    public void SetSpawnPositionServerRpc(Vector3 position)
    {
        transform.position = position;
    }

    [ClientRpc]
    public void SetSpawnPositionClientRpc(Vector3 position)
    {
        transform.position = position;
    }

    [ServerRpc]
    private void NotifyServerSceneLoadedServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;

        var MultiplayerSceneManager = FindFirstObjectByType<MultiplayerSceneManager>();
        if (MultiplayerSceneManager != null)
        {
            MultiplayerSceneManager.AssignSpawnPositionForClient(clientId);
        }
    }


    // ─────────────────────────────────────────────────────────────────────────────
    // 🖥️ Player Interaction Methods
    // ─────────────────────────────────────────────────────────────────────────────

    public void HandleInteractionFromButton()
    {
        if (!IsOwner) return;

        if (interactButton != null && interactButton.currentInteraction != null)
        {
            interactButton.currentInteraction.HandleInteraction(gameObject); // 👈 pass the player
        }
        else
        {
            Debug.LogWarning($"[Player {OwnerClientId}] Interaction failed: {interactButton == null}, {interactButton?.currentInteraction == null}");
        }
    }

    public void ShowComputerCanvas(ComputerDevice device)
    {
        if ((!IsOwner && !NetworkManager.Singleton.IsHost) || device == null)
            return;


        if (activeDeviceCanvasInstance != null)
        {
            Destroy(activeDeviceCanvasInstance);
            activeDeviceCanvasInstance = null;
        }

        activeDeviceCanvasInstance = Instantiate(computerCanvasPrefab, transform, false);
        activeDeviceCanvasInstance.name = "ComputerCanvas";
        activeDeviceCanvasInstance.SetActive(true);

        // 🖥️ Shared desktop UI setup
        var desktop = activeDeviceCanvasInstance.GetComponentInChildren<DesktopManager>();
        desktop?.Setup(device);

        // 🧠 Quiz setup
        var quiz = activeDeviceCanvasInstance.GetComponentInChildren<QuizManager>(true);
        quiz?.SetupForDevice(device);

        // 🎓 Hook training button
        var trainingBtn = activeDeviceCanvasInstance.transform.Find("TrainingButton");
        if (trainingBtn != null && trainingBtn.TryGetComponent(out Button trainingButton))
        {
            // 👤 Role check
            var role = GetComponent<PlayerRole>();
            bool isAttacker = role != null && role.AssignedRole.Value == RoleType.Attacker;

            // ❌ Disable if attacker AND ransomware active
            if (isAttacker && device.IsRansomwareActive.Value)
            {
                trainingButton.interactable = false;
                Debug.Log($"🔒 TrainingButton disabled (attacker + ransomware) on {device.name}");
            }
            else
            {
                trainingButton.interactable = true;
                trainingButton.onClick.RemoveAllListeners();
                trainingButton.onClick.AddListener(() => quiz?.ShowQuiz());
            }
        }

    }


    public void ShowServerCanvas(ServerDevice device)
    {
        if ((!IsOwner && !NetworkManager.Singleton.IsHost) || device == null)
            return;

        if (activeDeviceCanvasInstance != null)
        {
            Destroy(activeDeviceCanvasInstance);
            activeDeviceCanvasInstance = null;
        }

        activeDeviceCanvasInstance = Instantiate(serverCanvasPrefab, transform, false);
        activeDeviceCanvasInstance.name = "ServerCanvas";
        activeDeviceCanvasInstance.SetActive(true);

        // 🖥️ Shared desktop UI setup
        var desktop = activeDeviceCanvasInstance.GetComponentInChildren<DesktopManager>();
        desktop?.Setup(device);
    }



    public void ShowWapCanvas(WAPDevice device)
    {
        if ((!IsOwner && !NetworkManager.Singleton.IsHost) || device == null)
            return;

        if (activeDeviceCanvasInstance != null)
        {
            Destroy(activeDeviceCanvasInstance);
            activeDeviceCanvasInstance = null;
        }

        activeDeviceCanvasInstance = Instantiate(wapCanvasPrefab, transform, false);
        activeDeviceCanvasInstance.name = "WAPCanvas";
        activeDeviceCanvasInstance.SetActive(true);

        // 🖥️ Shared desktop UI setup
        var desktop = activeDeviceCanvasInstance.GetComponentInChildren<DesktopManager>();
        desktop?.Setup(device);
    }



    // ─────────────────────────────────────────────────────────────────────────────
    // 🖥️ Movement Sync (Server <-> Client) Methods
    // ─────────────────────────────────────────────────────────────────────────────
    [ServerRpc]
    private void UpdateMovementServerRpc(Vector2 movement, ServerRpcParams rpcParams = default)
    {
        if (rb == null) return;

        ulong clientId = rpcParams.Receive.SenderClientId;
        rb.linearVelocity = movement * speed;
        UpdateMovementClientRpc(movement, rb.position);
    }

    [ClientRpc]
    private void UpdateMovementClientRpc(Vector2 movement, Vector2 position)
    {
        if (IsOwner)
        {
            rb.position = position;
        }
    }


    // ─────────────────────────────────────────────────────────────────────────────
    // 🖥️ Method to support Ransomware
    // Grabs the player’s PlayerCardManager
    // Passes the device reference to the RPC
    // ────────────────────────────────────────────────────────────────────────────


    public void TryPayRansom(DeviceBase targetDevice)
    {
        if (targetDevice == null) return;

        var playerCardManager = GetComponentInChildren<PlayerCardManager>(true)
                  ?? GetComponentInParent<PlayerCardManager>();
        if (playerCardManager == null)
        {
            Debug.LogWarning($"❌ Still couldn't find PlayerCardManager from {gameObject.name}. Try adjusting search.");
        }
        else
        {
            Debug.Log($"✅ Found PlayerCardManager via fallback.");
        }

        NetworkObject netObj = targetDevice.GetComponent<NetworkObject>();
        if (netObj == null) return;

        NetworkObjectReference deviceRef = new NetworkObjectReference(netObj);
        playerCardManager.TryPayRansomServerRpc(deviceRef);
        Debug.Log($"🧪 TryPayRansom called from UI");
    }









}




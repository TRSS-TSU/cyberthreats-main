using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class CanvasOwnership : NetworkBehaviour
{
    [SerializeField] private GameObject PlayerCanvas;
    [SerializeField] private GameObject InventoryCanvas;
    [SerializeField] private GameObject playerCamera;

    public override void OnNetworkSpawn()
    {
        if (PlayerCanvas == null)
        {
            return;
        }
        if (InventoryCanvas == null)
        {
            return;
        }
        if (playerCamera == null)
        {
            return;
        }


        // Enable only for the owning player
        PlayerCanvas.SetActive(IsOwner);
        InventoryCanvas.SetActive(IsOwner);
        playerCamera.SetActive(IsOwner);
    }
}

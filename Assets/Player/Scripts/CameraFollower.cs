using UnityEngine;
using Unity.Netcode;

public class CameraFollower : NetworkBehaviour
{
    public Transform target; // The object the camera will follow
    public Vector3 offset = new Vector3(0, 0, -10); // Default offset for the camera
    public float smoothSpeed = 0.125f; // How smoothly the camera follows the target

    [SerializeField] private GameObject playerCamera; // The camera to control

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            playerCamera.SetActive(true);
        }
    }

    void LateUpdate()
    {
        // Ensure this script only executes for the owning player
        if (!IsOwner || target == null || playerCamera == null) return;

        // Calculate the desired position based on the target's position and offset
        Vector3 desiredPosition = target.position + offset;

        // Smoothly interpolate between the camera's current position and the desired position
        Vector3 smoothedPosition = Vector3.Lerp(playerCamera.transform.position, desiredPosition, smoothSpeed);

        // Apply the new position to the camera
        playerCamera.transform.position = smoothedPosition;
    }
}

using UnityEngine;
using Unity.Netcode;

public class NearbyDeviceTracker : NetworkBehaviour
{
    public DeviceBase currentNearbyDevice { get; private set; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsOwner) return;

        if (other.TryGetComponent(out DeviceBase device))
        {
            currentNearbyDevice = device;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsOwner) return;

        if (other.TryGetComponent(out DeviceBase device) && currentNearbyDevice == device)
        {
            currentNearbyDevice = null;
        }
    }


    // ✅ Call this from other scripts to get the device the player is near
    public DeviceBase GetNearbyDevice()
    {
        return currentNearbyDevice;
    }
}

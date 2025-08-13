// IInteractable.cs
using UnityEngine;
public interface IInteractable
{
    void HandleInteraction(GameObject playerObject); // 👈 pass the interacting player
}


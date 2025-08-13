using UnityEngine;

public class RobotInteraction : MonoBehaviour, IInteractable
{
    public GameObject speechBubblePrefab; // Prefab should have a SpriteRenderer
    public Transform bubbleSpawnPoint;
    private GameObject currentBubble;

    public Sprite[] speechBubbleSprites; // Assign your 10 sprites in the inspector
    private float displayDuration = 2f;
    private bool canInteract = true;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            InteractButton playerButton = other.GetComponentInChildren<InteractButton>();
            if (playerButton != null && canInteract)
            {
                playerButton.SetInteractable(true, this);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            InteractButton playerButton = other.GetComponentInChildren<InteractButton>();
            if (playerButton != null)
            {
                playerButton.SetInteractable(false, null);
            }
        }
    }

    public void HandleInteraction(GameObject playerObject)
    {
        if (!canInteract || speechBubbleSprites.Length == 0) return;

        ShowSpeechBubble(Random.Range(0, speechBubbleSprites.Length));
    }

    private void ShowSpeechBubble(int spriteIndex)
    {
        if (speechBubblePrefab == null || bubbleSpawnPoint == null) return;

        if (currentBubble != null)
        {
            Destroy(currentBubble);
        }

        currentBubble = Instantiate(speechBubblePrefab, bubbleSpawnPoint.position, Quaternion.identity, bubbleSpawnPoint);

        SpriteRenderer spriteRenderer = currentBubble.GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = speechBubbleSprites[spriteIndex];
        }

        canInteract = false;
        Invoke(nameof(HideSpeechBubble), displayDuration);
    }

    private void HideSpeechBubble()
    {
        if (currentBubble != null)
        {
            Destroy(currentBubble);
        }
        canInteract = true;
    }
}


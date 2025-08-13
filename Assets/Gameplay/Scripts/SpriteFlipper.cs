using UnityEngine;
using System.Collections;

public class SpriteCycler : MonoBehaviour
{
    [Header("Sprite Cycle Settings")]
    public Sprite[] spriteFrames;
    public float interval = 1f;

    private SpriteRenderer spriteRenderer;
    private int currentIndex = 0;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteFrames == null || spriteFrames.Length == 0)
        {
            Debug.LogWarning("❌ SpriteCycler: No sprites assigned.");
            enabled = false;
            return;
        }

        StartCoroutine(CycleSprites());
    }

    private IEnumerator CycleSprites()
    {
        while (true)
        {
            spriteRenderer.sprite = spriteFrames[currentIndex];
            currentIndex = (currentIndex + 1) % spriteFrames.Length;
            yield return new WaitForSeconds(interval);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

public class MovingSprite : MonoBehaviour
{
    public RectTransform canvasRect;
    public Sprite[] spriteOptions;
    public float speed = 200f;
    public float rotationSpeed = 100f;
    public bool scaleSprites = true;
    public float spriteScale = 0.5f;
    public Vector2 randomCenterMin = new Vector2(150f, -200f);  // Bottom-left corner of the range
    public Vector2 randomCenterMax = new Vector2(200f, -150f);  // Top-right corner of the range

    private RectTransform spriteRect;
    private Vector2 moveDirection;
    private float currentRotationSpeed;
    private Image spriteImage;

    void Start()
    {
        SpawnNewSprite();
    }

    void Update()
    {
        if (spriteRect == null) return;

        // Move the sprite
        spriteRect.anchoredPosition += moveDirection * speed * Time.deltaTime;
        spriteRect.Rotate(Vector3.forward * currentRotationSpeed * Time.deltaTime);

        // Check if the sprite is outside the defined bounds
        if (HasExitedBounds(spriteRect.anchoredPosition))
        {
            Destroy(spriteRect.gameObject);
            SpawnNewSprite();
        }
    }

    void SpawnNewSprite()
    {
        if (spriteOptions.Length == 0) return;

        // Create a new UI Image object
        GameObject newSpriteObj = new GameObject("MovingSprite", typeof(RectTransform), typeof(Image));
        newSpriteObj.transform.SetParent(canvasRect, false);
        spriteRect = newSpriteObj.GetComponent<RectTransform>();
        spriteImage = newSpriteObj.GetComponent<Image>();

        // Assign a random sprite from the list
        spriteImage.sprite = spriteOptions[Random.Range(0, spriteOptions.Length)];
        spriteImage.SetNativeSize();

        // Scale the sprite if enabled
        if (scaleSprites)
        {
            spriteRect.sizeDelta *= spriteScale;
        }

        // Set a random start position at the edges
        bool spawnOnXEdge = Random.value > 0.5f;
        float startX = spawnOnXEdge ? (Random.value > 0.5f ? 400f : -400f) : Random.Range(-400f, 400f);
        float startY = !spawnOnXEdge ? (Random.value > 0.5f ? 300f : -300f) : Random.Range(-300f, 300f);
        spriteRect.anchoredPosition = new Vector2(startX, startY);

        // Generate a random center within the specified range
        Vector2 randomCenter = new Vector2(
            Random.Range(randomCenterMin.x, randomCenterMax.x),
            Random.Range(randomCenterMin.y, randomCenterMax.y)
        );

        // Calculate direction towards the random center
        moveDirection = (randomCenter - spriteRect.anchoredPosition).normalized;

        // Set a random rotation speed
        currentRotationSpeed = Random.Range(-rotationSpeed, rotationSpeed);
    }

    bool HasExitedBounds(Vector2 position)
    {
        return position.x < -400f || position.x > 400f || position.y < -300f || position.y > 300f;
    }
}





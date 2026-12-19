using UnityEngine;

/// <summary>Breakable piece of cover that consumes a shot when struck.</summary>
public sealed class CatapultObstacle : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private int health;
    private float flashTimer;

    public Color BaseColor { get; private set; }

    public void Initialize(int hitPoints, Color color)
    {
        health = Mathf.Max(1, hitPoints);
        BaseColor = color;
        spriteRenderer = GetComponent<SpriteRenderer>();
        CatapultGameController.CreateBlock(
            "Obstacle Highlight",
            new Vector2(0f, 0.34f),
            new Vector2(0.82f, 0.08f),
            Color.Lerp(color, Color.white, 0.32f),
            transform,
            8,
            false);
    }

    public int TakeHit(int damage = 1)
    {
        health = Mathf.Max(0, health - Mathf.Max(1, damage));
        flashTimer = 0.15f;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }
        return health;
    }

    private void Update()
    {
        if (flashTimer <= 0f || spriteRenderer == null)
        {
            return;
        }

        flashTimer -= Time.deltaTime;
        float amount = Mathf.Clamp01(flashTimer / 0.15f);
        spriteRenderer.color = Color.Lerp(BaseColor, Color.white, amount * 0.8f);
    }
}

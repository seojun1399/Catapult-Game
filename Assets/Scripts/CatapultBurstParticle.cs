using UnityEngine;

/// <summary>Small procedural pixel burst used for target and obstacle impacts.</summary>
public sealed class CatapultBurstParticle : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Vector2 velocity;
    private float lifetime;
    private float age;
    private float size;
    private Color baseColor;

    public void Initialize(Vector2 particleVelocity, float particleLifetime, float particleSize, Color color)
    {
        velocity = particleVelocity;
        lifetime = particleLifetime;
        size = particleSize;
        baseColor = color;
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.color = baseColor;
        transform.localScale = Vector3.one * size;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        velocity.y -= 7f * dt;
        transform.position += new Vector3(velocity.x * dt, velocity.y * dt, 0f);

        float progress = Mathf.Clamp01(age / lifetime);
        spriteRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - progress);
        float shrink = Mathf.Lerp(1f, 0.25f, progress);
        transform.localScale = Vector3.one * size * shrink;

        if (age >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}

public static class CatapultEffects
{
    public static void Burst(Vector2 position, Color color, int count, float force)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject particle = new GameObject("Impact Pixel");
            particle.transform.position = position;
            SpriteRenderer renderer = particle.AddComponent<SpriteRenderer>();
            renderer.sprite = CatapultGameController.SquareSprite;
            renderer.sortingOrder = 20;

            Vector2 direction = Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.01f)
            {
                direction = Vector2.up;
            }
            float speed = Random.Range(force * 0.35f, force);
            float lifetime = Random.Range(0.28f, 0.56f);
            float size = Random.Range(0.045f, 0.12f);

            CatapultBurstParticle burst = particle.AddComponent<CatapultBurstParticle>();
            burst.Initialize(direction * speed, lifetime, size, Color.Lerp(color, Color.white, Random.Range(0f, 0.3f)));
        }
    }
}

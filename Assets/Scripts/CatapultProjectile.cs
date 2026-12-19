using UnityEngine;

/// <summary>Physics body fired by the catapult; resolves hits and misses.</summary>
public sealed class CatapultProjectile : MonoBehaviour
{
    public const float GravityScale = 1.5f;

    private CatapultGameController game;
    private float launchPower;
    private int damage;
    private float age;
    private bool resolved;

    public static CatapultProjectile Create(CatapultGameController controller, Vector2 position, Vector2 direction, float power, int hitDamage)
    {
        GameObject projectileObject = new GameObject("Catapult Projectile");
        projectileObject.transform.position = position;
        if (controller.WorldRoot != null) projectileObject.transform.SetParent(controller.WorldRoot, true);
        projectileObject.transform.localScale = Vector3.one * 0.42f;

        SpriteRenderer spriteRenderer = projectileObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = CatapultGameController.CircleSprite;
        spriteRenderer.color = new Color(0.20f, 0.23f, 0.24f);
        spriteRenderer.sortingOrder = 10;

        CircleCollider2D collider = projectileObject.AddComponent<CircleCollider2D>();
        collider.radius = 0.5f;

        Rigidbody2D body = projectileObject.AddComponent<Rigidbody2D>();
        body.mass = 0.8f;
        body.gravityScale = GravityScale;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.linearVelocity = direction * power;

        CatapultProjectile projectile = projectileObject.AddComponent<CatapultProjectile>();
        projectile.Initialize(controller, power, hitDamage);
        return projectile;
    }

    private void Initialize(CatapultGameController controller, float power, int hitDamage)
    {
        game = controller;
        launchPower = power;
        damage = Mathf.Max(1, hitDamage);
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (!resolved && (age >= 7f || transform.position.y < -5.2f || transform.position.x > 18f))
        {
            ResolveMiss();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (resolved)
        {
            return;
        }

        CatapultTarget target = collision.collider.GetComponentInParent<CatapultTarget>();
        CatapultObstacle obstacle = collision.collider.GetComponentInParent<CatapultObstacle>();
        resolved = true;
        if (target != null)
        {
            game.ResolveProjectileHit(this, target, launchPower, damage);
        }
        else if (obstacle != null)
        {
            game.ResolveObstacleHit(this, obstacle, launchPower, damage);
        }
        else
        {
            game.ResolveProjectileMiss(this);
        }
    }

    private void ResolveMiss()
    {
        if (resolved)
        {
            return;
        }

        resolved = true;
        game.ResolveProjectileMiss(this);
    }
}

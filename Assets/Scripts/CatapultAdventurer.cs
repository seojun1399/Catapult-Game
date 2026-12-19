using UnityEngine;

/// <summary>Small pixel-art operator generated from code, with launch and victory motion.</summary>
public sealed class CatapultAdventurer : MonoBehaviour
{
    private static Sprite cachedSprite;

    private SpriteRenderer spriteRenderer;
    private Vector3 basePosition;
    private float launchAnimation;
    private float cheerAnimation;
    private bool winning;

    public static Texture2D PortraitTexture { get { return GetSprite().texture; } }

    public void Initialize()
    {
        basePosition = transform.position;
        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetSprite();
        spriteRenderer.sortingOrder = 12;
        transform.localScale = new Vector3(0.92f, 0.92f, 1f);
    }

    public void PlayLaunch()
    {
        launchAnimation = 0.28f;
    }

    public float MoveHorizontal(float direction, float speed, float minX, float maxX)
    {
        if (Mathf.Abs(direction) < 0.01f || launchAnimation > 0f || winning) return 0f;
        float oldX = basePosition.x;
        basePosition.x = Mathf.Clamp(basePosition.x + direction * speed * Time.deltaTime, minX, maxX);
        transform.position = basePosition;
        transform.localScale = new Vector3(direction < 0f ? -0.92f : 0.92f, 0.92f, 1f);
        return basePosition.x - oldX;
    }

    public void PlayStageClear()
    {
        cheerAnimation = 0.55f;
    }

    public void PlayVictory()
    {
        winning = true;
        cheerAnimation = 2f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (launchAnimation > 0f)
        {
            launchAnimation -= dt;
            float progress = 1f - Mathf.Clamp01(launchAnimation / 0.28f);
            float recoil = Mathf.Sin(progress * Mathf.PI);
            transform.position = basePosition + new Vector3(-0.12f * recoil, -0.06f * recoil, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, -12f * recoil);
            spriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.84f, 0.58f), recoil * 0.4f);
            return;
        }

        transform.rotation = Quaternion.identity;
        if (cheerAnimation > 0f)
        {
            cheerAnimation -= dt;
            float bounce = Mathf.Abs(Mathf.Sin((winning ? 8f : 7f) * Time.time));
            transform.position = basePosition + Vector3.up * bounce * (winning ? 0.18f : 0.12f);
            spriteRenderer.color = winning ? Color.Lerp(Color.white, new Color(1f, 0.88f, 0.48f), bounce * 0.65f) : Color.white;
            return;
        }

        if (winning)
        {
            float idleCheer = Mathf.Abs(Mathf.Sin(8f * Time.time));
            transform.position = basePosition + Vector3.up * idleCheer * 0.12f;
            spriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.88f, 0.48f), idleCheer * 0.5f);
        }
        else
        {
            transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 3.2f) * 0.025f);
            spriteRenderer.color = Color.white;
        }
    }

    private static Sprite GetSprite()
    {
        if (cachedSprite != null)
        {
            return cachedSprite;
        }

        const int width = 16;
        const int height = 24;
        Color[] pixels = new Color[width * height];
        Color outline = new Color(0.14f, 0.18f, 0.23f);
        Color steel = new Color(0.69f, 0.78f, 0.80f);
        Color steelShade = new Color(0.39f, 0.52f, 0.58f);
        Color skin = new Color(0.93f, 0.70f, 0.52f);
        Color blue = new Color(0.25f, 0.49f, 0.64f);
        Color blueShade = new Color(0.18f, 0.33f, 0.47f);
        Color leather = new Color(0.48f, 0.30f, 0.18f);
        Color gold = new Color(0.91f, 0.69f, 0.32f);

        PaintRect(pixels, width, height, 3, 0, 4, 3, outline);
        PaintRect(pixels, width, height, 9, 0, 4, 3, outline);
        PaintRect(pixels, width, height, 4, 1, 2, 1, leather);
        PaintRect(pixels, width, height, 10, 1, 2, 1, leather);
        PaintRect(pixels, width, height, 4, 3, 3, 5, blueShade);
        PaintRect(pixels, width, height, 9, 3, 3, 5, blueShade);
        PaintRect(pixels, width, height, 3, 7, 10, 9, outline);
        PaintRect(pixels, width, height, 4, 8, 8, 7, blue);
        PaintRect(pixels, width, height, 4, 8, 2, 6, blueShade);
        PaintRect(pixels, width, height, 10, 8, 2, 6, blueShade);
        PaintRect(pixels, width, height, 2, 9, 3, 5, steelShade);
        PaintRect(pixels, width, height, 11, 9, 3, 5, steelShade);
        PaintRect(pixels, width, height, 3, 10, 2, 3, steel);
        PaintRect(pixels, width, height, 11, 10, 2, 3, steel);
        PaintRect(pixels, width, height, 4, 7, 8, 2, leather);
        PaintRect(pixels, width, height, 7, 7, 2, 2, gold);
        PaintRect(pixels, width, height, 5, 15, 6, 5, skin);
        PaintRect(pixels, width, height, 4, 18, 8, 5, outline);
        PaintRect(pixels, width, height, 5, 19, 6, 3, steel);
        PaintRect(pixels, width, height, 5, 19, 6, 1, steelShade);
        PaintRect(pixels, width, height, 6, 17, 1, 1, outline);
        PaintRect(pixels, width, height, 9, 17, 1, 1, outline);
        PaintRect(pixels, width, height, 4, 15, 2, 2, skin);
        PaintRect(pixels, width, height, 10, 15, 2, 2, skin);
        pixels[21 * width + 7] = gold;
        pixels[21 * width + 8] = gold;

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Procedural Pixel Adventurer";
        texture.filterMode = FilterMode.Point;
        texture.SetPixels(pixels);
        texture.Apply();
        cachedSprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), 16f);
        return cachedSprite;
    }

    private static void PaintRect(Color[] pixels, int width, int height, int x, int y, int rectWidth, int rectHeight, Color color)
    {
        for (int py = y; py < y + rectHeight; py++)
        {
            for (int px = x; px < x + rectWidth; px++)
            {
                if (px >= 0 && px < width && py >= 0 && py < height)
                {
                    pixels[py * width + px] = color;
                }
            }
        }
    }
}

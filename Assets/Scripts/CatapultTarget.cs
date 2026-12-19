using System.Collections.Generic;
using UnityEngine;

/// <summary>Breakable target with several procedural visual styles.</summary>
public sealed class CatapultTarget : MonoBehaviour
{
    public enum TargetStyle
    {
        WoodGate,
        StoneTower,
        ReinforcedGate
    }

    private readonly List<SpriteRenderer> bodyParts = new List<SpriteRenderer>();
    private readonly List<Color> originalColors = new List<Color>();
    private SpriteRenderer[] healthMarkers;
    private int health;
    private float flashTime;

    public int Health { get { return health; } }
    public Color AccentColor { get; private set; }

    public void Initialize(TargetStyle style, Vector2 position, int hitPoints)
    {
        transform.position = position;
        health = Mathf.Max(1, hitPoints);
        BoxCollider2D hitbox = gameObject.AddComponent<BoxCollider2D>();
        hitbox.size = new Vector2(1.5f, 1.72f);

        switch (style)
        {
            case TargetStyle.StoneTower:
                BuildStoneTower();
                AccentColor = new Color(0.75f, 0.80f, 0.78f);
                break;
            case TargetStyle.ReinforcedGate:
                BuildReinforcedGate();
                AccentColor = new Color(0.83f, 0.71f, 0.39f);
                break;
            default:
                BuildWoodGate();
                AccentColor = new Color(0.89f, 0.64f, 0.35f);
                break;
        }

        for (int i = 0; i < bodyParts.Count; i++)
        {
            originalColors.Add(bodyParts[i].color);
        }
        BuildHealthMarkers();
    }

    private void BuildWoodGate()
    {
        AddPart("Gate Left Post", new Vector2(-0.56f, 0f), new Vector2(0.22f, 1.58f), new Color(0.52f, 0.29f, 0.16f), 6);
        AddPart("Gate Right Post", new Vector2(0.56f, 0f), new Vector2(0.22f, 1.58f), new Color(0.52f, 0.29f, 0.16f), 6);
        AddPart("Gate Top Beam", new Vector2(0f, 0.58f), new Vector2(1.36f, 0.25f), new Color(0.61f, 0.36f, 0.19f), 7);
        AddPart("Gate Door", new Vector2(0f, -0.16f), new Vector2(0.88f, 1.04f), new Color(0.69f, 0.45f, 0.25f), 5);
        AddPart("Gate Trim", new Vector2(0f, 0.61f), new Vector2(1.48f, 0.11f), new Color(0.91f, 0.68f, 0.36f), 8);
        AddPart("Gate Brace", new Vector2(0f, -0.16f), new Vector2(0.10f, 0.95f), new Color(0.48f, 0.31f, 0.20f), 8);
    }

    private void BuildStoneTower()
    {
        Color stone = new Color(0.43f, 0.52f, 0.54f);
        Color lightStone = new Color(0.61f, 0.68f, 0.66f);
        AddPart("Tower Body", Vector2.zero, new Vector2(1.30f, 1.55f), stone, 5);
        AddPart("Tower Cap", new Vector2(0f, 0.58f), new Vector2(1.52f, 0.28f), lightStone, 7);
        AddPart("Tower Battlement L", new Vector2(-0.48f, 0.75f), new Vector2(0.28f, 0.20f), lightStone, 8);
        AddPart("Tower Battlement C", new Vector2(0f, 0.75f), new Vector2(0.28f, 0.20f), lightStone, 8);
        AddPart("Tower Battlement R", new Vector2(0.48f, 0.75f), new Vector2(0.28f, 0.20f), lightStone, 8);
        AddPart("Tower Window", new Vector2(0f, 0.08f), new Vector2(0.26f, 0.58f), new Color(0.14f, 0.20f, 0.22f), 9);
        AddPart("Tower Lintel", new Vector2(0f, 0.40f), new Vector2(0.42f, 0.10f), new Color(0.78f, 0.72f, 0.54f), 10);
    }

    private void BuildReinforcedGate()
    {
        Color iron = new Color(0.28f, 0.36f, 0.40f);
        Color steel = new Color(0.59f, 0.68f, 0.70f);
        AddPart("Iron Left Post", new Vector2(-0.58f, 0f), new Vector2(0.24f, 1.62f), iron, 6);
        AddPart("Iron Right Post", new Vector2(0.58f, 0f), new Vector2(0.24f, 1.62f), iron, 6);
        AddPart("Iron Door", Vector2.zero, new Vector2(0.94f, 1.40f), new Color(0.35f, 0.44f, 0.48f), 5);
        AddPart("Iron Top Beam", new Vector2(0f, 0.68f), new Vector2(1.44f, 0.24f), steel, 8);
        AddPart("Iron Crossbar Top", new Vector2(0f, 0.35f), new Vector2(0.94f, 0.09f), steel, 9);
        AddPart("Iron Crossbar Bottom", new Vector2(0f, -0.40f), new Vector2(0.94f, 0.09f), steel, 9);
        AddPart("Iron Center Rivet", Vector2.zero, new Vector2(0.20f, 0.20f), new Color(0.90f, 0.73f, 0.34f), 10);
    }

    private void AddPart(string name, Vector2 localPosition, Vector2 size, Color color, int sortingOrder)
    {
        SpriteRenderer part = CatapultGameController.CreateBlock(name, localPosition, size, color, transform, sortingOrder, false);
        bodyParts.Add(part);
    }

    private void BuildHealthMarkers()
    {
        healthMarkers = new SpriteRenderer[health];
        float spacing = 0.16f;
        float startX = -(health - 1) * spacing * 0.5f;
        for (int i = 0; i < health; i++)
        {
            healthMarkers[i] = CatapultGameController.CreateBlock(
                "Durability Marker " + (i + 1),
                new Vector2(startX + i * spacing, 1.25f),
                new Vector2(0.11f, 0.11f),
                new Color(0.83f, 0.93f, 0.69f),
                transform,
                11,
                false);
        }
    }

    private void Update()
    {
        if (flashTime <= 0f)
        {
            return;
        }

        flashTime -= Time.deltaTime;
        float flash = Mathf.Clamp01(flashTime / 0.16f);
        for (int i = 0; i < bodyParts.Count; i++)
        {
            bodyParts[i].color = Color.Lerp(originalColors[i], Color.white, flash * 0.72f);
        }
    }

    public int TakeHit(int damage = 1)
    {
        health = Mathf.Max(0, health - Mathf.Max(1, damage));
        flashTime = 0.16f;
        for (int i = 0; i < healthMarkers.Length; i++)
        {
            healthMarkers[i].color = i < health
                ? new Color(0.83f, 0.93f, 0.69f)
                : new Color(0.18f, 0.20f, 0.20f, 0.22f);
        }
        return health;
    }
}

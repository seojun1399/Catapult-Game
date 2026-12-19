using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>Handles keyboard aiming, power charging, and projectile launch.</summary>
public sealed class CatapultLauncher : MonoBehaviour
{
    private const float MinimumPower = 10.5f;
    private const float MaximumPower = 19f;
    private const float ChargeDuration = 1.6f;
    private const float ArmLength = 1.25f;

    private CatapultGameController game;
    private Vector2 pivot;
    private LineRenderer armLine;
    private LineRenderer trajectoryLine;
    private Transform extraRig;
    private LineRenderer extraArmLine;
    private readonly List<CatapultProjectile> activeProjectiles = new List<CatapultProjectile>();
    private float aimAngle = 42f;
    private float chargeTime;
    private float recoilTimer;
    private float reloadTimer;
    private bool isCharging;

    public float AimAngle { get { return aimAngle; } }
    public float Charge01 { get { return Mathf.Clamp01(chargeTime / ChargeDuration); } }
    public bool HasProjectile { get { return activeProjectiles.Count > 0; } }
    public bool CanFire { get { return !HasProjectile && reloadTimer <= 0f; } }

    public void Initialize(CatapultGameController controller, Vector2 launchPivot)
    {
        game = controller;
        pivot = launchPivot;
        armLine = CreateLine("Catapult Arm", 0.19f, new Color(0.36f, 0.22f, 0.14f), 5);
        trajectoryLine = CreateLine("Aim Preview", 0.035f, new Color(0.20f, 0.29f, 0.24f, 0.58f), 4);
        extraRig = new GameObject("Temporary Extra Catapult").transform;
        extraRig.SetParent(transform, false);
        extraRig.localPosition = new Vector3(2.25f, -0.18f, 0f);
        CatapultGameController.CreateBlock("Extra Catapult Base", new Vector2(0f, -0.30f), new Vector2(1.05f, 0.20f), new Color(0.32f, 0.20f, 0.14f), extraRig, 3, false);
        CatapultGameController.CreateBlock("Extra Catapult Support", new Vector2(0f, -0.02f), new Vector2(0.20f, 0.55f), new Color(0.48f, 0.30f, 0.18f), extraRig, 3, false);
        extraArmLine = new GameObject("Extra Catapult Arm").AddComponent<LineRenderer>();
        extraArmLine.transform.SetParent(extraRig, false);
        extraArmLine.useWorldSpace = false;
        extraArmLine.positionCount = 2;
        extraArmLine.startWidth = 0.17f;
        extraArmLine.endWidth = 0.17f;
        extraArmLine.sortingOrder = 5;
        extraArmLine.startColor = new Color(0.36f, 0.22f, 0.14f);
        extraArmLine.endColor = new Color(0.36f, 0.22f, 0.14f);
        Shader lineShader = Shader.Find("Sprites/Default");
        if (lineShader != null) extraArmLine.material = new Material(lineShader);
        extraRig.gameObject.SetActive(false);
        UpdateVisuals();
    }

    private void Update()
    {
        if (game == null)
        {
            return;
        }

        recoilTimer = Mathf.Max(0f, recoilTimer - Time.deltaTime);
        reloadTimer = Mathf.Max(0f, reloadTimer - Time.deltaTime);

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (!game.CanShoot || !CanFire)
        {
            isCharging = false;
            chargeTime = 0f;
            UpdateVisuals();
            return;
        }

        int aimDirection = 0;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) aimDirection++;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) aimDirection--;
        aimAngle = Mathf.Clamp(aimAngle + aimDirection * game.AimSensitivity * Time.deltaTime, 18f, 76f);

        bool firePressed = keyboard.fKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame;
        bool fireHeld = keyboard.fKey.isPressed || keyboard.spaceKey.isPressed;
        bool fireReleased = keyboard.fKey.wasReleasedThisFrame || keyboard.spaceKey.wasReleasedThisFrame;

        if (firePressed)
        {
            isCharging = true;
            chargeTime = 0f;
        }

        if (isCharging && fireHeld)
        {
            chargeTime = Mathf.Min(chargeTime + Time.deltaTime, ChargeDuration);
        }

        if (isCharging && fireReleased && !fireHeld)
        {
            Launch(Mathf.Lerp(MinimumPower, MaximumPower, Charge01));
        }

        UpdateVisuals();
    }

    private void Launch(float launchPower)
    {
        isCharging = false;
        int projectileCount = game.ProjectileCount;
        for (int i = 0; i < projectileCount; i++)
        {
            float spread = i == 0 ? 0f : (i == 1 ? -4f : 4f);
            float radians = (aimAngle + spread) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            Vector2 launchOrigin = i == 0 ? pivot : pivot + Vector2.right * 2.25f;
            Vector2 launchPosition = launchOrigin + direction * ArmLength;
            CatapultProjectile projectile = CatapultProjectile.Create(game, launchPosition, direction,
                launchPower * game.ProjectilePowerMultiplier, game.ProjectileDamage);
            activeProjectiles.Add(projectile);
        }
        recoilTimer = 0.22f;
        game.RegisterShot(launchPower);
        chargeTime = 0f;
    }

    public void ProjectileFinished(CatapultProjectile projectile)
    {
        if (activeProjectiles.Remove(projectile) && activeProjectiles.Count == 0)
        {
            reloadTimer = game.GetReloadDuration();
        }
    }

    public void MoveHorizontal(float deltaX)
    {
        if (Mathf.Abs(deltaX) < 0.0001f) return;
        pivot.x += deltaX;
        UpdateVisuals();
    }

    public void ResetLauncher()
    {
        for (int i = activeProjectiles.Count - 1; i >= 0; i--)
        {
            if (activeProjectiles[i] != null) Destroy(activeProjectiles[i].gameObject);
        }
        activeProjectiles.Clear();
        isCharging = false;
        chargeTime = 0f;
        aimAngle = 42f;
        recoilTimer = 0f;
        reloadTimer = 0f;
        UpdateVisuals();
    }

    public void CancelProjectiles()
    {
        for (int i = activeProjectiles.Count - 1; i >= 0; i--)
        {
            if (activeProjectiles[i] != null) Destroy(activeProjectiles[i].gameObject);
        }
        activeProjectiles.Clear();
        isCharging = false;
        chargeTime = 0f;
    }

    private Vector2 GetDirection()
    {
        float radians = aimAngle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }

    private void UpdateVisuals()
    {
        if (armLine == null || trajectoryLine == null)
        {
            return;
        }

        if (extraRig != null) extraRig.gameObject.SetActive(game != null && game.ExtraCatapultActive);

        Vector2 direction = GetDirection();
        Vector2 muzzle = pivot + direction * ArmLength;
        armLine.SetPosition(0, pivot);
        float recoil = recoilTimer > 0f ? Mathf.Sin((1f - recoilTimer / 0.22f) * Mathf.PI) * 0.24f : 0f;
        armLine.SetPosition(1, pivot + direction * (ArmLength - recoil));
        if (extraArmLine != null)
        {
            float radians = aimAngle * Mathf.Deg2Rad;
            extraArmLine.SetPosition(0, new Vector3(0f, -0.02f, 0f));
            extraArmLine.SetPosition(1, new Vector3(Mathf.Cos(radians) * ArmLength, Mathf.Sin(radians) * ArmLength - 0.02f, 0f));
        }

        float previewPower = Mathf.Lerp(MinimumPower, MaximumPower, isCharging ? Charge01 : 0.36f);
        float gravity = Physics2D.gravity.y * 1.5f;
        const int pointCount = 30;
        const float timeStep = 0.075f;
        trajectoryLine.positionCount = pointCount;
        int visiblePoints = pointCount;
        for (int i = 0; i < pointCount; i++)
        {
            float time = i * timeStep;
            Vector2 point = muzzle + direction * previewPower * time + Vector2.up * (0.5f * gravity * time * time);
            trajectoryLine.SetPosition(i, point);
            if (point.y < CatapultGroundHeight)
            {
                visiblePoints = i + 1;
                break;
            }
        }
        trajectoryLine.positionCount = Mathf.Max(2, visiblePoints);
    }

    private const float CatapultGroundHeight = -3.15f;

    private LineRenderer CreateLine(string objectName, float width, Color color, int sortingOrder)
    {
        GameObject lineObject = new GameObject(objectName);
        lineObject.transform.SetParent(transform, false);
        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.startWidth = width;
        line.endWidth = width;
        line.numCapVertices = 2;
        line.sortingOrder = sortingOrder;
        line.startColor = color;
        line.endColor = color;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            line.material = new Material(shader);
        }
        return line;
    }
}

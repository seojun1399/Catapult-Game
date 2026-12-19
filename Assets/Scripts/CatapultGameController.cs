using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Builds the procedural game world and owns the menu, stages, and score.</summary>
public sealed class CatapultGameController : MonoBehaviour
{
    private const float GroundTop = -3.15f;
    private const int WavesPerStage = 3;

    private enum SessionState
    {
        Lobby,
        DifficultySelect,
        StageSelect,
        Playing,
        Paused,
        StageClear,
        CampaignClear
    }

    private enum Difficulty
    {
        Easy,
        Normal,
        Hard
    }

    private enum LobbyTab { Home, Shop, Gacha, Armory, Skills, Missions, Profile }

    private struct ObstacleDefinition
    {
        public readonly Vector2 Position;
        public readonly Vector2 Size;
        public readonly int Health;
        public readonly Color Color;

        public ObstacleDefinition(Vector2 position, Vector2 size, int health, Color color)
        {
            Position = position;
            Size = size;
            Health = health;
            Color = color;
        }
    }

    private sealed class StageDefinition
    {
        public readonly string Name;
        public readonly float TargetX;
        public readonly int TargetHealth;
        public readonly CatapultTarget.TargetStyle TargetStyle;
        public readonly ObstacleDefinition[] Obstacles;

        public StageDefinition(string name, float targetX, int targetHealth, CatapultTarget.TargetStyle targetStyle, params ObstacleDefinition[] obstacles)
        {
            Name = name;
            TargetX = targetX;
            TargetHealth = targetHealth;
            TargetStyle = targetStyle;
            Obstacles = obstacles;
        }
    }

    private static readonly StageDefinition[] Stages =
    {
        new StageDefinition("Forest Gate", 4.9f, 2, CatapultTarget.TargetStyle.WoodGate),
        new StageDefinition("Stone Yard", 5.35f, 3, CatapultTarget.TargetStyle.StoneTower,
            new ObstacleDefinition(new Vector2(-0.55f, 0.55f), new Vector2(0.85f, 1.20f), 1, new Color(0.46f, 0.30f, 0.20f))),
        new StageDefinition("Fortified Gate", 5.85f, 4, CatapultTarget.TargetStyle.ReinforcedGate,
            new ObstacleDefinition(new Vector2(-0.75f, 0.40f), new Vector2(0.90f, 1.10f), 1, new Color(0.48f, 0.32f, 0.22f)),
            new ObstacleDefinition(new Vector2(2.00f, 0.55f), new Vector2(0.90f, 1.30f), 1, new Color(0.55f, 0.37f, 0.23f))),
        new StageDefinition("Desert Ruins", 6.35f, 5, CatapultTarget.TargetStyle.StoneTower,
            new ObstacleDefinition(new Vector2(-0.70f, 0.55f), new Vector2(1.00f, 1.40f), 2, new Color(0.48f, 0.32f, 0.22f)),
            new ObstacleDefinition(new Vector2(2.25f, 0.35f), new Vector2(0.90f, 1.05f), 1, new Color(0.56f, 0.37f, 0.23f))),
        new StageDefinition("Storm Citadel", 7.05f, 6, CatapultTarget.TargetStyle.ReinforcedGate,
            new ObstacleDefinition(new Vector2(-0.65f, 0.65f), new Vector2(1.05f, 1.55f), 2, new Color(0.47f, 0.30f, 0.20f)),
            new ObstacleDefinition(new Vector2(2.10f, 0.45f), new Vector2(0.95f, 1.20f), 2, new Color(0.53f, 0.35f, 0.22f)),
            new ObstacleDefinition(new Vector2(4.30f, 0.48f), new Vector2(0.75f, 1.25f), 1, new Color(0.58f, 0.39f, 0.24f)))
    };

    private Camera gameCamera;
    private Transform worldRoot;
    private Transform catapultRig;
    private CatapultLauncher launcher;
    private CatapultAdventurer adventurer;
    private CatapultAudio audioFeedback;
    private CatapultTarget activeTarget;
    private readonly List<CatapultObstacle> activeObstacles = new List<CatapultObstacle>();

    private SessionState state = SessionState.Lobby;
    private Difficulty difficulty = Difficulty.Normal;
    private int stageIndex;
    private int selectedStageIndex;
    private int waveIndex;
    private int shotsFired;
    private int score;
    private float aimSensitivity = 48f;
    private float soundVolume = 0.65f;
    private float nextStageTimer;
    private float stageStartTime;
    private float skillTimer;
    private float skillCooldown;
    private float rapidFireShotTimer;
    private int lastClearStars;
    private int lastClearCoins;
    private float lastClearSeconds;
    private LobbyTab lobbyTab;
    private string toastMessage = "";
    private float toastTimer;
    private string lastGachaResult = "";
    private bool gachaRevealActive;
    private float gachaAnimationTime;
    private string statusMessage = "\uc870\uc900\ud574 \ud45c\uc801\uc744 \ub9de\ud788\uc138\uc694.";

    private GUIStyle titleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle smallStyle;
    private GUIStyle centerStyle;
    private GUIStyle stageButtonStyle;
    private GUIStyle cardStyle;
    private GUIStyle buttonStyle;

    public bool CanShoot
    {
        get { return state == SessionState.Playing && activeTarget != null && nextStageTimer <= 0f && launcher != null && launcher.CanFire; }
    }

    public bool IsWon { get { return state == SessionState.CampaignClear; } }
    public float AimSensitivity { get { return aimSensitivity; } }
    public int Score { get { return score; } }
    public int ShotsFired { get { return shotsFired; } }
    public int StageNumber { get { return Mathf.Clamp(stageIndex + 1, 1, Stages.Length); } }
    public int StageCount { get { return Stages.Length; } }
    public int WaveNumber { get { return Mathf.Clamp(waveIndex + 1, 1, WavesPerStage); } }
    public CatapultTarget ActiveTarget { get { return activeTarget; } }
    public Transform WorldRoot { get { return worldRoot; } }
    public int ProjectileDamage { get { return CatapultProfile.GetProjectileDamage() + (skillTimer > 0f && CatapultProfile.EquippedSkillId == 1 ? 2 + CatapultProfile.GetSkillLevel(1) : 0); } }
    public int ProjectileCount { get { return CatapultProfile.CatapultCount + (ExtraCatapultActive ? 1 : 0); } }
    public float ProjectilePowerMultiplier { get { return CatapultProfile.GetProjectilePowerMultiplier(); } }
    public bool ExtraCatapultActive { get { return skillTimer > 0f && CatapultProfile.EquippedSkillId == 2; } }
    public bool CanSkillAutoFire { get { return state == SessionState.Playing && activeTarget != null && nextStageTimer <= 0f; } }

    private void Awake()
    {
        BuildWorld();
        worldRoot.gameObject.SetActive(false);
        audioFeedback = GetComponent<CatapultAudio>();
        if (audioFeedback == null)
        {
            audioFeedback = gameObject.AddComponent<CatapultAudio>();
        }
        audioFeedback.Initialize(soundVolume);
    }

    private void Update()
    {
        toastTimer = Mathf.Max(0f, toastTimer - Time.unscaledDeltaTime);
        if (gachaRevealActive)
        {
            float previousAnimationTime = gachaAnimationTime;
            gachaAnimationTime += Time.unscaledDeltaTime;
            if (previousAnimationTime < 2.55f && gachaAnimationTime >= 2.55f) audioFeedback.PlayVictory();
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            switch (state)
            {
                case SessionState.DifficultySelect:
                    state = SessionState.Lobby;
                    break;
                case SessionState.StageSelect:
                    state = SessionState.DifficultySelect;
                    break;
                case SessionState.Playing:
                    state = SessionState.Paused;
                    Time.timeScale = 0f;
                    break;
                case SessionState.Paused:
                    ResumeGame();
                    break;
                case SessionState.StageClear:
                case SessionState.CampaignClear:
                    OpenLobby();
                    break;
            }
        }

        if (keyboard.enterKey.wasPressedThisFrame)
        {
            if (gachaRevealActive)
            {
                if (gachaAnimationTime < 3.15f)
                {
                    gachaAnimationTime = 3.15f;
                    audioFeedback.PlayVictory();
                }
                else
                {
                    gachaRevealActive = false;
                    audioFeedback.PlayMenuSelect();
                }
            }
            else
            {
                switch (state)
                {
                    case SessionState.Lobby:
                        state = SessionState.DifficultySelect;
                        audioFeedback.PlayMenuSelect();
                        break;
                    case SessionState.DifficultySelect:
                        state = SessionState.StageSelect;
                        audioFeedback.PlayMenuSelect();
                        break;
                    case SessionState.StageSelect:
                        BeginStage(selectedStageIndex, true);
                        break;
                    case SessionState.StageClear:
                        StartNextStage();
                        break;
                    case SessionState.CampaignClear:
                        OpenLobby();
                        break;
                }
            }
        }

        if (keyboard.rKey.wasPressedThisFrame)
        {
            if (state == SessionState.Playing || state == SessionState.Paused || state == SessionState.StageClear)
            {
                BeginStage(stageIndex, true);
            }
            else if (state == SessionState.CampaignClear)
            {
                BeginStage(0, true);
            }
        }
        if (state != SessionState.Playing)
        {
            return;
        }

        float move = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                     (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
        float moveDelta = adventurer.MoveHorizontal(move, 4.2f, -8.5f, -4.75f);
        if (Mathf.Abs(moveDelta) > 0f)
        {
            catapultRig.position += Vector3.right * moveDelta;
            launcher.MoveHorizontal(moveDelta);
        }
        skillTimer = Mathf.Max(0f, skillTimer - Time.deltaTime);
        skillCooldown = Mathf.Max(0f, skillCooldown - Time.deltaTime);
        if (keyboard.qKey.wasPressedThisFrame) ActivateSkill();
        if (skillTimer > 0f && CatapultProfile.EquippedSkillId == 3)
        {
            rapidFireShotTimer -= Time.deltaTime;
            if (rapidFireShotTimer <= 0f && launcher != null && CanSkillAutoFire)
            {
                launcher.FireRapidVolley();
                rapidFireShotTimer = Mathf.Max(0.38f, 0.92f - (CatapultProfile.GetSkillLevel(3) - 1) * 0.12f);
            }
        }
        else rapidFireShotTimer = 0f;

        if (nextStageTimer > 0f)
        {
            nextStageTimer -= Time.deltaTime;
            if (nextStageTimer <= 0f)
            {
                SpawnStageWave();
            }
        }
    }

    public float GetReloadDuration()
    {
        float multiplier = CatapultProfile.GetReloadMultiplier();
        if (skillTimer > 0f && CatapultProfile.EquippedSkillId == 0) multiplier *= 0.48f;
        return Mathf.Max(0.45f, 1.55f * multiplier);
    }

    private void ActivateSkill()
    {
        int skill = CatapultProfile.EquippedSkillId;
        if (skill < 0 || !CatapultProfile.OwnsSkill(skill) || skillCooldown > 0f)
        {
            SetToast(skill < 0 ? "\ubb34\uae30\uace0\uc5d0\uc11c \uc2a4\ud0ac\uc744 \uc7a5\ucc29\ud558\uc138\uc694." : "\uc2a4\ud0ac \uc7ac\uc0ac\uc6a9 \ub300\uae30 \uc911\uc785\ub2c8\ub2e4.");
            return;
        }
        skillTimer = 8f + CatapultProfile.GetSkillLevel(skill) * 2f;
        skillCooldown = 18f;
        rapidFireShotTimer = skill == 3 ? 0.15f : 0f;
        CatapultProfile.RecordSkillUse();
        SetToast(CatapultProfile.GetSkillName(skill) + " \ubc1c\ub3d9!");
        audioFeedback.PlayMenuSelect();
    }

    private void SetToast(string message)
    {
        toastMessage = message;
        toastTimer = 2.5f;
    }

    private void OnDestroy()
    {
        if (Time.timeScale == 0f)
        {
            Time.timeScale = 1f;
        }
    }

    private void BuildWorld()
    {
        gameCamera = GetComponent<Camera>();
        if (gameCamera == null)
        {
            gameCamera = Camera.main;
        }
        if (gameCamera == null)
        {
            gameCamera = gameObject.AddComponent<Camera>();
        }

        gameCamera.orthographic = true;
        gameCamera.orthographicSize = Mathf.Max(5f, 8f / Mathf.Max(0.1f, gameCamera.aspect));
        gameCamera.transform.position = new Vector3(0f, 0f, -10f);
        gameCamera.backgroundColor = new Color(0.70f, 0.86f, 0.91f);
        gameCamera.clearFlags = CameraClearFlags.SolidColor;

        worldRoot = new GameObject("Gameplay World").transform;
        catapultRig = new GameObject("Movable Catapult Rig").transform;
        catapultRig.SetParent(worldRoot, false);
        CreateBlock("Ground", new Vector2(0f, -3.5f), new Vector2(40f, 0.7f), new Color(0.27f, 0.39f, 0.31f), worldRoot, 0, true);
        CreateBlock("Ground Top", new Vector2(0f, GroundTop - 0.07f), new Vector2(40f, 0.12f), new Color(0.47f, 0.59f, 0.36f), worldRoot, 1, false);
        CreateBlock("Distant Hill", new Vector2(1.5f, -2.45f), new Vector2(16f, 0.28f), new Color(0.58f, 0.73f, 0.68f), worldRoot, -2, false);

        Vector2 pivot = new Vector2(-6f, -2.72f);
        CreateBlock("Catapult Base", new Vector2(-6f, -3.02f), new Vector2(1.55f, 0.30f), new Color(0.32f, 0.20f, 0.14f), catapultRig, 3, false);
        CreateBlock("Catapult Support L", new Vector2(-6.42f, -2.72f), new Vector2(0.22f, 0.72f), new Color(0.48f, 0.30f, 0.18f), catapultRig, 3, false);
        CreateBlock("Catapult Support R", new Vector2(-5.58f, -2.72f), new Vector2(0.22f, 0.72f), new Color(0.48f, 0.30f, 0.18f), catapultRig, 3, false);

        GameObject launcherObject = new GameObject("Catapult Launcher");
        launcherObject.transform.SetParent(catapultRig, false);
        launcherObject.transform.position = pivot;
        launcher = launcherObject.AddComponent<CatapultLauncher>();
        launcher.Initialize(this, pivot);

        GameObject adventurerObject = new GameObject("Pixel Adventurer");
        adventurerObject.transform.SetParent(worldRoot, false);
        adventurerObject.transform.position = new Vector2(-7.2f, GroundTop);
        adventurer = adventurerObject.AddComponent<CatapultAdventurer>();
        adventurer.Initialize();
    }

    private void BeginStage(int index, bool resetRun)
    {
        Time.timeScale = 1f;
        ClearStageObjects();
        if (launcher != null)
        {
            launcher.ResetLauncher();
        }

        worldRoot.gameObject.SetActive(true);

        stageIndex = Mathf.Clamp(index, 0, Stages.Length - 1);
        selectedStageIndex = stageIndex;
        waveIndex = 0;
        if (resetRun)
        {
            shotsFired = 0;
            score = 0;
        }
        nextStageTimer = 0f;
        stageStartTime = Time.time;
        skillTimer = 0f;
        state = SessionState.Playing;
        statusMessage = Stages[stageIndex].Name + " \uc2dc\uc791\ud569\ub2c8\ub2e4.";
        SpawnStageWave();
        audioFeedback.PlayMenuSelect();
    }

    private void StartNextStage()
    {
        if (stageIndex + 1 < Stages.Length)
        {
            BeginStage(stageIndex + 1, false);
        }
        else
        {
            state = SessionState.CampaignClear;
        }
    }

    private void ResumeGame()
    {
        Time.timeScale = 1f;
        state = SessionState.Playing;
        audioFeedback.PlayMenuSelect();
    }

    private void OpenLobby()
    {
        Time.timeScale = 1f;
        ClearStageObjects();
        if (launcher != null)
        {
            launcher.ResetLauncher();
        }
        state = SessionState.Lobby;
        worldRoot.gameObject.SetActive(false);
        statusMessage = "\uc870\uc900\ud574 \ud45c\uc801\uc744 \ub9de\ud788\uc138\uc694.";
        audioFeedback.PlayMenuSelect();
    }

    private void ClearStageObjects()
    {
        if (activeTarget != null)
        {
            Destroy(activeTarget.gameObject);
            activeTarget = null;
        }
        for (int i = 0; i < activeObstacles.Count; i++)
        {
            if (activeObstacles[i] != null)
            {
                Destroy(activeObstacles[i].gameObject);
            }
        }
        activeObstacles.Clear();
    }

    private void SpawnStageWave()
    {
        StageDefinition stage = Stages[stageIndex];
        int difficultyHealth = difficulty == Difficulty.Easy ? -1 : difficulty == Difficulty.Hard ? 2 : 0;
        int targetHealth = Mathf.Max(1, stage.TargetHealth + waveIndex * 2 + difficultyHealth);
        CatapultTarget.TargetStyle targetStyle = GetWaveTargetStyle(stage.TargetStyle, waveIndex);

        GameObject targetObject = new GameObject(stage.Name + " Wave " + (waveIndex + 1) + " Target");
        targetObject.transform.SetParent(worldRoot, false);
        activeTarget = targetObject.AddComponent<CatapultTarget>();
        activeTarget.Initialize(targetStyle, new Vector2(stage.TargetX, -2.35f), targetHealth);

        int obstacleCount = stage.Obstacles.Length + waveIndex;
        for (int i = 0; i < obstacleCount; i++)
        {
            if (difficulty == Difficulty.Easy && i % 2 == 1)
            {
                continue;
            }

            ObstacleDefinition obstacle;
            if (i < stage.Obstacles.Length)
            {
                ObstacleDefinition configured = stage.Obstacles[i];
                obstacle = new ObstacleDefinition(
                    configured.Position + new Vector2(waveIndex * 0.25f, 0f),
                    configured.Size,
                    configured.Health + waveIndex / 2,
                    configured.Color);
            }
            else
            {
                int extraIndex = i - stage.Obstacles.Length;
                obstacle = new ObstacleDefinition(
                    new Vector2(-2.4f + extraIndex * 2.7f + waveIndex * 0.22f, 0.42f + (extraIndex % 2) * 0.18f),
                    new Vector2(0.78f + (extraIndex % 2) * 0.18f, 1.05f + waveIndex * 0.08f),
                    1 + waveIndex / 2,
                    new Color(0.43f + extraIndex * 0.035f, 0.31f, 0.23f));
            }

            SpriteRenderer renderer = CreateBlock(
                "Stage " + (stageIndex + 1) + " Wave " + (waveIndex + 1) + " Obstacle " + (i + 1),
                obstacle.Position,
                obstacle.Size,
                obstacle.Color,
                null,
                7,
                true);
            CatapultObstacle obstacleComponent = renderer.gameObject.AddComponent<CatapultObstacle>();
            renderer.transform.SetParent(worldRoot, true);
            obstacleComponent.Initialize(obstacle.Health + (difficulty == Difficulty.Hard ? 1 : 0), obstacle.Color);
            activeObstacles.Add(obstacleComponent);
        }

        statusMessage = stage.Name + " | \uc6e8\uc774\ube0c " + (waveIndex + 1) + "/" + WavesPerStage + " | \uc7a5\uc560\ubb3c\uc744 \ubd80\uc218\uace0 \ud45c\uc801\uc744 \ub9de\ud788\uc138\uc694.";
    }

    private static CatapultTarget.TargetStyle GetWaveTargetStyle(CatapultTarget.TargetStyle baseStyle, int wave)
    {
        int style = ((int)baseStyle + wave) % 3;
        return (CatapultTarget.TargetStyle)style;
    }

    public void RegisterShot(float launchPower)
    {
        shotsFired++;
        statusMessage = "\ubc1c\uc0ac! \ud798 " + Mathf.RoundToInt(launchPower);
        adventurer.PlayLaunch();
        audioFeedback.PlayLaunch();
    }

    public void ResolveProjectileHit(CatapultProjectile projectile, CatapultTarget target, float launchPower, int damage)
    {
        if (target != null && target == activeTarget)
        {
            float scoreMultiplier = difficulty == Difficulty.Easy ? 0.8f : difficulty == Difficulty.Hard ? 1.25f : 1f;
            score += Mathf.RoundToInt((100f + launchPower * 5f) * scoreMultiplier);
            int remainingHealth = target.TakeHit(damage);
            CatapultProfile.RecordHit();
            CatapultProfile.AddExperience(12);
            audioFeedback.PlayImpact();
            CatapultEffects.Burst(target.transform.position, target.AccentColor, remainingHealth <= 0 ? 24 : 12, remainingHealth <= 0 ? 4.8f : 3.2f);

            if (remainingHealth <= 0)
            {
                launcher.CancelProjectiles();
                Destroy(target.gameObject);
                activeTarget = null;
                ClearObstacles();
                waveIndex++;
                audioFeedback.PlayBreak();
                adventurer.PlayStageClear();
                if (waveIndex >= WavesPerStage)
                {
                    CompleteStage();
                    if (stageIndex + 1 >= Stages.Length)
                    {
                        state = SessionState.CampaignClear;
                        statusMessage = "\ucea0\ud398\uc778\uc744 \uc644\ub8cc\ud588\uc2b5\ub2c8\ub2e4.";
                        adventurer.PlayVictory();
                        audioFeedback.PlayVictory();
                    }
                    else
                    {
                        state = SessionState.StageClear;
        statusMessage = Stages[stageIndex].Name + " \uc2dc\uc791\ud569\ub2c8\ub2e4.";
                    }
                }
                else
                {
                    nextStageTimer = 1.25f;
                    statusMessage = "\uc6e8\uc774\ube0c " + waveIndex + " \ud074\ub9ac\uc5b4! \ub2e4\uc74c \uc6e8\uc774\ube0c\uac00 \uc635\ub2c8\ub2e4.";
                }
            }
            else
            {
                statusMessage = "\uba85\uc911! \ud45c\uc801 \uccb4\ub825 " + remainingHealth;
            }
        }
        else
        {
            ResolveProjectileMiss(projectile);
            return;
        }

        FinishProjectile(projectile);
    }

    public void ResolveObstacleHit(CatapultProjectile projectile, CatapultObstacle obstacle, float launchPower, int damage)
    {
        if (obstacle != null)
        {
            int remainingHealth = obstacle.TakeHit(damage);
            score += Mathf.RoundToInt((25f + launchPower * 2f) * (difficulty == Difficulty.Hard ? 1.25f : 1f));
            audioFeedback.PlayImpact();
            CatapultEffects.Burst(obstacle.transform.position, obstacle.BaseColor, remainingHealth <= 0 ? 14 : 7, remainingHealth <= 0 ? 3.8f : 2.6f);

            if (remainingHealth <= 0)
            {
                activeObstacles.Remove(obstacle);
                Destroy(obstacle.gameObject);
                audioFeedback.PlayBreak();
                statusMessage = "\uc7a5\uc560\ubb3c\uc774 \ubd80\uc11c\uc84c\uc2b5\ub2c8\ub2e4. \ub2e4\uc2dc \uc870\uc900\ud558\uc138\uc694.";
            }
            else
            {
                statusMessage = "\uc7a5\uc560\ubb3c \uba85\uc911. \ub0a8\uc740 \uccb4\ub825 " + remainingHealth;
            }
        }

        FinishProjectile(projectile);
    }

    public void ResolveProjectileMiss(CatapultProjectile projectile)
    {
        statusMessage = "\ube57\ub098\uac14\uc2b5\ub2c8\ub2e4. W/S\ub85c \uac01\ub3c4\ub97c \uc870\uc808\ud574 \ub2e4\uc2dc \uc3d8\uc138\uc694.";
        audioFeedback.PlayMiss();
        FinishProjectile(projectile);
    }

    private void FinishProjectile(CatapultProjectile projectile)
    {
        if (launcher != null)
        {
            launcher.ProjectileFinished(projectile);
        }
        if (projectile != null)
        {
            Destroy(projectile.gameObject);
        }
    }

    private void CompleteStage()
    {
        lastClearSeconds = Mathf.Max(0f, Time.time - stageStartTime);
        float easyBonus = difficulty == Difficulty.Easy ? 1.25f : difficulty == Difficulty.Hard ? 0.80f : 1f;
        float threeStarLimit = (165f + stageIndex * 28f) * easyBonus;
        float twoStarLimit = (285f + stageIndex * 38f) * easyBonus;
        lastClearStars = lastClearSeconds <= threeStarLimit ? 3 : lastClearSeconds <= twoStarLimit ? 2 : 1;
        int[] starPay = { 0, 120, 210, 330 };
        lastClearCoins = starPay[lastClearStars] + stageIndex * 35;
        CatapultProfile.SaveBestStars(stageIndex, lastClearStars);
        CatapultProfile.AddCoins(lastClearCoins);
        CatapultProfile.AddExperience(90 + stageIndex * 30 + lastClearStars * 15);
        CatapultProfile.RecordStageClear(difficulty == Difficulty.Hard);
    }

    private void ClearObstacles()
    {
        for (int i = 0; i < activeObstacles.Count; i++)
        {
            if (activeObstacles[i] != null)
            {
                Destroy(activeObstacles[i].gameObject);
            }
        }
        activeObstacles.Clear();
    }

    private void OnGUI()
    {
        EnsureGuiStyles();
        float scale = Mathf.Clamp(Screen.height / 900f, 0.75f, 1.25f);
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float screenWidth = Screen.width / scale;
        float screenHeight = Screen.height / scale;

        switch (state)
        {
            case SessionState.Lobby:
                DrawLobby(screenWidth, screenHeight);
                break;
            case SessionState.DifficultySelect:
                DrawDifficultySelect(screenWidth, screenHeight);
                break;
            case SessionState.StageSelect:
                DrawStageSelect(screenWidth, screenHeight);
                break;
            case SessionState.Playing:
                DrawHud(screenWidth, screenHeight);
                break;
            case SessionState.Paused:
                DrawHud(screenWidth, screenHeight);
                DrawPauseMenu(screenWidth, screenHeight);
                break;
            case SessionState.StageClear:
                DrawHud(screenWidth, screenHeight);
                DrawStageClearMenu(screenWidth, screenHeight);
                break;
            case SessionState.CampaignClear:
                DrawHud(screenWidth, screenHeight);
                DrawCampaignClearMenu(screenWidth, screenHeight);
                break;
        }

        GUI.matrix = previousMatrix;
        GUI.color = Color.white;
        GUI.backgroundColor = Color.white;
    }

    private void DrawLobby(float screenWidth, float screenHeight)
    {
        DrawMenuBackground(screenWidth, screenHeight);
        if (gachaRevealActive)
        {
            DrawGachaReveal(screenWidth, screenHeight);
            return;
        }
        DrawWallet(screenWidth);
        GUI.Label(new Rect(58f, 45f, screenWidth - 116f, 52f), "\uce90\ud130\ud384\ud2b8 \ubc30\ud2c0 \ud074\ub7fd", titleStyle);
        GUI.Label(new Rect(62f, 102f, screenWidth - 124f, 30f), "\ub808\ubca8 " + CatapultProfile.Level + "  |  " + CatapultProfile.EquippedCatapult.Name, bodyStyle);
        switch (lobbyTab)
        {
            case LobbyTab.Home: DrawHome(screenWidth, screenHeight); break;
            case LobbyTab.Shop: DrawShop(screenWidth, screenHeight); break;
            case LobbyTab.Gacha: DrawGacha(screenWidth, screenHeight); break;
            case LobbyTab.Armory: DrawArmory(screenWidth, screenHeight); break;
            case LobbyTab.Skills: DrawSkills(screenWidth); break;
            case LobbyTab.Missions: DrawMissions(screenWidth); break;
            default: DrawProfile(screenWidth); break;
        }
        DrawLobbyNavigation(screenWidth, screenHeight);
        if (toastTimer > 0f) DrawToast(screenWidth, screenHeight, toastMessage);
    }

    private void DrawMenuBackground(float width, float height)
    {
        GUI.color = new Color(0.12f, 0.32f, 0.52f, 1f); GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        GUI.color = new Color(0.08f, 0.24f, 0.40f, 1f); GUI.DrawTexture(new Rect(0f, height * 0.58f, width, height * 0.42f), Texture2D.whiteTexture);
        GUI.color = new Color(0.10f, 0.36f, 0.34f, 1f); GUI.DrawTexture(new Rect(0f, height * 0.79f, width, height * 0.21f), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.68f, 0.20f, 0.22f);
        GUI.DrawTexture(new Rect(-150f, 180f, 430f, 430f), CircleSprite.texture, ScaleMode.ScaleToFit, true);
        GUI.color = new Color(0.34f, 0.78f, 0.75f, 0.24f);
        GUI.DrawTexture(new Rect(width - 340f, 120f, 280f, 280f), CircleSprite.texture, ScaleMode.ScaleToFit, true);
        GUI.color = Color.white;
    }

    private void DrawCard(Rect rect)
    {
        GUI.Box(rect, GUIContent.none, cardStyle);
    }

    private void DrawWallet(float width)
    {
        Rect wallet = new Rect(width - 675f, 22f, 630f, 62f);
        DrawCard(wallet);
        GUI.Label(new Rect(wallet.x + 18f, wallet.y + 15f, wallet.width - 36f, 34f), "\ub808\ubca8 " + CatapultProfile.Level + "    \ucf54\uc778 " + CatapultProfile.Coins + "    \ubcf4\uc11d " + CatapultProfile.Gems + "    \uc0c1\uc790 " + CatapultProfile.Crates, smallStyle);
    }

    private void DrawHome(float width, float height)
    {
        Rect hero = new Rect(width * 0.5f - 310f, 145f, 620f, 520f); DrawCard(hero);
        GUI.color = new Color(0.96f, 0.78f, 0.43f); GUI.DrawTexture(new Rect(hero.x + 195f, hero.y + 22f, 230f, 324f), CatapultAdventurer.PortraitTexture, ScaleMode.ScaleToFit, true); GUI.color = Color.white;
        GUI.Label(new Rect(hero.x + 25f, hero.y + 350f, hero.width - 50f, 46f), "\uc804\ud22c\ub97c \uc2dc\uc791\ud560\uae4c\uc694?", centerStyle);
        GUI.Label(new Rect(hero.x + 28f, hero.y + 398f, hero.width - 56f, 32f), "5\uac1c \uc2a4\ud14c\uc774\uc9c0  |  \uac01 \uc2a4\ud14c\uc774\uc9c0 3\uac1c \uc6e8\uc774\ube0c", centerStyle);
        GUI.backgroundColor = new Color(1f, 0.69f, 0.23f);
        if (GUI.Button(new Rect(hero.x + 95f, hero.y + 455f, hero.width - 190f, 56f), "\ud50c\ub808\uc774")) { state = SessionState.DifficultySelect; audioFeedback.PlayMenuSelect(); }
        GUI.backgroundColor = Color.white;
        GUI.Label(new Rect(0f, height - 132f, width, 32f), "A / D: \ud50c\ub808\uc774\uc5b4\uc640 \ud22c\uc11d\uae30 \ud568\uaed8 \uc774\ub3d9     W / S: \uc870\uc900     F / Space: \ucda9\uc804 \ud6c4 \ubc1c\uc0ac", centerStyle);
    }

    private void DrawLobbyNavigation(float width, float height)
    {
        string[] labels = { "\ud648", "\uc0c1\uc810", "\ubf51\uae30", "\ubb34\uae30\uace0", "\uc2a4\ud0ac", "\ubbf8\uc158", "\ud504\ub85c\ud544" };
        float buttonWidth = Mathf.Min(220f, (width - 56f) / labels.Length); float start = (width - buttonWidth * labels.Length) * 0.5f;
        for (int i = 0; i < labels.Length; i++)
        {
            GUI.backgroundColor = (int)lobbyTab == i ? new Color(1f, 0.70f, 0.28f) : new Color(0.77f, 0.84f, 0.79f);
            if (GUI.Button(new Rect(start + i * buttonWidth, height - 90f, buttonWidth - 8f, 60f), labels[i])) { lobbyTab = (LobbyTab)i; audioFeedback.PlayMenuSelect(); }
        }
        GUI.backgroundColor = Color.white;
    }

    private void DrawShop(float width, float height)
    {
        GUI.Label(new Rect(0f, 130f, width, 48f), "\uc0c1\uc810", centerStyle);
        GUI.Label(new Rect(0f, 174f, width, 30f), "\ucf54\uc778\uacfc \ubcf4\uc11d\uc73c\ub85c \uac8c\uc784 \uc544\uc774\ud15c\uc744 \uad6c\ub9e4\ud558\uc138\uc694", centerStyle);
        float left = width * 0.5f - 480f;
        DrawShopOffer(new Rect(left, 230f, 450f, 205f), "\ud22c\uc11d\uae30 \uc0c1\uc790", "\ub79c\ub364 \ud22c\uc11d\uae30 \uc0c1\uc790 1\uac1c", "300 \ucf54\uc778", 0, 1);
        DrawShopOffer(new Rect(left + 500f, 230f, 450f, 205f), "\uc0c1\uc790 \ubb36\uc74c", "\uc0c1\uc790 3\uac1c \ud560\uc778 \uad6c\uc131", "800 \ucf54\uc778", 1, 3);
        DrawShopOffer(new Rect(left, 465f, 450f, 205f), "\ucf54\uc778 \uc8fc\uba38\ub2c8", "\uac15\ud654\uc5d0 \uc4f8 \uc218 \uc788\ub294 \ucf54\uc778 600\uac1c", "\ubcf4\uc11d 8\uac1c", 2, 0);
        DrawShopOffer(new Rect(left + 500f, 465f, 450f, 205f), "\ucf54\uc778 \ubcf4\uae09\uace0", "\ucf54\uc778 1,800\uac1c \ud560\uc778 \uad6c\uc131", "\ubcf4\uc11d 20\uac1c", 3, 0);
    }

    private void DrawShopOffer(Rect rect, string title, string description, string price, int offerId, int crates)
    {
        DrawCard(rect);
        GUI.Label(new Rect(rect.x + 22f, rect.y + 16f, rect.width - 44f, 38f), title, bodyStyle);
        GUI.Label(new Rect(rect.x + 22f, rect.y + 62f, rect.width - 44f, 32f), description, smallStyle);
        GUI.Label(new Rect(rect.x + 22f, rect.y + 104f, rect.width - 44f, 30f), price, bodyStyle);
        GUI.backgroundColor = new Color(1f, 0.70f, 0.28f);
        if (GUI.Button(new Rect(rect.x + rect.width - 190f, rect.y + rect.height - 66f, 166f, 50f), "\uad6c\ub9e4"))
        {
            bool success;
            switch (offerId)
            {
                case 0: success = CatapultProfile.TryBuyCrate(); break;
                case 1: success = CatapultProfile.TryBuyCrateBundle(3, 800); break;
                case 2: success = CatapultProfile.TryExchangeGemsForCoins(8, 600); break;
                default: success = CatapultProfile.TryExchangeGemsForCoins(20, 1800); break;
            }
            SetToast(success ? "\uad6c\ub9e4\ud588\uc2b5\ub2c8\ub2e4." : offerId < 2 ? "\ucf54\uc778\uc774 \ubd80\uc871\ud569\ub2c8\ub2e4." : "\ubcf4\uc11d\uc774 \ubd80\uc871\ud569\ub2c8\ub2e4.");
        }
        if (crates > 0) GUI.Label(new Rect(rect.x + 22f, rect.y + 146f, rect.width - 230f, 28f), "\uad6c\ub9e4 \ud6c4 \ubf51\uae30 \ud0ed\uc5d0\uc11c \uc5f4\uc5b4\ubcf4\uc138\uc694", smallStyle);
        GUI.backgroundColor = Color.white;
    }

    private void DrawGacha(float width, float height)
    {
        GUI.Label(new Rect(0f, 130f, width, 48f), "\ud22c\uc11d\uae30 \ubf51\uae30", centerStyle);
        GUI.Label(new Rect(0f, 174f, width, 30f), "\uc0c1\uc790\ub97c \uc5f4\uc5b4 \uc0c8 \ud22c\uc11d\uae30\ub97c \ud655\ub960\ub85c \ud68d\ub4dd\ud558\uc138\uc694", centerStyle);
        float left = width * 0.5f - 510f;
        Rect cratePanel = new Rect(left, 220f, 390f, 420f); DrawCard(cratePanel);
        GUI.Label(new Rect(cratePanel.x + 20f, cratePanel.y + 18f, cratePanel.width - 40f, 40f), "\ud22c\uc11d\uae30 \uc0c1\uc790", centerStyle);
        DrawCrateGraphic(new Rect(cratePanel.x + 108f, cratePanel.y + 82f, 174f, 156f));
        GUI.Label(new Rect(cratePanel.x + 24f, cratePanel.y + 260f, cratePanel.width - 48f, 38f), "\ubcf4\uc720 \uc0c1\uc790  " + CatapultProfile.Crates + "\uac1c", centerStyle);
        GUI.backgroundColor = new Color(0.72f, 0.88f, 0.51f);
        if (GUI.Button(new Rect(cratePanel.x + 30f, cratePanel.y + 316f, 150f, 58f), "\uc0c1\uc790 \uad6c\ub9e4"))
            SetToast(CatapultProfile.TryBuyCrate() ? "\uc0c1\uc790\ub97c \uad6c\ub9e4\ud588\uc2b5\ub2c8\ub2e4." : "\ucf54\uc778\uc774 \ubd80\uc871\ud569\ub2c8\ub2e4.");
        GUI.backgroundColor = new Color(1f, 0.70f, 0.28f);
        if (GUI.Button(new Rect(cratePanel.x + 198f, cratePanel.y + 316f, 162f, 58f), "\uc0c1\uc790 \uc5f4\uae30")) OpenGachaCrate();

        Rect oddsPanel = new Rect(left + 420f, 220f, 600f, 420f); DrawCard(oddsPanel);
        GUI.Label(new Rect(oddsPanel.x + 24f, oddsPanel.y + 18f, oddsPanel.width - 48f, 38f), "\ud68d\ub4dd \ud655\ub960", bodyStyle);
        int[] candidateIds = { 1, 2, 3 };
        for (int i = 0; i < candidateIds.Length; i++)
        {
            CatapultProfile.CatapultData item = CatapultProfile.GetCatapult(candidateIds[i]);
            Rect row = new Rect(oddsPanel.x + 20f, oddsPanel.y + 68f + i * 92f, oddsPanel.width - 40f, 80f); DrawCard(row);
            GUI.Label(new Rect(row.x + 16f, row.y + 10f, 390f, 30f), item.Name + "  |  " + item.Rarity, bodyStyle);
            string detail = CatapultProfile.Level < item.UnlockLevel ? "\ud50c\ub808\uc774\uc5b4 \ub808\ubca8 " + item.UnlockLevel + "\uc5d0 \ud574\uae08" : item.Description;
            GUI.Label(new Rect(row.x + 16f, row.y + 43f, 390f, 25f), detail, smallStyle);
            float chance = CatapultProfile.GetCrateDropChance(candidateIds[i]);
            string rate = chance > 0f ? (chance * 100f).ToString("0.#") + "%" : "\uc7a0\uae08";
            GUI.Label(new Rect(row.x + 440f, row.y + 22f, 112f, 34f), rate, centerStyle);
        }
        GUI.Label(new Rect(oddsPanel.x + 24f, oddsPanel.y + 350f, oddsPanel.width - 48f, 42f), "\ud574\uae08\ub41c \ud22c\uc11d\uae30 \ub0b4\uc5d0\uc11c \ud655\ub960\uc774 \uc801\uc6a9\ub429\ub2c8\ub2e4. \uc911\ubcf5 \ud68d\ub4dd\uc740 180 \ucf54\uc778\uc744 \uc9c0\uae09\ud569\ub2c8\ub2e4.", smallStyle);
        GUI.backgroundColor = Color.white;
        if (lastGachaResult.Length > 0) GUI.Label(new Rect(left, height - 132f, 1020f, 32f), "\ucd5c\uadfc \uacb0\uacfc: " + lastGachaResult, centerStyle);
    }

    private void DrawCrateGraphic(Rect rect)
    {
        float bob = Mathf.Sin(Time.unscaledTime * 3f) * 5f;
        Rect box = new Rect(rect.x, rect.y + bob, rect.width, rect.height);
        GUI.color = new Color(1f, 0.76f, 0.28f, 0.22f);
        GUI.DrawTexture(new Rect(box.center.x - 92f, box.center.y - 92f, 184f, 184f), CircleSprite.texture, ScaleMode.ScaleToFit, true);
        GUI.color = new Color(0.38f, 0.20f, 0.10f); GUI.DrawTexture(new Rect(box.x + 10f, box.y + 32f, box.width - 20f, box.height - 42f), Texture2D.whiteTexture);
        GUI.color = new Color(0.67f, 0.38f, 0.17f); GUI.DrawTexture(new Rect(box.x, box.y + 18f, box.width, 42f), Texture2D.whiteTexture);
        GUI.color = new Color(0.96f, 0.71f, 0.27f); GUI.DrawTexture(new Rect(box.x + box.width * 0.43f, box.y + 18f, box.width * 0.14f, box.height - 28f), Texture2D.whiteTexture);
        GUI.color = new Color(0.99f, 0.84f, 0.47f); GUI.DrawTexture(new Rect(box.x + 32f, box.y + 64f, box.width - 64f, 10f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void OpenGachaCrate()
    {
        string result;
        if (!CatapultProfile.TryOpenCrate(out result))
        {
            SetToast("\ubcf4\uc720\ud55c \uc0c1\uc790\uac00 \uc5c6\uc2b5\ub2c8\ub2e4. \uc0c1\uc810\uc5d0\uc11c \uad6c\ub9e4\ud558\uc138\uc694.");
            return;
        }
        lastGachaResult = result;
        gachaAnimationTime = 0f;
        gachaRevealActive = true;
        audioFeedback.PlayMenuSelect();
    }

    private void DrawGachaReveal(float width, float height)
    {
        const float rewardRevealTime = 3.15f;
        float elapsed = gachaAnimationTime;
        float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 2.2f) / 0.95f));
        Color rewardColor = GetGachaRewardColor();
        GUI.color = new Color(0.015f, 0.035f, 0.075f, 0.90f); GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
        float ambientPulse = 0.5f + Mathf.Sin(Time.unscaledTime * 2.2f) * 0.12f;
        GUI.color = new Color(rewardColor.r, rewardColor.g, rewardColor.b, ambientPulse * (0.16f + reveal * 0.16f));
        GUI.DrawTexture(new Rect(width * 0.5f - 390f, height * 0.5f - 390f, 780f, 780f), CircleSprite.texture, ScaleMode.ScaleToFit, true);
        GUI.color = Color.white;

        Rect panel = new Rect(width * 0.5f - 360f, height * 0.5f - 270f, 720f, 540f);
        DrawCard(panel);
        GUI.Label(new Rect(panel.x + 35f, panel.y + 24f, panel.width - 70f, 48f),
            elapsed < 1.8f ? "\uc0c1\uc790\uac00 \ud754\ub4e4\ub9bd\ub2c8\ub2e4..." : elapsed < rewardRevealTime ? "\uc5f4\ub9ac\ub294 \uc911!" : "\ubcf4\uc0c1 \ud68d\ub4dd!", centerStyle);

        Vector2 chestCenter = new Vector2(panel.center.x, panel.y + 225f);
        DrawGachaStarburst(chestCenter, elapsed, rewardColor);
        if (elapsed < rewardRevealTime)
        {
            DrawAnimatedGachaCrate(new Rect(chestCenter.x - 100f, chestCenter.y - 75f, 200f, 150f), elapsed);
            GUI.color = new Color(1f, 0.96f, 0.80f, Mathf.Lerp(0.58f, 0.98f, reveal));
            GUI.Label(new Rect(panel.x + 60f, panel.y + 330f, panel.width - 120f, 48f), "???", centerStyle);
            GUI.color = new Color(0.88f, 0.92f, 0.96f, 1f);
            GUI.Label(new Rect(panel.x + 60f, panel.y + 374f, panel.width - 120f, 30f), "\uc0c1\uc790\uac00 \uc5f4\ub9ac\uace0 \uc788\uc5b4\uc694", smallStyle);
        }
        else
        {
            DrawGachaRewardMedallion(chestCenter, elapsed, rewardColor);
            Rect resultRect = new Rect(panel.x + 45f, panel.y + 328f, panel.width - 90f, 55f);
            GUI.color = rewardColor;
            GUI.Label(resultRect, lastGachaResult, centerStyle);
            GUI.color = Color.white;
        }

        GUI.backgroundColor = elapsed < rewardRevealTime ? new Color(0.77f, 0.84f, 0.90f) : rewardColor;
        if (GUI.Button(new Rect(panel.x + 175f, panel.y + 455f, panel.width - 350f, 58f), elapsed < rewardRevealTime ? "\uac74\ub108\ub6f0\uae30" : "\ud655\uc778"))
        {
            if (elapsed < rewardRevealTime)
            {
                gachaAnimationTime = rewardRevealTime;
                if (elapsed < 2.55f) audioFeedback.PlayVictory();
            }
            else
            {
                gachaRevealActive = false;
                audioFeedback.PlayMenuSelect();
            }
        }
        GUI.color = Color.white;
        GUI.backgroundColor = Color.white;
    }

    private Color GetGachaRewardColor()
    {
        if (lastGachaResult.Contains("\uc804\uc124")) return new Color(1f, 0.58f, 0.24f, 1f);
        if (lastGachaResult.Contains("\uc601\uc6c5")) return new Color(0.76f, 0.46f, 1f, 1f);
        if (lastGachaResult.Contains("\ud76c\uadc0")) return new Color(0.35f, 0.78f, 1f, 1f);
        if (lastGachaResult.Contains("\uc911\ubcf5")) return new Color(1f, 0.82f, 0.30f, 1f);
        return new Color(1f, 0.78f, 0.32f, 1f);
    }

    private void DrawGachaStarburst(Vector2 center, float elapsed, Color color)
    {
        float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.65f) / 0.9f));
        if (progress <= 0f) return;
        float alpha = (1f - Mathf.Clamp01((elapsed - 3.4f) / 1.1f)) * 0.72f;
        for (int i = 0; i < 14; i++)
        {
            float angle = i * Mathf.PI * 2f / 14f + elapsed * 0.16f;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float start = Mathf.Lerp(16f, 50f, progress);
            float length = Mathf.Lerp(12f, 106f + (i % 3) * 16f, progress);
            Rect ray = new Rect(center.x + direction.x * start, center.y + direction.y * start - 2f, length, i % 2 == 0 ? 4f : 2f);
            DrawRotatedGachaRect(ray, new Color(color.r, color.g, color.b, alpha), angle * Mathf.Rad2Deg);
        }

        for (int i = 0; i < 18; i++)
        {
            float angle = i * 2.39996f + 0.3f;
            float orbit = Mathf.Repeat(elapsed * (82f + (i % 4) * 14f) + i * 23f, 210f) * progress;
            float size = (i % 3 == 0 ? 10f : 6f) * (1f - progress * 0.22f);
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * orbit;
            GUI.color = new Color(color.r, color.g, color.b, alpha * (0.45f + 0.45f * Mathf.Sin(elapsed * 9f + i)));
            GUI.DrawTexture(new Rect(point.x - size * 0.5f, point.y - size * 0.5f, size, size), CircleSprite.texture, ScaleMode.ScaleToFit, true);
        }
        GUI.color = Color.white;
    }

    private void DrawAnimatedGachaCrate(Rect rect, float elapsed)
    {
        float shakeAmount = elapsed < 1.95f ? Mathf.Lerp(0f, 12f, Mathf.Clamp01(elapsed / 1.95f)) : Mathf.Lerp(12f, 0f, Mathf.Clamp01((elapsed - 1.95f) / 0.3f));
        float shake = Mathf.Sin(elapsed * 42f) * shakeAmount;
        float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.85f) / 0.62f));
        float lift = open * 32f;
        Rect body = new Rect(rect.x + 12f + shake, rect.y + 50f, rect.width - 24f, rect.height - 50f);

        GUI.color = new Color(0f, 0f, 0f, 0.30f);
        GUI.DrawTexture(new Rect(body.center.x - 86f, body.yMax + 6f, 172f, 16f), CircleSprite.texture, ScaleMode.ScaleToFit, true);
        GUI.color = new Color(0.36f, 0.17f, 0.075f, 1f);
        GUI.DrawTexture(body, Texture2D.whiteTexture);
        GUI.color = new Color(0.53f, 0.27f, 0.11f, 1f);
        GUI.DrawTexture(new Rect(body.x + 7f, body.y + 8f, body.width - 14f, 12f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(body.x + 7f, body.yMax - 15f, body.width - 14f, 8f), Texture2D.whiteTexture);
        GUI.color = new Color(0.96f, 0.69f, 0.20f, 1f);
        GUI.DrawTexture(new Rect(body.x + body.width * 0.43f, body.y, body.width * 0.14f, body.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(body.x, body.y + 26f, body.width, 8f), Texture2D.whiteTexture);

        Rect lid = new Rect(body.x - 4f, rect.y + 28f - lift, body.width + 8f, 34f);
        Matrix4x4 previousMatrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(-58f * open, new Vector2(lid.center.x, lid.yMax));
        GUI.color = new Color(0.66f, 0.34f, 0.13f, 1f);
        GUI.DrawTexture(lid, Texture2D.whiteTexture);
        GUI.color = new Color(0.88f, 0.52f, 0.20f, 1f);
        GUI.DrawTexture(new Rect(lid.x + 3f, lid.y + 4f, lid.width - 6f, 7f), Texture2D.whiteTexture);
        GUI.color = new Color(0.98f, 0.75f, 0.28f, 1f);
        GUI.DrawTexture(new Rect(lid.x + lid.width * 0.43f, lid.y, lid.width * 0.14f, lid.height), Texture2D.whiteTexture);
        GUI.matrix = previousMatrix;
        GUI.color = Color.white;
    }

    private void DrawGachaRewardMedallion(Vector2 center, float elapsed, Color color)
    {
        float scale = Mathf.Lerp(0.45f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 3.0f) / 0.5f)));
        float pulse = 1f + Mathf.Sin((elapsed - 3.15f) * 5f) * 0.035f;
        float diameter = 156f * scale * pulse;
        GUI.color = new Color(color.r, color.g, color.b, 0.20f);
        GUI.DrawTexture(new Rect(center.x - diameter * 0.72f, center.y - diameter * 0.72f, diameter * 1.44f, diameter * 1.44f), CircleSprite.texture, ScaleMode.ScaleToFit, true);
        GUI.color = new Color(color.r, color.g, color.b, 0.95f);
        GUI.DrawTexture(new Rect(center.x - diameter * 0.5f, center.y - diameter * 0.5f, diameter, diameter), CircleSprite.texture, ScaleMode.ScaleToFit, true);
        GUI.color = new Color(0.10f, 0.13f, 0.17f, 1f);
        GUI.DrawTexture(new Rect(center.x - diameter * 0.36f, center.y + diameter * 0.24f, diameter * 0.72f, diameter * 0.12f), Texture2D.whiteTexture);
        DrawRotatedGachaRect(new Rect(center.x - diameter * 0.08f, center.y - diameter * 0.30f, diameter * 0.16f, diameter * 0.59f), new Color(0.10f, 0.13f, 0.17f, 1f), -24f);
        GUI.color = new Color(1f, 0.92f, 0.66f, 1f);
        GUI.DrawTexture(new Rect(center.x + diameter * 0.11f, center.y - diameter * 0.31f, diameter * 0.13f, diameter * 0.13f), CircleSprite.texture, ScaleMode.ScaleToFit, true);
        GUI.color = Color.white;
    }

    private void DrawRotatedGachaRect(Rect rect, Color color, float angle)
    {
        Matrix4x4 previousMatrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, rect.center);
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.matrix = previousMatrix;
        GUI.color = Color.white;
    }

    private void DrawArmory(float width, float height)
    {
        float left = width * 0.5f - 505f; GUI.Label(new Rect(left, 145f, 460f, 42f), "\ud22c\uc11d\uae30 \ubaa9\ub85d", bodyStyle);
        for (int i = 0; i < CatapultProfile.GetCatapultCount(); i++)
        {
            CatapultProfile.CatapultData item = CatapultProfile.GetCatapult(i); Rect row = new Rect(left, 195f + i * 94f, 460f, 84f); DrawCard(row);
            GUI.Label(new Rect(row.x + 16f, row.y + 8f, 280f, 32f), item.Name + " | " + item.Rarity, bodyStyle);
            GUI.Label(new Rect(row.x + 16f, row.y + 44f, 280f, 30f), item.Description, smallStyle);
            if (CatapultProfile.OwnsCatapult(i))
            {
                GUI.backgroundColor = CatapultProfile.EquippedCatapultId == i ? new Color(0.60f, 0.82f, 0.45f) : Color.white;
                if (GUI.Button(new Rect(row.x + 302f, row.y + 18f, 145f, 48f), CatapultProfile.EquippedCatapultId == i ? "\uc7a5\ucc29 \uc911" : "\uc7a5\ucc29")) CatapultProfile.EquipCatapult(i);
            }
            else GUI.Label(new Rect(row.x + 302f, row.y + 25f, 145f, 34f), "\uc0c1\uc790\uc5d0\uc11c \ud68d\ub4dd", smallStyle);
        }
        Rect card = new Rect(width * 0.5f + 20f, 155f, 500f, Mathf.Min(560f, height - 225f)); DrawCard(card); GUI.Label(new Rect(card.x + 26f, card.y + 16f, card.width - 52f, 42f), "\uac15\ud654", bodyStyle);
        string[] names = { "\uacf5\uaca9\ub825", "\ubc1c\uc0ac \uc704\ub825", "\uc7ac\uc7a5\uc804 \uc18d\ub3c4", "\ud22c\uc11d\uae30 \uc218" };
        for (int i = 0; i < names.Length; i++)
        {
            int level = CatapultProfile.GetUpgrade(i); int cost = CatapultProfile.GetUpgradeCost(i); GUI.Label(new Rect(card.x + 26f, card.y + 70f + i * 70f, 220f, 34f), names[i] + "  " + level + "/" + CatapultProfile.MaxUpgradeLevel, smallStyle);
            GUI.backgroundColor = new Color(0.73f, 0.85f, 0.63f);
            if (GUI.Button(new Rect(card.x + 255f, card.y + 62f + i * 70f, 215f, 48f), level >= CatapultProfile.MaxUpgradeLevel ? "\ucd5c\ub300 \ub808\ubca8" : "\uac15\ud654 " + cost)) if (CatapultProfile.TryUpgrade(i)) SetToast(names[i] + " \uac15\ud654 \uc644\ub8cc");
        }
        GUI.Label(new Rect(card.x + 26f, card.y + 354f, card.width - 52f, 34f), "\ud604\uc7ac \ub3d9\uc2dc \ubc1c\uc0ac \ud22c\uc11d\uae30  " + CatapultProfile.CatapultCount + "\ub300", bodyStyle);
        GUI.Label(new Rect(card.x + 26f, card.y + 390f, card.width - 52f, 28f), "\ud22c\uc11d\uae30 \uc218\ub97c \uc62c\ub9ac\uba74 \ubaa8\ub4e0 \ud22c\uc11d\uae30\uac00 \ud568\uaed8 \uacf5\uaca9\ud569\ub2c8\ub2e4.", smallStyle);
        GUI.Label(new Rect(card.x + 26f, card.y + 422f, card.width - 52f, 32f), "\uc0c1\uc790 \ubcf4\uc720 " + CatapultProfile.Crates + "\uac1c", bodyStyle); GUI.backgroundColor = new Color(1f, 0.70f, 0.28f);
        if (GUI.Button(new Rect(card.x + 50f, card.y + 462f, 400f, 54f), "\ubf51\uae30 \ud654\uba74\uc73c\ub85c \uc774\ub3d9")) lobbyTab = LobbyTab.Gacha;
        GUI.backgroundColor = Color.white;
    }

    private void DrawSkills(float width)
    {
        float left = width * 0.5f - 460f; GUI.Label(new Rect(left, 145f, 920f, 42f), "\uc2a4\ud0ac\uc744 \uc7a5\ucc29\ud558\uace0 \uc804\ud22c \uc911 Q\ub97c \ub20c\ub7ec \uc0ac\uc6a9", bodyStyle);
        for (int i = 0; i < CatapultProfile.SkillCount; i++)
        {
            Rect row = new Rect(left, 195f + i * 150f, 920f, 132f); DrawCard(row); bool owned = CatapultProfile.OwnsSkill(i); int level = CatapultProfile.GetSkillLevel(i);
            GUI.Label(new Rect(row.x + 24f, row.y + 15f, 575f, 34f), CatapultProfile.GetSkillName(i) + (owned ? " \ub808\ubca8 " + level : ""), bodyStyle);
            GUI.Label(new Rect(row.x + 24f, row.y + 58f, 600f, 58f), CatapultProfile.GetSkillDescription(i), smallStyle); GUI.backgroundColor = CatapultProfile.EquippedSkillId == i ? new Color(0.60f, 0.82f, 0.45f) : Color.white;
            if (owned)
            {
                if (GUI.Button(new Rect(row.x + 675f, row.y + 12f, 220f, 46f), CatapultProfile.EquippedSkillId == i ? "\uc7a5\ucc29 \uc911" : "\uc7a5\ucc29")) CatapultProfile.EquipSkill(i);
                if (GUI.Button(new Rect(row.x + 675f, row.y + 72f, 220f, 46f), level >= CatapultProfile.MaxSkillLevel ? "\ucd5c\ub300 \ub808\ubca8" : "\uac15\ud654 " + CatapultProfile.GetSkillUpgradeCost(i))) if (CatapultProfile.TryUpgradeSkill(i)) SetToast("\uc2a4\ud0ac \uac15\ud654 \uc644\ub8cc");
            }
            else
            {
                string text = CatapultProfile.Level < CatapultProfile.GetSkillUnlockLevel(i) ? "\ud574\uae08 \ub808\ubca8 " + CatapultProfile.GetSkillUnlockLevel(i) : "\uad6c\ub9e4 " + CatapultProfile.GetSkillPrice(i);
                if (GUI.Button(new Rect(row.x + 675f, row.y + 44f, 220f, 48f), text) && CatapultProfile.TryBuySkill(i)) SetToast("\uc2a4\ud0ac \ud68d\ub4dd \uc644\ub8cc");
            }
        }
        GUI.backgroundColor = Color.white;
    }

    private void DrawMissions(float width)
    {
        float left = width * 0.5f - 480f; GUI.Label(new Rect(left, 145f, 960f, 42f), "\ubaa9\ud45c\ub97c \ub2ec\uc131\ud558\uace0 \ubcf4\uc0c1\uc744 \ubc1b\uc73c\uc138\uc694", bodyStyle);
        for (int i = 0; i < CatapultProfile.MissionCount; i++)
        {
            Rect row = new Rect(left, 195f + i * 122f, 960f, 110f); DrawCard(row);
            GUI.Label(new Rect(row.x + 22f, row.y + 14f, 540f, 34f), CatapultProfile.GetMissionName(i), bodyStyle);
            GUI.Label(new Rect(row.x + 22f, row.y + 58f, 590f, 32f), "\uc9c4\ud589 " + CatapultProfile.GetMissionProgress(i) + " / " + CatapultProfile.GetMissionTarget(i) + "  |  \ubcf4\uc0c1 " + CatapultProfile.GetMissionReward(i), smallStyle);
            bool complete = CatapultProfile.GetMissionProgress(i) >= CatapultProfile.GetMissionTarget(i); bool claimed = CatapultProfile.IsMissionClaimed(i); GUI.backgroundColor = complete && !claimed ? new Color(1f, 0.70f, 0.28f) : Color.white;
            if (GUI.Button(new Rect(row.x + 720f, row.y + 28f, 210f, 54f), claimed ? "\ubc1b\uc74c" : complete ? "\ubcf4\uc0c1 \ubc1b\uae30" : "\uc9c4\ud589 \uc911")) if (CatapultProfile.ClaimMission(i)) SetToast("\ubbf8\uc158 \ubcf4\uc0c1\uc744 \ubc1b\uc558\uc2b5\ub2c8\ub2e4.");
        }
        GUI.backgroundColor = Color.white;
    }

    private void DrawProfile(float width)
    {
        Rect card = new Rect(width * 0.5f - 390f, 160f, 780f, 540f); DrawCard(card); GUI.Label(new Rect(card.x + 40f, card.y + 30f, card.width - 80f, 48f), "\ud50c\ub808\uc774\uc5b4 \ub808\ubca8 " + CatapultProfile.Level, centerStyle);
        GUI.color = new Color(0.07f, 0.11f, 0.12f, 1f); GUI.Box(new Rect(card.x + 105f, card.y + 100f, card.width - 210f, 24f), GUIContent.none); GUI.color = new Color(0.76f, 0.84f, 0.42f, 1f);
        GUI.DrawTexture(new Rect(card.x + 109f, card.y + 104f, (card.width - 218f) * CatapultProfile.ExperienceProgress, 16f), Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(new Rect(card.x + 40f, card.y + 142f, card.width - 80f, 40f), "XP " + CatapultProfile.Experience + " / " + CatapultProfile.ExperienceToNextLevel + "  |  \ub808\ubca8\uc5c5\ud558\uba74 \ucf54\uc778\uacfc \uc0c1\uc790 \ud68d\ub4dd", centerStyle);
        GUI.Label(new Rect(card.x + 44f, card.y + 208f, card.width - 88f, 40f), "\uc2a4\ud14c\uc774\uc9c0 \ucd5c\uace0 \ubcc4\uc810", bodyStyle);
        for (int i = 0; i < Stages.Length; i++) GUI.Label(new Rect(card.x + 54f, card.y + 262f + i * 44f, card.width - 108f, 34f), "\uc2a4\ud14c\uc774\uc9c0 " + (i + 1) + "   " + new string('\u2605', CatapultProfile.GetBestStars(i)) + new string('\u2606', 3 - CatapultProfile.GetBestStars(i)), bodyStyle);
    }

    private void DrawToast(float width, float height, string message)
    {
        Rect toast = new Rect(width * 0.5f - 240f, height - 152f, 480f, 44f); DrawCard(toast); GUI.Label(toast, message, centerStyle);
    }

    private void DrawDifficultySelect(float screenWidth, float screenHeight)
    {
        DrawMenuBackground(screenWidth, screenHeight); DrawWallet(screenWidth);
        Rect panel = new Rect(screenWidth * 0.5f - 370f, screenHeight * 0.5f - 260f, 740f, 520f); DrawPanel(panel);
        GUI.Label(new Rect(panel.x + 32f, panel.y + 22f, panel.width - 64f, 52f), "\ub09c\uc774\ub3c4 \uc120\ud0dd", titleStyle);
        string[] names = { "\uc26c\uc6c0", "\ubcf4\ud1b5", "\uc5b4\ub824\uc6c0" };
        string[] details = { "\uc7a5\uc560\ubb3c\uacfc \ud45c\uc801 \uccb4\ub825\uc774 \uc801\uc2b5\ub2c8\ub2e4", "\ud45c\uc801 \uccb4\ub825\uacfc \uc7a5\uc560\ubb3c\uc774 \ubcf4\ud1b5\uc785\ub2c8\ub2e4", "\ud45c\uc801 \uccb4\ub825\uacfc \uc7a5\uc560\ubb3c\uc774 \ub298\uc5b4\ub0a9\ub2c8\ub2e4" };
        for (int i = 0; i < names.Length; i++)
        {
            Rect r = new Rect(panel.x + 36f, panel.y + 96f + i * 84f, panel.width - 72f, 68f);
            GUI.backgroundColor = (int)difficulty == i ? new Color(0.66f, 0.85f, 0.48f) : new Color(0.82f, 0.86f, 0.82f);
            if (GUI.Button(r, names[i] + "  |  " + details[i])) { difficulty = (Difficulty)i; audioFeedback.PlayMenuSelect(); }
        }
        GUI.backgroundColor = Color.white;
        if (GUI.Button(new Rect(panel.x + 36f, panel.y + 444f, 190f, 54f), "\ub85c\ube44\ub85c")) { state = SessionState.Lobby; }
        GUI.backgroundColor = new Color(0.67f, 0.86f, 0.46f);
        if (GUI.Button(new Rect(panel.x + panel.width - 236f, panel.y + 444f, 200f, 54f), "\uc2a4\ud14c\uc774\uc9c0 \uc120\ud0dd")) { state = SessionState.StageSelect; audioFeedback.PlayMenuSelect(); }
        GUI.backgroundColor = Color.white;
    }

    private void DrawStageSelect(float screenWidth, float screenHeight)
    {
        DrawMenuBackground(screenWidth, screenHeight); DrawWallet(screenWidth);
        Rect panel = new Rect(screenWidth * 0.5f - 410f, screenHeight * 0.5f - 310f, 820f, 620f); DrawPanel(panel);
        GUI.Label(new Rect(panel.x + 32f, panel.y + 18f, panel.width - 64f, 52f), "\uc2a4\ud14c\uc774\uc9c0 \uc120\ud0dd", titleStyle);
        GUI.Label(new Rect(panel.x + 32f, panel.y + 68f, panel.width - 64f, 32f), "\uac01 \uc2a4\ud14c\uc774\uc9c0\ub294 \uc810\uc810 \uc5b4\ub824\uc6cc\uc9c0\ub294 \uc138 \uc6e8\uc774\ube0c\ub85c \uad6c\uc131\ub429\ub2c8\ub2e4.", smallStyle);
        for (int i = 0; i < Stages.Length; i++)
        {
            int column = i % 2, row = i / 2;
            Rect buttonRect = new Rect(panel.x + 30f + column * 374f, panel.y + 112f + row * 106f, 360f, 96f);
            StageDefinition stage = Stages[i];
            string stars = new string('\u2605', CatapultProfile.GetBestStars(i)) + new string('\u2606', 3 - CatapultProfile.GetBestStars(i));
            string label = (i + 1) + ". " + stage.Name + "  " + stars + "\n3\uac1c \uc6e8\uc774\ube0c  |  \ud45c\uc801 \uccb4\ub825 " + stage.TargetHealth + "-" + (stage.TargetHealth + 4) + "  |  \uc7a5\uc560\ubb3c " + stage.Obstacles.Length;
            GUI.backgroundColor = selectedStageIndex == i ? new Color(0.66f, 0.85f, 0.48f) : new Color(0.82f, 0.86f, 0.82f);
            if (GUI.Button(buttonRect, label, stageButtonStyle)) { selectedStageIndex = i; audioFeedback.PlayMenuSelect(); }
        }
        GUI.backgroundColor = new Color(0.82f, 0.86f, 0.82f);
        if (GUI.Button(new Rect(panel.x + 30f, panel.y + 550f, 180f, 52f), "\ub4a4\ub85c")) state = SessionState.DifficultySelect;
        if (GUI.Button(new Rect(panel.x + 222f, panel.y + 550f, 180f, 52f), "\ub85c\ube44")) OpenLobby();
        GUI.backgroundColor = new Color(0.67f, 0.86f, 0.46f);
        if (GUI.Button(new Rect(panel.x + panel.width - 218f, panel.y + 550f, 188f, 52f), "\uc2a4\ud14c\uc774\uc9c0 \uc785\uc7a5")) BeginStage(selectedStageIndex, true);
        GUI.backgroundColor = Color.white;
    }

    private void DrawHud(float screenWidth, float screenHeight)
    {
        GUI.Box(new Rect(22f, 20f, 460f, 274f), GUIContent.none, cardStyle);
        StageDefinition stage = Stages[Mathf.Clamp(stageIndex, 0, Stages.Length - 1)];
        GUI.Label(new Rect(40f, 28f, 420f, 50f), "\ud22c\uc11d\uae30 \uc804\ud22c", titleStyle);
        GUI.Label(new Rect(40f, 78f, 420f, 34f), "\uc2a4\ud14c\uc774\uc9c0 " + StageNumber + "/" + Stages.Length + "  |  " + stage.Name, bodyStyle);
        GUI.Label(new Rect(40f, 114f, 420f, 30f), "\uc6e8\uc774\ube0c " + WaveNumber + "/" + WavesPerStage + "  |  " + GetDifficultyName(), smallStyle);
        GUI.Label(new Rect(40f, 148f, 420f, 30f), "\uc810\uc218 " + score + "   \ubc1c\uc0ac " + shotsFired + "   \uccb4\ub825 " + (activeTarget != null ? activeTarget.Health.ToString() : "\uc815\ub9ac \uc911"), smallStyle);
        GUI.Label(new Rect(40f, 180f, 420f, 28f), "A / D \uc774\ub3d9   |   W / S \uc870\uc900   |   Q \uc2a4\ud0ac", smallStyle);
        float charge = launcher != null ? launcher.Charge01 : 0f;
        GUI.Label(new Rect(40f, 211f, 86f, 26f), "\ubc1c\uc0ac \ud798", smallStyle); GUI.Box(new Rect(128f, 215f, 310f, 18f), GUIContent.none);
        GUI.color = Color.Lerp(new Color(0.44f, 0.76f, 0.48f), new Color(0.97f, 0.69f, 0.29f), charge); GUI.DrawTexture(new Rect(132f, 219f, 302f * charge, 10f), Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(new Rect(40f, 241f, 420f, 28f), "\uac01\ub3c4 " + (launcher != null ? Mathf.RoundToInt(launcher.AimAngle) : 0) + "\ub3c4  |  " + (skillTimer > 0f ? "\uc2a4\ud0ac " + skillTimer.ToString("0") + "\ucd08" : skillCooldown > 0f ? "\uc7ac\uc0ac\uc6a9 \ub300\uae30 " + skillCooldown.ToString("0") + "\ucd08" : "\uc2a4\ud0ac \uc900\ube44 \uc644\ub8cc"), smallStyle);
        GUI.Box(new Rect(22f, screenHeight - 94f, 800f, 76f), GUIContent.none, cardStyle);
        GUI.Label(new Rect(42f, screenHeight - 84f, 760f, 30f), "F / Space\ub97c \ub20c\ub7ec \ucda9\uc804 \ud6c4 \ub5bc\uc5b4 \ubc1c\uc0ac  |  Esc \uc77c\uc2dc \uc815\uc9c0", smallStyle);
        GUI.Label(new Rect(42f, screenHeight - 52f, 760f, 30f), statusMessage, smallStyle);
        if (toastTimer > 0f) GUI.Label(new Rect(screenWidth * 0.5f - 260f, 28f, 520f, 34f), toastMessage, centerStyle);
    }

    private void DrawPauseMenu(float screenWidth, float screenHeight)
    {
        Rect panel = new Rect(screenWidth * 0.5f - 230f, screenHeight * 0.5f - 170f, 460f, 340f);
        DrawPanel(panel);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 22f, panel.width - 48f, 52f), "\uc77c\uc2dc \uc815\uc9c0", centerStyle);
        if (GUI.Button(new Rect(panel.x + 80f, panel.y + 95f, 300f, 54f), "\uacc4\uc18d\ud558\uae30 (Esc)")) ResumeGame();
        if (GUI.Button(new Rect(panel.x + 80f, panel.y + 165f, 300f, 54f), "\uc2a4\ud14c\uc774\uc9c0 \ub2e4\uc2dc \uc2dc\uc791 (R)")) BeginStage(stageIndex, true);
        if (GUI.Button(new Rect(panel.x + 80f, panel.y + 235f, 300f, 54f), "\ub85c\ube44")) OpenLobby();
    }

    private void DrawStageClearMenu(float screenWidth, float screenHeight)
    {
        Rect panel = new Rect(screenWidth * 0.5f - 300f, screenHeight * 0.5f - 235f, 600f, 470f); DrawPanel(panel);
        GUI.Label(new Rect(panel.x + 28f, panel.y + 22f, panel.width - 56f, 50f), "\uc2a4\ud14c\uc774\uc9c0 \ud074\ub9ac\uc5b4!", centerStyle);
        GUI.Label(new Rect(panel.x + 28f, panel.y + 82f, panel.width - 56f, 50f), new string('\u2605', lastClearStars) + new string('\u2606', 3 - lastClearStars), centerStyle);
        GUI.Label(new Rect(panel.x + 28f, panel.y + 142f, panel.width - 56f, 34f), "\ud074\ub9ac\uc5b4 \uc2dc\uac04 " + lastClearSeconds.ToString("0.0") + "\ucd08", centerStyle);
        GUI.Label(new Rect(panel.x + 28f, panel.y + 184f, panel.width - 56f, 34f), "\ubcf4\uc0c1 +" + lastClearCoins + " \ucf54\uc778   |   " + lastClearStars + " \ubcc4", centerStyle);
        GUI.Label(new Rect(panel.x + 28f, panel.y + 226f, panel.width - 56f, 34f), "\ucd1d \uc810\uc218 " + score + "  |  \ubc1c\uc0ac " + shotsFired, centerStyle);
        if (GUI.Button(new Rect(panel.x + 80f, panel.y + 300f, 440f, 56f), "\ub2e4\uc74c \uc2a4\ud14c\uc774\uc9c0")) StartNextStage();
        if (GUI.Button(new Rect(panel.x + 80f, panel.y + 372f, 440f, 54f), "\ub85c\ube44\ub85c")) OpenLobby();
    }

    private void DrawCampaignClearMenu(float screenWidth, float screenHeight)
    {
        Rect panel = new Rect(screenWidth * 0.5f - 300f, screenHeight * 0.5f - 235f, 600f, 470f); DrawPanel(panel);
        GUI.Label(new Rect(panel.x + 28f, panel.y + 32f, panel.width - 56f, 54f), "\ucea0\ud398\uc778 \uc644\ub8cc!", centerStyle);
        GUI.Label(new Rect(panel.x + 28f, panel.y + 104f, panel.width - 56f, 50f), new string('\u2605', lastClearStars) + new string('\u2606', 3 - lastClearStars), centerStyle);
        GUI.Label(new Rect(panel.x + 28f, panel.y + 172f, panel.width - 56f, 40f), "\ucd5c\uc885 \uc2a4\ud14c\uc774\uc9c0 \ubcf4\uc0c1 +" + lastClearCoins + " \ucf54\uc778", centerStyle);
        GUI.Label(new Rect(panel.x + 28f, panel.y + 226f, panel.width - 56f, 36f), "\ucd1d \uc810\uc218 " + score, centerStyle);
        if (GUI.Button(new Rect(panel.x + 80f, panel.y + 300f, 440f, 54f), "\ub2e4\uc2dc \ud50c\ub808\uc774")) BeginStage(0, true);
        if (GUI.Button(new Rect(panel.x + 80f, panel.y + 372f, 440f, 54f), "\ub85c\ube44\ub85c")) OpenLobby();
    }

    private void DrawPanel(Rect panel)
    {
        GUI.Box(panel, GUIContent.none, cardStyle);
    }

    private string GetDifficultyName()
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return "\uc26c\uc6c0";
            case Difficulty.Hard: return "\uc5b4\ub824\uc6c0";
            default: return "\ubcf4\ud1b5";
        }
    }

    private void EnsureGuiStyles()
    {
        if (titleStyle != null)
        {
            GUI.skin.button = buttonStyle;
            return;
        }

        Texture2D buttonNormal = CreateRoundedTexture(new Color(1f, 0.70f, 0.25f), new Color(0.58f, 0.29f, 0.10f));
        Texture2D buttonHover = CreateRoundedTexture(new Color(1f, 0.84f, 0.38f), new Color(0.69f, 0.39f, 0.10f));
        Texture2D buttonActive = CreateRoundedTexture(new Color(0.91f, 0.52f, 0.16f), new Color(0.48f, 0.23f, 0.08f));
        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(14, 14, 9, 9),
            border = new RectOffset(16, 16, 16, 16),
            normal = { background = buttonNormal, textColor = new Color(0.12f, 0.16f, 0.20f) },
            hover = { background = buttonHover, textColor = new Color(0.08f, 0.12f, 0.16f) },
            active = { background = buttonActive, textColor = Color.white },
            focused = { background = buttonHover, textColor = new Color(0.08f, 0.12f, 0.16f) }
        };
        GUI.skin.button = buttonStyle;
        cardStyle = new GUIStyle(GUI.skin.box)
        {
            border = new RectOffset(18, 18, 18, 18),
            normal = { background = CreateRoundedTexture(new Color(0.055f, 0.12f, 0.19f, 0.97f), new Color(0.34f, 0.65f, 0.70f, 0.95f)) }
        };

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 38,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.84f, 0.42f) }
        };
        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };
        smallStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 17,
            normal = { textColor = new Color(0.91f, 0.94f, 0.91f) }
        };
        centerStyle = new GUIStyle(bodyStyle)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 25
        };
        stageButtonStyle = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 17,
            wordWrap = true,
            padding = new RectOffset(12, 8, 6, 6)
        };
    }

    private static Texture2D CreateRoundedTexture(Color fill, Color outline)
    {
        const int size = 64;
        const float radius = 12f;
        const float border = 3.5f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Runtime UI Panel";
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[size * size];
        Vector2 half = new Vector2(size * 0.5f - radius, size * 0.5f - radius);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 q = new Vector2(Mathf.Abs(x + 0.5f - size * 0.5f), Mathf.Abs(y + 0.5f - size * 0.5f)) - half;
                float distance = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
                pixels[y * size + x] = distance > 0f ? Color.clear : distance > -border ? outline : fill;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    internal static Sprite CreateSquareSprite()
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.name = "Runtime White Pixel";
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        texture.filterMode = FilterMode.Point;
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
    }

    internal static Sprite CreateCircleSprite()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Runtime Circle";
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                pixels[y * size + x] = distance <= size * 0.46f ? Color.white : Color.clear;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Point;
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    internal static Sprite SquareSprite
    {
        get { return RuntimeSprites.Square; }
    }

    internal static SpriteRenderer CreateBlock(string objectName, Vector2 position, Vector2 size, Color color, Transform parent, int sortingOrder, bool addCollider)
    {
        GameObject block = new GameObject(objectName);
        if (parent != null)
        {
            block.transform.SetParent(parent, false);
            block.transform.localPosition = new Vector3(position.x, position.y, 0f);
        }
        else
        {
            block.transform.position = position;
        }
        block.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer renderer = block.AddComponent<SpriteRenderer>();
        renderer.sprite = RuntimeSprites.Square;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        if (addCollider)
        {
            block.AddComponent<BoxCollider2D>();
        }
        return renderer;
    }

    private static class RuntimeSprites
    {
        private static Sprite square;
        public static Sprite Square
        {
            get
            {
                if (square == null) square = CatapultGameController.CreateSquareSprite();
                return square;
            }
        }

        private static Sprite circle;
        public static Sprite Circle
        {
            get
            {
                if (circle == null) circle = CatapultGameController.CreateCircleSprite();
                return circle;
            }
        }
    }

    internal static Sprite CircleSprite
    {
        get { return RuntimeSprites.Circle; }
    }
}

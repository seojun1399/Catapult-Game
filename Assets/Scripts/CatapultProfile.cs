using UnityEngine;

/// <summary>Persistent wallet, progression, equipment, upgrades, skills, and missions.</summary>
public static class CatapultProfile
{
    public const int MaxUpgradeLevel = 5;
    public const int MaxCatapultCount = MaxUpgradeLevel + 1;
    public const int MaxSkillLevel = 3;
    public const int CratePrice = 300;

    public struct CatapultData
    {
        public readonly string Name, Rarity, Description;
        public readonly int DamageBonus, UnlockLevel;
        public readonly float PowerMultiplier, ReloadMultiplier;
        public CatapultData(string name, string rarity, string description, int damage, float power, float reload, int unlock)
        { Name = name; Rarity = rarity; Description = description; DamageBonus = damage; PowerMultiplier = power; ReloadMultiplier = reload; UnlockLevel = unlock; }
    }

    private static readonly CatapultData[] CatapultCatalog =
    {
        new CatapultData("\uae30\ubcf8 \ud22c\uc11d\uae30", "\uc77c\ubc18", "\uade0\ud615 \uc7a1\ud78c \uae30\ubcf8 \uc7a5\ube44", 0, 1f, 1f, 1),
        new CatapultData("\uc2e0\uc18d \ud22c\uc11d\uae30", "\ud76c\uadc0", "\uc7ac\uc7a5\uc804\uc740 \ube60\ub974\uc9c0\ub9cc \ubc1c\uc0ac \uc704\ub825\uc774 \ub0ae\uc2b5\ub2c8\ub2e4", 0, 0.94f, 0.72f, 1),
        new CatapultData("\ubc14\uc704 \ubd84\uc1c4\uae30", "\uc601\uc6c5", "\ubb34\uac70\uc6b4 \ub3cc\ub85c \ucd94\uac00 \ud53c\ud574\ub97c \uc90d\ub2c8\ub2e4", 2, 1.05f, 1.24f, 2),
        new CatapultData("\ubc14\ub78c \ucd94\uaca9\uc790", "\uc804\uc124", "\uac15\ub825\ud55c \uc7a5\uac70\ub9ac \ubc1c\uc0ac", 0, 1.28f, 0.96f, 4)
    };
    private static readonly string[] SkillNames = { "\ube60\ub978 \ubc1c\uc0ac", "\uac15\ub825\ud55c \ub3cc", "\ucd94\uac00 \ud22c\uc11d\uae30", "\uc5f0\uc18d \ubc1c\uc0ac" };
    private static readonly string[] SkillDescriptions =
    {
        "\uc77c\uc815 \uc2dc\uac04 \ub3d9\uc548 \ub354 \ube60\ub974\uac8c \ubc1c\uc0ac\ud569\ub2c8\ub2e4.",
        "\uc77c\uc815 \uc2dc\uac04 \ub3d9\uc548 \uacf5\uaca9\ub825\uc774 \uc99d\uac00\ud569\ub2c8\ub2e4.",
        "\uc77c\uc815 \uc2dc\uac04 \ub3d9\uc548 \ucd94\uac00 \ud22c\uc11d\uae30\uac00 \ud568\uaed8 \ubc1c\uc0ac\ud569\ub2c8\ub2e4.",
        "\uc7ac\uc0ac\uc6a9 \ub300\uae30 \uc5c6\uc774 \ubaa8\ub4e0 \ud22c\uc11d\uae30\uac00 \uc5f0\uc18d\uc73c\ub85c \ub3cc\uc744 \ubc1c\uc0ac\ud569\ub2c8\ub2e4."
    };
    private static readonly int[] SkillPrices = { 250, 300, 500, 650 };
    private static readonly int[] SkillUnlockLevels = { 2, 2, 5, 3 };
    private static string Key(string key) { return "Catapult.Profile." + key; }

    static CatapultProfile()
    {
        // Give every profile a usable starter skill, including existing saves from before the skill system.
        int ownedSkills = PlayerPrefs.GetInt(Key("OwnedSkills"), 0) | 1;
        PlayerPrefs.SetInt(Key("OwnedSkills"), ownedSkills);
        if (!PlayerPrefs.HasKey(Key("EquippedSkill")) || PlayerPrefs.GetInt(Key("EquippedSkill"), -1) < 0)
            PlayerPrefs.SetInt(Key("EquippedSkill"), 0);
        if (!PlayerPrefs.HasKey(Key("SkillLevel.0"))) PlayerPrefs.SetInt(Key("SkillLevel.0"), 1);
        PlayerPrefs.Save();
    }

    public static int Coins { get { return PlayerPrefs.GetInt(Key("Coins"), 500); } }
    public static int Gems { get { return PlayerPrefs.GetInt(Key("Gems"), 0); } }
    public static int Crates { get { return PlayerPrefs.GetInt(Key("Crates"), 0); } }
    public static int Level { get { return Mathf.Max(1, PlayerPrefs.GetInt(Key("Level"), 1)); } }
    public static int Experience { get { return Mathf.Max(0, PlayerPrefs.GetInt(Key("Experience"), 0)); } }
    public static int ExperienceToNextLevel { get { return 100 + (Level - 1) * 75; } }
    public static float ExperienceProgress { get { return Mathf.Clamp01(Experience / (float)ExperienceToNextLevel); } }
    public static int EquippedCatapultId { get { return Mathf.Clamp(PlayerPrefs.GetInt(Key("EquippedCatapult"), 0), 0, CatapultCatalog.Length - 1); } }
    public static int EquippedSkillId { get { return PlayerPrefs.GetInt(Key("EquippedSkill"), -1); } }
    public static CatapultData EquippedCatapult { get { return CatapultCatalog[EquippedCatapultId]; } }
    public static int AttackUpgrade { get { return GetUpgrade("Attack"); } }
    public static int PowerUpgrade { get { return GetUpgrade("Power"); } }
    public static int ReloadUpgrade { get { return GetUpgrade("Reload"); } }
    public static int CatapultCount { get { return 1 + GetUpgrade("Catapults"); } }
    public static int GetCatapultCount() { return CatapultCatalog.Length; }
    public static CatapultData GetCatapult(int id) { return CatapultCatalog[Mathf.Clamp(id, 0, CatapultCatalog.Length - 1)]; }
    public static bool OwnsCatapult(int id) { return id >= 0 && id < CatapultCatalog.Length && (PlayerPrefs.GetInt(Key("OwnedCatapults"), 1) & (1 << id)) != 0; }
    public static bool OwnsSkill(int id) { return id >= 0 && id < SkillNames.Length && (PlayerPrefs.GetInt(Key("OwnedSkills"), 0) & (1 << id)) != 0; }
    public static int SkillCount { get { return SkillNames.Length; } }
    public static string GetSkillName(int id) { return SkillNames[Mathf.Clamp(id, 0, SkillNames.Length - 1)]; }
    public static string GetSkillDescription(int id) { return SkillDescriptions[Mathf.Clamp(id, 0, SkillDescriptions.Length - 1)]; }
    public static int GetSkillUnlockLevel(int id) { return SkillUnlockLevels[Mathf.Clamp(id, 0, SkillUnlockLevels.Length - 1)]; }
    public static int GetSkillPrice(int id) { return SkillPrices[Mathf.Clamp(id, 0, SkillPrices.Length - 1)]; }
    public static int GetSkillLevel(int id) { return PlayerPrefs.GetInt(Key("SkillLevel." + id), 0); }

    public static int GetUpgrade(int index) { string[] n = { "Attack", "Power", "Reload", "Catapults" }; return GetUpgrade(n[Mathf.Clamp(index, 0, n.Length - 1)]); }
    private static int GetUpgrade(string name) { return Mathf.Clamp(PlayerPrefs.GetInt(Key("Upgrade." + name), 0), 0, MaxUpgradeLevel); }
    public static int GetUpgradeCost(int index) { return 120 + GetUpgrade(index) * 130; }
    public static bool TryUpgrade(int index)
    {
        string[] n = { "Attack", "Power", "Reload", "Catapults" }; index = Mathf.Clamp(index, 0, n.Length - 1);
        int level = GetUpgrade(index), cost = GetUpgradeCost(index);
        if (level >= MaxUpgradeLevel || Coins < cost) return false;
        AddCoins(-cost); PlayerPrefs.SetInt(Key("Upgrade." + n[index]), level + 1); PlayerPrefs.Save(); return true;
    }
    public static int GetProjectileDamage() { return 1 + AttackUpgrade + EquippedCatapult.DamageBonus; }
    public static float GetProjectilePowerMultiplier() { return EquippedCatapult.PowerMultiplier * (1f + PowerUpgrade * 0.045f); }
    public static float GetReloadMultiplier() { return EquippedCatapult.ReloadMultiplier * (1f - ReloadUpgrade * 0.085f); }
    public static int GetBestStars(int stage) { return PlayerPrefs.GetInt(Key("Stars." + stage), 0); }
    public static void SaveBestStars(int stage, int stars) { PlayerPrefs.SetInt(Key("Stars." + stage), Mathf.Max(GetBestStars(stage), Mathf.Clamp(stars, 0, 3))); PlayerPrefs.Save(); }

    public static int AddExperience(int amount)
    {
        int start = Level, level = start, xp = Experience + Mathf.Max(0, amount);
        while (xp >= 100 + (level - 1) * 75)
        {
            xp -= 100 + (level - 1) * 75; level++; AddCoins(100 + level * 35);
            if (level == 3 || level == 5 || level == 8) AddCrates(1);
        }
        PlayerPrefs.SetInt(Key("Level"), level); PlayerPrefs.SetInt(Key("Experience"), xp); PlayerPrefs.Save(); return level - start;
    }
    public static bool TryBuyCrate() { if (Coins < CratePrice) return false; AddCoins(-CratePrice); AddCrates(1); return true; }
    public static bool TryBuyCrateBundle(int crateCount, int price)
    {
        if (crateCount <= 0 || price <= 0 || Coins < price) return false;
        AddCoins(-price);
        AddCrates(crateCount);
        return true;
    }

    public static bool TryExchangeGemsForCoins(int gemCost, int coinReward)
    {
        if (gemCost <= 0 || coinReward <= 0 || Gems < gemCost) return false;
        AddGems(-gemCost);
        AddCoins(coinReward);
        return true;
    }

    public static bool TryOpenCrate(out string result)
    {
        if (Crates <= 0) { result = "\ubcf4\uc720\ud55c \uc0c1\uc790\uac00 \uc5c6\uc2b5\ub2c8\ub2e4"; return false; }
        AddCrates(-1);
        int[] weights = { 60, 28, 12 };
        int totalWeight = 0;
        for (int candidateId = 1; candidateId < CatapultCatalog.Length; candidateId++)
            if (Level >= CatapultCatalog[candidateId].UnlockLevel) totalWeight += weights[candidateId - 1];
        int roll = Random.Range(0, totalWeight), id = 1;
        for (int candidate = 1; candidate < CatapultCatalog.Length; candidate++)
        {
            if (Level < CatapultCatalog[candidate].UnlockLevel) continue;
            int weight = weights[candidate - 1];
            if (roll < weight) { id = candidate; break; }
            roll -= weight;
        }
        if (OwnsCatapult(id)) { AddCoins(180); result = "\uc911\ubcf5 \ud68d\ub4dd: " + CatapultCatalog[id].Name + " : 180 \ucf54\uc778"; return true; }
        PlayerPrefs.SetInt(Key("OwnedCatapults"), PlayerPrefs.GetInt(Key("OwnedCatapults"), 1) | (1 << id)); PlayerPrefs.Save();
        result = "\ud68d\ub4dd: " + CatapultCatalog[id].Rarity + " \ud22c\uc11d\uae30 " + CatapultCatalog[id].Name; return true;
    }
    public static float GetCrateDropChance(int catapultId)
    {
        if (catapultId <= 0 || catapultId >= CatapultCatalog.Length || Level < CatapultCatalog[catapultId].UnlockLevel) return 0f;
        int[] weights = { 60, 28, 12 };
        int totalWeight = 0;
        for (int id = 1; id < CatapultCatalog.Length; id++)
            if (Level >= CatapultCatalog[id].UnlockLevel) totalWeight += weights[id - 1];
        return totalWeight == 0 ? 0f : (float)weights[catapultId - 1] / totalWeight;
    }
    public static bool EquipCatapult(int id) { if (!OwnsCatapult(id)) return false; PlayerPrefs.SetInt(Key("EquippedCatapult"), id); PlayerPrefs.Save(); return true; }
    public static bool CanUnlockSkill(int id) { return id >= 0 && id < SkillNames.Length && Level >= GetSkillUnlockLevel(id); }
    public static bool TryBuySkill(int id)
    {
        if (!CanUnlockSkill(id) || OwnsSkill(id) || Coins < GetSkillPrice(id)) return false;
        AddCoins(-GetSkillPrice(id)); PlayerPrefs.SetInt(Key("OwnedSkills"), PlayerPrefs.GetInt(Key("OwnedSkills"), 0) | (1 << id)); PlayerPrefs.SetInt(Key("SkillLevel." + id), 1); PlayerPrefs.Save(); return true;
    }
    public static bool EquipSkill(int id) { if (!OwnsSkill(id)) return false; PlayerPrefs.SetInt(Key("EquippedSkill"), id); PlayerPrefs.Save(); return true; }
    public static int GetSkillUpgradeCost(int id) { return 180 + GetSkillLevel(id) * 170; }
    public static bool TryUpgradeSkill(int id)
    {
        int level = GetSkillLevel(id), cost = GetSkillUpgradeCost(id);
        if (!OwnsSkill(id) || level >= MaxSkillLevel || Coins < cost) return false;
        AddCoins(-cost); PlayerPrefs.SetInt(Key("SkillLevel." + id), level + 1); PlayerPrefs.Save(); return true;
    }
    public static void AddCoins(int amount) { PlayerPrefs.SetInt(Key("Coins"), Mathf.Max(0, Coins + amount)); PlayerPrefs.Save(); }
    public static void AddGems(int amount) { PlayerPrefs.SetInt(Key("Gems"), Mathf.Max(0, Gems + amount)); PlayerPrefs.Save(); }
    public static void AddCrates(int amount) { PlayerPrefs.SetInt(Key("Crates"), Mathf.Max(0, Crates + amount)); PlayerPrefs.Save(); }

    public static int MissionCount { get { return 4; } }
    public static string GetMissionName(int id)
    {
        switch (id) { case 0: return "\ud45c\uc801 \uba85\uc911 25\ud68c"; case 1: return "\uc2a4\ud14c\uc774\uc9c0 2\ud68c \ud074\ub9ac\uc5b4"; case 2: return "\uc5b4\ub824\uc6c0 \ub09c\uc774\ub3c4 \uc2a4\ud14c\uc774\uc9c0 \ud074\ub9ac\uc5b4"; default: return "\uc2a4\ud0ac 3\ud68c \uc0ac\uc6a9"; }
    }
    public static string GetMissionReward(int id)
    {
        switch (id) { case 0: return "300 \ucf54\uc778"; case 1: return "\uc0c1\uc790 1\uac1c"; case 2: return "\ubcf4\uc11d 20\uac1c"; default: return "\uc0c1\uc790 1\uac1c + 150 \ucf54\uc778"; }
    }
    public static int GetMissionTarget(int id) { return id == 0 ? 25 : id == 1 ? 2 : id == 2 ? 1 : 3; }
    public static int GetMissionProgress(int id) { return Mathf.Clamp(PlayerPrefs.GetInt(Key("MissionProgress." + id), 0), 0, GetMissionTarget(id)); }
    public static bool IsMissionClaimed(int id) { return PlayerPrefs.GetInt(Key("MissionClaimed." + id), 0) != 0; }
    public static void RecordHit() { AddMissionProgress(0, 1); }
    public static void RecordStageClear(bool hard) { AddMissionProgress(1, 1); if (hard) AddMissionProgress(2, 1); }
    public static void RecordSkillUse() { AddMissionProgress(3, 1); }
    private static void AddMissionProgress(int id, int amount)
    {
        if (IsMissionClaimed(id)) return; PlayerPrefs.SetInt(Key("MissionProgress." + id), Mathf.Min(GetMissionTarget(id), GetMissionProgress(id) + amount)); PlayerPrefs.Save();
    }
    public static bool ClaimMission(int id)
    {
        if (id < 0 || id >= MissionCount || IsMissionClaimed(id) || GetMissionProgress(id) < GetMissionTarget(id)) return false;
        switch (id) { case 0: AddCoins(300); break; case 1: AddCrates(1); break; case 2: AddGems(20); break; default: AddCrates(1); AddCoins(150); break; }
        PlayerPrefs.SetInt(Key("MissionClaimed." + id), 1); PlayerPrefs.Save(); return true;
    }
}

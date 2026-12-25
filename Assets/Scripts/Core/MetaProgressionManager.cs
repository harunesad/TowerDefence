using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using TowerDefence.Data;
using TowerDefence.Core.Security;

namespace TowerDefence.Core
{
    [System.Serializable]
    public class LevelProgress
    {
        public string levelID;
        public int difficultyLevel = 1; // 1: Normal, 2: Hard, 3: Expert
        public int stars;
        public bool isCompleted;
    }

    [System.Serializable]
    public class HeroProgressEntry
    {
        public string heroID;
        public int level = 1;
    }

    [System.Serializable]
    public class SaveData
    {
        public int totalKarma;
        public int totalCrystals; // Yeni ikinci para birimi
        public long lastDailyRewardTime; // Son gunluk odul zamani (Ticks)
        public long dailyRewardStartTicks; // ilk odulun alindigi takvim gunu
        public int dailyRewardDayIndex; // Alinmis gun sayisi (0=henuz baslamamis, 30=tamamlandi)
        public List<string> unlockedSkillIDs = new List<string>();
        public List<string> selectedSkillIDs = new List<string>();
        public bool passiveSelectionMigrated;
        public List<string> unlockedSpellIDs = new List<string>(); // Acilan aktif buyuler
        public List<string> equippedSpellIDs = new List<string>(); // Kusatilan buyuler
        public List<string> unlockedHeroIDs = new List<string>();
        public List<string> equippedHeroIDs = new List<string>(); // Maksimum 2
        public List<string> equippedUnitNames = new List<string>(); // Maksimum 5
        // Taraf bazli loadout kayitlari (Light ve Dark ayri saklanir)
        public List<string> lightEquippedHeroIDs = new List<string>();
        public List<string> darkEquippedHeroIDs = new List<string>();
        public List<string> lightEquippedUnitNames = new List<string>();
        public List<string> darkEquippedUnitNames = new List<string>();
        public List<string> lightEquippedSpellIDs = new List<string>();
        public List<string> darkEquippedSpellIDs = new List<string>();
        public List<HeroProgressEntry> heroProgressList = new List<HeroProgressEntry>();
        
        // Geriye donuk uyumluluk icin tutuluyor
        public int highestUnlockedLevelIndex = 0;
        
        // Yeni Zorluk Sistemi Degiskenleri
        public int highestUnlockedGlobalDifficulty = 1;
        public List<int> highestUnlockedLevelIndexPerDifficulty = new List<int> { 0, 0, 0, 0 }; // indeksler: 1=Normal, 2=Hard, 3=Expert
        
        public List<LevelProgress> levelProgressList = new List<LevelProgress>();
        public long lastFortuneWheelTime; // Son cark cevirme zamani (Ticks)
        public long lastFortuneWheelAdTime; // Son reklamla cark cevirme zamani (Ticks)
        public List<string> crystalVaultClaimedLevels = new List<string>();
        public List<string> completedTutorialSteps;
        public bool adsRemoved;
        public int bonusSkillSlots;
        public List<string> purchasedNonConsumableIDs = new List<string>();
        public List<string> appliedIapTransactionIds = new List<string>();
    }

    public class MetaProgressionManager : MonoBehaviour
    {
        public static MetaProgressionManager Instance { get; private set; }

        [Header("State")]
        [SerializeField] private SaveData saveData = new SaveData();
        readonly List<string> sessionTutorialSteps = new List<string>();
        
        private string savePath;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
                savePath = Path.Combine(Application.persistentDataPath, "meta_progression.json");
                LoadGame();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            EnsureStarterHeroUnlocked();
        }

        [Header("Config")]
        [SerializeField] private List<SkillNodeData> allAvailableSkills;
        [SerializeField] private List<HeroData> allAvailableHeroes;

        public event System.Action OnHeroProgressChanged;

        [Header("Skill Tree Limits")]
        [SerializeField] private int maxSkillsUnlocked = 10; // Maksimum acilabilir skill sayisi

        public int GetMaxSkillsUnlocked() => maxSkillsUnlocked;
        public int GetCurrentSkillsUnlocked() => CountSelectedPassives();

        private int CountSelectedPassives()
        {
            if (saveData == null || saveData.selectedSkillIDs == null) return 0;
            List<SkillNodeData> pool = SkillPool();
            int count = 0;
            foreach (string id in saveData.selectedSkillIDs)
            {
                SkillNodeData skill = pool.Find(s => s != null && s.skillID == id);
                if (skill != null && skill.upgradeType == UpgradeType.UnlockSpell)
                    continue;
                count++;
            }
            return count;
        }

        List<SkillNodeData> SkillPool()
        {
            if (allAvailableSkills != null && allAvailableSkills.Count > 0)
                return allAvailableSkills;
            return new List<SkillNodeData>(Resources.FindObjectsOfTypeAll<SkillNodeData>());
        }

        static bool IsPassive(SkillNodeData skill)
        {
            return skill != null && skill.upgradeType != UpgradeType.UnlockSpell;
        }

        public void SetMaxSkillsUnlocked(int value) => maxSkillsUnlocked = value;

        public void AddKarma(int amount)
        {
            saveData.totalKarma += amount;
            SaveGame();
        }

        public void AddCrystals(int amount)
        {
            saveData.totalCrystals += amount;
            SaveGame();
        }

        public int GetTotalCrystals() => saveData.totalCrystals;

        public long GetLastFortuneWheelTime() => saveData.lastFortuneWheelTime;

        public void SetLastFortuneWheelTime(long ticks, bool save = true)
        {
            saveData.lastFortuneWheelTime = ticks;
            if (save) SaveGame();
        }

        public long GetLastFortuneWheelAdTime() => saveData.lastFortuneWheelAdTime;

        public void SetLastFortuneWheelAdTime(long ticks, bool save = true)
        {
            saveData.lastFortuneWheelAdTime = ticks;
            if (save) SaveGame();
        }

        public long GetLastDailyRewardTime() => saveData.lastDailyRewardTime;

        public void SetLastDailyRewardTime(long ticks)
        {
            saveData.lastDailyRewardTime = ticks;
            SaveGame();
        }

        public long GetDailyRewardStartTicks() => saveData.dailyRewardStartTicks;

        public void SetDailyRewardStartTicks(long ticks)
        {
            saveData.dailyRewardStartTicks = ticks;
            SaveGame();
        }

        public int GetDailyRewardDayIndex() => saveData.dailyRewardDayIndex;

        public void SetDailyRewardDayIndex(int index)
        {
            saveData.dailyRewardDayIndex = index;
            SaveGame();
        }

        public bool TryUnlockSkill(SkillNodeData skill)
        {
            if (saveData.totalKarma >= skill.karmaCost && saveData.totalCrystals >= skill.crystalCost && !IsSkillUnlocked(skill.skillID))
            {
                // onkosul kontrolu
                foreach (var req in skill.requiredSkills)
                {
                    if (!IsSkillUnlocked(req.skillID)) return false;
                }

                saveData.totalKarma -= skill.karmaCost;
                saveData.totalCrystals -= skill.crystalCost;
                saveData.unlockedSkillIDs.Add(skill.skillID);
                if (IsPassive(skill))
                    TrySelectSkill(skill);

                // Eger bu yetenek bir buyu aciyorsa, buyuyu de ekle
                if (skill.upgradeType == UpgradeType.UnlockSpell && skill.grantedSpell != null)
                {
                    if (!saveData.unlockedSpellIDs.Contains(skill.grantedSpell.spellID))
                    {
                        saveData.unlockedSpellIDs.Add(skill.grantedSpell.spellID);
                    }
                }

                SaveGame();
                return true;
            }
            return false;
        }

        public void GrantSkillFree(SkillNodeData skill)
        {
            if (skill == null || IsSkillUnlocked(skill.skillID)) return;
            if (saveData.unlockedSkillIDs == null)
                saveData.unlockedSkillIDs = new List<string>();
            saveData.unlockedSkillIDs.Add(skill.skillID);
            if (IsPassive(skill))
                TrySelectSkill(skill);
            SaveGame();
        }

        public bool IsSkillSelected(string skillID)
        {
            if (string.IsNullOrEmpty(skillID) || saveData == null || saveData.unlockedSkillIDs == null)
                return false;
            if (!saveData.unlockedSkillIDs.Contains(skillID)) return false;
            SkillNodeData skill = SkillPool().Find(s => s != null && s.skillID == skillID);
            if (skill != null && skill.upgradeType == UpgradeType.UnlockSpell)
                return true;
            return saveData.selectedSkillIDs != null && saveData.selectedSkillIDs.Contains(skillID);
        }

        public bool TrySelectSkill(SkillNodeData skill)
        {
            if (!IsPassive(skill) || !IsSkillUnlocked(skill.skillID)) return false;
            if (saveData.selectedSkillIDs == null)
                saveData.selectedSkillIDs = new List<string>();
            if (saveData.selectedSkillIDs.Contains(skill.skillID)) return true;
            if (maxSkillsUnlocked > 0 && CountSelectedPassives() >= maxSkillsUnlocked)
                return false;
            saveData.selectedSkillIDs.Add(skill.skillID);
            SaveGame();
            return true;
        }

        public void DeselectSkill(SkillNodeData skill)
        {
            if (skill == null || saveData.selectedSkillIDs == null) return;
            if (!saveData.selectedSkillIDs.Remove(skill.skillID)) return;
            SaveGame();
        }

        public void RevokeSkill(string skillId)
        {
            if (string.IsNullOrEmpty(skillId) || saveData.unlockedSkillIDs == null) return;
            if (!saveData.unlockedSkillIDs.Remove(skillId)) return;
            if (saveData.selectedSkillIDs != null)
                saveData.selectedSkillIDs.Remove(skillId);

            List<SkillNodeData> pool = (allAvailableSkills != null && allAvailableSkills.Count > 0)
                ? allAvailableSkills
                : new List<SkillNodeData>(Resources.FindObjectsOfTypeAll<SkillNodeData>());
            SkillNodeData skill = pool.Find(s => s != null && s.skillID == skillId);
            if (skill != null)
            {
                saveData.totalKarma += skill.karmaCost;
                saveData.totalCrystals += skill.crystalCost;
                if (skill.upgradeType == UpgradeType.UnlockSpell && skill.grantedSpell != null && saveData.unlockedSpellIDs != null)
                    saveData.unlockedSpellIDs.Remove(skill.grantedSpell.spellID);
            }
            SaveGame();
        }

        // Skill ID -> Spell ID eslesme tablosu (grantedSpell referansi kirildiginda fallback)
        private static readonly Dictionary<string, string> skillToSpellMap = new Dictionary<string, string>()
        {
            { "Skill_Unlock_GoldRush", "Spell_Neutral_Gold" },
            { "Skill_Unlock_Earthquake", "Spell_Neutral_Earthquake" },
            { "Skill_Thunder_1", "Spell_Light_Thunder_1" },
            { "Skill_Thunder_2", "Spell_Light_Thunder_2" },
            { "Skill_Unlock_Shield", "Spell_Light_Shield" },
            { "Skill_Unlock_Blessing", "Spell_Light_Blessing" },
            { "Skill_Unlock_Bloodlust", "Spell_Dark_Bloodlust" },
            { "Skill_Unlock_PlagueRain", "Spell_Dark_PlagueRain" },
            { "Skill_Unlock_Rift", "Spell_Dark_Rift" },
            { "Skill_Unlock_Freeze", "Spell_Dark_Freeze" },
            { "Skill_Unlock_Reinforce_1", "Spell_Light_Reinforce_1" },
            { "Skill_Unlock_Reinforce_2", "Spell_Light_Reinforce_2" },
        };

        public bool IsSpellUnlocked(string spellID)
        {
            if (saveData.unlockedSpellIDs.Contains(spellID))
                return true;

            // Fallback: skill tree'den kontrol et (once grantedSpell referansi, sonra hardcoded map)
            foreach (string skillID in saveData.unlockedSkillIDs)
            {
                // Yol 1: allAvailableSkills uzerinden grantedSpell referansi
                if (allAvailableSkills != null)
                {
                    SkillNodeData skill = allAvailableSkills.Find(s => s != null && s.skillID == skillID);
                    if (skill != null && skill.grantedSpell != null && skill.grantedSpell.spellID == spellID)
                    {
                        saveData.unlockedSpellIDs.Add(spellID);
                        SaveGame();
                        return true;
                    }
                }

                // Yol 2: Hardcoded eslesme tablosu (grantedSpell null geldiginde)
                if (skillToSpellMap.TryGetValue(skillID, out string mappedSpellID) && mappedSpellID == spellID)
                {
                    saveData.unlockedSpellIDs.Add(spellID);
                    SaveGame();
                    return true;
                }
            }
            return false;
        }

        public void EquipSpell(string spellID)
        {
            if (IsSpellUnlocked(spellID) && !saveData.equippedSpellIDs.Contains(spellID))
            {
                if (saveData.equippedSpellIDs.Count < 3) // Maksimum 3 buyu siniri
                {
                    saveData.equippedSpellIDs.Add(spellID);
                    SyncActiveToSideList();
                    SaveGame();
                }
            }
        }

        public void UnequipSpell(string spellID)
        {
            if (saveData.equippedSpellIDs.Contains(spellID))
            {
                saveData.equippedSpellIDs.Remove(spellID);
                SyncActiveToSideList();
                SaveGame();
            }
        }

        public List<string> GetEquippedSpellIDs() => saveData.equippedSpellIDs;

        // --- UNIT PROGRESSION / LOADOUT ---

        public bool IsUnitEquipped(string unitName) => saveData.equippedUnitNames.Contains(unitName);

        public void EquipUnit(string unitName)
        {
            if (!saveData.equippedUnitNames.Contains(unitName))
            {
                if (saveData.equippedUnitNames.Count < 5) // Maksimum 5 unit siniri
                {
                    saveData.equippedUnitNames.Add(unitName);
                    SyncActiveToSideList();
                    SaveGame();
                }
            }
        }

        public void UnequipUnit(string unitName)
        {
            if (saveData.equippedUnitNames.Contains(unitName))
            {
                saveData.equippedUnitNames.Remove(unitName);
                SyncActiveToSideList();
                SaveGame();
            }
        }

        public List<string> GetEquippedUnitNames() => saveData.equippedUnitNames;

        public void SanitizeEquippedUnitsForSide(Side side)
        {
            // Menude taraf degistiginde farkli tarafin unitelerini temizle
            // Tamamen sifirlamak en kolayidir, oyuncu bastan secsin.
            saveData.equippedUnitNames.Clear();
            SaveGame();
        }

        // --- HERO PROGRESSION ---

        public IReadOnlyList<HeroData> GetAllHeroes() => allAvailableHeroes;

        public HeroData GetHeroByID(string heroID)
        {
            return allAvailableHeroes.Find(h => h != null && h.heroID == heroID);
        }

        public bool IsHeroUnlocked(string heroID) => saveData.unlockedHeroIDs.Contains(heroID);

        public void GrantUnlockedHero(string heroID)
        {
            if (string.IsNullOrEmpty(heroID) || IsHeroUnlocked(heroID)) return;
            if (saveData.unlockedHeroIDs == null) saveData.unlockedHeroIDs = new List<string>();
            if (saveData.heroProgressList == null) saveData.heroProgressList = new List<HeroProgressEntry>();
            saveData.unlockedHeroIDs.Add(heroID);
            saveData.heroProgressList.Add(new HeroProgressEntry { heroID = heroID, level = 1 });
            SaveGame();
            OnHeroProgressChanged?.Invoke();
        }

        public void GrantUnlockedSpell(string spellID)
        {
            if (string.IsNullOrEmpty(spellID)) return;
            if (saveData.unlockedSpellIDs == null) saveData.unlockedSpellIDs = new List<string>();
            if (saveData.unlockedSpellIDs.Contains(spellID)) return;
            saveData.unlockedSpellIDs.Add(spellID);
            SaveGame();
        }

        public void RevokeUnlockedSpell(string spellID)
        {
            if (string.IsNullOrEmpty(spellID)) return;
            bool changed = false;
            if (saveData.unlockedSpellIDs != null && saveData.unlockedSpellIDs.Remove(spellID)) changed = true;
            if (saveData.equippedSpellIDs != null && saveData.equippedSpellIDs.Remove(spellID)) changed = true;
            if (saveData.lightEquippedSpellIDs != null && saveData.lightEquippedSpellIDs.Remove(spellID)) changed = true;
            if (saveData.darkEquippedSpellIDs != null && saveData.darkEquippedSpellIDs.Remove(spellID)) changed = true;
            if (changed) SaveGame();
        }

        public int GetHeroLevel(string heroID)
        {
            if (!IsHeroUnlocked(heroID)) return 0;
            HeroProgressEntry entry = saveData.heroProgressList.Find(p => p.heroID == heroID);
            return entry != null ? entry.level : 1;
        }

        public bool TryUnlockHero(HeroData hero)
        {
            if (hero == null || IsHeroUnlocked(hero.heroID)) return false;
            if (saveData.totalKarma < hero.unlockKarmaCost || saveData.totalCrystals < hero.unlockCrystalCost) return false;

            saveData.totalKarma -= hero.unlockKarmaCost;
            saveData.totalCrystals -= hero.unlockCrystalCost;
            saveData.unlockedHeroIDs.Add(hero.heroID);
            saveData.heroProgressList.Add(new HeroProgressEntry { heroID = hero.heroID, level = 1 });
            SaveGame();
            OnHeroProgressChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeHero(HeroData hero)
        {
            if (hero == null || !IsHeroUnlocked(hero.heroID)) return false;

            int currentLevel = GetHeroLevel(hero.heroID);
            if (currentLevel >= hero.maxUpgradeLevel) return false;
            int karmaCost = hero.KarmaCostForNextLevel(currentLevel);
            int crystalCost = hero.CrystalCostForNextLevel(currentLevel);
            if (saveData.totalKarma < karmaCost || saveData.totalCrystals < crystalCost) return false;

            saveData.totalKarma -= karmaCost;
            saveData.totalCrystals -= crystalCost;
            HeroProgressEntry entry = saveData.heroProgressList.Find(p => p.heroID == hero.heroID);
            if (entry == null)
            {
                entry = new HeroProgressEntry { heroID = hero.heroID, level = 1 };
                saveData.heroProgressList.Add(entry);
            }
            entry.level++;
            SaveGame();
            OnHeroProgressChanged?.Invoke();
            return true;
        }

        public float GetHeroStatMultiplier(string heroID)
        {
            HeroData hero = GetHeroByID(heroID);
            if (hero == null) return 1f;

            int level = GetHeroLevel(heroID);
            if (level <= 1) return 1f;

            float healthMult = 1f + (level - 1) * hero.healthBonusPerLevel;
            float damageMult = 1f + (level - 1) * hero.damageBonusPerLevel;
            return (healthMult + damageMult) * 0.5f;
        }

        public float GetHeroHealthMultiplier(string heroID)
        {
            HeroData hero = GetHeroByID(heroID);
            if (hero == null) return 1f;
            int level = GetHeroLevel(heroID);
            return 1f + Mathf.Max(0, level - 1) * hero.healthBonusPerLevel;
        }

        public float GetHeroDamageMultiplier(string heroID)
        {
            HeroData hero = GetHeroByID(heroID);
            if (hero == null) return 1f;
            int level = GetHeroLevel(heroID);
            return 1f + Mathf.Max(0, level - 1) * hero.damageBonusPerLevel;
        }

        public float GetHeroAbilityCooldown(HeroData hero)
        {
            if (hero == null) return 0f;
            return hero.AbilityCooldownAtLevel(GetHeroLevel(hero.heroID));
        }

        public float GetHeroAbilityPower(HeroData hero)
        {
            if (hero == null) return 1f;
            return hero.AbilityPowerAtLevel(GetHeroLevel(hero.heroID));
        }

        public void GetHeroCombatStats(HeroData hero, out float health, out float damage, out float speed, out float range, out float attackRate)
        {
            health = damage = speed = range = attackRate = 0f;
            if (hero == null || hero.unitData == null) return;

            float healthMult = GetHeroHealthMultiplier(hero.heroID);
            float damageMult = GetHeroDamageMultiplier(hero.heroID);

            health = hero.unitData.maxHealth * healthMult;
            damage = hero.unitData.attackDamage * damageMult;
            speed = hero.unitData.moveSpeed;
            range = hero.unitData.attackRange;
            attackRate = hero.unitData.attackRate;
        }

        public IReadOnlyList<HeroData> GetAllHeroesSorted()
        {
            var sorted = new List<HeroData>(allAvailableHeroes);
            sorted.RemoveAll(h => h == null);
            sorted.Sort((a, b) =>
            {
                int side = a.side.CompareTo(b.side);
                return side != 0 ? side : string.Compare(a.displayName, b.displayName, System.StringComparison.Ordinal);
            });
            return sorted;
        }

        public void EquipHero(string heroID)
        {
            if (!IsHeroUnlocked(heroID)) return;
            if (saveData.equippedHeroIDs.Contains(heroID)) return;
            if (saveData.equippedHeroIDs.Count >= 2) return;

            saveData.equippedHeroIDs.Add(heroID);
            SyncActiveToSideList();
            SaveGame();
            OnHeroProgressChanged?.Invoke();
        }

        public void UnequipHero(string heroID)
        {
            if (saveData.equippedHeroIDs.Remove(heroID))
            {
                SyncActiveToSideList();
                SaveGame();
                OnHeroProgressChanged?.Invoke();
            }
        }

        public void RevokeUnlockedHero(string heroID)
        {
            if (string.IsNullOrEmpty(heroID) || saveData.unlockedHeroIDs == null) return;
            if (!saveData.unlockedHeroIDs.Remove(heroID)) return;
            if (saveData.heroProgressList != null)
                saveData.heroProgressList.RemoveAll(entry => entry != null && entry.heroID == heroID);
            if (saveData.equippedHeroIDs != null) saveData.equippedHeroIDs.Remove(heroID);
            if (saveData.lightEquippedHeroIDs != null) saveData.lightEquippedHeroIDs.Remove(heroID);
            if (saveData.darkEquippedHeroIDs != null) saveData.darkEquippedHeroIDs.Remove(heroID);
            SaveGame();
            OnHeroProgressChanged?.Invoke();
        }

        public List<string> GetEquippedHeroIDs() => saveData.equippedHeroIDs;

        public void SanitizeEquippedHeroesForSide(Side side)
        {
            saveData.equippedHeroIDs.RemoveAll(id =>
            {
                HeroData hero = GetHeroByID(id);
                return hero == null || hero.side != side;
            });
            SaveGame();
        }

        public bool IsSkillUnlocked(string skillID)
        {
            return saveData.unlockedSkillIDs.Contains(skillID);
        }

        bool SkillBonusApplies(SkillNodeData skill)
        {
            if (skill == null) return false;
            if (skill.upgradeType == UpgradeType.UnlockSpell)
                return IsSkillUnlocked(skill.skillID);
            return IsSkillSelected(skill.skillID);
        }

        public bool OwnsActiveDarkSkill()
        {
            List<SkillNodeData> pool = (allAvailableSkills != null && allAvailableSkills.Count > 0)
                ? allAvailableSkills
                : new List<SkillNodeData>(Resources.FindObjectsOfTypeAll<SkillNodeData>());
            for (int i = 0; i < pool.Count; i++)
            {
                SkillNodeData skill = pool[i];
                if (skill == null || skill.side != Side.Dark) continue;
                if (skill.upgradeType != UpgradeType.UnlockSpell) continue;
                if (IsSkillUnlocked(skill.skillID)) return true;
            }
            return false;
        }

        public int GetHighestUnlockedLevel(int difficulty = 1)
        {
            if (difficulty < 1 || difficulty > 3) difficulty = 1;
            return saveData.highestUnlockedLevelIndexPerDifficulty[difficulty];
        }

        public void UpdateHighestLevel(int index, int difficulty = 1)
        {
            if (difficulty < 1 || difficulty > 3) difficulty = 1;
            
            if (index > saveData.highestUnlockedLevelIndexPerDifficulty[difficulty])
            {
                saveData.highestUnlockedLevelIndexPerDifficulty[difficulty] = index;
                SaveGame();
            }
        }

        public void SaveLevelProgress(string levelID, int stars, int difficulty = 1)
        {
            LevelProgress progress = saveData.levelProgressList.Find(p => p.levelID == levelID && p.difficultyLevel == difficulty);
            if (progress == null)
            {
                progress = new LevelProgress { levelID = levelID, difficultyLevel = difficulty };
                saveData.levelProgressList.Add(progress);
            }

            // Sadece daha yuksek bir yildiz almissak guncelle
            if (stars > progress.stars)
            {
                progress.stars = stars;
            }
            progress.isCompleted = true;
            SaveGame();
        }

        public int GetLevelStars(string levelID, int difficulty = 1)
        {
            LevelProgress progress = saveData.levelProgressList.Find(p => p.levelID == levelID && p.difficultyLevel == difficulty);
            return progress != null ? progress.stars : 0;
        }

        public bool IsLevelCompleted(string levelID, int difficulty = 1)
        {
            LevelProgress progress = saveData.levelProgressList.Find(p => p.levelID == levelID && p.difficultyLevel == difficulty);
            return progress != null && progress.isCompleted;
        }

        public bool HasClearedLevel(string levelID)
        {
            if (saveData.levelProgressList == null || string.IsNullOrEmpty(levelID)) return false;
            return saveData.levelProgressList.Exists(p => p != null && p.levelID == levelID && p.isCompleted);
        }

        public bool IsTutorialStepDone(string stepId)
        {
            if (sessionTutorialSteps.Contains(stepId)) return true;
            return saveData.completedTutorialSteps != null && saveData.completedTutorialSteps.Contains(stepId);
        }

        public void CompleteTutorialStep(string stepId)
        {
            if (string.IsNullOrEmpty(stepId) || IsTutorialStepDone(stepId)) return;
            if (saveData.completedTutorialSteps == null)
                saveData.completedTutorialSteps = new List<string>();
            saveData.completedTutorialSteps.Add(stepId);
            SaveGame();
        }

        bool IsOpenTutorialStep(string stepId)
        {
            bool afterCheckpoint = false;
            for (int i = 0; i < TutorialDirector.Required.Length; i++)
            {
                string id = TutorialDirector.Required[i];
                if (id == "daily_go") afterCheckpoint = true;
                if (id == "tutorial_rest") return false;
                if (afterCheckpoint && id == stepId) return true;
            }
            return false;
        }

        void PersistTutorialFinish()
        {
            if (saveData.completedTutorialSteps == null)
                saveData.completedTutorialSteps = new List<string>();
            for (int i = 0; i < TutorialDirector.Required.Length; i++)
            {
                string id = TutorialDirector.Required[i];
                if (!saveData.completedTutorialSteps.Contains(id))
                    saveData.completedTutorialSteps.Add(id);
                if (id == "tutorial_rest") break;
            }
            sessionTutorialSteps.Clear();
            SaveGame();
        }

        void TrimOpenTutorial()
        {
        }

        public void CommitTutorialCheckpoint()
        {
        }

        public void ResetTutorialProgress()
        {
            sessionTutorialSteps.Clear();
            saveData.completedTutorialSteps = new List<string>();
            string flag = TutorialResetFlagPath();
            if (File.Exists(flag)) File.Delete(flag);
            SaveGame();
            if (TutorialDirector.Instance != null)
                TutorialDirector.Instance.OnProgressReset();
        }

        public static string TutorialResetFlagPath()
        {
            return Path.Combine(Application.persistentDataPath, "tutorial_reset.flag");
        }

        public void UnlockNextGlobalDifficulty()
        {
            if (saveData.highestUnlockedGlobalDifficulty < 3)
            {
                saveData.highestUnlockedGlobalDifficulty++;
                SaveGame();
            }
        }

        public int GetHighestUnlockedGlobalDifficulty() => saveData.highestUnlockedGlobalDifficulty;

        public int GetTotalKarma() => saveData.totalKarma;

        public float GetMultiplierForType(UpgradeType type, Side side)
        {
            float totalMultiplier = 1f;
            if (saveData.unlockedSkillIDs == null) return totalMultiplier;

            foreach (var skillID in saveData.unlockedSkillIDs)
            {
                SkillNodeData skill = allAvailableSkills.Find(s => s.skillID == skillID);
                if (skill == null || skill.upgradeType != type || !SkillBonusApplies(skill)) continue;
                if (skill.skillID == "Skill_Neutral_AncientWisdom") continue;
                // Kahraman ve okcu dugumleri genel carpana girmez.
                if (skill.skillID.StartsWith("Skill_Hero_") || skill.skillID.StartsWith("Skill_Archer_")) continue;
                if (skill.side == Side.Neutral || skill.side == side)
                    totalMultiplier *= skill.multiplier;
            }

            return totalMultiplier; 
        }

        public float GetSkillGroupMultiplier(string idPrefix, UpgradeType type, Side side)
        {
            float totalMultiplier = 1f;
            if (saveData.unlockedSkillIDs == null || string.IsNullOrEmpty(idPrefix)) return totalMultiplier;

            foreach (var skillID in saveData.unlockedSkillIDs)
            {
                if (skillID == null || !skillID.StartsWith(idPrefix)) continue;
                SkillNodeData skill = allAvailableSkills.Find(s => s.skillID == skillID);
                if (skill == null || skill.upgradeType != type || !SkillBonusApplies(skill)) continue;
                if (skill.side == Side.Neutral || skill.side == side)
                    totalMultiplier *= skill.multiplier;
            }

            return totalMultiplier;
        }

        public bool TryGrantCrystalVault(string levelID, int difficulty, int crystals)
        {
            EnsureSaveCollections();
            if (string.IsNullOrEmpty(levelID) || crystals <= 0) return false;
            string key = levelID + "|" + difficulty;
            if (saveData.crystalVaultClaimedLevels.Contains(key)) return false;
            saveData.crystalVaultClaimedLevels.Add(key);
            saveData.totalCrystals += crystals;
            SaveGame();
            return true;
        }

        public float GetTotalAdditiveBonus(UpgradeType type, Side side)
        {
            float totalBonus = 0f;

            foreach (var skillID in saveData.unlockedSkillIDs)
            {
                SkillNodeData skill = allAvailableSkills.Find(s => s.skillID == skillID);
                if (skill != null && skill.upgradeType == type && SkillBonusApplies(skill))
                {
                    if (skill.side == Side.Neutral || skill.side == side)
                    {
                        totalBonus += skill.multiplier;
                    }
                }
            }

            return totalBonus;
        }

        // --- Secure Storage (AES-256-CBC + HMAC-SHA256 + Device-bound Key) ---
        private static readonly string LegacyXorKey = "TowerDefenceSecretKey123";
        private static readonly byte[] SaltBytes = Encoding.UTF8.GetBytes("TowerDefence_AntiTamper_Salt_2026_SecureKey");
        private const string AES_HEADER_V2 = "ENC_V2::";
        private const string AES_HEADER_V3 = "ENC_V3::";
        private const string InstallKeyFileName = "meta_install.key";

        private static void DeriveDeviceKeys(out byte[] aesKey, out byte[] hmacKey)
        {
            string deviceId = SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrEmpty(deviceId) || deviceId == SystemInfo.unsupportedIdentifier)
                deviceId = "Fallback_TowerDefence_Device_Identifier_Secure_Seed";

            using (var deriveBytes = new Rfc2898DeriveBytes(deviceId, SaltBytes, 1000, HashAlgorithmName.SHA256))
            {
                aesKey = deriveBytes.GetBytes(32);
                hmacKey = deriveBytes.GetBytes(32);
            }
        }

        private void EnsureSaveCollections()
        {
            if (saveData == null) saveData = new SaveData();
            if (saveData.unlockedSkillIDs == null) saveData.unlockedSkillIDs = new List<string>();
            if (saveData.selectedSkillIDs == null) saveData.selectedSkillIDs = new List<string>();
            if (saveData.unlockedSpellIDs == null) saveData.unlockedSpellIDs = new List<string>();
            if (saveData.equippedSpellIDs == null) saveData.equippedSpellIDs = new List<string>();
            if (saveData.unlockedHeroIDs == null) saveData.unlockedHeroIDs = new List<string>();
            if (saveData.equippedHeroIDs == null) saveData.equippedHeroIDs = new List<string>();
            if (saveData.equippedUnitNames == null) saveData.equippedUnitNames = new List<string>();
            if (saveData.lightEquippedHeroIDs == null) saveData.lightEquippedHeroIDs = new List<string>();
            if (saveData.darkEquippedHeroIDs == null) saveData.darkEquippedHeroIDs = new List<string>();
            if (saveData.lightEquippedUnitNames == null) saveData.lightEquippedUnitNames = new List<string>();
            if (saveData.darkEquippedUnitNames == null) saveData.darkEquippedUnitNames = new List<string>();
            if (saveData.lightEquippedSpellIDs == null) saveData.lightEquippedSpellIDs = new List<string>();
            if (saveData.darkEquippedSpellIDs == null) saveData.darkEquippedSpellIDs = new List<string>();
            if (saveData.heroProgressList == null) saveData.heroProgressList = new List<HeroProgressEntry>();
            if (saveData.highestUnlockedLevelIndexPerDifficulty == null)
                saveData.highestUnlockedLevelIndexPerDifficulty = new List<int> { 0, 0, 0, 0 };
            if (saveData.levelProgressList == null) saveData.levelProgressList = new List<LevelProgress>();
            if (saveData.crystalVaultClaimedLevels == null) saveData.crystalVaultClaimedLevels = new List<string>();
            if (saveData.purchasedNonConsumableIDs == null) saveData.purchasedNonConsumableIDs = new List<string>();
            if (saveData.appliedIapTransactionIds == null) saveData.appliedIapTransactionIds = new List<string>();
        }

        private static readonly byte[] KeyMask = Encoding.UTF8.GetBytes("TowerDefenceInstallKeyMask_v1");

        private static byte[] ReadInstallSecret()
        {
            string keyPath = Path.Combine(Application.persistentDataPath, InstallKeyFileName);
            if (File.Exists(keyPath))
            {
                byte[] stored = File.ReadAllBytes(keyPath);
                if (stored != null && stored.Length >= 34 && stored[0] == 0x4F && stored[1] == 0x42)
                {
                    byte[] decoded = new byte[32];
                    for (int i = 0; i < 32; i++)
                        decoded[i] = (byte)(stored[2 + i] ^ KeyMask[i % KeyMask.Length]);
                    return decoded;
                }

                if (stored != null && stored.Length >= 32)
                {
                    byte[] raw = new byte[32];
                    System.Buffer.BlockCopy(stored, 0, raw, 0, 32);
                    WriteInstallSecret(keyPath, raw);
                    return raw;
                }
            }

            byte[] secret = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(secret);
            WriteInstallSecret(keyPath, secret);
            return secret;
        }

        private static void WriteInstallSecret(string keyPath, byte[] secret)
        {
            byte[] stored = new byte[34];
            stored[0] = 0x4F;
            stored[1] = 0x42;
            for (int i = 0; i < 32; i++)
                stored[2 + i] = (byte)(secret[i] ^ KeyMask[i % KeyMask.Length]);
            File.WriteAllBytes(keyPath, stored);
        }

        private static void DeriveInstallKeys(out byte[] aesKey, out byte[] hmacKey)
        {
            byte[] secret = ReadInstallSecret();

            string secretText = Convert.ToBase64String(secret);
            using (var deriveBytes = new Rfc2898DeriveBytes(secretText, SaltBytes, 1000, HashAlgorithmName.SHA256))
            {
                aesKey = deriveBytes.GetBytes(32);
                hmacKey = deriveBytes.GetBytes(32);
            }
        }

        private static string EncryptSecure(string plainText)
        {
            DeriveInstallKeys(out byte[] aesKey, out byte[] hmacKey);

            byte[] cipherBytes;
            byte[] iv;
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = aesKey;
                aes.GenerateIV();
                iv = aes.IV;

                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                        cs.Write(plainBytes, 0, plainBytes.Length);
                        cs.FlushFinalBlock();
                    }
                    cipherBytes = ms.ToArray();
                }
            }

            // Payload: [IV (16 bytes)] + [Ciphertext]
            byte[] payload = new byte[iv.Length + cipherBytes.Length];
            Buffer.BlockCopy(iv, 0, payload, 0, iv.Length);
            Buffer.BlockCopy(cipherBytes, 0, payload, iv.Length, cipherBytes.Length);

            // Compute HMAC-SHA256 over Payload
            byte[] hmac;
            using (var hmacSha256 = new HMACSHA256(hmacKey))
            {
                hmac = hmacSha256.ComputeHash(payload);
            }

            // Final Package: ENC_V3 header + Base64(HMAC[32 bytes] + Payload)
            byte[] finalBytes = new byte[hmac.Length + payload.Length];
            Buffer.BlockCopy(hmac, 0, finalBytes, 0, hmac.Length);
            Buffer.BlockCopy(payload, 0, finalBytes, hmac.Length, payload.Length);

            return AES_HEADER_V3 + Convert.ToBase64String(finalBytes);
        }

        private static bool TryDecryptSecure(string cipherString, out string plainText)
        {
            plainText = null;
            if (string.IsNullOrEmpty(cipherString))
                return false;

            string header;
            byte[] aesKey;
            byte[] hmacKey;
            if (cipherString.StartsWith(AES_HEADER_V3))
            {
                header = AES_HEADER_V3;
                DeriveInstallKeys(out aesKey, out hmacKey);
            }
            else if (cipherString.StartsWith(AES_HEADER_V2))
            {
                header = AES_HEADER_V2;
                DeriveDeviceKeys(out aesKey, out hmacKey);
            }
            else
            {
                return false;
            }

            try
            {
                string b64 = cipherString.Substring(header.Length);
                byte[] finalBytes = Convert.FromBase64String(b64);

                if (finalBytes.Length < 32 + 16) return false;

                byte[] receivedHmac = new byte[32];
                int payloadLength = finalBytes.Length - 32;
                byte[] payload = new byte[payloadLength];

                Buffer.BlockCopy(finalBytes, 0, receivedHmac, 0, 32);
                Buffer.BlockCopy(finalBytes, 32, payload, 0, payloadLength);

                // Verify HMAC (Tamper check)
                using (var hmacSha256 = new HMACSHA256(hmacKey))
                {
                    byte[] computedHmac = hmacSha256.ComputeHash(payload);
                    bool match = true;
                    for (int i = 0; i < 32; i++)
                    {
                        if (receivedHmac[i] != computedHmac[i]) match = false;
                    }
                    if (!match)
                    {
                        Debug.LogError("[SaveSecurity] Save file tamper or invalid device signature detected!");
                        return false;
                    }
                }

                // Extract IV and Ciphertext
                byte[] iv = new byte[16];
                int cipherLength = payloadLength - 16;
                byte[] cipherBytes = new byte[cipherLength];

                Buffer.BlockCopy(payload, 0, iv, 0, 16);
                Buffer.BlockCopy(payload, 16, cipherBytes, 0, cipherLength);

                using (Aes aes = Aes.Create())
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = aesKey;
                    aes.IV = iv;

                    using (var ms = new MemoryStream())
                    {
                        using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
                        {
                            cs.Write(cipherBytes, 0, cipherBytes.Length);
                            cs.FlushFinalBlock();
                        }
                        plainText = Encoding.UTF8.GetString(ms.ToArray());
                        return true;
                    }
                }
            }
            catch (System.Exception ex)
            {
                return false;
            }
        }

        private static string DecryptLegacyXor(string text)
        {
            var result = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                result.Append((char)(text[i] ^ LegacyXorKey[i % LegacyXorKey.Length]));
            }
            return result.ToString();
        }

        private void SaveGame()
        {
            try
            {
                string json = JsonUtility.ToJson(saveData);
                string encrypted = EncryptSecure(json);
                string tempPath = savePath + ".tmp";
                string backupPath = savePath + ".bak";
                File.WriteAllText(tempPath, encrypted, Encoding.UTF8);
                if (File.Exists(savePath))
                    File.Replace(tempPath, savePath, backupPath);
                else
                    File.Move(tempPath, savePath);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Error saving game: {ex.Message}");
            }
        }

        public void GrantDailyReward(int karma, int crystals, long claimTimeTicks, int nextDayIndex, long startTicks)
        {
            if (karma > 0) saveData.totalKarma += karma;
            if (crystals > 0) saveData.totalCrystals += crystals;
            saveData.lastDailyRewardTime = claimTimeTicks;
            saveData.dailyRewardDayIndex = nextDayIndex;
            if (saveData.dailyRewardStartTicks == 0 && startTicks != 0)
                saveData.dailyRewardStartTicks = startTicks;
            SaveGame();
        }

        private bool TryLoadBackup()
        {
            string backupPath = savePath + ".bak";
            if (!File.Exists(backupPath)) return false;
            try
            {
                string fileContent = File.ReadAllText(backupPath, Encoding.UTF8);
                if (!(fileContent.StartsWith(AES_HEADER_V3) || fileContent.StartsWith(AES_HEADER_V2)))
                    return false;
                if (!TryDecryptSecure(fileContent, out string plainText))
                    return false;
                SaveData restored = JsonUtility.FromJson<SaveData>(plainText);
                if (restored == null) return false;
                saveData = restored;
                SaveGame();
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[SaveSecurity] Backup restore failed: {ex.Message}");
                return false;
            }
        }

        private void LoadGame()        {
            if (File.Exists(savePath))
            {
                try
                {
                    string fileContent = File.ReadAllText(savePath, Encoding.UTF8);
                    bool loadSuccess = false;

                    // 1. Yeni Guvenli AES-256 + HMAC formatini dene
                    if (fileContent.StartsWith(AES_HEADER_V3) || fileContent.StartsWith(AES_HEADER_V2))
                    {
                        if (TryDecryptSecure(fileContent, out string plainText))
                        {
                            saveData = JsonUtility.FromJson<SaveData>(plainText);
#if UNITY_EDITOR
#endif
                            loadSuccess = true;
                            if (fileContent.StartsWith(AES_HEADER_V2))
                                SaveGame();
                        }
                        else
                        {
                            Debug.LogError("[SaveSecurity] Failed to decrypt secure save data. Corrupted or tampered.");
                        }
                    }
#if UNITY_EDITOR
                    // Editorde eski duz JSON ve XOR kayitlar bir kez sifreli formata tasinir.
                    else if (fileContent.TrimStart().StartsWith("{"))
                    {
                        saveData = JsonUtility.FromJson<SaveData>(fileContent);
                        loadSuccess = true;
                        SaveGame();
                    }
                    else
                    {
                        try
                        {
                            string decrypted = DecryptLegacyXor(fileContent);
                            if (decrypted.TrimStart().StartsWith("{"))
                            {
                                saveData = JsonUtility.FromJson<SaveData>(decrypted);
                                loadSuccess = true;
                                SaveGame();
                            }
                        }
                        catch
                        {
                            loadSuccess = false;
                        }
                    }
#else
                    else
                    {
                        Debug.LogError("[SaveSecurity] Unsigned save rejected.");
                    }
#endif

                    if (!loadSuccess && !TryLoadBackup())
                    {
                        Debug.LogError("Error loading save game: Could not parse save data. Resetting progress.");
                        saveData = new SaveData();
                        saveData.totalKarma = 200;
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"Error loading save game: {ex.Message}. Resetting progress.");
                    if (!TryLoadBackup())
                    {
                        saveData = new SaveData();
                        saveData.totalKarma = 200;
                    }
                }
            }
            else if (!TryLoadBackup())
            {
                saveData = new SaveData();
                saveData.totalKarma = 200; // Baslangic Karma puani
            }

            EnsureSaveCollections();

            // Migration: Yeni array sistemi icin eksik eleman varsa doldur
            while (saveData.highestUnlockedLevelIndexPerDifficulty.Count <= 3)
            {
                saveData.highestUnlockedLevelIndexPerDifficulty.Add(0);
            }

            // Migration: Eski sistemdeki progress degerini Zorluk 1'e aktar
            if (saveData.highestUnlockedLevelIndex > saveData.highestUnlockedLevelIndexPerDifficulty[1])
            {
                saveData.highestUnlockedLevelIndexPerDifficulty[1] = saveData.highestUnlockedLevelIndex;
            }
            
            // Migration: Tum mevcut level progress'lerde difficulty yoksa 1 yap
            foreach (var progress in saveData.levelProgressList)
            {
                if (progress.difficultyLevel == 0) progress.difficultyLevel = 1;
            }

            // Migration: Eski gunluk odul kullananlar icin dailyRewardDayIndex baslat
            if (saveData.lastDailyRewardTime != 0 && saveData.dailyRewardDayIndex == 0)
            {
                saveData.dailyRewardDayIndex = 1;
            }

            if (saveData.dailyRewardDayIndex > 0 && saveData.dailyRewardStartTicks == 0 && saveData.lastDailyRewardTime != 0)
            {
                System.DateTime lastClaim = new System.DateTime(saveData.lastDailyRewardTime);
                int claimedDays = Mathf.Clamp(saveData.dailyRewardDayIndex, 1, 30);
                saveData.dailyRewardStartTicks = lastClaim.Date.AddDays(-(claimedDays - 1)).Ticks;
            }

            // Migration: Buyu listesini skill tree ile senkronize et
            // Sadece unlock edilmis skill'lerin grant ettigi buyuler kalsin
            // allAvailableSkills bossa mevcut listeyi sifirlama
            List<SkillNodeData> skillsPool = (allAvailableSkills != null && allAvailableSkills.Count > 0)
                ? allAvailableSkills
                : new List<SkillNodeData>(Resources.FindObjectsOfTypeAll<SkillNodeData>());

            if (skillsPool.Count > 0)
            {
                List<string> validSpells = new List<string>();
                foreach (string skillID in saveData.unlockedSkillIDs)
                {
                    SkillNodeData skill = skillsPool.Find(s => s != null && s.skillID == skillID);
                    if (skill != null && skill.grantedSpell != null && !validSpells.Contains(skill.grantedSpell.spellID))
                        validSpells.Add(skill.grantedSpell.spellID);
                }

                if (validSpells.Count > 0 || saveData.unlockedSkillIDs.Count == 0)
                {
                    saveData.unlockedSpellIDs = validSpells;
                }
            }

            sessionTutorialSteps.Clear();
            ApplyTutorialResetFlag();
            MigrateTutorialProgress();
            MigrateSectionTutorial();
            ReopenFalseMenuLessons();
            ReopenUnfinishedFirstClear();
            RestartUnfinishedBattleLessons();
            DiscardUncheckpointedTutorial();
            TrimOpenTutorial();
            EnsureStarterHeroUnlocked();
            EnsureTutorialDirector();
            maxSkillsUnlocked = 10 + Mathf.Max(0, saveData.bonusSkillSlots);
            MigratePassiveSelection(skillsPool);
        }

        void MigratePassiveSelection(List<SkillNodeData> skillsPool)
        {
            if (saveData.passiveSelectionMigrated) return;
            if (saveData.selectedSkillIDs == null)
                saveData.selectedSkillIDs = new List<string>();
            if ((skillsPool == null || skillsPool.Count == 0) && saveData.unlockedSkillIDs.Count > 0)
                return;

            saveData.selectedSkillIDs.Clear();
            if (skillsPool != null)
            {
                foreach (string skillID in saveData.unlockedSkillIDs)
                {
                    SkillNodeData skill = skillsPool.Find(s => s != null && s.skillID == skillID);
                    if (!IsPassive(skill)) continue;
                    if (maxSkillsUnlocked > 0 && CountSelectedPassives() >= maxSkillsUnlocked) break;
                    saveData.selectedSkillIDs.Add(skill.skillID);
                }
            }
            saveData.passiveSelectionMigrated = true;
            SaveGame();
        }

        private void ApplyTutorialResetFlag()
        {
            string flag = TutorialResetFlagPath();
            if (!File.Exists(flag)) return;
            saveData.completedTutorialSteps = new List<string>();
            try { File.Delete(flag); } catch { }
            SaveGame();
        }

        private void MigrateTutorialProgress()
        {
            if (saveData.completedTutorialSteps != null) return;

            saveData.completedTutorialSteps = new List<string>();
            if (!HasExistingCampaignProgress()) return;

            foreach (string stepId in TutorialDirector.AllSavedIds)
                saveData.completedTutorialSteps.Add(stepId);
            SaveGame();
        }

        public bool RestartUnfinishedBattleLessons()
        {
            if (saveData.completedTutorialSteps == null) return false;
            if (IsTutorialStepDone("victory_match") || IsTutorialStepDone("tutorial_rest")) return false;
            if (saveData.levelProgressList != null
                && saveData.levelProgressList.Exists(p => p != null && p.isCompleted))
                return false;

            bool changed = false;
            for (int i = 0; i < TutorialDirector.MatchBeforeVictory.Length; i++)
            {
                if (!saveData.completedTutorialSteps.Remove(TutorialDirector.MatchBeforeVictory[i])) continue;
                changed = true;
            }
            if (changed) SaveGame();
            return changed;
        }

        void ReopenFalseMenuLessons()
        {
            if (saveData.completedTutorialSteps == null) return;
            if (!saveData.completedTutorialSteps.Contains("map_next")) return;
            if (IsLevelCompleted("Level10", 1)) return;

            bool changed = false;
            changed |= saveData.completedTutorialSteps.Remove("map_next");
            if (!HasClearedLevel("Level50"))
                changed |= saveData.completedTutorialSteps.Remove("war_end");
            if (!IsLevelCompleted("Level50", 1))
                changed |= saveData.completedTutorialSteps.Remove("normal_end");
            if (!IsLevelCompleted("Level50", 2))
                changed |= saveData.completedTutorialSteps.Remove("hard_end");

            string[] menuLessons =
            {
                "skill_info", "skill_buy", "skill_info_top", "skill_buy_top",
                "heroes_tell", "compendium_tell", "daily_tell", "fortune_tell", "shop_tell"
            };
            for (int i = 0; i < menuLessons.Length; i++)
                changed |= saveData.completedTutorialSteps.Remove(menuLessons[i]);

            if (changed) SaveGame();
        }

        void ReopenUnfinishedFirstClear()
        {
            if (saveData.completedTutorialSteps == null) return;
            if (HasClearedLevel("Level1")) return;
            bool markedDone = saveData.completedTutorialSteps.Contains("victory_match")
                || saveData.completedTutorialSteps.Contains("tutorial_rest");
            if (!markedDone) return;

            saveData.completedTutorialSteps.Remove("victory_match");
            saveData.completedTutorialSteps.Remove("tutorial_rest");
            SaveGame();
        }

        private void MigrateSectionTutorial()
        {
            if (saveData.completedTutorialSteps == null) return;
            bool finished = saveData.completedTutorialSteps.Contains("tutorial_rest")
                || saveData.completedTutorialSteps.Contains("victory_2");
            bool changed = false;
            if (finished)
            {
                string[] done =
                {
                    "level_map", "side_pick", "hero_info", "unit_info", "spell_info", "start_dark",
                    "currency_gold", "the_road", "lives", "wave_time", "place_tower", "tower_menu",
                    "incoming", "speed_info", "unit_drop", "skip_wave", "hero_move", "hero_skill",
                    "wave_info", "hero_unit_info", "boss_intro", "boss_spell", "victory_match",
                    "tutorial_rest", "match_lesson"
                };
                for (int i = 0; i < done.Length; i++)
                {
                    if (saveData.completedTutorialSteps.Contains(done[i])) continue;
                    saveData.completedTutorialSteps.Add(done[i]);
                    changed = true;
                }
            }
            else
            {
                if (saveData.completedTutorialSteps.Contains("force_light") && !saveData.completedTutorialSteps.Contains("level_map"))
                {
                    saveData.completedTutorialSteps.Add("level_map");
                    changed = true;
                }
                if (saveData.completedTutorialSteps.Contains("force_light") && !saveData.completedTutorialSteps.Contains("side_pick"))
                {
                    saveData.completedTutorialSteps.Add("side_pick");
                    changed = true;
                }
                if (saveData.completedTutorialSteps.Contains("victory_1") && !saveData.completedTutorialSteps.Contains("victory_match"))
                {
                    saveData.completedTutorialSteps.Add("match_lesson");
                    changed = true;
                }
            }
            if (changed) SaveGame();
        }

        private void DiscardUncheckpointedTutorial()
        {
        }

        private bool HasExistingCampaignProgress()
        {
            if (saveData.highestUnlockedLevelIndex > 0) return true;
            if (saveData.unlockedSkillIDs != null && saveData.unlockedSkillIDs.Count > 0) return true;
            if (saveData.levelProgressList != null && saveData.levelProgressList.Exists(p => p != null && p.isCompleted))
                return true;
            if (saveData.highestUnlockedLevelIndexPerDifficulty != null)
            {
                for (int i = 0; i < saveData.highestUnlockedLevelIndexPerDifficulty.Count; i++)
                {
                    if (saveData.highestUnlockedLevelIndexPerDifficulty[i] > 0) return true;
                }
            }
            return false;
        }

        private void EnsureTutorialDirector()
        {
            if (TutorialDirector.Instance != null) return;
            GameObject director = new GameObject("TutorialDirector");
            director.AddComponent<TutorialDirector>();
        }


        // --- SIDE-SPECIFIC LOADOUT MANAGEMENT ---

        private Side GetCurrentPlayerSide()
        {
            if (SideController.Instance != null)
                return SideController.Instance.GetPlayerSide();
            return Side.Light;
        }

        public void SwitchSideLoadout(Side newSide)
        {
            // Taraf secildiginde aktif loadout listelerini dogrudan o tarafa ait kaydedilmis listelerle dolduruyoruz.
            // Hicbir varsayilan eleman eklenmez veya eksiltilmez; kullanici ne sectiyse (veya bos biraktiysa) o gelir.
            if (newSide == Side.Light)
            {
                saveData.equippedHeroIDs = new List<string>(saveData.lightEquippedHeroIDs);
                saveData.equippedUnitNames = new List<string>(saveData.lightEquippedUnitNames);
                saveData.equippedSpellIDs = new List<string>(saveData.lightEquippedSpellIDs);
            }
            else
            {
                saveData.equippedHeroIDs = new List<string>(saveData.darkEquippedHeroIDs);
                saveData.equippedUnitNames = new List<string>(saveData.darkEquippedUnitNames);
                saveData.equippedSpellIDs = new List<string>(saveData.darkEquippedSpellIDs);
            }

            SaveGame();
            OnHeroProgressChanged?.Invoke();
        }

        private void SyncActiveToSideList()
        {
            Side side = GetCurrentPlayerSide();
            if (side == Side.Light)
            {
                saveData.lightEquippedHeroIDs = new List<string>(saveData.equippedHeroIDs);
                saveData.lightEquippedUnitNames = new List<string>(saveData.equippedUnitNames);
                saveData.lightEquippedSpellIDs = new List<string>(saveData.equippedSpellIDs);
            }
            else if (side == Side.Dark)
            {
                saveData.darkEquippedHeroIDs = new List<string>(saveData.equippedHeroIDs);
                saveData.darkEquippedUnitNames = new List<string>(saveData.equippedUnitNames);
                saveData.darkEquippedSpellIDs = new List<string>(saveData.equippedSpellIDs);
            }
        }

        private void EnsureStarterHeroUnlocked()
        {
            if (allAvailableHeroes == null || allAvailableHeroes.Count == 0) return;

            bool anyUnlocked = saveData.unlockedHeroIDs.Count > 0;
            if (anyUnlocked) return;

            HeroData starter = allAvailableHeroes.Find(h => h != null && h.isStarterHero);
            if (starter == null)
                starter = allAvailableHeroes.Find(h => h != null);

            if (starter != null)
            {
                saveData.unlockedHeroIDs.Add(starter.heroID);
                saveData.heroProgressList.Add(new HeroProgressEntry { heroID = starter.heroID, level = 1 });
                SaveGame();
            }
        }

        public void ResetSave()
        {
            string backupPath = savePath + ".bak";
            string tempPath = savePath + ".tmp";
            if (File.Exists(savePath)) File.Delete(savePath);
            if (File.Exists(backupPath)) File.Delete(backupPath);
            if (File.Exists(tempPath)) File.Delete(tempPath);

            saveData = new SaveData();
            saveData.totalKarma = 200;
            EnsureSaveCollections();
            EnsureStarterHeroUnlocked();
            SaveGame();
        }

        // --- IAP & SHOP PROGRESSION ---

        public bool IsAdsRemoved() => saveData != null && saveData.adsRemoved;

        public void SetAdsRemoved(bool removed)
        {
            if (saveData == null) return;
            saveData.adsRemoved = removed;
            PlayerPrefs.SetInt("AdsRemoved", removed ? 1 : 0);
            PlayerPrefs.Save();
            SaveGame();
        }

        public bool IsNonConsumablePurchased(string productId)
        {
            return saveData != null
                && saveData.purchasedNonConsumableIDs != null
                && saveData.purchasedNonConsumableIDs.Contains(productId);
        }

        public void MarkNonConsumablePurchased(string productId)
        {
            if (saveData == null || string.IsNullOrEmpty(productId)) return;
            EnsureSaveCollections();
            if (!saveData.purchasedNonConsumableIDs.Contains(productId))
            {
                saveData.purchasedNonConsumableIDs.Add(productId);
                SaveGame();
            }
        }

        public int GetBonusSkillSlots() => saveData != null ? saveData.bonusSkillSlots : 0;

        public void AddBonusSkillSlots(int amount)
        {
            if (saveData == null || amount <= 0) return;
            saveData.bonusSkillSlots += amount;
            maxSkillsUnlocked = 10 + Mathf.Max(0, saveData.bonusSkillSlots);
            SaveGame();
        }

        public void EnsureBonusSkillSlots(int amount)
        {
            if (saveData == null || amount <= 0) return;
            if (saveData.bonusSkillSlots >= amount) return;
            saveData.bonusSkillSlots = amount;
            maxSkillsUnlocked = 10 + saveData.bonusSkillSlots;
            SaveGame();
        }

        public bool HasIapTransaction(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId) || saveData == null) return false;
            EnsureSaveCollections();
            return saveData.appliedIapTransactionIds.Contains(transactionId);
        }

        public void RememberIapTransaction(string transactionId)
        {
            if (string.IsNullOrEmpty(transactionId) || saveData == null) return;
            EnsureSaveCollections();
            if (saveData.appliedIapTransactionIds.Contains(transactionId)) return;
            saveData.appliedIapTransactionIds.Add(transactionId);
            if (saveData.appliedIapTransactionIds.Count > 40)
                saveData.appliedIapTransactionIds.RemoveAt(0);
            SaveGame();
        }
    }
}

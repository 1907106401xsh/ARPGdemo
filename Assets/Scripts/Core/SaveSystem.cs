using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Inventory;
using TinySwordsARPG.Player;
using TinySwordsARPG.World;

namespace TinySwordsARPG.Core
{
    [Serializable]
    public class SavedSlotRecord
    {
        public string itemId;
        public int count;
    }

    [Serializable]
    public class GameSaveData
    {
        public float playerX;
        public float playerY;
        public int heroClass;
        public int level = 1;
        public int currentXp;
        public int score;
        public int gold = 45;
        public int kills;
        public float elapsedTime;
        public int currentHp = 130;

        public string equippedWeaponId;
        public string equippedShieldId;
        public string equippedAccessoryId;
        public int weaponUpgradeLv;
        public int shieldUpgradeLv;
        public List<SavedSlotRecord> bagSlots = new List<SavedSlotRecord>();

        public List<int> hiredCompanions = new List<int>();
        public List<string> clearedCampIds = new List<string>();
        public int[] questStates;
        public int[] questCounts;
        public bool secretDuckClaimed;
    }

    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }
        public static bool LoadSaveOnNextStart { get; set; }

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, "tinyswords_arpg_save.json");
        public static bool HasSaveFile => File.Exists(SaveFilePath);

        public event Action<string> OnSaveFeedback;

        private void Awake()
        {
            Instance = this;
        }

        public void SaveGame(bool silent = false)
        {
            if (GameManager.Instance == null || PlayerController.Instance == null) return;

            GameSaveData data = new GameSaveData
            {
                playerX = PlayerController.Instance.transform.position.x,
                playerY = PlayerController.Instance.transform.position.y,
                heroClass = (int)PlayerController.Instance.CurrentClass,
                level = GameManager.Instance.Level,
                currentXp = GameManager.Instance.CurrentXp,
                score = GameManager.Instance.Score,
                gold = GameManager.Instance.Gold,
                kills = GameManager.Instance.Kills,
                elapsedTime = GameManager.Instance.RunElapsedTime,
                currentHp = PlayerController.Instance.Health.CurrentHp,
                secretDuckClaimed = WorldNpcInteractable.IsSecretDuckClaimed
            };

            if (InventorySystem.Instance != null)
            {
                var inv = InventorySystem.Instance;
                data.equippedWeaponId = inv.EquippedWeapon != null ? inv.EquippedWeapon.itemId : "";
                data.equippedShieldId = inv.EquippedShield != null ? inv.EquippedShield.itemId : "";
                data.equippedAccessoryId = inv.EquippedAccessory != null ? inv.EquippedAccessory.itemId : "";
                for (int i = 0; i < inv.BagSlots.Length; i++)
                {
                    if (!inv.BagSlots[i].IsEmpty)
                    {
                        data.bagSlots.Add(new SavedSlotRecord { itemId = inv.BagSlots[i].item.itemId, count = inv.BagSlots[i].count });
                    }
                }
            }

            if (BlacksmithSystem.Instance != null)
            {
                data.weaponUpgradeLv = BlacksmithSystem.Instance.WeaponUpgradeLevel;
                data.shieldUpgradeLv = BlacksmithSystem.Instance.ShieldUpgradeLevel;
            }

            if (CompanionManager.Instance != null)
            {
                data.hiredCompanions = CompanionManager.Instance.GetHiredKindIds();
            }

            if (OpenWorldDirector.Instance != null)
            {
                data.clearedCampIds = OpenWorldDirector.Instance.GetClearedCampIds();
            }

            if (QuestSystem.Instance != null)
            {
                var qList = QuestSystem.Instance.Quests;
                data.questStates = new int[qList.Count];
                data.questCounts = new int[qList.Count];
                for (int i = 0; i < qList.Count; i++)
                {
                    data.questStates[i] = (int)qList[i].state;
                    data.questCounts[i] = qList[i].currentCount;
                }
            }

            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SaveFilePath, json);
                if (!silent)
                {
                    AudioManager.Instance?.PlayPickupGold(0.9f);
                    OnSaveFeedback?.Invoke(L10n.Get("msg_game_saved"));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveSystem] Failed to write save file: " + ex.Message);
            }
        }

        public bool TryLoadSavedGame()
        {
            if (!HasSaveFile) return false;
            try
            {
                string json = File.ReadAllText(SaveFilePath);
                GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null) return false;

                // Restore GameManager stats
                GameManager.Instance?.RestoreFromSave(data);

                // Restore Forge upgrade levels & Inventory
                BlacksmithSystem.Instance?.RestoreUpgradeLevels(data.weaponUpgradeLv, data.shieldUpgradeLv);
                InventorySystem.Instance?.RestoreFromSave(data);

                // Restore Player class, position & HP
                if (PlayerController.Instance != null)
                {
                    PlayerController.Instance.SwitchClass((HeroClass)Mathf.Clamp(data.heroClass, 0, 2), silent: true);
                    Vector2 safePos = WorldLandBounds.ClampToDryLand(new Vector2(data.playerX, data.playerY));
                    PlayerController.Instance.transform.position = safePos;
                    PlayerController.Instance.ApplyLevelScaling(data.level);
                    PlayerController.Instance.Health.SetCurrentHp(data.currentHp);
                }

                // Restore Companions
                if (CompanionManager.Instance != null && data.hiredCompanions != null)
                {
                    foreach (int id in data.hiredCompanions)
                    {
                        CompanionManager.Instance.HireCompanion((CompanionKind)Mathf.Clamp(id, 0, 2), freeRestore: true);
                    }
                }

                // Restore Cleared Strongholds & Quests & Secret Duck
                OpenWorldDirector.Instance?.RestoreClearedCamps(data.clearedCampIds);
                QuestSystem.Instance?.RestoreQuestStates(data.questStates, data.questCounts);
                WorldNpcInteractable.IsSecretDuckClaimed = data.secretDuckClaimed;

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveSystem] Failed to load save file: " + ex.Message);
                return false;
            }
        }
    }
}

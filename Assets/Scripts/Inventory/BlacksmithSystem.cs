using System;
using System.Collections.Generic;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Core;
using TinySwordsARPG.Inventory;

namespace TinySwordsARPG.Inventory
{
    [Serializable]
    public class CraftRecipe
    {
        public string recipeId;
        public ItemData resultItem;
        public int resultCount = 1;
        public int goldCost;
        public int woodCost;
        public int oreCost;
        public int fishCost;
    }

    public class BlacksmithSystem : MonoBehaviour
    {
        public static BlacksmithSystem Instance { get; private set; }

        public const int MaxUpgradeLevel = 5;

        [SerializeField] private List<CraftRecipe> recipes = new List<CraftRecipe>();

        public int WeaponUpgradeLevel { get; private set; }
        public int ShieldUpgradeLevel { get; private set; }
        public IReadOnlyList<CraftRecipe> Recipes => recipes;

        public int BonusUpgradeAttack => WeaponUpgradeLevel * 6;
        public float BonusUpgradeCrit => WeaponUpgradeLevel * 0.02f;
        public int BonusUpgradeMaxHp => ShieldUpgradeLevel * 20;
        public float BonusUpgradeGuard => ShieldUpgradeLevel * 0.02f;

        public event Action OnForgeChanged;
        public event Action<string> OnForgeMessage;

        private void Awake()
        {
            Instance = this;
        }

        public void ConfigureRecipes(List<CraftRecipe> list)
        {
            recipes = list;
        }

        public void RestoreUpgradeLevels(int weaponLv, int shieldLv)
        {
            WeaponUpgradeLevel = Mathf.Clamp(weaponLv, 0, MaxUpgradeLevel);
            ShieldUpgradeLevel = Mathf.Clamp(shieldLv, 0, MaxUpgradeLevel);
            InventorySystem.Instance?.ForceRecalculateEquipment();
            OnForgeChanged?.Invoke();
        }

        public (int gold, int wood, int ore) GetUpgradeCost(int currentLevel)
        {
            int next = currentLevel + 1;
            return (next * 30, next * 2, next);
        }

        public bool UpgradeWeapon()
        {
            if (WeaponUpgradeLevel >= MaxUpgradeLevel)
            {
                OnForgeMessage?.Invoke(L10n.Get("forge_max_level"));
                return false;
            }
            var (gold, wood, ore) = GetUpgradeCost(WeaponUpgradeLevel);
            if (!TryConsumeForgeMaterials(gold, wood, ore, 0)) return false;

            WeaponUpgradeLevel++;
            InventorySystem.Instance?.ForceRecalculateEquipment();
            AudioManager.Instance?.PlayParry(1.0f);
            OnForgeChanged?.Invoke();
            OnForgeMessage?.Invoke(L10n.Format("forge_upgraded_weapon_fmt", WeaponUpgradeLevel));
            SaveSystem.Instance?.SaveGame(silent: true);
            return true;
        }

        public bool UpgradeShield()
        {
            if (ShieldUpgradeLevel >= MaxUpgradeLevel)
            {
                OnForgeMessage?.Invoke(L10n.Get("forge_max_level"));
                return false;
            }
            var (gold, wood, ore) = GetUpgradeCost(ShieldUpgradeLevel);
            if (!TryConsumeForgeMaterials(gold, wood, ore, 0)) return false;

            ShieldUpgradeLevel++;
            InventorySystem.Instance?.ForceRecalculateEquipment();
            AudioManager.Instance?.PlayParry(0.95f);
            OnForgeChanged?.Invoke();
            OnForgeMessage?.Invoke(L10n.Format("forge_upgraded_shield_fmt", ShieldUpgradeLevel));
            SaveSystem.Instance?.SaveGame(silent: true);
            return true;
        }

        public bool Craft(int recipeIndex)
        {
            if (recipes == null || recipeIndex < 0 || recipeIndex >= recipes.Count) return false;
            CraftRecipe r = recipes[recipeIndex];
            if (r == null || r.resultItem == null) return false;

            if (!TryConsumeForgeMaterials(r.goldCost, r.woodCost, r.oreCost, r.fishCost)) return false;

            InventorySystem.Instance?.AddItem(r.resultItem, r.resultCount, silent: true);
            AudioManager.Instance?.PlayLevelUp();
            OnForgeChanged?.Invoke();
            OnForgeMessage?.Invoke(L10n.Format("forge_crafted_fmt", r.resultItem.LocalizedName));
            SaveSystem.Instance?.SaveGame(silent: true);
            return true;
        }

        public bool CanAfford(int gold, int wood, int ore, int fish)
        {
            if (GameManager.Instance == null || InventorySystem.Instance == null) return false;
            if (GameManager.Instance.Gold < gold) return false;
            if (wood > 0 && InventorySystem.Instance.GetItemCount("item_oak_timber") < wood) return false;
            if (ore > 0 && InventorySystem.Instance.GetItemCount("item_gold_ore") < ore) return false;
            if (fish > 0 && InventorySystem.Instance.GetItemCount("item_golden_koi") < fish) return false;
            return true;
        }

        private bool TryConsumeForgeMaterials(int gold, int wood, int ore, int fish)
        {
            if (!CanAfford(gold, wood, ore, fish))
            {
                OnForgeMessage?.Invoke(L10n.Get("forge_missing_mat"));
                AudioManager.Instance?.PlayUIClick(0.5f);
                return false;
            }

            if (gold > 0) GameManager.Instance.SpendGold(gold);
            if (wood > 0) InventorySystem.Instance.ConsumeItemById("item_oak_timber", wood);
            if (ore > 0) InventorySystem.Instance.ConsumeItemById("item_gold_ore", ore);
            if (fish > 0) InventorySystem.Instance.ConsumeItemById("item_golden_koi", fish);
            return true;
        }
    }
}

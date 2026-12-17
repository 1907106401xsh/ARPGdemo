using UnityEngine;
using TinySwordsARPG.Core;

namespace TinySwordsARPG.Inventory
{
    public enum ItemCategory
    {
        Weapon,
        Shield,
        Accessory,
        Consumable,
        Material
    }

    public enum ItemRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }

    [CreateAssetMenu(fileName = "ItemData", menuName = "TinySwords ARPG/Item Data")]
    public class ItemData : ScriptableObject
    {
        public string itemId;
        public string displayName;
        [TextArea(2, 4)] public string description;
        public ItemCategory category;
        public ItemRarity rarity;
        public Sprite icon;
        public Color iconTint = Color.white;

        [Header("Economy & Stacking")]
        public int buyPrice = 20;
        public int sellPrice = 8;
        public int maxStack = 1;

        [Header("Equipment Bonuses")]
        public int bonusAttack = 0;
        public int bonusMaxHp = 0;
        public float bonusMoveSpeed = 0f;
        public float bonusCritChance = 0f;
        public float bonusGuardReduction = 0f;
        public int bonusGoldOnKill = 0;

        [Header("Consumable Effects")]
        public int healAmount = 0;
        public bool resetSkillCooldowns = false;

        public bool IsEquipment => category == ItemCategory.Weapon || category == ItemCategory.Shield || category == ItemCategory.Accessory;

        public string LocalizedName => L10n.Get($"{itemId}_name", displayName);
        public string LocalizedDescription => L10n.Get($"{itemId}_desc", description);
        public string LocalizedCategory => L10n.Get($"cat_{category}", category.ToString());
        public string LocalizedRarity => L10n.Get($"rar_{rarity}", rarity.ToString());

        public Color GetRarityColor()
        {
            switch (rarity)
            {
                case ItemRarity.Uncommon:  return new Color(0.35f, 0.85f, 0.42f, 1f);
                case ItemRarity.Rare:      return new Color(0.32f, 0.68f, 1.00f, 1f);
                case ItemRarity.Epic:      return new Color(0.76f, 0.42f, 0.96f, 1f);
                case ItemRarity.Legendary: return new Color(1.00f, 0.78f, 0.22f, 1f);
                default:                   return new Color(0.78f, 0.76f, 0.72f, 1f);
            }
        }

        public string GetStatsSummary()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            if (bonusAttack > 0) sb.AppendLine(L10n.Format("stat_atk_fmt", bonusAttack));
            if (bonusMaxHp > 0) sb.AppendLine(L10n.Format("stat_hp_fmt", bonusMaxHp));
            if (bonusMoveSpeed > 0.01f) sb.AppendLine(L10n.Format("stat_spd_fmt", bonusMoveSpeed));
            if (bonusCritChance > 0.001f) sb.AppendLine(L10n.Format("stat_crit_fmt", Mathf.RoundToInt(bonusCritChance * 100f)));
            if (bonusGuardReduction > 0.001f) sb.AppendLine(L10n.Format("stat_guard_fmt", Mathf.RoundToInt(bonusGuardReduction * 100f)));
            if (bonusGoldOnKill > 0) sb.AppendLine(L10n.Format("stat_gold_fmt", bonusGoldOnKill));
            if (healAmount > 0) sb.AppendLine(L10n.Format("stat_heal_fmt", healAmount));
            if (resetSkillCooldowns) sb.AppendLine(L10n.Get("stat_reset_cd"));
            if (sb.Length == 0) sb.Append(L10n.Get("stat_material_hint"));
            return sb.ToString().TrimEnd();
        }
    }
}
